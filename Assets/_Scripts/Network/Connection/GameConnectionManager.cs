using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns the local player's connection: joining a test game or the dedicated server, noticing
/// when the connection drops, and leaving cleanly.
/// </summary>
/// <remarks>
/// Lives on the NetworkManager object. NetworkManager moves itself to DontDestroyOnLoad, so this
/// survives scene changes with it. When the player leaves, both are destroyed so the next visit to
/// the Beach scene starts with a fresh NetworkManager.
/// </remarks>
public class GameConnectionManager : MonoBehaviour
{
    private const float ShutdownTimeoutSeconds = 3f;

    // The Lobby service rate-limits session searches per player (roughly one per second).
    private const float MinSecondsBetweenSearches = 1.5f;

    [SerializeField] private NetworkManager networkManager;
    [SerializeField] private ConnectionSettings settings;

    private readonly ServicesAuthenticator authenticator = new ServicesAuthenticator();
    private ISession currentSession;
    private float nextSearchTime;

    /// <summary>Raised whenever <see cref="State"/> changes.</summary>
    public event Action<ConnectionState> StateChanged;

    /// <summary>Raised when connecting fails. The text is written for the player.</summary>
    public event Action<string> ConnectionFailed;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public ConnectionMode Mode { get; private set; } = ConnectionMode.None;
    public ConnectionSettings Settings => settings;

    private void Awake()
    {
        if (networkManager == null)
        {
            networkManager = GetComponent<NetworkManager>();
        }

        if (networkManager == null)
        {
            Debug.LogError($"{name}: GameConnectionManager has no NetworkManager assigned.", this);
        }

        if (settings == null)
        {
            Debug.LogError($"{name}: GameConnectionManager has no ConnectionSettings assigned.", this);
        }
    }

    private void OnEnable()
    {
        LeaveSession.OnLeaveButton += HandleLeaveRequested;
        if (networkManager != null)
        {
            networkManager.OnClientStopped += HandleClientStopped;
        }
    }

    private void OnDisable()
    {
        LeaveSession.OnLeaveButton -= HandleLeaveRequested;
        if (networkManager != null)
        {
            networkManager.OnClientStopped -= HandleClientStopped;
        }
    }

    private void OnApplicationQuit()
    {
        // Best effort only; the app may close before this finishes. If it doesn't, the service
        // notices the dropped Relay connection and removes the player on its own.
        if (currentSession != null)
        {
            _ = LeaveSessionQuietlyAsync();
        }
    }

    #region Public API (called by the menu and UI buttons)

    /// <summary>Joins an open test game on this build, or hosts a new one if none exists.</summary>
    public async void JoinHostedGame()
    {
        await ConnectAsync(ConnectionMode.Hosted, JoinHostedSessionAsync);
    }

    /// <summary>Joins the dedicated server, if it is online.</summary>
    public async void JoinDedicatedServer()
    {
        await ConnectAsync(ConnectionMode.Dedicated, JoinDedicatedSessionAsync);
    }

    /// <summary>Leaves the current game and returns to character select.</summary>
    public async void Leave()
    {
        await ReturnToCharacterSelectAsync();
    }

    /// <summary>Looks up whether the dedicated server is online. Throws if services can't be reached.</summary>
    public async Task<ServerStatusInfo> CheckServerStatusAsync()
    {
        if (settings == null)
        {
            return ServerStatusInfo.Unknown;
        }

        await authenticator.EnsureSignedInAsync();
        QuerySessionsResults results = await SearchSessionsAsync(SessionOptionsFactory.CreateDedicatedServerQuery());

        return ServerStatusEvaluator.Evaluate(results.Sessions, settings.ServerSessionName, settings.BuildVersion);
    }

    #endregion

    #region Connecting

    private async Task ConnectAsync(ConnectionMode mode, Func<Task<ISession>> joinSession)
    {
        if (State != ConnectionState.Disconnected)
        {
            Debug.LogWarning($"{name}: Ignored a {mode} connect request while {State}.", this);
            return;
        }

        if (networkManager == null || settings == null)
        {
            ConnectionFailed?.Invoke("Network setup is incomplete. Check the console.");
            return;
        }

        Mode = mode;
        SetState(ConnectionState.Connecting);

        try
        {
            await authenticator.EnsureSignedInAsync();
            currentSession = await joinSession();
            SubscribeToSession(currentSession);
            EnsureNetworkStarted();
            SetState(ConnectionState.Connected);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"{name}: {mode} connection failed. {exception}", this);
            await CleanUpFailedConnectionAsync();
            ConnectionFailed?.Invoke(ConnectionErrorMessages.FromException(exception));
        }
    }

    /// <summary>
    /// Joins the newest open test game, or hosts one if there is none.
    /// </summary>
    /// <remarks>
    /// Deliberately not quick join with "create if none found": that also creates a new game when
    /// joining an existing one fails (for example a slow connection), which silently split players
    /// into separate games. A failed join must show an error instead.
    /// </remarks>
    private async Task<ISession> JoinHostedSessionAsync()
    {
        QuerySessionsResults results = await SearchSessionsAsync(SessionOptionsFactory.CreateHostedGameQuery(settings));

        ISessionInfo openGame = FindNewestSession(results.Sessions);
        if (openGame != null)
        {
            return await MultiplayerService.Instance.JoinSessionByIdAsync(
                openGame.Id, SessionOptionsFactory.CreateJoinOptions(ConfigureTransportProtocol(), CreateNetworkHandler()));
        }

        return await MultiplayerService.Instance.CreateSessionAsync(
            SessionOptionsFactory.CreateHostedOptions(settings, ConfigureTransportProtocol(), CreateNetworkHandler()));
    }

    /// <summary>
    /// Every session search goes through here, so the status check and joining never search
    /// back-to-back and trip the service's rate limit.
    /// </summary>
    private async Task<QuerySessionsResults> SearchSessionsAsync(QuerySessionsOptions options)
    {
        while (Time.realtimeSinceStartup < nextSearchTime)
        {
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }

        nextSearchTime = Time.realtimeSinceStartup + MinSecondsBetweenSearches;
        return await MultiplayerService.Instance.QuerySessionsAsync(options);
    }

    /// <summary>The newest game is the least likely to be left over from a host that just quit.</summary>
    private static ISessionInfo FindNewestSession(IList<ISessionInfo> sessions)
    {
        ISessionInfo newest = null;
        if (sessions == null)
        {
            return null;
        }

        for (int i = 0; i < sessions.Count; i++)
        {
            if (sessions[i] != null && (newest == null || sessions[i].Created > newest.Created))
            {
                newest = sessions[i];
            }
        }

        return newest;
    }

    private async Task<ISession> JoinDedicatedSessionAsync()
    {
        // Check right before joining; the menu's status may be a few seconds old.
        ServerStatusInfo status = await CheckServerStatusAsync();
        if (!status.CanJoin)
        {
            throw new ServerUnavailableException(ConnectionErrorMessages.FromServerStatus(status));
        }

        return await MultiplayerService.Instance.JoinSessionByIdAsync(
            status.SessionId, SessionOptionsFactory.CreateJoinOptions(ConfigureTransportProtocol(), CreateNetworkHandler()));
    }

    /// <summary>A fresh handler per attempt; it starts Netcode as Host or Client as the session decides.</summary>
    private NetcodeNetworkHandler CreateNetworkHandler()
    {
        return new NetcodeNetworkHandler(networkManager, settings.ConnectTimeoutSeconds);
    }

    /// <summary>
    /// A session can be joined while its game has already ended (for example the host just quit).
    /// Then the session gives us no connection, so treat that as a failed join.
    /// </summary>
    private void EnsureNetworkStarted()
    {
        if (!networkManager.IsClient)
        {
            throw new SessionEndedException();
        }
    }

    /// <summary>
    /// Sets the transport's "Use WebSockets" box from the build target and returns the matching
    /// Relay protocol; the transport rejects the connection data if the two disagree.
    /// </summary>
    /// <remarks>
    /// Web builds can only use WebSockets. Everything else, including the editor while a desktop
    /// build target is active, uses DTLS (UDP); editors connecting to each other over Relay
    /// WebSockets never receive the host's data, which breaks Multiplayer Play Mode. This is a
    /// compile-time #if rather than a runtime platform check, because the Multiplayer SDK also
    /// decides with UNITY_WEBGL, so the editor with the Web target active must agree with it.
    /// Relay bridges the two protocols, so DTLS players and Web players can still play together.
    /// </remarks>
    private RelayProtocol ConfigureTransportProtocol()
    {
#if UNITY_WEBGL
        bool usesWebSockets = true;
#else
        bool usesWebSockets = false;
#endif
        if (networkManager.NetworkConfig.NetworkTransport is UnityTransport transport)
        {
            transport.UseWebSockets = usesWebSockets;
        }

        return usesWebSockets ? RelayProtocol.WSS : RelayProtocol.DTLS;
    }

    private async Task CleanUpFailedConnectionAsync()
    {
        await LeaveSessionQuietlyAsync();
        await ShutdownNetworkAsync();
        Mode = ConnectionMode.None;
        SetState(ConnectionState.Disconnected);
    }

    #endregion

    #region Disconnecting

    private void HandleLeaveRequested()
    {
        Leave();
    }

    /// <summary>
    /// Netcode stopped on this machine. If we didn't ask for it (server went down, host quit,
    /// connection lost), go back to character select like before.
    /// </summary>
    private async void HandleClientStopped(bool wasHost)
    {
        if (State != ConnectionState.Connected)
        {
            return;
        }

        Debug.LogWarning($"{name}: Lost connection to the game. Reason: {GetDisconnectReason()}", this);
        await ReturnToCharacterSelectAsync();
    }

    private async void HandleSessionEnded()
    {
        if (State != ConnectionState.Connected)
        {
            return;
        }

        Debug.LogWarning($"{name}: The session ended or removed this player.", this);
        await ReturnToCharacterSelectAsync();
    }

    private async Task ReturnToCharacterSelectAsync()
    {
        if (State == ConnectionState.Leaving)
        {
            return;
        }

        SetState(ConnectionState.Leaving);
        await LeaveSessionQuietlyAsync();
        await ShutdownNetworkAsync();
        Mode = ConnectionMode.None;

        string characterSelectScene = settings != null ? settings.CharacterSelectScene : "CharacterSelect";
        SceneManager.LoadScene(characterSelectScene);

        // Destroys this component too, so this is the last thing we do.
        if (networkManager != null)
        {
            Destroy(networkManager.gameObject);
        }
    }

    private async Task LeaveSessionQuietlyAsync()
    {
        ISession session = currentSession;
        if (session == null)
        {
            return;
        }

        currentSession = null;
        UnsubscribeFromSession(session);

        try
        {
            // A test game ends when its host leaves. Deleting the session right away stops new
            // players from quick-joining a game that no longer has a host.
            if (Mode == ConnectionMode.Hosted && session.IsHost)
            {
                await session.AsHost().DeleteAsync();
            }
            else
            {
                await session.LeaveAsync();
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"{name}: Couldn't leave the session cleanly ({exception.Message}). The service removes it after a timeout.",
                this);
        }
    }

    private async Task ShutdownNetworkAsync()
    {
        if (networkManager == null || !networkManager.IsListening)
        {
            return;
        }

        if (!networkManager.ShutdownInProgress)
        {
            networkManager.Shutdown();
        }

        float deadline = Time.realtimeSinceStartup + ShutdownTimeoutSeconds;
        while (networkManager != null && networkManager.IsListening && Time.realtimeSinceStartup < deadline)
        {
            await Awaitable.NextFrameAsync();
        }
    }

    private string GetDisconnectReason()
    {
        string reason = networkManager != null ? networkManager.DisconnectReason : null;
        return string.IsNullOrEmpty(reason) ? "none given" : reason;
    }

    #endregion

    #region Session events

    private void SubscribeToSession(ISession session)
    {
        session.RemovedFromSession += HandleSessionEnded;
        session.Deleted += HandleSessionEnded;
    }

    private void UnsubscribeFromSession(ISession session)
    {
        session.RemovedFromSession -= HandleSessionEnded;
        session.Deleted -= HandleSessionEnded;
    }

    #endregion

    private void SetState(ConnectionState newState)
    {
        if (State == newState)
        {
            return;
        }

        State = newState;
        StateChanged?.Invoke(newState);
    }
}

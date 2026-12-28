using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;

/// <summary>
/// Starts the dedicated server when the game runs headless (server build / batch mode), and
/// advertises it as a session so clients can see it is online and join it through Relay.
/// </summary>
/// <remarks>
/// The session keeps itself alive (heartbeats) automatically while the server runs. If the server
/// process dies, the session expires within about 30 seconds and clients show "Offline".
/// </remarks>
public class ServerStartup : MonoBehaviour
{
    [SerializeField] private NetworkManager networkManager;
    [SerializeField] private ConnectionSettings settings;

    private readonly ServicesAuthenticator authenticator = new ServicesAuthenticator();
    private IHostSession session;

    private async void Start()
    {
        if (!Application.isBatchMode)
        {
            return;
        }

        if (networkManager == null)
        {
            networkManager = GetComponent<NetworkManager>();
        }

        if (networkManager == null || settings == null)
        {
            Debug.LogError($"{name}: ServerStartup needs a NetworkManager and ConnectionSettings assigned.", this);
            return;
        }

        await RunUntilStartedAsync();
    }

    private void OnApplicationQuit()
    {
        // Best effort: deleting the session right away makes clients show "Offline" immediately
        // instead of after the session times out.
        if (session != null)
        {
            _ = session.AsHost().DeleteAsync();
        }
    }

    /// <summary>
    /// Keeps retrying, because a home server often boots before its network or Unity services are reachable.
    /// </summary>
    private async Task RunUntilStartedAsync()
    {
        while (session == null && this != null)
        {
            if (await TryStartAsync())
            {
                return;
            }

            Debug.LogWarning($"{name}: Retrying server start in {settings.ServerStartRetrySeconds} seconds.", this);
            await Awaitable.WaitForSecondsAsync(settings.ServerStartRetrySeconds);
        }
    }

    private async Task<bool> TryStartAsync()
    {
        try
        {
            Debug.Log($"{name}: Dedicated server starting (version {settings.BuildVersion}).", this);
            await authenticator.EnsureSignedInAsync();

            SessionOptions options = SessionOptionsFactory.CreateDedicatedServerOptions(
                settings, authenticator.PlayerId,
                new NetcodeNetworkHandler(networkManager, settings.ConnectTimeoutSeconds, runAsDedicatedServer: true));

            // Creating the session also creates the Relay allocation and starts Netcode as a pure
            // server (no player of its own) through NetcodeNetworkHandler.
            session = await MultiplayerService.Instance.CreateSessionAsync(options);

            Debug.Log(
                $"{name}: Dedicated server is live. Session '{session.Name}' ({session.Id}), up to {settings.ServerMaxPlayers} players.",
                this);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"{name}: Dedicated server failed to start. {exception}", this);
            session = null;
            ShutdownNetworkIfRunning();
            return false;
        }
    }

    private void ShutdownNetworkIfRunning()
    {
        if (networkManager != null && networkManager.IsListening)
        {
            networkManager.Shutdown();
        }
    }
}

using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

/// <summary>
/// Starts and stops Netcode for a session (host, client, or dedicated server) on the Relay
/// allocation the session prepares.
/// </summary>
/// <remarks>
/// Replaces the session package's built-in handler for two reasons:
/// <list type="bullet">
/// <item>The built-in one gives a client only 5 seconds to fully join (connect and sync the world),
/// can't be changed, and leaves Netcode half-connected when that runs out.</item>
/// <item>It always starts Relay sessions as a Host, which would spawn a player on the dedicated server.</item>
/// </list>
/// Create a new instance for every connection attempt.
/// </remarks>
public class NetcodeNetworkHandler : INetworkHandler
{
    private const float ShutdownTimeoutSeconds = 3f;

    private readonly NetworkManager networkManager;
    private readonly float connectTimeoutSeconds;
    private readonly bool runAsDedicatedServer;

    public NetcodeNetworkHandler(NetworkManager networkManager, float connectTimeoutSeconds, bool runAsDedicatedServer = false)
    {
        this.networkManager = networkManager;
        this.connectTimeoutSeconds = connectTimeoutSeconds;
        this.runAsDedicatedServer = runAsDedicatedServer;
    }

    public async Task StartAsync(NetworkConfiguration configuration)
    {
        UnityTransport transport = GetRelayTransport(configuration);
        NetworkRole role = runAsDedicatedServer ? NetworkRole.Server : configuration.Role;

        if (role == NetworkRole.Server)
        {
            // Web clients need "Use WebSockets" on, but the server talks to Relay over DTLS.
            // Relay bridges the two, so only the server turns WebSockets off.
            transport.UseWebSockets = false;
        }

        transport.SetRelayServerData(configuration.RelayServerData);

        switch (role)
        {
            case NetworkRole.Server:
                EnsureStarted(networkManager.StartServer(), role);
                break;
            case NetworkRole.Host:
                EnsureStarted(networkManager.StartHost(), role);
                break;
            default:
                await ConnectClientAsync();
                break;
        }
    }

    public async Task StopAsync()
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

    /// <summary>
    /// Waits until the client is fully joined. With scene management on, Netcode only reports a
    /// client as connected after it has synced the server's scene and networked objects.
    /// </summary>
    private async Task ConnectClientAsync()
    {
        string failure;
        using (ClientJoinAttempt attempt = new ClientJoinAttempt(networkManager))
        {
            EnsureStarted(networkManager.StartClient(), NetworkRole.Client);
            attempt.WatchStartedClient();

            // Polls frames instead of Task.Delay, which doesn't work in Web builds (no threads).
            while (!attempt.IsConnected && !attempt.HasStopped && attempt.ElapsedSeconds < connectTimeoutSeconds)
            {
                await Awaitable.NextFrameAsync();
                attempt.Poll();
            }

            if (attempt.IsConnected)
            {
                return;
            }

            failure = attempt.DescribeFailure();
        }

        // The session package hides this exception's message behind its own, so log the real reason here.
        Debug.LogWarning($"{networkManager.name}: Client couldn't join the game: {failure}.", networkManager);
        await StopAsync();
        throw new InvalidOperationException($"Client couldn't join the game: {failure}.");
    }

    private UnityTransport GetRelayTransport(NetworkConfiguration configuration)
    {
        if (networkManager == null)
        {
            throw new InvalidOperationException("NetcodeNetworkHandler has no NetworkManager.");
        }

        if (configuration.Type != NetworkType.Relay)
        {
            throw new InvalidOperationException($"NetcodeNetworkHandler only supports Relay, but got {configuration.Type}.");
        }

        if (!(networkManager.NetworkConfig.NetworkTransport is UnityTransport transport))
        {
            throw new InvalidOperationException($"{networkManager.name} needs a UnityTransport component.");
        }

        return transport;
    }

    private void EnsureStarted(bool wasStarted, NetworkRole role)
    {
        if (!wasStarted)
        {
            throw new InvalidOperationException($"{networkManager.name} failed to start as {role}.");
        }
    }
}

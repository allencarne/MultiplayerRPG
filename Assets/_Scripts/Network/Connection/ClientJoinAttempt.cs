using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Watches one client join attempt and remembers how far it got, so a failure can say why.
/// </summary>
/// <remarks>
/// A client join has three stages: connect through Relay, get approved by the host, then sync the
/// host's scene and networked objects. When a client stops, Netcode replaces the disconnect reason
/// with a generic "transport was shutdown" message. So the real reason is captured here, the moment
/// the disconnect happens.
/// </remarks>
public class ClientJoinAttempt : IDisposable
{
    private readonly NetworkManager networkManager;
    private readonly float startTime;
    private NetworkSceneManager sceneManager;
    private NetworkTransport transport;
    private string remoteDisconnectReason;
    private bool hadTransportFailure;
    private float transportConnectedTime = -1f;
    private int packetsReceived;
    private long bytesReceived;

    public bool IsConnected { get; private set; }
    public bool HasStopped { get; private set; }
    public bool WasApproved { get; private set; }
    public bool HasStartedSync { get; private set; }
    public float ElapsedSeconds => Time.realtimeSinceStartup - startTime;

    public ClientJoinAttempt(NetworkManager networkManager)
    {
        this.networkManager = networkManager;
        startTime = Time.realtimeSinceStartup;

        networkManager.OnConnectionEvent += HandleConnectionEvent;
        networkManager.OnClientStopped += HandleClientStopped;
        networkManager.OnTransportFailure += HandleTransportFailure;
    }

    /// <summary>Call right after StartClient; Netcode creates its scene manager and transport then.</summary>
    public void WatchStartedClient()
    {
        sceneManager = networkManager.SceneManager;
        if (sceneManager != null)
        {
            sceneManager.OnSceneEvent += HandleSceneEvent;
        }

        transport = networkManager.NetworkConfig.NetworkTransport;
        if (transport != null)
        {
            transport.OnTransportEvent += HandleTransportEvent;
        }
    }

    /// <summary>Call once per frame while waiting.</summary>
    public void Poll()
    {
        if (!HasStopped && networkManager.IsApproved)
        {
            WasApproved = true;
        }
    }

    public string DescribeFailure()
    {
        return $"{DescribeOutcome()} [{DescribeTraffic()}]";
    }

    /// <summary>
    /// Tells "the host's data never arrived" (a Relay/transport problem) apart from "data arrived
    /// but Netcode didn't act on it" (a Netcode/project problem).
    /// </summary>
    private string DescribeTraffic()
    {
        string connected = transportConnectedTime < 0f
            ? "transport never connected"
            : $"transport connected at {transportConnectedTime - startTime:0.0}s";

        return $"{connected}, received {packetsReceived} data packets ({bytesReceived} bytes) from the host";
    }

    private string DescribeOutcome()
    {
        string stage = DescribeStage();
        string elapsed = $"after {ElapsedSeconds:0.0}s";

        if (!HasStopped)
        {
            return $"timed out {elapsed} while {stage}";
        }

        if (hadTransportFailure)
        {
            return $"network transport failed {elapsed} while {stage}";
        }

        if (!string.IsNullOrEmpty(remoteDisconnectReason))
        {
            return $"disconnected {elapsed} while {stage}: {remoteDisconnectReason}";
        }

        // Netcode stopped the client itself without a disconnect event. While waiting for approval
        // that means the host didn't answer within "Client Connection Buffer Timeout".
        return WasApproved
            ? $"Netcode stopped the client {elapsed} while {stage}"
            : $"the host didn't approve the connection in time ({elapsed}, while {stage})";
    }

    public void Dispose()
    {
        networkManager.OnConnectionEvent -= HandleConnectionEvent;
        networkManager.OnClientStopped -= HandleClientStopped;
        networkManager.OnTransportFailure -= HandleTransportFailure;

        if (sceneManager != null)
        {
            sceneManager.OnSceneEvent -= HandleSceneEvent;
            sceneManager = null;
        }

        if (transport != null)
        {
            transport.OnTransportEvent -= HandleTransportEvent;
            transport = null;
        }
    }

    private string DescribeStage()
    {
        if (HasStartedSync)
        {
            return "syncing the world";
        }

        return WasApproved ? "approved, waiting for the world sync to start" : "connecting / waiting for approval";
    }

    private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData data)
    {
        if (data.ClientId != manager.LocalClientId)
        {
            return;
        }

        if (data.EventType == ConnectionEvent.ClientConnected)
        {
            IsConnected = true;
        }
        else if (data.EventType == ConnectionEvent.ClientDisconnected
            && manager.DisconnectEvent != NetworkTransport.DisconnectEvents.TransportShutdown)
        {
            // Read now: once the client shuts down, Netcode overwrites this with a generic message.
            // TransportShutdown means this client stopped itself, so there's no remote reason.
            remoteDisconnectReason = manager.DisconnectReason;
        }
    }

    private void HandleSceneEvent(SceneEvent sceneEvent)
    {
        if (sceneEvent.SceneEventType == SceneEventType.Synchronize)
        {
            HasStartedSync = true;
            WasApproved = true;
        }
    }

    private void HandleTransportEvent(NetworkEvent eventType, ulong clientId, ArraySegment<byte> payload, float receiveTime)
    {
        if (eventType == NetworkEvent.Connect && transportConnectedTime < 0f)
        {
            transportConnectedTime = Time.realtimeSinceStartup;
        }
        else if (eventType == NetworkEvent.Data)
        {
            packetsReceived++;
            bytesReceived += payload.Count;
        }
    }

    private void HandleClientStopped(bool wasHost)
    {
        HasStopped = true;
    }

    private void HandleTransportFailure()
    {
        hadTransportFailure = true;
    }
}

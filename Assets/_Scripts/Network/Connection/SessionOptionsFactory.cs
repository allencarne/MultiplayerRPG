using System.Collections.Generic;
using Unity.Services.Multiplayer;

/// <summary>
/// Builds the session options for each way of playing, so the server, test host, and clients
/// always describe sessions the same way.
/// </summary>
public static class SessionOptionsFactory
{
    /// <summary>
    /// Options for creating a player-hosted test game. The handler starts Netcode as Host.
    /// </summary>
    public static SessionOptions CreateHostedOptions(
        ConnectionSettings settings, RelayProtocol protocol, INetworkHandler networkHandler)
    {
        SessionOptions options = new SessionOptions
        {
            Name = "Test Game " + settings.BuildVersion,
            MaxPlayers = settings.HostedMaxPlayers,
            IsPrivate = false
        };

        AddDiscoveryProperties(options, SessionKeys.HostedMode, settings.BuildVersion);

        // Relay lets players on different home networks connect without port forwarding.
        return options
            .WithRelayNetwork(GetHostedRelayRegion(settings))
            .WithNetworkOptions(new NetworkOptions { RelayProtocol = protocol })
            .WithNetworkHandler(networkHandler);
    }

    /// <summary>
    /// Null lets Relay pick the closest region by measuring latency (QoS). The QoS library doesn't
    /// support Web builds (including the editor while the build target is Web), so there it would
    /// fail with a warning on every host; use the configured region instead.
    /// </summary>
    private static string GetHostedRelayRegion(ConnectionSettings settings)
    {
#if UNITY_WEBGL
        return string.IsNullOrWhiteSpace(settings.WebHostRelayRegion) ? null : settings.WebHostRelayRegion.Trim();
#else
        return null;
#endif
    }

    /// <summary>
    /// Finds open test games on the same build. Filtering on mode keeps it from ever picking the
    /// dedicated server's session.
    /// </summary>
    public static QuerySessionsOptions CreateHostedGameQuery(ConnectionSettings settings)
    {
        return new QuerySessionsOptions
        {
            Count = 10,
            FilterOptions = new List<FilterOption>
            {
                new FilterOption(SessionKeys.ModeFilter, SessionKeys.HostedMode, FilterOperation.Equal),
                new FilterOption(SessionKeys.VersionFilter, settings.BuildVersion, FilterOperation.Equal),
                new FilterOption(FilterField.AvailableSlots, "1", FilterOperation.GreaterOrEqual)
            }
        };
    }

    /// <summary>
    /// Finds dedicated server sessions. Version is checked afterwards, so the menu can say
    /// "update required" instead of "offline" when only the version differs.
    /// </summary>
    public static QuerySessionsOptions CreateDedicatedServerQuery()
    {
        return new QuerySessionsOptions
        {
            Count = 10,
            FilterOptions = new List<FilterOption>
            {
                new FilterOption(SessionKeys.ModeFilter, SessionKeys.DedicatedMode, FilterOperation.Equal)
            }
        };
    }

    /// <summary>
    /// Options for a client joining an existing session. The handler connects Netcode as a client.
    /// </summary>
    public static JoinSessionOptions CreateJoinOptions(RelayProtocol protocol, INetworkHandler networkHandler)
    {
        return new JoinSessionOptions()
            .WithNetworkOptions(new NetworkOptions { RelayProtocol = protocol })
            .WithNetworkHandler(networkHandler);
    }

    /// <summary>
    /// Options the dedicated server uses to advertise itself.
    /// </summary>
    public static SessionOptions CreateDedicatedServerOptions(
        ConnectionSettings settings, string serverPlayerId, INetworkHandler serverNetworkHandler)
    {
        SessionOptions options = new SessionOptions
        {
            Name = settings.ServerSessionName,
            // The server signs in and counts as a session member itself, so it needs one extra slot.
            MaxPlayers = settings.ServerMaxPlayers + 1,
            IsPrivate = false
        };

        AddDiscoveryProperties(options, SessionKeys.DedicatedMode, settings.BuildVersion);
        options.SessionProperties[SessionKeys.ServerIdProperty] =
            new SessionProperty(serverPlayerId, VisibilityPropertyOptions.Public);

        // The server talks to Relay over DTLS (UDP). Web clients still reach it over WebSockets.
        return options
            .WithRelayNetwork()
            .WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.DTLS })
            .WithNetworkHandler(serverNetworkHandler);
    }

    private static void AddDiscoveryProperties(SessionOptions options, string mode, string version)
    {
        options.SessionProperties[SessionKeys.ModeProperty] =
            new SessionProperty(mode, VisibilityPropertyOptions.Public, SessionKeys.ModeIndex);
        options.SessionProperties[SessionKeys.VersionProperty] =
            new SessionProperty(version, VisibilityPropertyOptions.Public, SessionKeys.VersionIndex);
    }
}

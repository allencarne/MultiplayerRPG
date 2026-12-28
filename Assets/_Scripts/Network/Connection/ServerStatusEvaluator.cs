using System;
using System.Collections.Generic;
using Unity.Services.Multiplayer;

/// <summary>
/// Turns a session search result into a server status. No networking here, so it is easy to test.
/// </summary>
public static class ServerStatusEvaluator
{
    public static ServerStatusInfo Evaluate(IList<ISessionInfo> sessions, string serverName, string clientVersion)
    {
        ISessionInfo server = FindLiveServer(sessions, serverName);
        if (server == null)
        {
            return ServerStatusInfo.Offline;
        }

        // The server occupies one member slot itself; players never see it.
        int capacity = Math.Max(0, server.MaxPlayers - 1);
        int playerCount = Math.Clamp(capacity - server.AvailableSlots, 0, capacity);
        string serverVersion = GetProperty(server, SessionKeys.VersionProperty);

        ServerStatus status = GetStatus(server, serverVersion, clientVersion);
        return new ServerStatusInfo(status, server.Id, playerCount, capacity, serverVersion);
    }

    private static ServerStatus GetStatus(ISessionInfo server, string serverVersion, string clientVersion)
    {
        if (!string.Equals(serverVersion, clientVersion, StringComparison.Ordinal))
        {
            return ServerStatus.VersionMismatch;
        }

        return server.AvailableSlots > 0 ? ServerStatus.Online : ServerStatus.Full;
    }

    /// <summary>
    /// Picks the newest session with the server's name that is still hosted by the server itself.
    /// </summary>
    private static ISessionInfo FindLiveServer(IList<ISessionInfo> sessions, string serverName)
    {
        if (sessions == null)
        {
            return null;
        }

        ISessionInfo newest = null;
        for (int i = 0; i < sessions.Count; i++)
        {
            ISessionInfo candidate = sessions[i];
            if (candidate == null || candidate.Name != serverName || !IsHostedByServer(candidate))
            {
                continue;
            }

            if (newest == null || candidate.Created > newest.Created)
            {
                newest = candidate;
            }
        }

        return newest;
    }

    /// <summary>
    /// If the server crashes, the session's host role can pass to a connected player, and that
    /// player's game keeps the session alive. Such a session has no server behind it.
    /// </summary>
    private static bool IsHostedByServer(ISessionInfo session)
    {
        // Some search results leave the host out. Without it, trust the session.
        if (string.IsNullOrEmpty(session.HostId))
        {
            return true;
        }

        string serverId = GetProperty(session, SessionKeys.ServerIdProperty);
        return string.IsNullOrEmpty(serverId) || serverId == session.HostId;
    }

    private static string GetProperty(ISessionInfo session, string key)
    {
        if (session.Properties != null && session.Properties.TryGetValue(key, out SessionProperty property))
        {
            return property?.Value;
        }

        return null;
    }
}

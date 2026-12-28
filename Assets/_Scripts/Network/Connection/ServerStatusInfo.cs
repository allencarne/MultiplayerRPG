/// <summary>
/// A snapshot of the dedicated server's status, as seen from a client.
/// </summary>
public readonly struct ServerStatusInfo
{
    public ServerStatusInfo(ServerStatus status, string sessionId, int playerCount, int capacity, string serverVersion)
    {
        Status = status;
        SessionId = sessionId;
        PlayerCount = playerCount;
        Capacity = capacity;
        ServerVersion = serverVersion;
    }

    public ServerStatus Status { get; }

    /// <summary>Session to join. Only set when the server was found.</summary>
    public string SessionId { get; }

    public int PlayerCount { get; }
    public int Capacity { get; }
    public string ServerVersion { get; }

    public bool CanJoin => Status == ServerStatus.Online && !string.IsNullOrEmpty(SessionId);

    public static ServerStatusInfo Checking => new ServerStatusInfo(ServerStatus.Checking, null, 0, 0, null);
    public static ServerStatusInfo Offline => new ServerStatusInfo(ServerStatus.Offline, null, 0, 0, null);
    public static ServerStatusInfo Unknown => new ServerStatusInfo(ServerStatus.Unknown, null, 0, 0, null);
}

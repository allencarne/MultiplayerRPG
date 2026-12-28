/// <summary>
/// What the client knows about the dedicated server.
/// </summary>
public enum ServerStatus
{
    Checking,
    Online,
    Full,

    /// <summary>The server runs a different build version, so joining would desync.</summary>
    VersionMismatch,

    Offline,

    /// <summary>Unity services couldn't be reached, so the server's state is unknown.</summary>
    Unknown
}

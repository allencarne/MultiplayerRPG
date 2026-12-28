/// <summary>
/// How the local player is connected.
/// </summary>
public enum ConnectionMode
{
    None,

    /// <summary>A test game: the first player hosts, later players join them.</summary>
    Hosted,

    /// <summary>The always-on dedicated server.</summary>
    Dedicated
}

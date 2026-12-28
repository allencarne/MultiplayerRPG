using Unity.Services.Multiplayer;

/// <summary>
/// Session property names and values that the server, test hosts, and clients all agree on,
/// so each can find the right kind of session.
/// </summary>
/// <remarks>
/// Indexed properties are what make sessions searchable. The index slots (String1, String2) are
/// shared by every session in the Unity project, so don't reuse them for something else.
/// </remarks>
public static class SessionKeys
{
    public const string ModeProperty = "mode";
    public const PropertyIndex ModeIndex = PropertyIndex.String1;
    public const FilterField ModeFilter = FilterField.StringIndex1;

    public const string VersionProperty = "version";
    public const PropertyIndex VersionIndex = PropertyIndex.String2;
    public const FilterField VersionFilter = FilterField.StringIndex2;

    /// <summary>Player ID the dedicated server signed in with. Used to spot stale server sessions.</summary>
    public const string ServerIdProperty = "serverId";

    public const string DedicatedMode = "dedicated";
    public const string HostedMode = "hosted";
}

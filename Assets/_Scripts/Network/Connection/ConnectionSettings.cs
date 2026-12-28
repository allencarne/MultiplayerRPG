using UnityEngine;

/// <summary>
/// Tunable connection values shared by the dedicated server, the test host, and clients.
/// The server build and client builds must use the same asset so they agree on names.
/// </summary>
[CreateAssetMenu(fileName = "ConnectionSettings", menuName = "Network/Connection Settings")]
public class ConnectionSettings : ScriptableObject
{
    [Header("Dedicated server")]
    [Tooltip("Session name the dedicated server advertises. Clients look for this exact name.")]
    [SerializeField] private string serverSessionName = "MyRPGServer";

    [Tooltip("How many players can join the dedicated server.")]
    [SerializeField, Min(1)] private int serverMaxPlayers = 10;

    [Tooltip("If the server can't reach Unity services at boot (for example the network isn't up yet), it retries after this many seconds.")]
    [SerializeField, Min(5f)] private float serverStartRetrySeconds = 15f;

    [Header("Host / Client (testing)")]
    [Tooltip("How many players can join a test game hosted by a player.")]
    [SerializeField, Min(2)] private int hostedMaxPlayers = 10;

    [Tooltip("Relay region for test games hosted from a Web build or the editor (e.g. us-central1, us-east1, europe-west4). " +
        "Web can't measure the closest region, so pick the one nearest you. Leave empty to let Relay use its default.")]
    [SerializeField] private string webHostRelayRegion = "us-central1";

    [Header("Client")]
    [Tooltip("How long a client waits to fully join a game (connect through Relay and sync the world) before giving up.")]
    [SerializeField, Min(5f)] private float connectTimeoutSeconds = 30f;

    [Tooltip("How often the menu checks whether the dedicated server is online.")]
    [SerializeField, Min(5f)] private float statusRefreshSeconds = 10f;

    [Tooltip("Scene to return to after leaving or losing the connection.")]
    [SerializeField] private string characterSelectScene = "CharacterSelect";

    public string ServerSessionName => serverSessionName;
    public int ServerMaxPlayers => serverMaxPlayers;
    public float ServerStartRetrySeconds => serverStartRetrySeconds;
    public int HostedMaxPlayers => hostedMaxPlayers;
    public string WebHostRelayRegion => webHostRelayRegion;
    public float ConnectTimeoutSeconds => connectTimeoutSeconds;
    public float StatusRefreshSeconds => statusRefreshSeconds;
    public string CharacterSelectScene => characterSelectScene;

    /// <summary>
    /// Builds only connect to builds with the same version (Project Settings > Player > Version).
    /// Bump it whenever network prefabs or messages change, so old builds can't join and desync.
    /// </summary>
    public string BuildVersion => Application.version;
}

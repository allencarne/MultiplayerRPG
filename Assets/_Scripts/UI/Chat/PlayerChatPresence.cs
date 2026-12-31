using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Shows "Name joined the game." and "Name left the game." in the local player's chat, as other
/// players' characters appear and disappear. Sits on the player prefab; only other players' copies report.
/// </summary>
/// <remarks>
/// Nothing is sent over the network: it watches player objects and their synced names, which every
/// client already receives. Players already in the game when you join don't count as joining: they
/// spawn in the same batch as your own character, and only later spawns are reported.
/// A newcomer's name usually arrives a moment after their character, so the join line waits for it.
/// </remarks>
public class PlayerChatPresence : NetworkBehaviour
{
    [SerializeField] private PlayerStats stats;

    private readonly ChatTextRules textRules = new ChatTextRules();
    private int spawnFrame = -1;
    private bool isWaitingForName;

    public override void OnNetworkSpawn()
    {
        spawnFrame = Time.frameCount;
        if (IsOwner || stats == null || !IsNewcomer()) return;
        if (HasName()) ReportJoin();
        else
        {
            isWaitingForName = true;
            stats.net_playerName.OnValueChanged += HandleNameChanged;
        }
    }

    public override void OnNetworkDespawn()
    {
        StopWaitingForName();
        if (IsOwner || stats == null || !HasName()) return;
        // A client leaving the game despawns everyone on its own screen; that isn't news.
        if (NetworkManager == null || NetworkManager.ShutdownInProgress || !NetworkManager.IsListening) return;
        Post($"{PlayerName()} left the game.");
    }

    private void HandleNameChanged(FixedString32Bytes previous, FixedString32Bytes current)
    {
        if (current.Length == 0) return;
        StopWaitingForName();
        ReportJoin();
    }

    private void StopWaitingForName()
    {
        if (!isWaitingForName) return;
        isWaitingForName = false;
        if (stats != null) stats.net_playerName.OnValueChanged -= HandleNameChanged;
    }

    private void ReportJoin() => Post($"{PlayerName()} joined the game.");

    // Spawned a frame or more after this client's own character: a player who came in after us.
    private bool IsNewcomer()
    {
        PlayerChatPresence local = LocalPresence();
        return local != null && local.spawnFrame >= 0 && Time.frameCount > local.spawnFrame + 1;
    }

    private void Post(string text)
    {
        ChatFeed feed = LocalFeed();
        if (feed != null) feed.Post(ChatCategory.Social, text);
    }

    private ChatFeed LocalFeed()
    {
        NetworkObject localPlayer = NetworkManager != null && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
        return localPlayer != null ? localPlayer.GetComponentInChildren<ChatFeed>(true) : null;
    }

    private PlayerChatPresence LocalPresence()
    {
        NetworkObject localPlayer = NetworkManager != null && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
        return localPlayer != null ? localPlayer.GetComponent<PlayerChatPresence>() : null;
    }

    private bool HasName() => stats.net_playerName.Value.Length > 0;

    // Names are chosen by players, so they can't carry rich text tags into the line.
    private string PlayerName() => textRules.EscapeRichText(stats.net_playerName.Value.ToString());
}

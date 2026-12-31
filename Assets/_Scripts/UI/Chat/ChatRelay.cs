using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Carries this player's chat to the other players through the server. The player's chat sends a
/// message here; the server checks it (ChatServerRules) and hands it to each player who should get it,
/// through their own ChatRelay, which shows it in their chat.
/// </summary>
/// <remarks>
/// Networking, in plain words:
/// - The client sends only the channel, the whisper target and the text. Never a name: the server
///   puts the sender's name on from its own copy, so nobody can talk as someone else.
/// - Each relay handles only its own player's messages, so its spam limit is that player's.
/// - Text travels in a fixed-capacity string (about 4 KB at most; only the bytes used are sent), so a modified client can't send a huge message. The server then cuts it to 200 characters.
/// - Nothing is kept: players who join later don't see earlier messages.
/// - Each delivery carries the speaker's network object ID, filled in by the server, so each screen
///   can find the speaker's character for their chat bubble. A speaker out of view isn't spawned on
///   that screen, so they get the chat line but no bubble.
/// </remarks>
public class ChatRelay : NetworkBehaviour
{
    [Tooltip("This player's chat, where messages for them are shown.")]
    [SerializeField] private ChatFeed feed;
    [Tooltip("This player's stats, for the name the server puts on their messages.")]
    [SerializeField] private PlayerStats stats;

    [Header("Server limits")]
    [Tooltip("How many messages a player can send back to back.")]
    [SerializeField, Min(1)] private int burstSize = 5;
    [Tooltip("After the burst, one more message is allowed this often.")]
    [SerializeField, Min(0.1f)] private float secondsPerMessage = 1f;

    private readonly ChatTextRules textRules = new ChatTextRules();
    private readonly ChatAreaFinder areaFinder = new ChatAreaFinder();
    private readonly List<ChatRecipient> players = new List<ChatRecipient>();
    private readonly List<ChatRelay> playerRelays = new List<ChatRelay>();
    private readonly List<int> recipients = new List<int>();
    private ChatServerRules rules;

    /// <summary>
    /// This player said something out loud (any channel but whispers), raised on each screen that got
    /// the message and wants chat bubbles, on this player's character there. The channel is passed so
    /// listeners such as the chat bubble pick what they show. The text is cleaned and word-filtered for
    /// the viewer, not escaped.
    /// </summary>
    public event Action<ChatCategory, string> Spoke;

    private FixedString32Bytes PlayerName => stats != null ? stats.net_playerName.Value : default;

    public override void OnNetworkSpawn()
    {
        if (IsServer) rules = new ChatServerRules(new ChatRateLimiter(burstSize, secondsPerMessage), textRules);
        if (IsServer && stats == null) Debug.LogError($"{name}: ChatRelay has no PlayerStats, so this player's messages can't carry a name.", this);
        if (IsOwner && feed == null) Debug.LogError($"{name}: ChatRelay has no ChatFeed, so messages for this player have nowhere to show.", this);
    }

    /// <summary>Sends a message this player typed. False when not online, so the chat can show it locally instead.</summary>
    public bool TrySend(ChatCategory channel, string target, string text)
    {
        if (!IsSpawned || !IsOwner) return false;
        FixedString32Bytes fixedTarget = default;
        fixedTarget.CopyFromTruncated(target ?? string.Empty);
        FixedString4096Bytes fixedText = default;
        fixedText.CopyFromTruncated(text ?? string.Empty);
        SendToServerRpc(channel, fixedTarget, fixedText);
        return true;
    }

    // ---- Server ----

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void SendToServerRpc(ChatCategory channel, FixedString32Bytes target, FixedString4096Bytes text, RpcParams rpcParams = default)
    {
        // Only this relay's own player may talk through it.
        if (rules == null || rpcParams.Receive.SenderClientId != OwnerClientId) return;
        ChatServerDecision decision = rules.Check(channel, PlayerName.ToString(), target.ToString(), text.ToString(), Time.realtimeSinceStartupAsDouble);
        if (!decision.IsAllowed)
        {
            if (decision.Refusal.Length > 0) Notify(decision.Refusal);
            return;
        }
        int senderIndex = GatherPlayers(decision.Channel == ChatCategory.Say);
        if (senderIndex < 0) Debug.LogWarning($"{name}: ChatRelay isn't on client {OwnerClientId}'s player object, so its messages reach no one.", this);
        if (decision.Channel == ChatCategory.Whisper) RelayWhisper(decision, senderIndex);
        else RelayToGroup(decision, senderIndex);
    }

    // Lists everyone online with a relay. Areas are only worked out for Say, which needs them.
    private int GatherPlayers(bool needsAreas)
    {
        players.Clear();
        playerRelays.Clear();
        if (needsAreas) areaFinder.Refresh();
        int senderIndex = -1;
        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out ChatRelay relay)) continue;
            if (relay == this) senderIndex = players.Count;
            string area = needsAreas ? areaFinder.AreaOf(relay.transform.position) : string.Empty;
            players.Add(new ChatRecipient(client.ClientId, relay.PlayerName.ToString(), area));
            playerRelays.Add(relay);
        }
        return senderIndex;
    }

    private void RelayToGroup(ChatServerDecision decision, int senderIndex)
    {
        rules.PickRecipients(decision.Channel, senderIndex, players, recipients);
        FixedString4096Bytes text = ToFixedText(decision.Text);
        foreach (int index in recipients) playerRelays[index].DeliverRpc(decision.Channel, NetworkObjectId, PlayerName, text, false);
    }

    // The whisper goes to the target; the sender gets a copy marked as sent to them.
    private void RelayWhisper(ChatServerDecision decision, int senderIndex)
    {
        int targetIndex = rules.FindWhisperTarget(decision.Target, senderIndex, players, out string refusal);
        if (targetIndex < 0)
        {
            Notify(refusal);
            return;
        }
        FixedString4096Bytes text = ToFixedText(decision.Text);
        ChatRelay target = playerRelays[targetIndex];
        target.DeliverRpc(ChatCategory.Whisper, NetworkObjectId, PlayerName, text, false);
        DeliverRpc(ChatCategory.Whisper, NetworkObjectId, target.PlayerName, text, true);
    }

    private void Notify(string message)
    {
        FixedString512Bytes fixedMessage = default;
        fixedMessage.CopyFromTruncated(message);
        NotifyRpc(fixedMessage);
    }

    private FixedString4096Bytes ToFixedText(string text)
    {
        FixedString4096Bytes fixedText = default;
        fixedText.CopyFromTruncated(text);
        return fixedText;
    }

    // ---- This relay's player ----

    /// <param name="speakerId">The network object ID of the player who wrote it, set by the server.</param>
    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void DeliverRpc(ChatCategory channel, ulong speakerId, FixedString32Bytes playerName, FixedString4096Bytes text, bool isOutgoing)
    {
        if (feed == null) return;
        string message = text.ToString();
        feed.ReceivePlayerMessage(channel, playerName.ToString(), message, isOutgoing);
        // Whispers are private, so they never show over anyone's head.
        if (channel != ChatCategory.Whisper && feed.ShowsChatBubbles) ReportSpeech(speakerId, channel, message);
    }

    // Tells the speaker's character on this screen what they said. A direct lookup by ID: no scene search.
    private void ReportSpeech(ulong speakerId, ChatCategory channel, string message)
    {
        // Not spawned here when out of view (VisibilityManager): the chat line is enough then.
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(speakerId, out NetworkObject speakerObject)) return;
        if (!speakerObject.TryGetComponent(out ChatRelay speaker) || speaker.Spoke == null) return;
        string shown = feed.FilterWords(textRules.CleanPlayerText(message));
        if (shown.Length > 0) speaker.Spoke(channel, shown);
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void NotifyRpc(FixedString512Bytes message)
    {
        if (feed != null) feed.ReceiveNotice(message.ToString());
    }
}

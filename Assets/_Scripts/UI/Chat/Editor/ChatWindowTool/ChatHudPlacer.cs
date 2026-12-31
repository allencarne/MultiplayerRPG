using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// ONE-TIME TOOL PART. Puts the chat in Prefab_Player: a ChatFeed on the PlayerUI object, the chat
/// window in the desktop HUD where the old placeholder Chat Box was, and the old box moved into a
/// disabled "Legacy UI (old, disabled)" child so it can be checked and then deleted.
/// </summary>
public class ChatHudPlacer
{
    public const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string OldChatName = "Chat Box";
    private const string LegacyName = "Legacy UI (old, disabled)";

    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public ChatHudPlacer(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    public void Place(GameObject chatWindowPrefab, ChatCategoryLibrary library, ChatTabPreset preset)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (!TryFindParts(root, out PlayerUI playerUI, out GameObject hud)) return;
            if (hud.GetComponentInChildren<ChatWindow>(true) != null)
            {
                report.Add("Skipped Prefab_Player: its HUD already has a ChatWindow.");
                return;
            }
            ChatFeed feed = AddFeed(playerUI.gameObject, root, library, preset);
            int siblingIndex = RetireOldChat(hud.transform);
            AddWindow(chatWindowPrefab, hud.transform, siblingIndex, feed, root);

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool saved);
            report.Add(saved ? "Saved Prefab_Player." : "FAILED to save Prefab_Player.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool TryFindParts(GameObject root, out PlayerUI playerUI, out GameObject hud)
    {
        hud = null;
        playerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null)
        {
            report.Add("FAILED: Prefab_Player has no PlayerUI.");
            return false;
        }
        SerializedProperty hudField = new SerializedObject(playerUI).FindProperty("HUD");
        hud = hudField != null ? hudField.objectReferenceValue as GameObject : null;
        if (hud != null) return true;
        report.Add("FAILED: PlayerUI's HUD field is empty, so the desktop HUD wasn't found.");
        return false;
    }

    private ChatFeed AddFeed(GameObject playerUI, GameObject root, ChatCategoryLibrary library, ChatTabPreset preset)
    {
        if (!playerUI.TryGetComponent(out ChatFeed feed)) feed = playerUI.AddComponent<ChatFeed>();
        SerializedObject fields = new SerializedObject(feed);
        writer.SetObject(fields, "categories", library);
        writer.SetObject(fields, "defaultTabs", preset);
        PlayerStats stats = root.GetComponentInChildren<PlayerStats>(true);
        writer.SetObject(fields, "playerStats", stats);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add("Added ChatFeed to " + playerUI.name + (stats == null ? " (no PlayerStats found: names show as 'You')." : "."));
        return feed;
    }

    // Returns where the old box sat, so the new window takes its place in the draw order.
    private int RetireOldChat(Transform hud)
    {
        Transform oldChat = hud.Find(OldChatName);
        if (oldChat == null)
        {
            report.Add("No old 'Chat Box' under the HUD; nothing moved.");
            return hud.childCount;
        }
        int siblingIndex = oldChat.GetSiblingIndex();
        Transform legacy = hud.Find(LegacyName);
        if (legacy == null)
        {
            GameObject legacyObject = new GameObject(LegacyName, typeof(RectTransform));
            legacyObject.layer = hud.gameObject.layer;
            legacy = legacyObject.transform;
            legacy.SetParent(hud, false);
            legacyObject.SetActive(false);
        }
        legacy.SetAsLastSibling();
        oldChat.SetParent(legacy, true);
        report.Add($"Moved the old 'Chat Box' into the disabled '{LegacyName}'.");
        return siblingIndex;
    }

    private void AddWindow(GameObject chatWindowPrefab, Transform hud, int siblingIndex, ChatFeed feed, GameObject root)
    {
        GameObject window = (GameObject)PrefabUtility.InstantiatePrefab(chatWindowPrefab, hud);
        window.transform.SetSiblingIndex(Mathf.Min(siblingIndex, hud.childCount - 1));

        SerializedObject windowFields = new SerializedObject(window.GetComponent<ChatWindow>());
        writer.SetObject(windowFields, "feed", feed);
        windowFields.ApplyModifiedPropertiesWithoutUndo();

        PlayerInput playerInput = root.GetComponentInChildren<PlayerInput>(true);
        SerializedObject guardFields = new SerializedObject(window.GetComponent<ChatTypingGuard>());
        writer.SetObject(guardFields, "playerInput", playerInput);
        guardFields.ApplyModifiedPropertiesWithoutUndo();

        report.Add("Placed the chat window in the HUD" + (playerInput == null ? " (no PlayerInput found: typing will also move the player)." : "."));
    }
}

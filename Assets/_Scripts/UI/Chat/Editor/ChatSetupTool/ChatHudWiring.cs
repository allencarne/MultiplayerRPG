using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Places and connects the chat pieces inside prefabs that are already open for
/// editing: the mobile chat and minimap sizes in the mobile HUD, the Chat tab in the Settings panel,
/// idle fading on the desktop chat, and the settings and game-message components on the player.
/// Every step checks what's already there, so running it twice changes nothing.
/// </summary>
public class ChatHudWiring
{
    private const string SizeIconPath = "Assets/Art/UI/Map/Smooth/Spr_UI_Map_Button_SizePreset.png";
    private const string SettingsPanelPath = "Assets/Prefabs/Menus/Settings Panel.prefab";
    private const string SocialCategoryName = "Category_Social";

    private readonly Vector2[] minimapSizes = { new Vector2(130f, 74f), new Vector2(162f, 92f), new Vector2(220f, 124f) };
    private readonly ChatToolParts parts;
    private readonly List<string> report;
    private SerializedFieldWriter Writer => parts.Writer;

    public ChatHudWiring(ChatToolParts parts, List<string> report)
    {
        this.parts = parts;
        this.report = report;
    }

    public string SettingsPanel => SettingsPanelPath;

    // ---- Step 5: mobile ----

    public void PlaceMobileChat(GameObject playerRoot, GameObject mobilePrefab)
    {
        if (!parts.TryFindHud(playerRoot, "MobileHUD", out PlayerUI playerUI, out GameObject hud, report)) return;
        ChatMobileToggle toggle = hud.GetComponentInChildren<ChatMobileToggle>(true);
        if (toggle == null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(mobilePrefab, hud.transform);
            toggle = instance.GetComponent<ChatMobileToggle>();
            report.Add("Placed Prefab_UI_ChatMobile in the mobile HUD.");
        }
        toggle.transform.SetAsLastSibling(); // Drawn over the rest of the HUD when open.

        ChatFeed feed = playerRoot.GetComponentInChildren<ChatFeed>(true);
        if (feed == null) report.Add("WARNING: Prefab_Player has no ChatFeed, so the mobile chat has none to show.");
        foreach (ChatWindow window in toggle.GetComponentsInChildren<ChatWindow>(true)) parts.SetObject(window, "feed", feed);
        foreach (ChatPreview preview in toggle.GetComponentsInChildren<ChatPreview>(true)) parts.SetObject(preview, "feed", feed);
        foreach (ChatQuickReplies replies in toggle.GetComponentsInChildren<ChatQuickReplies>(true)) parts.SetObject(replies, "feed", feed);
        PlayerInput input = FindPlayerInput(playerRoot, playerUI);
        foreach (ChatTypingGuard guard in toggle.GetComponentsInChildren<ChatTypingGuard>(true)) parts.SetObject(guard, "playerInput", input);
        report.Add("Connected the mobile chat to the player's ChatFeed and PlayerInput.");
    }

    public void AddMinimapSizes(GameObject playerRoot)
    {
        if (!parts.TryFindHud(playerRoot, "MobileHUD", out _, out GameObject hud, report)) return;
        MinimapPanel minimap = hud.GetComponentInChildren<MinimapPanel>(true);
        if (minimap == null)
        {
            report.Add("FAILED: the mobile HUD has no MinimapPanel.");
            return;
        }
        if (minimap.TryGetComponent(out UISizePresets _))
        {
            report.Add("Skipped: the mobile minimap already has size presets.");
            return;
        }
        Button sizeButton = AddMinimapSizeButton(minimap.transform);
        UISizePresets presets = minimap.gameObject.AddComponent<UISizePresets>();
        SerializedObject fields = new SerializedObject(presets);
        Writer.SetObject(fields, "target", minimap.transform);
        SerializedProperty sizes = fields.FindProperty("sizes");
        sizes.arraySize = minimapSizes.Length;
        for (int i = 0; i < minimapSizes.Length; i++) sizes.GetArrayElementAtIndex(i).vector2Value = minimapSizes[i];
        Writer.SetInt(fields, "defaultIndex", 1);
        Writer.SetString(fields, "saveKey", "MinimapMobile");
        Writer.SetObject(fields, "cycleButton", sizeButton);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add("Added S / M / L size presets to the mobile minimap (130x74, 162x92, 220x124), saved per device.");
    }

    // A copy of Zoom Out, under it in the strip, with the size icon and no click of its own (UISizePresets adds it).
    private Button AddMinimapSizeButton(Transform minimap)
    {
        Transform zoomOut = FindChild(minimap, "Zoom Out Button");
        if (zoomOut == null)
        {
            report.Add("WARNING: the mobile minimap has no Zoom Out Button to copy, so it has no size button. The sizes still work from code.");
            return null;
        }
        GameObject copy = Object.Instantiate(zoomOut.gameObject, zoomOut.parent);
        copy.name = "Size Button";
        copy.transform.SetSiblingIndex(zoomOut.GetSiblingIndex() + 1);
        RectTransform rect = (RectTransform)copy.transform;
        rect.anchoredPosition = ((RectTransform)zoomOut).anchoredPosition + new Vector2(0f, -12f);
        Button button = copy.GetComponent<Button>();
        SerializedObject buttonFields = new SerializedObject(button);
        buttonFields.FindProperty("m_OnClick.m_PersistentCalls.m_Calls").arraySize = 0;
        buttonFields.ApplyModifiedPropertiesWithoutUndo();
        SwapIcon(copy);
        report.Add("Added a Size Button under Zoom Out on the mobile minimap.");
        return button;
    }

    private void SwapIcon(GameObject button)
    {
        Sprite icon = parts.ImportIcon(SizeIconPath, report);
        if (icon == null) return;
        foreach (Image image in button.GetComponentsInChildren<Image>(true))
        {
            if (image.gameObject == button || image.sprite == null) continue;
            image.sprite = icon;
            parts.Kit.Record(image);
        }
    }

    // ---- Step 6: settings ----

    public void AddChatTab(GameObject settingsPanelRoot, SettingsCategory chat)
    {
        SettingsPanelUI panel = settingsPanelRoot.GetComponentInChildren<SettingsPanelUI>(true);
        if (panel == null)
        {
            report.Add("FAILED: the Settings Panel prefab has no SettingsPanelUI.");
            return;
        }
        SerializedObject fields = new SerializedObject(panel);
        if (fields.FindProperty("actionTemplate").objectReferenceValue == null) AddActionRow(fields);
        AddCategory(fields.FindProperty("categories"), chat);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    // Built from the key binding row: a label on the left and one button on the right is the same shape.
    private void AddActionRow(SerializedObject panel)
    {
        SettingKeyBindingRowUI source = panel.FindProperty("keyBindingTemplate").objectReferenceValue as SettingKeyBindingRowUI;
        if (source == null)
        {
            report.Add("FAILED: the Settings panel has no Key Binding row to copy for the Action row.");
            return;
        }
        GameObject copy = Object.Instantiate(source.gameObject, source.transform.parent);
        copy.name = "Action Row";
        copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
        SettingKeyBindingRowUI old = copy.GetComponent<SettingKeyBindingRowUI>();
        SerializedObject oldFields = new SerializedObject(old);
        Object label = oldFields.FindProperty("labelText").objectReferenceValue;
        Object button = oldFields.FindProperty("bindingButton").objectReferenceValue;
        Object text = oldFields.FindProperty("bindingText").objectReferenceValue;
        SerializedProperty hoverTargets = oldFields.FindProperty("hoverTargets");
        Object[] hovers = new Object[hoverTargets.arraySize];
        for (int i = 0; i < hovers.Length; i++) hovers[i] = hoverTargets.GetArrayElementAtIndex(i).objectReferenceValue;
        Object.DestroyImmediate(old);

        SettingActionRowUI row = copy.AddComponent<SettingActionRowUI>();
        SerializedObject rowFields = new SerializedObject(row);
        Writer.SetObject(rowFields, "labelText", label);
        Writer.SetObjectArray(rowFields, "hoverTargets", hovers);
        Writer.SetObject(rowFields, "actionButton", button);
        Writer.SetObject(rowFields, "actionText", text);
        rowFields.ApplyModifiedPropertiesWithoutUndo();
        copy.SetActive(source.gameObject.activeSelf);
        Writer.SetObject(panel, "actionTemplate", row);
        report.Add("Added an Action Row template to the Settings panel, copied from the Key Binding row.");
    }

    private void AddCategory(SerializedProperty categories, SettingsCategory chat)
    {
        int insertAt = categories.arraySize;
        for (int i = 0; i < categories.arraySize; i++)
        {
            Object category = categories.GetArrayElementAtIndex(i).objectReferenceValue;
            if (category == chat)
            {
                report.Add("Skipped: the Settings panel already has the Chat tab.");
                return;
            }
            if (category != null && category.name == SocialCategoryName) insertAt = i + 1;
        }
        categories.InsertArrayElementAtIndex(insertAt);
        categories.GetArrayElementAtIndex(insertAt).objectReferenceValue = chat;
        report.Add("Added the Chat tab to the Settings panel, after Social.");
    }

    /// <summary>Lets the desktop chat fade when idle, and lets the settings control its text size and opacity.</summary>
    public void PrepareDesktopChat(GameObject chatRoot)
    {
        ChatWindow window = chatRoot.GetComponent<ChatWindow>();
        if (window == null)
        {
            report.Add("FAILED: Prefab_UI_ChatWindow has no ChatWindow.");
            return;
        }
        SetBackgroundAlpha(chatRoot);
        StopRowTextSize(window);
        ConnectResizeHandle(window, chatRoot);
        if (chatRoot.TryGetComponent(out ChatIdleFade _))
        {
            report.Add("Skipped: the desktop chat already fades when idle.");
            return;
        }
        ChatIdleFade fade = chatRoot.AddComponent<ChatIdleFade>();
        SerializedObject fields = new SerializedObject(fade);
        Writer.SetObject(fields, "background", chatRoot.GetComponent<Image>());
        Writer.SetObjectArray(fields, "controls", new Object[] { Group(chatRoot, "Tab Bar"), Group(chatRoot, "Input Row"), Group(chatRoot, "Resize Grip") });
        Writer.SetObjectArray(fields, "inputFields", new Object[] { chatRoot.GetComponentInChildren<TMP_InputField>(true) });
        Writer.SetObjectArray(fields, "keepAwakeWhileOpen", new Object[] { Child(chatRoot, "Channel Menu"), Child(chatRoot, "Tab Editor") });
        Writer.SetBool(fields, "canFade", true);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add("Added idle fading to the desktop chat (background, tabs, chat box and grip).");
    }

    // The background's opacity now comes from the settings, through ChatIdleFade; 0.75 here would stack with it.
    private void SetBackgroundAlpha(GameObject chatRoot)
    {
        if (!chatRoot.TryGetComponent(out ThemedImage themed)) return;
        SerializedObject fields = new SerializedObject(themed);
        Writer.SetFloat(fields, "alpha", 1f);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void StopRowTextSize(ChatWindow window)
    {
        ChatMessageList list = window.GetComponentInChildren<ChatMessageList>(true);
        Object row = list != null ? new SerializedObject(list).FindProperty("rowTemplate").objectReferenceValue : null;
        if (row is Component rowPart && rowPart.TryGetComponent(out ThemedText themed))
        {
            SerializedObject fields = new SerializedObject(themed);
            Writer.SetBool(fields, "applySize", false);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private void ConnectResizeHandle(ChatWindow window, GameObject chatRoot)
    {
        UIResizeHandle handle = chatRoot.GetComponentInChildren<UIResizeHandle>(true);
        if (handle != null) parts.SetObject(window, "resizeHandle", handle);
    }

    public void AddSettingsBinder(GameObject playerRoot, ChatSettingsAssetFactory settings, ChatWordList wordList)
    {
        if (!parts.TryFindHud(playerRoot, "HUD", out PlayerUI playerUI, out _, report)) return;
        SettingsStore store = playerRoot.GetComponentInChildren<SettingsStore>(true);
        ChatFeed feed = playerRoot.GetComponentInChildren<ChatFeed>(true);
        if (store == null || feed == null)
        {
            report.Add("FAILED: Prefab_Player needs a SettingsStore and a ChatFeed for the chat settings.");
            return;
        }
        if (wordList != null) parts.SetObject(feed, "wordList", wordList);
        if (!playerUI.TryGetComponent(out ChatSettingsBinder binder)) binder = playerUI.gameObject.AddComponent<ChatSettingsBinder>();
        SerializedObject fields = new SerializedObject(binder);
        Writer.SetObject(fields, "store", store);
        Writer.SetObject(fields, "feed", feed);
        Writer.SetObjectArray(fields, "windows", playerRoot.GetComponentsInChildren<ChatWindow>(true));
        Writer.SetObjectArray(fields, "fades", playerRoot.GetComponentsInChildren<ChatIdleFade>(true));
        Writer.SetObject(fields, "timestamps", settings.Timestamps);
        Writer.SetObject(fields, "twentyFourHourClock", settings.TwentyFourHourClock);
        Writer.SetObject(fields, "channelNames", settings.ChannelNames);
        Writer.SetObject(fields, "profanityFilter", settings.ProfanityFilter);
        Writer.SetObject(fields, "combineRepeats", settings.CombineRepeats);
        Writer.SetObject(fields, "textSize", settings.TextSize);
        Writer.SetObject(fields, "opacity", settings.Opacity);
        Writer.SetObject(fields, "idleFade", settings.IdleFade);
        Writer.SetObject(fields, "idleFadeDelay", settings.IdleFadeDelay);
        Writer.SetObject(fields, "resetSize", settings.ResetSize);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Connected ChatSettingsBinder on {playerUI.name}: {playerRoot.GetComponentsInChildren<ChatWindow>(true).Length} chat windows "
            + $"and {playerRoot.GetComponentsInChildren<ChatIdleFade>(true).Length} fades (expect 2 and 3 once step 5 has run).");
    }

    // ---- Step 7: game messages ----

    public void AddSystemMessages(GameObject playerRoot)
    {
        if (!parts.TryFindHud(playerRoot, "HUD", out PlayerUI playerUI, out _, report)) return;
        ChatFeed feed = playerRoot.GetComponentInChildren<ChatFeed>(true);
        if (!playerUI.TryGetComponent(out Inventory inventory)) inventory = playerRoot.GetComponentInChildren<Inventory>(true);
        NearbyEvents nearby = playerRoot.GetComponentInChildren<NearbyEvents>(true);
        if (feed == null) report.Add("WARNING: Prefab_Player has no ChatFeed for game messages.");
        if (nearby == null) report.Add("WARNING: Prefab_Player has no NearbyEvents, so nearby event messages are off.");

        if (!playerUI.TryGetComponent(out ChatSystemMessages messages)) messages = playerUI.gameObject.AddComponent<ChatSystemMessages>();
        SerializedObject fields = new SerializedObject(messages);
        Writer.SetObject(fields, "feed", feed);
        Writer.SetObject(fields, "inventory", inventory);
        Writer.SetObject(fields, "nearbyEvents", nearby);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Connected ChatSystemMessages on {playerUI.name} (full bags, nearby events).");

        PlayerStats stats = playerRoot.GetComponent<PlayerStats>();
        if (stats == null)
        {
            report.Add("FAILED: Prefab_Player's root has no PlayerStats, so joins and leaves aren't shown.");
            return;
        }
        if (!playerRoot.TryGetComponent(out PlayerChatPresence presence)) presence = playerRoot.AddComponent<PlayerChatPresence>();
        parts.SetObject(presence, "stats", stats);
        report.Add("Added PlayerChatPresence to Prefab_Player's root (joins and leaves). It's a NetworkBehaviour: rebuild every client.");
    }

    // ---- Shared lookups ----

    private PlayerInput FindPlayerInput(GameObject playerRoot, PlayerUI playerUI)
    {
        PlayerInput input = new SerializedObject(playerUI).FindProperty("playerInput").objectReferenceValue as PlayerInput;
        return input != null ? input : playerRoot.GetComponentInChildren<PlayerInput>(true);
    }

    private CanvasGroup Group(GameObject root, string childName)
    {
        GameObject child = Child(root, childName);
        if (child == null) return null;
        if (!child.TryGetComponent(out CanvasGroup group)) group = child.AddComponent<CanvasGroup>();
        return group;
    }

    private GameObject Child(GameObject root, string childName)
    {
        Transform child = root.transform.Find(childName);
        if (child == null) report.Add($"WARNING: {root.name} has no {childName}.");
        return child != null ? child.gameObject : null;
    }

    private Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName) return child;
        }
        return null;
    }
}

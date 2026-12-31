using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Adds the Chat bubbles setting to the Settings panel's Chat tab, and builds the
/// chat bubble on Prefab_Player's world-space canvas, just above the name. Running it again changes nothing.
/// </summary>
public class ChatBubbleBuilder
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string SettingPath = "Assets/ScriptableObjects/UI/Settings/Chat/Setting_Chat_Bubbles.asset";
    private const string CategoryPath = "Assets/ScriptableObjects/UI/Settings/Category_Chat.asset";
    private const string MotionProfilePath = "Assets/ScriptableObjects/UI/Themes/SO_UIMotionProfile.asset";
    private const string DisplaySection = "Display";
    private const float GapAboveName = 2.5f;
    private const float TailSize = 4f;
    private const float TailOverlap = 1f;
    // The player's canvas is tiny, so kit panel borders at their normal size would swamp the bubble.
    private const float BorderThinning = 4f;

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;
    private UIMotionProfile motion;

    public ChatBubbleBuilder(UIKitElements kit, SerializedFieldWriter writer, List<string> report)
    {
        this.kit = kit;
        this.writer = writer;
        this.report = report;
    }

    public void Run()
    {
        motion = AssetDatabase.LoadAssetAtPath<UIMotionProfile>(MotionProfilePath);
        if (motion == null) report.Add("WARNING: SO_UIMotionProfile wasn't found, so the bubble uses its components' own timing.");
        SettingDefinition setting = LoadOrCreateSetting();
        AddToChatTab(setting);
        AssetDatabase.SaveAssets();

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (BuildOnPlayer(root, setting))
            {
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool saved);
                if (!saved) report.Add("FAILED to save " + PlayerPrefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---- Setting ----

    private SettingDefinition LoadOrCreateSetting()
    {
        SettingDefinition existing = AssetDatabase.LoadAssetAtPath<SettingDefinition>(SettingPath);
        if (existing != null)
        {
            report.Add("Kept existing " + SettingPath);
            return existing;
        }
        SettingDefinition setting = ScriptableObject.CreateInstance<SettingDefinition>();
        AssetDatabase.CreateAsset(setting, SettingPath);
        SerializedObject fields = new SerializedObject(setting);
        writer.SetString(fields, "key", "Chat.Bubbles");
        writer.SetString(fields, "label", "Chat bubbles");
        writer.SetString(fields, "description", "Show what players say in Say chat in a bubble over their heads.");
        writer.SetEnum(fields, "kind", (int)SettingKind.Toggle);
        writer.SetBool(fields, "defaultOn", true);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(setting);
        report.Add("Created " + SettingPath);
        return setting;
    }

    private void AddToChatTab(SettingDefinition setting)
    {
        SettingsCategory category = AssetDatabase.LoadAssetAtPath<SettingsCategory>(CategoryPath);
        if (category == null)
        {
            report.Add("FAILED: " + CategoryPath + " wasn't found, so the setting isn't in the Settings panel.");
            return;
        }
        SerializedObject fields = new SerializedObject(category);
        SerializedProperty sections = fields.FindProperty("sections");
        if (sections.arraySize == 0)
        {
            report.Add("FAILED: the Chat tab has no sections to add the setting to.");
            return;
        }
        SerializedProperty list = FindSection(sections).FindPropertyRelative("settings");
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == setting)
            {
                report.Add("Skipped: the Chat tab already has Chat bubbles.");
                return;
            }
        }
        list.InsertArrayElementAtIndex(list.arraySize);
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = setting;
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(category);
        report.Add("Added Chat bubbles to the end of the Chat tab's Display section.");
    }

    private SerializedProperty FindSection(SerializedProperty sections)
    {
        for (int i = 0; i < sections.arraySize; i++)
        {
            SerializedProperty section = sections.GetArrayElementAtIndex(i);
            if (section.FindPropertyRelative("title").stringValue == DisplaySection) return section;
        }
        return sections.GetArrayElementAtIndex(0);
    }

    // ---- Player ----

    private bool BuildOnPlayer(GameObject root, SettingDefinition setting)
    {
        PlayerCustomization customization = root.GetComponent<PlayerCustomization>();
        TMP_Text nameText = customization != null ? customization.playerNameText : null;
        Canvas canvas = nameText != null ? nameText.GetComponentInParent<Canvas>(true) : null;
        if (!root.TryGetComponent(out ChatRelay relay) || canvas == null)
        {
            report.Add("FAILED: Prefab_Player needs a ChatRelay on its root and a name text on a world canvas (PlayerCustomization's Player Name Text).");
            return false;
        }
        ChatBubble bubble = canvas.GetComponentInChildren<ChatBubble>(true);
        if (bubble == null) bubble = Build(canvas, nameText);
        else report.Add("Kept the existing chat bubble on " + canvas.name + ".");
        SetObject(bubble, "relay", relay);
        ConnectSetting(root, setting);
        return true;
    }

    private ChatBubble Build(Canvas canvas, TMP_Text nameText)
    {
        GameObject anchor = kit.Empty("Chat Bubble", canvas.transform);
        kit.Place(anchor.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), AboveName(canvas, nameText), Vector2.zero);

        GameObject pop = kit.Empty("Bubble", anchor.transform);
        kit.Place(pop.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
        pop.AddComponent<CanvasGroup>();
        UIAppear appear = pop.AddComponent<UIAppear>();
        SetMotion(appear, (int)UIEntranceRole.Pop);

        // The tail is a small diamond behind the body: only its lower half shows, as a point.
        GameObject tail = kit.Empty("Tail", pop.transform);
        kit.Place(tail.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, TailOverlap), new Vector2(TailSize, TailSize));
        tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        kit.ThemeImage(tail, UIImageRole.Panel, false).type = Image.Type.Simple;

        GameObject body = kit.Empty("Body", pop.transform);
        kit.Place(body.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, TailOverlap), new Vector2(40f, 12f));
        kit.ThemeImage(body, UIImageRole.Panel, false).pixelsPerUnitMultiplier = BorderThinning;
        UIPunch punch = body.AddComponent<UIPunch>();
        SetMotion(punch, (int)UIPunchRole.Nudge);

        TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, body.transform, "Text", "Hello!", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.Center);
        kit.Stretch(label, 3f, 3f, 3f, 3f);
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        MatchNameSize(label, nameText);
        kit.Record(label);

        ChatBubble bubble = anchor.AddComponent<ChatBubble>();
        SerializedObject fields = new SerializedObject(bubble);
        writer.SetObject(fields, "bubble", appear);
        writer.SetObject(fields, "body", body.transform);
        writer.SetObject(fields, "label", label);
        writer.SetObject(fields, "punch", punch);
        fields.ApplyModifiedPropertiesWithoutUndo();

        SetLayer(anchor.transform, canvas.gameObject.layer);
        pop.SetActive(false);
        report.Add($"Built the chat bubble on {canvas.name}, {GapAboveName} units above the name. Move \"Chat Bubble\" if it overlaps anything.");
        return bubble;
    }

    // Where the top of the name is, as an offset from the canvas's centre, plus a small gap.
    private Vector2 AboveName(Canvas canvas, TMP_Text nameText)
    {
        Vector3[] corners = new Vector3[4];
        nameText.rectTransform.GetWorldCorners(corners);
        RectTransform canvasRect = (RectTransform)canvas.transform;
        Vector3 topCentre = canvasRect.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
        return new Vector2(topCentre.x, topCentre.y) - canvasRect.rect.center + new Vector2(0f, GapAboveName);
    }

    // The theme's text sizes are for the screen; on the player's canvas the name's size is the right scale.
    private void MatchNameSize(TMP_Text label, TMP_Text nameText)
    {
        if (label.TryGetComponent(out ThemedText themed))
        {
            SerializedObject fields = new SerializedObject(themed);
            writer.SetBool(fields, "applySize", false);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
        label.fontSize = nameText.fontSize * 0.85f;
    }

    private void SetMotion(Component animation, int role)
    {
        SerializedObject fields = new SerializedObject(animation);
        writer.SetObject(fields, "profile", motion);
        writer.SetEnum(fields, "role", motion != null ? role : 0);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void ConnectSetting(GameObject root, SettingDefinition setting)
    {
        ChatSettingsBinder binder = root.GetComponentInChildren<ChatSettingsBinder>(true);
        if (binder == null)
        {
            report.Add("WARNING: Prefab_Player has no ChatSettingsBinder, so the Chat bubbles setting does nothing.");
            return;
        }
        SetObject(binder, "chatBubbles", setting);
        report.Add("Connected the Chat bubbles setting to ChatSettingsBinder.");
    }

    private void SetObject(Object component, string field, Object value)
    {
        SerializedObject fields = new SerializedObject(component);
        writer.SetObject(fields, field, value);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void SetLayer(Transform target, int layer)
    {
        foreach (Transform child in target.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
    }
}

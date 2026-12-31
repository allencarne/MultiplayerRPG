using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Small building blocks the chat setup tool shares: fixed-size themed text,
/// kit button labels, stretched placements, icon import settings and prefab lookups.
/// </summary>
public class ChatToolParts
{
    public const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    public const string ChatPrefabFolder = "Assets/Prefabs/UI/Chat";
    public const string DesktopChatPath = ChatPrefabFolder + "/Prefab_UI_ChatWindow.prefab";
    public const string MobileChatPath = ChatPrefabFolder + "/Prefab_UI_ChatMobile.prefab";
    public const string ChatDataFolder = "Assets/ScriptableObjects/UI/Chat";
    public const string LibraryPath = ChatDataFolder + "/ChatCategoryLibrary.asset";
    public const string WordListPath = ChatDataFolder + "/ChatWordList.asset";
    public const string IconSettingsSource = "Assets/Art/UI/Map/Smooth/Spr_UI_Map_Button_ResetSize.png";

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;

    public ChatToolParts(UIKitElements kit, SerializedFieldWriter writer)
    {
        this.kit = kit;
        this.writer = writer;
    }

    public UIKitElements Kit => kit;
    public SerializedFieldWriter Writer => writer;

    /// <summary>Themed font and colour, but a size of its own: chat sets its text size from the settings.</summary>
    public void FixText(TMP_Text text, UITextStyleRole styleRole, UITextColorRole colorRole, bool appliesColor, float size)
    {
        kit.ThemeText(text, styleRole, colorRole, appliesColor);
        SerializedObject themed = new SerializedObject(text.GetComponent<ThemedText>());
        writer.SetBool(themed, "applySize", false);
        themed.ApplyModifiedPropertiesWithoutUndo();
        text.fontSize = size;
        kit.Record(text);
    }

    public TMP_Text Text(Transform parent, string objectName, string value, UITextColorRole colorRole, float size, TextAlignmentOptions alignment)
    {
        TMP_Text text = kit.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value, UITextStyleRole.Small, colorRole, alignment);
        FixText(text, UITextStyleRole.Small, colorRole, true, size);
        return text;
    }

    public Button Button(Transform parent, string objectName, string label, float textSize)
    {
        Button button = kit.Kit(UIKitPrefabFactory.ButtonName, parent, objectName).GetComponent<Button>();
        Label(button.transform, label, UITextColorRole.Primary, true, textSize);
        return button;
    }

    public TMP_Text Label(Transform button, string value, UITextColorRole colorRole, bool appliesColor, float size)
    {
        TMP_Text label = button.Find("Label").GetComponent<TMP_Text>();
        FixText(label, UITextStyleRole.Small, colorRole, appliesColor, size);
        label.text = value;
        return label;
    }

    public void StretchTop(Transform target, float left, float right, float top, float height)
    {
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
        kit.Record(rect);
    }

    public void StretchBottom(Transform target, float left, float right, float bottom, float height)
    {
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
        kit.Record(rect);
    }

    /// <summary>Full height, a fixed width, against the left or right edge of its parent.</summary>
    public void StretchSide(Transform target, bool isLeft, float inset, float width)
    {
        RectTransform rect = (RectTransform)target;
        float x = isLeft ? 0f : 1f;
        rect.anchorMin = new Vector2(x, 0f);
        rect.anchorMax = new Vector2(x, 1f);
        rect.pivot = new Vector2(x, 0.5f);
        rect.anchoredPosition = new Vector2(isLeft ? inset : -inset, 0f);
        rect.sizeDelta = new Vector2(width, 0f);
        kit.Record(rect);
    }

    public void SetObject(Object component, string field, Object value)
    {
        SerializedObject fields = new SerializedObject(component);
        writer.SetObject(fields, field, value);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Gives a new icon the same import settings as an icon that already looks right, then loads it as a sprite.</summary>
    public Sprite ImportIcon(string path, List<string> report)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter source = AssetImporter.GetAtPath(IconSettingsSource) as TextureImporter;
        TextureImporter icon = AssetImporter.GetAtPath(path) as TextureImporter;
        if (icon == null)
        {
            report.Add($"FAILED: {path} wasn't found.");
            return null;
        }
        if (source != null)
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            source.ReadTextureSettings(settings);
            icon.SetTextureSettings(settings);
            icon.textureCompression = source.textureCompression;
            icon.SaveAndReimport();
            report.Add($"Imported {path} as a sprite, like the reset size icon.");
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public bool TryFindHud(GameObject playerRoot, string fieldName, out PlayerUI playerUI, out GameObject hud, List<string> report)
    {
        hud = null;
        playerUI = playerRoot.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null)
        {
            report.Add("FAILED: Prefab_Player has no PlayerUI.");
            return false;
        }
        SerializedProperty field = new SerializedObject(playerUI).FindProperty(fieldName);
        hud = field != null ? field.objectReferenceValue as GameObject : null;
        if (hud != null) return true;
        report.Add($"FAILED: PlayerUI's {fieldName} field is empty.");
        return false;
    }
}

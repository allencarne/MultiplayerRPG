using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME tool for the mobile HUD re-layout (MOBA-style: minimap and chat top left, menu and tracker
/// top right, loot log top centre, joystick bottom left, attack button in the corner with the skills in
/// an arc). Delete this and its editor once it has been run and checked.
/// Only ___HUD_M on Prefab_Player changes; the desktop HUD is left alone. It: masks the six skill
/// buttons to circles with a ring, gives Roll, Interact and Pickup glyph icons in the potion style,
/// removes the Zoom In/Out buttons (pinch zoom replaces them), and moves and resizes everything.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Mobile HUD Migration (one-time)")]
public class MobileHudMigration : ScriptableObject
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string GlyphFolder = "Assets/Art/UI/Mobile Actions/";
    private const string CirclePath = "Assets/Art/Icons/Skill Icons/Spr_Icon_Skill_Consumable_Blank.png";
    private const string RingPath = "Assets/Art/Icons/Skill Icons/Spr_Icon_Skill_Consumable_Transparent.png";
    private const string MobileHudName = "___HUD_M";
    private const string SkillBarName = "Skill Bar Mobile";
    private const string MaskName = "Round Mask";
    private const string IconName = "Icon";
    private const string RingName = "Ring";
    private const string GlyphName = "IMG_Glyph";
    private const int GlyphPixelsPerUnit = 16;

    [Serializable]
    private struct Placement
    {
        public string name;
        [Tooltip("Centre, from the bottom-right corner (skill bar buttons) in UI pixels.")]
        public Vector2 position;
        public float size;

        public Placement(string name, float x, float y, float size)
        {
            this.name = name;
            position = new Vector2(x, y);
            this.size = size;
        }
    }

    [Header("Colours")]
    [Tooltip("The potion and food slots' circle frame colour.")]
    [SerializeField] private Color ringColor = new Color(0.7725f, 0.8824f, 0.6471f, 1f);
    [Tooltip("Behind the Roll, Interact and Pickup glyphs (the potion slot's dark disc).")]
    [SerializeField] private Color discColor = new Color(0.145f, 0.145f, 0.145f, 1f);
    [SerializeField] private Color glyphColor = new Color(0.78f, 0.78f, 0.78f, 1f);

    [Header("Bottom-right buttons (x from the right edge, y from the bottom)")]
    [SerializeField] private Placement[] buttons =
    {
        new Placement("Basic", 66f, 66f, 72f),
        new Placement("Offensive", 148f, 48.5f, 46f),
        new Placement("Mobility", 140f, 105f, 46f),
        new Placement("Defensive", 99f, 143f, 46f),
        new Placement("Utility", 43f, 147f, 46f),
        new Placement("Ultimate", 161f, 168f, 50f),
        new Placement("Potion", 99f, 193f, 38f),
        new Placement("Food", 43f, 193f, 38f),
        new Placement("Roll", 206f, 30f, 42f),
        new Placement("Interact", 254f, 28f, 38f),
        new Placement("Pickup", 298f, 28f, 38f),
    };

    [Header("Joystick (from the bottom-left corner)")]
    [SerializeField] private Vector2 stickPosition = new Vector2(100f, 95f);
    [SerializeField] private float stickSize = 110f;
    [Tooltip("How far the knob travels, in UI pixels. Half the stick size feels right.")]
    [SerializeField] private float stickTravel = 55f;

    [Header("Panels")]
    [Tooltip("Tracker's top-right corner, from the screen's top-right corner.")]
    [SerializeField] private Vector2 trackerCorner = new Vector2(-8f, -46f);
    [SerializeField] private float trackerWidth = 172f;
    [Tooltip("Newest loot line, from the top centre. The names hang to the left of the icon.")]
    [SerializeField] private Vector2 lootLogPosition = new Vector2(50f, -108f);
    [SerializeField] private Vector2 chatPreviewSize = new Vector2(220f, 26f);
    [Tooltip("Chat preview's top-left corner, from the minimap's bottom-left corner.")]
    [SerializeField] private Vector2 chatOffset = new Vector2(2f, -4f);

    private readonly StringBuilder report = new StringBuilder();
    private Sprite circle;
    private Sprite ring;

    public void Run()
    {
        report.Clear();
        ImportGlyphs();
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
        ring = AssetDatabase.LoadAssetAtPath<Sprite>(RingPath);
        if (circle == null || ring == null)
        {
            EditorUtility.DisplayDialog("Mobile HUD Migration", "Missing the circle or ring sprite:\n" + CirclePath + "\n" + RingPath, "OK");
            return;
        }
        MigratePlayerPrefab();
        EditorUtility.DisplayDialog("Mobile HUD Migration", report.ToString(), "OK");
    }

    // Pixel-art import like the potion art, so the 24 px glyphs stay crisp when scaled up.
    private void ImportGlyphs()
    {
        AssetDatabase.Refresh();
        foreach (string action in new[] { "Roll", "Interact", "Pickup" })
        {
            string path = GlyphPath(action);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                report.AppendLine("Glyph MISSING: " + path);
                continue;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.spritePixelsPerUnit = GlyphPixelsPerUnit;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        report.AppendLine("Glyphs: imported as point-filtered sprites.");
    }

    private string GlyphPath(string action) => GlyphFolder + "Spr_Icon_MobileAction_" + action + ".png";

    private void MigratePlayerPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            Transform hud = FindDeep(root.transform, MobileHudName);
            Transform skillBar = hud != null ? FindChild(hud, SkillBarName) : null;
            if (skillBar == null)
            {
                report.AppendLine("Player prefab: no " + MobileHudName + "/" + SkillBarName + " found. Nothing changed.");
                return;
            }
            MigrateSkillBar(skillBar);
            MigratePanels(hud);
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool isSaved);
            report.AppendLine(isSaved ? "Player prefab: saved." : "Player prefab: FAILED to save.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void MigrateSkillBar(Transform skillBar)
    {
        foreach (SkillSlotView slot in skillBar.GetComponentsInChildren<SkillSlotView>(true)) MakeRound(slot);
        foreach (string action in new[] { "Roll", "Interact", "Pickup" }) MakeActionButton(FindChild(skillBar, action), action);
        RemoveChild(skillBar, "Zoom In");
        RemoveChild(skillBar, "Zoom Out");
        foreach (Placement placement in buttons) Place(FindChild(skillBar, placement.name), placement);
        PlaceStick(FindChild(skillBar, "Stick"));
    }

    // The square icon moves into a circular mask with everything drawn on it (sweep, tint, flash, lock),
    // so all of it is clipped alike. The button itself stays the touch area, and the aim stick stays
    // outside the mask because it is wider than the button.
    private void MakeRound(SkillSlotView slot)
    {
        Transform button = slot.transform;
        if (FindOptional(button, MaskName) != null)
        {
            report.AppendLine(button.name + ": already round, skipped.");
            return;
        }
        Image touchArea = button.GetComponent<Image>();
        if (touchArea == null)
        {
            report.AppendLine(button.name + ": no Image on the button, skipped.");
            return;
        }

        RectTransform mask = CreateImage(MaskName, button, circle, touchArea.color, 0).rectTransform;
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        Image icon = CreateImage(IconName, mask, touchArea.sprite, Color.white, 0);
        icon.enabled = false; // SkillSlotView turns it on once it has a skill to show.
        MoveInto(button, mask, "Slot Overlay");
        MoveInto(button, mask, "Text (TMP)");
        MoveInto(button, mask, "Lock");
        CreateImage(RingName, button, ring, ringColor, 1);

        touchArea.sprite = null;
        touchArea.color = Color.clear; // Still catches taps and aiming; draws nothing.
        SetIcon(slot, icon);
        report.AppendLine(button.name + ": masked to a circle with a ring.");
    }

    private void SetIcon(SkillSlotView slot, Image icon)
    {
        SerializedObject serialized = new SerializedObject(slot);
        SerializedProperty property = serialized.FindProperty("icon");
        if (property == null)
        {
            report.AppendLine(slot.name + ": SkillSlotView has no 'icon' field. Was it renamed?");
            return;
        }
        property.objectReferenceValue = icon;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Built like the potion slot: dark disc, glyph, green ring. The text label is kept but turned off.
    private void MakeActionButton(Transform button, string action)
    {
        if (button == null) return;
        if (FindOptional(button, GlyphName) != null)
        {
            report.AppendLine(action + ": already has its icon, skipped.");
            return;
        }
        Sprite glyph = AssetDatabase.LoadAssetAtPath<Sprite>(GlyphPath(action));
        Image disc = button.GetComponent<Image>();
        if (glyph == null || disc == null)
        {
            report.AppendLine(action + ": missing its glyph sprite or Image, skipped.");
            return;
        }
        disc.sprite = circle;
        disc.color = discColor;
        CreateImage(GlyphName, button, glyph, glyphColor, -1);
        CreateImage(RingName, button, ring, ringColor, -1);
        Transform label = FindOptional(button, "Text (TMP)");
        if (label != null) label.gameObject.SetActive(false);
        report.AppendLine(action + ": potion-style icon added, text label turned off.");
    }

    private void MigratePanels(Transform hud)
    {
        MoveTracker(FindChild(hud, "Tracker"));
        MoveLootLog(FindChild(hud, "LootLog"));
        MoveChatUnderMinimap(hud, FindChild(hud, "Minimap"));
    }

    private void MoveTracker(Transform tracker)
    {
        if (tracker == null) return;
        RectTransform rect = (RectTransform)tracker;
        SetAnchors(rect, new Vector2(1f, 1f), new Vector2(1f, 1f));
        rect.anchoredPosition = trackerCorner;
        rect.sizeDelta = new Vector2(trackerWidth, rect.sizeDelta.y);
        report.AppendLine("Tracker: top right, under the menu bar.");
    }

    private void MoveLootLog(Transform lootLog)
    {
        if (lootLog == null) return;
        RectTransform rect = (RectTransform)lootLog;
        Vector2 size = rect.sizeDelta;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = lootLogPosition;
        report.AppendLine("Loot log: top centre.");
    }

    private void MoveChatUnderMinimap(Transform hud, Transform minimap)
    {
        ChatMobileToggle chat = hud.GetComponentInChildren<ChatMobileToggle>(true);
        Transform preview = chat != null ? FindChild(chat.transform, "Preview") : null;
        if (preview == null || minimap == null)
        {
            report.AppendLine("Chat: mobile chat Preview or Minimap not found, not moved.");
            return;
        }
        RectTransform previewRect = (RectTransform)preview;
        SetAnchors(previewRect, new Vector2(0f, 1f), new Vector2(0f, 1f));
        previewRect.sizeDelta = chatPreviewSize;
        RectTransform minimapRect = (RectTransform)minimap;
        previewRect.anchoredPosition = new Vector2(MinimapLeft(minimapRect), MinimapBottom(minimapRect)) + chatOffset;

        UIPlaceBelow follow = minimap.GetComponent<UIPlaceBelow>();
        if (follow == null) follow = minimap.gameObject.AddComponent<UIPlaceBelow>();
        SerializedObject serialized = new SerializedObject(follow);
        serialized.FindProperty("follower").objectReferenceValue = previewRect;
        serialized.FindProperty("offset").vector2Value = chatOffset;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Chat: preview under the minimap; UIPlaceBelow on the minimap keeps it there.");
    }

    // The minimap is anchored to the top-left corner, so its edges come straight from its rect.
    private float MinimapLeft(RectTransform minimap) => minimap.anchoredPosition.x - minimap.pivot.x * minimap.sizeDelta.x;

    private float MinimapBottom(RectTransform minimap) => minimap.anchoredPosition.y - minimap.pivot.y * minimap.sizeDelta.y;

    private void Place(Transform button, Placement placement)
    {
        if (button == null) return;
        RectTransform rect = (RectTransform)button;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-placement.position.x, placement.position.y);
        Resize(rect, placement.size);
    }

    // Children drawn at the button's old size (the potion slot's layers) follow it to the new size.
    private void Resize(RectTransform rect, float size)
    {
        Vector2 oldSize = rect.sizeDelta;
        Vector2 newSize = new Vector2(size, size);
        rect.sizeDelta = newSize;
        foreach (Transform child in rect)
        {
            RectTransform childRect = (RectTransform)child;
            if (childRect.anchorMin == childRect.anchorMax && childRect.sizeDelta == oldSize) childRect.sizeDelta = newSize;
        }
    }

    private void PlaceStick(Transform stick)
    {
        if (stick == null) return;
        RectTransform rect = (RectTransform)stick;
        rect.anchoredPosition = stickPosition;
        rect.sizeDelta = new Vector2(stickSize, stickSize);
        foreach (MonoBehaviour behaviour in stick.GetComponents<MonoBehaviour>())
        {
            SerializedObject serialized = new SerializedObject(behaviour);
            SerializedProperty travel = serialized.FindProperty("m_MovementRange");
            if (travel == null) continue;
            travel.floatValue = stickTravel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        report.AppendLine("Joystick: bigger, bottom left.");
    }

    private Image CreateImage(string name, Transform parent, Sprite sprite, Color color, int siblingIndex)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        if (siblingIndex >= 0) rect.SetSiblingIndex(siblingIndex);
        Image image = child.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void MoveInto(Transform from, Transform into, string childName)
    {
        Transform child = FindOptional(from, childName);
        if (child != null) child.SetParent(into, false);
    }

    private void RemoveChild(Transform parent, string childName)
    {
        Transform child = FindOptional(parent, childName);
        if (child == null) return;
        DestroyImmediate(child.gameObject);
        report.AppendLine(childName + ": removed (pinch zoom replaces it).");
    }

    private void SetAnchors(RectTransform rect, Vector2 anchor, Vector2 pivot)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
    }

    private Transform FindChild(Transform parent, string childName)
    {
        Transform child = FindOptional(parent, childName);
        if (child == null) report.AppendLine("Not found: " + parent.name + "/" + childName);
        return child;
    }

    // For parts that are only on some buttons, or only there after a first run.
    private Transform FindOptional(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
        }
        return null;
    }

    private Transform FindDeep(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform found = FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}

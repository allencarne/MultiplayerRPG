using System;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME tool for the mobile HUD re-layout (MOBA-style: minimap top left with chat under it and the
/// loot log beside it, menu and tracker top right, joystick bottom left, attack button in the corner
/// with the skills in an arc). Delete this and its editor once it has been run and checked.
/// Only ___HUD_M on Prefab_Player changes (plus the mobile chat prefab's icon side and a mirrored loot
/// line variant); the desktop HUD is left alone. Safe to run again: each step checks what is already
/// done, so a second run brings a HUD from the first version of this tool up to date.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Mobile HUD Migration (one-time)")]
public class MobileHudMigration : ScriptableObject
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string ChatPrefabPath = "Assets/Prefabs/UI/Chat/Prefab_UI_ChatMobile.prefab";
    private const string RowPrefabPath = "Assets/Prefabs/UI/LootLog/Prefab_UI_LootItem.prefab";
    private const string RowNameRightPath = "Assets/Prefabs/UI/LootLog/Prefab_UI_LootItem_NameRight.prefab";
    private const string ActionGlyphFolder = "Assets/Art/UI/Mobile Actions/";
    private const string SkillIconFolder = "Assets/Art/Icons/Skill Icons/";
    private const string StickBasePath = "Assets/Art/UI/Joystick/Spr_UI_Joystick_Base.png";
    private const string StickKnobPath = "Assets/Art/UI/Joystick/Spr_UI_Joystick_Knob.png";
    private const string CirclePath = SkillIconFolder + "Spr_Icon_Skill_Consumable_Blank.png";
    private const string MobileHudName = "___HUD_M";
    private const string SkillBarName = "Skill Bar Mobile";
    private const string MaskName = "Round Mask";
    private const string IconName = "Icon";
    private const string RingName = "Ring";
    private const string GlyphName = "IMG_Glyph";
    private const string PlaceholderName = "IMG_Background";
    private const string LabelName = "Text (TMP)";
    private const string StickBaseName = "Stick Base";
    private const string KnobName = "Knob";
    private const int PixelArtPixelsPerUnit = 16;

    // The white body of the padlock in Spr_Icon_Skill_Active_Locked (24 px): columns 5-17, rows 2-12 from
    // the bottom. The unlock level sits inside it.
    private const float LockBodyLeft = 5f / 24f;
    private const float LockBodyRight = 18f / 24f;
    private const float LockBodyBottom = 2f / 24f;
    private const float LockBodyTop = 13f / 24f;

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
    [Tooltip("The dark disc behind every round button, as on the potion and food slots.")]
    [SerializeField] private Color discColor = new Color(0.145f, 0.145f, 0.145f, 1f);
    [Tooltip("Roll, Interact and Pickup glyphs.")]
    [SerializeField] private Color glyphColor = new Color(0.78f, 0.78f, 0.78f, 1f);
    [Tooltip("The faint glyph an empty skill slot shows, like an empty potion slot.")]
    [SerializeField] private Color placeholderColor = new Color(0.431f, 0.431f, 0.431f, 1f);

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
    [Tooltip("Where a thumb can grab the stick. Invisible; the knob and base are what's drawn.")]
    [SerializeField] private float stickTouchSize = 110f;
    [SerializeField] private float stickBaseSize = 160f;
    [SerializeField] private float knobSize = 52f;
    [Tooltip("How far the knob travels from the centre, in UI pixels. Keeps the knob inside the base.")]
    [SerializeField] private float knobTravel = 50f;
    [SerializeField] private Color stickBaseColor = Color.white;
    [SerializeField] private Color knobColor = Color.white;

    [Header("Panels")]
    [Tooltip("Tracker's top-right corner, from the screen's top-right corner.")]
    [SerializeField] private Vector2 trackerCorner = new Vector2(-8f, -46f);
    [SerializeField] private float trackerWidth = 172f;
    [Tooltip("Gap between the minimap and the chat preview under it. The preview is as wide as the minimap.")]
    [SerializeField] private float chatGap = 4f;
    [SerializeField] private float chatPreviewHeight = 26f;
    [Tooltip("Newest loot line's top-left corner, from the minimap's top-right corner. Older lines stack above it.")]
    [SerializeField] private Vector2 lootLogOffset = new Vector2(4f, -74f);

    private readonly string[] actions = { "Roll", "Interact", "Pickup" };
    private readonly string[] skillSlots = { "Basic", "Offensive", "Mobility", "Defensive", "Utility", "Ultimate" };
    private readonly StringBuilder report = new StringBuilder();
    private Sprite circle;

    public void Run()
    {
        report.Clear();
        ImportPixelArt();
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
        if (circle == null)
        {
            EditorUtility.DisplayDialog("Mobile HUD Migration", "Missing the circle sprite: " + CirclePath, "OK");
            return;
        }
        LootLogRow nameRightRow = EnsureNameRightRow();
        FlipChatIcon();
        MigratePlayerPrefab(nameRightRow);
        EditorUtility.DisplayDialog("Mobile HUD Migration", report.ToString(), "OK");
    }

    // Pixel-art import like the potion art, so the small sprites stay crisp when scaled up.
    private void ImportPixelArt()
    {
        AssetDatabase.Refresh();
        foreach (string path in PixelArtPaths())
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                report.AppendLine("Sprite MISSING: " + path);
                continue;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.spritePixelsPerUnit = PixelArtPixelsPerUnit;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        report.AppendLine("Sprites: imported as point-filtered pixel art.");
    }

    private string[] PixelArtPaths()
    {
        string[] paths = new string[actions.Length + skillSlots.Length + 2];
        int next = 0;
        foreach (string action in actions) paths[next++] = ActionGlyphPath(action);
        foreach (string slot in skillSlots) paths[next++] = SkillGlyphPath(slot);
        paths[next++] = StickBasePath;
        paths[next] = StickKnobPath;
        return paths;
    }

    private string ActionGlyphPath(string action) => ActionGlyphFolder + "Spr_Icon_MobileAction_" + action + ".png";

    private string SkillGlyphPath(string slot) => SkillIconFolder + "Spr_Icon_Skill_Slot_" + slot + ".png";

    // The desktop log sits on the right edge, so its names hang left of the icon. The mobile log sits
    // beside the minimap, so it gets a variant with the name to the right.
    private LootLogRow EnsureNameRightRow()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(RowNameRightPath);
        if (existing != null) return existing.GetComponent<LootLogRow>();

        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
        if (basePrefab == null)
        {
            report.AppendLine("Loot line prefab not found: " + RowPrefabPath);
            return null;
        }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        try
        {
            FlipNameText(instance.transform);
            GameObject variant = PrefabUtility.SaveAsPrefabAsset(instance, RowNameRightPath);
            report.AppendLine(variant != null ? "Loot line: name-on-the-right variant created." : "Loot line: FAILED to save the variant.");
            return variant != null ? variant.GetComponent<LootLogRow>() : null;
        }
        finally
        {
            DestroyImmediate(instance);
        }
    }

    private void FlipNameText(Transform row)
    {
        Transform content = FindChild(row, "Content");
        Transform nameText = content != null ? FindChild(content, "Name_Text") : null;
        if (nameText == null) return;
        RectTransform rect = (RectTransform)nameText;
        rect.anchoredPosition = new Vector2(Mathf.Abs(rect.anchoredPosition.x), rect.anchoredPosition.y);
        TMP_Text text = nameText.GetComponent<TMP_Text>();
        if (text != null) text.horizontalAlignment = HorizontalAlignmentOptions.Left;
    }

    // The chat icon moves to the preview's left end, and the two lines make room for it there.
    private void FlipChatIcon()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ChatPrefabPath);
        try
        {
            Transform preview = FindChild(root.transform, "Preview");
            if (preview == null) return;
            PlaceAt(FindChild(preview, "Chat Icon"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(3f, 0f));
            PlaceAt(FindChild(preview, "Whisper Badge"), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(5f, -3f));
            MirrorX(FindChild(preview, "Line 1"));
            MirrorX(FindChild(preview, "Line 2"));
            PrefabUtility.SaveAsPrefabAsset(root, ChatPrefabPath, out bool isSaved);
            report.AppendLine(isSaved ? "Chat prefab: icon on the left." : "Chat prefab: FAILED to save.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void MirrorX(Transform line)
    {
        if (line == null) return;
        RectTransform rect = (RectTransform)line;
        rect.anchoredPosition = new Vector2(Mathf.Abs(rect.anchoredPosition.x), rect.anchoredPosition.y);
    }

    private void MigratePlayerPrefab(LootLogRow nameRightRow)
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
            MigratePanels(hud, nameRightRow);
            DrawControlsOnTop(hud, skillBar);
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
        foreach (string action in actions) MakeActionButton(FindChild(skillBar, action), action);
        RemoveChild(skillBar, "Zoom In");
        RemoveChild(skillBar, "Zoom Out");
        foreach (Placement placement in buttons) Place(FindChild(skillBar, placement.name), placement);
        DressStick(skillBar, FindChild(skillBar, "Stick"));
    }

    // The square icon sits in a circular mask with everything drawn on it (sweep, tint, flash, lock), so
    // all of it is clipped alike. The button itself stays the touch area, and the aim stick stays outside
    // the mask because it is wider than the button. Looks like the potion slot: dark disc, no border.
    private void MakeRound(SkillSlotView slot)
    {
        Transform button = slot.transform;
        Transform mask = FindOptional(button, MaskName);
        if (mask == null) mask = CreateMask(slot);
        if (mask == null) return;

        RemoveChild(button, RingName);
        mask.GetComponent<Image>().color = discColor;
        AddPlaceholder(mask, button.name);
        HideChild(mask, LabelName); // The slot's name written over it; the placeholder glyph says it now.
        FitLockLabel(FindOptional(mask, "Lock"));
        report.AppendLine(button.name + ": round, no border, placeholder glyph, lock level centred.");
    }

    private Transform CreateMask(SkillSlotView slot)
    {
        Transform button = slot.transform;
        Image touchArea = button.GetComponent<Image>();
        if (touchArea == null)
        {
            report.AppendLine(button.name + ": no Image on the button, skipped.");
            return null;
        }

        RectTransform mask = CreateImage(MaskName, button, circle, discColor, 0).rectTransform;
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        Image icon = CreateImage(IconName, mask, touchArea.sprite, Color.white, 0);
        icon.enabled = false; // SkillSlotView turns it on once it has a skill to show.
        MoveInto(button, mask, "Slot Overlay");
        MoveInto(button, mask, LabelName);
        MoveInto(button, mask, "Lock");

        touchArea.sprite = null;
        touchArea.color = Color.clear; // Still catches taps and aiming; draws nothing.
        SetObjectField(slot, "icon", icon);
        return mask;
    }

    // Drawn under the skill icon, so it only shows while the slot is empty.
    private void AddPlaceholder(Transform mask, string slotName)
    {
        if (FindOptional(mask, PlaceholderName) != null) return;
        Sprite glyph = AssetDatabase.LoadAssetAtPath<Sprite>(SkillGlyphPath(slotName));
        if (glyph == null)
        {
            report.AppendLine(slotName + ": no placeholder glyph at " + SkillGlyphPath(slotName));
            return;
        }
        CreateImage(PlaceholderName, mask, glyph, placeholderColor, 0);
    }

    private void FitLockLabel(Transform lockGroup)
    {
        Transform label = lockGroup != null ? FindOptional(lockGroup, LabelName) : null;
        if (label == null) return;
        RectTransform rect = (RectTransform)label;
        rect.anchorMin = new Vector2(LockBodyLeft, LockBodyBottom);
        rect.anchorMax = new Vector2(LockBodyRight, LockBodyTop);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Built like the potion slot: dark disc and glyph, no border. The text label is kept but turned off.
    private void MakeActionButton(Transform button, string action)
    {
        if (button == null) return;
        RemoveChild(button, RingName);
        if (FindOptional(button, GlyphName) != null)
        {
            report.AppendLine(action + ": icon already there, border removed.");
            return;
        }
        Sprite glyph = AssetDatabase.LoadAssetAtPath<Sprite>(ActionGlyphPath(action));
        Image disc = button.GetComponent<Image>();
        if (glyph == null || disc == null)
        {
            report.AppendLine(action + ": missing its glyph sprite or Image, skipped.");
            return;
        }
        disc.sprite = circle;
        disc.color = discColor;
        CreateImage(GlyphName, button, glyph, glyphColor, -1);
        HideChild(button, LabelName);
        report.AppendLine(action + ": potion-style icon added, text label turned off.");
    }

    // The stick object stays the (invisible) touch area and moves; a knob drawn on it moves with it,
    // over a base ring with direction chevrons that stays put.
    private void DressStick(Transform skillBar, Transform stick)
    {
        if (stick == null) return;
        Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StickBasePath);
        Sprite knobSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StickKnobPath);
        if (baseSprite == null || knobSprite == null)
        {
            report.AppendLine("Joystick: base or knob sprite missing, left as it was.");
            return;
        }

        RectTransform stickRect = (RectTransform)stick;
        SetCentered(stickRect, Vector2.zero, stickPosition, stickTouchSize);
        Image touchArea = stick.GetComponent<Image>();
        if (touchArea != null) touchArea.color = Color.clear;
        SetStickTravel(stick);

        Transform knob = FindOptional(stick, KnobName);
        if (knob == null) knob = CreateImage(KnobName, stick, knobSprite, knobColor, -1).transform;
        SetCentered((RectTransform)knob, new Vector2(0.5f, 0.5f), Vector2.zero, knobSize);

        Transform stickBase = FindOptional(skillBar, StickBaseName);
        if (stickBase == null) stickBase = CreateImage(StickBaseName, skillBar, baseSprite, stickBaseColor, -1).transform;
        SetCentered((RectTransform)stickBase, Vector2.zero, stickPosition, stickBaseSize);
        stickBase.SetSiblingIndex(stick.GetSiblingIndex()); // Just under the stick.
        report.AppendLine("Joystick: base ring with chevrons, smaller knob, same touch area.");
    }

    private void SetStickTravel(Transform stick)
    {
        foreach (MonoBehaviour behaviour in stick.GetComponents<MonoBehaviour>())
        {
            SerializedObject serialized = new SerializedObject(behaviour);
            SerializedProperty travel = serialized.FindProperty("m_MovementRange");
            if (travel == null) continue;
            travel.floatValue = knobTravel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private void MigratePanels(Transform hud, LootLogRow nameRightRow)
    {
        MoveTracker(FindChild(hud, "Tracker"));
        Transform minimap = FindChild(hud, "Minimap");
        if (minimap == null) return;
        PlaceChat(hud, (RectTransform)minimap);
        PlaceLootLog(FindChild(hud, "LootLog"), (RectTransform)minimap, nameRightRow);
    }

    private void MoveTracker(Transform tracker)
    {
        if (tracker == null) return;
        RectTransform rect = (RectTransform)tracker;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = trackerCorner;
        rect.sizeDelta = new Vector2(trackerWidth, rect.sizeDelta.y);
        report.AppendLine("Tracker: top right, under the menu bar.");
    }

    private void PlaceChat(Transform hud, RectTransform minimap)
    {
        ChatMobileToggle chat = hud.GetComponentInChildren<ChatMobileToggle>(true);
        Transform preview = chat != null ? FindChild(chat.transform, "Preview") : null;
        if (preview == null)
        {
            report.AppendLine("Chat: mobile chat Preview not found, not moved.");
            return;
        }
        RectTransform rect = (RectTransform)preview;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(minimap.sizeDelta.x, chatPreviewHeight);
        rect.anchoredPosition = new Vector2(MinimapLeft(minimap), MinimapTop(minimap) - minimap.sizeDelta.y - chatGap);
        SetFollower(minimap, rect, UIPlaceBelow.Side.Below, new Vector2(0f, -chatGap), true);
        report.AppendLine("Chat: preview under the minimap, as wide as it.");
    }

    private void PlaceLootLog(Transform lootLog, RectTransform minimap, LootLogRow nameRightRow)
    {
        if (lootLog == null) return;
        RectTransform rect = (RectTransform)lootLog;
        Vector2 size = rect.sizeDelta;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        float minimapRight = MinimapLeft(minimap) + minimap.sizeDelta.x;
        rect.anchoredPosition = new Vector2(minimapRight + lootLogOffset.x + size.x * 0.5f, MinimapTop(minimap) + lootLogOffset.y - size.y * 0.5f);
        SetFollower(minimap, rect, UIPlaceBelow.Side.Right, lootLogOffset, false);
        if (nameRightRow != null) SetObjectField(lootLog.GetComponent<LootLog>(), "rowPrefab", nameRightRow);
        report.AppendLine("Loot log: right of the minimap, icon left and name right.");
    }

    // One UIPlaceBelow per follower on the minimap: reuses the one already keeping this follower.
    private void SetFollower(RectTransform minimap, RectTransform follower, UIPlaceBelow.Side side, Vector2 offset, bool matchWidth)
    {
        UIPlaceBelow keeper = null;
        foreach (UIPlaceBelow candidate in minimap.GetComponents<UIPlaceBelow>())
        {
            if (new SerializedObject(candidate).FindProperty("follower").objectReferenceValue == follower) keeper = candidate;
        }
        if (keeper == null) keeper = minimap.gameObject.AddComponent<UIPlaceBelow>();

        SerializedObject serialized = new SerializedObject(keeper);
        serialized.FindProperty("follower").objectReferenceValue = follower;
        serialized.FindProperty("side").enumValueIndex = (int)side;
        serialized.FindProperty("offset").vector2Value = offset;
        serialized.FindProperty("matchWidth").boolValue = matchWidth;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // The minimap is anchored to the top-left corner, so its edges come straight from its rect.
    private float MinimapLeft(RectTransform minimap) => minimap.anchoredPosition.x - minimap.pivot.x * minimap.sizeDelta.x;

    private float MinimapTop(RectTransform minimap) => minimap.anchoredPosition.y + (1f - minimap.pivot.y) * minimap.sizeDelta.y;

    // Later siblings draw on top and get touches first, so the controls go above the tracker, minimap
    // and loot log. The chat stays above them, so its opened window isn't covered by the joystick, and
    // so does anything after it (the notification callout).
    private void DrawControlsOnTop(Transform hud, Transform skillBar)
    {
        ChatMobileToggle chat = hud.GetComponentInChildren<ChatMobileToggle>(true);
        if (chat == null || chat.transform.parent != hud)
        {
            skillBar.SetAsLastSibling();
            report.AppendLine("Draw order: controls on top of everything (mobile chat not found directly under the HUD).");
            return;
        }
        int target = chat.transform.GetSiblingIndex();
        if (skillBar.GetSiblingIndex() < target) target--;
        skillBar.SetSiblingIndex(target);
        report.AppendLine("Draw order: controls above the tracker, minimap and loot log; chat window still above them.");
    }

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

    private void SetCentered(RectTransform rect, Vector2 anchor, Vector2 position, float size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);
    }

    private void PlaceAt(Transform child, Vector2 anchor, Vector2 pivot, Vector2 position)
    {
        if (child == null) return;
        RectTransform rect = (RectTransform)child;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
    }

    private void SetObjectField(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        if (target == null) return;
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
        {
            report.AppendLine(target.name + ": no '" + field + "' field. Was it renamed?");
            return;
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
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

    private void HideChild(Transform parent, string childName)
    {
        Transform child = FindOptional(parent, childName);
        if (child != null) child.gameObject.SetActive(false);
    }

    private void RemoveChild(Transform parent, string childName)
    {
        Transform child = FindOptional(parent, childName);
        if (child == null) return;
        DestroyImmediate(child.gameObject);
        report.AppendLine(parent.name + "/" + childName + ": removed.");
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

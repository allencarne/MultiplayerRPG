using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Part of the one-time Skill Bar Tool: builds one slot's new parts and its slot view. Keeps the icon,
/// the padlock and the cooldown text already in the prefab (moved, not rebuilt), adds a tint, a radial
/// sweep and a flash over the icon, and on desktop a themed frame and a key label under the slot.
/// </summary>
public class SkillSlotBuilder
{
    public const string TextPrefab = "Prefab_UI_Kit_Text";
    public const string SmallTextPrefab = "Prefab_UI_Kit_Text_Small";
    private const string OverlayName = "Slot Overlay";
    private const string BuiltInSprite = "UI/Skin/UISprite.psd";

    private readonly UIKitElements elements;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly InputGlyphSet glyphs;
    private readonly Dictionary<string, InputActionReference> actions;
    private readonly SkillBarBuildSettings settings;
    private readonly List<string> report;

    public SkillSlotBuilder(UIKitElements elements, UIPolishFactory polish, SerializedFieldWriter writer, InputGlyphSet glyphs,
        Dictionary<string, InputActionReference> actions, SkillBarBuildSettings settings, List<string> report)
    {
        this.elements = elements;
        this.polish = polish;
        this.writer = writer;
        this.glyphs = glyphs;
        this.actions = actions;
        this.settings = settings;
        this.report = report;
    }

    // ---- Skill slots ----

    public SkillSlotView BuildSkillSlot(Transform slot, ActiveSkillData.SkillType type, bool isDesktop, InputSchemeSource scheme, Transform legacy)
    {
        if (slot.TryGetComponent(out SkillSlotView existing))
        {
            report.Add($"Kept {slot.name} (already built).");
            return existing;
        }

        // Desktop slots hold the icon in a child; on mobile the slot itself is the icon (and the aim stick).
        Image icon = isDesktop ? FindImage(slot, "AB_" + type) : slot.GetComponent<Image>();
        if (icon == null)
        {
            report.Add($"{slot.name}: no icon image found. Skipped.");
            return null;
        }

        Transform black = slot.Find("Black");
        Transform padlock = slot.Find("Lock");
        Sprite fillSprite = FillSpriteFrom(black);
        RectTransform overlay = CreateOverlay(slot, icon, isDesktop);
        Image tint = OverlayImage(overlay, "State Tint", fillSprite, Color.clear, false);
        Image sweep = CreateSweep(overlay, fillSprite);
        Image flash = OverlayImage(overlay, "Flash", fillSprite, new Color(1f, 1f, 1f, 0f), true);
        TMP_Text cooldown = TakeCooldownText(black != null ? black.Find("CoolDown") : null, overlay);
        // The overlay goes in just above the icon, so the padlock (after it) still draws on top.
        if (black != null) black.SetParent(legacy, false);

        // Bouncing the mobile slot would also move its aim stick, so there only the overlay bounces.
        UIPunch punch = polish.AddPunch(isDesktop ? slot.gameObject : overlay.gameObject, flash, UIPunchRole.Nudge);
        InputActionReference action = FindAction(type);
        if (isDesktop) DecorateDesktopSlot(slot, icon, action, scheme);

        SkillSlotView view = slot.gameObject.AddComponent<SkillSlotView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetEnum(fields, "slotType", (int)type);
        writer.SetObject(fields, "action", action);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "cooldownSweep", sweep);
        writer.SetObject(fields, "cooldownLabel", cooldown);
        writer.SetObject(fields, "stateTint", tint);
        writer.SetObject(fields, "lockGroup", padlock != null ? padlock.gameObject : null);
        writer.SetObject(fields, "lockLabel", padlock != null ? padlock.GetComponentInChildren<TMP_Text>(true) : null);
        writer.SetObject(fields, "punch", punch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Built {slot.name}{(padlock == null ? " (no Lock found, so no unlock level shows)" : "")}.");
        return view;
    }

    private RectTransform CreateOverlay(Transform slot, Image icon, bool isDesktop)
    {
        GameObject overlay = elements.Empty(OverlayName, slot);
        RectTransform rect = (RectTransform)overlay.transform;
        if (icon.transform == slot)
        {
            elements.Stretch(rect, 0f, 0f, 0f, 0f);
            rect.SetAsFirstSibling();
            return rect;
        }

        // Covers exactly what the icon covers, just above it.
        RectTransform iconRect = (RectTransform)icon.transform;
        elements.Place(rect, iconRect.anchorMin, iconRect.pivot, iconRect.anchoredPosition, iconRect.sizeDelta);
        rect.anchorMax = iconRect.anchorMax;
        rect.SetSiblingIndex(iconRect.GetSiblingIndex() + 1);
        return rect;
    }

    private Image CreateSweep(Transform overlay, Sprite sprite)
    {
        Image sweep = OverlayImage(overlay, "Cooldown Sweep", sprite, new Color(0f, 0f, 0f, 0.6f), false);
        MakeRadial(sweep);
        return sweep;
    }

    // Counter-clockwise fill from the top, so as the fill shrinks the dark wedge sweeps away clockwise.
    private void MakeRadial(Image image)
    {
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Top;
        image.fillClockwise = false;
        image.fillAmount = 1f;
    }

    private TMP_Text TakeCooldownText(Transform oldText, RectTransform overlay)
    {
        TMP_Text text = oldText != null ? oldText.GetComponent<TMP_Text>() : null;
        if (text == null)
        {
            text = elements.Text(TextPrefab, overlay, "Cooldown", string.Empty, UITextStyleRole.Number, UITextColorRole.Primary,
                TextAlignmentOptions.Center);
        }
        else text.transform.SetParent(overlay, false);

        text.gameObject.name = "Cooldown";
        text.text = string.Empty;
        text.raycastTarget = false;
        elements.Stretch(text, 0f, 0f, 0f, 0f);
        text.transform.SetAsLastSibling();
        KeepScriptColour(text);
        return text;
    }

    private void DecorateDesktopSlot(Transform slot, Image icon, InputActionReference action, InputSchemeSource scheme)
    {
        // The frame keeps taking pointer events, for the skill tooltip.
        elements.ThemeImage(slot.gameObject, UIImageRole.Slot, true);
        icon.raycastTarget = false;
        BuildKeyLabel(slot, action, scheme);
    }

    // ---- Potion and food ----

    public ConsumableSlotView BuildConsumableSlot(Transform slot, ConsumableSlotType type, bool isDesktop, InputSchemeSource scheme)
    {
        if (slot.TryGetComponent(out ConsumableSlotView existing))
        {
            report.Add($"Kept {slot.name} (already built).");
            return existing;
        }

        Image sweep = FindImage(slot, "IMG_Tint");
        TMP_Text cooldown = FindText(slot, "TXT_CoolDown");
        if (sweep == null || cooldown == null)
        {
            report.Add($"{slot.name}: no IMG_Tint or TXT_CoolDown found. Skipped.");
            return null;
        }

        // The old full-cover cooldown tint becomes the radial sweep.
        if (sweep.sprite == null) sweep.sprite = FillSpriteFrom(null);
        sweep.raycastTarget = false;
        MakeRadial(sweep);
        elements.Record(sweep);
        Image flash = CopyImage(sweep, "Flash", new Color(1f, 1f, 1f, 0f));
        cooldown.raycastTarget = false;
        KeepScriptColour(cooldown);
        UIPunch punch = polish.AddPunch(slot.gameObject, flash, UIPunchRole.Nudge);
        if (isDesktop) DecorateDesktopConsumable(slot, type, scheme);

        ConsumableSlotView view = slot.gameObject.AddComponent<ConsumableSlotView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetEnum(fields, "slotType", (int)type);
        writer.SetObject(fields, "icon", FindImage(slot, "IMG_Icon"));
        writer.SetObject(fields, "rarityBackground", FindImage(slot, "IMG_ItemBackground"));
        writer.SetObject(fields, "quality", FindImage(slot, "IMG_Quality"));
        writer.SetObject(fields, "amountLabel", FindText(slot, "Txt_Quantity"));
        writer.SetObject(fields, "cooldownSweep", sweep);
        writer.SetObject(fields, "cooldownLabel", cooldown);
        writer.SetObject(fields, "punch", punch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Built {slot.name}.");
        return view;
    }

    private void DecorateDesktopConsumable(Transform slot, ConsumableSlotType type, InputSchemeSource scheme)
    {
        Image frame = slot.GetComponent<Image>();
        elements.ThemeImage(slot.gameObject, UIImageRole.Slot, frame != null && frame.raycastTarget);
        BuildKeyLabel(slot, FindAction(type.ToString()), scheme);
    }

    // ---- Key labels ----

    // Key (InputKeyLabel, always on) > Key Cap (hidden when nothing is bound) > Glyph.
    private void BuildKeyLabel(Transform slot, InputActionReference action, InputSchemeSource scheme)
    {
        if (action == null || scheme == null || glyphs == null)
        {
            report.Add($"{slot.name}: no action, scheme source or glyph set, so no key label.");
            return;
        }

        GameObject key = elements.Empty("Key", slot);
        elements.Place(key.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, settings.KeyCapLift), settings.KeyCapSize);
        key.transform.SetAsLastSibling();
        GameObject cap = elements.Empty("Key Cap", key.transform);
        elements.Stretch(cap.transform, 0f, 0f, 0f, 0f);
        elements.ThemeImage(cap, UIImageRole.PanelInset, false);
        TMP_Text glyph = CreateGlyph(cap.transform, action);

        InputKeyLabel label = key.AddComponent<InputKeyLabel>();
        SerializedObject fields = new SerializedObject(label);
        writer.SetObject(fields, "scheme", scheme);
        writer.SetObject(fields, "glyphs", glyphs);
        writer.SetObject(fields, "action", action);
        writer.SetObject(fields, "label", glyph);
        writer.SetObject(fields, "keyCap", cap);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private TMP_Text CreateGlyph(Transform cap, InputActionReference action)
    {
        TMP_Text glyph = elements.Text(SmallTextPrefab, cap, "Glyph", string.Empty, UITextStyleRole.Small, UITextColorRole.Primary,
            TextAlignmentOptions.Center);
        elements.Stretch(glyph, 0f, 0f, 0f, 0f);
        SetThemedTextFlag(glyph, "applySize", false);
        glyph.fontSize = settings.GlyphFontSize;
        glyphs.PrepareLabel(glyph);
        // Shows the keyboard key in the Editor; the label follows the real device in play.
        glyph.text = glyphs.Describe(action.action, "Keyboard");
        elements.Record(glyph);
        return glyph;
    }

    // ---- Helpers ----

    private InputActionReference FindAction(ActiveSkillData.SkillType type)
    {
        // The actions asset spells it "Utlility Ability"; the fixed spelling wins if someone corrects it.
        if (type == ActiveSkillData.SkillType.Utility && actions.TryGetValue("Utility Ability", out InputActionReference fixedName)) return fixedName;
        return FindAction(type == ActiveSkillData.SkillType.Utility ? "Utlility Ability" : type + " Ability");
    }

    private InputActionReference FindAction(string actionName)
    {
        if (actions.TryGetValue(actionName, out InputActionReference action)) return action;
        report.Add($"No '{actionName}' action in the Player map.");
        return null;
    }

    private Image OverlayImage(Transform overlay, string objectName, Sprite sprite, Color color, bool isEnabled)
    {
        Image image = elements.Empty(objectName, overlay).AddComponent<Image>();
        elements.Stretch(image, 0f, 0f, 0f, 0f);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.enabled = isEnabled;
        return image;
    }

    private Image CopyImage(Image source, string objectName, Color color)
    {
        RectTransform sourceRect = (RectTransform)source.transform;
        Image image = elements.Empty(objectName, sourceRect.parent).AddComponent<Image>();
        RectTransform rect = (RectTransform)image.transform;
        elements.Place(rect, sourceRect.anchorMin, sourceRect.pivot, sourceRect.anchoredPosition, sourceRect.sizeDelta);
        rect.anchorMax = sourceRect.anchorMax;
        rect.SetSiblingIndex(sourceRect.GetSiblingIndex() + 1);
        image.sprite = source.sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // A filled image needs a sprite to fill; reuse the old overlay's, else Unity's built-in rounded square.
    private Sprite FillSpriteFrom(Transform oldOverlay)
    {
        Image image = oldOverlay != null ? oldOverlay.GetComponent<Image>() : null;
        if (image != null && image.sprite != null) return image.sprite;
        return AssetDatabase.GetBuiltinExtraResource<Sprite>(BuiltInSprite);
    }

    // SkillSlotView colours the cooldown number (alacrity, impede); the theme must not paint over it.
    private void KeepScriptColour(TMP_Text text) => SetThemedTextFlag(text, "applyColor", false);

    private void SetThemedTextFlag(TMP_Text text, string flag, bool value)
    {
        if (!text.TryGetComponent(out ThemedText themed)) return;
        SerializedObject fields = new SerializedObject(themed);
        writer.SetBool(fields, flag, value);
        fields.ApplyModifiedPropertiesWithoutUndo();
        elements.Record(themed);
    }

    private Image FindImage(Transform slot, string childName)
    {
        Transform child = slot.Find(childName);
        return child != null ? child.GetComponent<Image>() : null;
    }

    private TMP_Text FindText(Transform slot, string childName)
    {
        Transform child = slot.Find(childName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }
}

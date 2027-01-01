using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. In Prefab_Player: replaces the floating Attribute, Skill and Inventory buttons on
/// both HUDs with count badges on those menu icons and a callout that slides out under them, all fed
/// by a NotificationCenter on PlayerUI.
/// </summary>
public class NotificationHudBuilder
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string MotionProfilePath = "Assets/ScriptableObjects/UI/Themes/SO_UIMotionProfile.asset";

    private readonly string[] oldButtonNames = { "Button_Attribute", "Button_Skill", "Button_Inventory" };

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;
    private readonly UIThemeSettings settings;
    private readonly NotificationChannelFactory channels;
    private readonly List<string> report;
    private readonly NotificationBadgeLayer badgeLayer;
    private UIMotionProfile motion;

    public NotificationHudBuilder(UIKitElements kit, SerializedFieldWriter writer, UIThemeSettings settings,
        NotificationChannelFactory channels, List<string> report)
    {
        this.kit = kit;
        this.writer = writer;
        this.settings = settings;
        this.channels = channels;
        this.report = report;
        badgeLayer = new NotificationBadgeLayer(kit, writer);
    }

    public void Run()
    {
        motion = AssetDatabase.LoadAssetAtPath<UIMotionProfile>(MotionProfilePath);
        if (motion == null) report.Add("WARNING: SO_UIMotionProfile wasn't found, so badges and callouts use their own motion values.");
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (!Build(root)) return;
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool saved);
            if (!saved) report.Add("FAILED to save " + PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Build(GameObject root)
    {
        Transform playerUI = root.transform.Find("PlayerUI");
        AttributeSkillButtons sources = playerUI != null ? playerUI.GetComponent<AttributeSkillButtons>() : null;
        if (sources == null)
        {
            report.Add("FAILED: Prefab_Player/PlayerUI with AttributeSkillButtons wasn't found.");
            return false;
        }
        if (playerUI.GetComponent<NotificationCenter>() != null)
        {
            report.Add("PlayerUI already has its notifications, so only the badges were brought up to date.");
            return new NotificationBadgeUpgrade(kit, writer, badgeLayer, report).Run(playerUI);
        }

        NotificationCenter center = playerUI.gameObject.AddComponent<NotificationCenter>();
        WireSources(sources, center);
        foreach (bool isMobile in new[] { false, true })
        {
            BuildHud(playerUI, new NotificationHudLayout(isMobile), center);
        }
        return true;
    }

    private void WireSources(AttributeSkillButtons sources, NotificationCenter center)
    {
        SerializedObject fields = new SerializedObject(sources);
        writer.SetObject(fields, "notifications", center);
        writer.SetObject(fields, "attributeChannel", channels.Attributes);
        writer.SetObject(fields, "skillChannel", channels.Skills);
        writer.SetObject(fields, "inventoryChannel", channels.Inventory);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void BuildHud(Transform playerUI, NotificationHudLayout layout, NotificationCenter center)
    {
        Transform hud = playerUI.Find(layout.HudName);
        Transform menuBar = hud != null ? hud.Find(layout.MenuBarName) : null;
        if (menuBar == null)
        {
            report.Add($"FAILED: {layout.HudName}/{layout.MenuBarName} wasn't found; that HUD has no notifications.");
            return;
        }
        RemoveOldButtons(hud);

        List<NotificationBadge> badges = new List<NotificationBadge>();
        AddBadge(menuBar, "Attributes", channels.Attributes, layout, center, badges);
        AddBadge(menuBar, "Skills", channels.Skills, layout, center, badges);
        AddBadge(menuBar, "Inventory", channels.Inventory, layout, center, badges);
        BuildCallout(hud, badges, layout, center);
        report.Add($"Built {layout.HudName}: {badges.Count} badges on {layout.MenuBarName}, and a callout.");
    }

    private void RemoveOldButtons(Transform hud)
    {
        foreach (string buttonName in oldButtonNames)
        {
            Transform button = hud.Find(buttonName);
            if (button == null) continue;
            if (PrefabUtility.IsPartOfPrefabInstance(button.gameObject))
            {
                button.gameObject.SetActive(false);
                report.Add($"WARNING: {hud.name}/{buttonName} is part of another prefab, so it was turned off instead of deleted.");
                continue;
            }
            Object.DestroyImmediate(button.gameObject);
        }
    }

    private void AddBadge(Transform menuBar, string iconName, NotificationChannel channel, NotificationHudLayout layout,
        NotificationCenter center, List<NotificationBadge> badges)
    {
        Transform icon = menuBar.Find(iconName);
        if (icon == null)
        {
            report.Add($"WARNING: {menuBar.name}/{iconName} wasn't found, so it has no badge.");
            return;
        }
        RectTransform anchor = badgeLayer.AddAnchor(badgeLayer.GetOrCreate(menuBar), (RectTransform)icon, layout.BadgeInset);
        GameObject holder = kit.Empty("Notification Badge", anchor);
        kit.Place(holder.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        CanvasGroup group = holder.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        UIAppear appear = AddAppear(holder, UIEntranceRole.Pop, UISlideFrom.None);
        GameObject pip = BuildPip(holder.transform, layout, out TMP_Text label);
        UIPunch punch = AddPunch(pip);
        badgeLayer.Tighten(pip.transform, layout.BadgePadding);
        holder.SetActive(false);

        NotificationBadge badge = icon.gameObject.AddComponent<NotificationBadge>();
        WireBadge(badge, center, channel, holder, label, appear, punch);
        SerializedObject placement = new SerializedObject(badge);
        writer.SetObject(placement, "pipAnchor", anchor);
        writer.SetFloat(placement, "cornerInset", layout.BadgeInset);
        placement.ApplyModifiedPropertiesWithoutUndo();
        badges.Add(badge);
    }

    // Pixel-art pill: the 9-slice's bright rim in the warning colour around a dark fill, white count on top.
    private GameObject BuildPip(Transform holder, NotificationHudLayout layout, out TMP_Text label)
    {
        GameObject pip = kit.Empty("Pip", holder);
        kit.Place(pip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(layout.BadgeHeight, layout.BadgeHeight));
        Image image = pip.AddComponent<Image>();
        image.sprite = kit.Theme.ButtonSprite;
        image.type = image.sprite != null && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        SetColorRole(image, UITextColorRole.Warning);

        HorizontalLayoutGroup row = pip.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(layout.BadgePadding, layout.BadgePadding, 0, 0);
        row.childAlignment = TextAnchor.MiddleCenter;
        SetChildControl(row);
        row.childForceExpandHeight = true;
        pip.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        pip.AddComponent<LayoutElement>().minWidth = layout.BadgeHeight;

        label = kit.Text(layout.BadgeTextKit, pip.transform, "Label", "1", layout.BadgeTextRole, UITextColorRole.Primary, TextAlignmentOptions.Center);
        return pip;
    }

    private void WireBadge(NotificationBadge badge, NotificationCenter center, NotificationChannel channel, GameObject holder,
        TMP_Text label, UIAppear appear, UIPunch punch)
    {
        badge.TryGetComponent(out Button button);
        InputLabel inputLabel = badge.GetComponent<InputLabel>();
        TooltipTrigger trigger = badge.GetComponent<TooltipTrigger>();

        SerializedObject fields = new SerializedObject(badge);
        writer.SetObject(fields, "center", center);
        writer.SetObject(fields, "channel", channel);
        writer.SetObject(fields, "pip", holder);
        writer.SetObject(fields, "label", label);
        writer.SetObject(fields, "pipAppear", appear);
        writer.SetObject(fields, "pipPunch", punch);
        writer.SetObject(fields, "hostButton", button);
        writer.SetObject(fields, "hostIcon", button != null ? button.image : badge.GetComponent<Image>());
        writer.SetObject(fields, "innerTooltip", inputLabel);
        writer.SetObject(fields, "tooltipTrigger", trigger);
        fields.ApplyModifiedPropertiesWithoutUndo();

        // The button's tooltip now comes through the badge, which adds the notification under the name.
        if (trigger == null) return;
        SerializedObject triggerFields = new SerializedObject(trigger);
        writer.SetObject(triggerFields, "source", badge);
        triggerFields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void BuildCallout(Transform hud, List<NotificationBadge> badges, NotificationHudLayout layout, NotificationCenter center)
    {
        GameObject holder = kit.Empty("Notification Callout", hud);
        kit.Place(holder.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        holder.transform.SetAsLastSibling(); // Drawn over the rest of the HUD.
        NotificationCallout callout = holder.AddComponent<NotificationCallout>();
        AudioSource audio = holder.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;

        GameObject body = BuildCalloutBody(holder.transform, layout, out Image icon, out TMP_Text message, out RectTransform stem);
        WireCallout(callout, center, badges, body, icon, message, stem, (RectTransform)hud, audio, layout);
        body.SetActive(false);
    }

    private GameObject BuildCalloutBody(Transform holder, NotificationHudLayout layout, out Image icon, out TMP_Text message, out RectTransform stem)
    {
        GameObject body = kit.Empty("Body", holder);
        kit.Place(body.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(40f, 12f));
        Image panel = kit.ThemeImage(body, UIImageRole.Panel, true);
        body.AddComponent<CanvasGroup>();
        AddAppear(body, UIEntranceRole.Window, UISlideFrom.Above);
        AddButton(body, panel);

        HorizontalLayoutGroup row = body.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(layout.PadLeft, layout.PadRight, layout.PadVertical, layout.PadVertical);
        row.spacing = layout.Spacing;
        row.childAlignment = TextAnchor.MiddleLeft;
        SetChildControl(row);
        ContentSizeFitter fitter = body.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        AddAccentLine(body.transform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(layout.LineWidth, 0f));
        icon = AddCalloutIcon(body.transform, layout.IconSize);
        message = kit.Text(layout.MessageKit, body.transform, "Message", "", layout.MessageRole, UITextColorRole.Primary, TextAlignmentOptions.MidlineLeft);
        message.richText = true;
        stem = AddAccentLine(body.transform, "Stem", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(layout.LineWidth, layout.Gap));
        return body;
    }

    private void AddButton(GameObject body, Image panel)
    {
        Button button = body.AddComponent<Button>();
        button.targetGraphic = panel;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = kit.Theme.ButtonColors;
        // A callout comes and goes, so controller navigation never lands on it.
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
    }

    private Image AddCalloutIcon(Transform body, float size)
    {
        GameObject iconObject = kit.Empty("Icon", body);
        Image icon = iconObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        LayoutElement element = iconObject.AddComponent<LayoutElement>();
        element.minWidth = size;
        element.minHeight = size;
        element.preferredWidth = size;
        element.preferredHeight = size;
        return icon;
    }

    private RectTransform AddAccentLine(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        GameObject line = kit.Empty(objectName, parent);
        line.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform rect = (RectTransform)line.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        Image image = line.AddComponent<Image>();
        image.raycastTarget = false;
        SetColorRole(image, UITextColorRole.Accent);
        return rect;
    }

    private void WireCallout(NotificationCallout callout, NotificationCenter center, List<NotificationBadge> badges, GameObject body,
        Image icon, TMP_Text message, RectTransform stem, RectTransform bounds, AudioSource audio, NotificationHudLayout layout)
    {
        SerializedObject fields = new SerializedObject(callout);
        writer.SetObject(fields, "center", center);
        writer.SetObjectArray(fields, "badges", badges.ToArray());
        writer.SetObject(fields, "body", body.transform);
        writer.SetObject(fields, "bodyAppear", body.GetComponent<UIAppear>());
        writer.SetObject(fields, "bodyButton", body.GetComponent<Button>());
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "message", message);
        writer.SetObject(fields, "stem", stem);
        writer.SetObject(fields, "bounds", bounds);
        writer.SetObject(fields, "audioSource", audio);
        writer.SetFloat(fields, "gapBelowButton", layout.Gap);
        writer.SetColor(fields, "countColor", kit.Theme.GetTextColor(UITextColorRole.Accent));
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private UIAppear AddAppear(GameObject target, UIEntranceRole role, UISlideFrom slideFrom)
    {
        UIAppear appear = target.AddComponent<UIAppear>();
        SerializedObject fields = new SerializedObject(appear);
        writer.SetObject(fields, "profile", motion);
        writer.SetEnum(fields, "role", motion != null ? (int)role : (int)UIEntranceRole.Custom);
        writer.SetEnum(fields, "slideFrom", (int)slideFrom);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return appear;
    }

    private UIPunch AddPunch(GameObject target)
    {
        UIPunch punch = target.AddComponent<UIPunch>();
        SerializedObject fields = new SerializedObject(punch);
        writer.SetObject(fields, "profile", motion);
        writer.SetEnum(fields, "role", motion != null ? (int)UIPunchRole.Celebrate : (int)UIPunchRole.Custom);
        fields.ApplyModifiedPropertiesWithoutUndo();
        punch.enabled = false; // It wakes itself when played.
        return punch;
    }

    private void SetChildControl(HorizontalLayoutGroup row)
    {
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
    }

    // Tints with a theme text colour, kept in step with the theme at runtime by ThemedColorImage.
    private void SetColorRole(Image image, UITextColorRole role)
    {
        ThemedColorImage themed = image.gameObject.AddComponent<ThemedColorImage>();
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "colorRole", (int)role);
        writer.SetFloat(fields, "alpha", 1f);
        fields.ApplyModifiedPropertiesWithoutUndo();
        image.color = kit.Theme.GetTextColor(role);
    }
}

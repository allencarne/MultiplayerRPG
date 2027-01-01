using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Turns both HUDs' experience bars (desktop and mobile) in Prefab_Player into the
/// GW2-style bar: back to the original size, no amount text, with breaks, a spark and a level-up flash,
/// driven by ExperienceBarView with a hover tooltip. Keeps the track, fills and frame already there.
/// Running it again changes nothing.
/// </summary>
public class ExperienceBarBuilder
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string MotionProfilePath = "Assets/ScriptableObjects/UI/Themes/SO_UIMotionProfile.asset";
    private const float OriginalHeight = 6f;
    private const float OriginalY = 5f;
    private const float BreakWidth = 1f;
    private const float SparkWidth = 2f;
    private const float SparkOverhang = 1f;
    private const float PendingAlpha = 0.55f;

    private readonly string[] hudNames = { "___HUD", "___HUD_M" };

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;
    private readonly UIThemeSettings settings;
    private readonly List<string> report;
    private UIMotionProfile motion;

    public ExperienceBarBuilder(UIKitElements kit, SerializedFieldWriter writer, UIThemeSettings settings, List<string> report)
    {
        this.kit = kit;
        this.writer = writer;
        this.settings = settings;
        this.report = report;
    }

    public void Run()
    {
        motion = AssetDatabase.LoadAssetAtPath<UIMotionProfile>(MotionProfilePath);
        if (motion == null) report.Add("WARNING: SO_UIMotionProfile wasn't found, so the bar's pulse uses UIPunch's own values.");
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
        PlayerStats stats = root.GetComponent<PlayerStats>();
        TooltipPresenter presenter = root.GetComponentInChildren<TooltipPresenter>(true);
        if (stats == null)
        {
            report.Add("FAILED: Prefab_Player has no PlayerStats on its root.");
            return false;
        }
        if (presenter == null) report.Add("WARNING: no TooltipPresenter found, so the bar has no tooltip.");

        bool builtAny = false;
        foreach (string hudName in hudNames)
        {
            Transform bar = FindBar(root.transform, hudName);
            if (bar == null) continue;
            if (bar.GetComponent<ExperienceBarView>() != null)
            {
                report.Add($"Skipped {hudName}: its experience bar is already built.");
                continue;
            }
            builtAny |= BuildBar(bar, stats, presenter);
        }
        return builtAny;
    }

    private Transform FindBar(Transform root, string hudName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != hudName) continue;
            Transform bar = child.Find("Experience Bar");
            if (bar != null) return bar;
        }
        report.Add($"FAILED: {hudName}/Experience Bar wasn't found.");
        return null;
    }

    private bool BuildBar(Transform bar, PlayerStats stats, TooltipPresenter presenter)
    {
        Image track = FindImage(bar, "Track");
        Image pending = FindImage(bar, "ExpBar_Back");
        Image fill = FindImage(bar, "ExpBar");
        Transform border = bar.Find("Border");
        if (track == null || pending == null || fill == null)
        {
            report.Add($"FAILED: {bar.parent.name}/Experience Bar needs Track, ExpBar_Back and ExpBar. Run the HUD Theme Tool first if Track is missing.");
            return false;
        }

        RestoreSize(bar);
        RemoveAmountText(bar);
        PrepareFills(track, pending, fill);

        RectTransform breakTemplate = BuildBreaks(bar, kit.Theme.GetImageStyle(UIImageRole.PanelInset).Color);
        breakTemplate.parent.SetSiblingIndex(fill.transform.GetSiblingIndex() + 1);
        RectTransform spark = BuildSpark(bar);
        spark.SetSiblingIndex(breakTemplate.parent.GetSiblingIndex() + 1);
        if (border != null) border.SetSiblingIndex(spark.GetSiblingIndex() + 1);
        Image flash = BuildFlash(bar);

        UIPunch punch = AddPunch(bar, flash);
        TooltipTrigger trigger = presenter != null ? bar.gameObject.AddComponent<TooltipTrigger>() : null;
        ExperienceBarView view = bar.gameObject.AddComponent<ExperienceBarView>();
        WireView(view, stats, fill, pending, spark, breakTemplate, punch, trigger);
        if (trigger != null) WireTrigger(trigger, presenter, view);

        report.Add($"Built {bar.parent.name}/Experience Bar: original size, no text, 10 breaks, spark, flash, tooltip.");
        return true;
    }

    private Image FindImage(Transform bar, string childName)
    {
        Transform child = bar.Find(childName);
        return child != null ? child.GetComponent<Image>() : null;
    }

    private void RestoreSize(Transform bar)
    {
        RectTransform rect = (RectTransform)bar;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, OriginalHeight);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, OriginalY);
    }

    private void RemoveAmountText(Transform bar)
    {
        Transform text = bar.Find("Text - EXP");
        if (text != null) Object.DestroyImmediate(text.gameObject);
    }

    // The track takes the hover for the tooltip; nothing else on the bar blocks clicks.
    private void PrepareFills(Image track, Image pending, Image fill)
    {
        track.raycastTarget = true;
        pending.raycastTarget = false;
        fill.raycastTarget = false;
        pending.fillAmount = 0f;
        fill.fillAmount = 0f;
        SetColorRole(pending, UITextColorRole.Primary, PendingAlpha);
    }

    // The pending band reads as a pale strip ahead of the gold fill.
    private void SetColorRole(Image image, UITextColorRole role, float alpha)
    {
        if (!image.TryGetComponent(out ThemedColorImage themed)) themed = image.gameObject.AddComponent<ThemedColorImage>();
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "colorRole", (int)role);
        writer.SetFloat(fields, "alpha", alpha);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Color color = kit.Theme.GetTextColor(role);
        color.a *= alpha;
        image.color = color;
    }

    // One break; the view copies it into the rest at runtime. Drawn in the track's theme colour (the
    // track's own colour is only themed in Play Mode), so each break reads as a gap in the fill.
    private RectTransform BuildBreaks(Transform bar, Color gapColor)
    {
        GameObject holder = kit.Empty("Breaks", bar);
        kit.Stretch(holder.transform, 0f, 0f, 0f, 0f);
        GameObject first = kit.Empty("Break", holder.transform);
        RectTransform rect = kit.Place(first.transform, new Vector2(0.1f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BreakWidth, 0f));
        rect.anchorMax = new Vector2(0.1f, 1f);
        Image image = first.AddComponent<Image>();
        image.color = new Color(gapColor.r, gapColor.g, gapColor.b, 1f);
        image.raycastTarget = false;
        SetLayer(holder.transform, bar.gameObject.layer);
        return rect;
    }

    private RectTransform BuildSpark(Transform bar)
    {
        GameObject spark = kit.Empty("Spark", bar);
        RectTransform rect = kit.Place(spark.transform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SparkWidth, SparkOverhang * 2f));
        rect.anchorMax = new Vector2(0f, 1f);
        Image image = spark.AddComponent<Image>();
        image.raycastTarget = false;
        SetColorRole(image, UITextColorRole.Primary, 1f);
        spark.AddComponent<CanvasGroup>().alpha = 0f;
        spark.layer = bar.gameObject.layer;
        return rect;
    }

    // See-through at rest; UIPunch flashes it bright and fades it back.
    private Image BuildFlash(Transform bar)
    {
        GameObject flash = kit.Empty("Flash", bar);
        kit.Stretch(flash.transform, 0f, 0f, 0f, 0f);
        flash.transform.SetAsLastSibling();
        Image image = flash.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = false;
        flash.layer = bar.gameObject.layer;
        return image;
    }

    private UIPunch AddPunch(Transform bar, Image flash)
    {
        UIPunch punch = bar.gameObject.AddComponent<UIPunch>();
        SerializedObject fields = new SerializedObject(punch);
        writer.SetObject(fields, "profile", motion);
        writer.SetEnum(fields, "role", motion != null ? (int)UIPunchRole.Nudge : (int)UIPunchRole.Custom);
        writer.SetObject(fields, "flashTarget", flash);
        fields.ApplyModifiedPropertiesWithoutUndo();
        punch.enabled = false; // It wakes itself when played.
        return punch;
    }

    private void WireView(ExperienceBarView view, PlayerStats stats, Image fill, Image pending, RectTransform spark,
        RectTransform breakTemplate, UIPunch punch, TooltipTrigger trigger)
    {
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "stats", stats);
        writer.SetObject(fields, "fill", fill);
        writer.SetObject(fields, "pendingBand", pending);
        writer.SetObject(fields, "spark", spark);
        writer.SetObject(fields, "sparkGroup", spark.GetComponent<CanvasGroup>());
        writer.SetObject(fields, "segmentTemplate", breakTemplate);
        writer.SetObject(fields, "punch", punch);
        writer.SetObject(fields, "tooltipTrigger", trigger);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void WireTrigger(TooltipTrigger trigger, TooltipPresenter presenter, ExperienceBarView view)
    {
        SerializedObject fields = new SerializedObject(trigger);
        writer.SetObject(fields, "presenter", presenter);
        writer.SetObject(fields, "source", view);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void SetLayer(Transform target, int layer)
    {
        foreach (Transform child in target.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
    }
}

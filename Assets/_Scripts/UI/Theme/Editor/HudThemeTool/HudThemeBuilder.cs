using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Themes the experience bar, menu bar and Attribute / Skill / Inventory buttons
/// on both HUDs (desktop and mobile) in Prefab_Player. Keeps every object and its wiring; only adds
/// theme components and two background images. Running it again changes nothing.
/// </summary>
public class HudThemeBuilder
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string TrackName = "Track";
    private const string BackplateName = "Backplate";
    private const float BackplateMargin = 3f;
    private const float CatchUpAlpha = 0.45f;

    private readonly string[] hudNames = { "___HUD", "___HUD_M" };
    private readonly string[] buttonNames = { "Button_Attribute", "Button_Skill", "Button_Inventory" };
    private readonly string[] menuBarNames = { "Menu Bar", "Menu Bar Mobile" };

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;
    private readonly UIThemeSettings settings;
    private readonly List<string> report;

    public HudThemeBuilder(UIKitElements kit, SerializedFieldWriter writer, UIThemeSettings settings, List<string> report)
    {
        this.kit = kit;
        this.writer = writer;
        this.settings = settings;
        this.report = report;
    }

    public void Run()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            bool changedAny = false;
            foreach (string hudName in hudNames) changedAny |= ThemeHud(root, hudName);
            if (!changedAny) return;
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool saved);
            if (!saved) report.Add("FAILED to save " + PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool ThemeHud(GameObject root, string hudName)
    {
        Transform hud = FindByName(root.transform, hudName);
        if (hud == null)
        {
            report.Add($"FAILED: {hudName} wasn't found in Prefab_Player.");
            return false;
        }
        foreach (string buttonName in buttonNames) ThemeTextButton(hud, buttonName);
        foreach (string barName in menuBarNames)
        {
            Transform bar = hud.Find(barName);
            if (bar != null) ThemeMenuBar(bar);
        }
        ThemeExperienceBar(hud);
        return true;
    }

    // ---- Attribute / Skill / Inventory buttons ----

    private void ThemeTextButton(Transform hud, string buttonName)
    {
        Transform target = hud.Find(buttonName);
        if (target == null || !target.TryGetComponent(out Button button))
        {
            report.Add($"Skipped {hud.name}/{buttonName}: not found.");
            return;
        }
        kit.ThemeButton(button);
        report.Add($"Themed {hud.name}/{buttonName} as a kit button.");
    }

    // ---- Menu bar ----

    private void ThemeMenuBar(Transform bar)
    {
        AddBackplate(bar);
        int count = 0;
        foreach (Transform child in bar)
        {
            if (!child.TryGetComponent(out Button button)) continue;
            ThemeIconButton(button);
            count++;
        }
        report.Add($"Themed {bar.parent.name}/{bar.name}: {count} icon buttons and a panel behind them.");
    }

    // Outside the layout, so the icons stay exactly where they are.
    private void AddBackplate(Transform bar)
    {
        if (bar.Find(BackplateName) != null) return;
        GameObject backplate = kit.Empty(BackplateName, bar);
        backplate.transform.SetAsFirstSibling();
        backplate.AddComponent<LayoutElement>().ignoreLayout = true;
        kit.Stretch(backplate.transform, -BackplateMargin, -BackplateMargin, -BackplateMargin, -BackplateMargin);
        kit.ThemeImage(backplate, UIImageRole.Panel, false);
        backplate.layer = bar.gameObject.layer;
    }

    // The icon is the button's picture, so only the theme's hover and press colours apply.
    private void ThemeIconButton(Button button)
    {
        button.transition = Selectable.Transition.ColorTint;
        button.colors = kit.Theme.ButtonColors;
        kit.Record(button);
        if (!button.TryGetComponent(out ThemedButton themed)) themed = button.gameObject.AddComponent<ThemedButton>();
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetBool(fields, "applySprite", false);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- Experience bar ----

    private void ThemeExperienceBar(Transform hud)
    {
        Transform bar = hud.Find("Experience Bar");
        if (bar == null)
        {
            report.Add($"Skipped {hud.name}/Experience Bar: not found.");
            return;
        }
        AddTrack(bar);
        TintChild(bar, "ExpBar", UITextColorRole.Accent, 1f);
        TintChild(bar, "ExpBar_Back", UITextColorRole.Accent, CatchUpAlpha);
        TintChild(bar, "Border", UITextColorRole.Secondary, 1f);
        report.Add($"Themed {hud.name}/Experience Bar: inset track, accent fill, faded accent catch-up, secondary frame.");
    }

    // The empty part of the bar had no background; this draws behind both fills.
    private void AddTrack(Transform bar)
    {
        if (bar.Find(TrackName) != null) return;
        GameObject track = kit.Empty(TrackName, bar);
        track.transform.SetAsFirstSibling();
        kit.Stretch(track.transform, 0f, 0f, 0f, 0f);
        kit.ThemeImage(track, UIImageRole.PanelInset, false);
        track.layer = bar.gameObject.layer;
    }

    private void TintChild(Transform bar, string childName, UITextColorRole role, float alpha)
    {
        Transform child = bar.Find(childName);
        if (child == null || !child.TryGetComponent(out Image image))
        {
            report.Add($"Skipped {bar.name}/{childName}: not found.");
            return;
        }
        if (!child.TryGetComponent(out ThemedColorImage themed)) themed = child.gameObject.AddComponent<ThemedColorImage>();
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "colorRole", (int)role);
        writer.SetFloat(fields, "alpha", alpha);
        fields.ApplyModifiedPropertiesWithoutUndo();

        // Copied on so the prefab looks right in the Editor, where themes don't apply.
        Color color = kit.Theme.GetTextColor(role);
        color.a *= alpha;
        image.color = color;
        kit.Record(image);
    }

    private Transform FindByName(Transform parent, string objectName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == objectName) return child;
        }
        return null;
    }
}

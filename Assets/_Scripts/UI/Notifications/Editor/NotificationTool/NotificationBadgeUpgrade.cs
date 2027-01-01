using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME TOOL PART. For a Prefab_Player the tool already built: moves each badge out of its icon into
/// the menu bar's badge layer so the icons beside it can't cover it, narrows the badge to its count,
/// and gives the reminder its flash.
/// </summary>
public class NotificationBadgeUpgrade
{
    private const float ReminderPunchScale = 1.4f;

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;
    private readonly NotificationBadgeLayer badgeLayer;
    private readonly List<string> report;

    public NotificationBadgeUpgrade(UIKitElements kit, SerializedFieldWriter writer, NotificationBadgeLayer badgeLayer, List<string> report)
    {
        this.kit = kit;
        this.writer = writer;
        this.badgeLayer = badgeLayer;
        this.report = report;
    }

    /// <returns>True if anything changed and the prefab needs saving.</returns>
    public bool Run(Transform playerUI)
    {
        bool hasChanged = false;
        foreach (bool isMobile in new[] { false, true })
        {
            hasChanged |= UpgradeHud(playerUI, new NotificationHudLayout(isMobile));
        }
        return hasChanged;
    }

    private bool UpgradeHud(Transform playerUI, NotificationHudLayout layout)
    {
        Transform menuBar = playerUI.Find(layout.HudName + "/" + layout.MenuBarName);
        if (menuBar == null)
        {
            report.Add($"WARNING: {layout.HudName}/{layout.MenuBarName} wasn't found, so its badges weren't updated.");
            return false;
        }
        int moved = 0;
        foreach (NotificationBadge badge in menuBar.GetComponentsInChildren<NotificationBadge>(true))
        {
            if (Upgrade(badge, menuBar, layout)) moved++;
        }
        report.Add(moved > 0
            ? $"Updated {layout.HudName}: {moved} badges now draw over the menu bar, narrower, with a flashing reminder."
            : $"Skipped {layout.HudName}: its badges were already updated.");
        return moved > 0;
    }

    private bool Upgrade(NotificationBadge badge, Transform menuBar, NotificationHudLayout layout)
    {
        SerializedObject fields = new SerializedObject(badge);
        if (fields.FindProperty("pipAnchor").objectReferenceValue != null) return false;
        GameObject holder = fields.FindProperty("pip").objectReferenceValue as GameObject;
        if (holder == null)
        {
            report.Add($"WARNING: {badge.name}'s NotificationBadge has no badge object, so it was left as is.");
            return false;
        }

        RectTransform anchor = badgeLayer.AddAnchor(badgeLayer.GetOrCreate(menuBar), badge.Rect, layout.BadgeInset);
        holder.transform.SetParent(anchor, false);
        kit.Place(holder.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Transform pip = holder.transform.Find("Pip");
        if (pip != null) badgeLayer.Tighten(pip, layout.BadgePadding);

        writer.SetObject(fields, "pipAnchor", anchor);
        writer.SetFloat(fields, "cornerInset", layout.BadgeInset);
        writer.SetFloat(fields, "reminderPunchScale", ReminderPunchScale);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }
}

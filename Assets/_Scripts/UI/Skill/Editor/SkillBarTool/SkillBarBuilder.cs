using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Part of the one-time Skill Bar Tool: finds both skill bars in the loaded Prefab_Player, has each slot
/// built, and wires SkillBarUI to the player and the new slot views.
/// </summary>
public class SkillBarBuilder
{
    private const string DesktopBarName = "Skill Bar";
    private const string MobileBarName = "Skill Bar Mobile";
    private const string PlayerUiName = "PlayerUI";
    private const string LegacyName = "Legacy UI (old, disabled)";

    private readonly SkillSlotBuilder slots;
    private readonly SerializedFieldWriter writer;
    private readonly Color? boostedColor;
    private readonly float spacing;
    private readonly List<string> report;

    public SkillBarBuilder(SkillSlotBuilder slots, SerializedFieldWriter writer, Color? boostedColor, float spacing, List<string> report)
    {
        this.slots = slots;
        this.writer = writer;
        this.boostedColor = boostedColor;
        this.spacing = spacing;
        this.report = report;
    }

    public void Build(GameObject playerRoot)
    {
        InputSchemeSource scheme = AddSchemeSource(playerRoot);
        BuildBar(playerRoot, DesktopBarName, true, scheme);
        BuildBar(playerRoot, MobileBarName, false, scheme);
    }

    private InputSchemeSource AddSchemeSource(GameObject playerRoot)
    {
        Transform playerUi = FindDeep(playerRoot.transform, PlayerUiName);
        if (playerUi == null)
        {
            report.Add("No PlayerUI found, so key labels have no InputSchemeSource.");
            return null;
        }
        if (playerUi.TryGetComponent(out InputSchemeSource existing))
        {
            report.Add("Kept the InputSchemeSource on PlayerUI.");
            return existing;
        }

        InputSchemeSource scheme = playerUi.gameObject.AddComponent<InputSchemeSource>();
        SerializedObject fields = new SerializedObject(scheme);
        writer.SetObject(fields, "playerInput", playerRoot.GetComponent<PlayerInput>());
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add("Added InputSchemeSource to PlayerUI.");
        return scheme;
    }

    private void BuildBar(GameObject playerRoot, string barName, bool isDesktop, InputSchemeSource scheme)
    {
        Transform bar = FindDeep(playerRoot.transform, barName);
        if (bar == null || !bar.TryGetComponent(out SkillBarUI barUi))
        {
            report.Add($"No '{barName}' with a SkillBarUI found. Skipped it.");
            return;
        }

        report.Add($"--- {barName} ---");
        Transform legacy = GetLegacy(bar);
        List<SkillSlotView> skillViews = BuildSkillSlots(bar, isDesktop, scheme, legacy);
        List<ConsumableSlotView> consumableViews = BuildConsumableSlots(bar, isDesktop, scheme);
        if (isDesktop) StyleDesktopBar(bar, skillViews, consumableViews);
        Wire(barUi, playerRoot, scheme, skillViews, consumableViews);
    }

    // Runs on every Build, so a bar built earlier picks up newer looks too.
    private void StyleDesktopBar(Transform bar, List<SkillSlotView> skillViews, List<ConsumableSlotView> consumableViews)
    {
        UseRowLayout(bar);
        foreach (SkillSlotView view in skillViews) slots.StyleKeyLabel(view.transform);
        foreach (ConsumableSlotView view in consumableViews) slots.StyleDesktopConsumable(view.transform);
        report.Add("Styled the desktop bar: smaller round potion and food, square key labels inside each slot.");
    }

    // A grid forces every cell to one size; a row lets potion and food be smaller than the skills.
    private void UseRowLayout(Transform bar)
    {
        if (bar.TryGetComponent(out GridLayoutGroup grid)) Object.DestroyImmediate(grid, true);
        if (!bar.TryGetComponent(out HorizontalLayoutGroup row)) row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = spacing;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = false;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        row.childScaleWidth = false;
        row.childScaleHeight = false;
    }

    private List<SkillSlotView> BuildSkillSlots(Transform bar, bool isDesktop, InputSchemeSource scheme, Transform legacy)
    {
        List<SkillSlotView> views = new List<SkillSlotView>();
        foreach (ActiveSkillData.SkillType type in Enum.GetValues(typeof(ActiveSkillData.SkillType)))
        {
            Transform slot = FindSkillSlot(bar, type);
            if (slot == null)
            {
                report.Add($"No {type} slot found.");
                continue;
            }
            SkillSlotView view = slots.BuildSkillSlot(slot, type, isDesktop, scheme, legacy);
            if (view != null) views.Add(view);
        }
        return views;
    }

    private List<ConsumableSlotView> BuildConsumableSlots(Transform bar, bool isDesktop, InputSchemeSource scheme)
    {
        List<ConsumableSlotView> views = new List<ConsumableSlotView>();
        foreach (ConsumableSlotType type in Enum.GetValues(typeof(ConsumableSlotType)))
        {
            Transform slot = bar.Find(type.ToString());
            if (slot == null)
            {
                report.Add($"No {type} slot found.");
                continue;
            }
            ConsumableSlotView view = slots.BuildConsumableSlot(slot, type, isDesktop, scheme);
            if (view != null) views.Add(view);
        }
        return views;
    }

    private void Wire(SkillBarUI barUi, GameObject playerRoot, InputSchemeSource scheme,
        List<SkillSlotView> skillViews, List<ConsumableSlotView> consumableViews)
    {
        SerializedObject fields = new SerializedObject(barUi);
        writer.SetObject(fields, "stats", playerRoot.GetComponent<PlayerStats>());
        writer.SetObject(fields, "stateMachine", playerRoot.GetComponent<PlayerStateMachine>());
        writer.SetObject(fields, "loadout", playerRoot.GetComponent<PlayerSkillLoadout>());
        writer.SetObject(fields, "consumableSlots", playerRoot.GetComponentInChildren<ConsumableSlots>(true));
        writer.SetObject(fields, "inputScheme", scheme);
        writer.SetObjectArray(fields, "skillViews", skillViews.ToArray());
        writer.SetObjectArray(fields, "consumableViews", consumableViews.ToArray());
        if (boostedColor.HasValue) writer.SetColor(fields, "style.boostedText", boostedColor.Value);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Wired SkillBarUI: {skillViews.Count} skill slots, {consumableViews.Count} consumable slots.");
    }

    // The desktop prefab spells it "Utilty".
    private Transform FindSkillSlot(Transform bar, ActiveSkillData.SkillType type)
    {
        Transform slot = bar.Find(type.ToString());
        if (slot == null && type == ActiveSkillData.SkillType.Utility) slot = bar.Find("Utilty");
        return slot;
    }

    // Inactive, so layout groups skip it and nothing in it draws.
    private Transform GetLegacy(Transform bar)
    {
        Transform legacy = bar.Find(LegacyName);
        if (legacy == null)
        {
            GameObject created = new GameObject(LegacyName, typeof(RectTransform));
            created.layer = bar.gameObject.layer;
            created.transform.SetParent(bar, false);
            legacy = created.transform;
        }
        legacy.gameObject.SetActive(false);
        legacy.SetAsLastSibling();
        return legacy;
    }

    private Transform FindDeep(Transform parent, string objectName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == objectName) return child;
            Transform found = FindDeep(child, objectName);
            if (found != null) return found;
        }
        return null;
    }
}

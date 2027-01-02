using System;
using UnityEngine;

/// <summary>
/// The timings and wording every slot on one skill bar shares, plus its colours from the UI theme.
/// Lives on SkillBarUI, which hands it to its slots, so the whole bar is tuned in one place.
/// </summary>
[Serializable]
public class SkillSlotStyle
{
    [Header("Cooldown number")]
    [Tooltip("Show tenths below this many seconds.")]
    [SerializeField, Min(0f)] private float tenthsBelowSeconds = 10f;
    [Tooltip("Cooldowns shorter than this (a basic attack's) show no sweep or number, which would only flicker.")]
    [SerializeField, Min(0f)] private float hideCooldownsUnderSeconds = 1.5f;

    [Header("Lock")]
    [Tooltip("{0} is the level that unlocks the slot.")]
    [SerializeField] private string lockFormat = "Lv {0}";

    [Header("Motion")]
    [SerializeField, Min(0f)] private float readyPunchScale = 1f;
    [SerializeField, Min(0f)] private float castPunchScale = 0.6f;
    [SerializeField, Min(0f)] private float unlockPunchScale = 1.6f;
    [SerializeField, Min(0f)] private float refusedPunchScale = 0.4f;

    // Colours are the UI theme's (UITheme.Skills); SkillBarUI sets them when the theme changes.
    [NonSerialized] private UISkillPalette colors = new UISkillPalette();

    public Color ReadyIcon => colors.ReadyIcon;
    public Color DimmedIcon => colors.DimmedIcon;
    public Color CooldownSweep => colors.CooldownSweep;
    public Color NoManaTint => colors.NoManaTint;
    public Color UnavailableTint => colors.UnavailableTint;
    public Color ReadyFlash => colors.ReadyFlash;
    public Color RefusedFlash => colors.RefusedFlash;
    public float RefusedPunchScale => refusedPunchScale;
    public float TenthsBelowSeconds => tenthsBelowSeconds;
    public float HideCooldownsUnderSeconds => hideCooldownsUnderSeconds;
    public string LockFormat => lockFormat;
    public float ReadyPunchScale => readyPunchScale;
    public float CastPunchScale => castPunchScale;
    public float UnlockPunchScale => unlockPunchScale;

    public void SetColors(UISkillPalette palette)
    {
        if (palette != null) colors = palette;
    }

    public Color CooldownTextFor(CooldownTrend trend) => colors.CooldownTextFor(trend);
}

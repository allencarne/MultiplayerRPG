using System;
using UnityEngine;

/// <summary>
/// The colours and timings every slot on one skill bar shares. Lives on SkillBarUI, which hands it to
/// its slots, so the whole bar is tuned in one place.
/// </summary>
[Serializable]
public class SkillSlotStyle
{
    [Header("Icon")]
    [SerializeField] private Color readyIcon = Color.white;
    [Tooltip("The icon while locked or blocked, so the slot reads as out of reach.")]
    [SerializeField] private Color dimmedIcon = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("Overlays")]
    [SerializeField] private Color cooldownSweep = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color noManaTint = new Color(0.15f, 0.4f, 1f, 0.45f);
    [SerializeField] private Color unavailableTint = new Color(0.1f, 0.1f, 0.1f, 0.55f);
    [Tooltip("The quick flash when a cooldown ends.")]
    [SerializeField] private Color readyFlash = new Color(1f, 1f, 1f, 0.75f);
    [Tooltip("The flash when the key is pressed but the skill can't be used yet.")]
    [SerializeField] private Color refusedFlash = new Color(1f, 0.25f, 0.2f, 0.55f);

    [Header("Cooldown number")]
    [SerializeField] private Color cooldownText = Color.white;
    [Tooltip("While alacrity speeds up cooldowns. Matches the Recharge colour in tooltips.")]
    [SerializeField] private Color boostedText = new Color(0.45f, 0.85f, 1f, 1f);
    [Tooltip("While impede slows cooldowns.")]
    [SerializeField] private Color slowedText = new Color(1f, 0.35f, 0.3f, 1f);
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

    public Color ReadyIcon => readyIcon;
    public Color DimmedIcon => dimmedIcon;
    public Color CooldownSweep => cooldownSweep;
    public Color NoManaTint => noManaTint;
    public Color UnavailableTint => unavailableTint;
    public Color ReadyFlash => readyFlash;
    public Color RefusedFlash => refusedFlash;
    public float RefusedPunchScale => refusedPunchScale;
    public float TenthsBelowSeconds => tenthsBelowSeconds;
    public float HideCooldownsUnderSeconds => hideCooldownsUnderSeconds;
    public string LockFormat => lockFormat;
    public float ReadyPunchScale => readyPunchScale;
    public float CastPunchScale => castPunchScale;
    public float UnlockPunchScale => unlockPunchScale;

    public Color CooldownTextFor(CooldownTrend trend)
    {
        switch (trend)
        {
            case CooldownTrend.Boosted: return boostedText;
            case CooldownTrend.Slowed: return slowedText;
            default: return cooldownText;
        }
    }
}

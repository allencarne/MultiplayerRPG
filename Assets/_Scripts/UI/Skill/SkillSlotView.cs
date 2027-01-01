using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// One skill on the skill bar: its icon, a radial sweep and countdown while recharging (coloured for
/// alacrity or impede), a tint when out of mana or unable to act, and a lock with the unlock level.
/// SkillBarUI works out what to show; this only draws it, and only touches what changed.
/// </summary>
public class SkillSlotView : MonoBehaviour
{
    [SerializeField] private ActiveSkillData.SkillType slotType;
    [Tooltip("Optional. The action that casts this skill, so the slot can shake when pressed while it can't be used.")]
    [SerializeField] private InputActionReference action;

    [Header("Parts")]
    [SerializeField] private Image icon;
    [Tooltip("A Filled, Radial 360 image over the icon. Its fill is the cooldown left.")]
    [SerializeField] private Image cooldownSweep;
    [SerializeField] private TMP_Text cooldownLabel;
    [Tooltip("Covers the icon when out of mana or unable to act.")]
    [SerializeField] private Image stateTint;
    [SerializeField] private GameObject lockGroup;
    [SerializeField] private TMP_Text lockLabel;
    [Tooltip("Optional. Bounces on cast, ready and unlock; its Flash Target flashes when the cooldown ends.")]
    [SerializeField] private UIPunch punch;

    private SkillSlotStyle style;
    private CooldownText cooldownText;
    private bool hasRendered;
    private SkillSlotState shownState;
    private Sprite shownIcon;
    private bool isCooldownShown;
    private CooldownTrend shownTrend;
    private int shownUnlockLevel = -1;

    public ActiveSkillData.SkillType SlotType => slotType;
    public InputActionReference Action => action;

    private void Awake()
    {
        if (icon == null || cooldownSweep == null || cooldownLabel == null)
            Debug.LogError($"{name}: SkillSlotView is missing its icon, cooldown sweep or cooldown label.", this);
    }

    public void Setup(SkillSlotStyle slotStyle)
    {
        style = slotStyle;
        cooldownText = new CooldownText(style.TenthsBelowSeconds);
        hasRendered = false;
    }

    public void Render(SkillSlotDisplay display)
    {
        if (style == null || icon == null) return;
        bool isUnlockedByLevelUp = IsUnlockedByLevelUp(display);

        if (!hasRendered || display.Icon != shownIcon || display.State != shownState) ApplyLook(display);
        if (!hasRendered || display.UnlockLevel != shownUnlockLevel) ApplyLockLabel(display.UnlockLevel);
        ApplyCooldown(display);

        hasRendered = true;
        if (isUnlockedByLevelUp && punch != null) punch.Play(style.UnlockPunchScale);
    }

    // Only a level-up past the same unlock level counts. Every slot reads as locked until the class
    // loads at spawn, and bouncing all of them then would look like a glitch.
    private bool IsUnlockedByLevelUp(SkillSlotDisplay display)
    {
        if (!hasRendered || shownState != SkillSlotState.Locked || display.State == SkillSlotState.Locked) return false;
        return display.UnlockLevel == shownUnlockLevel && HasRealLevel(shownUnlockLevel);
    }

    private bool HasRealLevel(int unlockLevel) => unlockLevel > 0 && unlockLevel < int.MaxValue;

    /// <summary>The cooldown just ended: flash and bounce so the eye catches it.</summary>
    public void PlayReady()
    {
        if (punch == null || style == null || !IsUsableLook()) return;
        punch.Flash(style.ReadyFlash, style.ReadyPunchScale);
    }

    /// <summary>The skill was just cast.</summary>
    public void PlayCast()
    {
        if (punch != null && style != null) punch.Play(style.CastPunchScale);
    }

    /// <summary>The key was pressed but the skill can't be used (cooldown, mana, locked, stunned).</summary>
    public void PlayRefused()
    {
        if (punch != null && style != null) punch.Flash(style.RefusedFlash, style.RefusedPunchScale);
    }

    private bool IsUsableLook() => hasRendered && shownState != SkillSlotState.Locked && shownState != SkillSlotState.Empty;

    private void ApplyLook(SkillSlotDisplay display)
    {
        shownIcon = display.Icon;
        shownState = display.State;

        bool hasIcon = display.Icon != null && display.State != SkillSlotState.Empty;
        icon.enabled = hasIcon;
        if (hasIcon) icon.sprite = display.Icon;
        bool isDimmed = display.State == SkillSlotState.Locked || display.State == SkillSlotState.Unavailable;
        icon.color = isDimmed ? style.DimmedIcon : style.ReadyIcon;

        if (lockGroup != null) lockGroup.SetActive(display.State == SkillSlotState.Locked);
        ApplyTint(display.State);
    }

    private void ApplyTint(SkillSlotState state)
    {
        if (stateTint == null) return;
        bool isTinted = state == SkillSlotState.NoMana || state == SkillSlotState.Unavailable;
        stateTint.enabled = isTinted;
        if (isTinted) stateTint.color = state == SkillSlotState.NoMana ? style.NoManaTint : style.UnavailableTint;
    }

    private void ApplyLockLabel(int unlockLevel)
    {
        shownUnlockLevel = unlockLevel;
        if (lockLabel == null) return;
        lockLabel.text = HasRealLevel(unlockLevel) ? string.Format(style.LockFormat, unlockLevel) : string.Empty;
    }

    private void ApplyCooldown(SkillSlotDisplay display)
    {
        if (!display.ShowsCooldown)
        {
            if (!isCooldownShown && hasRendered) return;
            isCooldownShown = false;
            cooldownSweep.enabled = false;
            cooldownLabel.text = string.Empty;
            return;
        }

        if (!isCooldownShown)
        {
            isCooldownShown = true;
            cooldownSweep.enabled = true;
            cooldownSweep.color = style.CooldownSweep;
            SetTrend(display.Trend);
        }
        else if (display.Trend != shownTrend) SetTrend(display.Trend);

        cooldownSweep.fillAmount = display.FractionLeft;
        cooldownLabel.text = cooldownText.Format(display.SecondsLeft);
    }

    private void SetTrend(CooldownTrend trend)
    {
        shownTrend = trend;
        cooldownLabel.color = style.CooldownTextFor(trend);
    }
}

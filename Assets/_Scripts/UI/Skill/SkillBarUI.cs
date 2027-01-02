using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The skill bar: six skill slots and the potion and food slots. Each frame it reads the player's
/// level, mana, status effects and live cooldowns, works out what every slot should show, and hands
/// that to the slot views. It holds no timers of its own, so it can't drift from the real cooldowns.
/// </summary>
/// <remarks>
/// Local only: reads values the owning client already has, sends nothing over the network.
/// </remarks>
public class SkillBarUI : ThemedElement
{
    [Header("Player")]
    [SerializeField] private PlayerStats stats;
    [Tooltip("Owns the skill cooldowns and status effects the bar shows.")]
    [SerializeField] private PlayerStateMachine stateMachine;
    [Tooltip("The player's class and equipped skills. The bar follows it.")]
    [SerializeField] private PlayerSkillLoadout loadout;
    [SerializeField] private ConsumableSlots consumableSlots;
    [Tooltip("Optional. Lets a slot shake when its key is pressed while it can't be used.")]
    [SerializeField] private InputSchemeSource inputScheme;

    [Header("Slots")]
    [SerializeField] private SkillSlotView[] skillViews = new SkillSlotView[0];
    [SerializeField] private ConsumableSlotView[] consumableViews = new ConsumableSlotView[0];
    [SerializeField] private SkillSlotStyle style = new SkillSlotStyle();

    private readonly SkillSlotRules rules = new SkillSlotRules();
    private readonly CooldownTrendRules trendRules = new CooldownTrendRules();
    private SkillSlotView[] viewByType;
    private SkillSlotDisplay[] shownDisplay;
    private InputAction[] pressActions;
    private Action<InputAction.CallbackContext>[] pressHandlers;
    private bool isSetUp;

    private SkillCooldowns Cooldowns => stateMachine != null ? stateMachine.Cooldowns : null;

    private void Awake()
    {
        isSetUp = HasReferences();
        if (!isSetUp) return;
        IndexViews();
        CreatePressHandlers();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!isSetUp) return;
        Cooldowns.Started += HandleCooldownStarted;
        Cooldowns.Finished += HandleCooldownFinished;
        consumableSlots.OnSlotsChanged.AddListener(ShowConsumables);
        consumableSlots.OnConsumed += HandleConsumed;
        if (inputScheme != null) inputScheme.Changed += SubscribePresses;
        SubscribePresses();
        ShowConsumables();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (!isSetUp) return;
        Cooldowns.Started -= HandleCooldownStarted;
        Cooldowns.Finished -= HandleCooldownFinished;
        consumableSlots.OnSlotsChanged.RemoveListener(ShowConsumables);
        consumableSlots.OnConsumed -= HandleConsumed;
        if (inputScheme != null) inputScheme.Changed -= SubscribePresses;
        UnsubscribePresses();
    }

    // The slots read colours from the shared style each frame, so only the potion and food backgrounds need redrawing.
    protected override void ApplyTheme(UITheme theme)
    {
        style.SetColors(theme.Skills);
        if (isSetUp) ShowConsumables();
    }

    // LateUpdate, so the bar shows this frame's cooldown tick and any skill cast this frame.
    private void LateUpdate()
    {
        if (!isSetUp) return;
        RenderSkills();
        RenderConsumableCooldowns();
    }

    private bool HasReferences()
    {
        if (stats != null && stateMachine != null && loadout != null && consumableSlots != null) return true;
        Debug.LogError($"{name}: SkillBarUI needs its PlayerStats, PlayerStateMachine, PlayerSkillLoadout and ConsumableSlots.", this);
        return false;
    }

    private void IndexViews()
    {
        int count = Enum.GetValues(typeof(ActiveSkillData.SkillType)).Length;
        viewByType = new SkillSlotView[count];
        shownDisplay = new SkillSlotDisplay[skillViews.Length];
        foreach (SkillSlotView view in skillViews)
        {
            if (view == null) continue;
            viewByType[(int)view.SlotType] = view;
            view.Setup(style);
        }
        foreach (ConsumableSlotView view in consumableViews)
        {
            if (view != null) view.Setup(style);
        }
    }

    // ---- Skills ----

    private void RenderSkills()
    {
        float rate = stats.TotalCDR;
        CooldownTrend trend = trendRules.Compare(rate, stats.GetTotalFrom(StatType.Recharge, ModSource.Equipment));
        for (int i = 0; i < skillViews.Length; i++)
        {
            if (skillViews[i] == null) continue;
            shownDisplay[i] = BuildDisplay(skillViews[i].SlotType, rate, trend);
            skillViews[i].Render(shownDisplay[i]);
        }
    }

    private SkillSlotDisplay BuildDisplay(ActiveSkillData.SkillType type, float rate, CooldownTrend trend)
    {
        ActiveSkillData skill = loadout.GetEquippedSkill(type);
        float secondsLeft = Cooldowns.SecondsLeft(type, rate);
        int unlockLevel = GetUnlockLevel(type);
        SkillSlotState state = rules.Evaluate(BuildFacts(type, skill, unlockLevel, secondsLeft));
        bool showsCooldown = rules.ShowsCooldown(state, secondsLeft) && !IsShortCooldown(type);
        return new SkillSlotDisplay(state, skill != null ? skill.Icon : null, showsCooldown, secondsLeft,
            Cooldowns.FractionLeft(type), trend, unlockLevel);
    }

    private SkillSlotFacts BuildFacts(ActiveSkillData.SkillType type, ActiveSkillData skill, int unlockLevel, float secondsLeft)
    {
        // Every skill needs a weapon, the same check PlayerStateMachine makes before casting.
        bool hasWeapon = stateMachine.Equipment == null || stateMachine.Equipment.IsWeaponEquipped;
        StatusEffectController effects = stateMachine.StatusEffects;
        bool canCast = hasWeapon && (effects == null || effects.CanCast);
        bool canAttack = hasWeapon && (effects == null || effects.CanAttack);
        return new SkillSlotFacts(skill != null, stats.PlayerLevel.Value, unlockLevel, type == ActiveSkillData.SkillType.Basic,
            stats.isDead, canCast, canAttack, skill != null ? skill.ManaCost : 0f, stats.net_CurrentMana.Value, secondsLeft);
    }

    private int GetUnlockLevel(ActiveSkillData.SkillType type)
    {
        if (loadout.CurrentClass == null) return int.MaxValue;
        return loadout.CurrentClass.Layout.GetFirstSkillUnlockLevel((int)type);
    }

    // A basic attack's cooldown is its attack speed: a sweep, flash or bounce every swing would only flicker.
    private bool IsShortCooldown(ActiveSkillData.SkillType type) => Cooldowns.DurationOf(type) < style.HideCooldownsUnderSeconds;

    private void HandleCooldownStarted(ActiveSkillData.SkillType type)
    {
        SkillSlotView view = viewByType[(int)type];
        if (view != null && !IsShortCooldown(type)) view.PlayCast();
    }

    private void HandleCooldownFinished(ActiveSkillData.SkillType type)
    {
        SkillSlotView view = viewByType[(int)type];
        if (view != null && !IsShortCooldown(type)) view.PlayReady();
    }

    // ---- Key presses on a slot that can't be used ----

    private void CreatePressHandlers()
    {
        pressActions = new InputAction[skillViews.Length];
        pressHandlers = new Action<InputAction.CallbackContext>[skillViews.Length];
        for (int i = 0; i < skillViews.Length; i++)
        {
            int slot = i;
            pressHandlers[i] = context => HandlePress(slot);
        }
    }

    // Re-run when the scheme changes: PlayerInput may only have cloned its actions after this enabled.
    private void SubscribePresses()
    {
        UnsubscribePresses();
        for (int i = 0; i < skillViews.Length; i++)
        {
            if (skillViews[i] == null || skillViews[i].Action == null) continue;
            pressActions[i] = inputScheme != null ? inputScheme.Resolve(skillViews[i].Action) : skillViews[i].Action.action;
            if (pressActions[i] != null) pressActions[i].started += pressHandlers[i];
        }
    }

    private void UnsubscribePresses()
    {
        for (int i = 0; i < pressActions.Length; i++)
        {
            if (pressActions[i] != null) pressActions[i].started -= pressHandlers[i];
            pressActions[i] = null;
        }
    }

    private void HandlePress(int slot)
    {
        if (IsRefused(shownDisplay[slot])) skillViews[slot].PlayRefused();
    }

    private bool IsRefused(SkillSlotDisplay display)
    {
        switch (display.State)
        {
            case SkillSlotState.Locked:
            case SkillSlotState.NoMana:
            case SkillSlotState.Unavailable:
                return true;
            case SkillSlotState.Cooldown:
                return display.ShowsCooldown;
            default:
                return false;
        }
    }

    // ---- Consumables ----

    private void ShowConsumables()
    {
        foreach (ConsumableSlotView view in consumableViews)
        {
            if (view != null) view.ShowItem(consumableSlots.GetSlot(view.SlotType), Theme != null ? Theme.Items : null);
        }
    }

    private void RenderConsumableCooldowns()
    {
        foreach (ConsumableSlotView view in consumableViews)
        {
            if (view == null) continue;
            view.RenderCooldown(consumableSlots.CooldownRemaining(view.SlotType), consumableSlots.GetCooldown(view.SlotType));
        }
    }

    private void HandleConsumed(ConsumableSlotType type, float cooldown)
    {
        foreach (ConsumableSlotView view in consumableViews)
        {
            if (view != null && view.SlotType == type) view.PlayUsed();
        }
    }
}

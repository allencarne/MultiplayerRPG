using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerStateMachine : StateMachine
{
    [Header("States")]
    private PlayerState state;

    [Header("Skills")]
    [HideInInspector] public ActiveSkill CurrentSkill;
    [Tooltip("The player's class and picked skills and talents.")]
    [SerializeField] PlayerSkillLoadout loadout;
    public SkillBarUI[] coolDownTracker;
    // One per talent node; null where the talent is locked or not picked. Server only.
    PassiveSkill[] talentPassives = new PassiveSkill[0];

    [Header("Scrips")]
    public Player player;
    public PlayerStats PlayerStats => (PlayerStats)Stats;
    public PlayerHead playerHead;
    public PlayerCustomization customization;
    public PlayerInputHandler Input;
    public PlayerEquipment Equipment;

    [Header("UI")]
    public EnduranceBar EnduranceBar;
    public ManaBar ManaBar;

    [Header("Components")]
    public Transform Aimer;
    public PlayerInput playerInput;
    public Indicator Indicator;
    [SerializeField] ConsumableSlots consumableSlots;

    [Header("Roll")]
    [SerializeField] StatusEffectDefinition rollImmune;
    [SerializeField] StatusEffectDefinition rollImmoveable;
    [Tooltip("Seconds. Matches the roll's length in PlayerRollState.")]
    [SerializeField, Min(0.1f)] float rollProtectionDuration = 0.6f;

    [Header("Variables")]
    [HideInInspector] public Vector2 LastMoveDirection = Vector2.zero;
    public override Vector2 CurrentMoveInput => Input.MoveInput;
    [HideInInspector] public bool CanRoll = true;
    [HideInInspector] public bool IsRolling = false;
    public bool IsFullySpawned = false;
    public bool IsAttacking = false;
    public bool CanBasic = true;
    public bool CanOffensive = true;
    public bool CanMobility = true;
    public bool CanDefensive = true;
    public bool CanUtility = true;
    public bool CanUltimate = true;
    private string lockedSkillSlot = null;

    [HideInInspector] public UnityEvent OnSpawn;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        SetState(new PlayerSpawnState(this));
    }

    public void SetState(PlayerState newState)
    {
        state?.ExitState();
        state = newState;
        state.EnterState();
    }

    bool HasSkills => loadout != null && loadout.CurrentClass != null;

    private void Update()
    {
        if (!IsSpawned) return;
        if (!IsFullySpawned) return;
        if (!HasSkills || player == null) return;

        // Defensive: sometimes a race/ownership issue can leave IsAttacking true while CurrentSkill is null or done.
        if (IsAttacking && (CurrentSkill == null || CurrentSkill.currentState == ActiveSkillData.SkillPhase.Done))
        {
            Debug.LogWarning($"[PlayerStateMachine] Auto-clearing IsAttacking for '{name}'. CurrentSkill {(CurrentSkill == null ? "null" : "done")}");
            IsAttacking = false;
            CurrentSkill = null;
        }

        state.UpdateState();
        for (int i = 0; i < talentPassives.Length; i++) talentPassives[i]?.UpdatePassive(this);
    }

    private void FixedUpdate()
    {
        if (!IsSpawned) return;
        if (!IsFullySpawned) return;
        if (!HasSkills || player == null) return;

        state.FixedUpdateState();
        for (int i = 0; i < talentPassives.Length; i++) talentPassives[i]?.FixedUpdatePassive(this);
    }

    public override void Interrupt()
    {
        if (PlayerStats.isDead) return;
        if (CurrentSkill == null) return;
        if (CurrentSkill.currentState != ActiveSkillData.SkillPhase.Cast) return;

        CrowdControl.OnInterrupted?.Invoke();

        CastBar.StartInterrupt();
        CurrentSkill.DoneState(false, this);
    }

    public override void Stagger()
    {
        if (PlayerStats.isDead) return;

        CastBar.StartInterrupt();

        CrowdControl?.OnStagger?.Invoke();

        if (CurrentSkill != null)
        {
            CurrentSkill.DoneState(true, this);
        }
        else
        {
            SetState(new PlayerStaggerState(this));
        }
    }

    public void Roll()
    {
        if (!CanRoll) return;
        if (IsAttacking) return;

        if (Input.RollInput)
        {
            if (PlayerStats.net_CurrentEndurance.Value >= 50)
            {
                SetState(new PlayerRollState(this));
            }
        }
    }

    // The roll's Immune and Immoveable are applied by the server, for the server's own duration,
    // so a modified client can't give itself longer protection. Endurance is still checked on
    // the client until actions are validated on the server (roadmap step 4).
    public void RequestRollProtection()
    {
        if (IsServer) ApplyRollProtection();
        else RollProtectionServerRpc();
    }

    // [ServerRpc] requires ownership by default: only this player's own client can call it.
    [ServerRpc]
    void RollProtectionServerRpc() => ApplyRollProtection();

    void ApplyRollProtection()
    {
        if (PlayerStats.isDead) return;

        if (StatusEffects == null || rollImmune == null || rollImmoveable == null)
        {
            Debug.LogWarning($"{name}: roll protection isn't set up (Status Effects, Roll Immune or Roll Immoveable is missing).");
            return;
        }

        StatusEffects.ApplyTimed(rollImmune, 1, rollProtectionDuration, NetworkObject);
        StatusEffects.ApplyTimed(rollImmoveable, 1, rollProtectionDuration, NetworkObject);
    }

    public void BasicAbility()
    {
        if (!IsFullySpawned) return;
        if (!CanBasic) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (!TryGetEquipped(ActiveSkillData.SkillType.Basic, out ActiveSkillData data, out int index)) return;
        if (!StatusEffects.CanAttack) return;

        if (Input.BasicAbilityInput)
        {
            StartAbility(data, index);

            CanBasic = false;
        }
    }

    public void OffensiveAbility()
    {
        if (!IsFullySpawned) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (!TryGetEquipped(ActiveSkillData.SkillType.Offensive, out ActiveSkillData data, out int index)) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Offensive", Input.IsOffensiveHeld))
        {
            Input.CancelOffensiveInput();
            return;
        }

        Indicator.HandleAbilityIndicator(data, "Offensive", Input.IsOffensiveHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanOffensive));

        if (!Input.HasBufferedOffensiveInput)
        {
            ReleaseLockIfDone("Offensive", Input.IsOffensiveHeld, Input.HasBufferedOffensiveInput);
            return;
        }

        if (IsRolling) return;
        if (!CanOffensive) return;

        if (StartAbility(data, index))
        {
            CanOffensive = false;
            Input.HasBufferedOffensiveInput = false;
        }
        else
        {
            Input.HasBufferedOffensiveInput = false;
        }

        ReleaseLockIfDone("Offensive", Input.IsOffensiveHeld, Input.HasBufferedOffensiveInput);
    }

    public void MobilityAbility()
    {
        if (!IsFullySpawned) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (!TryGetEquipped(ActiveSkillData.SkillType.Mobility, out ActiveSkillData data, out int index)) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Mobility", Input.IsMobilityHeld))
        {
            Input.CancelMobilityInput();
            return;
        }

        Indicator.HandleAbilityIndicator(data, "Mobility", Input.IsMobilityHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanMobility));

        if (!Input.HasBufferedMobilityInput)
        {
            ReleaseLockIfDone("Mobility", Input.IsMobilityHeld, Input.HasBufferedMobilityInput);
            return;
        }

        if (IsRolling) return;
        if (!CanMobility) return;

        if (StartAbility(data, index))
        {
            CanMobility = false;
            Input.HasBufferedMobilityInput = false;
        }
        else
        {
            Input.HasBufferedMobilityInput = false;
        }

        ReleaseLockIfDone("Mobility", Input.IsMobilityHeld, Input.HasBufferedMobilityInput);
    }

    public void DefensiveAbility()
    {
        if (!IsFullySpawned) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (!TryGetEquipped(ActiveSkillData.SkillType.Defensive, out ActiveSkillData data, out int index)) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Defensive", Input.IsDefensiveHeld))
        {
            Input.CancelDefensiveInput();
            return;
        }

        Indicator.HandleAbilityIndicator(data, "Defensive", Input.IsDefensiveHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanDefensive));

        if (!Input.HasBufferedDefensiveInput)
        {
            ReleaseLockIfDone("Defensive", Input.IsDefensiveHeld, Input.HasBufferedDefensiveInput);
            return;
        }

        if (IsRolling) return;
        if (!CanDefensive) return;

        if (StartAbility(data, index))
        {
            CanDefensive = false;
            Input.HasBufferedDefensiveInput = false;
        }
        else
        {
            Input.HasBufferedDefensiveInput = false;
        }

        ReleaseLockIfDone("Defensive", Input.IsDefensiveHeld, Input.HasBufferedDefensiveInput);
    }

    public void UtilityAbility()
    {
        if (!IsFullySpawned) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (!TryGetEquipped(ActiveSkillData.SkillType.Utility, out ActiveSkillData data, out int index)) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Utility", Input.IsUtilityHeld))
        {
            Input.CancelUtilityInput();
            return;
        }

        Indicator.HandleAbilityIndicator(data, "Utility", Input.IsUtilityHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanUtility));

        if (!Input.HasBufferedUtilityInput)
        {
            ReleaseLockIfDone("Utility", Input.IsUtilityHeld, Input.HasBufferedUtilityInput);
            return;
        }

        if (IsRolling) return;
        if (!CanUtility) return;

        if (StartAbility(data, index))
        {
            CanUtility = false;
            Input.HasBufferedUtilityInput = false;
        }
        else
        {
            Input.HasBufferedUtilityInput = false;
        }

        ReleaseLockIfDone("Utility", Input.IsUtilityHeld, Input.HasBufferedUtilityInput);
    }

    public void UltimateAbility()
    {
        if (!IsFullySpawned) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (!TryGetEquipped(ActiveSkillData.SkillType.Ultimate, out ActiveSkillData data, out int index)) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Ultimate", Input.IsUltimateHeld))
        {
            Input.CancelUltimateInput();
            return;
        }

        Indicator.HandleAbilityIndicator(data, "Ultimate", Input.IsUltimateHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanUltimate));

        if (!Input.HasBufferedUltimateInput)
        {
            ReleaseLockIfDone("Ultimate", Input.IsUltimateHeld, Input.HasBufferedUltimateInput);
            return;
        }

        if (IsRolling) return;
        if (!CanUltimate) return;

        if (StartAbility(data, index))
        {
            CanUltimate = false;
            Input.HasBufferedUltimateInput = false;
        }
        else
        {
            Input.HasBufferedUltimateInput = false;
        }

        ReleaseLockIfDone("Ultimate", Input.IsUltimateHeld, Input.HasBufferedUltimateInput);
    }

    public void PotionAbility()
    {
        if (!Input.PotionInput) return;
        consumableSlots.TryConsume(ConsumableSlotType.Potion);
    }

    public void FoodAbility()
    {
        if (!Input.FoodInput) return;
        consumableSlots.TryConsume(ConsumableSlotType.Food);
    }

    /// <summary>
    /// Server only. Runs one passive per talent node (null = none). Passives that didn't change keep
    /// running, so a level-up doesn't reset their cooldowns. Called by PlayerSkillLoadout.
    /// </summary>
    public void SetTalentPassives(PassiveSkillData[] passives)
    {
        if (!IsServer)
        {
            Debug.LogWarning($"{name}: talent passives can only be set on the server.", this);
            return;
        }

        PassiveSkill[] next = new PassiveSkill[passives.Length];
        for (int node = 0; node < talentPassives.Length; node++)
        {
            PassiveSkill current = talentPassives[node];
            if (current == null) continue;
            if (node < passives.Length && current.passiveData == passives[node]) next[node] = current;
            else current.EndPassive(this);
        }

        for (int node = 0; node < next.Length; node++)
        {
            if (next[node] != null || passives[node] == null) continue;
            next[node] = new PassiveSkill(passives[node], node);
            next[node].StartPassive(this);
        }
        talentPassives = next;
    }

    public bool HasPassive(PassiveSkillData data)
    {
        if (data == null) return false;
        for (int i = 0; i < talentPassives.Length; i++)
        {
            if (talentPassives[i] != null && talentPassives[i].passiveData == data) return true;
        }
        return false;
    }

    bool TryGetEquipped(ActiveSkillData.SkillType slot, out ActiveSkillData data, out int index)
    {
        index = loadout.GetSkillChoice(slot);
        data = loadout.GetEquippedSkill(slot);
        return data != null;
    }

    private bool StartAbility(ActiveSkillData data, int index)
    {
        // Check mana first
        if (!HasEnoughMana(data))
        {
            // TODO: hook a UI/sound feedback here (e.g. flash the skill button)
            return false;
        }

        // Spend mana (server-authoritative via ManaBar.SpendMana)
        if (data.ManaCost > 0f)
        {
            ManaBar.SpendMana(data.ManaCost);
        }

        IsAttacking = true;
        ActiveSkill skill = new ActiveSkill(data, index);

        if (data.TargetingMode == ActiveSkillData.Targeting.Ground)
        {
            skill.GroundTargetPosition = Indicator.LastGroundPosition;
        }

        Indicator.DestroyAllIndicators();
        SetState(new PlayerAttackState(this, skill));
        return true;
    }

    [ServerRpc]
    public void RequestSetColliderServerRpc(bool isEnabled)
    {
        Collider2D.enabled = isEnabled;
        ApplyColliderClientRpc(isEnabled);
    }

    [ClientRpc]
    void ApplyColliderClientRpc(bool isEnabled)
    {
        Collider2D.enabled = isEnabled;
    }

    [ServerRpc]
    public void RequestRespawnServerRpc()
    {
        PlayerStats.isDead = false;
        PlayerStats.GiveHeal(100, HealType.Percentage);
    }

    // On the server this uses the class the player loaded with, so the host looks up the right
    // class's skills for other players.
    protected override ActiveSkillData GetSkillData(ActiveSkillData.SkillType type, int index)
    {
        ClassDefinition playerClass = loadout != null ? loadout.CurrentClass : null;
        return playerClass != null ? playerClass.GetSkill(type, index) : null;
    }

    private bool TryAcquireOrHoldLock(string slotName, bool isHeldPhysically)
    {
        if (lockedSkillSlot == null)
        {
            if (isHeldPhysically) lockedSkillSlot = slotName;
            return true; // no one else owns it — this slot may proceed
        }
        return lockedSkillSlot == slotName;
    }

    private void ReleaseLockIfDone(string slotName, bool isHeldPhysically, bool hasBuffered)
    {
        if (lockedSkillSlot == slotName && !isHeldPhysically && !hasBuffered) lockedSkillSlot = null;
    }

    private bool HasEnoughMana(ActiveSkillData data)
    {
        return data.ManaCost <= 0f || PlayerStats.net_CurrentMana.Value >= data.ManaCost;
    }

    private bool IsSkillUsable(ActiveSkillData data, bool offCooldown)
    {
        return offCooldown && HasEnoughMana(data);
    }
}
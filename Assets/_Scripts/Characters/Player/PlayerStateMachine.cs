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
    [SerializeField] ClassSkillSelector setSkills;
    [HideInInspector] public ClassSkillSet skills;
    public SkillBarUI[] coolDownTracker;
    PassiveSkill firstPassiveInstance;
    PassiveSkill secondPassiveInstance;
    PassiveSkill thirdPassiveInstance;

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

    public void SkillsOnSpawn()
    {
        setSkills.SetClassSkills();
        setSkills.RestoreSelections();
    }

    private void Update()
    {
        if (!IsSpawned) return;
        if (!IsFullySpawned) return;
        if (skills == null || player == null) return;

        // Defensive: sometimes a race/ownership issue can leave IsAttacking true while CurrentSkill is null or done.
        if (IsAttacking && (CurrentSkill == null || CurrentSkill.currentState == ActiveSkillData.SkillPhase.Done))
        {
            Debug.LogWarning($"[PlayerStateMachine] Auto-clearing IsAttacking for '{name}'. CurrentSkill {(CurrentSkill == null ? "null" : "done")}");
            IsAttacking = false;
            CurrentSkill = null;
        }

        state.UpdateState();
        firstPassiveInstance?.UpdatePassive(this);
        secondPassiveInstance?.UpdatePassive(this);
        thirdPassiveInstance?.UpdatePassive(this);
    }

    private void FixedUpdate()
    {
        if (!IsSpawned) return;
        if (!IsFullySpawned) return;
        if (skills == null || player == null) return;

        state.FixedUpdateState();
        firstPassiveInstance?.FixedUpdatePassive(this);
        secondPassiveInstance?.FixedUpdatePassive(this);
        thirdPassiveInstance?.FixedUpdatePassive(this);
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
        if (player.BasicIndex < 0) return;
        if (player.BasicIndex >= skills.basicAbilities.Length) return;
        if (!StatusEffects.CanAttack) return;

        if (Input.BasicAbilityInput)
        {
            ActiveSkillData data = skills.basicAbilities[player.BasicIndex];

            StartAbility(data, player.BasicIndex);

            CanBasic = false;
        }
    }

    public void OffensiveAbility()
    {
        if (!IsFullySpawned) return;
        if (IsAttacking) return;
        if (!Equipment.IsWeaponEquipped) return;
        if (player.OffensiveIndex < 0) return;
        if (player.OffensiveIndex >= skills.offensiveAbilities.Length) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Offensive", Input.IsOffensiveHeld))
        {
            Input.CancelOffensiveInput();
            return;
        }

        ActiveSkillData data = skills.offensiveAbilities[player.OffensiveIndex];
        Indicator.HandleAbilityIndicator(data, "Offensive", Input.IsOffensiveHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanOffensive));

        if (!Input.HasBufferedOffensiveInput)
        {
            ReleaseLockIfDone("Offensive", Input.IsOffensiveHeld, Input.HasBufferedOffensiveInput);
            return;
        }

        if (IsRolling) return;
        if (!CanOffensive) return;

        if (StartAbility(data, player.OffensiveIndex))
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
        if (player.MobilityIndex < 0) return;
        if (player.MobilityIndex >= skills.mobilityAbilities.Length) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Mobility", Input.IsMobilityHeld))
        {
            Input.CancelMobilityInput();
            return;
        }

        ActiveSkillData data = skills.mobilityAbilities[player.MobilityIndex];
        Indicator.HandleAbilityIndicator(data, "Mobility", Input.IsMobilityHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanMobility));

        if (!Input.HasBufferedMobilityInput)
        {
            ReleaseLockIfDone("Mobility", Input.IsMobilityHeld, Input.HasBufferedMobilityInput);
            return;
        }

        if (IsRolling) return;
        if (!CanMobility) return;

        if (StartAbility(data, player.MobilityIndex))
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
        if (player.DefensiveIndex < 0) return;
        if (player.DefensiveIndex >= skills.defensiveAbilities.Length) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Defensive", Input.IsDefensiveHeld))
        {
            Input.CancelDefensiveInput();
            return;
        }

        ActiveSkillData data = skills.defensiveAbilities[player.DefensiveIndex];
        Indicator.HandleAbilityIndicator(data, "Defensive", Input.IsDefensiveHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanDefensive));

        if (!Input.HasBufferedDefensiveInput)
        {
            ReleaseLockIfDone("Defensive", Input.IsDefensiveHeld, Input.HasBufferedDefensiveInput);
            return;
        }

        if (IsRolling) return;
        if (!CanDefensive) return;

        if (StartAbility(data, player.DefensiveIndex))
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
        if (player.UtilityIndex < 0) return;
        if (player.UtilityIndex >= skills.utilityAbilities.Length) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Utility", Input.IsUtilityHeld))
        {
            Input.CancelUtilityInput();
            return;
        }

        ActiveSkillData data = skills.utilityAbilities[player.UtilityIndex];
        Indicator.HandleAbilityIndicator(data, "Utility", Input.IsUtilityHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanUtility));

        if (!Input.HasBufferedUtilityInput)
        {
            ReleaseLockIfDone("Utility", Input.IsUtilityHeld, Input.HasBufferedUtilityInput);
            return;
        }

        if (IsRolling) return;
        if (!CanUtility) return;

        if (StartAbility(data, player.UtilityIndex))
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
        if (player.UltimateIndex < 0) return;
        if (player.UltimateIndex >= skills.ultimateAbilities.Length) return;
        if (!StatusEffects.CanCast) return;

        if (!TryAcquireOrHoldLock("Ultimate", Input.IsUltimateHeld))
        {
            Input.CancelUltimateInput();
            return;
        }

        ActiveSkillData data = skills.ultimateAbilities[player.UltimateIndex];
        Indicator.HandleAbilityIndicator(data, "Ultimate", Input.IsUltimateHeld, Input, playerInput.currentControlScheme, IsSkillUsable(data, CanUltimate));

        if (!Input.HasBufferedUltimateInput)
        {
            ReleaseLockIfDone("Ultimate", Input.IsUltimateHeld, Input.HasBufferedUltimateInput);
            return;
        }

        if (IsRolling) return;
        if (!CanUltimate) return;

        if (StartAbility(data, player.UltimateIndex))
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

    public void SetFirstPassive(PassiveSkillData data, int index)
    {
        if (!IsServer)
        {
            RequestSetFirstPassiveServerRpc(index);
            return;
        }

        firstPassiveInstance?.EndPassive(this);
        firstPassiveInstance = new PassiveSkill(data, index);
        firstPassiveInstance.StartPassive(this);
    }

    public void SetSecondPassive(PassiveSkillData data, int index)
    {
        if (!IsServer)
        {
            RequestSetSecondPassiveServerRpc(index);
            return;
        }

        secondPassiveInstance?.EndPassive(this);
        secondPassiveInstance = new PassiveSkill(data, index);
        secondPassiveInstance.StartPassive(this);
    }

    public void SetThirdPassive(PassiveSkillData data, int index)
    {
        if (!IsServer)
        {
            RequestSetThirdPassiveServerRpc(index);
            return;
        }

        thirdPassiveInstance?.EndPassive(this);
        thirdPassiveInstance = new PassiveSkill(data, index);
        thirdPassiveInstance.StartPassive(this);
    }

    [ServerRpc]
    public void RequestSetFirstPassiveServerRpc(int index)
    {
        if (skills == null) return;
        if (index < 0 || index >= skills.firstPassive.Length) return;
        PassiveSkillData data = skills.firstPassive[index];
        SetFirstPassive(data, index);
    }

    [ServerRpc]
    public void RequestSetSecondPassiveServerRpc(int index)
    {
        if (skills == null) return;
        if (index < 0 || index >= skills.secondPassive.Length) return;
        PassiveSkillData data = skills.secondPassive[index];
        SetSecondPassive(data, index);
    }

    [ServerRpc]
    public void RequestSetThirdPassiveServerRpc(int index)
    {
        if (skills == null) return;
        if (index < 0 || index >= skills.thirdPassive.Length) return;
        PassiveSkillData data = skills.thirdPassive[index];
        SetThirdPassive(data, index);
    }

    public bool HasPassive(PassiveSkillData data)
    {
        if (data == null) return false;
        if (firstPassiveInstance != null && firstPassiveInstance.passiveData == data) return true;
        if (secondPassiveInstance != null && secondPassiveInstance.passiveData == data) return true;
        if (thirdPassiveInstance != null && thirdPassiveInstance.passiveData == data) return true;
        return false;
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

    protected override ActiveSkillData GetSkillData(ActiveSkillData.SkillType type, int index) => type switch
    {
        ActiveSkillData.SkillType.Basic => skills.basicAbilities[index],
        ActiveSkillData.SkillType.Offensive => skills.offensiveAbilities[index],
        ActiveSkillData.SkillType.Mobility => skills.mobilityAbilities[index],
        ActiveSkillData.SkillType.Defensive => skills.defensiveAbilities[index],
        ActiveSkillData.SkillType.Utility => skills.utilityAbilities[index],
        ActiveSkillData.SkillType.Ultimate => skills.ultimateAbilities[index],
        _ => null
    };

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
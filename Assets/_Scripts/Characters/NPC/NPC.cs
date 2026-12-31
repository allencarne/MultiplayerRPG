using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class NPC : NetworkBehaviour, IInteractable
{
    [Header("Data")]
    public NPCData Data;
    public CharacterCustomizationData Custom;

    [Header("Components")]
    public NPCHead npcHead;
    [SerializeField] NPCStateMachine stateMachine;
    public CharacterStats stats;
    [SerializeField] NPCQuest npcQuest;
    [SerializeField] NPCDialogue npcDialogue;

    [Header("UI")]
    public PatienceBar PatienceBar;
    //public CastBar CastBar;

    [Header("Variables")]
    public string DisplayName => Data.NPCName;
    public NetworkVariable<Vector2> net_FacingDirection = new(new Vector2(0, -1),NetworkVariableReadPermission.Everyone,NetworkVariableWritePermission.Server);

    [Header("Sprites")]
    public SpriteRenderer NPCHeadSprite;
    public SpriteRenderer BodySprite;

    public SpriteRenderer HairSprite;
    public SpriteRenderer EyeSprite;
    public SpriteRenderer HelmSprite;

    public SpriteRenderer SwordSprite;
    public SpriteRenderer ShadowSprite;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            stats.net_TotalHealth.Value = Data.MaxHealth;
            stats.net_BaseHealth.Value = Data.MaxHealth;
            stats.net_CurrentHealth.Value = Data.MaxHealth;

            stats.net_BaseSpeed.Value = Data.Speed;
            stats.net_BaseDamage.Value = Data.Damage;
            stats.net_BaseAS.Value = Data.AttackSpeed;
            stats.net_BaseCDR.Value = Data.CoolDownRecution;
            stats.net_BaseArmor.Value = Data.Armor;
            stats.net_BaseHealthRegen.Value = Data.HealthRegeneration;

            stateMachine.Initialize();
        }

        ApplyFacingDirection(net_FacingDirection.Value);
        net_FacingDirection.OnValueChanged += OnFacingDirectionChanged;

        stats.OnCharacterDamaged.AddListener(TargetAttacker);
        stats.OnDeath.AddListener(Death);
        stats.OnCharacterDeath.AddListener(ClearTarget);

        // Start passive on spawn (no level requirement for enemies)
        if (Data != null && Data.PassiveAbility != null)
        {
            // Use index 0 by convention (you can change if EnemyData supports multiple passives)
            stateMachine.SetPassive(Data.PassiveAbility, 0);
        }
    }

    public override void OnNetworkDespawn()
    {
        // Ensure passive subscriptions are cleaned up
        if (stateMachine != null)
        {
            stateMachine.ClearPassive();
        }

        net_FacingDirection.OnValueChanged -= OnFacingDirectionChanged;

        stats.OnCharacterDamaged.RemoveListener(TargetAttacker);
        stats.OnDeath.RemoveListener(Death);
        stats.OnCharacterDeath.RemoveListener(ClearTarget);
    }

    private void Start()
    {
        NPCHeadSprite.color = Custom.skinColors[Data.skinColorIndex];
        BodySprite.color = Custom.skinColors[Data.skinColorIndex];

        HairSprite.color = Custom.hairColors[Data.hairColorIndex];

        Material eyemat = EyeSprite.material;
        eyemat.SetColor("_NewColor", Custom.eyeColors[Data.eyeColorIndex]);

        npcHead.SetHead(net_FacingDirection.Value);
        //npcHead.SetEyes(net_FacingDirection.Value);
        //npcHead.SetHair(net_FacingDirection.Value);
        //npcHead.SetHelm(net_FacingDirection.Value);

        SwordSprite.sprite = Data.Weapon;
    }

    public void Interact(PlayerInteract player)
    {
        PlayerQuest playerQuest = player.GetComponentInParent<PlayerQuest>();
        Quest quest = npcQuest?.GetAvailableQuest(playerQuest);

        if (playerQuest != null)
        {
            foreach (QuestProgress progress in playerQuest.activeQuests)
            {
                if (progress == null || progress.state != QuestState.InProgress) continue;

                foreach (QuestObjective objective in progress.objectives)
                {
                    if (objective.type == ObjectiveType.Talk && objective.ObjectiveID == Data.NPC_ID && !objective.IsCompleted)
                    {
                        // Increment the talk objective (will mark ReadyToTurnIn if required)
                        playerQuest.UpdateObjective(ObjectiveType.Talk, Data.NPC_ID, 1);

                    }
                }
            }
        }

        if (quest != null)
        {
            // Quest
            player.OpenQuestUI(quest, this);
            return;
        }

        if (Data.VendorItems != null && Data.VendorItems.Length != 0)
        {
            player.OpenShopUI(this);
            return;
        }

        if (Data.npcClass == NPCClass.Refiner)
        {
            player.OpenUpgradeUI(this);
            return;
        }

        // Dialogue
        player.OpenDialogueUI(Data.NPCName, npcDialogue);
    }

    void Death()
    {
        stateMachine.SetState(new NPCDeathState(stateMachine));
    }

    void TargetAttacker(NetworkObject attackerID)
    {
        if (stateMachine.state is NPCResetState) return;
        if (!attackerID.gameObject.CompareTag("Enemy")) return;

        if (stateMachine.Target == null)
        {
            stateMachine.Target = attackerID.transform;
            stateMachine.IsEnemyInRange = true;
        }

        if (stateMachine.Target != null && stateMachine.SecondTarget == null)
        {
            stateMachine.SecondTarget = attackerID.transform;
            stateMachine.IsEnemyInRange = true;
        }
    }

    void ClearTarget(NetworkObject attackerID)
    {
        NPCStateMachine npc = attackerID.GetComponent<NPCStateMachine>();
        if (npc != null) npc.Target = null;
    }

    void OnFacingDirectionChanged(Vector2 previous, Vector2 newDir)
    {
        ApplyFacingDirection(newDir);
    }

    void ApplyFacingDirection(Vector2 dir)
    {
        //stateMachine.HeadAnimator.SetFloat("Horizontal", dir.x);
        //stateMachine.HeadAnimator.SetFloat("Vertical", dir.y);
        //stateMachine.BodyAnimator.SetFloat("Horizontal", dir.x);
        //stateMachine.BodyAnimator.SetFloat("Vertical", dir.y);
        //stateMachine.ChestAnimator.SetFloat("Horizontal", dir.x);
        //stateMachine.ChestAnimator.SetFloat("Vertical", dir.y);
        //stateMachine.LegsAnimator.SetFloat("Horizontal", dir.x);
        //stateMachine.LegsAnimator.SetFloat("Vertical", dir.y);
        //stateMachine.SwordAnimator.SetFloat("Horizontal", dir.x);
        //stateMachine.SwordAnimator.SetFloat("Vertical", dir.y);
        //npcHead.SetEyes(dir);
        //npcHead.SetHair(dir);
        //npcHead.SetHelm(dir);

        stateMachine.Animator.SetDirection(dir);
        npcHead.SetHead(dir);
    }
}

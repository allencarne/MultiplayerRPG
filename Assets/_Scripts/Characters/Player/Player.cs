using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Player : NetworkBehaviour
{
    [Header("Components")]
    [SerializeField] PlayerStateMachine stateMachine;
    [SerializeField] PlayerStats stats;
    [SerializeField] PlayerInputHandler input;
    public Inventory PlayerInventory;

    [Header("ToolTip")]
    [SerializeField] GameObject toolTipPanel;
    [SerializeField] ToolTip toolTip;

    [Header("UI")]
    public Image[] playerImages;
    [SerializeField] Canvas playerUI;
    [SerializeField] GameObject cameraPrefab;
    [SerializeField] RectTransform playerUIRect;

    [Header("Testing")]
    [SerializeField] StatusEffectController statusEffects;
    [Tooltip("F1 applies this to yourself for 15 seconds. Must be a Buff.")]
    [SerializeField] StatusEffectDefinition testStatusEffect;

    public bool IsInteracting = false;
    public bool CanSellItems = false;
    public bool CanUpgradeItems = false;

    [Header("Ability Indexes")]
    public int FirstPassiveIndex = 0;
    public int SecondPassiveIndex = -1;
    public int ThirdPassiveIndex = -1;
    public int BasicIndex = 0;
    public int OffensiveIndex = -1;
    public int MobilityIndex = -1;
    public int DefensiveIndex = -1;
    public int UtilityIndex = -1;
    public int UltimateIndex = -1;

    public override void OnNetworkSpawn()
    {
        if (IsOwner) PlayerCamera();
        stats.OnDeath.AddListener(DeathClientRPC);
        stats.OnCharacterDeath.AddListener(ClearTarget);
    }

    public override void OnNetworkDespawn()
    {
        stats.OnDeath.RemoveListener(DeathClientRPC);
    }

    private void Update()
    {
        // Only allow the owner of this player object to run this code.
        if (!IsOwner) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.f1Key.wasPressedThisFrame && statusEffects != null)
            statusEffects.RequestApplyFromOwner(testStatusEffect, 1, 15f);

        if (keyboard.f2Key.wasPressedThisFrame)
            stateMachine.Buffs.replenishment.StartBuff(1, 5);
#endif
    }

    void PlayerCamera()
    {
        GameObject cameraInstance = Instantiate(cameraPrefab);
        CameraFollow cameraFollow = cameraInstance.GetComponent<CameraFollow>();
        cameraFollow.playerTransform = transform;
        cameraInstance.GetComponent<CameraZoom>().inputHandler = gameObject.GetComponent<PlayerInputHandler>();
        cameraInstance.GetComponent<CameraZoom>().GetPlayer();
        playerUI.worldCamera = cameraInstance.GetComponent<Camera>();
        input.cameraInstance = cameraInstance.GetComponent<Camera>();
    }

    [ClientRpc]
    void DeathClientRPC()
    {
        stateMachine.SetState(new PlayerDeathState(stateMachine));
    }

    void ClearTarget(NetworkObject attackerID)
    {
        EnemyStateMachine enemy = attackerID.GetComponent<EnemyStateMachine>();
        if (enemy != null)
        {
            if (enemy.SecondTarget != null)
            {
                enemy.Target = enemy.SecondTarget;
                enemy.SecondTarget = null;
                enemy.IsPlayerInRange = true;
            }
            else
            {
                enemy.Target = null;
                enemy.IsPlayerInRange = false;
            }
        }
    }

    public void ShowToolTip(InventorySlotData data)
    {
        toolTipPanel.SetActive(true);
        toolTipPanel.transform.SetAsLastSibling();
        toolTip.GetData(data);
        toolTip.UpdateToolTip();
    }

    public void ShowSkillToolTip(SkillData skill)
    {
        if (skill == null) return;

        toolTipPanel.SetActive(true);
        toolTipPanel.transform.SetAsLastSibling();
        toolTip.GetData(skill);
        toolTip.UpdateToolTip();
    }

    public void HideToolTip()
    {
        toolTipPanel.SetActive(false);
    }
}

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
    [Tooltip("The new tooltip, on PlayerUI/Tooltip Layer. While empty, the old ToolTip below is used.")]
    [SerializeField] private DataTooltipSource tooltips;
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

    /// <param name="hints">Optional: what clicking the item does here. Only the new tooltip shows them.</param>
    public void ShowToolTip(InventorySlotData data, TooltipActionSet hints = default)
    {
        if (tooltips != null)
        {
            tooltips.ShowItem(data, hints);
            return;
        }

        toolTipPanel.SetActive(true);
        toolTipPanel.transform.SetAsLastSibling();
        toolTip.GetData(data);
        toolTip.UpdateToolTip();
    }

    /// <param name="hints">Optional: what clicking the skill does here. Only the new tooltip shows them.</param>
    public void ShowSkillToolTip(SkillData skill, TooltipActionSet hints = default)
    {
        if (skill == null) return;
        if (tooltips != null)
        {
            tooltips.ShowSkill(skill, hints);
            return;
        }

        toolTipPanel.SetActive(true);
        toolTipPanel.transform.SetAsLastSibling();
        toolTip.GetData(skill);
        toolTip.UpdateToolTip();
    }

    /// <summary>A tooltip with just a title, text and optional icon, for things that aren't items or skills.</summary>
    public void ShowTextToolTip(string title, string body, Sprite icon)
    {
        if (tooltips != null)
        {
            tooltips.ShowText(title, body, icon);
            return;
        }

        toolTipPanel.SetActive(true);
        toolTipPanel.transform.SetAsLastSibling();
        toolTip.GetData(title, body, icon);
        toolTip.UpdateToolTip();
    }

    public void HideToolTip()
    {
        if (tooltips != null) tooltips.Hide();
        else toolTipPanel.SetActive(false);
    }
}

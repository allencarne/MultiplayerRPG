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
    [Tooltip("The shared tooltip's source on PlayerUI/Tooltip Layer, for items, skills and plain text.")]
    [SerializeField] private DataTooltipSource tooltips;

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

    private bool hasWarnedNoTooltips;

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

    /// <param name="hints">Optional: what clicking the item does here, shown at the bottom.</param>
    public void ShowToolTip(InventorySlotData data, TooltipActionSet hints = default)
    {
        if (HasTooltips()) tooltips.ShowItem(data, hints);
    }

    /// <param name="hints">Optional: what clicking the skill does here, shown at the bottom.</param>
    public void ShowSkillToolTip(SkillData skill, TooltipActionSet hints = default)
    {
        if (skill != null && HasTooltips()) tooltips.ShowSkill(skill, hints);
    }

    /// <summary>A tooltip with just a title, text and optional icon, for things that aren't items or skills.</summary>
    public void ShowTextToolTip(string title, string body, Sprite icon)
    {
        if (HasTooltips()) tooltips.ShowText(title, body, icon);
    }

    public void HideToolTip()
    {
        if (tooltips != null) tooltips.Hide();
    }

    // Warns once rather than on every hover.
    private bool HasTooltips()
    {
        if (tooltips != null) return true;
        if (!hasWarnedNoTooltips) Debug.LogWarning($"{name}: Player has no DataTooltipSource, so no tooltips show.", this);
        hasWarnedNoTooltips = true;
        return false;
    }
}

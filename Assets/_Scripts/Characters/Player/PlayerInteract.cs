using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : NetworkBehaviour
{
    [Header("Player")]
    [SerializeField] Player player;
    [SerializeField] PlayerQuest playerQuest;
    [SerializeField] PlayerUI playerUI;

    [Header("Input")]
    [SerializeField] PlayerInputHandler input;
    [SerializeField] PlayerInput playerInput;
    [SerializeField] InputActionReference interactAction;

    [Header("Text")]
    [SerializeField] TextMeshProUGUI interactText;
    [Tooltip("The key and the target's name show in the theme's Accent text colour.")]
    [SerializeField] private UIThemeSettings themeSettings;

    // Matches the old hard-coded green when no theme is assigned.
    private string HighlightHex => themeSettings != null && themeSettings.CurrentTheme != null
        ? ColorUtility.ToHtmlStringRGB(themeSettings.CurrentTheme.GetTextColor(UITextColorRole.Accent))
        : "00FF00";

    [Header("Panel")]
    [SerializeField] GameObject questPanel;
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] GameObject vendorPanel;
    [SerializeField] GameObject upgradePanel;

    [SerializeField] QuestInfoPanel questInfoPanel;
    [SerializeField] DialoguePanelUI dialoguePanelUI;
    [SerializeField] VendorInfoPanel vendorInfoPanel;
    [SerializeField] UpgradeUI upgradeInfoPanel;

    readonly List<IInteractable> interactablesInRange = new List<IInteractable>();

    IInteractable currentTarget;
    bool hasInteracted = false;

    public override void OnNetworkSpawn()
    {
        playerInput.onControlsChanged += OnControlsChanged;
    }

    public override void OnNetworkDespawn()
    {
        playerInput.onControlsChanged -= OnControlsChanged;
    }

    private void Start()
    {
        interactText.enabled = false;
    }

    private void Update()
    {
        if (!player.IsLocalPlayer) return;

        RefreshTarget();

        if (currentTarget == null) return;

        // Interact
        if (input.InteractInput)
        {
            if (player.IsInteracting || hasInteracted) return;
            player.IsInteracting = true;
            interactText.enabled = false;
            hasInteracted = true;
            currentTarget.Interact(this);
        }

        // Re-Interact - re-show the prompt once whatever UI we opened has closed,
        // as long as we're still standing near the same target
        if (!player.IsInteracting && hasInteracted)
        {
            interactText.enabled = true;
            hasInteracted = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!player.IsLocalPlayer) return;

        IInteractable interactable = collision.GetComponent<IInteractable>();
        if (interactable == null || interactablesInRange.Contains(interactable)) return;

        interactablesInRange.Add(interactable);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!player.IsLocalPlayer) return;

        IInteractable interactable = collision.GetComponent<IInteractable>();
        if (interactable == null) return;

        interactablesInRange.Remove(interactable);

        if (currentTarget == interactable)
        {
            SetTarget(null);

            // Preserve old exit behavior: close any open UI tied to this interactable
            CloseUI();
            questPanel.SetActive(false);
            dialoguePanel.SetActive(false);
            vendorPanel.SetActive(false);
            upgradePanel.SetActive(false);
        }
    }

    void RefreshTarget()
    {
        IInteractable closest = null;
        float closestDist = float.MaxValue;

        foreach (IInteractable interactable in interactablesInRange)
        {
            // IInteractable doesn't expose a Transform directly, but every
            // implementation is a MonoBehaviour, so we can get one via Component
            Transform t = ((Component)interactable).transform;
            float dist = (t.position - transform.position).sqrMagnitude;

            if (dist < closestDist)
            {
                closestDist = dist;
                closest = interactable;
            }
        }

        if (closest != currentTarget) SetTarget(closest);
    }

    void SetTarget(IInteractable target)
    {
        currentTarget = target;

        if (currentTarget == null)
        {
            interactText.enabled = false;
        }
        else
        {
            UpdateInteractText(currentTarget.DisplayName);
            interactText.enabled = true;
        }
    }

    public void OpenDialogueUI(string _name, NPCDialogue dialogue)
    {
        // Open first: the panel measures its text to type it out, which needs it active.
        playerUI._InteractUI();
        if (dialoguePanelUI != null) dialoguePanelUI.Open(_name, dialogue);
        else Debug.LogError($"{name}: PlayerInteract has no DialoguePanelUI to show {_name}'s dialogue.", this);
    }

    public void OpenQuestUI(Quest quest, NPC npc)
    {
        interactText.enabled = false;
        playerUI._QuestInfoUI();
        questInfoPanel.UpdateQuestInfo(npc, quest);
    }

    public void OpenShopUI(NPC npc)
    {
        player.CanSellItems = true;
        interactText.enabled = false;

        // Open first: the vendor's live portrait can only start on an active panel. _VendorUI toggles,
        // so if it closed an already-open shop there's nothing to fill.
        playerUI._VendorUI();
        if (!vendorPanel.activeSelf) return;

        vendorInfoPanel.ShowVendor(npc);
        foreach (Item item in npc.Data.VendorItems)
        {
            if (item == null || item.ItemStatRules == null)
            {
                Debug.LogWarning($"{name}: {npc.Data.NPCName} sells an item with no ItemStatRules; skipped it.", npc);
                continue;
            }
            InventorySlotData slot = item.ItemStatRules.BuildItemData(item);
            vendorInfoPanel.CreateItem(slot);
        }
    }

    public void OpenUpgradeUI(NPC npc)
    {
        player.CanUpgradeItems = true;
        interactText.enabled = false;

        // Open first: the refiner's live portrait can only start on an active panel. _UpgradeUI toggles,
        // so if it closed an already-open window there's nothing to fill.
        playerUI._UpgradeUI();
        if (!upgradePanel.activeSelf) return;
        upgradeInfoPanel.ShowRefiner(npc);
    }

    public void CloseUI()
    {
        // Called From: Dialogue Panel, QuestPanel, VendorPanel, UpgradePanel
        interactText.enabled = false;
        player.CanSellItems = false;
        player.CanUpgradeItems = false;
        player.IsInteracting = false;
        hasInteracted = true;
        vendorInfoPanel.RemoveItems();
        upgradeInfoPanel.CloseUpgradeUI();
    }

    private void UpdateInteractText(string name)
    {
        int bindingIndex = GetBindingIndexForCurrentScheme(playerInput.currentControlScheme);
        string bindName = interactAction.action.GetBindingDisplayString(bindingIndex);
        string highlight = HighlightHex;
        interactText.text = $"Press <color=#{highlight}>{bindName}</color> to Interact with <color=#{highlight}>{name}</color>";
    }

    private void OnControlsChanged(PlayerInput input)
    {
        UpdateInteractText(null);
    }

    private int GetBindingIndexForCurrentScheme(string scheme)
    {
        if (string.IsNullOrEmpty(scheme)) return 0;

        for (int i = 0; i < interactAction.action.bindings.Count; i++)
        {
            InputBinding binding = interactAction.action.bindings[i];
            if (binding.groups.Contains(scheme)) return i;
        }

        return 0;
    }
}
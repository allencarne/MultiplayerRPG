using UnityEngine;

/// <summary>
/// Reports what's waiting for the player on the Attributes, Skills and Inventory menu buttons:
/// unspent attribute points, talents to pick or new skills, and gear upgrades in the bags. The
/// NotificationCenter turns the counts into badges and callouts.
/// </summary>
/// <remarks>
/// The name is from when these were floating HUD buttons; PlayerUI still calls the Handle methods
/// whenever a panel opens or closes, which is how opening a panel counts as seeing what's in it.
/// Reads only values this client already has, so it sends nothing over the network.
/// </remarks>
public class AttributeSkillButtons : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] PlayerStats stats;
    [SerializeField] SkillPanelUI skillPanel;
    [Tooltip("The player's class and picked skills and talents.")]
    [SerializeField] PlayerSkillLoadout loadout;
    [SerializeField] Inventory inventory;

    [SerializeField] AttributePoints ap;
    [SerializeField] PlayerExperience exp;

    [Header("Panels")]
    [SerializeField] GameObject attributeUI;
    [SerializeField] GameObject skillUI;
    [SerializeField] GameObject inventoryUI;

    [Header("Notifications")]
    [SerializeField] NotificationCenter notifications;
    [SerializeField] NotificationChannel attributeChannel;
    [SerializeField] NotificationChannel skillChannel;
    [SerializeField] NotificationChannel inventoryChannel;

    private void Awake()
    {
        if (notifications == null || attributeChannel == null || skillChannel == null || inventoryChannel == null)
            Debug.LogError($"{name}: AttributeSkillButtons is missing its NotificationCenter or a channel, so the menu badges won't show.", this);
    }

    private void OnEnable()
    {
        stats.PlayerLevel.OnValueChanged += OnLevelChanged;
        stats.AttributePoints.OnValueChanged += OnAPChanged;

        ap.OnStatsApplied.AddListener(HandleAttributes);
        if (loadout != null) loadout.LoadoutChanged += HandleAllSkills;
        if (skillPanel != null) skillPanel.SeenLevelChanged += HandleAllSkills;
        inventory.OnInventoryChanged.AddListener(HandleInventory);
        exp.OnLevelUp.AddListener(HandleInventory);
    }

    private void OnDisable()
    {
        stats.PlayerLevel.OnValueChanged -= OnLevelChanged;
        stats.AttributePoints.OnValueChanged -= OnAPChanged;

        ap.OnStatsApplied.RemoveListener(HandleAttributes);
        if (loadout != null) loadout.LoadoutChanged -= HandleAllSkills;
        if (skillPanel != null) skillPanel.SeenLevelChanged -= HandleAllSkills;
        inventory.OnInventoryChanged.RemoveListener(HandleInventory);
        exp.OnLevelUp.RemoveListener(HandleInventory);
    }

    // Catches up on anything already waiting when the player arrives, such as points saved unspent.
    private void Start()
    {
        HandleAttributes();
        HandleAllSkills();
        HandleInventory();
    }

    void OnLevelChanged(int oldValue, int newValue)
    {
        HandleAttributes();
        HandleAllSkills();
    }

    void OnAPChanged(int oldValue, int newValue)
    {
        HandleAttributes();
    }

    public void HandleInventory()
    {
        Report(inventoryChannel, inventory.CountEquipmentUpgrades(), inventoryUI);
    }

    public void HandleAttributes()
    {
        Report(attributeChannel, stats.AttributePoints.Value, attributeUI);
    }

    // Skills and talents to pick, plus one for newly unlocked skills (the Skills panel tracks which are new).
    public void HandleAllSkills()
    {
        int count = CountChoicesToMake() + (skillPanel != null && skillPanel.HasNewUnlocks ? 1 : 0);
        Report(skillChannel, count, skillUI);
    }

    int CountChoicesToMake()
    {
        if (loadout == null || loadout.CurrentClass == null) return 0;
        SkillTreeLayout layout = loadout.CurrentClass.Layout;
        return loadout.Rules.CountSkillChoicesToMake(layout, loadout.Loadout, loadout.Level)
            + loadout.Rules.CountTalentChoicesToMake(layout, loadout.Loadout, loadout.Level);
    }

    // An open panel means the player is looking at it, so changes there aren't news.
    void Report(NotificationChannel channel, int count, GameObject panel)
    {
        if (notifications == null || channel == null) return;
        notifications.SetCount(channel, count, panel != null && panel.activeInHierarchy);
    }
}

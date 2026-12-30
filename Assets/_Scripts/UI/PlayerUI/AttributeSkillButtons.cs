using UnityEngine;

public class AttributeSkillButtons : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] PlayerUI playerUI;
    [SerializeField] Player player;
    [SerializeField] PlayerStats stats;
    [SerializeField] SkillPanelUI skillPanel;
    [Tooltip("The player's class and picked skills and talents.")]
    [SerializeField] PlayerSkillLoadout loadout;
    [SerializeField] Inventory inventory;

    [SerializeField] AttributePoints ap;
    [SerializeField] PlayerExperience exp;

    [Header("UI")]
    [SerializeField] GameObject attributeUI;
    [SerializeField] GameObject skillUI;
    [SerializeField] GameObject inventoryUI;

    [Header("Regular")]
    [SerializeField] GameObject attribute_Button;
    [SerializeField] GameObject skill_Button;
    [SerializeField] GameObject inventory_Button;

    [Header("Mobile")]
    [SerializeField] GameObject m_attribute_Button;
    [SerializeField] GameObject m_skill_Button;
    [SerializeField] GameObject m_inventory_Button;

    bool isMobile;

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

    private void Start()
    {
        if (Application.isMobilePlatform)
        {
            isMobile = true;
        }
    }

    void OnLevelChanged(int oldValue, int newValue)
    {
        UpdateUI();
    }

    void OnAPChanged(int oldValue, int newValue)
    {
        UpdateUI();
    }

    void UpdateUI()
    {
        HandleAttributes();
        HandleAllSkills();
    }

    public void HandleInventory()
    {
        bool hasUpgrade = inventory.HasEquipmentUpgrade();

        if (isMobile)
        {
            m_inventory_Button.SetActive(hasUpgrade && !inventoryUI.activeInHierarchy);
        }
        else
        {
            inventory_Button.SetActive(hasUpgrade && !inventoryUI.activeInHierarchy);
        }
    }

    public void HandleAttributes()
    {
        if (stats.AttributePoints.Value == 0)
        {
            attribute_Button.SetActive(false);
            m_attribute_Button.SetActive(false);
        }
        else
        {
            if (isMobile)
            {
                if (!attributeUI.activeInHierarchy) m_attribute_Button.SetActive(true);
            }
            else
            {
                if (!attributeUI.activeInHierarchy) attribute_Button.SetActive(true);
            }
        }
    }

    // Shows the Skill button while there's a talent to pick or something newly unlocked to look at.
    public void HandleAllSkills()
    {
        bool hasSomethingToDo = HasTalentChoicesToMake() || (skillPanel != null && skillPanel.HasNewUnlocks);
        bool isShown = hasSomethingToDo && !skillUI.activeInHierarchy;

        skill_Button.SetActive(isShown && !isMobile);
        m_skill_Button.SetActive(isShown && isMobile);
    }

    bool HasTalentChoicesToMake()
    {
        if (loadout == null || loadout.CurrentClass == null) return false;
        return loadout.Rules.CountTalentChoicesToMake(loadout.CurrentClass.Layout, loadout.Loadout, loadout.Level) > 0;
    }

    public void _AttributeButton()
    {
        playerUI._AttributeUI();
        attribute_Button.SetActive(false);
    }

    public void _SkillButton()
    {
        playerUI._SkillUI();
        skill_Button.SetActive(false);
    }

    public void _InventoryButton()
    {
        playerUI._InventoryUI();
        inventory_Button.SetActive(false);
    }

    public void _AttributeButton_M()
    {
        playerUI._AttributeUI();
        m_attribute_Button.SetActive(false);
    }

    public void _SkillButton_M()
    {
        playerUI._SkillUI();
        m_skill_Button.SetActive(false);
    }

    public void _InventoryButton_M()
    {
        playerUI._InventoryUI();
        m_inventory_Button.SetActive(false);
    }
}

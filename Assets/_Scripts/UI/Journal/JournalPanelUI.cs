using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Journal (the old Quest Log): a row of tabs (Quests, Enemies, Items, Combat, Achievements),
/// each showing its own page. Only the Quests tab has content for now; the others say so.
/// The HUD tracker opens it straight to a quest with OpenToQuest.
/// </summary>
public class JournalPanelUI : ThemedElement
{
    private const int QuestsTab = 0;

    [SerializeField] private PlayerUI playerUI;
    [SerializeField] private JournalQuestsTab questsTab;

    [Header("Tabs (same order in every list)")]
    [SerializeField] private Button[] tabButtons;
    [SerializeField] private TMP_Text[] tabLabels;
    [Tooltip("The line under the open tab.")]
    [SerializeField] private GameObject[] tabMarks;
    [SerializeField] private GameObject[] tabPages;

    private Color openColor = new Color(1f, 0.93f, 0.74f);
    private Color closedColor = new Color(0.86f, 0.8f, 0.7f);
    private int openTab;

    private void Awake()
    {
        if (tabButtons == null || tabPages == null || tabButtons.Length != tabPages.Length)
        {
            Debug.LogError($"{name}: JournalPanelUI needs one page per tab button.", this);
            return;
        }
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => ShowTab(index));
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ShowTab(openTab);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        openColor = theme.GetTextColor(UITextColorRole.Accent);
        closedColor = theme.GetTextColor(UITextColorRole.Secondary);
        ShowTab(openTab);
    }

    public void ShowTab(int index)
    {
        if (tabPages == null || index < 0 || index >= tabPages.Length) return;
        openTab = index;
        for (int i = 0; i < tabPages.Length; i++)
        {
            bool isOpen = i == index;
            SetActive(tabPages[i], isOpen);
            if (tabMarks != null && i < tabMarks.Length) SetActive(tabMarks[i], isOpen);
            if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null) tabLabels[i].color = isOpen ? openColor : closedColor;
        }
    }

    /// <summary>Opens the Journal (if it's closed) on the Quests tab, with this quest selected.</summary>
    public void OpenToQuest(Quest quest)
    {
        if (playerUI != null) playerUI.OpenQuestLogUI();
        else Debug.LogError($"{name}: JournalPanelUI has no PlayerUI to open the Journal with.", this);
        ShowTab(QuestsTab);
        if (questsTab != null) questsTab.Select(quest);
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive) target.SetActive(isActive);
    }
}

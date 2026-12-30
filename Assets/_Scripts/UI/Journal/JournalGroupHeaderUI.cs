using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A group heading in the Journal's quest list, such as "In Progress (2)". Clicking it opens or closes the group.</summary>
public class JournalGroupHeaderUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [Tooltip("Shows - when the group is open and + when it's closed.")]
    [SerializeField] private TMP_Text chevron;
    [Tooltip("Optional. If set, the count shows here and the label shows just the title.")]
    [SerializeField] private TMP_Text countText;
    [Tooltip("Optional. Punches the chevron when the group opens or closes.")]
    [SerializeField] private UIPunch chevronPunch;

    private JournalQuestGroup group;

    public event Action<JournalQuestGroup> Clicked;

    private void Awake()
    {
        if (button == null || label == null)
        {
            Debug.LogError($"{name}: JournalGroupHeaderUI is missing its button or label.", this);
            return;
        }
        button.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        if (chevronPunch != null) chevronPunch.Play(1.5f);
        Clicked?.Invoke(group);
    }

    public void Show(JournalQuestGroup shownGroup, string title, int count, bool isOpen)
    {
        group = shownGroup;
        if (countText != null) countText.text = count.ToString();
        if (label != null) label.text = countText != null ? title : $"{title} ({count})";
        if (chevron != null) chevron.text = isOpen ? "-" : "+";
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One quest in the Journal's list: its name, a mark when it's on the HUD tracker, and a highlight when selected.</summary>
public class JournalQuestRowUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [Tooltip("Shown while the quest is on the HUD tracker.")]
    [SerializeField] private GameObject trackedMark;
    [SerializeField] private GameObject selectedMark;
    [Tooltip("Optional. Slides the row in when it appears.")]
    [SerializeField] private UILayoutAppear appear;

    private Quest quest;

    public event Action<Quest> Clicked;

    public Button Button => button;

    /// <summary>Replays the row's entrance after a delay, so rows shown together cascade in.</summary>
    public void PlayAppear(float delay)
    {
        if (appear != null && appear.isActiveAndEnabled) appear.Play(delay);
    }

    private void Awake()
    {
        if (button == null || label == null)
        {
            Debug.LogError($"{name}: JournalQuestRowUI is missing its button or label.", this);
            return;
        }
        button.onClick.AddListener(() => Clicked?.Invoke(quest));
    }

    public void Show(Quest shownQuest, bool isTracked, bool isSelected, Color labelColor)
    {
        quest = shownQuest;
        if (label != null)
        {
            label.text = shownQuest != null ? shownQuest.QuestName : string.Empty;
            label.color = labelColor;
        }
        SetActive(trackedMark, isTracked);
        SetActive(selectedMark, isSelected);
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive) target.SetActive(isActive);
    }
}

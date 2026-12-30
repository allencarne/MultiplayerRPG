using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One tracked quest on the HUD tracker: its name (click to open it in the Journal), a ✕ to untrack
/// it, and a line per objective, or one "Return to..." line once it's ready to turn in. On PC the ✕
/// shows on hover; the mobile tracker shows it always, since phones can't hover.
/// </summary>
public class TrackerQuestEntryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Button titleButton;
    [SerializeField] private TMP_Text title;
    [SerializeField] private Button untrackButton;
    [Tooltip("Copied for each objective line. Kept inactive.")]
    [SerializeField] private TMP_Text lineTemplate;
    [SerializeField] private Transform lineArea;
    [Tooltip("On: the ✕ shows only while the pointer is over the quest (PC). Off: always (mobile).")]
    [SerializeField] private bool showsUntrackOnHover = true;

    private readonly List<TMP_Text> lines = new List<TMP_Text>();
    private Quest quest;
    private int lineCount;

    public event Action<Quest> Clicked;
    public event Action<Quest> UntrackClicked;

    private void Awake()
    {
        if (titleButton == null || title == null || lineTemplate == null || lineArea == null)
        {
            Debug.LogError($"{name}: TrackerQuestEntryUI is missing its title, line template or line area.", this);
            return;
        }
        titleButton.onClick.AddListener(() => Clicked?.Invoke(quest));
        if (untrackButton != null) untrackButton.onClick.AddListener(() => UntrackClicked?.Invoke(quest));
        ShowUntrack(!showsUntrackOnHover);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (showsUntrackOnHover) ShowUntrack(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (showsUntrackOnHover) ShowUntrack(false);
    }

    /// <summary>Starts drawing a quest. Follow with AddLine for each line, then EndLines.</summary>
    public void Begin(Quest shownQuest, string shownTitle)
    {
        quest = shownQuest;
        if (title != null) title.text = shownTitle;
        lineCount = 0;
    }

    public void AddLine(string text, Color color)
    {
        TMP_Text line = GetLine(lineCount++);
        if (line == null) return;
        line.text = text;
        line.color = color;
    }

    public void EndLines()
    {
        for (int i = lineCount; i < lines.Count; i++)
        {
            if (lines[i].gameObject.activeSelf) lines[i].gameObject.SetActive(false);
        }
    }

    private TMP_Text GetLine(int index)
    {
        if (lineTemplate == null || lineArea == null) return null;
        while (lines.Count <= index) lines.Add(Instantiate(lineTemplate, lineArea));
        TMP_Text line = lines[index];
        if (!line.gameObject.activeSelf) line.gameObject.SetActive(true);
        return line;
    }

    private void ShowUntrack(bool isShown)
    {
        if (untrackButton != null && untrackButton.gameObject.activeSelf != isShown) untrackButton.gameObject.SetActive(isShown);
    }
}

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One tracked quest on the HUD tracker: its name (click to open it in the Journal), a ✕ to untrack
/// it, and a line per objective, or one "Return to..." line once it's ready to turn in. On PC the ✕
/// shows on hover; the mobile tracker shows it always, since phones can't hover. Slides in when
/// tracked and out when untracked; a line that changes (an objective ticking up) punches and flashes.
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

    [Header("Juice (optional)")]
    [SerializeField] private UIAppear appear;
    [SerializeField] private UIPunch titlePunch;

    // The colour a line flashes when it changes: the theme's Accent, passed in by HudTrackerUI each draw.
    private Color flashColor = new Color(1f, 0.93f, 0.74f);
    private readonly List<TMP_Text> lines = new List<TMP_Text>();
    private readonly List<UIPunch> linePunches = new List<UIPunch>();
    private Quest quest;
    private int lineCount;
    private bool isRedraw;
    private bool wasReady;
    private bool hasChanged;

    public event Action<Quest> Clicked;
    public event Action<Quest> UntrackClicked;

    public Quest Quest => quest;
    public bool IsLeaving => appear != null && appear.IsHiding;

    /// <summary>True after EndLines if this draw showed something new: a fresh quest, or a line that changed.</summary>
    public bool HasChanged => hasChanged;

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
        if (showsUntrackOnHover && !IsLeaving) ShowUntrack(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (showsUntrackOnHover) ShowUntrack(false);
    }

    /// <summary>Turns the entry on (sliding in), or brings it back if it was sliding away.</summary>
    public void Show()
    {
        if (!gameObject.activeSelf)
        {
            quest = null;
            gameObject.SetActive(true);
        }
        else if (IsLeaving) appear.Play();
    }

    /// <summary>Slides the entry away, then turns it off.</summary>
    public void Leave()
    {
        if (!gameObject.activeSelf || IsLeaving) return;
        if (showsUntrackOnHover) ShowUntrack(false);
        if (appear != null && appear.isActiveAndEnabled) appear.Hide();
        else gameObject.SetActive(false);
    }

    /// <summary>Starts drawing a quest. Follow with AddLine for each line, then EndLines.</summary>
    /// <param name="readyColor">The colour the title flashes when the quest becomes ready to turn in.</param>
    /// <param name="lineFlashColor">The colour a line flashes when it changes.</param>
    public void Begin(Quest shownQuest, string shownTitle, bool isReady, Color readyColor, Color lineFlashColor)
    {
        flashColor = lineFlashColor;
        // Only changes to a quest already on screen are news; a fresh entry has nothing to compare.
        isRedraw = quest == shownQuest;
        hasChanged = !isRedraw;
        quest = shownQuest;
        if (title != null) title.text = shownTitle;
        if (isRedraw && isReady && !wasReady && titlePunch != null) titlePunch.Flash(readyColor);
        wasReady = isReady;
        lineCount = 0;
    }

    public void AddLine(string text, Color color)
    {
        int index = lineCount++;
        TMP_Text line = GetLine(index, out bool wasHidden);
        if (line == null) return;
        bool isLineNew = isRedraw && (wasHidden || line.text != text);
        if (isLineNew) hasChanged = true;
        line.text = text;

        UIPunch punch = linePunches[index];
        if (punch == null)
        {
            line.color = color;
            return;
        }
        punch.SetRestColor(color);
        if (isLineNew) punch.Flash(flashColor);
    }

    public void EndLines()
    {
        for (int i = lineCount; i < lines.Count; i++)
        {
            if (!lines[i].gameObject.activeSelf) continue;
            lines[i].gameObject.SetActive(false);
            hasChanged = true;
        }
    }

    private TMP_Text GetLine(int index, out bool wasHidden)
    {
        wasHidden = false;
        if (lineTemplate == null || lineArea == null) return null;
        while (lines.Count <= index)
        {
            TMP_Text copy = Instantiate(lineTemplate, lineArea);
            copy.gameObject.SetActive(false);
            lines.Add(copy);
            linePunches.Add(copy.GetComponent<UIPunch>());
        }
        TMP_Text line = lines[index];
        if (!line.gameObject.activeSelf)
        {
            wasHidden = true;
            line.gameObject.SetActive(true);
        }
        return line;
    }

    private void ShowUntrack(bool isShown)
    {
        if (untrackButton != null && untrackButton.gameObject.activeSelf != isShown) untrackButton.gameObject.SetActive(isShown);
    }
}

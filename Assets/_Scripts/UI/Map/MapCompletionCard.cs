using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The world map's top-left card: the area's name and level range, how much of it is finished (a bar
/// that fills as the map opens), and a line per counted kind (statues, chests) plus quests.
/// Totals come from the map's markers, so adding a statue to the scene adds it here.
/// </summary>
public class MapCompletionCard : MonoBehaviour
{
    [SerializeField] private TMP_Text areaName;
    [SerializeField] private TMP_Text levelRange;
    [SerializeField] private TMP_Text percent;
    [Tooltip("Its width grows from 0 to the completed share; anchored to the left of the bar.")]
    [SerializeField] private RectTransform barFill;
    [Tooltip("Filled in order: each counted marker kind in the icon set, then quests. Spare rows hide.")]
    [SerializeField] private MapCompletionRowUI[] rows;

    [Header("Quests")]
    [SerializeField] private PlayerQuest playerQuest;
    [SerializeField] private QuestList questList;
    [Tooltip("Used when the map's icon set has no quest icon.")]
    [SerializeField] private Sprite questIcon;

    [Header("Fill animation (seconds)")]
    [SerializeField] private float fillDelay = 0.35f;
    [SerializeField] private float fillDuration = 0.8f;

    private readonly MapCompletion completion = new MapCompletion();
    private float elapsed;
    private bool isFilling;

    public void Show(SceneMap sceneMap, MapIconSet icons)
    {
        MapDefinition definition = sceneMap.Definition;
        if (areaName != null) areaName.text = definition.DisplayName;
        if (levelRange != null) levelRange.SetText("Level {0}-{1}", definition.MinLevel, definition.MaxLevel);

        completion.Clear();
        int row = 0;
        if (icons != null)
        {
            foreach (MapIconEntry entry in icons.Entries)
            {
                if (!entry.CountsToCompletion) continue;
                CountMarkers(sceneMap, entry.Kind, out int done, out int total);
                if (total == 0) continue;
                completion.Add(done, total);
                // The finished colour: a not-yet colour such as a black statue would vanish on the dark card.
                ShowRow(row++, entry.Icon, icons.GetIconColor(entry, true), entry.CompletionLabel, done, total);
            }
        }
        if (CountQuests(out int questsDone, out int questTotal))
        {
            completion.Add(questsDone, questTotal);
            Sprite quests = icons != null && icons.QuestIcon != null ? icons.QuestIcon : questIcon;
            // White = no tint: the quest icon keeps its own colours.
            ShowRow(row++, quests, Color.white, "Quests", questsDone, questTotal);
        }
        HideRowsFrom(row);
        StartFill();
    }

    private void CountMarkers(SceneMap sceneMap, MapMarkerKind kind, out int done, out int total)
    {
        done = 0;
        total = 0;
        IReadOnlyList<MapMarkerRecord> markers = sceneMap.Markers;
        for (int i = 0; i < markers.Count; i++)
        {
            if (markers[i].Kind != kind) continue;
            total++;
            if (sceneMap.TryGetState(markers[i].Id, out IMapMarkerState state) && state.IsCompleted) done++;
        }
    }

    // Counted the way the Journal does: from the player's own quest progress.
    private bool CountQuests(out int done, out int total)
    {
        done = 0;
        total = 0;
        if (questList == null || questList.QuestDatabase == null) return false;
        foreach (Quest quest in questList.QuestDatabase) if (quest != null) total++;
        if (playerQuest != null && playerQuest.activeQuests != null)
        {
            foreach (QuestProgress progress in playerQuest.activeQuests)
            {
                if (progress != null && progress.state == QuestState.Completed) done++;
            }
        }
        return total > 0;
    }

    private void ShowRow(int index, Sprite icon, Color iconColor, string label, int done, int total)
    {
        if (rows == null || index >= rows.Length || rows[index] == null) return;
        rows[index].Show(icon, iconColor, label, done, total);
    }

    private void HideRowsFrom(int index)
    {
        if (rows == null) return;
        for (int i = index; i < rows.Length; i++) if (rows[i] != null) rows[i].gameObject.SetActive(false);
    }

    private void StartFill()
    {
        elapsed = -fillDelay;
        isFilling = true;
        ApplyFill(0f);
    }

    private void Update()
    {
        if (!isFilling) return;
        elapsed += Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        float t = fillDuration > 0f ? Mathf.Clamp01(elapsed / fillDuration) : 1f;
        ApplyFill(Mathf.SmoothStep(0f, completion.Fraction, t));
        if (t >= 1f) isFilling = false;
    }

    private void ApplyFill(float fraction)
    {
        if (barFill != null) barFill.anchorMax = new Vector2(fraction, barFill.anchorMax.y);
        // The count lands exactly on the real percent at the end, never rounding up early.
        int shownPercent = isFilling && elapsed < fillDuration ? Mathf.FloorToInt(fraction * 100f) : completion.Percent;
        if (percent != null) percent.SetText("{0}%", Mathf.Min(shownPercent, completion.Percent));
    }
}

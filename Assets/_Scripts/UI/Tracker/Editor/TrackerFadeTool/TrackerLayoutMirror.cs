using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Mirrors the tracker's layout so it lines up with the right edge: texts aligned
/// right, layout groups anchored upper right with their padding swapped, each section heading's
/// chevron and count swapped, and a quest's ✕ moved to the left of its name. The mobile tracker is a
/// variant of the desktop one, so its current values are read first and written back afterwards.
/// </summary>
/// <remarks>Finds every part through the tracker's own serialized references, so object names don't matter.</remarks>
public class TrackerLayoutMirror
{
    private readonly List<string> report;

    public TrackerLayoutMirror(List<string> report)
    {
        this.report = report;
    }

    public List<Vector2> Read(GameObject trackerRoot)
    {
        List<Vector2> values = new List<Vector2>();
        foreach (TrackerLayoutEdit edit in Collect(trackerRoot)) values.Add(edit.Read());
        return values;
    }

    public void AlignRight(GameObject trackerRoot)
    {
        List<TrackerLayoutEdit> edits = Collect(trackerRoot);
        foreach (TrackerLayoutEdit edit in edits) edit.WriteRight();
        report.Add($"Aligned {trackerRoot.name} to the right ({edits.Count} values).");
    }

    public void Restore(GameObject trackerRoot, List<Vector2> values)
    {
        List<TrackerLayoutEdit> edits = Collect(trackerRoot);
        if (edits.Count != values.Count)
        {
            report.Add($"FAILED: {trackerRoot.name} has {edits.Count} layout values but {values.Count} were read. Check its layout by hand.");
            return;
        }
        for (int i = 0; i < edits.Count; i++) edits[i].Write(values[i]);
        report.Add($"Kept {trackerRoot.name} left-aligned ({edits.Count} values written back as overrides).");
    }

    private List<TrackerLayoutEdit> Collect(GameObject trackerRoot)
    {
        List<TrackerLayoutEdit> edits = new List<TrackerLayoutEdit>();
        HudTrackerUI tracker = trackerRoot.GetComponent<HudTrackerUI>();
        if (tracker == null)
        {
            report.Add($"FAILED: {trackerRoot.name} has no HudTrackerUI on its root.");
            return edits;
        }
        SerializedObject fields = new SerializedObject(tracker);
        AddGroup(edits, trackerRoot);
        AddSection(edits, Reference<TrackerSectionUI>(fields, "eventSection"));
        AddSection(edits, Reference<TrackerSectionUI>(fields, "questSection"));
        AddQuestTemplate(edits, Reference<TrackerQuestEntryUI>(fields, "questTemplate"));
        AddEventTemplate(edits, Reference<TrackerEventEntryUI>(fields, "eventTemplate"));
        return edits;
    }

    private void AddSection(List<TrackerLayoutEdit> edits, TrackerSectionUI section)
    {
        if (section == null) return;
        SerializedObject fields = new SerializedObject(section);
        AddGroup(edits, section.gameObject);
        AddGroup(edits, Reference<GameObject>(fields, "body"));

        Button header = Reference<Button>(fields, "header");
        TMP_Text title = header != null ? FindText(header.transform, "Title") : null;
        TMP_Text count = Reference<TMP_Text>(fields, "countText");
        TMP_Text chevron = Reference<TMP_Text>(fields, "chevronText");
        AddRect(edits, title);
        AddText(edits, title);
        AddRect(edits, count);
        AddText(edits, count);
        AddRect(edits, chevron);
    }

    private void AddQuestTemplate(List<TrackerLayoutEdit> edits, TrackerQuestEntryUI entry)
    {
        if (entry == null) return;
        SerializedObject fields = new SerializedObject(entry);
        AddGroup(edits, entry.gameObject);
        TMP_Text title = Reference<TMP_Text>(fields, "title");
        AddRect(edits, title);
        AddText(edits, title);
        AddRect(edits, Reference<Button>(fields, "untrackButton"));
        AddText(edits, Reference<TMP_Text>(fields, "lineTemplate"));
        Transform lineArea = Reference<Transform>(fields, "lineArea");
        AddGroup(edits, lineArea != null ? lineArea.gameObject : null);
    }

    private void AddEventTemplate(List<TrackerLayoutEdit> edits, TrackerEventEntryUI entry)
    {
        if (entry == null) return;
        SerializedObject fields = new SerializedObject(entry);
        AddGroup(edits, entry.gameObject);
        AddText(edits, Reference<TMP_Text>(fields, "nameText"));
        AddText(edits, Reference<TMP_Text>(fields, "objectiveText"));
        AddText(edits, Reference<TMP_Text>(fields, "timerText"));
    }

    // Flipping anchors, pivot and position across the middle swaps the left and right insets, whatever the anchors are.
    private void AddRect(List<TrackerLayoutEdit> edits, Component part)
    {
        if (part == null) return;
        RectTransform rect = (RectTransform)part.transform;
        edits.Add(new TrackerLayoutEdit(rect, "m_AnchorMin", new Vector2(1f - rect.anchorMax.x, rect.anchorMin.y)));
        edits.Add(new TrackerLayoutEdit(rect, "m_AnchorMax", new Vector2(1f - rect.anchorMin.x, rect.anchorMax.y)));
        edits.Add(new TrackerLayoutEdit(rect, "m_Pivot", new Vector2(1f - rect.pivot.x, rect.pivot.y)));
        edits.Add(new TrackerLayoutEdit(rect, "m_AnchoredPosition", new Vector2(-rect.anchoredPosition.x, rect.anchoredPosition.y)));
    }

    private void AddText(List<TrackerLayoutEdit> edits, TMP_Text text)
    {
        if (text == null) return;
        HorizontalAlignmentOptions alignment = text.horizontalAlignment;
        if (alignment == HorizontalAlignmentOptions.Left) alignment = HorizontalAlignmentOptions.Right;
        else if (alignment == HorizontalAlignmentOptions.Right) alignment = HorizontalAlignmentOptions.Left;
        edits.Add(new TrackerLayoutEdit(text, "m_HorizontalAlignment", (int)alignment));
    }

    private void AddGroup(List<TrackerLayoutEdit> edits, GameObject owner)
    {
        if (owner == null || !owner.TryGetComponent(out HorizontalOrVerticalLayoutGroup group)) return;
        edits.Add(new TrackerLayoutEdit(group, "m_ChildAlignment", (int)MirrorAnchor(group.childAlignment)));
        edits.Add(new TrackerLayoutEdit(group, "m_Padding.m_Left", group.padding.right));
        edits.Add(new TrackerLayoutEdit(group, "m_Padding.m_Right", group.padding.left));
    }

    // TextAnchor runs left, centre, right in each row, so a mirror swaps the first and last of the row.
    private TextAnchor MirrorAnchor(TextAnchor anchor)
    {
        int column = (int)anchor % 3;
        return column == 1 ? anchor : (TextAnchor)((int)anchor - column + (2 - column));
    }

    private TMP_Text FindText(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child == null) report.Add($"WARNING: {parent.name} has no {childName}, so it isn't aligned.");
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private T Reference<T>(SerializedObject fields, string path) where T : Object
    {
        SerializedProperty property = fields.FindProperty(path);
        T value = property != null ? property.objectReferenceValue as T : null;
        if (value == null) report.Add($"WARNING: {fields.targetObject.name} has no {path}, so it isn't aligned.");
        return value;
    }
}

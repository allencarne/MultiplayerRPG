using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Attribute migration. Finds the old panel's pieces in the player
/// prefab: the scripts to re-wire, the header buttons to keep (they're already wired to PlayerUI and
/// UIZoom), and what each old stat row showed.
/// </summary>
public class AttributePanelParts
{
    private const string StatRowPrefix = "Stat - ";

    private readonly List<LegacyStatRow> legacyRows = new List<LegacyStatRow>();

    public RectTransform Root { get; private set; }
    public PlayerUI PlayerUI { get; private set; }
    public AttributeUI AttributeUI { get; private set; }
    public AttributePoints AttributePoints { get; private set; }
    public PlayerStats Stats { get; private set; }
    public Transform OldTitleBar { get; private set; }
    public Transform OldAttributes { get; private set; }
    public DragUI OldDrag { get; private set; }
    public Button CloseButton { get; private set; }
    public Button ZoomInButton { get; private set; }
    public Button ZoomOutButton { get; private set; }
    public IReadOnlyList<LegacyStatRow> LegacyRows => legacyRows;

    public bool TryRead(GameObject prefabRoot, out string problem)
    {
        PlayerUI = prefabRoot.GetComponentInChildren<PlayerUI>(true);
        AttributePoints = prefabRoot.GetComponentInChildren<AttributePoints>(true);
        Stats = prefabRoot.GetComponentInChildren<PlayerStats>(true);
        if (PlayerUI == null || AttributePoints == null || Stats == null)
            return Fail("Couldn't find PlayerUI, AttributePoints and PlayerStats in the player prefab.", out problem);

        GameObject panel = new SerializedObject(PlayerUI).FindProperty("attributePanel")?.objectReferenceValue as GameObject;
        if (panel == null) return Fail("PlayerUI's Attribute Panel reference is empty.", out problem);
        Root = (RectTransform)panel.transform;
        AttributeUI = panel.GetComponent<AttributeUI>();
        if (AttributeUI == null) return Fail($"'{panel.name}' has no AttributeUI.", out problem);

        return TryReadNamedObjects(out problem) && TryReadLegacyRows(out problem);
    }

    // These have no script reference to them, so they are found by name inside the panel.
    private bool TryReadNamedObjects(out string problem)
    {
        OldTitleBar = Find("TitleBar");
        OldAttributes = Find("Attributes");
        OldDrag = OldTitleBar != null ? OldTitleBar.GetComponent<DragUI>() : null;
        CloseButton = FindButton("_CloseButton");
        ZoomInButton = FindButton("_+");
        ZoomOutButton = FindButton("_-");

        problem = null;
        if (OldTitleBar == null || OldDrag == null) problem = "Couldn't find the panel's 'TitleBar' with its DragUI.";
        else if (CloseButton == null || ZoomInButton == null || ZoomOutButton == null) problem = "Couldn't find the '_CloseButton', '_+' and '_-' buttons.";
        else if (OldAttributes == null) problem = "Couldn't find the panel's 'Attributes' list.";
        return problem == null;
    }

    private bool TryReadLegacyRows(out string problem)
    {
        legacyRows.Clear();
        foreach (Transform child in OldAttributes)
        {
            if (!child.name.StartsWith(StatRowPrefix)) continue;
            string statName = child.name.Substring(StatRowPrefix.Length).Replace(" ", string.Empty);
            if (!Enum.TryParse(statName, out StatType stat)) return Fail($"Couldn't tell which stat '{child.name}' is.", out problem);

            Image icon = child.Find("Icon")?.GetComponent<Image>();
            TMP_Text label = child.Find("Text - Name")?.GetComponent<TMP_Text>();
            string displayName = label != null && !string.IsNullOrWhiteSpace(label.text) ? label.text.Trim() : stat.ToString();
            legacyRows.Add(new LegacyStatRow(stat, displayName, icon != null ? icon.sprite : null, label != null ? label.color : Color.white));
        }

        int statCount = Enum.GetValues(typeof(StatType)).Length;
        problem = legacyRows.Count == statCount ? null : $"Expected {statCount} 'Stat - ' rows, found {legacyRows.Count}.";
        return problem == null;
    }

    private Transform Find(string objectName)
    {
        foreach (Transform child in Root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == objectName) return child;
        }
        return null;
    }

    private Button FindButton(string objectName) => Find(objectName) is Transform found ? found.GetComponent<Button>() : null;

    private bool Fail(string message, out string problem)
    {
        problem = message;
        return false;
    }
}

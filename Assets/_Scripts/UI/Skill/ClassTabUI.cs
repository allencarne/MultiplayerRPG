using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A class tab in the Skill panel. The player's own class is written in gold; the tab being viewed
/// shows a bar under its name.
/// </summary>
public class ClassTabUI : ThemedElement
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [Tooltip("Shown under the tab while it's the one being viewed.")]
    [SerializeField] private GameObject viewedMarker;

    private Color ownColor = new Color(1f, 0.93f, 0.74f);
    private Color otherColor = Color.white;
    private bool isOwn;
    private Action<ClassDefinition> clicked;

    public ClassDefinition Definition { get; private set; }
    public Button Button => button;

    private void Awake()
    {
        if (button == null || label == null)
        {
            Debug.LogError($"{name}: ClassTabUI is missing its button or label.", this);
            return;
        }
        button.onClick.AddListener(HandleClick);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        ownColor = theme.GetTextColor(UITextColorRole.Accent);
        otherColor = theme.GetTextColor(UITextColorRole.Primary);
        ApplyColor();
    }

    public void Bind(ClassDefinition definition, Action<ClassDefinition> onClicked)
    {
        Definition = definition;
        clicked = onClicked;
        if (label != null) label.text = definition.DisplayName;
    }

    public void SetState(bool isViewed, bool isOwnClass)
    {
        isOwn = isOwnClass;
        if (viewedMarker != null && viewedMarker.activeSelf != isViewed) viewedMarker.SetActive(isViewed);
        ApplyColor();
    }

    private void HandleClick() => clicked?.Invoke(Definition);

    private void ApplyColor()
    {
        if (label != null) label.color = isOwn ? ownColor : otherColor;
    }
}

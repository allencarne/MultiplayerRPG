using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tooltip card itself: shows a TooltipContent, hiding every part that's empty, and sizes itself
/// to fit, from a one-line label up to a full item card. Every tooltip in the game uses this prefab,
/// so a change to Prefab_UI_Kit_Tooltip changes them all.
/// </summary>
/// <remarks>
/// It only draws; where it goes and when it shows are up to the presenter. Its width is worked out
/// here because a ContentSizeFitter alone would stretch a wrapping text to one long line.
/// It never blocks the mouse, or it could steal the hover from what it describes and flicker.
/// </remarks>
[RequireComponent(typeof(RectTransform))]
public class TooltipView : ThemedElement
{
    // One hint a line: a list such as "[Right Click] Sell, Split, Drop" would wrap mid-hint on one line.
    private const char HintSeparator = '\n';

    [Header("Header")]
    [SerializeField] private GameObject header;
    [Tooltip("The kit Slot holding the icon. Hidden when there's no icon.")]
    [SerializeField] private GameObject iconSlot;
    [SerializeField] private Image icon;
    [Tooltip("Fills the slot behind the icon, such as an item's rarity.")]
    [SerializeField] private Image iconBackground;
    [Tooltip("Outlines the slot, such as an item's quality.")]
    [SerializeField] private Image iconBorder;
    [Tooltip("Its colour is set here, not by its ThemedText, so an item's rarity colour isn't overwritten.")]
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle;

    [Header("Below the header")]
    [Tooltip("Between the header and the rest. Hidden when there's nothing below the header.")]
    [SerializeField] private GameObject divider;
    [SerializeField] private TMP_Text body;
    [SerializeField] private TMP_Text footer;
    [Tooltip("The small grey action hints at the bottom.")]
    [SerializeField] private TMP_Text hints;

    [Header("Size (UI pixels)")]
    [SerializeField] private float minWidth = 24f;
    [Tooltip("Text wraps past this.")]
    [SerializeField] private float maxWidth = 140f;

    private readonly StringBuilder hintText = new StringBuilder();
    private RectTransform rect;
    private VerticalLayoutGroup layout;
    private HorizontalLayoutGroup headerLayout;
    private Color themeTitleColor = Color.white;
    private Color themeFooterColor = Color.white;
    private Color themeHighlightColor = new Color(1f, 0.85f, 0.3f);
    private TooltipContent shown;
    private bool isReady;

    public RectTransform Rect => rect;

    private void Awake()
    {
        rect = (RectTransform)transform;
        layout = GetComponent<VerticalLayoutGroup>();
        if (header != null) headerLayout = header.GetComponent<HorizontalLayoutGroup>();
        isReady = HasParts();
    }

    /// <summary>Shows this content and resizes to fit it. Call again after the content changes.</summary>
    public void Show(TooltipContent content)
    {
        if (!isReady || content == null) return;
        shown = content;

        ShowHeader(content);
        ShowText(body, content.Body);
        ShowText(footer, content.Footer);
        footer.color = content.IsFooterHighlighted ? themeHighlightColor : themeFooterColor;
        ShowText(hints, FormatHints(content));
        bool hasBelow = body.gameObject.activeSelf || footer.gameObject.activeSelf || hints.gameObject.activeSelf;
        SetActive(divider, header.activeSelf && hasBelow);

        FitWidth();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        themeTitleColor = theme.GetTextColor(UITextColorRole.Primary);
        themeFooterColor = theme.GetTextColor(UITextColorRole.Primary);
        themeHighlightColor = theme.GetTextColor(UITextColorRole.Accent);
        if (!isReady || shown == null) return;
        title.color = shown.TitleColor ?? themeTitleColor;
        footer.color = shown.IsFooterHighlighted ? themeHighlightColor : themeFooterColor;
    }

    private void ShowHeader(TooltipContent content)
    {
        SetActive(header, content.HasHeader);
        if (!content.HasHeader) return;

        bool hasIcon = content.Icon != null;
        SetActive(iconSlot, hasIcon);
        if (hasIcon)
        {
            icon.sprite = content.Icon;
            icon.color = content.IconTint;
            icon.enabled = true;
            ShowTint(iconBackground, content.IconBackground);
            ShowTint(iconBorder, content.IconBorder);
        }

        ShowText(title, content.Title);
        title.color = content.TitleColor ?? themeTitleColor;
        ShowText(subtitle, content.Subtitle);
    }

    private void ShowTint(Image image, Color? color)
    {
        if (image == null) return;
        image.enabled = color.HasValue;
        if (color.HasValue) image.color = color.Value;
    }

    private string FormatHints(TooltipContent content)
    {
        if (content.Hints.Count == 0) return null;
        hintText.Clear();
        for (int i = 0; i < content.Hints.Count; i++)
        {
            if (i > 0) hintText.Append(HintSeparator);
            TooltipHint hint = content.Hints[i];
            // "[I] Open": brackets keep a key name from reading as part of the sentence.
            hintText.Append('[').Append(hint.Control).Append("] ").Append(hint.Action);
        }
        return hintText.ToString();
    }

    // As wide as the widest line needs, between the min and max; text wraps once it reaches the max.
    private void FitWidth()
    {
        float headerWidth = 0f;
        if (header.activeSelf)
        {
            headerWidth = Mathf.Max(PreferredWidth(title), PreferredWidth(subtitle));
            if (iconSlot.activeSelf) headerWidth += IconSlotWidth() + headerLayout.spacing;
            headerWidth += headerLayout.padding.horizontal;
        }

        float contentWidth = Mathf.Max(headerWidth, PreferredWidth(body), PreferredWidth(footer), PreferredWidth(hints));
        float width = Mathf.Clamp(Mathf.Ceil(contentWidth) + layout.padding.horizontal, minWidth, maxWidth);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    private float IconSlotWidth()
    {
        LayoutElement element = iconSlot.GetComponent<LayoutElement>();
        return element != null ? element.preferredWidth : ((RectTransform)iconSlot.transform).rect.width;
    }

    private float PreferredWidth(TMP_Text text)
    {
        if (text == null || !text.gameObject.activeSelf) return 0f;
        return text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x;
    }

    private void ShowText(TMP_Text text, string value)
    {
        bool hasValue = !string.IsNullOrEmpty(value);
        SetActive(text.gameObject, hasValue);
        if (hasValue) text.text = value;
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target.activeSelf != isActive) target.SetActive(isActive);
    }

    private bool HasParts()
    {
        bool hasParts = header != null && iconSlot != null && icon != null && title != null && subtitle != null
            && divider != null && body != null && footer != null && hints != null && layout != null && headerLayout != null;
        if (!hasParts) Debug.LogError($"{name}: TooltipView is missing one of its parts or layout groups. Rebuild Prefab_UI_Kit_Tooltip.", this);
        return hasParts;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The little card shown while hovering a map marker: its name, what it is, whether the player has
/// finished it, and its description. Sits beside the marker and flips to stay on screen.
/// </summary>
public class MapTooltip : ThemedElement
{
    private const float Gap = 10f;

    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text kind;
    [SerializeField] private TMP_Text state;
    [SerializeField] private TMP_Text description;

    private Color doneColor = new Color(1f, 0.76f, 0.28f);
    private Color notDoneColor = new Color(0.86f, 0.8f, 0.7f);
    private MapMarkerIcon current;
    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (card == null) Debug.LogError($"{name}: MapTooltip has no card to show.", this);
        else card.gameObject.SetActive(false);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        doneColor = theme.GetTextColor(UITextColorRole.Accent);
        notDoneColor = theme.GetTextColor(UITextColorRole.Secondary);
    }

    public void Show(MapMarkerIcon marker)
    {
        if (card == null) return;
        current = marker;
        Fill(marker);
        card.gameObject.SetActive(true); // A UIAppear on the card pops it in when it turns on.
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        PlaceBeside((RectTransform)marker.transform);
    }

    /// <summary>Hides the card if it's showing this marker; leaving one marker for another just moves it.</summary>
    public void Hide(MapMarkerIcon marker)
    {
        if (current != marker || card == null) return;
        current = null;
        card.gameObject.SetActive(false);
    }

    /// <summary>Re-reads a marker whose text changed while shown, such as an event's time left.</summary>
    public void Refresh(MapMarkerIcon marker)
    {
        if (current != marker || card == null || !card.gameObject.activeSelf) return;
        Fill(marker);
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
    }

    private void Fill(MapMarkerIcon marker)
    {
        MapIconEntry entry = marker.Entry;
        SetText(title, marker.Record.DisplayName);
        SetText(kind, entry.KindLabel);
        SetText(description, marker.Record.Description);
        if (state == null) return;
        string note = marker.Note;
        if (!string.IsNullOrEmpty(note))
        {
            state.gameObject.SetActive(true);
            state.text = note;
            state.color = doneColor; // A quest to act on stands out, like a finished statue.
            return;
        }
        state.gameObject.SetActive(marker.HasState);
        state.text = marker.IsCompleted ? entry.DoneText : entry.NotDoneText;
        state.color = marker.IsCompleted ? doneColor : notDoneColor;
    }

    private void SetText(TMP_Text text, string value)
    {
        if (text == null) return;
        text.gameObject.SetActive(!string.IsNullOrEmpty(value));
        text.text = value;
    }

    // To the right of the marker, or the left if that would leave the screen; kept inside top and bottom.
    private void PlaceBeside(RectTransform marker)
    {
        RectTransform area = (RectTransform)card.parent;
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(eventCamera, marker.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, eventCamera, out Vector2 local);

        Rect bounds = area.rect;
        Vector2 size = card.rect.size;
        float markerHalf = marker.rect.width * 0.5f;
        bool fitsRight = local.x + markerHalf + Gap + size.x <= bounds.xMax;
        float x = fitsRight ? local.x + markerHalf + Gap : local.x - markerHalf - Gap - size.x;
        float y = Mathf.Clamp(local.y + size.y * 0.5f, bounds.yMin + size.y, bounds.yMax);

        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0f, 1f);
        card.anchoredPosition = new Vector2(Mathf.Round(x - bounds.center.x), Mathf.Round(y - bounds.center.y));
    }
}

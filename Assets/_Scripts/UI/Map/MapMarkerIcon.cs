using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One marker on a map: an icon (or just a name, for areas) pinned to its spot on the picture.
/// Hovering shows the map's tooltip and gives the icon a little bounce. A statue or chest finished
/// while the map is showing switches to its done look straight away, with a bounce.
/// </summary>
public class MapMarkerIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [Tooltip("Optional: what's shown and hidden with the name, such as the plate behind it. Empty uses the label.")]
    [SerializeField] private GameObject labelRoot;
    [Tooltip("Optional: bounces when hovered, and when finished.")]
    [SerializeField] private UIPunch hoverPunch;
    [Tooltip("Optional: pops in when the map opens.")]
    [SerializeField] private UIAppear appear;

    private MapTooltip tooltip;
    private IMapMarkerState state;

    public MapMarkerRecord Record { get; private set; }
    public MapIconEntry Entry { get; private set; }
    public bool HasState => state != null;
    public bool IsCompleted => state != null && state.IsCompleted;

    /// <param name="normalized">Its place on the picture: (0,0) bottom-left, (1,1) top-right.</param>
    public void Bind(MapMarkerRecord record, MapIconEntry entry, Vector2 normalized, IMapMarkerState markerState, MapTooltip mapTooltip)
    {
        Record = record;
        Entry = entry;
        tooltip = mapTooltip;
        Watch(markerState);

        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = normalized;
        rect.anchorMax = normalized;
        rect.anchoredPosition = Vector2.zero;

        if (icon != null) icon.gameObject.SetActive(!entry.IsNameOnly);
        ShowState();
        if (label != null)
        {
            label.text = record.DisplayName;
            (labelRoot != null ? labelRoot : label.gameObject).SetActive(entry.ShowsName);
        }
    }

    /// <summary>Pops the marker in after a delay, so a map full of them ripples in.</summary>
    public void PlayEntrance(float delay)
    {
        if (appear != null) appear.Play(delay);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverPunch != null) hoverPunch.Play();
        if (tooltip != null) tooltip.Show(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltip != null) tooltip.Hide(this);
    }

    private void OnDisable()
    {
        if (tooltip != null) tooltip.Hide(this);
    }

    private void OnDestroy() => Watch(null);

    private void Watch(IMapMarkerState markerState)
    {
        if (state != null) state.StateChanged -= HandleStateChanged;
        state = markerState;
        if (state != null) state.StateChanged += HandleStateChanged;
    }

    private void HandleStateChanged()
    {
        ShowState();
        if (hoverPunch != null && isActiveAndEnabled) hoverPunch.Play();
    }

    private void ShowState()
    {
        if (icon == null || Entry == null) return;
        bool isDone = IsCompleted;
        icon.sprite = isDone ? Entry.CompletedIcon : Entry.Icon;
        icon.color = isDone ? Entry.CompletedColor : Entry.IconColor;
    }
}

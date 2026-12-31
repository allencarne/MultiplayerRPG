using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One marker on the world map: an icon (or just a name, for areas) pinned to its spot on the picture.
/// Hovering shows the map's tooltip and gives the icon a little bounce.
/// </summary>
public class MapMarkerIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [Tooltip("Optional: what's shown and hidden with the name, such as the plate behind it. Empty uses the label.")]
    [SerializeField] private GameObject labelRoot;
    [Tooltip("Optional: bounces when hovered.")]
    [SerializeField] private UIPunch hoverPunch;
    [Tooltip("Optional: pops in when the map opens.")]
    [SerializeField] private UIAppear appear;

    private MapTooltip tooltip;

    public MapMarkerRecord Record { get; private set; }
    public MapIconEntry Entry { get; private set; }
    public bool HasState { get; private set; }
    public bool IsCompleted { get; private set; }

    /// <param name="normalized">Its place on the picture: (0,0) bottom-left, (1,1) top-right.</param>
    public void Bind(MapMarkerRecord record, MapIconEntry entry, Vector2 normalized, IMapMarkerState state, MapTooltip mapTooltip)
    {
        Record = record;
        Entry = entry;
        HasState = state != null;
        IsCompleted = HasState && state.IsCompleted;
        tooltip = mapTooltip;

        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = normalized;
        rect.anchorMax = normalized;
        rect.anchoredPosition = Vector2.zero;

        if (icon != null)
        {
            icon.gameObject.SetActive(!entry.IsNameOnly);
            icon.sprite = IsCompleted ? entry.CompletedIcon : entry.Icon;
            icon.color = IsCompleted ? entry.CompletedColor : entry.IconColor;
        }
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
}

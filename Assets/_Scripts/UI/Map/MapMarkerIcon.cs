using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One marker on a map: an icon (or just a name, for areas) pinned to its spot on the picture.
/// Hovering shows the map's tooltip and gives the icon a little bounce. A statue or chest finished,
/// or an NPC's quest changing, while the map is showing updates the icon straight away, with a bounce.
/// </summary>
public class MapMarkerIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ITooltipSource
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [Tooltip("Optional: what's shown and hidden with the name, such as the plate behind it. Empty uses the label.")]
    [SerializeField] private GameObject labelRoot;
    [Tooltip("Optional: bounces when hovered, and when finished.")]
    [SerializeField] private UIPunch hoverPunch;
    [Tooltip("Optional: pops in when the map opens.")]
    [SerializeField] private UIAppear appear;

    private TooltipPresenter presenter;
    private IMapMarkerState state;
    private IMapMarkerLook look;

    public MapMarkerRecord Record { get; private set; }
    public MapIconEntry Entry { get; private set; }
    private MapIconSet iconSet;
    public bool HasState => state != null;
    public bool IsCompleted => state != null && state.IsCompleted;
    /// <summary>A line from the marker's look, such as "Ready to turn in". Empty for none.</summary>
    public string Note => look != null ? look.Note : "";

    /// <param name="icons">The icon set the entry came from; it resolves the entry's tints to theme colours.</param>
    /// <param name="normalized">Its place on the picture: (0,0) bottom-left, (1,1) top-right.</param>
    /// <param name="tooltipPresenter">The shared tooltip. Empty shows no tooltip.</param>
    /// <param name="markerLook">Optional: changes the icon for this player, such as an NPC's quest state.</param>
    public void Bind(MapMarkerRecord record, MapIconEntry entry, MapIconSet icons, Vector2 normalized,
        IMapMarkerState markerState, TooltipPresenter tooltipPresenter, IMapMarkerLook markerLook = null)
    {
        Record = record;
        Entry = entry;
        iconSet = icons;
        presenter = tooltipPresenter;
        Watch(markerState);
        WatchLook(markerLook);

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

    /// <summary>True while its look hides it, such as a villager with no quest for the player.</summary>
    public bool IsHiddenByLook => look != null && look.IsHidden;

    /// <summary>Pops the marker in after a delay, so a map full of them ripples in.</summary>
    public void PlayEntrance(float delay)
    {
        if (appear != null && isActiveAndEnabled) appear.Play(delay);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverPunch != null) hoverPunch.Play();
        if (presenter != null) presenter.Show(this, (RectTransform)transform, TooltipAnchor.Pointer);
    }

    public void OnPointerExit(PointerEventData eventData) => HideTooltip();

    private void OnDisable() => HideTooltip();

    /// <summary>Re-reads this marker into its tooltip if it's showing, such as an event's time left.</summary>
    public void RefreshTooltip()
    {
        if (presenter != null) presenter.Refresh(this);
    }

    /// <summary>Its name, what it is, its description, and whether the player has finished it.</summary>
    public bool FillTooltip(TooltipContent content)
    {
        if (Entry == null) return false;
        content.Title = Record.DisplayName;
        content.Subtitle = Entry.KindLabel;
        content.Body = Record.Description;
        FillTooltipState(content);
        return true;
    }

    // A quest to act on stands out, like a finished statue.
    private void FillTooltipState(TooltipContent content)
    {
        string note = Note;
        if (!string.IsNullOrEmpty(note))
        {
            content.Footer = note;
            content.IsFooterHighlighted = true;
            return;
        }
        if (!HasState) return;
        content.Footer = IsCompleted ? Entry.DoneText : Entry.NotDoneText;
        content.IsFooterHighlighted = IsCompleted;
    }

    private void HideTooltip()
    {
        if (presenter != null) presenter.Hide(this);
    }

    private void OnDestroy()
    {
        Watch(null);
        WatchLook(null);
    }

    private void Watch(IMapMarkerState markerState)
    {
        if (state != null) state.StateChanged -= HandleStateChanged;
        state = markerState;
        if (state != null) state.StateChanged += HandleStateChanged;
    }

    private void WatchLook(IMapMarkerLook markerLook)
    {
        if (look != null) look.LookChanged -= HandleLookChanged;
        look = markerLook;
        if (look != null) look.LookChanged += HandleLookChanged;
    }

    private void HandleStateChanged()
    {
        ShowState();
        if (hoverPunch != null && isActiveAndEnabled) hoverPunch.Play();
    }

    // A quest appearing or changing: show or hide, swap the icon, and bounce so the change is noticed.
    private void HandleLookChanged()
    {
        bool isShown = !IsHiddenByLook;
        if (gameObject.activeSelf != isShown) gameObject.SetActive(isShown);
        ShowState();
        if (!isShown) return;
        if (hoverPunch != null && isActiveAndEnabled) hoverPunch.Play();
        RefreshTooltip();
    }

    private void ShowState()
    {
        if (icon == null || Entry == null) return;
        Sprite lookIcon = look != null ? look.Icon : null;
        if (lookIcon != null)
        {
            icon.sprite = lookIcon;
            icon.color = Color.white; // Quest icons keep their own colours, as over the NPC's head.
            return;
        }
        bool isDone = IsCompleted;
        icon.sprite = isDone ? Entry.CompletedIcon : Entry.Icon;
        icon.color = iconSet != null ? iconSet.GetIconColor(Entry, isDone) : Color.white;
    }
}

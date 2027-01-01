using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small count badge on a menu button, such as "3" on Attributes while points wait to be spent. It
/// pops in when something arrives, bounces on news, and adds a line to the button's tooltip.
/// </summary>
/// <remarks>
/// Goes on the menu button itself. The NotificationCallout uses it to know where to point and which
/// button to press when its callout is clicked.
/// </remarks>
public class NotificationBadge : MonoBehaviour, ITooltipSource
{
    [SerializeField] private NotificationCenter center;
    [SerializeField] private NotificationChannel channel;

    [Header("Badge")]
    [Tooltip("The badge itself, turned on while there's something to show.")]
    [SerializeField] private GameObject pip;
    [SerializeField] private TMP_Text label;
    [Tooltip("Optional. Pops the badge in and out.")]
    [SerializeField] private UIAppear pipAppear;
    [Tooltip("Optional. Bounces the badge on news and reminders.")]
    [SerializeField] private UIPunch pipPunch;
    [SerializeField, Min(0f)] private float newsPunchScale = 1.6f;
    [SerializeField, Min(0f)] private float reminderPunchScale = 0.8f;

    [Header("Menu button")]
    [Tooltip("The button that opens this channel's panel. Empty uses the one on this object.")]
    [SerializeField] private Button hostButton;
    [Tooltip("The button's icon, shown on the callout. Empty uses the button's image.")]
    [SerializeField] private Image hostIcon;
    [Tooltip("Optional. The button's own tooltip, such as its InputLabel; this adds the notification under it.")]
    [SerializeField] private MonoBehaviour innerTooltip;
    [Tooltip("Optional. Refreshed when the count changes while the tooltip shows.")]
    [SerializeField] private TooltipTrigger tooltipTrigger;

    private readonly NotificationText text = new NotificationText();
    private ITooltipSource innerSource;
    private float reminderTimer;

    public NotificationChannel Channel => channel;
    public RectTransform Rect => (RectTransform)transform;
    public Sprite Icon => hostIcon != null ? hostIcon.sprite : null;

    private void Awake()
    {
        if (hostButton == null) TryGetComponent(out hostButton);
        if (hostIcon == null && hostButton != null) hostIcon = hostButton.image;
        innerSource = innerTooltip as ITooltipSource;
        if (center == null || channel == null || pip == null)
            Debug.LogError($"{name}: NotificationBadge is missing its center, channel or badge, so it won't show.", this);
    }

    private void OnEnable()
    {
        if (center == null) return;
        center.Changed += HandleChanged;
        center.Announced += HandleAnnounced;
        Refresh(isAnimated: false);
    }

    private void OnDisable()
    {
        if (center == null) return;
        center.Changed -= HandleChanged;
        center.Announced -= HandleAnnounced;
    }

    /// <summary>Presses the menu button, opening the channel's panel.</summary>
    public void Open()
    {
        if (hostButton != null && hostButton.IsInteractable()) hostButton.onClick.Invoke();
    }

    /// <summary>The callout's sentence for what's waiting now.</summary>
    public string Message(string countColorHex)
    {
        if (channel == null || center == null) return string.Empty;
        return text.Message(channel.SingularMessage, channel.PluralMessage, center.GetCount(channel), countColorHex);
    }

    private void HandleChanged(NotificationChannel changed)
    {
        if (changed == channel) Refresh(isAnimated: true);
    }

    private void HandleAnnounced(NotificationChannel announced)
    {
        if (announced != channel) return;
        reminderTimer = 0f;
        if (pipPunch != null) pipPunch.Play(newsPunchScale);
    }

    private void Refresh(bool isAnimated)
    {
        if (pip == null || channel == null) return;
        bool isShown = center.IsShown(channel);
        if (isShown && label != null) label.text = text.BadgeLabel(center.GetCount(channel), channel.ShowsCount);
        if (isShown) ShowPip();
        else HidePip(isAnimated);
        reminderTimer = 0f;
        if (tooltipTrigger != null) tooltipTrigger.Refresh();
    }

    private void ShowPip()
    {
        if (!pip.activeSelf) pip.SetActive(true); // UIAppear plays its entrance on enable.
        else if (pipAppear != null && pipAppear.IsHiding) pipAppear.Play();
    }

    private void HidePip(bool isAnimated)
    {
        if (!pip.activeSelf) return;
        if (isAnimated && pipAppear != null && pip.activeInHierarchy) pipAppear.Hide();
        else pip.SetActive(false);
    }

    // A gentle bounce now and then while something still waits, for channels that ask for one.
    private void Update()
    {
        if (channel == null || channel.ReminderSeconds <= 0f || pipPunch == null || !pip.activeSelf) return;
        reminderTimer += Time.unscaledDeltaTime;
        if (reminderTimer < channel.ReminderSeconds) return;
        reminderTimer = 0f;
        pipPunch.Play(reminderPunchScale);
    }

    public bool FillTooltip(TooltipContent content)
    {
        bool hasContent = innerSource != null && innerSource.FillTooltip(content);
        if (center == null || !center.IsShown(channel)) return hasContent;
        content.Footer = Message(null);
        content.IsFooterHighlighted = true;
        return true;
    }
}

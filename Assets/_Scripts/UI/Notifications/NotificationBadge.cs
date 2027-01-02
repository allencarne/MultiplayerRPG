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
public class NotificationBadge : ThemedElement, ITooltipSource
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

    [Header("Placement")]
    [Tooltip("Optional. Kept on this button's top-right corner. Lets the badge live in a layer over the whole " +
             "menu bar, so the next button along can't draw over it.")]
    [SerializeField] private RectTransform pipAnchor;
    [Tooltip("How far in from the button's top-right corner the badge's centre sits.")]
    [SerializeField, Min(0f)] private float cornerInset = 2f;

    [Header("Reminder")]
    [SerializeField, Min(0f)] private float reminderPunchScale = 1.4f;
    [Tooltip("Quick bounces in one reminder; two reads as a wiggle rather than a twitch.")]
    [SerializeField, Min(1)] private int reminderBounces = 2;
    [Tooltip("Time between those bounces. Off the punch's own rhythm, so the second doesn't pile onto the first.")]
    [SerializeField, Min(0.05f)] private float bounceSeconds = 0.28f;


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
    private int bouncesLeft;
    private float bounceTimer;
    // The first reminder bounce flashes the theme's Primary text colour, if the UIPunch has a Flash Target.
    private Color reminderFlashColor = Color.white;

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

    protected override void OnEnable()
    {
        base.OnEnable();
        if (center == null) return;
        center.Changed += HandleChanged;
        center.Announced += HandleAnnounced;
        Refresh(isAnimated: false);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        // A badge in the menu bar's layer isn't under this button, so it doesn't hide with it on its own.
        // When the whole HUD turns off the badge is already hidden, and changing it mid-deactivation errors.
        if (pipAnchor != null && pip != null && pip.activeInHierarchy) pip.SetActive(false);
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
    protected override void ApplyTheme(UITheme theme) => reminderFlashColor = theme.GetTextColor(UITextColorRole.Primary);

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
        ResetReminder();
        if (pipPunch != null) pipPunch.Play(newsPunchScale);
    }

    private void Refresh(bool isAnimated)
    {
        if (pip == null || channel == null) return;
        bool isShown = center.IsShown(channel);
        if (isShown && label != null) label.text = text.BadgeLabel(center.GetCount(channel), channel.ShowsCount);
        if (isShown) ShowPip();
        else HidePip(isAnimated);
        ResetReminder();
        if (tooltipTrigger != null) tooltipTrigger.Refresh();
    }

    private void ResetReminder()
    {
        reminderTimer = 0f;
        bouncesLeft = 0;
    }

    private void ShowPip()
    {
        FollowButton();
        if (!pip.activeSelf) pip.SetActive(true); // UIAppear plays its entrance on enable.
        else if (pipAppear != null && pipAppear.IsHiding) pipAppear.Play();
    }

    // Only moves when the button did, so a still menu bar doesn't rebuild its canvas every frame.
    private void FollowButton()
    {
        if (pipAnchor == null) return;
        Rect bounds = Rect.rect;
        Vector3 corner = Rect.TransformPoint(new Vector3(bounds.xMax - cornerInset, bounds.yMax - cornerInset, 0f));
        if (pipAnchor.position != corner) pipAnchor.position = corner;
    }

    private void LateUpdate()
    {
        if (pip != null && pip.activeSelf) FollowButton();
    }

    private void HidePip(bool isAnimated)
    {
        if (!pip.activeSelf) return;
        if (isAnimated && pipAppear != null && pip.activeInHierarchy) pipAppear.Hide();
        else pip.SetActive(false);
    }

    // A flash and a quick double bounce now and then while something still waits, for channels that ask for one.
    private void Update()
    {
        if (channel == null || pipPunch == null || pip == null || !pip.activeSelf) return;
        float deltaTime = Time.unscaledDeltaTime;
        StepBounces(deltaTime);
        if (channel.ReminderSeconds <= 0f) return;
        reminderTimer += deltaTime;
        if (reminderTimer < channel.ReminderSeconds) return;
        reminderTimer = 0f;
        bouncesLeft = reminderBounces;
        bounceTimer = 0f;
    }

    private void StepBounces(float deltaTime)
    {
        if (bouncesLeft <= 0) return;
        bounceTimer -= deltaTime;
        if (bounceTimer > 0f) return;
        if (bouncesLeft == reminderBounces) pipPunch.Flash(reminderFlashColor, reminderPunchScale);
        else pipPunch.Play(reminderPunchScale);
        bouncesLeft--;
        bounceTimer = bounceSeconds;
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

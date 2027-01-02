using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A short callout that slides out under a menu button when something new arrives, such as "3
/// attribute points to spend" under Attributes. Clicking it opens that panel. One at a time: a
/// level-up's callouts take turns.
/// </summary>
/// <remarks>
/// One per HUD, with that HUD's badges listed: it points at the badge's button, keeps itself on screen,
/// and goes away early once the player opens the panel or the thing is dealt with.
/// NotificationCalloutQueue decides what shows when; this draws it.
/// </remarks>
public class NotificationCallout : ThemedElement
{
    [SerializeField] private NotificationCenter center;
    [Tooltip("This HUD's badges. A channel without one here gets no callout on this HUD.")]
    [SerializeField] private NotificationBadge[] badges;

    [Header("Parts")]
    [Tooltip("The callout's panel. Turned on to show it; a UIAppear on it plays the slide.")]
    [SerializeField] private RectTransform body;
    [SerializeField] private UIAppear bodyAppear;
    [SerializeField] private Button bodyButton;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text message;
    [Tooltip("The little line joining the callout to its button.")]
    [SerializeField] private RectTransform stem;
    [Tooltip("The callout stays inside this, such as the HUD.")]
    [SerializeField] private RectTransform bounds;
    [Tooltip("Optional. Plays the channel's sound.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Feel")]
    [SerializeField, Min(0.5f)] private float showSeconds = 4f;
    [Tooltip("How long each shows while others wait.")]
    [SerializeField, Min(0.5f)] private float hurriedSeconds = 2.2f;
    [SerializeField, Min(0f)] private float gapSeconds = 0.35f;
    [Tooltip("Space between the button and the callout, in UI pixels.")]
    [SerializeField, Min(0f)] private float gapBelowButton = 3f;
    [Tooltip("The closest the callout comes to the edge of its bounds, in UI pixels.")]
    [SerializeField, Min(0f)] private float edgeMargin = 2f;

    private readonly Vector3[] buttonCorners = new Vector3[4];
    private readonly Vector3[] boundsCorners = new Vector3[4];
    private NotificationCalloutQueue<NotificationChannel> queue;
    private NotificationBadge shownBadge;
    // The count stands out in the theme's Accent text colour; set in ApplyTheme.
    private string countColorHex;

    private void Awake()
    {
        queue = new NotificationCalloutQueue<NotificationChannel>(showSeconds, hurriedSeconds, gapSeconds);
        if (bodyButton != null) bodyButton.onClick.AddListener(OpenShown);
        if (center == null || body == null || message == null)
            Debug.LogError($"{name}: NotificationCallout is missing its center, body or message, so it won't show.", this);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        SetBodyVisible(false, isAnimated: false);
        if (center == null) return;
        center.Announced += HandleAnnounced;
        center.Changed += HandleChanged;
        center.Viewed += HandleViewed;
    }

    // Callouts missed while the HUD was hidden are stale by the time it's back; the badges still show.
    protected override void OnDisable()
    {
        base.OnDisable();
        queue.Clear();
        shownBadge = null;
        if (center == null) return;
        center.Announced -= HandleAnnounced;
        center.Changed -= HandleChanged;
        center.Viewed -= HandleViewed;
    }

    protected override void ApplyTheme(UITheme theme) =>
        countColorHex = ColorUtility.ToHtmlStringRGB(theme.GetTextColor(UITextColorRole.Accent));

    private void HandleAnnounced(NotificationChannel channel)
    {
        if (FindBadge(channel) != null) queue.Add(channel);
    }

    private void HandleChanged(NotificationChannel channel)
    {
        if (!center.IsShown(channel)) queue.Remove(channel);
        else if (shownBadge != null && shownBadge.Channel == channel) message.text = shownBadge.Message(countColorHex);
    }

    private void HandleViewed(NotificationChannel channel) => queue.Remove(channel);

    private void Update()
    {
        if (!queue.Advance(Time.unscaledDeltaTime)) return;
        if (queue.Current != null) Show(queue.Current);
        else Hide();
    }

    private void Show(NotificationChannel channel)
    {
        shownBadge = FindBadge(channel);
        if (shownBadge == null || !shownBadge.isActiveAndEnabled)
        {
            queue.Remove(channel);
            return;
        }
        if (icon != null)
        {
            icon.sprite = shownBadge.Icon;
            icon.enabled = icon.sprite != null;
        }
        message.text = shownBadge.Message(countColorHex);
        SetBodyVisible(true, isAnimated: true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(body);
        PlaceUnder(shownBadge.Rect);
        if (audioSource != null && channel.Sound != null) audioSource.PlayOneShot(channel.Sound);
    }

    private void Hide()
    {
        shownBadge = null;
        SetBodyVisible(false, isAnimated: true);
    }

    private void OpenShown()
    {
        if (shownBadge != null) shownBadge.Open();
    }

    private void SetBodyVisible(bool isVisible, bool isAnimated)
    {
        if (body == null) return;
        GameObject bodyObject = body.gameObject;
        if (isVisible)
        {
            if (!bodyObject.activeSelf) bodyObject.SetActive(true);
            else if (bodyAppear != null) bodyAppear.Play();
            return;
        }
        if (!bodyObject.activeSelf) return;
        if (isAnimated && bodyAppear != null && bodyObject.activeInHierarchy) bodyAppear.Hide();
        else bodyObject.SetActive(false);
    }

    // Centres the callout under the button, slides it back inside the bounds if it would poke out,
    // and points the stem at the button wherever the callout ended up.
    private void PlaceUnder(RectTransform button)
    {
        RectTransform holder = (RectTransform)transform;
        button.GetWorldCorners(buttonCorners);
        float scale = holder.lossyScale.x;
        float buttonX = (buttonCorners[0].x + buttonCorners[3].x) * 0.5f;
        float x = ClampInsideBounds(buttonX, body.rect.width * 0.5f * scale, scale);
        holder.position = new Vector3(x, buttonCorners[0].y - gapBelowButton * holder.lossyScale.y, holder.position.z);
        if (stem != null) PointStem(buttonX - x, scale);
    }

    private float ClampInsideBounds(float x, float halfWidth, float scale)
    {
        if (bounds == null) return x;
        bounds.GetWorldCorners(boundsCorners);
        float margin = edgeMargin * scale;
        float min = boundsCorners[0].x + margin + halfWidth;
        float max = boundsCorners[3].x - margin - halfWidth;
        return min > max ? (boundsCorners[0].x + boundsCorners[3].x) * 0.5f : Mathf.Clamp(x, min, max);
    }

    private void PointStem(float worldOffset, float scale)
    {
        float halfWidth = body.rect.width * 0.5f - stem.rect.width - 1f;
        float offset = scale > 0f ? worldOffset / scale : 0f;
        stem.anchoredPosition = new Vector2(Mathf.Round(Mathf.Clamp(offset, -halfWidth, halfWidth)), stem.anchoredPosition.y);
    }

    private NotificationBadge FindBadge(NotificationChannel channel)
    {
        if (badges == null) return null;
        foreach (NotificationBadge badge in badges)
        {
            if (badge != null && badge.Channel == channel) return badge;
        }
        return null;
    }
}

using TMPro;
using UnityEngine;

/// <summary>
/// Shows what this player says in Say chat in a bubble over their head, on every screen that got the
/// message. It pops in, stays long enough to read, then fades; a new message replaces the old one with
/// a little punch.
/// </summary>
/// <remarks>
/// Sits on the player's world-space canvas and listens to this player's ChatRelay, which reports what
/// they said, already word-filtered for the viewer. Everything else it needs is local: nothing is sent.
/// </remarks>
public class ChatBubble : MonoBehaviour
{
    [Tooltip("This player's relay, which reports what they say.")]
    [SerializeField] private ChatRelay relay;
    [Tooltip("Turned on to show a bubble. Its UIAppear plays the pop in and the fade out.")]
    [SerializeField] private UIAppear bubble;
    [Tooltip("Resized to fit the text. Grows up from its bottom edge.")]
    [SerializeField] private RectTransform body;
    [SerializeField] private TMP_Text label;
    [Tooltip("Plays when a new message replaces one still showing. Optional.")]
    [SerializeField] private UIPunch punch;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0f)] private float baseSeconds = 3f;
    [SerializeField, Min(0f)] private float secondsPerCharacter = 0.06f;
    [SerializeField, Min(0f)] private float maxSeconds = 8f;

    [Header("Size (canvas units)")]
    [Tooltip("Longer messages are cut with an ellipsis; the chat line keeps the whole message.")]
    [SerializeField, Min(2)] private int maxCharacters = 120;
    [SerializeField, Min(0f)] private float minWidth = 16f;
    [Tooltip("Longer text wraps onto more lines instead of widening.")]
    [SerializeField, Min(0f)] private float maxWidth = 80f;
    [SerializeField, Min(0f)] private float padding = 3f;

    private readonly ChatTextRules textRules = new ChatTextRules();
    private ChatBubbleRules rules;
    private float hideAt;
    private bool isShowing;

    private void Awake()
    {
        rules = new ChatBubbleRules(baseSeconds, secondsPerCharacter, maxSeconds, maxCharacters, minWidth, maxWidth, padding);
        if (label != null)
        {
            label.rectTransform.offsetMin = new Vector2(padding, padding);
            label.rectTransform.offsetMax = new Vector2(-padding, -padding);
        }
        if (bubble != null) bubble.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (relay == null || bubble == null || body == null || label == null)
        {
            Debug.LogWarning($"{name}: ChatBubble is missing its relay, bubble, body or label, so this player's chat bubbles don't show.", this);
            return;
        }
        relay.Spoke += HandleSpoke;
    }

    private void OnDisable()
    {
        if (relay != null) relay.Spoke -= HandleSpoke;
        isShowing = false;
        if (bubble != null) bubble.gameObject.SetActive(false);
    }

    // One comparison a frame while idle: cheaper than a coroutine per message.
    private void Update()
    {
        if (!isShowing || Time.unscaledTime < hideAt) return;
        isShowing = false;
        bubble.Hide();
    }

    private void HandleSpoke(ChatCategory channel, string text)
    {
        if (rules.ShowsBubble(channel)) Show(text);
    }

    private void Show(string text)
    {
        string shortened = rules.Shorten(text);
        if (shortened.Length == 0) return;
        label.text = textRules.EscapeRichText(shortened);
        FitToText();
        Reveal();
        hideAt = Time.unscaledTime + rules.DisplaySeconds(shortened);
        isShowing = true;
    }

    private void Reveal()
    {
        if (!bubble.gameObject.activeSelf) bubble.gameObject.SetActive(true); // UIAppear pops it in.
        else if (bubble.IsHiding) bubble.Play();
        else if (punch != null) punch.Play();
    }

    // As wide as the text on one line, within the limits; then as tall as the wrapped text.
    private void FitToText()
    {
        float width = rules.BubbleWidth(label.GetPreferredValues(label.text).x);
        float textWidth = Mathf.Max(1f, width - padding * 2f);
        float height = label.GetPreferredValues(label.text, textWidth, 0f).y + padding * 2f;
        body.sizeDelta = new Vector2(width, height);
    }
}

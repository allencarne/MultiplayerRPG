using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row of short replies on the mobile chat ("Thanks!", "On my way"), sent in the current channel
/// with one tap so players don't have to open the keyboard for the common ones.
/// </summary>
public class ChatQuickReplies : MonoBehaviour
{
    [SerializeField] private ChatFeed feed;
    [SerializeField] private string[] replies = { "Hi!", "Thanks!", "Need help", "On my way", "Ready?" };
    [Tooltip("An inactive button with a Label child, copied for each reply.")]
    [SerializeField] private Button chipTemplate;
    [SerializeField] private RectTransform chipParent;
    [Tooltip("Space left and right of each chip's text.")]
    [SerializeField, Min(0f)] private float chipPadding = 12f;

    private bool isBuilt;

    private void Start() => Build();

    private void Build()
    {
        if (isBuilt) return;
        isBuilt = true;
        if (feed == null || chipTemplate == null || chipParent == null)
        {
            Debug.LogWarning($"{name}: ChatQuickReplies needs a ChatFeed, a Chip Template and a Chip Parent.", this);
            return;
        }
        foreach (string reply in replies)
        {
            if (string.IsNullOrWhiteSpace(reply)) continue;
            Button chip = Instantiate(chipTemplate, chipParent);
            chip.gameObject.SetActive(true);
            TMP_Text label = chip.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = reply;
            if (label != null && chip.TryGetComponent(out LayoutElement size)) size.preferredWidth = label.GetPreferredValues(reply).x + chipPadding;
            string text = reply; // Each chip keeps its own copy for the click.
            chip.onClick.AddListener(() => feed.Submit(text));
        }
    }
}

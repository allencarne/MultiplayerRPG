using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One section of the HUD tracker (Events or Quests): a heading with a count that opens and closes
/// the section when clicked, like GW2's tracker. Hides itself while it has nothing to show.
/// </summary>
public class TrackerSectionUI : MonoBehaviour
{
    [SerializeField] private Button header;
    [SerializeField] private TMP_Text countText;
    [Tooltip("Shows - when open and + when closed.")]
    [SerializeField] private TMP_Text chevronText;
    [Tooltip("The entries, hidden while the section is closed.")]
    [SerializeField] private GameObject body;
    [SerializeField] private bool startsOpen = true;

    private bool isOpen;

    private void Awake()
    {
        isOpen = startsOpen;
        if (header != null) header.onClick.AddListener(Toggle);
        else Debug.LogError($"{name}: TrackerSectionUI is missing its header button.", this);
        ShowOpenState();
    }

    public void SetCount(int count)
    {
        bool hasEntries = count > 0;
        if (gameObject.activeSelf != hasEntries) gameObject.SetActive(hasEntries);
        if (countText != null) countText.text = count.ToString();
    }

    private void Toggle()
    {
        isOpen = !isOpen;
        ShowOpenState();
    }

    private void ShowOpenState()
    {
        if (body != null && body.activeSelf != isOpen) body.SetActive(isOpen);
        if (chevronText != null) chevronText.text = isOpen ? "-" : "+";
    }
}

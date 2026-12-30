using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One section of the HUD tracker (Events or Quests): a heading with a count that opens and closes
/// the section when clicked, like GW2's tracker. Slides out of view while it has nothing to show,
/// and back in when it does.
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

    [Header("Juice (optional)")]
    [SerializeField] private UILayoutAppear appear;
    [SerializeField] private UIPunch countPunch;
    [SerializeField] private UIPunch chevronPunch;

    private bool isOpen;
    private int shownCount;

    private void Awake()
    {
        isOpen = startsOpen;
        if (header != null) header.onClick.AddListener(Toggle);
        else Debug.LogError($"{name}: TrackerSectionUI is missing its header button.", this);
        ShowOpenState();
    }

    public void SetCount(int count)
    {
        if (count > 0) Show();
        else Leave();
        if (countText != null) countText.text = count.ToString();
        // Only a rise is news; a drop is already shown by the entry sliding away.
        if (count > shownCount && shownCount > 0 && countPunch != null) countPunch.Play();
        shownCount = count;
    }

    private void Show()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        else if (appear != null && appear.IsHiding) appear.Play();
    }

    private void Leave()
    {
        if (!gameObject.activeSelf) return;
        if (appear == null || !appear.isActiveAndEnabled) gameObject.SetActive(false);
        else if (!appear.IsHiding) appear.Hide();
    }

    private void Toggle()
    {
        isOpen = !isOpen;
        ShowOpenState();
        if (chevronPunch != null) chevronPunch.Play(1.5f);
    }

    // Entries replay their entrance when the body reopens, since enabling it enables them.
    private void ShowOpenState()
    {
        if (body != null && body.activeSelf != isOpen) body.SetActive(isOpen);
        if (chevronText != null) chevronText.text = isOpen ? "-" : "+";
    }
}

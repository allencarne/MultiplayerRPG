using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The NPC dialogue window: a name plate, a portrait, and the NPC's lines typed out one page at a
/// time. Continue (or clicking the text) first finishes the line being typed, then moves to the
/// next page; on the last page it becomes Goodbye and closes the window.
/// </summary>
public class DialoguePanelUI : MonoBehaviour
{
    [Header("Text")]
    [Tooltip("The window's title, which shows the NPC's name.")]
    [SerializeField] private TMP_Text nameText;
    [Tooltip("The NPC's class and level.")]
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private TMP_Text pageText;
    [SerializeField] private TMP_Text bodyText;

    [Header("Portrait")]
    [SerializeField] private NPCPortraitUI portrait;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueLabel;
    [Tooltip("An invisible button over the text, so clicking the text works like Continue.")]
    [SerializeField] private Button textButton;
    [Tooltip("The window's close button. Pressed on Goodbye, so the window closes the same way.")]
    [SerializeField] private Button closeButton;

    [Header("Typing")]
    [Tooltip("Letters per second. 0 shows each line at once.")]
    [SerializeField] private float charactersPerSecond = 45f;
    [SerializeField] private string continueWord = "Continue";
    [SerializeField] private string lastWord = "Goodbye";

    private NPCDialogue dialogue;
    private int page;
    private int pageCount;
    private TextTypewriter typewriter;

    private void Awake()
    {
        if (bodyText == null || continueButton == null)
        {
            Debug.LogError($"{name}: DialoguePanelUI is missing its body text or continue button.", this);
            return;
        }
        typewriter = new TextTypewriter(bodyText);
        continueButton.onClick.AddListener(Advance);
        if (textButton != null) textButton.onClick.AddListener(Advance);
    }

    // Closing mid-line leaves the whole line showing, not a half-typed one.
    private void OnDisable() => typewriter?.Finish();

    private void Update() => typewriter?.Tick(Time.unscaledDeltaTime);

    public void Open(string npcName, NPCDialogue npcDialogue)
    {
        if (npcDialogue == null)
        {
            Debug.LogError($"{name}: DialoguePanelUI.Open needs the NPC's dialogue.", this);
            return;
        }

        dialogue = npcDialogue;
        pageCount = dialogue.LineCount;
        page = 0;
        ShowNamePlate(npcName, dialogue);
        ShowPage();
        SelectContinue();
    }

    /// <summary>Finishes the line being typed, or moves to the next page, or closes on the last page.</summary>
    public void Advance()
    {
        if (dialogue == null || typewriter == null) return;
        if (typewriter.IsTyping)
        {
            typewriter.Finish();
            return;
        }
        if (page < pageCount - 1)
        {
            page++;
            ShowPage();
            return;
        }
        Close();
    }

    // The same role and class icons as the name over the NPC's head.
    private void ShowNamePlate(string npcName, NPCDialogue npcDialogue)
    {
        NPCData data = npcDialogue.Data;
        if (nameText != null) nameText.text = data != null ? data.GetNameWithIcons() : npcName;
        if (detailText != null) detailText.text = data != null ? $"{data.GetRoleText()} - Lv {data.NPC_Level}" : string.Empty;
        if (portrait != null) portrait.Show(npcDialogue.Npc, npcName);
    }

    private void ShowPage()
    {
        if (typewriter != null) typewriter.Play(dialogue.GetLine(page), charactersPerSecond);

        if (pageText != null) pageText.text = pageCount > 1 ? $"{page + 1} / {pageCount}" : string.Empty;
        if (continueLabel != null) continueLabel.text = page < pageCount - 1 ? continueWord : lastWord;
    }

    // Selecting Continue lets Enter, Space and a controller's submit button advance the dialogue.
    private void SelectContinue()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && continueButton != null) eventSystem.SetSelectedGameObject(continueButton.gameObject);
    }

    private void Close()
    {
        dialogue = null;
        if (closeButton != null) closeButton.onClick.Invoke();
        else Debug.LogError($"{name}: DialoguePanelUI has no close button to press on Goodbye.", this);
    }
}

using TMPro;

/// <summary>
/// Types a TextMeshPro text out letter by letter, for the dialogue and quest windows. A plain class:
/// the window that owns it calls Tick every frame. It only hides letters, so the text's size and
/// layout are final from the first frame (scroll areas don't jump as it types).
/// </summary>
public class TextTypewriter
{
    // TMP's own default for "no limit".
    private const int ShowAll = 99999;

    private readonly TMP_Text text;
    private float charactersPerSecond;
    private int characterCount;
    private float revealed;

    public TextTypewriter(TMP_Text text)
    {
        this.text = text;
    }

    public bool IsTyping { get; private set; }

    /// <param name="charactersPerSecond">0 shows the whole text at once.</param>
    public void Play(string value, float charactersPerSecond)
    {
        if (text == null) return;
        this.charactersPerSecond = charactersPerSecond;
        text.text = value;
        text.ForceMeshUpdate();
        characterCount = text.textInfo.characterCount;
        revealed = 0f;

        // An inactive text counts no characters; it then shows the whole text instead of nothing.
        IsTyping = charactersPerSecond > 0f && characterCount > 0;
        text.maxVisibleCharacters = IsTyping ? 0 : ShowAll;
    }

    public void Tick(float deltaTime)
    {
        if (!IsTyping) return;
        revealed += charactersPerSecond * deltaTime;
        if (revealed >= characterCount) Finish();
        else text.maxVisibleCharacters = (int)revealed;
    }

    /// <summary>Shows the rest of the text at once.</summary>
    public void Finish()
    {
        IsTyping = false;
        if (text != null) text.maxVisibleCharacters = ShowAll;
    }
}

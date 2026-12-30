using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    private const string Silence = "...";

    [SerializeField] NPC npc;
    int conversationIndex;

    /// <summary>The NPC who says these lines, for the dialogue panel's portrait.</summary>
    public NPC Npc => npc;

    /// <summary>The NPC's data, for the dialogue panel's name plate and portrait. Null if the NPC isn't set.</summary>
    public NPCData Data => npc != null ? npc.Data : null;

    /// <summary>How many lines the NPC has. At least 1, so an NPC with no lines still says "...".</summary>
    public int LineCount => HasLines ? Data.Dialogue.Length : 1;

    private bool HasLines => Data != null && Data.Dialogue != null && Data.Dialogue.Length > 0;

    public string GetLine(int index)
    {
        if (!HasLines || index < 0 || index >= Data.Dialogue.Length) return Silence;
        return Data.Dialogue[index];
    }

    public string GetDialogue()
    {
        if (!HasLines) return Silence;

        // Clamp index so it never goes out of bounds
        if (conversationIndex < 0 || conversationIndex >= Data.Dialogue.Length) conversationIndex = 0;

        return Data.Dialogue[conversationIndex];
    }

    public void AdvanceDialogue()
    {
        if (!HasLines) return;
        conversationIndex++;

        // Stay on the last line
        if (conversationIndex >= Data.Dialogue.Length) conversationIndex = Data.Dialogue.Length - 1;
    }

    public void ResetDialogue()
    {
        conversationIndex = 0;
    }
}

/// <summary>What the Quest Info panel offers for a quest at one NPC.</summary>
public enum QuestPanelMode
{
    /// <summary>Not accepted yet: shows Accept and the starter items.</summary>
    Offer,
    /// <summary>Accepted, but it can't be turned in at this NPC yet.</summary>
    InProgress,
    /// <summary>Can be turned in here.</summary>
    TurnIn,
}

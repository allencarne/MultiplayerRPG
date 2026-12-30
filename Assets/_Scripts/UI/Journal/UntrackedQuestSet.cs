using System.Collections.Generic;

/// <summary>
/// The quests a player chose not to show on the HUD tracker, by quest ID. Quests are tracked unless
/// they're in here, so a new quest shows on the tracker as soon as it's accepted. Plain C#, so the
/// save format can be tested without Unity.
/// </summary>
public class UntrackedQuestSet
{
    private const char Separator = '|';

    private readonly HashSet<string> ids = new HashSet<string>();

    public int Count => ids.Count;

    public bool Contains(string questId) => !string.IsNullOrEmpty(questId) && ids.Contains(questId);

    /// <returns>True if the set changed.</returns>
    public bool Add(string questId) => !string.IsNullOrEmpty(questId) && ids.Add(questId);

    /// <returns>True if the set changed.</returns>
    public bool Remove(string questId) => !string.IsNullOrEmpty(questId) && ids.Remove(questId);

    /// <returns>The IDs joined by '|', for one PlayerPrefs string.</returns>
    public string Serialize() => string.Join(Separator.ToString(), ids);

    /// <summary>Replaces the set with a saved one. Empty or missing text means every quest is tracked.</summary>
    public void Load(string saved)
    {
        ids.Clear();
        if (string.IsNullOrEmpty(saved)) return;
        foreach (string id in saved.Split(Separator))
        {
            if (!string.IsNullOrEmpty(id)) ids.Add(id);
        }
    }
}

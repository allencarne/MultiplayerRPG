using System;
using UnityEngine;

/// <summary>
/// Which of the player's quests show on the HUD tracker. Shared by the tracker (the ✕ untracks) and
/// the Journal (Track / Untrack). It's a display choice, not gameplay, so it's saved on this device
/// only, per character slot, under its own PlayerPrefs key next to the quest save.
/// </summary>
public class QuestTracking : MonoBehaviour
{
    private const string KeySuffix = "_UntrackedQuests";

    [SerializeField] private PlayerQuest playerQuest;

    private readonly UntrackedQuestSet untracked = new UntrackedQuestSet();
    private string saveKey;

    /// <summary>Raised when a quest is tracked or untracked.</summary>
    public event Action Changed;

    private void Awake()
    {
        // The same slot PlayerSave uses for the quest save, chosen on the character select screen.
        saveKey = $"Character{PlayerPrefs.GetInt("SelectedCharacter")}{KeySuffix}";
        untracked.Load(PlayerPrefs.GetString(saveKey, string.Empty));
    }

    private void OnEnable()
    {
        if (playerQuest != null) playerQuest.OnQuestTurnedIn.AddListener(ForgetQuest);
        else Debug.LogError($"{name}: QuestTracking has no PlayerQuest.", this);
    }

    private void OnDisable()
    {
        if (playerQuest != null) playerQuest.OnQuestTurnedIn.RemoveListener(ForgetQuest);
    }

    public bool IsTracked(Quest quest) => quest != null && !untracked.Contains(quest.QuestID);

    public void SetTracked(Quest quest, bool isTracked)
    {
        if (quest == null) return;
        bool hasChanged = isTracked ? untracked.Remove(quest.QuestID) : untracked.Add(quest.QuestID);
        if (!hasChanged) return;
        Save();
        Changed?.Invoke();
    }

    // A finished quest never shows on the tracker again, so its entry would only grow the save.
    private void ForgetQuest(Quest quest)
    {
        if (quest != null && untracked.Remove(quest.QuestID)) Save();
    }

    private void Save()
    {
        PlayerPrefs.SetString(saveKey, untracked.Serialize());
        PlayerPrefs.Save();
    }
}

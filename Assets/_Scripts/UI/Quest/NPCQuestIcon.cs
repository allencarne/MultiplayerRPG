using UnityEngine;
using UnityEngine.UI;

public class NPCQuestIcon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] GetPlayerReference getPlayer;
    [SerializeField] NPC npc;
    [SerializeField] NPCQuest npcQuest;
    PlayerQuest playerQuest;

    [Header("Sprites")]
    [SerializeField] Image questIcon;
    [SerializeField] Sprite[] icons;

    /// <summary>The icon shown over the NPC's head for a quest state, for the map to match. Null for states with none.</summary>
    public Sprite GetQuestStateIcon(QuestState state)
    {
        if (state == QuestState.Completed || state == QuestState.None) return null;
        int index = (int)state;
        return icons != null && index < icons.Length ? icons[index] : null;
    }

    public void Initialize()
    {
        if (getPlayer?.player == null) return;
        playerQuest = getPlayer.player.GetComponent<PlayerQuest>();
        playerQuest.OnQuestStateChanged.AddListener(UpdateSprite);
    }

    private void OnDisable()
    {
        if (playerQuest != null)
        {
            playerQuest.OnQuestStateChanged.RemoveListener(UpdateSprite);
        }
    }

    public void UpdateSprite()
    {
        if (getPlayer?.player == null) return;

        // Only quest givers show a quest icon over their heads; the map marks everyone else.
        if (npc.Data.npcClass != NPCClass.Quest) return;

        Sprite sprite = GetQuestStateIcon(playerQuest.GetQuestStateForNpc(npc, npcQuest));
        questIcon.enabled = sprite != null;
        if (sprite != null) questIcon.sprite = sprite;
    }
}

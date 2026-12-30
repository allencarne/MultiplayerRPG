using System.Text;
using UnityEditor;

/// <summary>
/// One-time. Fills each quest's new Giver from the NPCData that lists it in its Quests, so the
/// Journal and tracker can say "Return to Chief Kahu". Leaves any Giver already set alone.
/// </summary>
public class QuestGiverFiller
{
    public void Fill(StringBuilder report)
    {
        int filled = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:NPCData"))
        {
            NPCData npc = AssetDatabase.LoadAssetAtPath<NPCData>(AssetDatabase.GUIDToAssetPath(guid));
            if (npc == null || npc.Quests == null) continue;
            foreach (Quest quest in npc.Quests)
            {
                if (quest == null) continue;
                if (quest.Giver == null)
                {
                    quest.Giver = npc;
                    EditorUtility.SetDirty(quest);
                    filled++;
                }
                else if (quest.Giver != npc)
                {
                    report.AppendLine($"Note: '{quest.QuestName}' is listed by {quest.Giver.NPCName} and {npc.NPCName}; kept {quest.Giver.NPCName} as its giver.");
                }
            }
        }
        if (filled > 0) AssetDatabase.SaveAssets();
        report.AppendLine($"Set the Giver on {filled} quest(s) from their NPCs' quest lists.");
    }
}

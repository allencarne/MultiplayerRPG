using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Map markers for the NPCs a scene's NPC spawners will spawn, placed at their spawn points. Read from
/// the scene, not the spawned NPCs, so every player sees every vendor on the map, however far away:
/// spawned NPCs only exist on a player's machine while they're near enough to see them.
/// </summary>
public class NPCMarkerCollector
{
    private readonly NPCMapRules rules = new NPCMapRules();

    /// <param name="infos">Optional: filled with each marker's NPC, so the map can follow its quests.</param>
    /// <param name="includesQuestOnlyNPCs">
    /// Also mark guards, villagers and others, as quest givers that only show while they have a quest
    /// for the player (such as someone to talk to). Leave off where quest state can't be checked, like baking.
    /// </param>
    public void Collect(Scene scene, List<MapMarkerRecord> records, Dictionary<string, NPCMapInfo> infos, bool includesQuestOnlyNPCs)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (NPCSpawner spawner in root.GetComponentsInChildren<NPCSpawner>(true))
            {
                Collect(spawner, records, infos, includesQuestOnlyNPCs);
            }
        }
    }

    private void Collect(NPCSpawner spawner, List<MapMarkerRecord> records, Dictionary<string, NPCMapInfo> infos, bool includesQuestOnlyNPCs)
    {
        for (int i = 0; i < spawner.Count; i++)
        {
            GameObject prefab = spawner.GetPrefab(i);
            Transform point = spawner.GetSpawnPoint(i);
            if (prefab == null || point == null) continue;
            NPC npc = prefab.GetComponent<NPC>();
            if (npc == null || npc.Data == null) continue;
            bool isMarked = rules.TryGetKind(npc.Data, out MapMarkerKind kind);
            if (!isMarked && !includesQuestOnlyNPCs) continue;
            string id = $"npc:{spawner.name}:{i}";
            records.Add(new MapMarkerRecord
            {
                Id = id,
                Kind = isMarked ? kind : MapMarkerKind.QuestGiver,
                DisplayName = npc.Data.NPCName,
                Description = "",
                Position = point.position,
            });
            if (infos == null || infos.ContainsKey(id)) continue;
            infos.Add(id, new NPCMapInfo(npc, prefab.GetComponentInChildren<NPCQuest>(true),
                prefab.GetComponentInChildren<NPCQuestIcon>(true), !isMarked));
        }
    }
}

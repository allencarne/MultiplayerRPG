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

    public void Collect(Scene scene, List<MapMarkerRecord> records)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (NPCSpawner spawner in root.GetComponentsInChildren<NPCSpawner>(true)) Collect(spawner, records);
        }
    }

    private void Collect(NPCSpawner spawner, List<MapMarkerRecord> records)
    {
        for (int i = 0; i < spawner.Count; i++)
        {
            GameObject prefab = spawner.GetPrefab(i);
            Transform point = spawner.GetSpawnPoint(i);
            if (prefab == null || point == null) continue;
            NPC npc = prefab.GetComponent<NPC>();
            if (npc == null || !rules.TryGetKind(npc.Data, out MapMarkerKind kind)) continue;
            records.Add(new MapMarkerRecord
            {
                Id = $"npc:{spawner.name}:{i}",
                Kind = kind,
                DisplayName = npc.Data.NPCName,
                Description = "",
                Position = point.position,
            });
        }
    }
}

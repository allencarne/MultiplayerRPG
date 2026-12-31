using Unity.Netcode;
using UnityEngine;

public class NPCSpawner : NetworkBehaviour
{
    [SerializeField] GameObject[] npcPrefabs;
    [SerializeField] Transform[] spawnPoints;

    /// <summary>How many NPCs this spawns; the map reads these to mark vendors where they'll stand.</summary>
    public int Count => npcPrefabs != null && spawnPoints != null ? Mathf.Min(npcPrefabs.Length, spawnPoints.Length) : 0;
    public GameObject GetPrefab(int index) => npcPrefabs[index];
    public Transform GetSpawnPoint(int index) => spawnPoints[index];

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        SpawnNPCs();
    }

    void SpawnNPCs()
    {
        for (int i = 0; i < npcPrefabs.Length; i++)
        {
            GameObject instance = Instantiate(npcPrefabs[i], spawnPoints[i].position, spawnPoints[i].rotation);
            NetworkObject spawnedNPC = instance.GetComponent<NetworkObject>();
            spawnedNPC.Spawn();
        }
    }
}
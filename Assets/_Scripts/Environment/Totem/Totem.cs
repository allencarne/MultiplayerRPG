using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class Totem : NetworkBehaviour, IInteractable
{
    public NetworkVariable<FixedString64Bytes> NetEventName =
    new(writePerm: NetworkVariableWritePermission.Server);

    public NetworkVariable<FixedString64Bytes> NetEventObjective =
        new(writePerm: NetworkVariableWritePermission.Server);

    public NetworkVariable<float> NetEventTime =
        new(writePerm: NetworkVariableWritePermission.Server);

    // The event's progress as numbers, for the HUD tracker's progress bar. Written only by the server
    // (through SetProgress), and only when it changes (an enemy dies, an item is collected).
    public NetworkVariable<int> NetEventProgress =
        new(writePerm: NetworkVariableWritePermission.Server);

    public NetworkVariable<int> NetEventGoal =
        new(writePerm: NetworkVariableWritePermission.Server);

    /// <summary>Raised on every peer when this totem leaves the network, so trackers can drop it.</summary>
    public event System.Action<Totem> Despawned;

    /// <summary>True from the moment an event starts until the totem despawns, success or fail.</summary>
    public bool IsEventRunning => NetEventGoal.Value > 0;

    /// <summary>The event's full length in seconds, for the tracker's timer bar. The same on every peer.</summary>
    public float EventDuration => eventTime;

    public string DisplayName => "Totem";
    public ITotemEvent CurrentEvent { get; private set; }
    public LayerMask obstacleLayerMask;

    [Header("Participants")]
    public List<Player> participants = new();

    [Header("References")]
    [HideInInspector] public TotemManager Manager;
    [HideInInspector] public Transform SpawnPoint;
    [SerializeField] Collider2D totemObstacleCollider;

    [Header("Types")]
    public SwarmEvent SwarmEvent;
    public CollectEvent CollectEvent;
    public BossEvent BossEvent;

    [Header("Events")]
    public UnityEvent OnEventStart;
    public UnityEvent OnEventSuccess;
    public UnityEvent OnEventFail;

    [Header("Time")]
    float eventTime = 30;
    float timer;

    public void Interact(PlayerInteract player)
    {
        StartEventServerRpc(player.NetworkObject);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    void StartEventServerRpc(NetworkObjectReference playerRef)
    {
        if (!playerRef.TryGet(out NetworkObject networkObject)) return;

        Transform player = networkObject.GetComponent<Transform>();
        if (player != null)
        {
            int random = Random.Range(0, 1);

            switch (random)
            {
                case 0: 
                    CurrentEvent = SwarmEvent; 
                    SwarmEvent.StartEvent(player);
                    break;
                case 1: 
                    //CurrentEvent = CollectEvent; 
                    //CollectEvent.StartEvent(player); 
                    break;
                case 2: 
                    //CurrentEvent = BossEvent; 
                    //BossEvent.StartEvent(player); 
                    break;
            }

            SyncEventClientRpc(random);
        }

        NetEventTime.Value = eventTime;
        EventStart();
    }

    public void EventStart()
    {
        timer = eventTime;
        InvokeRepeating("UpdateEvent", 0, 1);
        OnEventStart?.Invoke();
    }

    void UpdateEvent()
    {
        timer -= 1f;
        NetEventTime.Value = timer;

        if (timer <= 0f) EventFail();
    }

    public void EventSuccess()
    {
        CancelInvoke();
        OnEventSuccess?.Invoke();
        CurrentEvent?.EventSuccess();

        foreach (Player player in participants)
        {
            ulong targetClientId = player.OwnerClientId;
            PlayerStats stats = player.GetComponent<PlayerStats>();

            float coinAmount = Manager.Rewards.MaxCoinReward * (1f + (stats.PlayerLevel.Value * 0.15f));
            int roundedCoin = Mathf.RoundToInt(coinAmount);

            float collectableAmount = Manager.Rewards.MaxCollectableReward * (1f + (stats.PlayerLevel.Value * 0.15f));
            int roundedAmount = Mathf.RoundToInt(collectableAmount);

            ClientRpcParams rpcParams = new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new ulong[] { targetClientId }
                }
            };

            Manager.Rewards.QuestParticipationClientRPC(NetEventName.Value.ToString(), rpcParams);
            Manager.Rewards.CoinRewardsClientRpc(roundedCoin, rpcParams);
            Manager.Rewards.CollectableRewardsClientRpc(roundedAmount, rpcParams);
            Manager.Rewards.ItemRewards(rpcParams);

            Manager.Rewards.ExperienceRewards(player);
        }
    }

    public void EventFail()
    {
        CancelInvoke();
        OnEventFail?.Invoke();
        CurrentEvent?.EventFail();
    }

    /// <summary>Server only: sets the event's progress, such as 2 of 3 enemies defeated.</summary>
    public void SetProgress(int current, int goal)
    {
        if (!IsServer) return;
        NetEventProgress.Value = Mathf.Max(0, current);
        NetEventGoal.Value = Mathf.Max(1, goal);
    }

    public override void OnNetworkDespawn()
    {
        Despawned?.Invoke(this);
        base.OnNetworkDespawn();
    }

    public void DespawnTotem()
    {
        StartCoroutine(DespawnDelay());
    }

    IEnumerator DespawnDelay()
    {
        yield return new WaitForSeconds(3);
        Manager.currentTotems--;
        Manager.TotemEventCompleted(SpawnPoint);
        GetComponent<NetworkObject>().Despawn();
    }

    public Vector2 GetRandomPoint(float radius)
    {
        totemObstacleCollider.enabled = false;
        const int maxAttempts = 20;

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 randomPos = (Vector2)transform.position + Random.insideUnitCircle * radius;
            Vector2 randomDir = randomPos - (Vector2)transform.position;
            float distance = randomDir.magnitude;

            RaycastHit2D hit = Physics2D.Raycast(transform.position, randomDir.normalized, distance, obstacleLayerMask);

            if (hit.collider != null)
            {
                randomPos = hit.point;
            }
            else
            {
                return randomPos;
            }

            Debug.DrawLine(transform.position, randomPos, Color.red, 1f);
        }

        return transform.position;
    }

    [ClientRpc]
    private void SyncEventClientRpc(int eventType)
    {
        switch (eventType)
        {
            case 0: CurrentEvent = SwarmEvent; break;
            case 1: CurrentEvent = CollectEvent; break;
            case 2: CurrentEvent = BossEvent; break;
        }
    }
}
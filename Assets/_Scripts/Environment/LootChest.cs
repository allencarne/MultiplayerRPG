using Unity.Netcode;
using UnityEngine;

public class LootChest : NetworkBehaviour, IInteractable, IMapMarkerState
{
    public string DisplayName => "Loot Chest";
    /// <summary>For the map: whether the local player's character has opened this chest.</summary>
    public bool IsCompleted => isCompleted;
    private bool isCompleted;

    [Header("Data")]
    [SerializeField] string area;
    [SerializeField] int index;

    [Header("Rewards")]
    [SerializeField] int coinReward;
    [SerializeField] int collectableReward;
    [SerializeField] int experienceReward;

    [Header("References")]
    [SerializeField] GetPlayerReference getPlayer;
    PlayerStats PlayerStats;

    [Header("Sprite")]
    [SerializeField] GameObject sparkleParticle;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Sprite closedSprite;
    [SerializeField] Sprite openedSprite;

    [Header("MinMap Sprite")]
    [SerializeField] SpriteRenderer miniMapIcon;
    [SerializeField] Sprite closedIcon;
    [SerializeField] Sprite openedIcon;

    [Header("Items")]
    [SerializeField] Item coin;
    [SerializeField] Item collectable;

    [SerializeField] Item[] rewards;
    [SerializeField] GameObject particle;

    public void Initalize()
    {
        if (getPlayer != null)
        {
            PlayerStats = getPlayer.player.GetComponent<PlayerStats>();
            if (PlayerStats == null) return;

            PlayerStats.net_CharacterSlot.OnValueChanged += OnCharacterSlotChanged;
            UpdateVisual(PlayerStats.net_CharacterSlot.Value);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (PlayerStats != null && PlayerStats.net_CharacterSlot != null)
        {
            PlayerStats.net_CharacterSlot.OnValueChanged -= OnCharacterSlotChanged;
        }
    }

    private void OnCharacterSlotChanged(int previousValue, int newValue)
    {
        UpdateVisual(newValue);
    }

    public void UpdateVisual(int characterNumber)
    {
        string status = PlayerPrefs.GetString($"Character{characterNumber}_{area}_Chest_{index}", "Incomplete");
        isCompleted = status == "Completed";

        if (isCompleted)
        {
            sprite.sprite = openedSprite;
            miniMapIcon.sprite = openedIcon;
            sparkleParticle.SetActive(false);
        }
        else
        {
            sprite.sprite = closedSprite;
            miniMapIcon.sprite = closedIcon;
        }
    }

    public void Interact(PlayerInteract player)
    {
        PlayerStats stats = player.GetComponentInParent<PlayerStats>();
        if (stats == null || !stats.IsOwner) return;

        int characterNumber = stats.net_CharacterSlot.Value;

        string status = PlayerPrefs.GetString($"Character{characterNumber}_{area}_Chest_{index}", "Incomplete");

        if (status == "Completed") return;

        PlayerPrefs.SetString($"Character{characterNumber}_{area}_Chest_{index}", "Completed");
        PlayerPrefs.Save();
        isCompleted = true;

        sprite.sprite = openedSprite;
        miniMapIcon.sprite = openedIcon;
        sparkleParticle.SetActive(false);

        Instantiate(particle, transform.position, Quaternion.identity);
        ulong ownerClientId = stats.OwnerClientId;

        if (IsServer)
        {
            SpawnClientRPC(ownerClientId);
        }
        else
        {
            SpawnServerRPC(ownerClientId);
        }

        CoinReward();
        CollectableReward();
        ItemReward();
        ExperienceReward();

        PlayerQuest quest = player.GetComponentInParent<PlayerQuest>();
        if (quest != null)
        {
            quest.UpdateObjective(ObjectiveType.Complete, "Loot Chest");
        }
    }

    void CoinReward()
    {
        if (getPlayer.player != null)
        {
            PlayerStats stats = getPlayer.player.GetComponent<PlayerStats>();
            Inventory inventory = getPlayer.player.GetComponentInChildren<Inventory>();

            if (inventory != null && stats != null)
            {
                float coinAmount = coinReward * (1f + (stats.PlayerLevel.Value * 0.15f));
                int roundedCoin = Mathf.RoundToInt(coinAmount);
                InventorySlotData coinReward_ = new InventorySlotData(coin, roundedCoin, ItemRarity.Common, ItemQuality.Normal);
                inventory.AddItem(coinReward_);
            }
        }
    }

    void CollectableReward()
    {
        if (getPlayer.player != null)
        {
            PlayerStats stats = getPlayer.player.GetComponent<PlayerStats>();
            Inventory inventory = getPlayer.player.GetComponentInChildren<Inventory>();

            if (inventory != null && stats != null)
            {
                float collectableAmount = collectableReward * (1f + (stats.PlayerLevel.Value * 0.15f));
                int roundedAmount = Mathf.RoundToInt(collectableAmount);

                InventorySlotData collectable_ = new InventorySlotData(collectable, roundedAmount, ItemRarity.Common, ItemQuality.Normal);
                inventory.AddItem(collectable_);
            }
        }
    }

    void ItemReward()
    {
        foreach (Item reward in rewards)
        {
            if (Random.Range(0f, 100f) < reward.DropChance)
            {
                if (getPlayer.player != null)
                {
                    InventorySlotData reward_ = new InventorySlotData(reward, 1, ItemRarity.Common, ItemQuality.Normal);
                    if (reward is Equipment) reward.ItemStatRules.RollStats(reward_);

                    Inventory inventory = getPlayer.player.GetComponentInChildren<Inventory>();
                    if (inventory != null) inventory.AddItem(reward_);
                }
            }
        }
    }

    public void ExperienceReward()
    {
        if (getPlayer.player != null)
        {
            PlayerStats stats = getPlayer.player.GetComponent<PlayerStats>();
            PlayerExperience playerEXP = getPlayer.player.GetComponent<PlayerExperience>();

            if (playerEXP != null && stats != null)
            {
                float expAmount = experienceReward * (1f + (stats.PlayerLevel.Value * 0.15f));
                int roundedEXP = Mathf.RoundToInt(expAmount);
                playerEXP.IncreaseEXP(roundedEXP);
            }
        }
    }

    [ClientRpc]
    void SpawnClientRPC(ulong excludeClientId)
    {
        if (NetworkManager.Singleton.LocalClientId == excludeClientId) return;
        Instantiate(particle, transform.position, Quaternion.identity);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    void SpawnServerRPC(ulong excludeClientId)
    {
        SpawnClientRPC(excludeClientId);
    }
}

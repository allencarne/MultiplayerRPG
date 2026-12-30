using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerSave : NetworkBehaviour
{
    // Endurance Regen used to mean "seconds between +5 endurance". It's now endurance per second,
    // like the other regen stats. Old saves are converted once (5 / old value) under a new key.
    const string EnduranceRegenKey = "EnduranceRegen";
    const string OldEnduranceRegenKey = "EnduranceRecharge";

    // Skill tree picks. Version 0 (no version key) stored one index per old fixed slot; the tree's
    // shape changed, so those saves get a free reset and PlayerSkillLoadout re-equips a skill in
    // every unlocked slot. The class is saved with the picks so a class change also resets them.
    const string SkillTreeVersionKey = "SkillTreeVersion";
    const string SkillTreeClassKey = "SkillTreeClass";
    const string SkillChoicesKey = "SkillChoices";
    const string TalentChoicesKey = "TalentChoices";
    readonly string[] oldSkillKeys = { "FirstPassive", "SecondPassive", "ThirdPassive", "Basic", "Offensive", "Mobility", "Defensive", "Utility", "Ultimate" };
    readonly SkillLoadoutSaveFormat skillSaveFormat = new SkillLoadoutSaveFormat();

    [Header("Data")]
    [SerializeField] CharacterCustomizationData customizationData;
    [SerializeField] QuestList questList;
    bool statsInitialized;

    [Header("References")]
    Player player;
    PlayerStateMachine stateMachine;
    PlayerCustomization custom;
    PlayerStats stats;
    PlayerSkillLoadout skillLoadout;
    Inventory inventory;
    EquipmentManager equipment;
    [SerializeField] AttributePoints ap;
    [SerializeField] PlayerExperience exp;
    [SerializeField] PlayerQuest playerQuest;

    [Header("UI")]
    [SerializeField] TextMeshProUGUI saveText;

    private void Awake()
    {
        player = GetComponent<Player>();
        stateMachine = GetComponent<PlayerStateMachine>();
        custom = GetComponent<PlayerCustomization>();
        stats = GetComponent<PlayerStats>();
        skillLoadout = GetComponent<PlayerSkillLoadout>();
        if (skillLoadout == null) Debug.LogError($"{name}: PlayerSave needs a PlayerSkillLoadout on the same object to load and save skills.", this);
        inventory = GetComponentInChildren<Inventory>();
        equipment = GetComponentInChildren<EquipmentManager>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            SetSelectedCharacterServerRpc(PlayerPrefs.GetInt("SelectedCharacter"));

            LoadCustomization();
            LoadPlayerStats();
            LoadCharacterStats();
            LoadPlayerSkills();
            LoadInventory();
            equipment.LoadEquipment();
            equipment.ConsumableSlots.LoadConsumables();
            exp.Initialize();
            LoadQuests();

            statsInitialized = true;

            playerQuest.OnQuestStateChanged.AddListener(SaveQuests);
            playerQuest.OnQuestTurnedIn.AddListener(SaveQuestsOnTurnIn);
        }
        else
        {
            switch (stats.playerClass)
            {
                case PlayerStats.PlayerClass.Beginner:
                    custom.playerNameText.text = $"<sprite name=\"Beginner_Icon\"> {stats.net_playerName.Value}";
                    break;
                case PlayerStats.PlayerClass.Warrior:
                    custom.playerNameText.text = $"<sprite name=\"Warrior_Icon\"> {stats.net_playerName.Value}";
                    break;
                case PlayerStats.PlayerClass.Magician:
                    custom.playerNameText.text = $"<sprite name=\"Magician_Icon\"> {stats.net_playerName.Value}";
                    break;
                case PlayerStats.PlayerClass.Archer:
                    custom.playerNameText.text = $"<sprite name=\"Archer_Icon\"> {stats.net_playerName.Value}";
                    break;
                case PlayerStats.PlayerClass.Rogue:
                    custom.playerNameText.text = $"<sprite name=\"Rogue_Icon\"> {stats.net_playerName.Value}";
                    break;
            }
            custom.bodySprite.color = stats.net_bodyColor.Value;
            custom.playerHeadSprite.color = stats.net_bodyColor.Value;
            custom.hairSprite.color = stats.net_hairColor.Value;

            Material eyeMat = custom.eyesSprite.material;
            eyeMat.SetColor("_NewColor", stats.net_eyeColor.Value);
        }

        ap.OnStatsApplied.AddListener(SaveStats);
        exp.OnEXP.AddListener(SaveStats);
        if (skillLoadout != null) skillLoadout.LoadoutChanged += SaveStats;
    }

    public override void OnNetworkDespawn()
    {
        ap.OnStatsApplied.RemoveListener(SaveStats);
        exp.OnEXP.RemoveListener(SaveStats);
        if (skillLoadout != null) skillLoadout.LoadoutChanged -= SaveStats;

        playerQuest.OnQuestStateChanged.RemoveListener(SaveQuests);
        playerQuest.OnQuestTurnedIn.RemoveListener(SaveQuestsOnTurnIn);
    }

    [ServerRpc]
    void SetSelectedCharacterServerRpc(int slot)
    {
        stats.net_CharacterSlot.Value = slot;
    }

    void LoadCustomization()
    {
        int slot = PlayerPrefs.GetInt("SelectedCharacter");

        string name = PlayerPrefs.GetString($"Character{slot}Name", "No Name");
        int hairIndex = PlayerPrefs.GetInt($"Character{slot}HairStyle");
        int eyeIndex = PlayerPrefs.GetInt($"Character{slot}EyeStyle");
        Color skinCol = customizationData.skinColors[PlayerPrefs.GetInt($"Character{slot}SkinColor")];
        Color hairCol = customizationData.hairColors[PlayerPrefs.GetInt($"Character{slot}HairColor")];
        Color eyeCol = customizationData.eyeColors[PlayerPrefs.GetInt($"Character{slot}EyeColor")];

        switch (stats.playerClass)
        {
            case PlayerStats.PlayerClass.Beginner:
                custom.playerNameText.text = $"<sprite name=\"Beginner_Icon\"> {name}";
                break;
            case PlayerStats.PlayerClass.Warrior:
                custom.playerNameText.text = $"<sprite name=\"Warrior_Icon\"> {name}";
                break;
            case PlayerStats.PlayerClass.Magician:
                custom.playerNameText.text = $"<sprite name=\"Magician_Icon\"> {name}";
                break;
            case PlayerStats.PlayerClass.Archer:
                custom.playerNameText.text = $"<sprite name=\"Archer_Icon\"> {name}";
                break;
            case PlayerStats.PlayerClass.Rogue:
                custom.playerNameText.text = $"<sprite name=\"Rogue_Icon\"> {name}";
                break;
        }

        custom.bodySprite.color = skinCol;
        custom.playerHeadSprite.color = skinCol;
        custom.hairSprite.color = hairCol;

        Material eyeMat = custom.eyesSprite.material;
        eyeMat.SetColor("_NewColor", eyeCol);

        if (IsServer)
        {
            ApplyCustomization(slot, name, skinCol, hairCol, eyeCol, hairIndex, eyeIndex);
        }
        else
        {
            LoadCustomizationServerRPC(slot, name, skinCol, hairCol, eyeCol, hairIndex, eyeIndex);
        }
    }

    void ApplyCustomization(int slot, FixedString32Bytes name, Color skin, Color hair, Color eye, int hairIndex, int eyeIndex)
    {
        stats.net_CharacterSlot.Value = slot;
        stats.net_playerName.Value = name;
        stats.net_bodyColor.Value = skin;
        stats.net_hairColor.Value = hair;
        stats.net_eyeColor.Value = eye;

        custom.net_HairIndex.Value = hairIndex;
        custom.net_EyeIndex.Value = eyeIndex;
    }

    [ServerRpc]
    void LoadCustomizationServerRPC(int slot, FixedString32Bytes name, Color skin, Color hair, Color eye, int hairIndex, int eyeIndex)
    {
        ApplyCustomization(slot, name, skin, hair, eye, hairIndex, eyeIndex);
    }

    void LoadPlayerStats()
    {
        int slot = PlayerPrefs.GetInt("SelectedCharacter");

        int level = PlayerPrefs.GetInt($"{slot}PlayerLevel", 1);
        int playerClass = PlayerPrefs.GetInt($"{slot}PlayerClass", 0);
        float currentExp = PlayerPrefs.GetFloat($"{slot}CurrentExperience", 0);
        int ap = PlayerPrefs.GetInt($"{slot}AP", 0);
        float coins = PlayerPrefs.GetFloat($"{slot}Coins", 0);

        stats.playerClass = (PlayerStats.PlayerClass)playerClass;

        if (IsServer)
        {
            ApplyPlayerStats(level, currentExp, coins, ap);
        }
        else
        {
            LoadPlayerStatsServerRPC(level, currentExp, coins, ap);
        }
    }

    void ApplyPlayerStats(int level, float cEXP, float coins, int ap)
    {
        stats.PlayerLevel.Value = level;
        stats.CurrentExperience.Value = cEXP;
        stats.AttributePoints.Value = ap;
        stats.Coins = coins;
    }

    [ServerRpc]
    void LoadPlayerStatsServerRPC(int level, float cEXP, float coins, int ap)
    {
        ApplyPlayerStats(level, cEXP, coins, ap);
    }

    void LoadCharacterStats()
    {
        int slot = PlayerPrefs.GetInt("SelectedCharacter");

        float health = PlayerPrefs.GetFloat($"{slot}MaxHealth", stats.ScalingData.BaseHealth);
        float currentHealth = PlayerPrefs.GetFloat($"{slot}CurrentHealth", health);
        float healthRegen = PlayerPrefs.GetFloat($"{slot}HealthRegen", stats.ScalingData.BaseHealthRegen);

        float recharge = PlayerPrefs.GetFloat($"{slot}Recharge", stats.ScalingData.BaseRecharge);
        float dexterity = PlayerPrefs.GetFloat($"{slot}Dexterity", stats.ScalingData.BaseDexterity);

        float end = PlayerPrefs.GetFloat($"{slot}MaxEndurance", stats.ScalingData.BaseEndurance);
        float currentEnd = PlayerPrefs.GetFloat($"{slot}CurrentEndurance", end);
        float endRegen = LoadEnduranceRegen(slot);

        float precision = PlayerPrefs.GetFloat($"{slot}Precision", stats.ScalingData.BasePrecision);
        float ferocity = PlayerPrefs.GetFloat($"{slot}Ferocity", stats.ScalingData.BaseFerocity);

        float power = PlayerPrefs.GetFloat($"{slot}Damage", stats.ScalingData.BasePower);
        float vamp = PlayerPrefs.GetFloat($"{slot}Vamp", stats.ScalingData.BaseVamp);

        float armor = PlayerPrefs.GetFloat($"{slot}Armor", stats.ScalingData.BaseArmor);
        float lethality = PlayerPrefs.GetFloat($"{slot}Lethality", stats.ScalingData.BaseLethality);

        float mana = PlayerPrefs.GetFloat($"{slot}MaxMana", stats.ScalingData.BaseMana);
        float currentMana = PlayerPrefs.GetFloat($"{slot}CurrentMana", mana);
        float manaRegen = PlayerPrefs.GetFloat($"{slot}ManaRecharge", stats.ScalingData.BaseManaRegen);

        float speed = PlayerPrefs.GetFloat($"{slot}Speed", stats.ScalingData.BaseSpeed);

        if (IsServer)
        {
            ApplyCharacterStats(health, currentHealth, healthRegen, recharge, dexterity, end, currentEnd, endRegen, precision, ferocity, power, vamp, armor, lethality, mana, currentMana, manaRegen, speed);
        }
        else
        {
            LoadCharacterStatsServerRPC(health, currentHealth, healthRegen, recharge, dexterity, end, currentEnd, endRegen, precision, ferocity, power, vamp, armor, lethality, mana, currentMana, manaRegen, speed);
        }
    }

    float LoadEnduranceRegen(int slot)
    {
        string key = $"{slot}{EnduranceRegenKey}";
        if (PlayerPrefs.HasKey(key)) return PlayerPrefs.GetFloat(key);

        string oldKey = $"{slot}{OldEnduranceRegenKey}";
        if (!PlayerPrefs.HasKey(oldKey)) return stats.ScalingData.BaseEnduranceRegen;

        float secondsPerFive = PlayerPrefs.GetFloat(oldKey);
        return secondsPerFive > 0f ? 5f / secondsPerFive : stats.ScalingData.BaseEnduranceRegen;
    }

    void ApplyCharacterStats(float health, float currentHealth, float healthRegen, float recharge, float dexterity, float end, float currentEnd, float endRegen, float precision, float ferocity, float power, float vamp, float armor, float lethality, float mana, float currentMana, float manaRegen, float speed)
    {
        stats.net_BaseHealth.Value = health;
        stats.net_CurrentHealth.Value = Mathf.Clamp(currentHealth, 0f, health);
        stats.net_BaseHealthRegen.Value = healthRegen;

        stats.net_BaseCDR.Value = recharge;
        stats.net_BaseAS.Value = dexterity;

        stats.net_BaseEndurance.Value = end;
        stats.net_CurrentEndurance.Value = Mathf.Clamp(currentEnd, 0f, end);
        stats.net_BaseEnduranceRegen.Value = endRegen;

        stats.net_BasePrecision.Value = precision;
        stats.net_BaseFerocity.Value = ferocity;

        stats.net_BaseDamage.Value = power;
        stats.net_BaseVamp.Value = vamp;

        stats.net_BaseArmor.Value = armor;
        stats.net_BaseLethality.Value = lethality;

        stats.net_BaseMana.Value = mana;
        stats.net_CurrentMana.Value = Mathf.Clamp(currentMana, 0f, mana);
        stats.net_BaseManaRegen.Value = manaRegen;

        stats.net_BaseSpeed.Value = speed;

        float modHealth = stats.GetModifier(StatType.Health);
        stats.RecalculateTotalHealth(modHealth);
    }

    [ServerRpc]
    void LoadCharacterStatsServerRPC(float health, float currentHealth, float healthRegen, float recharge, float dexterity, float end, float currentEnd, float endRegen, float precision, float ferocity, float power, float vamp, float armor, float lethality, float mana, float currentMana, float manaRegen, float speed)
    {
        ApplyCharacterStats(health, currentHealth, healthRegen, recharge, dexterity, end, currentEnd, endRegen, precision, ferocity, power, vamp, armor, lethality, mana, currentMana, manaRegen, speed);
    }

    // Runs after LoadPlayerStats, so the class is known and the server has the level before it
    // checks these picks (RPCs from one client arrive in order).
    void LoadPlayerSkills()
    {
        if (skillLoadout == null) return;
        int slot = PlayerPrefs.GetInt("SelectedCharacter");

        int version = PlayerPrefs.GetInt($"{slot}{SkillTreeVersionKey}", 0);
        int savedClass = PlayerPrefs.GetInt($"{slot}{SkillTreeClassKey}", -1);
        bool isUsable = version == SkillLoadoutSaveFormat.CurrentVersion && savedClass == (int)stats.playerClass;

        int[] skills = isUsable ? skillSaveFormat.Parse(PlayerPrefs.GetString($"{slot}{SkillChoicesKey}", "")) : new int[0];
        int[] talents = isUsable ? skillSaveFormat.Parse(PlayerPrefs.GetString($"{slot}{TalentChoicesKey}", "")) : new int[0];
        skillLoadout.LoadFromSave(stats.playerClass, skills, talents);
    }

    void SavePlayerSkills(int slot)
    {
        // Until the server has answered the load, the loadout still holds spawn defaults: saving
        // those would wipe the real picks.
        if (skillLoadout == null || !skillLoadout.HasLoadedFor(stats.playerClass)) return;

        PlayerPrefs.SetInt($"{slot}{SkillTreeVersionKey}", SkillLoadoutSaveFormat.CurrentVersion);
        PlayerPrefs.SetInt($"{slot}{SkillTreeClassKey}", (int)skillLoadout.CurrentClass.PlayerClass);
        PlayerPrefs.SetString($"{slot}{SkillChoicesKey}", skillSaveFormat.Format(skillLoadout.Loadout.CopySkillChoices()));
        PlayerPrefs.SetString($"{slot}{TalentChoicesKey}", skillSaveFormat.Format(skillLoadout.Loadout.CopyTalentChoices()));
        foreach (string oldKey in oldSkillKeys) PlayerPrefs.DeleteKey($"{slot}{oldKey}");
    }

    public void SaveStats()
    {
        if (!IsOwner) return;
        if (!statsInitialized) return;

        int slot = PlayerPrefs.GetInt("SelectedCharacter");

        PlayerPrefs.SetInt($"{slot}PlayerLevel", stats.PlayerLevel.Value);
        PlayerPrefs.SetInt($"{slot}PlayerClass", (int)stats.playerClass);
        PlayerPrefs.SetFloat($"{slot}CurrentExperience", stats.CurrentExperience.Value);
        PlayerPrefs.SetFloat($"{slot}RequiredExperience", stats.RequiredExperience.Value);
        PlayerPrefs.SetFloat($"{slot}Coins", stats.Coins);
        PlayerPrefs.SetInt($"{slot}AP", stats.AttributePoints.Value);

        // Stats
        PlayerPrefs.SetFloat($"{slot}MaxHealth", stats.net_BaseHealth.Value);
        PlayerPrefs.SetFloat($"{slot}CurrentHealth", stats.net_CurrentHealth.Value);
        PlayerPrefs.SetFloat($"{slot}HealthRegen", stats.net_BaseHealthRegen.Value);

        PlayerPrefs.SetFloat($"{slot}MaxMana", stats.net_BaseMana.Value);
        PlayerPrefs.SetFloat($"{slot}CurrentMana", stats.net_CurrentMana.Value);
        PlayerPrefs.SetFloat($"{slot}ManaRecharge", stats.net_BaseManaRegen.Value);

        PlayerPrefs.SetFloat($"{slot}MaxEndurance", stats.net_BaseEndurance.Value);
        PlayerPrefs.SetFloat($"{slot}CurrentEndurance", stats.net_CurrentEndurance.Value);
        PlayerPrefs.SetFloat($"{slot}{EnduranceRegenKey}", stats.net_BaseEnduranceRegen.Value);
        PlayerPrefs.DeleteKey($"{slot}{OldEnduranceRegenKey}");

        PlayerPrefs.SetFloat($"{slot}Speed", stats.net_BaseSpeed.Value);
        PlayerPrefs.SetFloat($"{slot}Vamp", stats.net_BaseVamp.Value);
        PlayerPrefs.SetFloat($"{slot}Damage", stats.net_BaseDamage.Value);
        PlayerPrefs.SetFloat($"{slot}AttackSpeed", stats.net_BaseAS.Value);
        PlayerPrefs.SetFloat($"{slot}CDR", stats.net_BaseCDR.Value);
        PlayerPrefs.SetFloat($"{slot}Armor", stats.net_BaseArmor.Value);

        SavePlayerSkills(slot);

        PlayerPrefs.Save();
        StartCoroutine(SaveText());
    }

    public void SaveInventory(InventorySlotData slotData, int slotIndex, bool saveImmediately = true)
    {
        string prefix = $"Character{PlayerPrefs.GetInt("SelectedCharacter")}_";
        string key = $"{prefix}InventorySlot_{slotIndex}";

        if (slotData == null || slotData.item == null || slotData.quantity <= 0)
        {
            PlayerPrefs.DeleteKey(key);
            if (saveImmediately) PlayerPrefs.Save();
            return;
        }

        string baseName = slotData.item.name.Replace("(Clone)", "").Trim();
        int qty = slotData.quantity;
        ItemRarity rarity = slotData.rarity;
        ItemQuality quality = slotData.quality;
        List<StatModifier> modifiers = slotData.modifiers ?? new List<StatModifier>();

        // Serialize modifiers as: value,statTypeInt,sourceInt;value,...
        StringBuilder modsSb = new StringBuilder();
        for (int i = 0; i < modifiers.Count; i++)
        {
            StatModifier m = modifiers[i];
            modsSb.Append(m.value)
                  .Append(',')
                  .Append((int)m.statType)
                  .Append(',')
                  .Append((int)m.source);
            if (i < modifiers.Count - 1) modsSb.Append(';');
        }

        string value = $"{baseName}|{qty}|{rarity}|{quality}|{modsSb}";
        PlayerPrefs.SetString(key, value);
        if (saveImmediately) PlayerPrefs.Save();
    }

    public void SaveEquipment(InventorySlotData slotData, int slotIndex)
    {
        // Save the equipment slot for the currently selected character
        string prefix = $"Character{PlayerPrefs.GetInt("SelectedCharacter")}_";
        string key = $"{prefix}EquipmentSlot_{slotIndex}";

        // If the slot is empty, delete the key to clear the slot
        if (slotData == null || slotData.item == null)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            return;
        }

        string baseName = slotData.item.name.Replace("(Clone)", "").Trim();
        ItemRarity rarity = slotData.rarity;
        ItemQuality quality = slotData.quality;
        List<StatModifier> modifiers = slotData.modifiers ?? new List<StatModifier>();

        // Serialize modifiers as: value,statTypeInt,sourceInt;value,...
        StringBuilder modsSb = new StringBuilder();
        for (int i = 0; i < modifiers.Count; i++)
        {
            StatModifier m = modifiers[i];
            modsSb.Append(m.value)
                  .Append(',')
                  .Append((int)m.statType)
                  .Append(',')
                  .Append((int)m.source);
            if (i < modifiers.Count - 1) modsSb.Append(';');
        }

        // Format: ItemName|Rarity|Quality|mods
        string value = $"{baseName}|{rarity}|{quality}|{modsSb}";
        PlayerPrefs.SetString(key, value);
        PlayerPrefs.Save();
    }

    public void LoadInventory()
    {
        // prefix for the PlayerPrefs keys based on the selected character
        string prefix = $"Character{PlayerPrefs.GetInt("SelectedCharacter")}_";

        // for each inventory slot, check if there's a saved item and load it
        for (int i = 0; i < inventory.inventorySlots; i++)
        {
            // Construct the PlayerPrefs key for this slot
            string key = $"{prefix}InventorySlot_{i}";

            // Check if there's a saved item for this slot
            if (PlayerPrefs.HasKey(key))
            {
                // Retrieve the saved string for this slot
                string saved = PlayerPrefs.GetString(key);

                // Split the saved string into parts: item name and quantity
                string[] parts = saved.Split('|');

                // Validate the parts and parse the quantity
                if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]) && int.TryParse(parts[1], out int quantity))
                {
                    // Retrieve the item name from the saved string
                    string itemName = parts[0];

                    // Get the item template from the item database using the item name
                    Item template = inventory.itemDatabase.GetItemByName(itemName);

                    // If the template is found, create a new InventorySlotData for this slot
                    if (template != null)
                    {
                        // Create a new InventorySlotData for this slot using the template and saved quantity
                        ItemRarity rarity = template.ItemRarity;
                        ItemQuality quality = template.ItemQuality;
                        List<StatModifier> modifiers = new List<StatModifier>();

                        // If the saved string contains rarity and quality, parse them
                        if (parts.Length >= 4)
                        {
                            // parse enums by name or numeric fallback
                            if (!Enum.TryParse(parts[2], out rarity))
                            {
                                if (int.TryParse(parts[2], out int rInt)) rarity = (ItemRarity)rInt;
                            }
                            if (!Enum.TryParse(parts[3], out quality))
                            {
                                if (int.TryParse(parts[3], out int qInt)) quality = (ItemQuality)qInt;
                            }
                        }

                        // If the saved string contains modifiers, parse them
                        if (parts.Length >= 5 && !string.IsNullOrEmpty(parts[4]))
                        {
                            string modsPart = parts[4];
                            string[] modEntries = modsPart.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

                            // Parse each modifier entry and create StatModifier instances
                            foreach (string me in modEntries)
                            {
                                string[] modParts = me.Split(',');
                                if (modParts.Length == 3 &&
                                    float.TryParse(modParts[0], out float val) &&
                                    int.TryParse(modParts[1], out int statInt) &&
                                    int.TryParse(modParts[2], out int srcInt))
                                {
                                    StatModifier m = new StatModifier
                                    {
                                        value = val,
                                        statType = (StatType)statInt,
                                        source = (ModSource)srcInt
                                    };
                                    modifiers.Add(m);
                                }
                            }
                        }

                        inventory.items[i] = new InventorySlotData(template, quantity, rarity, quality, modifiers);
                    }
                    else
                    {
                        // If the template is not found, log a warning and clear the slot
                        Debug.LogWarning($"Item '{itemName}' not found in ItemDatabase.");

                        // Force clear the slot if the item is invalid
                        inventory.items[i] = null;
                    }
                }
                else
                {
                    // If the saved string is malformed, log a warning and clear the slot
                    Debug.LogWarning($"Malformed inventory string for key: {key}");

                    // Force clear the slot if the saved string is invalid
                    inventory.items[i] = null;
                }
            }
            else
            {
                // If there's no saved item for this slot, ensure the slot is null
                inventory.items[i] = null;
            }
        }

        // Update the inventory UI after loading all items
        inventory.inventoryUI.UpdateUI();
    }

    IEnumerator SaveText()
    {
        saveText.text = "Save";
        yield return new WaitForSeconds(1);
        saveText.text = "";
    }

    public void SaveQuests()
    {
        if (!IsOwner) return;
        if (playerQuest == null) return;

        int slot = PlayerPrefs.GetInt("SelectedCharacter");
        string prefix = $"Character{slot}_";

        foreach (QuestProgress progress in playerQuest.activeQuests)
        {
            // Only save quests that are in progress or completed, not failed or turned in
            if (progress == null || progress.quest == null) continue;

            //Base key for this quest
            string questKeyBase = $"{prefix}{progress.quest.QuestID}";

            // Save the quest state (InProgress, Completed, etc.)
            PlayerPrefs.SetInt($"{questKeyBase}_State", (int)progress.state);

            foreach (QuestObjective obj in progress.objectives)
            {
                // Save current amount for each objective, using a key that includes the objective ID
                if (obj == null) continue;
                PlayerPrefs.SetInt($"{questKeyBase}_Obj_{obj.ObjectiveID}", obj.CurrentAmount);
            }
        }

        PlayerPrefs.Save();
    }

    void SaveQuestsOnTurnIn(Quest q)
    {
        SaveQuests();
    }

    void LoadQuests()
    {
        if (!IsOwner) return;
        if (playerQuest == null) return;
        if (questList.QuestDatabase == null || questList.QuestDatabase.Length == 0) return;

        int slot = PlayerPrefs.GetInt("SelectedCharacter");
        string prefix = $"Character{slot}_";

        foreach (Quest quest in questList.QuestDatabase)
        {
            if (quest == null) continue;

            string questKeyBase = $"{prefix}{quest.QuestID}";
            string stateKey = $"{questKeyBase}_State";

            // If there's no saved state for this quest, skip it (means it wasn't accepted or progressed yet)
            if (!PlayerPrefs.HasKey(stateKey)) continue;

            // Get saved state, default to InProgress if somehow missing (shouldn't happen since we check HasKey)
            int savedStateInt = PlayerPrefs.GetInt(stateKey, (int)QuestState.InProgress);
            QuestState savedState = (QuestState)savedStateInt;

            // If quest not yet accepted, accept it to reconstruct progress
            QuestProgress existing = playerQuest.activeQuests.Find(qp => qp.quest == quest);
            if (existing == null) playerQuest.AcceptQuest(quest, false);

            // Now update progress values from saved data
            QuestProgress progress = playerQuest.activeQuests.Find(qp => qp.quest == quest);
            if (progress == null) continue;

            // Restore each objective current amount
            foreach (QuestObjective obj in progress.objectives)
            {
                string objKey = $"{questKeyBase}_Obj_{obj.ObjectiveID}";
                if (PlayerPrefs.HasKey(objKey))
                {
                    int savedAmount = PlayerPrefs.GetInt(objKey, 0);
                    obj.CurrentAmount = Mathf.Min(savedAmount, obj.RequiredAmount);
                }
            }

            // Restore saved state
            progress.state = savedState;

            // Ensure completion flags are consistent
            progress.CheckCompletion();
        }

        // Notify listeners so UI and other systems update
        playerQuest.OnQuestStateChanged?.Invoke();
    }

    public void SaveConsumable(InventorySlotData slotData, int slotIndex)
    {
        string prefix = $"Character{PlayerPrefs.GetInt("SelectedCharacter")}_";
        string key = $"{prefix}ConsumableSlot_{slotIndex}";

        // Empty slot: clear the key
        if (slotData == null || slotData.item == null || slotData.quantity <= 0)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            return;
        }

        string baseName = slotData.item.name.Replace("(Clone)", "").Trim();

        // Format: ItemName|Quantity|Rarity|Quality
        PlayerPrefs.SetString(key, $"{baseName}|{slotData.quantity}|{slotData.rarity}|{slotData.quality}");
        PlayerPrefs.Save();
    }
}

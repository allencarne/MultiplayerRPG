using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NPCData", menuName = "Scriptable Objects/Character/NPCData")]
public class NPCData : ScriptableObject
{
    [Header("Info")]
    public string NPC_ID;
    public string NPCName;
    public int NPC_Level;
    public NPCClass npcClass;
    [Tooltip("Optional combat class, like a player's: Warrior, Magician, Archer or Rogue (never Beginner). " +
             "Shows its icon before the NPC's name, over their head and in the dialogue and quest windows. Empty = no class yet.")]
    public ClassDefinition CombatClass;

    [Header("Stats")]
    public int MaxHealth;
    public int Damage;
    public int Speed;
    public int AttackSpeed;
    public int CoolDownRecution;
    public float Armor;
    public float HealthRegeneration;

    public float TotalPatience;

    [Header("Radius")]
    public float BasicRadius;
    public float SpecialRadius;
    public float UltimateRadius;
    public float DeAggroRadius;

    [Header("Customization")]
    public int skinColorIndex;

    public int hairStyleIndex;
    public int hairColorIndex;

    public int eyeStyleIndex;
    public int eyeColorIndex;

    [Header("Equipment")]
    public int HelmIndex;
    public int ChestIndex;
    public int LegsIndex;
    public Sprite Weapon;
    //public NPCWeaponType WeaponType;
    public WeaponType WeaponType;

    [Header("Skills")]
    public PassiveSkillData PassiveAbility;
    public ActiveSkillData BasicAbility;
    public ActiveSkillData SpecialAbility;
    public ActiveSkillData UltimateAbility;

    [Header("Dialogue")]
    [Tooltip("Optional. Shown in the dialogue panel; without one, the panel shows the first letter of the NPC's name.")]
    public Sprite Portrait;
    [TextArea(3, 8)] public string[] Dialogue;

    [Header("Quest")]
    public List<Quest> Quests;

    [Header("Vendor")]
    public Item[] VendorItems;
    //public InventorySlotData[] SlotData;

    [Header("Patrol")]
    public Vector2[] waypoints;

    /// <summary>The TextMeshPro tag for the role icon (quest giver, vendor, guard...), as shown by the NPC's name.</summary>
    public string RoleIconTag => $"<sprite name=\"Spr_Icon_Class_NPC_{GetRoleIconIndex()}\">";

    /// <summary>The TextMeshPro tag for the combat class icon, the same one players show. Empty without a class.</summary>
    public string ClassIconTag => CombatClass != null ? $"<sprite name=\"{CombatClass.PlayerClass}_Icon\">" : string.Empty;

    /// <summary>
    /// "[class] Name [role]": the combat class icon first, like a player's name, then the role icon.
    /// For the name over the NPC and the dialogue and quest windows.
    /// </summary>
    public string GetNameWithIcons() => CombatClass != null
        ? $"{ClassIconTag} {NPCName} {RoleIconTag}"
        : $"{NPCName} {RoleIconTag}";

    /// <summary>"Guard", or "Guard - Warrior" once the NPC has a class.</summary>
    public string GetRoleText() => CombatClass != null ? $"{npcClass} - {CombatClass.DisplayName}" : npcClass.ToString();

    // The order of the sprites in TMP_Icons_Class_NPC.
    private int GetRoleIconIndex() => npcClass switch
    {
        NPCClass.Guard => 0,
        NPCClass.Patrol => 1,
        NPCClass.Vendor => 2,
        NPCClass.Refiner => 3,
        NPCClass.Villager => 4,
        _ => 5,
    };

    private void OnValidate()
    {
        if (CombatClass != null && CombatClass.PlayerClass == PlayerStats.PlayerClass.Beginner)
        {
            Debug.LogWarning($"{name}: NPCs can't be Beginners. Pick Warrior, Magician, Archer or Rogue, or leave Combat Class empty.", this);
        }
    }
}

public enum NPCClass
{
    Quest,
    Vendor,
    Guard,
    Patrol,
    Villager,
    Refiner
}
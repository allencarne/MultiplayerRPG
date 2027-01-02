using System;
using UnityEngine;

/// <summary>
/// Colours for words inside text: stat names, damage kinds, status effects and quest words.
/// RichTextTheme, the Attribute panel and the stat breakdowns read these.
/// </summary>
/// <remarks>Defaults are the values SO_RichTextTheme held before colours moved to the UI theme.</remarks>
[Serializable]
public class UIKeywordPalette
{
    [Header("Stats")]
    [SerializeField] private Color health = new Color(0.447f, 0.835f, 0.447f);
    [SerializeField] private Color healthRegen = new Color(0.447f, 0.835f, 0.447f);
    [SerializeField] private Color recharge = new Color(1f, 0.961f, 0.616f);
    [SerializeField] private Color dexterity = new Color(1f, 0.961f, 0.616f);
    [SerializeField] private Color endurance = new Color(1f, 0.878f, 0.510f);
    [SerializeField] private Color enduranceRegen = new Color(1f, 0.878f, 0.510f);
    [SerializeField] private Color precision = new Color(1f, 0.800f, 0.502f);
    [SerializeField] private Color ferocity = new Color(1f, 0.800f, 0.502f);
    [SerializeField] private Color power = new Color(0.965f, 0.600f, 0.533f);
    [SerializeField] private Color vamp = new Color(0.965f, 0.600f, 0.533f);
    [SerializeField] private Color armor = new Color(0.624f, 0.659f, 0.855f);
    [SerializeField] private Color lethality = new Color(0.624f, 0.659f, 0.855f);
    [SerializeField] private Color mana = new Color(0.502f, 0.871f, 0.918f);
    [SerializeField] private Color manaRegen = new Color(0.502f, 0.871f, 0.918f);
    [SerializeField] private Color speed = new Color(0.690f, 0.745f, 0.773f);

    [Header("Damage")]
    [SerializeField] private Color physicalDamage = new Color(0.965f, 0.600f, 0.533f);
    [SerializeField] private Color trueDamage = new Color(0.573f, 0.573f, 0.573f);
    [SerializeField] private Color percentHealthDamage = new Color(0.957f, 0.561f, 0.694f);
    [SerializeField] private Color damageRatioText = new Color(1f, 0.878f, 0.510f);

    [Header("Status effects")]
    [SerializeField] private Color buff = new Color(0.612f, 0.827f, 0.608f);
    [SerializeField] private Color debuff = new Color(0.937f, 0.541f, 0.541f);
    [SerializeField] private Color crowdControl = new Color(0.941f, 0.855f, 0.392f);

    [Header("Skill words")]
    [SerializeField] private Color mobility = new Color(0.859f, 0.859f, 0.859f);
    [SerializeField] private Color utility = new Color(0.191f, 0.736f, 0.583f);

    [Header("Stat changes and breakdowns")]
    [Tooltip("Quiet detail, such as a cooldown's breakdown or a stat's base value.")]
    [SerializeField] private Color muted = new Color(0.690f, 0.690f, 0.690f);
    [SerializeField] private Color statIncrease = new Color(0.4f, 1f, 0.4f);
    [SerializeField] private Color statDecrease = new Color(0.85f, 0.25f, 0.25f);
    [Tooltip("The part of a stat that comes from worn gear, in the Attribute panel's breakdown.")]
    [SerializeField] private Color fromGear = new Color(0.2f, 0.769f, 1f);

    [Header("Quest words")]
    [SerializeField] private Color enemy = new Color(0.769f, 0.173f, 0f);
    [SerializeField] private Color location = new Color(0.749f, 0.565f, 0f);
    [SerializeField] private Color objective = new Color(0.067f, 0.333f, 0.8f);
    [SerializeField] private Color questItem = new Color(0.220f, 0.463f, 0.114f);

    public Color PhysicalDamage => physicalDamage;
    public Color TrueDamage => trueDamage;
    public Color PercentHealthDamage => percentHealthDamage;
    public Color DamageRatioText => damageRatioText;
    public Color Buff => buff;
    public Color Debuff => debuff;
    public Color CrowdControl => crowdControl;
    public Color Mobility => mobility;
    public Color Utility => utility;
    public Color Muted => muted;
    public Color StatIncrease => statIncrease;
    public Color StatDecrease => statDecrease;
    public Color FromGear => fromGear;
    public Color Enemy => enemy;
    public Color Location => location;
    public Color Objective => objective;
    public Color QuestItem => questItem;

    public Color GetStatColor(StatType stat) => stat switch
    {
        StatType.Health => health,
        StatType.HealthRegen => healthRegen,
        StatType.Recharge => recharge,
        StatType.Dexterity => dexterity,
        StatType.Endurance => endurance,
        StatType.EnduranceRegen => enduranceRegen,
        StatType.Precision => precision,
        StatType.Ferocity => ferocity,
        StatType.Power => power,
        StatType.Vamp => vamp,
        StatType.Armor => armor,
        StatType.Lethality => lethality,
        StatType.Mana => mana,
        StatType.ManaRegen => manaRegen,
        StatType.Speed => speed,
        _ => Color.white
    };
}

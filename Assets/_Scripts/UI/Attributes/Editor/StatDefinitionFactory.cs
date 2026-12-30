using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only, for the one-time Attribute migration. Creates a StatDefinition per stat from what the
/// old panel showed (icon, name and colour), plus a description written from the game's code, and
/// a StatCatalog listing them in the old panel's order.
/// </summary>
/// <remarks>
/// An existing definition is never overwritten, so edits made after a first run are kept.
/// The point amounts match the old Apply button: Health +1, Power +1, Dexterity and Recharge +0.01.
/// </remarks>
public class StatDefinitionFactory
{
    public const string Folder = "Assets/ScriptableObjects/Character Data/Stats";
    public const string CatalogPath = Folder + "/SO_StatCatalog.asset";

    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public StatDefinitionFactory(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    public StatCatalog CreateAll(IReadOnlyList<LegacyStatRow> rows)
    {
        EnsureFolder();
        List<StatDefinition> definitions = new List<StatDefinition>();
        int created = 0;
        foreach (LegacyStatRow row in rows)
        {
            string path = $"{Folder}/SO_Stat_{row.Stat}.asset";
            StatDefinition definition = AssetDatabase.LoadAssetAtPath<StatDefinition>(path);
            if (definition == null)
            {
                definition = Create(row, path);
                created++;
            }
            definitions.Add(definition);
        }

        report.Add($"Stat definitions: created {created}, kept {rows.Count - created} existing, in {Folder}.");
        return CreateOrUpdateCatalog(definitions);
    }

    private StatDefinition Create(LegacyStatRow row, string path)
    {
        StatDefinition definition = ScriptableObject.CreateInstance<StatDefinition>();
        AssetDatabase.CreateAsset(definition, path);

        SerializedObject fields = new SerializedObject(definition);
        writer.SetEnum(fields, "stat", (int)row.Stat);
        writer.SetString(fields, "displayName", row.DisplayName);
        writer.SetObject(fields, "icon", row.Icon);
        writer.SetColor(fields, "color", row.Color);
        writer.SetString(fields, "description", GetDescription(row.Stat));
        // Their totals ignore percent modifiers (see StatBlock.ComputeTotal), so showing them would mislead.
        writer.SetBool(fields, "showPercentModifiers", row.Stat != StatType.Health && row.Stat != StatType.Armor);
        float perPoint = GetAmountPerPoint(row.Stat);
        writer.SetBool(fields, "canSpendPoints", perPoint > 0f);
        writer.SetFloat(fields, "amountPerPoint", perPoint > 0f ? perPoint : 1f);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(definition);
        return definition;
    }

    private StatCatalog CreateOrUpdateCatalog(List<StatDefinition> definitions)
    {
        StatCatalog catalog = AssetDatabase.LoadAssetAtPath<StatCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<StatCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            report.Add($"Created the stat catalog at {CatalogPath}.");
        }

        SerializedObject fields = new SerializedObject(catalog);
        writer.SetObjectArray(fields, "definitions", definitions.ToArray());
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    private void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(Folder)) return;
        int split = Folder.LastIndexOf('/');
        AssetDatabase.CreateFolder(Folder.Substring(0, split), Folder.Substring(split + 1));
    }

    private float GetAmountPerPoint(StatType stat)
    {
        switch (stat)
        {
            case StatType.Health: return 1f;
            case StatType.Power: return 1f;
            case StatType.Dexterity: return 0.01f;
            case StatType.Recharge: return 0.01f;
            default: return 0f;
        }
    }

    // Written from how the code uses each stat today. Edit the assets if the rules change.
    private string GetDescription(StatType stat)
    {
        switch (stat)
        {
            case StatType.Health: return "Your maximum health. You are defeated when it reaches 0.";
            case StatType.HealthRegen: return "Health restored every second.";
            case StatType.Recharge: return "Shortens skill cooldowns. Cooldowns are divided by your Recharge, so 1.25 makes them 20% shorter.";
            case StatType.Dexterity: return "Attack and cast speed. Cast and recovery times are divided by your Dexterity.";
            case StatType.Endurance: return "Your maximum endurance.";
            case StatType.EnduranceRegen: return "Endurance restored every second.";
            case StatType.Precision: return "Chance to land a critical hit, in percent. 10 Precision is a 10% chance.";
            case StatType.Ferocity: return "Extra critical hit damage. Critical hits deal 150% damage, plus 1% per point of Ferocity.";
            case StatType.Power: return "Raises the damage of skills that scale with Power.";
            case StatType.Vamp: return "Your basic attacks heal you for this percent of the damage they deal.";
            case StatType.Armor: return "Reduces damage taken, except true damage. 100 Armor halves it.";
            case StatType.Lethality: return "Ignores this much of the target's Armor.";
            case StatType.Mana: return "Your maximum mana, spent to use skills.";
            case StatType.ManaRegen: return "Mana restored every second.";
            case StatType.Speed: return "How fast you move.";
            default: return string.Empty;
        }
    }
}

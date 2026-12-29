using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// One-time tool for status effects phase 2. Delete this file and its asset once it has run.
// It works through AssetDatabase and PrefabUtility, so Unity creates every GUID and .meta itself.
// Running it twice is safe: existing assets are updated instead of duplicated.
[CreateAssetMenu(menuName = "Scriptable Objects/Status Effects/Phase 2 Setup (one-time)")]
public class StatusEffectPhase2Setup : ScriptableObject
{
    const string EffectFolder = "Assets/ScriptableObjects/Status Effects";
    const string BuffIconFolder = "Assets/Prefabs/UI/HealthBar/Buffs/";
    const string DebuffIconFolder = "Assets/Prefabs/UI/HealthBar/Debuff/";
    const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    const string EnemyPrefabPath = "Assets/Prefabs/Characters/Enemies/Prefab_Enemy.prefab";
    const string PlumeriaPrefabPath = "Assets/Prefabs/World Objects/Beach/Vegetation/Flowers/Plumeria/Prefab_Env_Flower_Plumeria.prefab";
    const string SeaHollyPrefabPath = "Assets/Prefabs/World Objects/Beach/Vegetation/Flowers/SeaHolly/Prefab_Plants_SeaHolly_Yellow.prefab";

    // Same order as the old BuffEffect.BuffType and DebuffEffect.DebuffType enums.
    readonly string[] oldBuffNames = { "Haste", "Might", "Alacrity", "Protection", "Swiftness" };
    readonly string[] oldDebuffNames = { "Slow", "Weakness", "Impede", "Vulnerability", "Exhaust" };

    struct EffectSpec
    {
        public string AssetName, Id, Description, IconPrefab, OldComponent;
        public StatusCategory Category;
        public StackingRule Stacking;
        public int MaxStacks;
        public float MaxDuration;
        public StatType Stat;
        public float ValuePerStack;
    }

    readonly Dictionary<string, StatusEffectDefinition> created = new Dictionary<string, StatusEffectDefinition>();
    readonly List<string> report = new List<string>();

    [UnityEngine.ContextMenu("Run Phase 2 Setup")] // the project has its own ContextMenu class
    void Run()
    {
        created.Clear();
        report.Clear();

        StatusEffectDatabase database = FindDatabase();
        if (database == null) return;

        EnsureFolder();
        foreach (EffectSpec spec in BuildSpecs()) created[spec.AssetName] = CreateOrUpdate(spec, database);

        ConvertOldSkillEffects("t:BuffEffect", "Buff", oldBuffNames);
        ConvertOldSkillEffects("t:DebuffEffect", "Debuff", oldDebuffNames);
        AssignWellFedToConsumables();
        WirePrefabs();

        AssetDatabase.SaveAssets();
        Debug.Log($"{name}: phase 2 setup finished.\n- " + string.Join("\n- ", report), this);
    }

    #region Definitions

    List<EffectSpec> BuildSpecs()
    {
        return new List<EffectSpec>
        {
            Buff("Haste", "haste", "Increases movement speed.", StatType.Speed, "Prefab_UI_Buff_Haste", "Buff_Haste"),
            Buff("Swiftness", "swiftness", "Increases attack speed.", StatType.Dexterity, "Prefab_UI_Buff_Swiftness", "Buff_Swiftness"),
            Buff("Alacrity", "alacrity", "Increases cooldown recharge.", StatType.Recharge, "Prefab_UI_Buff_Alacrity", "Buff_Alacrity"),
            Buff("Protection", "protection", "Increases armor.", StatType.Armor, "Prefab_UI_Buff_Protection", "Buff_Protection"),
            Debuff("Slow", "slow", "Decreases movement speed.", StatType.Speed, "Prefab_UI_Debuff_Slow"),
            Debuff("Weakness", "weakness", "Decreases power.", StatType.Power, "Prefab_UI_Debuff_Weakness"),
            Debuff("Impede", "impede", "Decreases cooldown recharge.", StatType.Recharge, "Prefab_UI_Debuff_Impede"),
            Debuff("Vulnerability", "vulnerability", "Decreases armor.", StatType.Armor, "Prefab_UI_Debuff_Vulnerability"),
            Debuff("Exhaust", "exhaust", "Decreases attack speed.", StatType.Dexterity, "Prefab_UI_Debuff_Exhaust"),
            new EffectSpec
            {
                AssetName = "Well Fed", Id = "well_fed", Description = "Increases power while the meal lasts.",
                IconPrefab = BuffIconFolder + "Prefab_UI_Buff_Might.prefab",
                Category = StatusCategory.Buff, Stacking = StackingRule.Refresh, MaxStacks = 1, MaxDuration = 1800f,
                Stat = StatType.Power, ValuePerStack = 0.1f
            },
        };
    }

    EffectSpec Buff(string assetName, string id, string description, StatType stat, string iconPrefab, string oldComponent)
    {
        return new EffectSpec
        {
            AssetName = assetName, Id = id, Description = description,
            IconPrefab = BuffIconFolder + iconPrefab + ".prefab", OldComponent = oldComponent,
            Category = StatusCategory.Buff, Stacking = StackingRule.Intensity, MaxStacks = 9, MaxDuration = 30f,
            Stat = stat, ValuePerStack = 0.1f
        };
    }

    EffectSpec Debuff(string assetName, string id, string description, StatType stat, string iconPrefab)
    {
        return new EffectSpec
        {
            AssetName = assetName, Id = id, Description = description,
            IconPrefab = DebuffIconFolder + iconPrefab + ".prefab",
            Category = StatusCategory.Debuff, Stacking = StackingRule.Intensity, MaxStacks = 9, MaxDuration = 30f,
            Stat = stat, ValuePerStack = -0.1f
        };
    }

    StatusEffectDefinition CreateOrUpdate(EffectSpec spec, StatusEffectDatabase database)
    {
        string path = $"{EffectFolder}/{spec.AssetName}.asset";
        StatusEffectDefinition definition = AssetDatabase.LoadAssetAtPath<StatusEffectDefinition>(path);
        bool isNew = definition == null;

        if (isNew)
        {
            definition = CreateInstance<StatusEffectDefinition>();
            AssetDatabase.CreateAsset(definition, path);
        }

        SerializedObject so = new SerializedObject(definition);
        so.FindProperty("id").stringValue = spec.Id;
        so.FindProperty("displayName").stringValue = spec.AssetName;
        so.FindProperty("description").stringValue = spec.Description;
        so.FindProperty("category").intValue = (int)spec.Category;
        so.FindProperty("stacking").intValue = (int)spec.Stacking;
        so.FindProperty("maxStacks").intValue = spec.MaxStacks;
        so.FindProperty("maxDuration").floatValue = spec.MaxDuration;
        so.FindProperty("icon").objectReferenceValue = FindOldIcon(spec.IconPrefab);
        so.FindProperty("visualPrefab").objectReferenceValue = FindOldParticle(spec.OldComponent);

        SerializedProperty modifiers = so.FindProperty("statModifiers");
        modifiers.arraySize = 1;
        SerializedProperty modifier = modifiers.GetArrayElementAtIndex(0);
        modifier.FindPropertyRelative("stat").intValue = (int)spec.Stat;
        modifier.FindPropertyRelative("mode").intValue = (int)StatusModifierMode.PercentOfBase;
        modifier.FindPropertyRelative("valuePerStack").floatValue = spec.ValuePerStack;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(definition);

        AddToDatabase(database, definition);
        report.Add($"{(isNew ? "Created" : "Updated")} {path}");
        return definition;
    }

    // Appends only: a definition's position in the list is its network ID.
    void AddToDatabase(StatusEffectDatabase database, StatusEffectDefinition definition)
    {
        SerializedObject so = new SerializedObject(database);
        SerializedProperty list = so.FindProperty("definitions");

        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == definition) return;
        }

        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = definition;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(database);
    }

    Sprite FindOldIcon(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            report.Add($"WARNING: no icon prefab at {prefabPath}; set the icon by hand.");
            return null;
        }

        foreach (Image image in prefab.GetComponentsInChildren<Image>(true))
        {
            if (image.name == "Icon") return image.sprite;
        }

        report.Add($"WARNING: {prefabPath} has no child named Icon; set the icon by hand.");
        return null;
    }

    // Buffs reuse the particle their old Buff_X component spawned. Debuffs never had one.
    GameObject FindOldParticle(string oldComponent)
    {
        if (string.IsNullOrEmpty(oldComponent)) return null;

        GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (player == null) return null;

        foreach (MonoBehaviour behaviour in player.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null || behaviour.GetType().Name != oldComponent) continue;
            SerializedProperty particle = new SerializedObject(behaviour).FindProperty("ParticlePrefab");
            return particle != null ? particle.objectReferenceValue as GameObject : null;
        }

        return null;
    }

    #endregion

    #region Skill effects and items

    // Swaps each old BuffEffect/DebuffEffect asset to ApplyStatusEffect in place, so every skill
    // that lists it keeps its reference and the asset keeps its name.
    void ConvertOldSkillEffects(string searchFilter, string enumField, string[] effectNames)
    {
        MonoScript newScript = FindScript(typeof(ApplyStatusEffect));
        if (newScript == null) return;

        foreach (string guid in AssetDatabase.FindAssets(searchFilter))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScriptableObject oldEffect = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (oldEffect == null || oldEffect is ApplyStatusEffect) continue;

            SerializedObject oldSo = new SerializedObject(oldEffect);
            int effectIndex = oldSo.FindProperty(enumField).intValue;
            int stacks = oldSo.FindProperty("Stacks").intValue;
            float duration = oldSo.FindProperty("Duration").floatValue;
            string effectName = effectIndex >= 0 && effectIndex < effectNames.Length ? effectNames[effectIndex] : "?";

            StatusEffectDefinition definition = FindDefinition(effectName);
            if (definition == null)
            {
                report.Add($"WARNING: skipped {path}: no definition for {effectName}.");
                continue;
            }

            // Save with the new script, then reimport so Unity loads it back as ApplyStatusEffect.
            oldSo.FindProperty("m_Script").objectReferenceValue = newScript;
            oldSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(oldSo.targetObject);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            ApplyStatusEffect converted = AssetDatabase.LoadAssetAtPath<ApplyStatusEffect>(path);
            if (converted == null)
            {
                report.Add($"WARNING: could not convert {path}; swap it by hand (see the phase 2 notes).");
                continue;
            }

            SerializedObject newSo = new SerializedObject(converted);
            newSo.FindProperty("definition").objectReferenceValue = definition;
            newSo.FindProperty("stacks").intValue = Mathf.Max(1, stacks);
            newSo.FindProperty("duration").floatValue = Mathf.Max(0.1f, duration);
            newSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(converted);
            report.Add($"Converted {path} to {effectName} x{stacks} for {duration}s");
        }
    }

    void AssignWellFedToConsumables()
    {
        StatusEffectDefinition wellFed = FindDefinition("Well Fed");

        foreach (string guid in AssetDatabase.FindAssets("t:Consumable"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Consumable consumable = AssetDatabase.LoadAssetAtPath<Consumable>(path);
            if (consumable == null || consumable.Action != Consumable.ConsumableAction.StatusEffect) continue;

            SerializedObject so = new SerializedObject(consumable);
            SerializedProperty effect = so.FindProperty("statusEffect");
            if (effect.objectReferenceValue != null) continue;

            effect.objectReferenceValue = wellFed;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(consumable);
            report.Add($"Set {path} to apply Well Fed");
        }
    }

    #endregion

    #region Prefabs

    void WirePrefabs()
    {
        EditPrefab(PlumeriaPrefabPath, root =>
        {
            foreach (HasteOnTrigger trigger in root.GetComponentsInChildren<HasteOnTrigger>(true))
                SetReference(trigger, "statusEffect", FindDefinition("Haste"));
        });

        EditPrefab(SeaHollyPrefabPath, root =>
        {
            foreach (SlowOnTrigger trigger in root.GetComponentsInChildren<SlowOnTrigger>(true))
                SetReference(trigger, "statusEffect", FindDefinition("Slow"));
        });

        EditPrefab(EnemyPrefabPath, root =>
        {
            Enemy enemy = root.GetComponent<Enemy>();
            if (enemy == null) return;
            SetReference(enemy, "mightReward", FindDefinition("Might"));
            SetReference(enemy, "swiftnessReward", FindDefinition("Swiftness"));
            SetReference(enemy, "alacrityReward", FindDefinition("Alacrity"));
            SetReference(enemy, "protectionReward", FindDefinition("Protection"));
        });

        EditPrefab(PlayerPrefabPath, root =>
        {
            Player player = root.GetComponent<Player>();
            if (player == null) return;
            SetReference(player, "statusEffects", root.GetComponent<StatusEffectController>());
            SetReference(player, "testStatusEffect", FindDefinition("Haste"));
        });
    }

    void EditPrefab(string path, System.Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            report.Add($"WARNING: no prefab at {path}; wire it by hand.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            report.Add($"Wired {path}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    void SetReference(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null || value == null)
        {
            report.Add($"WARNING: could not set {target.name}.{field}.");
            return;
        }

        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    #endregion

    #region Lookups

    StatusEffectDatabase FindDatabase()
    {
        string[] guids = AssetDatabase.FindAssets("t:StatusEffectDatabase");
        if (guids.Length != 1)
        {
            Debug.LogError($"{name}: expected exactly one Status Effect Database, found {guids.Length}. Nothing was changed.", this);
            return null;
        }

        return AssetDatabase.LoadAssetAtPath<StatusEffectDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    // Created this run, or an existing asset with that name (Might comes from phase 1).
    StatusEffectDefinition FindDefinition(string assetName)
    {
        if (created.TryGetValue(assetName, out StatusEffectDefinition definition)) return definition;

        foreach (string guid in AssetDatabase.FindAssets($"t:StatusEffectDefinition {assetName}"))
        {
            definition = AssetDatabase.LoadAssetAtPath<StatusEffectDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (definition != null && definition.name == assetName) return definition;
        }

        return null;
    }

    MonoScript FindScript(System.Type type)
    {
        foreach (string guid in AssetDatabase.FindAssets($"t:MonoScript {type.Name}"))
        {
            MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
            if (script != null && script.GetClass() == type) return script;
        }

        report.Add($"WARNING: could not find the {type.Name} script.");
        return null;
    }

    void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(EffectFolder))
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Status Effects");
    }

    #endregion
}

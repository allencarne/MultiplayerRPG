using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// One-time tool for status effects phase 4. Delete this file and its asset once it has run.
// It works through AssetDatabase and PrefabUtility, so Unity creates every GUID and .meta itself.
// Running it twice is safe: existing assets are updated instead of duplicated.
[CreateAssetMenu(menuName = "Scriptable Objects/Status Effects/Phase 4 Setup (one-time)")]
public class StatusEffectPhase4Setup : ScriptableObject
{
    const string EffectFolder = "Assets/ScriptableObjects/Status Effects";
    const string BuffIconFolder = "Assets/Prefabs/UI/HealthBar/Buffs/";
    const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    const string EnemyPrefabPath = "Assets/Prefabs/Characters/Enemies/Prefab_Enemy.prefab";
    const string NpcPrefabPath = "Assets/Prefabs/Characters/NPCs/NPC.prefab";
    const string ScalingDataPath = "Assets/ScriptableObjects/Character Data/SO_PlayerScalingData.asset";
    const string ConsumableFolder = "Assets/ScriptableObjects/Item/Consumable/";
    const float NewBaseEnduranceRegen = 5f; // old base 1 meant +5 every second

    struct EffectSpec
    {
        public string AssetName, Id, Description, IconPrefab, OldComponent;
        public StatusCategory Category;
        public StackingRule Stacking;
        public int MaxStacks;
        public float MaxDuration;
        public bool HasTick;
        public PeriodicResource Resource;
        public StatType ScalingStat;
    }

    readonly Dictionary<string, StatusEffectDefinition> created = new Dictionary<string, StatusEffectDefinition>();
    readonly List<string> report = new List<string>();

    [UnityEngine.ContextMenu("Run Phase 4 Setup")]
    void Run()
    {
        created.Clear();
        report.Clear();

        StatusEffectDatabase database = FindDatabase();
        if (database == null) return;

        foreach (EffectSpec spec in BuildSpecs()) created[spec.AssetName] = CreateOrUpdate(spec, database);

        AssignPotions();
        ConvertRegenerationEffects();
        UpdateScalingData();
        WirePrefabs();

        AssetDatabase.SaveAssets();
        Debug.Log($"{name}: phase 4 setup finished.\n- " + string.Join("\n- ", report), this);
    }

    #region Definitions

    List<EffectSpec> BuildSpecs()
    {
        return new List<EffectSpec>
        {
            Tick("Regeneration", "regeneration", "Restores health every second.", PeriodicResource.Health, StatType.HealthRegen, "Buff_Regeneration"),
            Tick("Replenishment", "replenishment", "Restores mana every second.", PeriodicResource.Mana, StatType.ManaRegen, "Buff_Replenishment"),
            Tick("Resurgence", "resurgence", "Restores endurance every second.", PeriodicResource.Endurance, StatType.EnduranceRegen, "Buff_Resurgence"),
            new EffectSpec
            {
                AssetName = "Resting", Id = "resting", Description = "Healing out of combat. Hidden: shown only by its Visual Prefab.",
                Category = StatusCategory.Hidden, Stacking = StackingRule.Refresh, MaxStacks = 1, MaxDuration = 1f
            },
        };
    }

    EffectSpec Tick(string assetName, string id, string description, PeriodicResource resource, StatType stat, string oldComponent)
    {
        return new EffectSpec
        {
            AssetName = assetName, Id = id, Description = description,
            IconPrefab = $"{BuffIconFolder}Prefab_UI_{oldComponent}.prefab", OldComponent = oldComponent,
            Category = StatusCategory.Buff, Stacking = StackingRule.Intensity, MaxStacks = 9, MaxDuration = 30f,
            HasTick = true, Resource = resource, ScalingStat = stat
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
        so.FindProperty("statModifiers").arraySize = 0;

        // Keep anything set by hand on a rerun (for example your own Resting particle).
        SerializedProperty icon = so.FindProperty("icon");
        if (icon.objectReferenceValue == null && spec.IconPrefab != null) icon.objectReferenceValue = FindOldIcon(spec.IconPrefab);
        SerializedProperty visual = so.FindProperty("visualPrefab");
        if (visual.objectReferenceValue == null) visual.objectReferenceValue = FindOldParticle(spec.OldComponent);

        SerializedProperty periodic = so.FindProperty("periodicEffects");
        periodic.arraySize = spec.HasTick ? 1 : 0;
        if (spec.HasTick)
        {
            SerializedProperty tick = periodic.GetArrayElementAtIndex(0);
            tick.FindPropertyRelative("resource").intValue = (int)spec.Resource;
            tick.FindPropertyRelative("flatPerStack").floatValue = 0f;
            tick.FindPropertyRelative("scalingStat").intValue = (int)spec.ScalingStat;
            tick.FindPropertyRelative("scalingPerStack").floatValue = 1f;
        }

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
        report.Add($"Added {definition.name} to the database at index {list.arraySize - 1}");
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

    // Reuses the particle the old Buff_X component spawned. Resting has none: add your own.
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

        report.Add($"WARNING: no {oldComponent} found on the player prefab; set the Visual Prefab by hand.");
        return null;
    }

    #endregion

    #region Items, skill effects and stats

    void AssignPotions()
    {
        SetPotion("SO_Item_Consumable_Potion_Health_Minor", "Regeneration");
        SetPotion("SO_Item_Consumable_Potion_Mana_Minor", "Replenishment");
        SetPotion("SO_Item_Consumable_Potion_Endurance_Minor", "Resurgence");
    }

    void SetPotion(string assetName, string effectName)
    {
        string path = $"{ConsumableFolder}{assetName}.asset";
        Consumable potion = AssetDatabase.LoadAssetAtPath<Consumable>(path);
        if (potion == null)
        {
            report.Add($"WARNING: no consumable at {path}; assign its Status Effect by hand.");
            return;
        }

        SetReference(potion, "statusEffect", FindDefinition(effectName));
        EditorUtility.SetDirty(potion);
        report.Add($"Set {assetName} to apply {effectName}");
    }

    // Swaps each RegenerationEffect asset (Second Wind) to ApplyStatusEffect in place, so the
    // passive that lists it keeps its reference.
    void ConvertRegenerationEffects()
    {
        MonoScript newScript = FindScript(typeof(ApplyStatusEffect));
        StatusEffectDefinition regeneration = FindDefinition("Regeneration");
        if (newScript == null || regeneration == null) return;

        foreach (string guid in AssetDatabase.FindAssets("t:RegenerationEffect"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScriptableObject oldEffect = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (oldEffect == null || oldEffect is ApplyStatusEffect) continue;

            SerializedObject oldSo = new SerializedObject(oldEffect);
            int stacks = oldSo.FindProperty("Stacks").intValue;
            float duration = oldSo.FindProperty("Duration").floatValue;

            oldSo.FindProperty("m_Script").objectReferenceValue = newScript;
            oldSo.ApplyModifiedPropertiesWithoutUndo();

            ApplyStatusEffect converted = AssetDatabase.LoadAssetAtPath<ApplyStatusEffect>(path);
            if (converted == null)
            {
                report.Add($"WARNING: could not convert {path}; swap its script by hand.");
                continue;
            }

            SerializedObject newSo = new SerializedObject(converted);
            newSo.FindProperty("definition").objectReferenceValue = regeneration;
            newSo.FindProperty("stacks").intValue = Mathf.Max(1, stacks);
            newSo.FindProperty("duration").floatValue = Mathf.Max(0.1f, duration);
            newSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(converted);
            report.Add($"Converted {path} to Regeneration x{stacks} for {duration}s");
        }
    }

    // Endurance Regen is now endurance per second. Only changes the old default, never a custom value.
    void UpdateScalingData()
    {
        Object scaling = AssetDatabase.LoadAssetAtPath<Object>(ScalingDataPath);
        if (scaling == null)
        {
            report.Add($"WARNING: no scaling data at {ScalingDataPath}; set Base Endurance Regen to {NewBaseEnduranceRegen} by hand.");
            return;
        }

        SerializedObject so = new SerializedObject(scaling);
        SerializedProperty regen = so.FindProperty("BaseEnduranceRegen");
        if (regen == null || !Mathf.Approximately(regen.floatValue, 1f))
        {
            report.Add($"Left Base Endurance Regen at {(regen != null ? regen.floatValue.ToString() : "?")}; check it by hand.");
            return;
        }

        regen.floatValue = NewBaseEnduranceRegen;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(scaling);
        report.Add($"Set Base Endurance Regen from 1 to {NewBaseEnduranceRegen}");
    }

    #endregion

    #region Prefabs

    void WirePrefabs()
    {
        StatusEffectDefinition resting = FindDefinition("Resting");

        EditPrefab(PlayerPrefabPath, root =>
        {
            AddNaturalRegeneration(root, resting);
            Player player = root.GetComponent<Player>();
            if (player != null) SetReference(player, "testStatusEffect", FindDefinition("Regeneration"));
        });

        EditPrefab(EnemyPrefabPath, root => AddNaturalRegeneration(root, resting));
        EditPrefab(NpcPrefabPath, root => AddNaturalRegeneration(root, resting));
    }

    void AddNaturalRegeneration(GameObject root, StatusEffectDefinition resting)
    {
        NaturalRegeneration regen = root.GetComponent<NaturalRegeneration>();
        if (regen == null) regen = root.AddComponent<NaturalRegeneration>();

        SetReference(regen, "stats", root.GetComponentInChildren<CharacterStats>(true));
        SetReference(regen, "combat", root.GetComponentInChildren<CharacterCombat>(true));
        SetReference(regen, "statusEffects", root.GetComponentInChildren<StatusEffectController>(true));
        SetReference(regen, "restingEffect", resting);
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

    StatusEffectDefinition FindDefinition(string assetName)
    {
        if (created.TryGetValue(assetName, out StatusEffectDefinition definition)) return definition;

        report.Add($"WARNING: no definition named {assetName}.");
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

    #endregion
}

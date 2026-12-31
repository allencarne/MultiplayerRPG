using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time. Creates the starting settings as assets: a category per tab, and placeholder settings an
/// MMORPG will likely want. None are hooked up to the game yet; each just saves its value. Assets that
/// already exist are kept, so this never overwrites edits.
/// </summary>
public class SettingsAssetFactory
{
    private const string RootFolder = "Assets/ScriptableObjects/UI/Settings";

    private readonly SerializedFieldWriter writer;
    private readonly StringBuilder report;
    private int createdCount;
    private string categoryFolder;
    private string categoryPrefix;

    public SettingsAssetFactory(SerializedFieldWriter writer, StringBuilder report)
    {
        this.writer = writer;
        this.report = report;
    }

    public SettingsCategory[] Build()
    {
        EnsureFolder("Assets/ScriptableObjects", "UI");
        EnsureFolder("Assets/ScriptableObjects/UI", "Settings");
        SettingsCategory[] categories =
        {
            BuildGameplay(),
            BuildInterface(),
            BuildGraphics(),
            BuildAudio(),
            BuildControls(),
            BuildSocial(),
        };
        report.AppendLine($"Settings assets in {RootFolder}: created {createdCount}, kept the rest.");
        return categories;
    }

    private SettingsCategory BuildGameplay()
    {
        Begin("Gameplay");
        return Category("Gameplay", new (string, SettingDefinition[])[]
        {
            ("Combat", new[]
            {
                Toggle("DamageNumbers", "Damage numbers", "Show the numbers that pop up when you deal or take damage.", true),
                Slider("ScreenShake", "Screen shake", "How much the camera shakes on big hits.", 0f, 1f, 0.1f, 1f, "{0:0%}"),
                Toggle("AutoTarget", "Auto-target nearest enemy", "Abilities aim at the nearest enemy when you don't pick one.", false),
            }),
            ("Loot", new[]
            {
                Toggle("AutoLoot", "Auto-loot", "Pick up nearby loot without pressing Pickup.", false),
                Toggle("LootLog", "Loot log", "List what you pick up at the side of the screen.", true),
            }),
        });
    }

    private SettingsCategory BuildInterface()
    {
        Begin("Interface");
        return Category("Interface", new (string, SettingDefinition[])[]
        {
            ("Layout", new[]
            {
                Slider("UIScale", "UI scale", "How big windows and the HUD are. Replaces each window's old + and - buttons.", 0.8f, 1.6f, 0.1f, 1f, "{0:0.0}x"),
                Choice("Theme", "Theme", "The look of every window.", new[] { "Default" }, 0),
                Choice("ChatTextSize", "Chat text size", "How big chat messages are.", new[] { "Small", "Medium", "Large" }, 1),
            }),
            ("Nameplates", new[]
            {
                Toggle("PlayerNames", "Player names", "Show names above other players.", true),
                Toggle("NpcNames", "NPC names", "Show names above characters you can talk to.", true),
                Toggle("EnemyHealthBars", "Enemy health bars", "Show health bars above enemies.", true),
            }),
            ("Minimap", new[]
            {
                Toggle("MinimapRotates", "Rotate with player", "Turn the minimap so the way you face is always up.", false),
                Toggle("MinimapQuestMarkers", "Quest markers", "Show quest givers and objectives on the minimap.", true),
            }),
        });
    }

    private SettingsCategory BuildGraphics()
    {
        Begin("Graphics");
        return Category("Graphics", new (string, SettingDefinition[])[]
        {
            ("Display", new[]
            {
                Choice("DisplayMode", "Display mode", "Play in a window, a borderless window, or full screen.", new[] { "Windowed", "Borderless", "Fullscreen" }, 1),
                Choice("Resolution", "Resolution", "The size the game draws at.", new[] { "1280x720", "1600x900", "1920x1080", "2560x1440" }, 2),
                Choice("FrameLimit", "Frame limit", "The most frames drawn each second. Lower saves power.", new[] { "30", "60", "120", "144", "Unlimited" }, 1),
                Toggle("VSync", "VSync", "Match the screen's refresh rate, which stops tearing.", true),
            }),
            ("Quality", new[]
            {
                Choice("QualityPreset", "Quality", "Overall detail. Lower runs faster on older machines.", new[] { "Low", "Medium", "High" }, 2),
                Slider("ParticleDensity", "Particle density", "How many particles spells and effects show.", 0.25f, 1f, 0.25f, 1f, "{0:0%}"),
                Toggle("WeatherEffects", "Weather effects", "Show rain, snow and other weather.", true),
            }),
        });
    }

    private SettingsCategory BuildAudio()
    {
        Begin("Audio");
        return Category("Audio", new (string, SettingDefinition[])[]
        {
            ("Volume", new[]
            {
                Slider("MasterVolume", "Master", "The volume of everything.", 0f, 1f, 0.05f, 1f, "{0:0%}"),
                Slider("MusicVolume", "Music", "The volume of the music.", 0f, 1f, 0.05f, 0.8f, "{0:0%}"),
                Slider("EffectsVolume", "Effects", "The volume of combat, spells and footsteps.", 0f, 1f, 0.05f, 0.8f, "{0:0%}"),
                Slider("AmbienceVolume", "Ambience", "The volume of wind, water and the world around you.", 0f, 1f, 0.05f, 0.8f, "{0:0%}"),
                Slider("InterfaceVolume", "Interface", "The volume of clicks and window sounds.", 0f, 1f, 0.05f, 0.8f, "{0:0%}"),
            }),
            ("Options", new[]
            {
                Toggle("MuteInBackground", "Mute in background", "Go quiet while the game isn't the window in front.", true),
            }),
        });
    }

    private SettingsCategory BuildControls()
    {
        Begin("Controls");
        return Category("Controls", new (string, SettingDefinition[])[]
        {
            ("Mouse", new[]
            {
                Slider("MouseSensitivity", "Sensitivity", "How fast aiming follows the mouse.", 0.5f, 2f, 0.1f, 1f, "{0:0.0}x"),
            }),
            ("Controller", new[]
            {
                Toggle("Vibration", "Vibration", "Let the controller rumble on hits.", true),
                Slider("StickDeadZone", "Stick dead zone", "How far a stick moves before it counts.", 0.05f, 0.4f, 0.05f, 0.15f, "{0:0%}"),
            }),
            ("Key bindings", new[]
            {
                Binding("BindMove", "Move", "W A S D"),
                Binding("BindBasic", "Basic ability", "Left Click"),
                Binding("BindOffensive", "Offensive ability", "Right Click"),
                Binding("BindMobility", "Mobility ability", "Q"),
                Binding("BindDefensive", "Defensive ability", "E"),
                Binding("BindUtility", "Utility ability", "R"),
                Binding("BindUltimate", "Ultimate ability", "F"),
                Binding("BindRoll", "Roll", "Space"),
                Binding("BindInteract", "Interact", "F"),
                Binding("BindPickup", "Pick up", "Z"),
                Binding("BindInventory", "Inventory", "I"),
                Binding("BindMap", "Map", "M"),
                Binding("BindJournal", "Journal", "J"),
            }),
        });
    }

    private SettingsCategory BuildSocial()
    {
        string[] who = { "Everyone", "Friends", "No one" };
        Begin("Social");
        return Category("Social", new (string, SettingDefinition[])[]
        {
            ("Requests", new[]
            {
                Choice("PartyInvites", "Party invites", "Who can invite you to a party.", who, 0),
                Choice("TradeRequests", "Trade requests", "Who can ask to trade with you.", who, 0),
                Choice("Whispers", "Whispers", "Who can send you private messages.", who, 0),
            }),
            ("Chat", new[]
            {
                Toggle("ProfanityFilter", "Profanity filter", "Hide rude words in chat.", true),
                Toggle("ChatTimestamps", "Timestamps", "Show the time next to each chat message.", false),
            }),
        });
    }

    private void Begin(string category)
    {
        EnsureFolder(RootFolder, category);
        categoryFolder = $"{RootFolder}/{category}";
        categoryPrefix = category;
    }

    private SettingsCategory Category(string displayName, (string title, SettingDefinition[] settings)[] sections)
    {
        string path = $"{RootFolder}/Category_{displayName}.asset";
        SettingsCategory category = AssetDatabase.LoadAssetAtPath<SettingsCategory>(path);
        if (category != null) return category;

        category = ScriptableObject.CreateInstance<SettingsCategory>();
        AssetDatabase.CreateAsset(category, path);
        SerializedObject fields = new SerializedObject(category);
        writer.SetString(fields, "displayName", displayName);
        SerializedProperty list = fields.FindProperty("sections");
        list.arraySize = sections.Length;
        for (int i = 0; i < sections.Length; i++)
        {
            SerializedProperty section = list.GetArrayElementAtIndex(i);
            section.FindPropertyRelative("title").stringValue = sections[i].title;
            SerializedProperty settings = section.FindPropertyRelative("settings");
            settings.arraySize = sections[i].settings.Length;
            for (int j = 0; j < sections[i].settings.Length; j++) settings.GetArrayElementAtIndex(j).objectReferenceValue = sections[i].settings[j];
        }
        fields.ApplyModifiedPropertiesWithoutUndo();
        createdCount++;
        return category;
    }

    private SettingDefinition Slider(string key, string label, string description, float min, float max, float step, float defaultValue, string format)
    {
        return Setting(key, label, description, SettingKind.Slider, fields =>
        {
            writer.SetFloat(fields, "minValue", min);
            writer.SetFloat(fields, "maxValue", max);
            writer.SetFloat(fields, "step", step);
            writer.SetFloat(fields, "defaultValue", defaultValue);
            writer.SetString(fields, "valueFormat", format);
        });
    }

    private SettingDefinition Toggle(string key, string label, string description, bool defaultOn)
    {
        return Setting(key, label, description, SettingKind.Toggle, fields => writer.SetBool(fields, "defaultOn", defaultOn));
    }

    private SettingDefinition Choice(string key, string label, string description, string[] options, int defaultChoice)
    {
        return Setting(key, label, description, SettingKind.Choice, fields =>
        {
            SerializedProperty list = fields.FindProperty("options");
            list.arraySize = options.Length;
            for (int i = 0; i < options.Length; i++) list.GetArrayElementAtIndex(i).stringValue = options[i];
            writer.SetInt(fields, "defaultChoice", defaultChoice);
        });
    }

    private SettingDefinition Binding(string key, string label, string keyText)
    {
        string description = $"The key for {label.ToLowerInvariant()}. Changing key bindings comes in a later update.";
        return Setting(key, label, description, SettingKind.KeyBinding, fields => writer.SetString(fields, "bindingText", keyText));
    }

    private SettingDefinition Setting(string key, string label, string description, SettingKind kind, System.Action<SerializedObject> fill)
    {
        string path = $"{categoryFolder}/Setting_{categoryPrefix}_{key}.asset";
        SettingDefinition setting = AssetDatabase.LoadAssetAtPath<SettingDefinition>(path);
        if (setting != null) return setting;

        setting = ScriptableObject.CreateInstance<SettingDefinition>();
        AssetDatabase.CreateAsset(setting, path);
        SerializedObject fields = new SerializedObject(setting);
        writer.SetString(fields, "key", $"{categoryPrefix}.{key}");
        writer.SetString(fields, "label", label);
        writer.SetString(fields, "description", description);
        writer.SetEnum(fields, "kind", (int)kind);
        fill(fields);
        fields.ApplyModifiedPropertiesWithoutUndo();
        createdCount++;
        return setting;
    }

    private void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
    }
}

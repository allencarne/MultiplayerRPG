using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time tool: points the older panels' UIAppear and UIStaggerChildren components at the shared
/// UIMotionProfile, picking each one's role from its shape. Preview reports what would change;
/// Apply saves it. Only components still set to Custom are touched. Commit first; delete this
/// folder once the panels are checked.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Motion Role Assigner (one-time)")]
public class UIMotionRoleAssigner : ScriptableObject
{
    private const float SameFeelTolerance = 0.02f;

    [SerializeField] private string searchFolder = "Assets/Prefabs";
    [SerializeField, TextArea(5, 30)] private string lastReport;

    private readonly UIMotionRoleMatcher matcher = new UIMotionRoleMatcher();
    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();
    private UIMotionProfile profile;
    private StringBuilder report;
    private int matchedCount;
    private int unmatchedCount;

    public void Preview() => Run(false);
    public void Apply() => Run(true);

    private void Run(bool isApplying)
    {
        report = new StringBuilder();
        matchedCount = 0;
        unmatchedCount = 0;
        profile = new UIMotionProfileAsset().LoadOrCreate();
        if (profile == null)
        {
            Finish("FAILED: no UIMotionProfile could be loaded or created.");
            return;
        }

        report.AppendLine(isApplying ? "APPLIED" : "PREVIEW (nothing saved)");
        foreach (string path in FindAnimatedPrefabs()) ProcessPrefab(path, isApplying);
        if (isApplying) AssetDatabase.SaveAssets();
        report.Insert(0, $"{matchedCount} given a role, {unmatchedCount} left as Custom.\n");
        Finish(null);
    }

    private List<string> FindAnimatedPrefabs()
    {
        string appearScript = FindScriptPath(typeof(UIAppear));
        string staggerScript = FindScriptPath(typeof(UIStaggerChildren));
        List<string> paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { searchFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string[] dependencies = AssetDatabase.GetDependencies(path, false);
            if (System.Array.IndexOf(dependencies, appearScript) >= 0 || System.Array.IndexOf(dependencies, staggerScript) >= 0) paths.Add(path);
        }
        return paths;
    }

    private string FindScriptPath(System.Type type)
    {
        foreach (string guid in AssetDatabase.FindAssets($"{type.Name} t:MonoScript"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            if (script != null && script.GetClass() == type) return path;
        }
        Debug.LogError($"{name}: couldn't find the script for {type.Name}.", this);
        return null;
    }

    private void ProcessPrefab(string path, bool isApplying)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            report.AppendLine().AppendLine(System.IO.Path.GetFileNameWithoutExtension(path));
            int changes = 0;
            foreach (UIAppear appear in root.GetComponentsInChildren<UIAppear>(true))
                if (IsOwnedHere(appear, root) && ProcessAppear(appear, root)) changes++;
            foreach (UIStaggerChildren stagger in root.GetComponentsInChildren<UIStaggerChildren>(true))
                if (IsOwnedHere(stagger, root) && ProcessStagger(stagger, root)) changes++;
            if (isApplying && changes > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // A component that comes from a nested prefab or a variant's base is handled in its own prefab.
    // A nested copy that overrides the shape keeps the base's role, so it's flagged for a look.
    private bool IsOwnedHere(Component component, GameObject root)
    {
        Component source = PrefabUtility.GetCorrespondingObjectFromSource(component);
        if (source == null) return true;
        if (HasShapeOverride(component, source)) report.AppendLine($"  CHECK {GetPath(component, root)}: overrides its prefab's motion here; it will follow the role its own prefab gets.");
        return false;
    }

    private bool HasShapeOverride(Component component, Component source)
    {
        if (!(component is UIAppear)) return false;
        SerializedObject here = new SerializedObject(component);
        SerializedObject original = new SerializedObject(source);
        return here.FindProperty("fromOffset").vector2Value != original.FindProperty("fromOffset").vector2Value
            || !Mathf.Approximately(here.FindProperty("fromScale").floatValue, original.FindProperty("fromScale").floatValue);
    }

    private bool ProcessAppear(UIAppear appear, GameObject root)
    {
        SerializedObject fields = new SerializedObject(appear);
        if (fields.FindProperty("role").enumValueIndex != (int)UIEntranceRole.Custom) return false;

        Vector2 offset = fields.FindProperty("fromOffset").vector2Value;
        float scale = fields.FindProperty("fromScale").floatValue;
        float duration = fields.FindProperty("duration").floatValue;
        float hideDuration = fields.FindProperty("hideDuration").floatValue;
        bool fades = fields.FindProperty("fromAlpha").floatValue < 0.99f && appear.TryGetComponent(out CanvasGroup _);
        string where = GetPath(appear, root);
        if (!matcher.TryMatchEntrance(offset, scale, fades, out UIEntranceRole role, out UISlideFrom slideFrom))
        {
            unmatchedCount++;
            report.AppendLine($"  KEPT {where}: UIAppear (slide {offset}, scale {scale:0.##}) fits no role.");
            return false;
        }

        UIMotionProfile.Entrance entrance = profile.GetEntrance(role);
        string side = slideFrom == UISlideFrom.None ? "" : $" from {slideFrom}";
        string changes = DescribeEntranceChanges(entrance, offset.magnitude, scale, duration, hideDuration, fades);
        report.AppendLine($"  {where}: {role}{side} {changes}");
        writer.SetObject(fields, "profile", profile);
        writer.SetEnum(fields, "role", (int)role);
        writer.SetEnum(fields, "slideFrom", (int)slideFrom);
        fields.ApplyModifiedPropertiesWithoutUndo();
        matchedCount++;
        return true;
    }

    private bool ProcessStagger(UIStaggerChildren stagger, GameObject root)
    {
        SerializedObject fields = new SerializedObject(stagger);
        if (fields.FindProperty("role").enumValueIndex != (int)UICascadeRole.Custom) return false;

        float startDelay = fields.FindProperty("startDelay").floatValue;
        float interval = fields.FindProperty("interval").floatValue;
        float duration = fields.FindProperty("duration").floatValue;
        UICascadeRole role = matcher.MatchCascade(interval);
        UIMotionProfile.Cascade cascade = profile.GetCascade(role);
        StringBuilder changes = new StringBuilder();
        AddChange(changes, "start", startDelay, cascade.StartDelay, "s");
        AddChange(changes, "interval", interval, cascade.Interval, "s");
        AddChange(changes, "duration", duration, cascade.Duration, "s");
        AddChange(changes, "from scale", fields.FindProperty("fromScale").floatValue, cascade.FromScale, "");
        report.AppendLine($"  {GetPath(stagger, root)}: cascade {role} {Summarize(changes)}");

        writer.SetObject(fields, "profile", profile);
        writer.SetEnum(fields, "role", (int)role);
        fields.ApplyModifiedPropertiesWithoutUndo();
        matchedCount++;
        return true;
    }

    private string DescribeEntranceChanges(UIMotionProfile.Entrance entrance, float slide, float scale, float duration, float hideDuration, bool fades)
    {
        StringBuilder changes = new StringBuilder();
        AddChange(changes, "duration", duration, entrance.Duration, "s");
        AddChange(changes, "exit", hideDuration, entrance.HideDuration, "s");
        if (slide > 0f) AddChange(changes, "slide", slide, entrance.SlideDistance, "px");
        AddChange(changes, "from scale", scale, entrance.FromScale, "");
        if (fades && !entrance.Fades) changes.Append(", no longer fades");
        if (entrance.SiblingStagger > 0f) changes.Append($", cascades with siblings ({entrance.SiblingStagger:0.###}s each)");
        return Summarize(changes);
    }

    private void AddChange(StringBuilder changes, string label, float before, float after, string unit)
    {
        if (Mathf.Abs(before - after) <= SameFeelTolerance) return;
        changes.Append($", {label} {before:0.###}{unit} -> {after:0.###}{unit}");
    }

    private string Summarize(StringBuilder changes) => changes.Length == 0 ? "(same feel)" : $"({changes.ToString(2, changes.Length - 2)})";

    private string GetPath(Component component, GameObject root)
    {
        string path = component.name;
        for (Transform parent = component.transform.parent; parent != null && parent != root.transform; parent = parent.parent)
            path = parent.name + "/" + path;
        return path;
    }

    private void Finish(string error)
    {
        lastReport = error ?? report.ToString();
        EditorUtility.SetDirty(this);
        if (error != null) Debug.LogError($"{name}: {error}", this);
        else Debug.Log($"{name}: {matchedCount} given a role, {unmatchedCount} left as Custom. The full report is on the asset.", this);
    }
}

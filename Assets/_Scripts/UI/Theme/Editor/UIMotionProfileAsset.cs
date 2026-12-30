using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only. Finds the project's one UIMotionProfile, beside the theme settings, creating it with
/// the default timings the first time a builder needs it.
/// </summary>
public class UIMotionProfileAsset
{
    public const string Path = UIKitThemeAssetFactory.ThemesFolder + "/SO_UIMotionProfile.asset";

    public UIMotionProfile LoadOrCreate()
    {
        UIMotionProfile profile = AssetDatabase.LoadAssetAtPath<UIMotionProfile>(Path);
        if (profile != null) return profile;
        if (!AssetDatabase.IsValidFolder(UIKitThemeAssetFactory.ThemesFolder))
        {
            Debug.LogError($"UIMotionProfileAsset: {UIKitThemeAssetFactory.ThemesFolder} is missing; build the UI kit first.");
            return null;
        }
        profile = ScriptableObject.CreateInstance<UIMotionProfile>();
        AssetDatabase.CreateAsset(profile, Path);
        AssetDatabase.SaveAssets();
        return profile;
    }
}

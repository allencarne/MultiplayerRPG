using UnityEngine;

/// <summary>
/// Loads the saved UI theme when a scene starts.
/// Needed because domain reload is off: the settings asset keeps last session's theme otherwise.
/// </summary>
[DefaultExecutionOrder(-100)]
public class UIThemeLoader : MonoBehaviour
{
    [SerializeField] private UIThemeSettings themeSettings;

    private void Awake()
    {
        if (themeSettings == null)
        {
            Debug.LogError($"{name}: UIThemeLoader has no UIThemeSettings assigned.", this);
            return;
        }
        themeSettings.LoadSavedTheme();
    }
}

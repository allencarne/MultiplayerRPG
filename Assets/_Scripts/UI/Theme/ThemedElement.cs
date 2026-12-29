using UnityEngine;

/// <summary>
/// Base for UI components that restyle themselves when the UI theme changes.
/// Themes apply in Play Mode only, so prefabs keep their own values in the Editor.
/// </summary>
public abstract class ThemedElement : MonoBehaviour
{
    [SerializeField] private UIThemeSettings themeSettings;

    protected virtual void OnEnable()
    {
        if (themeSettings == null)
        {
            Debug.LogWarning($"{name}: {GetType().Name} has no UIThemeSettings assigned.", this);
            return;
        }
        themeSettings.ThemeChanged += HandleThemeChanged;
        HandleThemeChanged(themeSettings.CurrentTheme);
    }

    protected virtual void OnDisable()
    {
        if (themeSettings != null) themeSettings.ThemeChanged -= HandleThemeChanged;
    }

    private void HandleThemeChanged(UITheme theme)
    {
        if (theme != null) ApplyTheme(theme);
    }

    protected abstract void ApplyTheme(UITheme theme);
}

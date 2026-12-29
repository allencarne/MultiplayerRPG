using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds the player's current UI theme and announces changes.
/// It is an asset (not a scene object) so network-spawned prefabs like the player HUD can reference it.
/// The choice is a local client preference, saved in PlayerPrefs. Nothing here is networked.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/UI Theme Settings")]
public class UIThemeSettings : ScriptableObject
{
    private const string SaveKey = "UITheme";

    [SerializeField] private UITheme defaultTheme;
    [SerializeField] private UITheme[] themes;

    // NonSerialized so play-mode choices never get written into the asset.
    [NonSerialized] private UITheme currentTheme;

    public event Action<UITheme> ThemeChanged;

    public UITheme CurrentTheme => currentTheme != null ? currentTheme : defaultTheme;
    public UITheme DefaultTheme => defaultTheme;
    public IReadOnlyList<UITheme> Themes => themes;

    public void SetTheme(UITheme theme)
    {
        if (theme == null)
        {
            Debug.LogWarning($"{name}: SetTheme was called with a null theme.", this);
            return;
        }
        currentTheme = theme;
        PlayerPrefs.SetString(SaveKey, theme.ThemeId);
        ThemeChanged?.Invoke(theme);
    }

    public void LoadSavedTheme()
    {
        if (defaultTheme == null)
        {
            Debug.LogError($"{name}: No default theme assigned.", this);
            return;
        }
        string savedId = PlayerPrefs.GetString(SaveKey, defaultTheme.ThemeId);
        UITheme saved = FindTheme(savedId);
        currentTheme = saved != null ? saved : defaultTheme;
        ThemeChanged?.Invoke(currentTheme);
    }

    private UITheme FindTheme(string themeId)
    {
        if (themes == null) return null;
        foreach (UITheme theme in themes)
        {
            if (theme != null && theme.ThemeId == themeId) return theme;
        }
        return null;
    }

    // Testing aid: in Play Mode, right-click this asset's Inspector header and pick "Next Theme".
    // Fully qualified: the project has its own ContextMenu class (inventory right-click menu).
    [UnityEngine.ContextMenu("Next Theme")]
    private void SelectNextTheme()
    {
        if (themes == null || themes.Length == 0) return;
        int index = Array.IndexOf(themes, CurrentTheme);
        SetTheme(themes[(index + 1) % themes.Length]);
    }
}

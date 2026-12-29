using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Options-menu dropdown that lists the themes and switches between them.</summary>
public class ThemeDropdown : MonoBehaviour
{
    [SerializeField] private UIThemeSettings themeSettings;
    [SerializeField] private TMP_Dropdown dropdown;

    private readonly List<string> optionNames = new List<string>();

    private void OnEnable()
    {
        if (themeSettings == null || dropdown == null)
        {
            Debug.LogWarning($"{name}: ThemeDropdown is missing a reference.", this);
            return;
        }
        PopulateOptions();
        dropdown.onValueChanged.AddListener(SelectTheme);
    }

    private void OnDisable()
    {
        if (dropdown != null) dropdown.onValueChanged.RemoveListener(SelectTheme);
    }

    private void PopulateOptions()
    {
        optionNames.Clear();
        int currentIndex = 0;
        for (int i = 0; i < themeSettings.Themes.Count; i++)
        {
            optionNames.Add(themeSettings.Themes[i].DisplayName);
            if (themeSettings.Themes[i] == themeSettings.CurrentTheme) currentIndex = i;
        }
        dropdown.ClearOptions();
        dropdown.AddOptions(optionNames);
        dropdown.SetValueWithoutNotify(currentIndex);
    }

    private void SelectTheme(int index) => themeSettings.SetTheme(themeSettings.Themes[index]);
}

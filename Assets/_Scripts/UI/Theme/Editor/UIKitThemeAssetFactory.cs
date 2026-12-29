using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Creates the Default and Test UITheme assets and the UIThemeSettings asset, if missing.</summary>
public class UIKitThemeAssetFactory
{
    public const string ThemesFolder = "Assets/ScriptableObjects/UI/Themes";
    public const string SettingsPath = ThemesFolder + "/SO_UIThemeSettings.asset";
    private const string DefaultThemePath = ThemesFolder + "/SO_UITheme_Default.asset";
    private const string TestThemePath = ThemesFolder + "/SO_UITheme_Test.asset";

    // Text sizes in 640x360 units. Change them to multiples of your font's pixel grid.
    private const float SmallSize = 6f;
    private const float BodySize = 8f;
    private const float HeaderSize = 12f;
    private const float TitleSize = 16f;
    private const float NumberSize = 8f;

    private readonly UIKitBuilder content;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public UIKitThemeAssetFactory(UIKitBuilder content, SerializedFieldWriter writer, List<string> report)
    {
        this.content = content;
        this.writer = writer;
        this.report = report;
    }

    public UIThemeSettings Build(out UITheme defaultTheme)
    {
        CreateFolderPath(ThemesFolder);
        defaultTheme = LoadOrCreate<UITheme>(DefaultThemePath, ConfigureDefaultTheme);
        UITheme testTheme = LoadOrCreate<UITheme>(TestThemePath, ConfigureTestTheme);
        UITheme defaultForSettings = defaultTheme;
        return LoadOrCreate<UIThemeSettings>(SettingsPath,
            serialized => ConfigureSettings(serialized, defaultForSettings, testTheme));
    }

    private T LoadOrCreate<T>(string path, Action<SerializedObject> configure) where T : ScriptableObject
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            report.Add("Kept existing " + path);
            return existing;
        }

        T asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        SerializedObject serialized = new SerializedObject(asset);
        configure(serialized);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        report.Add("Created " + path);
        return asset;
    }

    private void ConfigureDefaultTheme(SerializedObject theme)
    {
        writer.SetString(theme, "themeId", "default");
        writer.SetString(theme, "displayName", "Default");
        ConfigureTextStyles(theme);

        writer.SetColor(theme, "primaryText", Color.white);
        writer.SetColor(theme, "secondaryText", new Color(0.86f, 0.8f, 0.7f));
        writer.SetColor(theme, "accentText", new Color(1f, 0.93f, 0.74f));
        writer.SetColor(theme, "warningText", new Color(0.9f, 0.3f, 0.3f));
        writer.SetColor(theme, "disabledText", new Color(0.5f, 0.5f, 0.5f));

        ConfigureImage(theme, "panel", content.PanelSprite, new Color(0.82f, 0.82f, 0.82f));
        ConfigureImage(theme, "panelInset", content.PanelInsetSprite, new Color(0.6f, 0.6f, 0.6f));
        ConfigureImage(theme, "slot", content.SlotSprite, Color.white);
        ConfigureImage(theme, "headerBar", content.HeaderBarSprite, new Color(0.65f, 0.65f, 0.65f));
        ConfigureImage(theme, "divider", content.DividerSprite, new Color(1f, 1f, 1f, 0.18f));

        writer.SetObject(theme, "buttonSprite", content.ButtonSprite);
        writer.SetColorBlock(theme, "buttonColors", ColorBlock.defaultColorBlock);
    }

    // Deliberately loud colors, only for checking that switching themes works.
    private void ConfigureTestTheme(SerializedObject theme)
    {
        writer.SetString(theme, "themeId", "test");
        writer.SetString(theme, "displayName", "Test");
        ConfigureTextStyles(theme);

        writer.SetColor(theme, "primaryText", new Color(0.75f, 0.95f, 1f));
        writer.SetColor(theme, "secondaryText", new Color(0.5f, 0.7f, 0.85f));
        writer.SetColor(theme, "accentText", new Color(1f, 0.5f, 0.9f));
        writer.SetColor(theme, "warningText", new Color(1f, 0.6f, 0.2f));
        writer.SetColor(theme, "disabledText", new Color(0.4f, 0.45f, 0.5f));

        ConfigureImage(theme, "panel", content.PanelSprite, new Color(0.45f, 0.6f, 1f));
        ConfigureImage(theme, "panelInset", content.PanelInsetSprite, new Color(0.3f, 0.4f, 0.8f));
        ConfigureImage(theme, "slot", content.SlotSprite, new Color(0.6f, 0.8f, 1f));
        ConfigureImage(theme, "headerBar", content.HeaderBarSprite, new Color(0.3f, 0.4f, 0.9f));
        ConfigureImage(theme, "divider", content.DividerSprite, new Color(0.6f, 0.8f, 1f, 0.4f));

        writer.SetObject(theme, "buttonSprite", content.ButtonSprite);
        writer.SetColorBlock(theme, "buttonColors", CreateTestButtonColors());
    }

    private void ConfigureTextStyles(SerializedObject theme)
    {
        ConfigureTextStyle(theme, "small", SmallSize);
        ConfigureTextStyle(theme, "body", BodySize);
        ConfigureTextStyle(theme, "header", HeaderSize);
        ConfigureTextStyle(theme, "title", TitleSize);
        ConfigureTextStyle(theme, "number", NumberSize);
    }

    private void ConfigureTextStyle(SerializedObject theme, string field, float size)
    {
        writer.SetObject(theme, field + ".Font", content.Font);
        writer.SetFloat(theme, field + ".Size", size);
    }

    private void ConfigureImage(SerializedObject theme, string field, Sprite sprite, Color color)
    {
        writer.SetObject(theme, field + ".Sprite", sprite);
        writer.SetColor(theme, field + ".Color", color);
    }

    private ColorBlock CreateTestButtonColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = new Color(0.6f, 0.8f, 1f);
        colors.highlightedColor = new Color(0.8f, 0.9f, 1f);
        colors.pressedColor = new Color(0.4f, 0.55f, 0.8f);
        colors.selectedColor = new Color(0.8f, 0.9f, 1f);
        return colors;
    }

    private void ConfigureSettings(SerializedObject settings, UITheme defaultTheme, UITheme testTheme)
    {
        writer.SetObject(settings, "defaultTheme", defaultTheme);
        writer.SetObjectArray(settings, "themes", new UnityEngine.Object[] { defaultTheme, testTheme });
    }

    private void CreateFolderPath(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}

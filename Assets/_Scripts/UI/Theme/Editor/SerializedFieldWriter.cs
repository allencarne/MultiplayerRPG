using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only helper that writes private [SerializeField] values, so runtime classes
/// don't need public setters just for tooling.
/// </summary>
public class SerializedFieldWriter
{
    public void SetObject(SerializedObject target, string path, Object value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.objectReferenceValue = value;
    }

    public void SetString(SerializedObject target, string path, string value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.stringValue = value;
    }

    public void SetFloat(SerializedObject target, string path, float value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.floatValue = value;
    }

    public void SetInt(SerializedObject target, string path, int value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.intValue = value;
    }

    public void SetVector2(SerializedObject target, string path, Vector2 value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.vector2Value = value;
    }

    public void SetColor(SerializedObject target, string path, Color value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.colorValue = value;
    }

    public void SetBool(SerializedObject target, string path, bool value)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.boolValue = value;
    }

    public void SetEnum(SerializedObject target, string path, int index)
    {
        SerializedProperty property = Find(target, path);
        if (property != null) property.enumValueIndex = index;
    }

    public void SetObjectArray(SerializedObject target, string path, Object[] values)
    {
        SerializedProperty property = Find(target, path);
        if (property == null) return;
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }

    public void SetColorBlock(SerializedObject target, string path, ColorBlock colors)
    {
        SetColor(target, path + ".m_NormalColor", colors.normalColor);
        SetColor(target, path + ".m_HighlightedColor", colors.highlightedColor);
        SetColor(target, path + ".m_PressedColor", colors.pressedColor);
        SetColor(target, path + ".m_SelectedColor", colors.selectedColor);
        SetColor(target, path + ".m_DisabledColor", colors.disabledColor);
        SetFloat(target, path + ".m_ColorMultiplier", colors.colorMultiplier);
        SetFloat(target, path + ".m_FadeDuration", colors.fadeDuration);
    }

    /// <summary>Sets the theme settings reference every ThemedElement needs.</summary>
    public void AssignThemeSettings(Object component, UIThemeSettings settings)
    {
        SerializedObject serialized = new SerializedObject(component);
        SetObject(serialized, "themeSettings", settings);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private SerializedProperty Find(SerializedObject target, string path)
    {
        SerializedProperty property = target.FindProperty(path);
        if (property == null)
        {
            Debug.LogError($"UI Kit Builder: '{target.targetObject.name}' has no serialized field '{path}'. Was it renamed?",
                target.targetObject);
        }
        return property;
    }
}

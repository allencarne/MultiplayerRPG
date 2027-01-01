using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME TOOL PART. One serialized value of the tracker's layout (a text's alignment, a rect's
/// anchor, a layout group's padding) with the value it takes on the right-aligned desktop tracker.
/// Can also read the value it has now, so the mobile tracker can be given its old values back.
/// </summary>
/// <remarks>Whole numbers are kept in x, so every value fits one Vector2.</remarks>
public class TrackerLayoutEdit
{
    private readonly Object target;
    private readonly string path;
    private readonly Vector2 rightValue;
    private readonly bool isVector;

    public TrackerLayoutEdit(Object target, string path, int rightValue)
    {
        this.target = target;
        this.path = path;
        this.rightValue = new Vector2(rightValue, 0f);
        isVector = false;
    }

    public TrackerLayoutEdit(Object target, string path, Vector2 rightValue)
    {
        this.target = target;
        this.path = path;
        this.rightValue = rightValue;
        isVector = true;
    }

    public string Name => target.name + "." + path;

    public Vector2 Read()
    {
        SerializedProperty property = new SerializedObject(target).FindProperty(path);
        if (property == null) return Vector2.zero;
        if (isVector) return property.vector2Value;
        return new Vector2(property.propertyType == SerializedPropertyType.Enum ? property.enumValueFlag : property.intValue, 0f);
    }

    public void WriteRight() => Write(rightValue);

    public void Write(Vector2 value)
    {
        SerializedObject fields = new SerializedObject(target);
        SerializedProperty property = fields.FindProperty(path);
        if (property == null)
        {
            Debug.LogError($"Tracker Fade Tool: '{target.name}' has no serialized field '{path}'.", target);
            return;
        }
        if (isVector) property.vector2Value = value;
        else if (property.propertyType == SerializedPropertyType.Enum) property.enumValueFlag = Mathf.RoundToInt(value.x);
        else property.intValue = Mathf.RoundToInt(value.x);
        fields.ApplyModifiedPropertiesWithoutUndo();
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}

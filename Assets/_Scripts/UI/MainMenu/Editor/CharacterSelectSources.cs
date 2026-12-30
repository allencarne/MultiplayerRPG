using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reads what the rebuild needs from the scene's current UI, through the scripts' own references
/// rather than object names, so it works on the old layout and on a layout this tool built before.
/// </summary>
public class CharacterSelectSources
{
    public const int SlotCount = 3;

    private readonly CharacterFigureSource[] slotFigures = new CharacterFigureSource[SlotCount];

    public CharacterSelect Select { get; private set; }
    public CharacterCreator Creator { get; private set; }
    public CharacterCreatorUI CreatorUI { get; private set; }
    public CharacterFigureSource CreatorFigure { get; private set; }
    public TMP_InputField NameInput { get; private set; }

    public CharacterFigureSource SlotFigure(int index) => slotFigures[index];

    public bool TryRead(CharacterSelect select, out string problem)
    {
        Select = select;
        SerializedObject selectFields = new SerializedObject(select);
        for (int i = 0; i < SlotCount; i++)
        {
            int slot = i + 1;
            slotFigures[i] = new CharacterFigureSource(
                Read<Image>(selectFields, "head" + slot), Read<Image>(selectFields, "body" + slot),
                Read<Image>(selectFields, "hair" + slot), Read<Image>(selectFields, "eye" + slot));
            if (!slotFigures[i].IsComplete(out string missing))
            {
                problem = $"CharacterSelect's character {slot} {missing} reference is empty. Fix it in the Inspector first.";
                return false;
            }
        }

        Creator = Read<CharacterCreator>(selectFields, "characterCreator");
        if (Creator == null)
        {
            problem = "CharacterSelect's Character Creator reference is empty.";
            return false;
        }
        return TryReadCreator(out problem);
    }

    private bool TryReadCreator(out string problem)
    {
        SerializedObject creatorFields = new SerializedObject(Creator);
        CreatorUI = Read<CharacterCreatorUI>(creatorFields, "creatorUI");
        NameInput = Read<TMP_InputField>(creatorFields, "nameInput");
        CreatorFigure = new CharacterFigureSource(
            Read<Image>(creatorFields, "head"), Read<Image>(creatorFields, "body"),
            Read<Image>(creatorFields, "hair"), Read<Image>(creatorFields, "eyes"));

        problem = null;
        if (CreatorUI == null) problem = "CharacterCreator's Creator UI reference is empty.";
        else if (!CreatorFigure.IsComplete(out string missing)) problem = $"CharacterCreator's {missing} reference is empty.";
        return problem == null;
    }

    private T Read<T>(SerializedObject target, string path) where T : Object
    {
        SerializedProperty property = target.FindProperty(path);
        if (property == null)
        {
            Debug.LogError($"Character Select UI Builder: '{target.targetObject.name}' has no field '{path}'. Was it renamed?",
                target.targetObject);
            return null;
        }
        return property.objectReferenceValue as T;
    }
}

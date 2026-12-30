using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Points CharacterSelect, CharacterCreator and CharacterCreatorUI at the new UI, and adds the same
/// button calls the old scene had, as persistent (Inspector-visible) listeners.
/// </summary>
public class CharacterSelectUIWiring
{
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public CharacterSelectUIWiring(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    /// <summary>Adds the creator scripts to the new panel, starting from the old components' values.</summary>
    public CharacterCreator AddCreatorComponents(CharacterCreatorPanelParts panel, CharacterSelectSources sources,
        out CharacterCreatorUI creatorUI)
    {
        CharacterCreator creator = panel.Root.AddComponent<CharacterCreator>();
        EditorUtility.CopySerialized(sources.Creator, creator);
        creatorUI = panel.Root.AddComponent<CharacterCreatorUI>();
        EditorUtility.CopySerialized(sources.CreatorUI, creatorUI);

        SerializedObject creatorFields = new SerializedObject(creator);
        writer.SetObject(creatorFields, "characterSelect", sources.Select);
        writer.SetObject(creatorFields, "creatorUI", creatorUI);
        writer.SetObject(creatorFields, "feedbackText", panel.Feedback);
        writer.SetObject(creatorFields, "nameInput", panel.NameInput);
        writer.SetObject(creatorFields, "head", panel.Figure.Head);
        writer.SetObject(creatorFields, "body", panel.Figure.Body);
        writer.SetObject(creatorFields, "hair", panel.Figure.Hair);
        writer.SetObject(creatorFields, "eyes", panel.Figure.Eye);
        writer.SetObject(creatorFields, "randomButton", panel.RandomButton);
        writer.SetObject(creatorFields, "continueButton", panel.ContinueButton);
        creatorFields.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject uiFields = new SerializedObject(creatorUI);
        writer.SetObject(uiFields, "creator", creator);
        writer.SetObject(uiFields, "bodyColorParent", panel.SkinColorOptions.gameObject);
        writer.SetObject(uiFields, "hairStyleParent", panel.HairStyleOptions.gameObject);
        writer.SetObject(uiFields, "hairColorParent", panel.HairColorOptions.gameObject);
        writer.SetObject(uiFields, "eyeStyleParent", panel.EyeStyleOptions.gameObject);
        writer.SetObject(uiFields, "eyeColorParent", panel.EyeColorOptions.gameObject);
        uiFields.ApplyModifiedPropertiesWithoutUndo();
        return creator;
    }

    /// <summary>CharacterSelect existed before the rebuild, so this change is recorded for Undo.</summary>
    public void WireCharacterSelect(CharacterSelect select, CharacterCreator creator, GameObject creatorRoot,
        CharacterSlotCardParts[] slots)
    {
        SerializedObject fields = new SerializedObject(select);
        writer.SetObject(fields, "characterCreator", creator);
        writer.SetObject(fields, "CharacterCreatorPanel", creatorRoot);
        for (int i = 0; i < slots.Length; i++)
        {
            string n = (i + 1).ToString();
            CharacterSlotCardParts slot = slots[i];
            writer.SetObject(fields, "playerPreview" + n, slot.Root);
            writer.SetObject(fields, "Character" + n + "NameText", slot.NameText);
            writer.SetObject(fields, "head" + n, slot.Figure.Head);
            writer.SetObject(fields, "body" + n, slot.Figure.Body);
            writer.SetObject(fields, "hair" + n, slot.Figure.Hair);
            writer.SetObject(fields, "eye" + n, slot.Figure.Eye);
            writer.SetObject(fields, "deleteButton" + n, slot.DeleteButton);
            writer.SetObject(fields, "statPreview" + n, slot.Stats);
        }
        fields.ApplyModifiedProperties();
    }

    public void AddSlotListeners(CharacterSelect select, CharacterSlotCardParts slot, int slotNumber,
        EventSystem eventSystem)
    {
        UnityEventTools.AddPersistentListener(slot.SelectButton.onClick, SelectAction(select, slotNumber));
        Record(slot.SelectButton);

        Button.ButtonClickedEvent onDelete = slot.DeleteButton.onClick;
        UnityEventTools.AddPersistentListener(onDelete, DeleteAction(select, slotNumber));
        UnityEventTools.AddBoolPersistentListener(onDelete, slot.Stats.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(onDelete, slot.DeleteButton.gameObject.SetActive, false);
        // The delete button hides itself, which would leave a controller with nothing selected.
        if (eventSystem != null)
        {
            UnityEventTools.AddObjectPersistentListener<GameObject>(onDelete, eventSystem.SetSelectedGameObject,
                slot.SelectButton.gameObject);
        }
        Record(slot.DeleteButton);
    }

    /// <summary>Close and Create both hide the creator and bring the slots back, as in the old scene.</summary>
    public void AddCreatorListeners(CharacterCreator creator, CharacterCreatorPanelParts panel,
        CharacterSlotCardParts[] slots, EventSystem eventSystem)
    {
        UnityEventTools.AddPersistentListener(panel.CloseButton.onClick, creator.ResetCreatorUI);
        AddReturnToSlots(panel.CloseButton, panel.Appear, slots, eventSystem);

        UnityEventTools.AddPersistentListener(panel.ContinueButton.onClick, creator.ContinueButton);
        AddReturnToSlots(panel.ContinueButton, panel.Appear, slots, eventSystem);

        UnityEventTools.AddPersistentListener(panel.RandomButton.onClick, creator.RandomizeCharacter);
        Record(panel.RandomButton);
    }

    // Hide() fades the creator out before disabling it, while the slots play their entrance.
    private void AddReturnToSlots(Button button, UIAppear creatorAppear, CharacterSlotCardParts[] slots,
        EventSystem eventSystem)
    {
        Button.ButtonClickedEvent onClick = button.onClick;
        UnityEventTools.AddPersistentListener(onClick, creatorAppear.Hide);
        foreach (CharacterSlotCardParts slot in slots)
        {
            UnityEventTools.AddBoolPersistentListener(onClick, slot.Root.SetActive, true);
        }

        if (eventSystem != null)
        {
            UnityEventTools.AddObjectPersistentListener<GameObject>(onClick, eventSystem.SetSelectedGameObject,
                slots[0].SelectButton.gameObject);
        }
        else
        {
            report.Add($"No EventSystem found: '{button.name}' won't move keyboard focus back to slot 1.");
        }
        Record(button);
    }

    private UnityAction SelectAction(CharacterSelect select, int slotNumber) => slotNumber switch
    {
        1 => new UnityAction(select.SelectCharacter1),
        2 => new UnityAction(select.SelectCharacter2),
        _ => new UnityAction(select.SelectCharacter3)
    };

    private UnityAction DeleteAction(CharacterSelect select, int slotNumber) => slotNumber switch
    {
        1 => new UnityAction(select.DeleteCharacter1),
        2 => new UnityAction(select.DeleteCharacter2),
        _ => new UnityAction(select.DeleteCharacter3)
    };

    private void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}

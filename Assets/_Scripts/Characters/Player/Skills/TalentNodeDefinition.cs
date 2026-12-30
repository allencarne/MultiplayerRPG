using System;
using UnityEngine;

/// <summary>
/// One step along a class's talent line. A node with one option is a single talent that is always
/// on once unlocked. A node with several options is a choice: the player picks one.
/// </summary>
/// <remarks>
/// Write talents so each one works with every skill choice in the slot it touches ("your Mobility
/// skill..."), not with one specific skill, so no skill choice is left unsupported.
/// </remarks>
[Serializable]
public class TalentNodeDefinition
{
    [SerializeField] private TalentOption[] options = new TalentOption[0];

    public TalentNodeDefinition(TalentOption[] options)
    {
        this.options = options;
    }

    public TalentOption[] Options => options ?? Array.Empty<TalentOption>();
    public bool IsChoice => Options.Length > 1;
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A character drawn with UI Images that already exists in the scene: the object holding its parts,
/// and the four Images the character scripts recolour at runtime.
/// </summary>
public class CharacterFigureSource
{
    public CharacterFigureSource(Image head, Image body, Image hair, Image eye)
    {
        Head = head;
        Body = body;
        Hair = hair;
        Eye = eye;
        Container = head != null ? head.transform.parent : null;
    }

    public Transform Container { get; }
    public Image Head { get; }
    public Image Body { get; }
    public Image Hair { get; }
    public Image Eye { get; }

    public bool IsComplete(out string missing)
    {
        missing = Head == null ? "head" : Body == null ? "body" : Hair == null ? "hair" : Eye == null ? "eye" : null;
        if (missing == null && Container == null) missing = "head's parent";
        return missing == null;
    }
}

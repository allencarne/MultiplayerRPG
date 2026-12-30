using UnityEngine;
using UnityEngine.UI;

/// <summary>The copied character figure, and the Images the character scripts need references to.</summary>
public class CharacterFigureParts
{
    public CharacterFigureParts(GameObject root, Image head, Image body, Image hair, Image eye)
    {
        Root = root;
        Head = head;
        Body = body;
        Hair = hair;
        Eye = eye;
    }

    public GameObject Root { get; }
    public Image Head { get; }
    public Image Body { get; }
    public Image Hair { get; }
    public Image Eye { get; }
}

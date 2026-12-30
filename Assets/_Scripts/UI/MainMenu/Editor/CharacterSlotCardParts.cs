using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One built character slot card, and the objects CharacterSelect needs references to.</summary>
public class CharacterSlotCardParts
{
    public CharacterSlotCardParts(GameObject root, Button selectButton, TextMeshProUGUI nameText,
        CharacterFigureParts figure, Button deleteButton, GameObject stats)
    {
        Root = root;
        SelectButton = selectButton;
        NameText = nameText;
        Figure = figure;
        DeleteButton = deleteButton;
        Stats = stats;
    }

    public GameObject Root { get; }
    public Button SelectButton { get; }
    public TextMeshProUGUI NameText { get; }
    public CharacterFigureParts Figure { get; }
    public Button DeleteButton { get; }
    public GameObject Stats { get; }
}

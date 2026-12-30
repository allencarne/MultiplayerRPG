using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The built character creator panel, and the objects the creator scripts need references to.</summary>
public class CharacterCreatorPanelParts
{
    public GameObject Root { get; set; }
    /// <summary>Plays the panel's entrance; its Hide() is what Close and Create call.</summary>
    public UIAppear Appear { get; set; }
    public Button CloseButton { get; set; }
    public TMP_InputField NameInput { get; set; }
    public TextMeshProUGUI Feedback { get; set; }
    public CharacterFigureParts Figure { get; set; }
    public Button RandomButton { get; set; }
    public Button ContinueButton { get; set; }

    public RectTransform SkinColorOptions { get; set; }
    public RectTransform HairStyleOptions { get; set; }
    public RectTransform HairColorOptions { get; set; }
    public RectTransform EyeStyleOptions { get; set; }
    public RectTransform EyeColorOptions { get; set; }
}

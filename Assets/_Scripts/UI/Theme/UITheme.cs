using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One UI look: fonts, sizes, colors and sprites for each UI role.
/// Themed components look up their role here when the theme changes.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/UI Theme")]
public class UITheme : ScriptableObject
{
    [System.Serializable]
    public struct TextStyle
    {
        public TMP_FontAsset Font;
        [Tooltip("Optional. Must be a material made for this Font's atlas.")]
        public Material Material;
        public float Size;
    }

    [System.Serializable]
    public struct ImageStyle
    {
        public Sprite Sprite;
        public Color Color;
    }

    [SerializeField] private string themeId = "default";
    [SerializeField] private string displayName = "Default";

    [Header("Text styles")]
    [SerializeField] private TextStyle small = new TextStyle { Size = 6 };
    [SerializeField] private TextStyle body = new TextStyle { Size = 8 };
    [SerializeField] private TextStyle header = new TextStyle { Size = 12 };
    [SerializeField] private TextStyle title = new TextStyle { Size = 16 };
    [SerializeField] private TextStyle number = new TextStyle { Size = 8 };

    [Header("Text colors")]
    [SerializeField] private Color primaryText = Color.white;
    [SerializeField] private Color secondaryText = new Color(0.75f, 0.75f, 0.75f);
    [SerializeField] private Color accentText = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color warningText = new Color(0.9f, 0.3f, 0.3f);
    [SerializeField] private Color disabledText = new Color(0.5f, 0.5f, 0.5f);
    [Tooltip("Good news: quests complete, upgrades, online, success.")]
    [SerializeField] private Color positiveText = new Color(0.5f, 0.84f, 0.5f);
    [Tooltip("Needs attention but isn't an error: unread chat, a slow server, a running event.")]
    [SerializeField] private Color cautionText = new Color(1f, 0.76f, 0.28f);
    [Tooltip("Neutral extra detail, such as a cooled-down timer or a linked name.")]
    [SerializeField] private Color infoText = new Color(0.45f, 0.85f, 1f);

    [Header("Images")]
    [SerializeField] private ImageStyle panel = new ImageStyle { Color = Color.white };
    [SerializeField] private ImageStyle panelInset = new ImageStyle { Color = Color.white };
    [SerializeField] private ImageStyle slot = new ImageStyle { Color = Color.white };
    [SerializeField] private ImageStyle headerBar = new ImageStyle { Color = Color.white };
    [SerializeField] private ImageStyle divider = new ImageStyle { Color = Color.white };

    [Header("Buttons")]
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private ColorBlock buttonColors = ColorBlock.defaultColorBlock;

    // Every other colour the UI shows lives in one of these, so a theme owns all of its colours.
    [Header("Palettes")]
    [SerializeField] private UIItemPalette items = new UIItemPalette();
    [SerializeField] private UIKeywordPalette keywords = new UIKeywordPalette();
    [SerializeField] private UIChatPalette chat = new UIChatPalette();
    [SerializeField] private UIBarPalette bars = new UIBarPalette();
    [SerializeField] private UISkillPalette skills = new UISkillPalette();
    [SerializeField] private UIMapPalette map = new UIMapPalette();

    public string ThemeId => themeId;
    public string DisplayName => displayName;
    public Sprite ButtonSprite => buttonSprite;
    public ColorBlock ButtonColors => buttonColors;
    public UIItemPalette Items => items;
    public UIKeywordPalette Keywords => keywords;
    public UIChatPalette Chat => chat;
    public UIBarPalette Bars => bars;
    public UISkillPalette Skills => skills;
    public UIMapPalette Map => map;

    public TextStyle GetTextStyle(UITextStyleRole role) => role switch
    {
        UITextStyleRole.Small => small,
        UITextStyleRole.Header => header,
        UITextStyleRole.Title => title,
        UITextStyleRole.Number => number,
        _ => body
    };

    public Color GetTextColor(UITextColorRole role) => role switch
    {
        UITextColorRole.Secondary => secondaryText,
        UITextColorRole.Accent => accentText,
        UITextColorRole.Warning => warningText,
        UITextColorRole.Disabled => disabledText,
        UITextColorRole.Positive => positiveText,
        UITextColorRole.Caution => cautionText,
        UITextColorRole.Info => infoText,
        _ => primaryText
    };

    public ImageStyle GetImageStyle(UIImageRole role) => role switch
    {
        UIImageRole.PanelInset => panelInset,
        UIImageRole.Slot => slot,
        UIImageRole.HeaderBar => headerBar,
        UIImageRole.Divider => divider,
        _ => panel
    };
}

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Every button picture the game draws, in one asset: which sprite stands for which control. A label
/// asks what an action is bound to now, for the player's current control scheme, and looks the answer
/// up here, so a rebind or a switch to a controller shows the right key with nothing retyped.
/// </summary>
/// <remarks>Ported from CarGame's InputGlyphData, without its statics or localization.</remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Input Glyph Set")]
public class InputGlyphSet : ScriptableObject
{
    [Header("Sprites")]
    [Tooltip("The TMP sprite asset the names below live in. Labels are given it directly, so the project's " +
             "default sprite asset doesn't matter.")]
    [SerializeField] private TMP_SpriteAsset spriteAsset;
    [Tooltip("Draw glyphs in the text's colour rather than the sprite's, so a label can tint its key.")]
    [SerializeField] private bool tintSprites = true;

    [Header("Glyphs")]
    [Tooltip("Only controls with art or a better name. Anything missing shows the Input System's own name.")]
    [SerializeField] private InputGlyph[] glyphs = new InputGlyphDefaults().Create();

    private InputGlyphMatcher matcher;
    private InputGlyphText glyphText;

    public TMP_SpriteAsset SpriteAsset => spriteAsset;

    /// <summary>Hands a label the sprite asset before it draws any glyph.</summary>
    public void PrepareLabel(TMP_Text label)
    {
        if (label == null) return;
        label.richText = true;
        if (spriteAsset != null) label.spriteAsset = spriteAsset;
    }

    /// <returns>What to draw for this action in this control scheme, or empty when nothing is bound there.</returns>
    public string Describe(InputAction action, string controlScheme)
    {
        if (action == null) return string.Empty;
        int index = FindBindingIndex(action, controlScheme);
        if (index < 0) return string.Empty;

        string display = action.GetBindingDisplayString(index, out string deviceLayout, out string controlPath);
        EnsureRules();
        return glyphText.Describe(matcher.Find(glyphs, deviceLayout, controlPath), display);
    }

    // The first binding in the scheme's group, else the first with no group at all, which every scheme uses.
    private int FindBindingIndex(InputAction action, string controlScheme)
    {
        if (string.IsNullOrEmpty(controlScheme)) return action.bindings.Count > 0 ? 0 : -1;
        int index = action.GetBindingIndex(InputBinding.MaskByGroup(controlScheme));
        if (index >= 0) return index;
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            if (!binding.isPartOfComposite && string.IsNullOrEmpty(binding.groups)) return i;
        }
        return -1;
    }

    private void EnsureRules()
    {
        if (matcher == null) matcher = new InputGlyphMatcher(IsLayoutBasedOn);
        if (glyphText == null) glyphText = new InputGlyphText(tintSprites);
    }

    // The Input System throws on empty layout names, so those are ruled out first.
    private bool IsLayoutBasedOn(string layout, string baseLayout)
    {
        if (string.IsNullOrEmpty(layout) || string.IsNullOrEmpty(baseLayout)) return false;
        return InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
    }

    // The Inspector may change tinting while playing.
    private void OnValidate() => glyphText = null;
}

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shows the key or button an action is bound to right now, as a glyph: "Q" on keyboard, the LB icon
/// on a controller. Follows device switches and rebinds, and hides when the action has nothing bound
/// in the current scheme (the potion has no controller button, for example).
/// </summary>
public class InputKeyLabel : MonoBehaviour
{
    [SerializeField] private InputSchemeSource scheme;
    [SerializeField] private InputGlyphSet glyphs;
    [SerializeField] private InputActionReference action;
    [SerializeField] private TMP_Text label;
    [Tooltip("Optional. Turned off with the label when nothing is bound, such as a key cap behind the glyph.")]
    [SerializeField] private GameObject keyCap;

    private string shownText;

    private void Awake()
    {
        if (scheme == null || glyphs == null || action == null || label == null)
            Debug.LogError($"{name}: InputKeyLabel is missing its scheme source, glyph set, action or label.", this);
        else glyphs.PrepareLabel(label);
    }

    private void OnEnable()
    {
        if (scheme != null) scheme.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (scheme != null) scheme.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (scheme == null || glyphs == null || label == null) return;
        string text = glyphs.Describe(scheme.Resolve(action), scheme.CurrentScheme);
        if (text == shownText) return;

        shownText = text;
        label.text = text;
        bool isBound = !string.IsNullOrEmpty(text);
        label.enabled = isBound;
        if (keyCap != null && keyCap != gameObject) keyCap.SetActive(isBound);
    }
}

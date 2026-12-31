using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// A HUD menu button's name and the key that opens it, such as "Inventory" with "I" for keyboard or the
/// matching button for a controller. Shown by the shared tooltip through a TooltipTrigger on the button.
/// </summary>
/// <remarks>While the TooltipTrigger field is empty it shows its old label object instead.</remarks>
public class InputLabel : MonoBehaviour, ISelectHandler, IDeselectHandler, ITooltipSource
{
    private const string OpenAction = "Open";

    [SerializeField] GameObject inputLabelObject;
    [SerializeField] string labelName;
    [SerializeField] TextMeshProUGUI labelText;

    [SerializeField] InputActionReference interactAction;
    [SerializeField] PlayerInput playerInput;

    [Tooltip("The shared tooltip's trigger on this button. While set, the old label object above is never shown.")]
    [SerializeField] private TooltipTrigger tooltipTrigger;

    public void OnSelect(BaseEventData eventData)
    {
        if (tooltipTrigger != null) return;
        UpdateText();
        inputLabelObject.SetActive(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (tooltipTrigger != null) return;
        inputLabelObject.SetActive(false);
    }

    public bool FillTooltip(TooltipContent content)
    {
        content.Title = labelName;
        string bindName = GetBindName();
        if (!string.IsNullOrEmpty(bindName)) content.AddHint(bindName, OpenAction);
        return true;
    }

    void UpdateText()
    {
        labelText.text = $"<color=#00FF00>\"{GetBindName()}\"</color> {labelName}";
    }

    // The key for whatever the player is using now, so a controller shows its own button.
    private string GetBindName()
    {
        if (interactAction == null || interactAction.action == null)
        {
            Debug.LogWarning($"{name}: InputLabel has no input action, so it can't show its key.", this);
            return null;
        }
        string scheme = playerInput != null ? playerInput.currentControlScheme : null;
        return interactAction.action.GetBindingDisplayString(GetBindingIndexForCurrentScheme(scheme));
    }

    private int GetBindingIndexForCurrentScheme(string scheme)
    {
        if (string.IsNullOrEmpty(scheme)) return 0;

        for (int i = 0; i < interactAction.action.bindings.Count; i++)
        {
            InputBinding binding = interactAction.action.bindings[i];
            if (binding.groups.Contains(scheme))
            {
                return i;
            }
        }

        return 0;
    }
}

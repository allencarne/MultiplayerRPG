using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Keeps controller navigation from getting stuck. When nothing is selected (for example the
/// selected button just hid itself) and the player presses a direction or submit, this selects
/// the last thing that was selected, or the first usable fallback.
/// </summary>
/// <remarks>
/// It waits for navigation input rather than reselecting at once, so mouse users don't see a
/// button light up on its own.
/// </remarks>
public class UISelectionRestorer : MonoBehaviour
{
    [SerializeField] private InputSystemUIInputModule inputModule;
    [Tooltip("Tried in order when the last selection is gone or hidden.")]
    [SerializeField] private Selectable[] fallbacks;

    private GameObject lastSelected;

    private void Awake()
    {
        if (inputModule == null) Debug.LogWarning($"{name}: UISelectionRestorer has no input module assigned.", this);
    }

    private void Update()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || inputModule == null) return;

        GameObject current = eventSystem.currentSelectedGameObject;
        if (IsUsable(current))
        {
            lastSelected = current;
            return;
        }

        if (!WasPressed(inputModule.move) && !WasPressed(inputModule.submit)) return;
        GameObject next = IsUsable(lastSelected) ? lastSelected : FirstUsableFallback();
        if (next != null) eventSystem.SetSelectedGameObject(next);
    }

    private GameObject FirstUsableFallback()
    {
        if (fallbacks == null) return null;
        foreach (Selectable fallback in fallbacks)
        {
            if (fallback != null && IsUsable(fallback.gameObject)) return fallback.gameObject;
        }
        return null;
    }

    private bool IsUsable(GameObject candidate)
    {
        if (candidate == null || !candidate.activeInHierarchy) return false;
        return !candidate.TryGetComponent(out Selectable selectable) || selectable.IsInteractable();
    }

    private bool WasPressed(InputActionReference actionReference)
    {
        return actionReference != null && actionReference.action != null && actionReference.action.WasPressedThisFrame();
    }
}

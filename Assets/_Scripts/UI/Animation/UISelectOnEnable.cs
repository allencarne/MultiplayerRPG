using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Gives a Selectable the EventSystem selection when this object is enabled, so a controller
/// always has somewhere to start navigating when a screen or window opens.
/// </summary>
public class UISelectOnEnable : MonoBehaviour
{
    [SerializeField] private Selectable target;
    [Tooltip("Off: always take the selection (a window opening). On: only if nothing usable is selected.")]
    [SerializeField] private bool onlyIfNothingSelected;

    private bool isPending;

    private void OnEnable() => isPending = true;

    // Waits one frame, so scripts that show or hide objects in their own Start have run first.
    private void Update()
    {
        if (!isPending) return;
        isPending = false;

        if (target == null)
        {
            Debug.LogWarning($"{name}: UISelectOnEnable has no target to select.", this);
            return;
        }

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || !target.gameObject.activeInHierarchy || !target.IsInteractable()) return;
        if (onlyIfNothingSelected && IsUsable(eventSystem.currentSelectedGameObject)) return;
        eventSystem.SetSelectedGameObject(target.gameObject);
    }

    private bool IsUsable(GameObject selected) => selected != null && selected.activeInHierarchy;
}

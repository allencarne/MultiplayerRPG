using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Turns the player's gameplay controls off while a text box is focused, so typing "w" doesn't walk
/// and "i" doesn't open the bags, and back on when typing stops.
/// </summary>
/// <remarks>
/// Turning the controls off cancels held keys, so the player stops instead of running on. They come
/// back on after the key that closed the box was handled (input events are read at the start of the
/// frame), so the Escape that closed it doesn't also open Settings.
/// </remarks>
public class ChatTypingGuard : MonoBehaviour
{
    [SerializeField] private PlayerInput playerInput;

    private bool isPaused;

    private void Awake()
    {
        if (playerInput == null) Debug.LogWarning($"{name}: ChatTypingGuard has no PlayerInput, so typing in chat also moves the player.", this);
    }

    private void Update()
    {
        // A PlayerInput that's off (not spawned yet, or another player's) isn't ours to turn on.
        if (playerInput == null || !playerInput.isActiveAndEnabled) return;
        bool isTyping = IsTextBoxFocused();
        if (isTyping == isPaused) return;
        isPaused = isTyping;
        if (isTyping) playerInput.DeactivateInput();
        else playerInput.ActivateInput();
    }

    private void OnDisable()
    {
        if (!isPaused) return;
        isPaused = false;
        if (playerInput != null && playerInput.isActiveAndEnabled) playerInput.ActivateInput();
    }

    private bool IsTextBoxFocused()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
    }
}

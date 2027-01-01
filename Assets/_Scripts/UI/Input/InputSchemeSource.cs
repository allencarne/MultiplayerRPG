using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Which control scheme the local player is using (Keyboard or Gamepad), and one event for anything
/// that changes which key an action shows: switching device, or a rebind.
/// </summary>
/// <remarks>
/// Goes on PlayerUI next to the labels that use it. Reads the player's own PlayerInput, so each
/// player's HUD follows their own hands. Local only: nothing here is networked.
/// </remarks>
public class InputSchemeSource : MonoBehaviour
{
    private const string GamepadScheme = "Gamepad";

    [SerializeField] private PlayerInput playerInput;

    /// <summary>Raised when the scheme changes or bindings are re-resolved (a rebind).</summary>
    public event Action Changed;

    public string CurrentScheme => playerInput != null ? playerInput.currentControlScheme : null;
    public bool IsGamepad => CurrentScheme == GamepadScheme;

    /// <summary>
    /// This player's own copy of an action. PlayerInput may clone the actions asset, and rebinds land on
    /// that copy, so labels read it rather than the asset the reference points at.
    /// </summary>
    public InputAction Resolve(InputActionReference reference)
    {
        if (reference == null || reference.action == null) return null;
        if (playerInput == null || playerInput.actions == null) return reference.action;
        return playerInput.actions.FindAction(reference.action.id) ?? reference.action;
    }

    private void Awake()
    {
        if (playerInput == null)
            Debug.LogError($"{name}: InputSchemeSource has no PlayerInput, so key labels can't follow the device.", this);
    }

    private void OnEnable()
    {
        if (playerInput != null) playerInput.onControlsChanged += HandleControlsChanged;
        InputSystem.onActionChange += HandleActionChange;
    }

    private void OnDisable()
    {
        if (playerInput != null) playerInput.onControlsChanged -= HandleControlsChanged;
        InputSystem.onActionChange -= HandleActionChange;
    }

    private void HandleControlsChanged(PlayerInput input) => Changed?.Invoke();

    // Fires for every action map in the game, so only a re-resolve of the player's own actions counts.
    private void HandleActionChange(object actionOrMap, InputActionChange change)
    {
        if (change != InputActionChange.BoundControlsChanged || playerInput == null) return;
        if (IsPlayerAction(actionOrMap)) Changed?.Invoke();
    }

    private bool IsPlayerAction(object actionOrMap)
    {
        InputActionAsset actions = playerInput.actions;
        if (actionOrMap is InputAction action) return action.actionMap != null && action.actionMap.asset == actions;
        if (actionOrMap is InputActionMap map) return map.asset == actions;
        return actionOrMap is InputActionAsset asset && asset == actions;
    }
}

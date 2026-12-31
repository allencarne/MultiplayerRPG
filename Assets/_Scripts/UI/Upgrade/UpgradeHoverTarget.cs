using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Something in the upgrade window that shows a tooltip while the mouse is over it or a controller has
/// it selected (the item, the coin cost, the material). Tells the panel; the panel decides what to show.
/// </summary>
public class UpgradeHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler
{
    public event Action<UpgradeHoverTarget> Hovered;
    public event Action<UpgradeHoverTarget> Unhovered;
    public event Action<UpgradeHoverTarget> RightClicked;

    private bool isHovered;

    public void OnPointerEnter(PointerEventData eventData) => Enter();
    public void OnPointerExit(PointerEventData eventData) => Exit();
    public void OnSelect(BaseEventData eventData) => Enter();
    public void OnDeselect(BaseEventData eventData) => Exit();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke(this);
    }

    // A tooltip left open by a target that was hidden or closed would stay on screen.
    private void OnDisable() => Exit();

    private void Enter()
    {
        isHovered = true;
        Hovered?.Invoke(this);
    }

    private void Exit()
    {
        if (!isHovered) return;
        isHovered = false;
        Unhovered?.Invoke(this);
    }
}

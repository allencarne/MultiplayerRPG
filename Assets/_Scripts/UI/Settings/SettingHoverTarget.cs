using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Tells a settings row the mouse is over it, or a controller has selected its control, so the window
/// can show that setting's description. On the row (for the mouse) and on its control (for a controller).
/// </summary>
public class SettingHoverTarget : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    public event Action Hovered;

    public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke();
    public void OnSelect(BaseEventData eventData) => Hovered?.Invoke();
}

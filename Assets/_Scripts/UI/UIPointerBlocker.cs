using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Answers "is the pointer over UI that should swallow this click?", so a click on the HUD or a panel
/// doesn't also attack or zoom. Any raycast-catching element on a screen-space canvas counts, so new UI
/// blocks without needing a tag. World-space UI (nameplates, health bars, totem text) only blocks when
/// it's tagged BlockInputUI, since it floats over the world the player clicks on.
/// </summary>
/// <remarks>
/// A plain class each user owns, so it keeps its own results list and allocates nothing per check.
/// Only elements with Raycast Target on are hit: turn it off on decoration that shouldn't block.
/// </remarks>
public class UIPointerBlocker
{
    private const string BlockTag = "BlockInputUI";

    private readonly List<RaycastResult> results = new List<RaycastResult>();
    private PointerEventData pointerData;
    private EventSystem pointerDataOwner;

    public bool IsBlocking(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;
        if (pointerData == null || pointerDataOwner != eventSystem)
        {
            pointerData = new PointerEventData(eventSystem);
            pointerDataOwner = eventSystem;
        }
        pointerData.position = screenPosition;

        results.Clear();
        eventSystem.RaycastAll(pointerData, results);
        foreach (RaycastResult result in results)
        {
            if (IsBlocking(result)) return true;
        }
        return false;
    }

    private bool IsBlocking(RaycastResult result)
    {
        if (result.gameObject == null) return false;
        if (result.gameObject.CompareTag(BlockTag)) return true;
        return result.module is GraphicRaycaster raycaster && IsScreenSpace(raycaster);
    }

    private bool IsScreenSpace(GraphicRaycaster raycaster)
    {
        Canvas canvas = raycaster.GetComponent<Canvas>();
        return canvas != null && canvas.renderMode != RenderMode.WorldSpace;
    }
}

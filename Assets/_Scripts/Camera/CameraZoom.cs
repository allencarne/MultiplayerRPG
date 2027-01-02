using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class CameraZoom : MonoBehaviour
{
    private readonly UIPointerBlocker uiBlocker = new UIPointerBlocker();
    private readonly PinchGesture pinch = new PinchGesture();
    public PlayerInputHandler inputHandler;
    private Camera mainCamera;

    float zoomStep = 1f;
    float minZoom = 5.25f;
    float maxZoom = 15.25f;

    private void Start()
    {
        mainCamera = GetComponent<Camera>();
    }

    // Touch.activeTouches only reports fingers while enhanced touch is on.
    private void OnEnable() => EnhancedTouchSupport.Enable();

    private void OnDisable() => EnhancedTouchSupport.Disable();

    public void GetPlayer()
    {
        inputHandler.ZoomPerformed += HandleZoom;
    }

    private void OnDestroy()
    {
        if (inputHandler != null)
        {
            inputHandler.ZoomPerformed -= HandleZoom;
        }
    }

    private void Update()
    {
        if (mainCamera == null || !EnhancedTouchSupport.enabled) return;
        float spread = ReadPinchSpread();
        if (Mathf.Approximately(spread, 1f)) return;
        mainCamera.orthographicSize = pinch.SizeAfterSpread(mainCamera.orthographicSize, spread, minZoom, maxZoom);
    }

    private void HandleZoom(Vector2 zoomInput)
    {
        if (IsPointerOverBlockingUI()) return;

        // Use the y-axis (vertical scroll) to determine zoom direction
        float zoomDirection = zoomInput.y;

        if (zoomDirection != 0)
        {
            // Adjust the camera's orthographic size by zoomStep
            float newZoom = mainCamera.orthographicSize - Mathf.Sign(zoomDirection) * zoomStep;

            // Clamp the size between minZoom and maxZoom
            mainCamera.orthographicSize = Mathf.Clamp(newZoom, minZoom, maxZoom);
        }
    }

    // Scrolling over the chat, a list or any other UI scrolls that instead of zooming.
    private bool IsPointerOverBlockingUI()
    {
        return Mouse.current != null && uiBlocker.IsBlocking(Mouse.current.position.ReadValue());
    }

    private float ReadPinchSpread()
    {
        var touches = Touch.activeTouches;
        int worldCount = 0;
        Vector2 first = default;
        Vector2 second = default;
        for (int i = 0; i < touches.Count; i++)
        {
            Touch touch = touches[i];
            if (!TrackFinger(touch)) continue;
            if (worldCount == 0) first = touch.screenPosition;
            else if (worldCount == 1) second = touch.screenPosition;
            worldCount++;
        }
        return pinch.Step(worldCount, first, second);
    }

    // True while the finger is down and started on the game world rather than on UI.
    private bool TrackFinger(Touch touch)
    {
        TouchPhase phase = touch.phase;
        if (phase == TouchPhase.Began) pinch.FingerDown(touch.touchId, uiBlocker.IsBlocking(touch.screenPosition));
        if (phase != TouchPhase.Ended && phase != TouchPhase.Canceled) return pinch.IsWorldFinger(touch.touchId);

        pinch.FingerUp(touch.touchId);
        return false;
    }
}

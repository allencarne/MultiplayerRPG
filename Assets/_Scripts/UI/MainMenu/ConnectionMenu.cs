using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The "choose how to play" menu shown in the Beach scene before players spawn.
/// Shows the dedicated server's status and drives <see cref="GameConnectionManager"/>.
/// </summary>
public class ConnectionMenu : MonoBehaviour
{
    private const int DotFrameCount = 4;
    private const float DotInterval = 0.35f;
    private const float PulseSpeed = 5f;

    [Header("Services")]
    [SerializeField] private GameConnectionManager connectionManager;
    [SerializeField] private ServerStatusMonitor statusMonitor;

    [Header("Layout")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField, Min(100f)] private float maxPanelWidth = 300f;
    [SerializeField, Min(0f)] private float screenMargin = 16f;

    [Header("Buttons")]
    [SerializeField] private Button dedicatedButton;
    [SerializeField] private Button hostedButton;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Image statusIndicator;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private TextMeshProUGUI versionText;

    [Header("Colors")]
    [SerializeField] private Color onlineColor = new Color(0.45f, 0.9f, 0.4f);
    [SerializeField] private Color warningColor = new Color(1f, 0.76f, 0.28f);
    [SerializeField] private Color offlineColor = new Color(0.95f, 0.36f, 0.3f);
    [SerializeField] private Color neutralColor = new Color(0.82f, 0.8f, 0.75f);

    [Header("Animation")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.25f;

    private RectTransform rootRect;
    private Coroutine fadeRoutine;

    // Built once per message so the per-frame animation doesn't allocate strings.
    private readonly string[] connectingFrames = new string[DotFrameCount];
    private bool isShowingConnecting;
    private int lastDotIndex = -1;
    private bool isPulsing;

    private void Awake()
    {
        rootRect = transform as RectTransform;
        WarnAboutMissingReferences();

        if (dedicatedButton != null) dedicatedButton.onClick.AddListener(OnDedicatedClicked);
        if (hostedButton != null) hostedButton.onClick.AddListener(OnHostedClicked);
    }

    private void OnEnable()
    {
        if (connectionManager != null)
        {
            connectionManager.StateChanged += HandleStateChanged;
            connectionManager.ConnectionFailed += HandleConnectionFailed;
        }

        if (statusMonitor != null)
        {
            statusMonitor.StatusChanged += HandleStatusChanged;
        }
    }

    private void OnDisable()
    {
        if (connectionManager != null)
        {
            connectionManager.StateChanged -= HandleStateChanged;
            connectionManager.ConnectionFailed -= HandleConnectionFailed;
        }

        if (statusMonitor != null)
        {
            statusMonitor.StatusChanged -= HandleStatusChanged;
        }
    }

    private void Start()
    {
        // The headless server has no player and no menu.
        if (Application.isBatchMode)
        {
            gameObject.SetActive(false);
            return;
        }

        if (versionText != null)
        {
            versionText.text = "v" + Application.version;
        }

        FitPanelToScreen();
        SetMessage(string.Empty, neutralColor);
        HandleStatusChanged(statusMonitor != null ? statusMonitor.Current : ServerStatusInfo.Checking);
        HandleStateChanged(connectionManager != null ? connectionManager.State : ConnectionState.Disconnected);
    }

    private void Update()
    {
        AnimateConnectingMessage();
        AnimateIndicatorPulse();
    }

    private void OnRectTransformDimensionsChange()
    {
        FitPanelToScreen();
    }

    #region Button handlers

    private void OnDedicatedClicked()
    {
        if (connectionManager != null) connectionManager.JoinDedicatedServer();
    }

    private void OnHostedClicked()
    {
        if (connectionManager != null) connectionManager.JoinHostedGame();
    }

    #endregion

    #region Connection state

    private void HandleStateChanged(ConnectionState state)
    {
        switch (state)
        {
            case ConnectionState.Connecting:
                BeginConnectingMessage(connectionManager.Mode == ConnectionMode.Dedicated
                    ? "Connecting to server"
                    : "Finding a game");
                break;
            case ConnectionState.Connected:
                EndConnectingMessage();
                SetMessage(string.Empty, neutralColor);
                break;
            case ConnectionState.Leaving:
                BeginConnectingMessage("Leaving");
                break;
            default:
                EndConnectingMessage();
                break;
        }

        bool showMenu = state != ConnectionState.Connected;
        SetVisible(showMenu);

        // Only ask about the server while the player is choosing. Pausing during connecting also
        // keeps the status check from using up the search rate limit the join itself needs.
        if (statusMonitor != null)
        {
            statusMonitor.enabled = state == ConnectionState.Disconnected;
        }

        RefreshButtons();
    }

    private void HandleConnectionFailed(string message)
    {
        EndConnectingMessage();
        SetMessage(message, offlineColor);
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        bool isIdle = connectionManager != null && connectionManager.State == ConnectionState.Disconnected;
        bool serverJoinable = statusMonitor != null && statusMonitor.Current.CanJoin;

        if (hostedButton != null) hostedButton.interactable = isIdle;
        if (dedicatedButton != null) dedicatedButton.interactable = isIdle && serverJoinable;
    }

    #endregion

    #region Server status

    private void HandleStatusChanged(ServerStatusInfo status)
    {
        string label;
        string detail = string.Empty;
        Color color;

        switch (status.Status)
        {
            case ServerStatus.Online:
                label = "Online";
                detail = $"  {status.PlayerCount}/{status.Capacity} players";
                color = onlineColor;
                break;
            case ServerStatus.Full:
                label = "Full";
                detail = $"  {status.PlayerCount}/{status.Capacity} players";
                color = warningColor;
                break;
            case ServerStatus.VersionMismatch:
                label = "Update required";
                detail = string.IsNullOrEmpty(status.ServerVersion) ? string.Empty : $"  (server v{status.ServerVersion})";
                color = warningColor;
                break;
            case ServerStatus.Offline:
                label = "Offline";
                color = offlineColor;
                break;
            case ServerStatus.Unknown:
                label = "Unavailable";
                detail = "  (no connection)";
                color = warningColor;
                break;
            default:
                label = "Checking...";
                color = neutralColor;
                break;
        }

        if (statusText != null)
        {
            statusText.text = $"Server Status: <color=#{ColorUtility.ToHtmlStringRGB(color)}>{label}</color>{detail}";
        }

        if (statusIndicator != null)
        {
            statusIndicator.color = color;
        }

        isPulsing = status.Status == ServerStatus.Checking;
        RefreshButtons();
    }

    #endregion

    #region Presentation

    private void SetMessage(string message, Color color)
    {
        if (messageText == null)
        {
            return;
        }

        messageText.text = message;
        messageText.color = color;
    }

    private void BeginConnectingMessage(string message)
    {
        for (int i = 0; i < DotFrameCount; i++)
        {
            connectingFrames[i] = message + new string('.', i);
        }

        isShowingConnecting = true;
        lastDotIndex = -1;
        AnimateConnectingMessage();
    }

    private void EndConnectingMessage()
    {
        isShowingConnecting = false;
    }

    private void AnimateConnectingMessage()
    {
        if (!isShowingConnecting)
        {
            return;
        }

        int dotIndex = (int)(Time.unscaledTime / DotInterval) % DotFrameCount;
        if (dotIndex == lastDotIndex)
        {
            return;
        }

        lastDotIndex = dotIndex;
        SetMessage(connectingFrames[dotIndex], neutralColor);
    }

    private void AnimateIndicatorPulse()
    {
        if (statusIndicator == null)
        {
            return;
        }

        Color color = statusIndicator.color;
        color.a = isPulsing ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * PulseSpeed * 0.5f)) : 1f;
        statusIndicator.color = color;
    }

    /// <summary>Keeps the panel inside narrow windows (such as a small browser tab).</summary>
    private void FitPanelToScreen()
    {
        if (panel == null || rootRect == null)
        {
            return;
        }

        float availableWidth = rootRect.rect.width - screenMargin * 2f;
        float width = Mathf.Clamp(availableWidth, 100f, maxPanelWidth);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null)
        {
            gameObject.SetActive(visible);
            return;
        }

        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeTo(visible ? 1f : 0f));
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeSeconds);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        fadeRoutine = null;
    }

    private void WarnAboutMissingReferences()
    {
        if (connectionManager == null) Debug.LogError($"{name}: ConnectionMenu has no GameConnectionManager assigned.", this);
        if (statusMonitor == null) Debug.LogWarning($"{name}: ConnectionMenu has no ServerStatusMonitor; server status won't show.", this);
        if (dedicatedButton == null || hostedButton == null) Debug.LogError($"{name}: ConnectionMenu is missing a button reference.", this);
    }

    #endregion
}

using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Checks whether the dedicated server is online every few seconds while enabled.
/// Disable it when the menu is hidden so it stops making requests.
/// </summary>
public class ServerStatusMonitor : MonoBehaviour
{
    private const float DefaultRefreshSeconds = 10f;

    [SerializeField] private GameConnectionManager connectionManager;

    private CancellationTokenSource pollCancellation;

    public event Action<ServerStatusInfo> StatusChanged;

    public ServerStatusInfo Current { get; private set; } = ServerStatusInfo.Checking;

    private void OnEnable()
    {
        if (Application.isBatchMode)
        {
            return;
        }

        if (connectionManager == null)
        {
            Debug.LogError($"{name}: ServerStatusMonitor has no GameConnectionManager assigned.", this);
            return;
        }

        pollCancellation = new CancellationTokenSource();
        PollAsync(pollCancellation.Token);
    }

    private void OnDisable()
    {
        if (pollCancellation == null)
        {
            return;
        }

        pollCancellation.Cancel();
        pollCancellation.Dispose();
        pollCancellation = null;
    }

    private async void PollAsync(CancellationToken cancellation)
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                await RefreshAsync(cancellation);
                await Awaitable.WaitForSecondsAsync(GetRefreshSeconds(), cancellation);
            }
        }
        catch (OperationCanceledException)
        {
            // Disabled or destroyed: stop quietly.
        }
    }

    private async Task RefreshAsync(CancellationToken cancellation)
    {
        ServerStatusInfo status;
        try
        {
            status = await connectionManager.CheckServerStatusAsync();
        }
        catch (Exception exception) when (ConnectionErrorMessages.IsRateLimited(exception))
        {
            // Too many searches for a moment; keep showing the last answer and try next round.
            return;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"{name}: Couldn't check the server status. {exception.Message}", this);
            status = ServerStatusInfo.Unknown;
        }

        // The menu may have been hidden while we were waiting for the answer.
        cancellation.ThrowIfCancellationRequested();

        Current = status;
        StatusChanged?.Invoke(status);
    }

    private float GetRefreshSeconds()
    {
        ConnectionSettings settings = connectionManager != null ? connectionManager.Settings : null;
        return settings != null ? settings.StatusRefreshSeconds : DefaultRefreshSeconds;
    }
}

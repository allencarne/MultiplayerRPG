using UnityEngine;

/// <summary>Turns a totem's event summary into a map marker: what it's called, how it's going, and time left.</summary>
public class MapEventDescriber
{
    private const string IdlePrompt = "Interact with the totem to start an event.";

    /// <param name="serverNow">NetworkManager.ServerTime.Time, to work out the time left.</param>
    public MapMarkerRecord Describe(MapEventSummary summary, double serverNow)
    {
        string eventName = summary.Name.ToString();
        return new MapMarkerRecord
        {
            // A different Id once running, so the map pops the marker again when its event starts.
            Id = summary.IsRunning ? $"event:{summary.Id}:running" : $"event:{summary.Id}",
            Kind = summary.IsRunning ? MapMarkerKind.Event : MapMarkerKind.Totem,
            DisplayName = summary.IsRunning && !string.IsNullOrEmpty(eventName) ? eventName : "Event Totem",
            Description = summary.IsRunning ? DescribeRunning(summary, serverNow) : IdlePrompt,
            Position = summary.Position,
        };
    }

    public int SecondsLeft(MapEventSummary summary, double serverNow)
    {
        if (summary.EndsAt <= 0d) return 0;
        return Mathf.Max(0, Mathf.CeilToInt((float)(summary.EndsAt - serverNow)));
    }

    private string DescribeRunning(MapEventSummary summary, double serverNow)
    {
        string progress = $"Progress: {Mathf.Min(summary.Progress, summary.Goal)}/{summary.Goal}";
        if (summary.EndsAt <= 0d) return progress;
        int seconds = SecondsLeft(summary, serverNow);
        return seconds > 0 ? $"{progress}\nTime left: {seconds / 60}:{seconds % 60:00}" : $"{progress}\nEnding";
    }
}

using UnityEngine;

/// <summary>
/// ONE-TIME TOOL. Sets up the quest tracker's fading background and its Settings option, and lines
/// the desktop tracker up with the right edge (the mobile one stays left). Commit first, press its
/// button once, check the result, then delete this asset and the TrackerFadeTool folder.
/// </summary>
[CreateAssetMenu(fileName = "TrackerFadeTool", menuName = "Scriptable Objects/UI/Migration/Tracker Fade Tool")]
public class TrackerFadeTool : ScriptableObject
{
    [Tooltip("The Tracker fade delay setting's default, in seconds, for players who haven't changed it.")]
    [SerializeField] private float defaultDelaySeconds = 5f;

    public float DefaultDelaySeconds => defaultDelaySeconds;
}

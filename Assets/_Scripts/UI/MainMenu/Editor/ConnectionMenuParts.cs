using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The built connection menu, and the objects ConnectionMenu needs references to.</summary>
public class ConnectionMenuParts
{
    /// <summary>Shown and hidden by ConnectionMenu; its entrance replays each time the menu returns.</summary>
    public UIAppear ContentAppear { get; set; }
    public RectTransform Window { get; set; }
    public Transform Body { get; set; }
    public Button DedicatedButton { get; set; }
    public Button HostedButton { get; set; }
    public TextMeshProUGUI StatusText { get; set; }
    public Image StatusIndicator { get; set; }
    public TextMeshProUGUI MessageText { get; set; }
    public TextMeshProUGUI VersionText { get; set; }
}

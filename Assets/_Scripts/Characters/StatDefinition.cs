using UnityEngine;

/// <summary>
/// What a stat is called, how it looks and what it does, for UI such as the Attribute panel and its
/// tooltips. Also says whether attribute points can raise it, and by how much per point.
/// </summary>
/// <remarks>
/// The server reads CanSpendPoints and AmountPerPoint when it checks a point spend, so those two are
/// gameplay data, not just looks.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/Stats/Stat Definition")]
public class StatDefinition : ScriptableObject
{
    [SerializeField] private StatType stat;
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField] private Color color = Color.white;
    [SerializeField, TextArea(2, 6)] private string description;

    [Header("Display")]
    [Tooltip("Show percent modifiers in the value text. Off for stats whose total ignores them (Health, Armor).")]
    [SerializeField] private bool showPercentModifiers = true;

    [Header("Attribute points")]
    [Tooltip("The player can spend attribute points on this stat.")]
    [SerializeField] private bool canSpendPoints;
    [Tooltip("How much one attribute point adds to the stat's base value.")]
    [SerializeField, Min(0f)] private float amountPerPoint = 1f;

    public StatType Stat => stat;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? stat.ToString() : displayName;
    public Sprite Icon => icon;
    public Color Color => color;
    public string Description => description;
    public bool ShowPercentModifiers => showPercentModifiers;
    public bool CanSpendPoints => canSpendPoints;
    public float AmountPerPoint => amountPerPoint;
}

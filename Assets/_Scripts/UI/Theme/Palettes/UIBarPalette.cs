using System;
using UnityEngine;

/// <summary>Bar colours for one theme: health bar borders, cast bars, patience bars and the XP bar's flash.</summary>
/// <remarks>Defaults are the values the bars had in code and on the character prefabs.</remarks>
[Serializable]
public class UIBarPalette
{
    [Header("Health bar border")]
    [SerializeField] private Color healthBorderCalm = Color.white;
    [SerializeField] private Color healthBorderInCombat = new Color(0.357f, 0f, 0f, 0.725f);

    [Header("Cast bar")]
    [SerializeField] private Color casting = Color.blue;
    [SerializeField] private Color castDone = Color.green;
    [SerializeField] private Color recovering = Color.yellowNice;
    [SerializeField] private Color interrupted = Color.red;

    [Header("Patience bar (over enemies and NPCs)")]
    [SerializeField] private Color patienceLow = Color.gray;
    [SerializeField] private Color patienceHigh = Color.yellow;
    [Tooltip("When patience runs out and the enemy walks back home.")]
    [SerializeField] private Color patienceResetting = Color.red;

    [Header("Experience bar")]
    [SerializeField] private Color levelUpFlash = new Color(1f, 0.98f, 0.9f, 0.9f);

    public Color HealthBorderCalm => healthBorderCalm;
    public Color HealthBorderInCombat => healthBorderInCombat;
    public Color Casting => casting;
    public Color CastDone => castDone;
    public Color Recovering => recovering;
    public Color Interrupted => interrupted;
    public Color PatienceLow => patienceLow;
    public Color PatienceHigh => patienceHigh;
    public Color PatienceResetting => patienceResetting;
    public Color LevelUpFlash => levelUpFlash;
}

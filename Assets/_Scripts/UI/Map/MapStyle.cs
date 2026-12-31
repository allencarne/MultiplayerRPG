using System;
using UnityEngine;

/// <summary>
/// How the baked picture is turned from an overhead photo of the scene into something that reads as a
/// map: softer colours on a warm paper tone, an inked coastline, a shallow-water band and paper grain.
/// </summary>
[Serializable]
public struct MapStyle
{
    [Tooltip("Off gives the plain overhead render.")]
    public bool Enabled;

    [Header("Land")]
    [Tooltip("1 keeps the scene's colours; lower is calmer, like printed ink.")]
    [Range(0f, 1f)] public float Saturation;
    public Color PaperTint;
    [Tooltip("How far every colour leans toward the paper tint.")]
    [Range(0f, 1f)] public float PaperTintAmount;

    [Header("Coast and sea")]
    public Color Coastline;
    [Tooltip("Picture pixels of inked line along the shore.")]
    [Range(0, 4)] public int CoastlineWidth;
    public Color ShallowWater;
    [Tooltip("World units of lighter water off the shore.")]
    [Range(0f, 6f)] public float ShallowWidth;
    [Tooltip("A thin wave line drawn in the shallows.")]
    public bool WaveLine;

    [Header("Symbols (features drawn as Tree, Rock or Building)")]
    public Color TreeColor;
    public Color RockColor;
    public Color RoofColor;
    [Tooltip("How dark the little shadow under each symbol is. 0 turns them off.")]
    [Range(0f, 0.8f)] public float SymbolShadow;

    [Header("Paper")]
    [Tooltip("Fine speckle over the whole picture.")]
    [Range(0f, 0.15f)] public float Grain;
    [Tooltip("Darkens the outer edge of the picture, like old paper. Leave at 0 so the map's sea runs on past the picture's edge without a seam.")]
    [Range(0f, 0.6f)] public float EdgeDarkening;
}

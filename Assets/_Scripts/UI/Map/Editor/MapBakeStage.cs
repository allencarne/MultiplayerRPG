using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sets the scene up for a map bake and puts it back when disposed: hides every renderer that isn't a
/// map feature, and draws the features with an unlit material so torches, day/night tint and 2D
/// shadows stay out of the picture. Nothing is saved; both changes are runtime-only and undone in Dispose.
/// </summary>
public class MapBakeStage : IDisposable
{
    private readonly List<Renderer> hidden = new List<Renderer>();
    private readonly List<(Renderer renderer, Material[] materials)> relit = new List<(Renderer, Material[])>();

    /// <summary>The layers the features are on, for the bake camera's culling mask.</summary>
    public int FeatureLayers { get; }

    /// <param name="unlit">Null keeps the scene's own materials and lighting.</param>
    public MapBakeStage(IReadOnlyList<Renderer> features, Material unlit)
    {
        HashSet<Renderer> featureSet = new HashSet<Renderer>(features);
        int layers = 0;
        foreach (Renderer feature in features) layers |= 1 << feature.gameObject.layer;
        FeatureLayers = layers;
        HideOthers(featureSet);
        if (unlit != null) UseUnlit(features, unlit);
    }

    // forceRenderingOff isn't saved with the scene, so a crash mid-bake can't leave objects hidden.
    private void HideOthers(HashSet<Renderer> features)
    {
        foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (features.Contains(renderer) || renderer.forceRenderingOff) continue;
            renderer.forceRenderingOff = true;
            hidden.Add(renderer);
        }
    }

    private void UseUnlit(IReadOnlyList<Renderer> features, Material unlit)
    {
        foreach (Renderer renderer in features)
        {
            Material[] original = renderer.sharedMaterials;
            Material[] replaced = new Material[original.Length];
            for (int i = 0; i < replaced.Length; i++) replaced[i] = unlit;
            relit.Add((renderer, original));
            renderer.sharedMaterials = replaced;
        }
    }

    public void Dispose()
    {
        foreach (Renderer renderer in hidden)
        {
            if (renderer != null) renderer.forceRenderingOff = false;
        }
        foreach ((Renderer renderer, Material[] materials) in relit)
        {
            if (renderer != null) renderer.sharedMaterials = materials;
        }
        hidden.Clear();
        relit.Clear();
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Works out where a map feature stands and how much ground it covers, so it can be drawn as a symbol:
/// the spot comes from its solid colliders (the trunk, the rock's base, the walls), the width from its art.
/// </summary>
public class MapFootprintFinder
{
    private const string DropShadowName = "Shadow";
    // Rocks read as stones when a little wider than deep; canopies are nearly round.
    private const float RockDepth = 0.75f;
    private const float TreeDepth = 0.9f;
    // Without a collider, assume it stands a quarter of its width above the bottom of its art.
    private const float FootRaise = 0.25f;

    private readonly List<Vector2> points = new List<Vector2>();

    /// <returns>False if the feature has neither art nor a collider to measure.</returns>
    public bool TryFind(MapFeature feature, out MapSymbol symbol)
    {
        symbol = new MapSymbol { Look = feature.DrawAs };
        bool hasSolid = TryGetColliderBounds(feature, true, out Rect solid) || TryGetColliderBounds(feature, false, out solid);
        bool hasArt = TryGetArtBounds(feature, out Rect art);
        if (!hasSolid && !hasArt) return false;

        symbol.Center = hasSolid ? solid.center : new Vector2(art.center.x, art.yMin + art.width * FootRaise);
        float scale = feature.SymbolScale;
        if (feature.DrawAs == MapFeatureLook.Building)
        {
            Vector2 walls = hasSolid ? solid.size : new Vector2(art.width, art.height * 0.5f);
            symbol.Size = walls * scale;
            return true;
        }
        float width = (hasArt ? art.width : solid.width) * scale;
        symbol.Size = new Vector2(width, width * (feature.DrawAs == MapFeatureLook.Rock ? RockDepth : TreeDepth));
        return true;
    }

    private bool TryGetArtBounds(MapFeature feature, out Rect bounds)
    {
        bounds = default;
        bool hasAny = false;
        foreach (SpriteRenderer sprite in feature.GetComponentsInChildren<SpriteRenderer>(false))
        {
            if (!sprite.enabled || sprite.sprite == null || sprite.name == DropShadowName) continue;
            Bounds b = sprite.bounds;
            Rect r = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
            bounds = hasAny ? Union(bounds, r) : r;
            hasAny = true;
        }
        return hasAny;
    }

    // Worked out from each collider's own shape rather than Collider2D.bounds, which needs physics to have run.
    private bool TryGetColliderBounds(MapFeature feature, bool isSolid, out Rect bounds)
    {
        bounds = default;
        bool hasAny = false;
        foreach (Collider2D collider in feature.GetComponentsInChildren<Collider2D>(false))
        {
            if (!collider.enabled || collider.isTrigger == isSolid) continue;
            if (!TryGetLocalPoints(collider)) continue;
            Rect r = ToWorldRect(collider.transform);
            bounds = hasAny ? Union(bounds, r) : r;
            hasAny = true;
        }
        return hasAny;
    }

    private bool TryGetLocalPoints(Collider2D collider)
    {
        points.Clear();
        Vector2 o = collider.offset;
        switch (collider)
        {
            case CircleCollider2D circle:
                AddBox(o, Vector2.one * circle.radius * 2f);
                break;
            case BoxCollider2D box:
                AddBox(o, box.size);
                break;
            case CapsuleCollider2D capsule:
                AddBox(o, capsule.size);
                break;
            case EdgeCollider2D edge:
                foreach (Vector2 p in edge.points) points.Add(p + o);
                break;
            case PolygonCollider2D polygon:
                for (int i = 0; i < polygon.pathCount; i++) foreach (Vector2 p in polygon.GetPath(i)) points.Add(p + o);
                break;
        }
        return points.Count > 0;
    }

    private void AddBox(Vector2 center, Vector2 size)
    {
        Vector2 half = size * 0.5f;
        points.Add(center - half);
        points.Add(center + half);
        points.Add(new Vector2(center.x - half.x, center.y + half.y));
        points.Add(new Vector2(center.x + half.x, center.y - half.y));
    }

    private Rect ToWorldRect(Transform transform)
    {
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector2 p in points)
        {
            Vector2 world = transform.TransformPoint(p);
            min = Vector2.Min(min, world);
            max = Vector2.Max(max, world);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Rect Union(Rect a, Rect b) => Rect.MinMaxRect(
        Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
}

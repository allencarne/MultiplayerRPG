using UnityEngine;

/// <summary>One serialized link inside a prefab: which object's component points at which object.</summary>
public class MapCleanupLink
{
    public MapCleanupLink(Transform owner, Transform pointedAt, string description)
    {
        Owner = owner;
        PointedAt = pointedAt;
        Description = description;
    }

    public Transform Owner { get; }
    public Transform PointedAt { get; }
    public string Description { get; }
}

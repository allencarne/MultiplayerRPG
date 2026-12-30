using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lists every component outside a given object that still references something inside it,
/// including button listeners. Used to prove the old UI is unused before deleting it.
/// </summary>
public class LegacyReferenceFinder
{
    public List<string> FindReferencesInto(Transform legacyRoot, Scene scene)
    {
        List<string> found = new List<string>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                // Transforms list their children, which would always "reference" the legacy root itself.
                if (component == null || component is Transform || component.transform.IsChildOf(legacyRoot)) continue;
                CollectReferences(component, legacyRoot, found);
            }
        }
        return found;
    }

    private void CollectReferences(Component component, Transform legacyRoot, List<string> found)
    {
        SerializedProperty property = new SerializedObject(component).GetIterator();
        while (property.Next(true))
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
            Transform target = TransformOf(property.objectReferenceValue);
            if (target != null && target.IsChildOf(legacyRoot))
            {
                found.Add($"{component.gameObject.name} ({component.GetType().Name}).{property.propertyPath} -> {target.name}");
            }
        }
    }

    private Transform TransformOf(Object value)
    {
        if (value is Component component) return component.transform;
        if (value is GameObject gameObject) return gameObject.transform;
        return null;
    }
}

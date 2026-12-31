using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reused copies of one row template for the settings window. The template is the first copy; more are
/// made next to it as a page needs them, and hidden (not destroyed) when the page changes.
/// </summary>
public class SettingsPool<T> where T : Component
{
    private readonly List<T> items = new List<T>();
    private readonly T template;
    private int usedCount;

    public SettingsPool(T template)
    {
        this.template = template;
        if (template != null) items.Add(template);
    }

    public bool HasTemplate => template != null;

    /// <summary>The next unused copy, shown and moved to the end of its parent (so rows stay in page order).</summary>
    public T Get()
    {
        if (template == null) return null;
        if (usedCount == items.Count) items.Add(Object.Instantiate(template, template.transform.parent));
        T item = items[usedCount];
        usedCount++;
        if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
        item.transform.SetAsLastSibling();
        return item;
    }

    public void ReleaseAll()
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].gameObject.activeSelf) items[i].gameObject.SetActive(false);
        }
        usedCount = 0;
    }

    /// <summary>The copies in use now, in page order.</summary>
    public IEnumerable<T> Used()
    {
        for (int i = 0; i < usedCount; i++) yield return items[i];
    }
}

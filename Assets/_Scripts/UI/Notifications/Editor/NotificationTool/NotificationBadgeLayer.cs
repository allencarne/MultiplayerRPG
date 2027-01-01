using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. The layer the badges live in: the last child of a menu bar, so every badge draws
/// over every menu icon. A badge parented to its own icon would sit under the next icon along.
/// </summary>
public class NotificationBadgeLayer
{
    public const string LayerName = "Notification Badges";

    private readonly UIKitElements kit;
    private readonly SerializedFieldWriter writer;

    public NotificationBadgeLayer(UIKitElements kit, SerializedFieldWriter writer)
    {
        this.kit = kit;
        this.writer = writer;
    }

    public Transform GetOrCreate(Transform menuBar)
    {
        Transform layer = menuBar.Find(LayerName);
        if (layer == null)
        {
            GameObject created = kit.Empty(LayerName, menuBar);
            created.AddComponent<LayoutElement>().ignoreLayout = true; // Stays out of the menu bar's icon row.
            kit.Stretch(created.transform, 0f, 0f, 0f, 0f);
            layer = created.transform;
        }
        layer.SetAsLastSibling();
        return layer;
    }

    /// <summary>An empty point the badge keeps on its icon's top-right corner; the badge's pop plays inside it.</summary>
    public RectTransform AddAnchor(Transform layer, RectTransform icon, float inset)
    {
        GameObject anchor = kit.Empty(icon.name + " Badge", layer);
        RectTransform rect = kit.Place(anchor.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Rect bounds = icon.rect;
        rect.position = icon.TransformPoint(new Vector3(bounds.xMax - inset, bounds.yMax - inset, 0f));
        return rect;
    }

    /// <summary>Hugs the count: the kit text's own side margins made even a single digit wide.</summary>
    public void Tighten(Transform pip, int padding)
    {
        if (pip.TryGetComponent(out HorizontalLayoutGroup row))
            row.padding = new RectOffset(padding, padding, 0, 0);
        TMP_Text label = pip.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.margin = Vector4.zero;
        if (pip.TryGetComponent(out UIPunch punch) && pip.TryGetComponent(out Image image))
            SetFlashTarget(punch, image);
    }

    private void SetFlashTarget(UIPunch punch, Image image)
    {
        SerializedObject fields = new SerializedObject(punch);
        writer.SetObject(fields, "flashTarget", image);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}

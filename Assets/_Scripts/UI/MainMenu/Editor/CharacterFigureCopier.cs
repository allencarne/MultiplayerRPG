using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Copies an existing UI character figure (shadow, body, head, eyes, hair...) and resizes the parts
/// to a whole-number pixel scale, so the pixel art stays sharp. Copying keeps each figure's own eye
/// material, which matters because the scripts recolour the material asset itself.
/// </summary>
public class CharacterFigureCopier
{
    // Measured in body-sprite pixels, taken from the old creator preview.
    private const float BodySize = 64f;
    // The head art is drawn at half the body's pixel size, so a 48-pixel head covers 24 body pixels.
    private const float HeadSize = 24f;
    private const float HeadOffsetY = 10.5f;
    private const float ShadowWidth = 18f;
    private const float ShadowHeight = 5f;
    private const float ShadowOffsetY = -16f;
    private const float WeaponOffsetX = -3f;
    private const float WeaponOffsetY = -0.5f;
    private const string ShadowName = "Shadow";
    private const string WeaponName = "Weapon";

    private readonly CharacterSelectUIElements ui;

    public CharacterFigureCopier(CharacterSelectUIElements ui) => this.ui = ui;

    /// <param name="pixelScale">UI units per body pixel. Use an even number so the head lands on whole units too.</param>
    public CharacterFigureParts Copy(CharacterFigureSource source, Transform parent, int pixelScale)
    {
        GameObject root = ui.Empty("Figure", parent);
        ui.Place(root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * BodySize * pixelScale);

        Transform headPart = TopLevelPart(source.Head.transform, source.Container);
        Transform bodyPart = TopLevelPart(source.Body.transform, source.Container);

        foreach (Transform child in source.Container)
        {
            // Name labels and other text live next to the figure in the old layout; leave them behind.
            if (child.GetComponentInChildren<TMP_Text>(true) != null) continue;

            GameObject copy = Object.Instantiate(child.gameObject, root.transform, false);
            copy.name = child.name;
            Resize(copy, child == headPart, child == bodyPart, pixelScale);
        }

        return new CharacterFigureParts(root,
            FindCopy(root, source.Head, source.Container),
            FindCopy(root, source.Body, source.Container),
            FindCopy(root, source.Hair, source.Container),
            FindCopy(root, source.Eye, source.Container));
    }

    private void Resize(GameObject part, bool isHead, bool isBody, int scale)
    {
        Vector2 centre = new Vector2(0.5f, 0.5f);
        if (isBody)
        {
            ui.Place(part, centre, Vector2.zero, Vector2.one * BodySize * scale);
            FillChildren(part);
        }
        else if (isHead)
        {
            ui.Place(part, centre, new Vector2(0f, HeadOffsetY * scale), Vector2.one * HeadSize * scale);
            FillChildren(part);
        }
        else if (part.name == ShadowName)
        {
            ui.Place(part, centre, new Vector2(0f, ShadowOffsetY * scale), new Vector2(ShadowWidth, ShadowHeight) * scale);
        }
        else if (part.name == WeaponName)
        {
            ui.Place(part, centre, new Vector2(WeaponOffsetX, WeaponOffsetY) * scale, WeaponSize(part) * scale);
        }
    }

    // Layers such as chest, legs, eyes and hair are drawn over the whole body or head sprite.
    private void FillChildren(GameObject part)
    {
        foreach (Transform child in part.transform)
        {
            ui.Stretch(child.gameObject, 0f, 0f, 0f, 0f);
        }
    }

    private Vector2 WeaponSize(GameObject part)
    {
        Image image = part.GetComponent<Image>();
        return image != null && image.sprite != null ? image.sprite.rect.size : Vector2.one * HeadSize;
    }

    private Transform TopLevelPart(Transform target, Transform container)
    {
        Transform current = target;
        while (current != null && current.parent != container) current = current.parent;
        return current;
    }

    private Image FindCopy(GameObject copyRoot, Image original, Transform container)
    {
        string path = RelativePath(original.transform, container);
        Transform found = copyRoot.transform.Find(path);
        if (found == null || !found.TryGetComponent(out Image image))
        {
            Debug.LogError($"Character Select UI Builder: could not find '{path}' in the copied figure under '{copyRoot.transform.parent.name}'.", copyRoot);
            return null;
        }
        return image;
    }

    private string RelativePath(Transform target, Transform root)
    {
        StringBuilder path = new StringBuilder(target.name);
        for (Transform current = target.parent; current != null && current != root; current = current.parent)
        {
            path.Insert(0, current.name + "/");
        }
        return path.ToString();
    }
}

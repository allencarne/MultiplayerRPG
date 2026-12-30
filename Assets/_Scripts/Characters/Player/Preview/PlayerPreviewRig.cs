using System.Collections.Generic;
using UnityEngine;

// A non-networked copy of the player's sprite layers, filmed by its own camera into a RenderTexture.
// It drives the same Animator controllers as the real player, so the preview can't drift from the game's art.
public class PlayerPreviewRig : MonoBehaviour
{
    const string IdleState = "Idle";
    const string EyeColorProperty = "_NewColor";

    [Header("Data")]
    [SerializeField] CharacterCustomizationData customizationData;

    [Header("Animation")]
    [SerializeField] CharacterAnimator characterAnimator;
    [SerializeField] Vector2 facingDirection = Vector2.down;

    [Header("Sprites")]
    [SerializeField] SpriteRenderer bodySprite;
    [SerializeField] SpriteRenderer headSprite;
    [SerializeField] SpriteRenderer hairSprite;
    [SerializeField] SpriteRenderer eyesSprite;
    [SerializeField] SpriteRenderer helmSprite;
    [SerializeField] SpriteRenderer weaponSprite;

    [Header("Camera")]
    [SerializeField] Camera previewCamera;
    [Tooltip("Texture pixels per world unit. The body is 16 PPU and the head is 2x art at half scale, so 32 keeps both crisp.")]
    [SerializeField, Min(1)] int pixelsPerUnit = 32;

    RenderTexture renderTexture;
    Material eyeMaterial;
    CharacterLook look;
    bool needsApply;
    bool isReady;

    public Texture Texture => renderTexture;

    void Awake()
    {
        if (!HasAllReferences()) return;

        // One instance per rig, so several previews can show different eye colors at once.
        eyeMaterial = eyesSprite.material;
        CreateRenderTexture();
        isReady = true;
    }

    void OnEnable() => needsApply = true;

    // Applied in Update, not OnEnable: the child Animators may not be enabled yet during our OnEnable,
    // and Animator.Play on a disabled Animator is ignored.
    void Update()
    {
        if (!needsApply || !isReady) return;
        needsApply = false;
        ApplyLook();
    }

    void OnDestroy()
    {
        ReleaseRenderTexture();
        if (eyeMaterial != null) Destroy(eyeMaterial);
    }

    void ReleaseRenderTexture()
    {
        if (previewCamera != null) previewCamera.targetTexture = null;
        if (renderTexture == null) return;
        renderTexture.Release();
        Destroy(renderTexture);
        renderTexture = null;
    }

    public void Show(CharacterLook newLook)
    {
        look = newLook;
        needsApply = true;
    }

    /// <summary>
    /// Moves the camera, for example in close on the face for a portrait. Remakes the texture only
    /// when its size changes, so read Texture again afterwards.
    /// </summary>
    /// <param name="height">The camera's centre, in world units above the character's feet.</param>
    /// <param name="orthographicSize">Half the height the camera sees, in world units.</param>
    public void SetFraming(float height, float orthographicSize)
    {
        if (!isReady) return;
        Vector3 position = previewCamera.transform.localPosition;
        position.y = height;
        previewCamera.transform.localPosition = position;

        if (Mathf.Approximately(previewCamera.orthographicSize, orthographicSize)) return;
        previewCamera.orthographicSize = Mathf.Max(0.05f, orthographicSize);
        ReleaseRenderTexture();
        CreateRenderTexture();
    }

    void ApplyLook()
    {
        if (look == null) return;

        ApplyColors();
        ApplyHead();
        ApplyWeapon();
        PlayIdle();
    }

    void ApplyColors()
    {
        bodySprite.color = look.SkinColor;
        headSprite.color = look.SkinColor;
        hairSprite.color = look.HairColor;
        eyeMaterial.SetColor(EyeColorProperty, look.EyeColor);
    }

    void ApplyHead()
    {
        int direction = GetDirectionIndex(facingDirection);
        hairSprite.sprite = GetSprite(customizationData.hairs, look.HairStyleIndex, direction);
        eyesSprite.sprite = GetSprite(customizationData.eyes, look.EyeStyleIndex, direction);
        helmSprite.sprite = GetSprite(customizationData.helms, look.HelmIndex, direction);
    }

    void ApplyWeapon()
    {
        Sprite sprite = look.Weapon != null ? look.Weapon.weaponSprite : look.WeaponSprite;
        weaponSprite.enabled = sprite != null;
        if (sprite != null) weaponSprite.sprite = sprite;
    }

    void PlayIdle()
    {
        // Matches PlayerCustomization: with no weapon item the type stays Sword, unless the look gives one (NPCs).
        WeaponType weaponType = look.Weapon != null ? look.Weapon.weaponType : look.WeaponType;
        characterAnimator.SetDirection(facingDirection);
        characterAnimator.PlayAnimation(IdleState, look.ChestIndex, look.LegsIndex, weaponType);
    }

    // Same index order as PlayerHead: Down 0, Left 1, Up 2, Right 3.
    int GetDirectionIndex(Vector2 direction)
    {
        if (direction.y > 0) return 2;
        if (direction.y < 0) return 0;
        if (direction.x < 0) return 1;
        return 3;
    }

    Sprite GetSprite(List<SpriteSet> sets, int index, int direction)
    {
        if (sets == null || index < 0 || index >= sets.Count || sets[index] == null)
        {
            Debug.LogWarning($"{name}: no sprite set at index {index} in {customizationData.name}.");
            return null;
        }

        Sprite[] sprites = sets[index].sprites;
        return direction < sprites.Length ? sprites[direction] : null;
    }

    void CreateRenderTexture()
    {
        int size = Mathf.Max(1, Mathf.RoundToInt(previewCamera.orthographicSize * 2f * pixelsPerUnit));
        renderTexture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32)
        {
            name = $"{name} Preview",
            filterMode = FilterMode.Point
        };
        renderTexture.Create();

        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = Color.clear;
        previewCamera.targetTexture = renderTexture;
    }

    bool HasAllReferences()
    {
        bool hasAll = customizationData && characterAnimator && bodySprite && headSprite && hairSprite
            && eyesSprite && helmSprite && weaponSprite && previewCamera;

        if (!hasAll) Debug.LogError($"{name}: PlayerPreviewRig is missing a reference. Check every field in the Inspector.");
        return hasAll;
    }
}

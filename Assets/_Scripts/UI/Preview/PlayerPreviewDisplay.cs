using UnityEngine;
using UnityEngine.UI;

// Puts a PlayerPreviewRig's picture into this RawImage. The rig is created the first time
// something is shown, far from the level, and only runs while this UI is visible.
[RequireComponent(typeof(RawImage))]
public class PlayerPreviewDisplay : MonoBehaviour
{
    [SerializeField] PlayerPreviewRig rigPrefab;
    [Tooltip("Where this preview's rig lives in the world. Give each preview in a scene its own spot, far from the level and at least 20 units from other previews.")]
    [SerializeField] Vector3 rigWorldPosition = new Vector3(-10000f, -10000f, 0f);

    [Header("Framing")]
    [Tooltip("Off: the rig's own camera, showing the whole body. On: the values below, such as a close-up of the face for a portrait.")]
    [SerializeField] bool overridesFraming;
    [Tooltip("The camera's centre, in world units above the feet. The head sits at about 1.65.")]
    [SerializeField] float cameraHeight = 1.6f;
    [Tooltip("Half the height the camera sees, in world units. The texture is this x 2 x the rig's pixels per unit, so pick a size that matches the image's pixels to keep the pixel art crisp.")]
    [SerializeField, Min(0.05f)] float orthographicSize = 0.625f;

    RawImage rawImage;
    PlayerPreviewRig rig;
    bool isShowing;

    // A RawImage with no texture draws a white box, so stay hidden until there's something to show.
    void Awake()
    {
        if (!isShowing) GetRawImage().enabled = false;
    }

    void OnEnable() => SetRigActive(isShowing);
    void OnDisable() => SetRigActive(false);

    void OnDestroy()
    {
        if (rig != null) Destroy(rig.gameObject);
    }

    public void Show(CharacterLook look)
    {
        if (look == null)
        {
            Hide();
            return;
        }
        if (!TryCreateRig()) return;

        isShowing = true;
        GetRawImage().enabled = true;
        ApplyFraming();
        rig.Show(look);
        SetRigActive(isActiveAndEnabled);
    }

    public void Hide()
    {
        isShowing = false;
        GetRawImage().enabled = false;
        SetRigActive(false);
    }

    bool TryCreateRig()
    {
        if (rig != null) return true;

        if (rigPrefab == null)
        {
            Debug.LogError($"{name}: PlayerPreviewDisplay has no Rig Prefab assigned.");
            return false;
        }

        rig = Instantiate(rigPrefab, rigWorldPosition, Quaternion.identity);
        rig.name = $"{rigPrefab.name} ({name})";
        GetRawImage().texture = rig.Texture;
        return true;
    }

    // Applied on every Show, so framing tweaked in the Inspector during Play Mode shows on the next opening.
    void ApplyFraming()
    {
        if (!overridesFraming) return;
        rig.SetFraming(cameraHeight, orthographicSize);
        GetRawImage().texture = rig.Texture;
    }

    void SetRigActive(bool isActive)
    {
        if (rig != null) rig.gameObject.SetActive(isActive);
    }

    // Looked up lazily: another component's OnEnable can call Show before our Awake runs.
    RawImage GetRawImage()
    {
        if (rawImage == null) rawImage = GetComponent<RawImage>();
        return rawImage;
    }
}

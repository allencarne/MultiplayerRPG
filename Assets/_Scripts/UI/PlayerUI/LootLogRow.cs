using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One line of the loot log, drawn like a bag slot: the item's icon on its rarity background with its
/// quality border, red when the player can't use it, the required level (equipment) or stack count in
/// the corner, and the item's name in its rarity colour. It glides to its place in the stack, so lines
/// never jump when others arrive or leave.
/// </summary>
/// <remarks>
/// The entrance and exit are played by the UIAppear on the Content child. The root only moves between
/// places, because UIAppear would fight a second script moving the same object.
/// </remarks>
public class LootLogRow : MonoBehaviour
{
    // Critically damped, so a line settles into its place without bouncing past it.
    private const float GlideFrequency = 4f;
    private const float GlideDamping = 1f;

    [SerializeField] private Image icon;
    [SerializeField] private Image rarityBackground;
    [SerializeField] private Image qualityBorder;
    [SerializeField] private TMP_Text nameText;
    [Tooltip("Required level for equipment, stack count for everything else, as in the bags.")]
    [SerializeField] private TMP_Text cornerText;
    [Tooltip("On the Content child: plays the slide in and the fade out.")]
    [SerializeField] private UIAppear appear;

    private readonly UISpring glide = new UISpring();
    private RectTransform rect;
    private float targetY;
    private bool isLeaving;

    public float ExpiresAt { get; private set; }
    public bool IsLeaving => isLeaving;

    /// <summary>True once the fade out has finished, so the log can reuse this row.</summary>
    public bool HasLeft => isLeaving && (appear == null || !appear.gameObject.activeSelf);

    private void Awake()
    {
        rect = (RectTransform)transform;
        if (appear == null) Debug.LogWarning($"{name}: LootLogRow has no UIAppear, so lines won't animate.", this);
    }

    /// <param name="isUsable">False tints the icon with the theme's Warning colour, as the bags do for items the player can't use yet.</param>
    /// <param name="levelColor">Colour of the required level on equipment (upgrade, downgrade or same).</param>
    /// <param name="theme">The local player's UI theme, passed in by the log so rows need no setup of their own.</param>
    public void Show(InventorySlotData data, bool isUsable, Color levelColor, UITheme theme, float expiresAt)
    {
        ExpiresAt = expiresAt;
        isLeaving = false;
        ShowItem(data, isUsable, theme);
        ShowCorner(data, levelColor, theme);
        gameObject.SetActive(true);
        if (appear != null) appear.gameObject.SetActive(true); // Plays the entrance (UIAppear.OnEnable).
    }

    public void Leave()
    {
        if (isLeaving) return;
        isLeaving = true;
        if (appear != null) appear.Hide();
    }

    /// <summary>Jumps straight to a height in the stack, for a line that has just arrived.</summary>
    public void PlaceAt(float y)
    {
        targetY = y;
        glide.Snap(y);
        ApplyHeight(y);
    }

    /// <summary>Glides to a height in the stack.</summary>
    public void MoveTo(float y)
    {
        targetY = y;
        enabled = true; // Update turns it off again once the line has settled.
    }

    private void Update()
    {
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        bool isMoving = glide.Step(targetY, GlideFrequency, GlideDamping, deltaTime);
        ApplyHeight(glide.Value);
        if (!isMoving) enabled = false;
    }

    private void ApplyHeight(float y)
    {
        if (rect == null) rect = (RectTransform)transform;
        // Whole pixels, so the pixel font and icons never sit between pixels while gliding.
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, Mathf.Round(y));
    }

    private void ShowItem(InventorySlotData data, bool isUsable, UITheme theme)
    {
        Item item = data.item;
        Color rarityColor = theme.Items.GetRarityColor(data.rarity);
        if (icon != null)
        {
            icon.sprite = item.Icon;
            // White = no tint, so the icon shows as drawn.
            icon.color = isUsable ? Color.white : theme.GetTextColor(UITextColorRole.Warning);
        }
        if (rarityBackground != null) rarityBackground.color = rarityColor;
        if (qualityBorder != null) qualityBorder.color = theme.Items.GetQualityColor(data.quality);
        if (nameText == null) return;
        nameText.text = item.ITEM_NAME;
        nameText.color = rarityColor;
    }

    private void ShowCorner(InventorySlotData data, Color levelColor, UITheme theme)
    {
        if (cornerText == null) return;
        if (data.item is Equipment equipment)
        {
            cornerText.text = equipment.LevelRequirement.ToString();
            cornerText.color = levelColor;
            return;
        }
        cornerText.text = data.quantity > 1 ? data.quantity.ToString() : string.Empty;
        cornerText.color = theme.GetTextColor(UITextColorRole.Primary);
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The potion or food slot on the skill bar: the item with its rarity and quality colours, how many are
/// left, and the same cooldown sweep and countdown as the skills.
/// </summary>
public class ConsumableSlotView : MonoBehaviour
{
    [SerializeField] private ConsumableSlotType slotType;

    [Header("Parts")]
    [SerializeField] private Image icon;
    [Tooltip("Tinted with the item's rarity colour.")]
    [SerializeField] private Image rarityBackground;
    [Tooltip("Tinted with the item's quality colour.")]
    [SerializeField] private Image quality;
    [SerializeField] private TMP_Text amountLabel;
    [Tooltip("A Filled, Radial 360 image over the icon. Its fill is the cooldown left.")]
    [SerializeField] private Image cooldownSweep;
    [SerializeField] private TMP_Text cooldownLabel;
    [Tooltip("Optional. Bounces when used and flashes when ready again.")]
    [SerializeField] private UIPunch punch;

    private SkillSlotStyle style;
    private CooldownText cooldownText;
    private bool hasItem;
    private bool hasRendered;
    private bool isCooldownShown;

    public ConsumableSlotType SlotType => slotType;

    private void Awake()
    {
        if (icon == null || cooldownSweep == null || cooldownLabel == null)
            Debug.LogError($"{name}: ConsumableSlotView is missing its icon, cooldown sweep or cooldown label.", this);
    }

    public void Setup(SkillSlotStyle slotStyle)
    {
        style = slotStyle;
        cooldownText = new CooldownText(style.TenthsBelowSeconds);
    }

    /// <summary>Shows what's in the slot. Called when the slots change, not every frame.</summary>
    /// <param name="itemColors">Rarity and quality colours from the bar's UI theme.</param>
    public void ShowItem(InventorySlotData data, UIItemPalette itemColors)
    {
        hasItem = data != null && data.item != null;
        SetEnabled(icon, hasItem);
        SetEnabled(rarityBackground, hasItem);
        SetEnabled(quality, hasItem);
        if (amountLabel != null) amountLabel.text = hasItem && data.quantity > 1 ? data.quantity.ToString() : string.Empty;
        if (!hasItem) return;

        icon.sprite = data.item.Icon;
        if (itemColors == null) return;
        if (rarityBackground != null) rarityBackground.color = itemColors.GetRarityColor(data.rarity);
        if (quality != null) quality.color = itemColors.GetQualityColor(data.quality);
    }

    /// <summary>Called every frame with the cooldown left; flashes on the frame it reaches zero.</summary>
    public void RenderCooldown(float secondsLeft, float duration)
    {
        if (style == null || cooldownSweep == null || cooldownLabel == null) return;
        bool showsCooldown = secondsLeft > 0f && duration > 0f;
        bool isFirstRender = !hasRendered;
        hasRendered = true;
        if (!showsCooldown)
        {
            if (isCooldownShown || isFirstRender) EndCooldown(isCooldownShown);
            return;
        }

        if (!isCooldownShown) BeginCooldown();
        cooldownSweep.fillAmount = Mathf.Clamp01(secondsLeft / duration);
        cooldownLabel.text = cooldownText.Format(secondsLeft);
    }

    public void PlayUsed()
    {
        if (punch != null && style != null) punch.Play(style.CastPunchScale);
    }

    private void BeginCooldown()
    {
        isCooldownShown = true;
        cooldownSweep.enabled = true;
        cooldownSweep.color = style.CooldownSweep;
        cooldownLabel.color = style.CooldownTextFor(CooldownTrend.Normal);
    }

    private void EndCooldown(bool wasRunning)
    {
        isCooldownShown = false;
        cooldownSweep.enabled = false;
        cooldownLabel.text = string.Empty;
        if (wasRunning && hasItem && punch != null) punch.Flash(style.ReadyFlash, style.ReadyPunchScale);
    }

    private void SetEnabled(Image image, bool isEnabled)
    {
        if (image != null) image.enabled = isEnabled;
    }
}

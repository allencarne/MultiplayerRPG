using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One icon in the status bar. One generic prefab for every effect; the definition supplies the sprite.
public class StatusEffectIconUI : MonoBehaviour
{
    [SerializeField] Image iconImage;
    [SerializeField] Image fillImage;
    [SerializeField] TextMeshProUGUI stackText;

    double endTime;
    float duration;

    void Awake()
    {
        if (iconImage == null || fillImage == null || stackText == null)
            Debug.LogError($"{name}: StatusEffectIconUI is missing an Image or text reference.");
    }

    public void Show(StatusEffectDefinition definition, StatusEffectNetEntry entry)
    {
        iconImage.sprite = definition.Icon;
        stackText.text = entry.Stacks > 1 ? entry.Stacks.ToString() : string.Empty;
        endTime = entry.EndTime;
        duration = entry.Duration;
        gameObject.SetActive(true);
    }

    // Same direction as the old StatusEffects fill: 0 when applied, 1 when it runs out.
    public void UpdateFill(double now)
    {
        if (endTime <= 0d || duration <= 0f)
        {
            fillImage.fillAmount = 0f;
            return;
        }

        float remaining = (float)(endTime - now);
        fillImage.fillAmount = 1f - Mathf.Clamp01(remaining / duration);
    }
}

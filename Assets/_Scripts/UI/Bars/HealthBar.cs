using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : NetworkBehaviour
{
    [Header("Combat Border")]
    [SerializeField] Image borderImage;
    [Tooltip("Border colours come from the current theme's Bars palette.")]
    [SerializeField] private UIThemeSettings themeSettings;

    [SerializeField] CharacterStats stats;
    [SerializeField] CharacterCombat combat;
    [SerializeField] Image healthBar;
    [SerializeField] Image healthBar_Back;

    float lerpSpeed = 5f;
    Coroutine lerpCoroutine;

    // Used only when themeSettings is not assigned, so the bar still draws.
    private readonly UIBarPalette fallbackColors = new UIBarPalette();

    private UIBarPalette BarColors =>
        themeSettings != null && themeSettings.CurrentTheme != null ? themeSettings.CurrentTheme.Bars : fallbackColors;

    public override void OnNetworkSpawn()
    {
        stats.net_CurrentHealth.OnValueChanged += OnHealthChanged;
        stats.net_TotalHealth.OnValueChanged += OnHealthChanged;
        UpdateHealthBar();

        if (themeSettings != null) themeSettings.ThemeChanged += HandleThemeChanged;
        else Debug.LogWarning($"{name}: HealthBar has no UIThemeSettings assigned; using default bar colours.", this);

        if (combat != null)
        {
            combat.OnCombatStateChanged.AddListener(HandleCombatStateChanged);
            UpdateBorderColor(combat.InCombat.Value);
        }
        else
        {
            UpdateBorderColor(false);
        }
    }

    public override void OnNetworkDespawn()
    {
        stats.net_CurrentHealth.OnValueChanged -= OnHealthChanged;
        stats.net_TotalHealth.OnValueChanged -= OnHealthChanged;
        if (themeSettings != null) themeSettings.ThemeChanged -= HandleThemeChanged;

        if (combat != null)
        {
            combat.OnCombatStateChanged.RemoveListener(HandleCombatStateChanged);
        }

        if (lerpCoroutine != null) StopCoroutine(lerpCoroutine);
    }

    // Regen moved to NaturalRegeneration: this bar only draws.
    void OnHealthChanged(float oldValue, float newValue) => UpdateHealthBar();

    void HandleCombatStateChanged(bool inCombat) => UpdateBorderColor(inCombat);

    void HandleThemeChanged(UITheme theme) => UpdateBorderColor(combat != null && combat.InCombat.Value);

    public void UpdateHealthBar()
    {
        float maxHealth = stats.net_TotalHealth.Value;
        float currentHealth = stats.net_CurrentHealth.Value;

        if (maxHealth <= 0) return;

        float fill = currentHealth / maxHealth;
        healthBar.fillAmount = fill;

        if (!gameObject.activeInHierarchy) return;

        if (lerpCoroutine != null) StopCoroutine(lerpCoroutine);
        lerpCoroutine = StartCoroutine(LerpHealthBarBack(fill));
    }

    IEnumerator LerpHealthBarBack(float targetFillAmount)
    {
        float currentFillAmount = healthBar_Back.fillAmount;

        while (!Mathf.Approximately(currentFillAmount, targetFillAmount))
        {
            currentFillAmount = Mathf.Lerp(currentFillAmount, targetFillAmount, lerpSpeed * Time.deltaTime);
            healthBar_Back.fillAmount = currentFillAmount;
            yield return null;
        }
    }

    void UpdateBorderColor(bool inCombat)
    {
        if (borderImage == null) return;
        UIBarPalette colors = BarColors;
        borderImage.color = inCombat ? colors.HealthBorderInCombat : colors.HealthBorderCalm;
    }
}

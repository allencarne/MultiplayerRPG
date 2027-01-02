using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class PatienceBar : NetworkBehaviour
{
    public NetworkVariable<float> Patience = new(writePerm: NetworkVariableWritePermission.Server);
    [SerializeField] Image patienceBarFill;
    [SerializeField] Enemy enemy;
    [SerializeField] NPC npc;

    [Tooltip("Patience colours come from the current theme's Bars palette.")]
    [SerializeField] private UIThemeSettings themeSettings;

    // Used only when themeSettings is not assigned, so the bar still draws.
    private readonly UIBarPalette fallbackColors = new UIBarPalette();

    private UIBarPalette BarColors =>
        themeSettings != null && themeSettings.CurrentTheme != null ? themeSettings.CurrentTheme.Bars : fallbackColors;

    public override void OnNetworkSpawn()
    {
        Patience.OnValueChanged += OnPatienceChanged;
        UpdatePatienceBar(Patience.Value);
    }

    public override void OnNetworkDespawn()
    {
        Patience.OnValueChanged -= OnPatienceChanged;
    }

    private void OnPatienceChanged(float oldValue, float newValue)
    {
        UpdatePatienceBar(newValue);
    }

    public void UpdatePatienceBar(float patience)
    {
        float totalPatience = 0f;

        if (enemy != null)
        {
            totalPatience = enemy.Data.TotalPatience;
        }

        if (npc != null)
        {
            totalPatience = npc.Data.TotalPatience;
        }

        float fillAmount = Mathf.Clamp01(patience / totalPatience);
        patienceBarFill.fillAmount = fillAmount;

        UIBarPalette colors = BarColors;
        // A full bar means the enemy gave up and is walking home; 0.99 allows for float error.
        if (fillAmount >= 0.99f)
        {
            patienceBarFill.color = colors.PatienceResetting;
        }
        else
        {
            patienceBarFill.color = Color.Lerp(colors.PatienceLow, colors.PatienceHigh, fillAmount);
        }
    }
}
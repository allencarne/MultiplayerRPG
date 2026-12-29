using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class ManaBar : NetworkBehaviour
{
    [Header("Stats")]
    [SerializeField] PlayerStats stats;

    [Header("UI")]
    [SerializeField] Image manaBar;
    [SerializeField] Image manaBar_Back;

    [Header("Variables")]
    float lerpSpeed = 5f;
    Coroutine lerpCoroutine;

    public override void OnNetworkSpawn()
    {
        stats.net_CurrentMana.OnValueChanged+= OnManaChanged;
        stats.net_BaseMana.OnValueChanged += OnMaxManaChanged;
        UpdateManaBar(stats.TotalMana, stats.net_CurrentMana.Value);
    }

    public override void OnNetworkDespawn()
    {
        stats.net_CurrentMana.OnValueChanged -= OnManaChanged;
        stats.net_BaseMana.OnValueChanged -= OnMaxManaChanged;

        if (lerpCoroutine != null) StopCoroutine(lerpCoroutine);
    }

    public void SpendMana(float amount)
    {
        if (IsServer)
        {
            if (stats.net_CurrentMana.Value >= amount)
                stats.net_CurrentMana.Value -= amount;
        }
        else
        {
            SpendManaServerRpc(amount);
        }
    }

    [ServerRpc]
    void SpendManaServerRpc(float amount)
    {
        if (stats.net_CurrentMana.Value >= amount)
            stats.net_CurrentMana.Value -= amount;
    }

    // Regen moved to NaturalRegeneration: this bar only draws.
    void OnManaChanged(float oldValue, float newValue) => UpdateManaBar(stats.TotalMana, newValue);

    void UpdateManaBar(float maxMana, float currentMana)
    {
        if (maxMana <= 0) return;
        manaBar.fillAmount = currentMana / maxMana;

        if (lerpCoroutine != null)
        {
            StopCoroutine(lerpCoroutine);
        }

        lerpCoroutine = StartCoroutine(LerpManaBar(currentMana / maxMana));
    }

    IEnumerator LerpManaBar(float targetFillAmount)
    {
        float currentFillAmount = manaBar_Back.fillAmount;

        while (!Mathf.Approximately(currentFillAmount, targetFillAmount))
        {
            currentFillAmount = Mathf.Lerp(currentFillAmount, targetFillAmount, lerpSpeed * Time.deltaTime);
            manaBar_Back.fillAmount = currentFillAmount;
            yield return null;
        }
    }

    void OnMaxManaChanged(float oldValue, float newValue)
    {
        UpdateManaBar(newValue, stats.net_CurrentMana.Value);
    }
}

using UnityEngine;

/// <summary>
/// Tints a dropped item's glow and particles with its rarity colour from the local player's UI theme,
/// so loot on the ground matches the rarity colours in the bags. Display only: rarity itself is synced.
/// </summary>
public class ItemLight : ThemedElement
{
    // Item
    [SerializeField] ItemStatGenerator generator;
    [SerializeField] ItemPickup item;

    // Light
    [SerializeField] SpriteRenderer itemLight;
    [SerializeField] SpriteRenderer itemLight2;
    [SerializeField] ParticleSystem particles;

    protected override void OnEnable()
    {
        generator.net_ItemRarity.OnValueChanged += OnRarityChanged;
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        generator.net_ItemRarity.OnValueChanged -= OnRarityChanged;
    }

    private void Start()
    {
        ApplyRarityVisuals(generator.net_ItemRarity.Value);
    }

    protected override void ApplyTheme(UITheme theme) => ApplyRarityVisuals(generator.net_ItemRarity.Value);

    private void OnRarityChanged(ItemRarity previous, ItemRarity current)
    {
        ApplyRarityVisuals(current);
    }

    private void ApplyRarityVisuals(ItemRarity rarity)
    {
        if (Theme == null) return;
        Color color = Theme.Items.GetRarityColor(rarity);

        itemLight.color = color;
        itemLight2.color = color;

        ParticleSystem.MainModule main = particles.main;
        main.startColor = color;

        Color light1 = itemLight.color;
        light1.a = .50f;
        itemLight.color = light1;

        Color light2 = itemLight2.color;
        light2.a = .15f;
        itemLight2.color = light2;
    }
}

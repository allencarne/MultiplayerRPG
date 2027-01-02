using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Other players on a map, as dots in the icon set's ally colour. Reads Netcode's list of the player
/// objects this machine knows about, so it shows the players within their visibility range (the same
/// players you could see in the world). Nothing extra is sent over the network.
/// </summary>
public class MapAllyLayer : MonoBehaviour
{
    [Tooltip("Copied for every other player. Kept turned off.")]
    [SerializeField] private Image allyTemplate;

    private readonly List<Image> pool = new List<Image>();
    private MapDefinition definition;
    private Sprite sprite;
    // Set from the icon set (the theme's Map.Ally) in Show; white until then.
    private Color color = Color.white;
    private int shownCount;

    public void Show(MapDefinition map, MapIconSet icons)
    {
        definition = map;
        if (icons == null) return;
        sprite = icons.AllyIcon;
        color = icons.AllyColor;
        foreach (Image dot in pool) Style(dot);
    }

    private void LateUpdate()
    {
        int count = 0;
        NetworkManager network = NetworkManager.Singleton;
        if (definition != null && allyTemplate != null && network != null && network.IsListening && network.SpawnManager != null)
        {
            IReadOnlyList<NetworkObject> players = network.SpawnManager.PlayerObjects;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkObject player = players[i];
                if (player == null || player.OwnerClientId == network.LocalClientId) continue;
                Vector2 position = player.transform.position;
                if (!definition.WorldBounds.Contains(position)) continue;
                Place(Take(count++), definition.WorldToNormalized(position));
            }
        }
        for (int i = count; i < shownCount; i++) pool[i].gameObject.SetActive(false);
        shownCount = count;
    }

    private void Place(Image dot, Vector2 normalized)
    {
        RectTransform rect = dot.rectTransform;
        rect.anchorMin = normalized;
        rect.anchorMax = normalized;
        rect.anchoredPosition = Vector2.zero;
        if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
    }

    private Image Take(int index)
    {
        if (index < pool.Count) return pool[index];
        Image created = Instantiate(allyTemplate, transform);
        created.name = "Ally";
        Style(created);
        pool.Add(created);
        return created;
    }

    private void Style(Image dot)
    {
        if (sprite != null) dot.sprite = sprite;
        dot.color = color;
    }
}

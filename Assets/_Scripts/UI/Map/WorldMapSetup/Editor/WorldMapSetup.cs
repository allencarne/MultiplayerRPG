using UnityEngine;

/// <summary>
/// One-time setup for the new world map. Make one (Create > Scriptable Objects > Map > World Map Setup),
/// press Build in its Inspector, check the map in Play Mode, then delete this asset and the
/// WorldMapSetup folder. The generated icons and icon set stay.
/// </summary>
[CreateAssetMenu(fileName = "World Map Setup", menuName = "Scriptable Objects/Map/World Map Setup")]
public class WorldMapSetup : ScriptableObject
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private UIThemeSettings themeSettings;
    [SerializeField] private QuestList questList;

    public GameObject PlayerPrefab => playerPrefab;
    public UIThemeSettings ThemeSettings => themeSettings;
    public QuestList QuestList => questList;

    /// <summary>Fills empty fields with the project's only asset of each kind, where there is one.</summary>
    public void FillBlanks(GameObject foundPrefab, UIThemeSettings foundSettings, QuestList foundQuests)
    {
        if (playerPrefab == null) playerPrefab = foundPrefab;
        if (themeSettings == null) themeSettings = foundSettings;
        if (questList == null) questList = foundQuests;
    }
}

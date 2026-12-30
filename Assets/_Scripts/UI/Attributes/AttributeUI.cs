using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Attribute panel: the character's name, level and class, the points left to spend, and one
/// row per stat. While open it refreshes a few times a second, because gear and buffs change
/// totals without one single event to listen to.
/// </summary>
public class AttributeUI : MonoBehaviour
{
    private const float RefreshInterval = 0.25f;

    [Header("Components")]
    [SerializeField] PlayerStats stats;
    [SerializeField] AttributePoints attributePoints;

    [Header("References")]
    [Tooltip("One per PlayerClass, in the same order as the enum.")]
    [SerializeField] Sprite[] spr_ClassIcons;

    [Header("Character")]
    [SerializeField] TextMeshProUGUI txt_PlayerName;
    [SerializeField] TextMeshProUGUI txt_PlayerLevel;
    [SerializeField] TextMeshProUGUI txt_PlayerClass;
    [SerializeField] Image img_classIcon;
    [SerializeField] TextMeshProUGUI txt_PlayerAP;
    [Tooltip("Pulses the points text while there are points left to spend. Optional.")]
    [SerializeField] UIPulse pointsPulse;

    [Header("Stats")]
    [SerializeField] StatRowUI[] rows = new StatRowUI[0];

    private readonly StatValueFormatter formatter = new StatValueFormatter();
    private FixedString32Bytes shownName;
    private PlayerStats.PlayerClass shownClass = (PlayerStats.PlayerClass)(-1);
    private float nextRefreshTime;
    private bool isReady;

    private void Awake()
    {
        isReady = stats != null && attributePoints != null && txt_PlayerName != null && txt_PlayerLevel != null
            && txt_PlayerClass != null && img_classIcon != null && txt_PlayerAP != null;
        if (!isReady) Debug.LogError($"{name}: AttributeUI is missing its PlayerStats, AttributePoints or a header text.", this);
    }

    private void OnEnable()
    {
        if (!isReady) return;
        attributePoints.PointsChanged += RefreshSoon;
        // The first refresh waits for Update: rows show and hide their -/+ buttons, and Unity refuses
        // SetActive while this panel is still being enabled.
        nextRefreshTime = 0f;
        shownName = default;
        shownClass = (PlayerStats.PlayerClass)(-1);
    }

    private void OnDisable()
    {
        if (!isReady) return;
        attributePoints.PointsChanged -= RefreshSoon;
    }

    private void Update()
    {
        if (!isReady || Time.unscaledTime < nextRefreshTime) return;
        nextRefreshTime = Time.unscaledTime + RefreshInterval;
        RefreshCharacter();
        foreach (StatRowUI row in rows)
        {
            if (row != null) row.Refresh(stats, formatter);
        }
    }

    private void RefreshSoon() => nextRefreshTime = 0f;

    private void RefreshCharacter()
    {
        // Only rebuild strings that changed, so an open panel doesn't make garbage every refresh.
        if (!stats.net_playerName.Value.Equals(shownName))
        {
            shownName = stats.net_playerName.Value;
            txt_PlayerName.text = shownName.ToString();
        }
        if (stats.playerClass != shownClass)
        {
            shownClass = stats.playerClass;
            txt_PlayerClass.text = shownClass.ToString();
            img_classIcon.sprite = GetClassIcon(shownClass);
        }

        txt_PlayerLevel.SetText("Lv {0}", stats.PlayerLevel.Value);

        RefreshPoints();
    }

    // "3 to spend" pulses until every point is assigned, then it says to press Apply (which glows).
    private void RefreshPoints()
    {
        bool hasPoints = attributePoints.IsSpending;
        if (txt_PlayerAP.gameObject.activeSelf != hasPoints) txt_PlayerAP.gameObject.SetActive(hasPoints);
        if (!hasPoints) return;

        int remaining = attributePoints.RemainingPoints;
        if (remaining > 0) txt_PlayerAP.SetText("{0} to spend", remaining);
        else txt_PlayerAP.SetText("Press Apply");
        if (pointsPulse != null && pointsPulse.enabled != remaining > 0) pointsPulse.enabled = remaining > 0;
    }

    private Sprite GetClassIcon(PlayerStats.PlayerClass playerClass)
    {
        int index = (int)playerClass;
        if (spr_ClassIcons != null && index >= 0 && index < spr_ClassIcons.Length) return spr_ClassIcons[index];
        Debug.LogWarning($"{name}: no class icon for {playerClass}.", this);
        return null;
    }
}

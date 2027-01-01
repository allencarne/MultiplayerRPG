using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Experience and level-ups: the server adds experience, levels the player up, and carries the
/// leftover into the next level.
/// </summary>
/// <remarks>The HUD's experience bar is ExperienceBarView, which reads the same stats.</remarks>
public class PlayerExperience : NetworkBehaviour
{
    [Header("Components")]
    [SerializeField] PlayerStats stats;
    bool statsInitialized;

    [Header("UI")]
    [SerializeField] TextMeshProUGUI levelText;

    [Header("Events")]
    public UnityEvent<float> OnEXPGained;
    public UnityEvent OnEXP;
    public UnityEvent OnLevelUp;

    public override void OnNetworkSpawn()
    {
        stats.RequiredExperience.OnValueChanged += OnReqExperienceChanged;
        stats.CurrentExperience.OnValueChanged += OnExperienceChanged;
        stats.PlayerLevel.OnValueChanged += OnLevelChanged;

        // Display the player's current level when they first spawn.
        levelText.text = stats.PlayerLevel.Value.ToString();

        // Level-ups wait until the requirement is known, or any experience would look like enough.
        if (stats.RequiredExperience.Value > 0) statsInitialized = true;
    }

    private void OnDisable()
    {
        stats.RequiredExperience.OnValueChanged -= OnReqExperienceChanged;
        stats.CurrentExperience.OnValueChanged -= OnExperienceChanged;
        stats.PlayerLevel.OnValueChanged -= OnLevelChanged;
    }

    private void Update()
    {
        // Only allow the owner of this player object to run this code.
        if (!IsOwner) return;

        // FOR TESTING
        if (Input.GetKeyDown(KeyCode.F3))
        {
            IncreaseEXP(1);
        }

        // FOR TESTING
        if (Input.GetKeyDown(KeyCode.F4))
        {
            IncreaseEXP(10);
        }

        // FOR TESTING
        if (Input.GetKeyDown(KeyCode.F5))
        {
            IncreaseEXP(50);
        }
    }

    public void Initialize()
    {
        if (IsServer)
        {
            // Calculate the amount of experience required for the current level.
            stats.RequiredExperience.Value = CalculateRequiredXp();
        }
        else
        {
            // Ask the server to calculate the amount of experience required for the current level.
            CalculateServerRPC();
        }
    }

    [ServerRpc]
    void CalculateServerRPC()
    {
        stats.RequiredExperience.Value = CalculateRequiredXp();
    }

    int CalculateRequiredXp() => stats.ScalingData.CalculateRequiredXp(stats.PlayerLevel.Value);

    public void IncreaseEXP(float xpGained)
    {
        if (IsServer)
        {
            // Directly add experience.
            stats.CurrentExperience.Value += xpGained;
        }
        else
        {
            // Ask the server to add the experience.
            IncreaseEXPServerRPC(xpGained);
        }

        // Notify listeners how much experience was earned.
        OnEXPGained?.Invoke(xpGained);

        // Notify listeners that experience changed.
        OnEXP?.Invoke();
    }

    [ServerRpc]
    void IncreaseEXPServerRPC(float xpGained)
    {
        stats.CurrentExperience.Value += xpGained;
    }

    void LevelUp()
    {
        // Increase the player's level by one.
        stats.PlayerLevel.Value++;

        // Award an attribute point.
        stats.IncreaseAttribuePoints();

        // Fully heal the player (100% heal).
        stats.GiveHeal(100, HealType.Percentage);

        // Carry any leftover experience into the next level.
        stats.CurrentExperience.Value = Mathf.RoundToInt(stats.CurrentExperience.Value - stats.RequiredExperience.Value);

        // Calculate how much experience is needed for the next level.
        stats.RequiredExperience.Value = CalculateRequiredXp();

        // Notify any listeners that the player leveled up.
        OnLevelUp?.Invoke();
    }

    void OnReqExperienceChanged(float oldValue, float newValue)
    {
        // Refresh the displayed level.
        levelText.text = stats.PlayerLevel.Value.ToString();

        // The requirement is known now, so level-ups can happen.
        statsInitialized = true;
    }

    void OnExperienceChanged(float oldValue, float newValue)
    {
        // Ignore experience changes until the requirement is known.
        if (!statsInitialized) return;

        // Check if we've reached enough experience to level up.
        if (stats.CurrentExperience.Value >= stats.RequiredExperience.Value && IsServer)
        {
            LevelUp();
        }
    }

    void OnLevelChanged(int oldValue, int newValue)
    {
        if (IsOwner && oldValue > 0) stats.ScalingData.ApplyLevelUpGains(stats, newValue);
    }
}
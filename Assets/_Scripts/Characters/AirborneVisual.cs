using UnityEngine;

// Lifts the sprites while the character is Airborne (Knock Up). Runs on every machine from
// the synced control flags, so it needs no messages of its own.
public class AirborneVisual : MonoBehaviour
{
    [SerializeField] StatusEffectController statusEffects;
    [SerializeField] Transform[] raisedParts = new Transform[0];
    [SerializeField] float height = 1f;
    [Tooltip("Optional: the health bar canvas. Lifted less, so it stays readable.")]
    [SerializeField] Transform worldUi;
    [SerializeField] float worldUiHeight = 0.2f;

    bool isRaised;

    void Awake()
    {
        if (statusEffects == null) statusEffects = GetComponent<StatusEffectController>();
    }

    void OnEnable()
    {
        if (statusEffects == null)
        {
            Debug.LogWarning($"{name}: AirborneVisual has no StatusEffectController, so Knock Up won't lift the sprites.");
            return;
        }
        statusEffects.ControlChanged += HandleControlChanged;
    }

    void OnDisable()
    {
        if (statusEffects != null) statusEffects.ControlChanged -= HandleControlChanged;
        SetRaised(false);
    }

    void HandleControlChanged(StatusControl oldFlags, StatusControl newFlags)
    {
        SetRaised((newFlags & StatusControl.Airborne) != 0);
    }

    void SetRaised(bool raised)
    {
        if (raised == isRaised) return;
        isRaised = raised;

        float direction = raised ? 1f : -1f;
        foreach (Transform part in raisedParts)
        {
            if (part != null) part.position += Vector3.up * (height * direction);
        }
        if (worldUi != null) worldUi.position += Vector3.up * (worldUiHeight * direction);
    }
}

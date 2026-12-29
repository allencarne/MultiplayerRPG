using UnityEngine;

// While the character has the Phasing flag (the Phase effect), its Rigidbody ignores the
// obstacle layers, so a skill can carry it through or over a wall. Add Phase to a skill for the
// length of the leap, and make sure the leap ends clear of walls: if Phase ends while the
// character is inside a wall, it gets stuck.
public class WallPhasing : MonoBehaviour
{
    [Tooltip("Found on this GameObject if left empty.")]
    [SerializeField] StateMachine stateMachine;
    [Tooltip("The layers walls are on (Obstacle). If set to Nothing, uses the StateMachine's Pathfinding Obstacle Layer Mask.")]
    [SerializeField] LayerMask wallLayers;

    StatusEffectController statusEffects;
    Rigidbody2D body;
    int wallMask;

    void Awake()
    {
        if (stateMachine == null) stateMachine = GetComponent<StateMachine>();
    }

    void OnEnable()
    {
        if (!TryCacheReferences())
        {
            enabled = false;
            return;
        }

        statusEffects.ControlChanged += HandleControlChanged;
        SetPhasing(statusEffects.Has(StatusControl.Phasing));
    }

    void OnDisable()
    {
        if (statusEffects == null) return;
        statusEffects.ControlChanged -= HandleControlChanged;
        SetPhasing(false);
    }

    bool TryCacheReferences()
    {
        if (stateMachine == null)
        {
            Debug.LogWarning($"{name}: WallPhasing needs a StateMachine.");
            return false;
        }

        statusEffects = stateMachine.StatusEffects;
        body = stateMachine.RigidBody2D;

        if (statusEffects == null || body == null)
        {
            Debug.LogWarning($"{name}: WallPhasing needs a StatusEffectController and a Rigidbody2D on the StateMachine.");
            return false;
        }

        wallMask = FindWallMask();
        if (wallMask == 0)
        {
            Debug.LogWarning($"{name}: WallPhasing has no wall layers. Set Wall Layers to Obstacle in its Inspector.");
            return false;
        }

        return true;
    }

    // Players have no Pathfinding, so they set Wall Layers; enemies and NPCs can reuse their Pathfinding mask.
    int FindWallMask()
    {
        if (wallLayers.value != 0) return wallLayers.value;
        return stateMachine.Pathfinding != null ? stateMachine.Pathfinding.obstacleLayerMask.value : 0;
    }

    void Reset() => wallLayers = LayerMask.GetMask("Obstacle");

    void HandleControlChanged(StatusControl oldFlags, StatusControl newFlags)
    {
        bool wasPhasing = (oldFlags & StatusControl.Phasing) != 0;
        bool isPhasing = (newFlags & StatusControl.Phasing) != 0;
        if (wasPhasing != isPhasing) SetPhasing(isPhasing);
    }

    void SetPhasing(bool phasing)
    {
        if (body == null) return;

        int mask = body.excludeLayers.value;
        body.excludeLayers = phasing ? mask | wallMask : mask & ~wallMask;
    }
}

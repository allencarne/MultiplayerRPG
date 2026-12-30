using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A quick springy "punch" in scale, with an optional colour flash that fades back, for drawing the
/// eye to something that just changed: an objective that ticked up, a quest that became ready.
/// Only scale changes, so it's safe inside layout groups.
/// </summary>
/// <remarks>
/// The component turns itself off while idle, so dozens of them cost nothing per frame.
/// Code that colours the flash target should go through SetRestColor, so a flash in progress fades
/// to the new colour instead of being cut short.
/// </remarks>
public class UIPunch : MonoBehaviour
{
    [Tooltip("Roughly how far it swells, in percent of its size.")]
    [SerializeField] private float strength = 12f;
    [SerializeField] private float frequency = 5f;
    [Tooltip("Below 1 wobbles a little before settling.")]
    [SerializeField, Range(0.05f, 1f)] private float damping = 0.35f;
    [Tooltip("The graphic that flashes. Optional.")]
    [SerializeField] private Graphic flashTarget;
    [SerializeField] private float flashDuration = 0.6f;

    private readonly UISpring spring = new UISpring();
    private Color restColor = Color.white;
    private Color flashColor = Color.white;
    private float flashElapsed;
    private bool isFlashing;

    private void OnDisable()
    {
        spring.Snap(0f);
        transform.localScale = Vector3.one;
        if (isFlashing && flashTarget != null) flashTarget.color = restColor;
        isFlashing = false;
    }

    public void Play() => Play(1f);

    /// <param name="scale">1 is the normal punch; 2 is twice as big, for bigger moments.</param>
    public void Play(float scale)
    {
        if (!gameObject.activeInHierarchy) return;
        spring.Kick(strength * scale * frequency * 2f * Mathf.PI);
        enabled = true;
    }

    /// <summary>Punches and flashes the target to a colour, fading back to its resting colour.</summary>
    public void Flash(Color color, float scale = 1f)
    {
        if (!gameObject.activeInHierarchy) return;
        if (flashTarget != null)
        {
            if (!isFlashing) restColor = flashTarget.color;
            flashColor = color;
            flashTarget.color = color;
            flashElapsed = 0f;
            isFlashing = true;
        }
        Play(scale);
    }

    public void SetRestColor(Color color)
    {
        restColor = color;
        if (!isFlashing && flashTarget != null) flashTarget.color = color;
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        bool isMoving = spring.Step(0f, frequency, damping, deltaTime);
        float size = 1f + spring.Value * 0.01f;
        transform.localScale = new Vector3(size, size, 1f);
        if (isFlashing) StepFlash(deltaTime);
        if (!isMoving && !isFlashing) enabled = false;
    }

    private void StepFlash(float deltaTime)
    {
        if (flashTarget == null)
        {
            isFlashing = false;
            return;
        }
        flashElapsed += deltaTime;
        float t = flashDuration > 0f ? Mathf.Clamp01(flashElapsed / flashDuration) : 1f;
        flashTarget.color = Color.Lerp(flashColor, restColor, t * t);
        if (t >= 1f) isFlashing = false;
    }
}

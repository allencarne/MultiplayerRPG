using UnityEngine;

/// <summary>
/// For a wide child of a UIStaggerChildren, such as a list row: its small parts (an icon, a button)
/// pop in like inventory slots while the rest fades in. Scaling the whole row would make it bulge
/// out of its panel.
/// </summary>
public class UIRevealParts : MonoBehaviour, IStaggerReveal
{
    [Tooltip("Small parts that pop in with a little overshoot.")]
    [SerializeField] private RectTransform[] popTargets = new RectTransform[0];
    [Tooltip("Fades the whole child in. Optional.")]
    [SerializeField] private CanvasGroup fadeGroup;

    private void OnDisable() => SetReveal(1f, 1f);

    public void SetReveal(float progress, float motion)
    {
        Vector3 scale = new Vector3(motion, motion, 1f);
        foreach (RectTransform target in popTargets)
        {
            if (target != null) target.localScale = scale;
        }
        if (fadeGroup != null) fadeGroup.alpha = progress;
    }
}

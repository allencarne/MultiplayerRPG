using UnityEngine;

// Moves the name (and anything listed with it) up while an icon bar shows icons, so the
// icons never cover it. Runs on every machine from the synced effects; sends nothing.
public class NameplateLift : MonoBehaviour
{
    [SerializeField] StatusEffectBarUI iconBar;
    [Tooltip("The name text, plus anything above it that should move with it (an NPC's quest icon).")]
    [SerializeField] RectTransform[] liftedElements = new RectTransform[0];
    [Tooltip("UI units to move up while the bar has icons. One icon is 8 tall.")]
    [SerializeField] float liftHeight = 8f;

    Vector2[] restingPositions;
    bool isLifted;

    void Awake()
    {
        restingPositions = new Vector2[liftedElements.Length];
        for (int i = 0; i < liftedElements.Length; i++)
        {
            if (liftedElements[i] != null) restingPositions[i] = liftedElements[i].anchoredPosition;
        }
    }

    void OnEnable()
    {
        if (iconBar == null)
        {
            Debug.LogWarning($"{name}: NameplateLift has no icon bar, so the name won't move.");
            return;
        }

        iconBar.HasIconsChanged += SetLifted;
        SetLifted(iconBar.HasIcons);
    }

    void OnDisable()
    {
        if (iconBar != null) iconBar.HasIconsChanged -= SetLifted;
        SetLifted(false);
    }

    void SetLifted(bool lifted)
    {
        if (lifted == isLifted) return;
        isLifted = lifted;

        Vector2 offset = lifted ? new Vector2(0f, liftHeight) : Vector2.zero;
        for (int i = 0; i < liftedElements.Length; i++)
        {
            if (liftedElements[i] != null) liftedElements[i].anchoredPosition = restingPositions[i] + offset;
        }
    }
}

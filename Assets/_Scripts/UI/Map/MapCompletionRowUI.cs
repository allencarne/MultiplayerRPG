using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One line of the map's completion card: an icon, what's counted, and how many are done.</summary>
public class MapCompletionRowUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text count;
    [Tooltip("Optional: drawn in when everything on this row is done.")]
    [SerializeField] private Graphic doneMark;

    public void Show(Sprite sprite, Color iconColor, string text, int done, int total)
    {
        gameObject.SetActive(true);
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.color = iconColor;
            icon.enabled = sprite != null;
        }
        if (label != null) label.text = text;
        if (count != null) count.SetText("{0}/{1}", done, total);
        if (doneMark != null) doneMark.enabled = total > 0 && done >= total;
    }
}

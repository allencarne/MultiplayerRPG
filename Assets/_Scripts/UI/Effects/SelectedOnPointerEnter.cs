using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SelectedOnPointerEnter : ThemedElement, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler 
{
    [Header("Rect")]
    RectTransform rectTransform;
    [SerializeField] RectTransform[] imageRectTransform;
    Vector3 originalScale;
    Vector3 selectedScale = new Vector3(1.2f, 1.2f, 1f);

    [Header("Text Color")]
    [SerializeField] TextMeshProUGUI[] textObjects;
    [Tooltip("The theme text colour the labels turn while selected.")]
    [SerializeField] private UITextColorRole selectedTextRole = UITextColorRole.Primary;
    Color[] originalTextColors;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalScale = rectTransform.localScale;
    }

    void Start()
    {
        textObjects = GetComponentsInChildren<TextMeshProUGUI>();
        originalTextColors = new Color[textObjects.Length];

        for (int i = 0; i < textObjects.Length; i++)
        {
            originalTextColors[i] = textObjects[i].color;
        }
    }

    private Color SelectedTextColor => Theme != null ? Theme.GetTextColor(selectedTextRole) : Color.white;

    // Labels read the theme when selected, so nothing needs redrawing on a theme change.
    protected override void ApplyTheme(UITheme theme) { }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Button button = GetComponent<Button>();
        if (button.IsInteractable())
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        rectTransform.localScale = selectedScale;

        if (imageRectTransform != null)
        {
            foreach (RectTransform rt in imageRectTransform)
            {
                if (rt != null) rt.localScale = selectedScale;
            }
        }

        foreach (TextMeshProUGUI text in textObjects)
        {
            if (text != null) text.color = SelectedTextColor;
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        ResetScale();
    }

    void ResetScale()
    {
        if (rectTransform != null)
        {
            rectTransform.localScale = originalScale;
        }

        if (imageRectTransform != null)
        {
            foreach (RectTransform rt in imageRectTransform)
            {
                if (rt != null) rt.localScale = originalScale;
            }
        }

        for (int i = 0; i < textObjects.Length; i++)
        {
            if (textObjects[i] != null) textObjects[i].color = originalTextColors[i];
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        ResetScale();
    }
}

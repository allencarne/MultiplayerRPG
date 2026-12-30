using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds a scrollable column of customization sections. Each section is a header bar and an
/// "Options" grid that CharacterCreatorUI fills at runtime. The grids grow with their option count,
/// and the column scrolls once they no longer fit.
/// </summary>
public class OptionsColumnBuilder
{
    public const string OptionsName = "Options";

    // 24 matches the size of the colour and style preview prefabs, so they draw at their native size.
    private const float CellSize = 24f;
    private const float CellSpacing = 2f;
    private const float HeaderHeight = 12f;
    private const float Inset = 3f;
    private const float ScrollbarWidth = 5f;
    // Higher multiplier = thinner 9-slice borders; needed on a bar only a few units wide.
    private const float ThinBorderMultiplier = 4f;

    private readonly CharacterSelectUIElements ui;

    public OptionsColumnBuilder(CharacterSelectUIElements ui) => this.ui = ui;

    /// <returns>One Options grid per section title, in the same order.</returns>
    public RectTransform[] Build(Transform parent, string objectName, float anchorX, float width, string[] sectionTitles)
    {
        GameObject column = ui.Kit(UIKitPrefabFactory.PanelInsetName, parent, objectName);
        ui.Column(column, anchorX, width);

        GameObject viewport = ui.Empty("Viewport", column.transform);
        RectTransform viewportRect = ui.Stretch(viewport, Inset, Inset + ScrollbarWidth + 2f, Inset, Inset);
        viewport.AddComponent<RectMask2D>();

        RectTransform content = BuildContent(viewport.transform);
        RectTransform[] grids = new RectTransform[sectionTitles.Length];
        for (int i = 0; i < sectionTitles.Length; i++)
        {
            ui.SectionHeader(content, sectionTitles[i], HeaderHeight);
            grids[i] = BuildGrid(content);
        }

        AddScrollRect(column, content, viewportRect, BuildScrollbar(column.transform));
        return grids;
    }

    private RectTransform BuildContent(Transform viewport)
    {
        GameObject content = ui.Empty("Content", viewport);
        RectTransform rect = (RectTransform)content.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(2, 2, 2, 2);
        layout.spacing = 3f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rect;
    }

    // A flexible grid reports a preferred height that fits all its children at the current width,
    // so the vertical layout above it makes room for however many options the data has.
    private RectTransform BuildGrid(Transform content)
    {
        GameObject grid = ui.Empty(OptionsName, content);
        GridLayoutGroup layout = grid.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(CellSize, CellSize);
        layout.spacing = new Vector2(CellSpacing, CellSpacing);
        layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        layout.startAxis = GridLayoutGroup.Axis.Horizontal;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.constraint = GridLayoutGroup.Constraint.Flexible;
        layout.padding = new RectOffset(0, 0, 1, 2);
        return (RectTransform)grid.transform;
    }

    private Scrollbar BuildScrollbar(Transform column)
    {
        GameObject bar = ui.Empty("Scrollbar", column);
        RectTransform rect = (RectTransform)bar.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-Inset, 0f);
        rect.sizeDelta = new Vector2(ScrollbarWidth, -Inset * 2f);
        ui.AddThemedImage(bar, UIImageRole.Slot, ThinBorderMultiplier);

        GameObject slidingArea = ui.Empty("Sliding Area", bar.transform);
        ui.Stretch(slidingArea, 0f, 0f, 0f, 0f);
        GameObject handle = ui.Empty("Handle", slidingArea.transform);
        ui.Stretch(handle, 0f, 0f, 0f, 0f);
        Image handleImage = ui.AddThemedImage(handle, UIImageRole.HeaderBar, ThinBorderMultiplier);

        Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
        scrollbar.handleRect = (RectTransform)handle.transform;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.colors = ui.Theme.ButtonColors;
        Navigation navigation = scrollbar.navigation;
        navigation.mode = Navigation.Mode.None; // Keyboard and gamepad focus should skip the scrollbar.
        scrollbar.navigation = navigation;
        return scrollbar;
    }

    private void AddScrollRect(GameObject column, RectTransform content, RectTransform viewport, Scrollbar scrollbar)
    {
        ScrollRect scroll = column.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 16f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }
}

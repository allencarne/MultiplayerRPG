using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the new vendor window inside the player prefab's "Vendor Panel": a kit window whose
/// content is one column (vendor header with coins, scrolling item list, message line, sell area), plus
/// a confirm card over it. Wires VendorInfoPanel.
/// </summary>
public class VendorPanelBuilder
{
    private const float PortraitSize = 26f;
    private const float ButtonWidth = 46f;
    private const float ButtonHeight = 14f;
    private readonly Vector2 panelSize = new Vector2(212f, 236f);
    // Each portrait films its own copy of the preview rig, far from the world and from the others.
    private readonly Vector3 portraitRigPosition = new Vector3(-10000f, -9600f, 0f);

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly VendorPanelShell shell;

    public VendorPanelBuilder(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, VendorPanelShell shell)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    /// <param name="portraitSource">The quest window's portrait, copied for the vendor. May be null.</param>
    /// <returns>The first item row, the panel's first selected element for controllers.</returns>
    public GameObject Build(VendorInfoPanel panel, NPCPortraitUI portraitSource, StringBuilder report)
    {
        (RectTransform content, TMP_Text _, Button _) = shell.Rebuild((RectTransform)panel.transform, panelSize, "Vendor", report);
        shell.AddColumn(content.gameObject, 3f, new RectOffset(2, 2, 1, 2));

        HeaderParts header = BuildHeader(content, portraitSource, report);
        (ScrollRect scroll, Transform rows) = BuildItemList(content);
        VendorItemRowUI firstRow = new VendorRowBuilder(theme, writer, kit, polish, shell).Build(rows);
        TMP_Text message = BuildMessage(content);
        BuildSellArea(content);
        ConfirmParts confirm = BuildConfirm(content);

        SerializedObject fields = new SerializedObject(panel);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "vendorNameText", header.Name);
        writer.SetObject(fields, "vendorDetailText", header.Detail);
        writer.SetObject(fields, "portrait", header.Portrait);
        writer.SetObject(fields, "coinsText", header.Coins);
        writer.SetObject(fields, "coinsPunch", header.CoinsPunch);
        writer.SetObject(fields, "rowTemplate", firstRow);
        writer.SetObject(fields, "itemScroll", scroll);
        writer.SetObject(fields, "messageText", message);
        writer.SetObject(fields, "confirmGroup", confirm.Group);
        writer.SetObject(fields, "confirmIcon", confirm.Icon);
        writer.SetObject(fields, "confirmTitle", confirm.Title);
        writer.SetObject(fields, "confirmDetail", confirm.Detail);
        writer.SetObject(fields, "confirmButton", confirm.Confirm);
        writer.SetObject(fields, "confirmLabel", shell.Find<TMP_Text>(confirm.Confirm.transform, "Label"));
        writer.SetObject(fields, "cancelButton", confirm.Cancel);
        fields.ApplyModifiedPropertiesWithoutUndo();

        // Hidden until the first vendor fills it; the panel shows the rows it uses.
        firstRow.gameObject.SetActive(false);
        report.AppendLine("Built the new vendor window and wired VendorInfoPanel.");
        return firstRow.gameObject;
    }

    private struct HeaderParts
    {
        public TMP_Text Name;
        public TMP_Text Detail;
        public NPCPortraitUI Portrait;
        public TMP_Text Coins;
        public UIPunch CoinsPunch;
    }

    private HeaderParts BuildHeader(RectTransform content, NPCPortraitUI portraitSource, StringBuilder report)
    {
        GameObject header = kit.Empty("Vendor Header", content);
        shell.SetLayout(header, PortraitSize + 2f);
        NPCPortraitUI portrait = CopyPortrait(portraitSource, header.transform, report);
        float textLeft = portrait != null ? PortraitSize + 5f : 2f;

        TMP_Text vendorName = kit.Text(UIKitPrefabFactory.TextName, header.transform, "Vendor Name", "Vendor", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.BottomLeft);
        vendorName.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(vendorName, textLeft, 62f, 2f, 14f);
        TMP_Text detail = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Vendor Detail", "Vendor - Lv 1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopLeft);
        detail.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(detail, textLeft, 62f, 15f, 1f);

        TMP_Text coins = kit.Text(UIKitPrefabFactory.TextName, header.transform, "Coins", "0", UITextStyleRole.Body, UITextColorRole.Accent, TextAlignmentOptions.Right);
        kit.PlaceMiddleRight(coins, 2f, 58f, 12f);
        UIPunch punch = polish.AddPunch(coins.gameObject, coins, UIPunchRole.Nudge);
        return new HeaderParts { Name = vendorName, Detail = detail, Portrait = portrait, Coins = coins, CoinsPunch = punch };
    }

    private NPCPortraitUI CopyPortrait(NPCPortraitUI source, Transform parent, StringBuilder report)
    {
        if (source == null)
        {
            report.AppendLine("WARNING: found no portrait in the quest window to copy, so the vendor window has none.");
            return null;
        }
        GameObject copy = Object.Instantiate(source.gameObject, parent);
        copy.name = "Portrait";
        kit.PlaceMiddleLeft(copy.transform, 1f, PortraitSize, PortraitSize);
        foreach (PlayerPreviewDisplay display in copy.GetComponentsInChildren<PlayerPreviewDisplay>(true))
        {
            SerializedObject displayFields = new SerializedObject(display);
            SerializedProperty position = displayFields.FindProperty("rigWorldPosition");
            if (position != null) position.vector3Value = portraitRigPosition;
            displayFields.ApplyModifiedPropertiesWithoutUndo();
        }
        report.AppendLine("Copied the quest window's portrait for the vendor, filmed by its own preview rig.");
        return copy.GetComponent<NPCPortraitUI>();
    }

    private (ScrollRect scroll, Transform rows) BuildItemList(RectTransform content)
    {
        GameObject list = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Item List");
        shell.SetLayout(list, 120f, 40f, 1f);

        RectTransform viewport = (RectTransform)kit.Empty("Viewport", list.transform).transform;
        kit.Stretch(viewport, 2f, 7f, 2f, 2f);
        viewport.gameObject.AddComponent<RectMask2D>();
        // Invisible, so the mouse wheel scrolls anywhere over the list.
        Image wheelTarget = viewport.gameObject.AddComponent<Image>();
        wheelTarget.color = Color.clear;

        GameObject rows = kit.Empty("Rows", viewport);
        RectTransform rowsRect = (RectTransform)rows.transform;
        rowsRect.anchorMin = new Vector2(0f, 1f);
        rowsRect.anchorMax = new Vector2(1f, 1f);
        rowsRect.pivot = new Vector2(0.5f, 1f);
        rowsRect.anchoredPosition = Vector2.zero;
        rowsRect.sizeDelta = Vector2.zero;
        shell.AddColumn(rows, 1f, null);
        ContentSizeFitter fitter = rows.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        polish.AddStagger(rows, UICascadeRole.Rows);

        ScrollRect scroll = list.AddComponent<ScrollRect>();
        scroll.content = rowsRect;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 10f;
        scroll.verticalScrollbar = BuildScrollbar(list.transform);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (scroll, rows.transform);
    }

    private Scrollbar BuildScrollbar(Transform parent)
    {
        GameObject bar = kit.Empty("Scrollbar", parent);
        RectTransform rect = (RectTransform)bar.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(-5f, 3f);
        rect.offsetMax = new Vector2(-2f, -3f);
        Color trackColor = shell.Disabled;
        trackColor.a = 0.35f;
        bar.AddComponent<Image>().color = trackColor;

        GameObject area = kit.Empty("Sliding Area", bar.transform);
        kit.Stretch(area.transform, 0f, 0f, 0f, 0f);
        Image handle = shell.AddImage(area.transform, "Handle", null, Color.white, true);
        kit.Stretch(handle.transform, 0f, 0f, 0f, 0f);

        Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
        scrollbar.handleRect = (RectTransform)handle.transform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        ColorBlock colors = theme.ButtonColors;
        colors.normalColor = shell.Accent * new Color(1f, 1f, 1f, 0.6f);
        scrollbar.colors = colors;
        // Controllers move between rows, not onto the scrollbar.
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    private TMP_Text BuildMessage(RectTransform content)
    {
        TMP_Text message = kit.Text(UIKitPrefabFactory.TextSmallName, content, "Message", string.Empty, UITextStyleRole.Small, UITextColorRole.Warning, TextAlignmentOptions.Left);
        kit.ThemeText(message, UITextStyleRole.Small, UITextColorRole.Warning, false);
        message.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(message);
        shell.SetLayout(message.gameObject, 9f);
        return message;
    }

    // Only a hint: VendorSellSlot on the panel root takes the drop anywhere on the window.
    private void BuildSellArea(RectTransform content)
    {
        GameObject area = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Sell Area");
        shell.SetLayout(area, 16f);
        TMP_Text hint = kit.Text(UIKitPrefabFactory.TextSmallName, area.transform, "Hint", "Drag an item here to sell it", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Center);
        kit.Stretch(hint, 2f, 2f, 0f, 0f);
    }

    private struct ConfirmParts
    {
        public GameObject Group;
        public Image Icon;
        public TMP_Text Title;
        public TMP_Text Detail;
        public Button Confirm;
        public Button Cancel;
    }

    private ConfirmParts BuildConfirm(RectTransform content)
    {
        // Dims the window and blocks clicks on the rows while the card asks.
        Image dimmer = shell.AddImage(content, "Confirm", null, new Color(0f, 0f, 0f, 0.45f), true);
        shell.IgnoreLayout(dimmer.gameObject);
        kit.Stretch(dimmer.transform, 0f, 0f, 0f, 0f);

        GameObject card = kit.Kit(UIKitPrefabFactory.PanelName, dimmer.transform, "Card");
        kit.Place(card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176f, 52f));
        polish.AddAppear(card, UIEntranceRole.Pop);

        GameObject slot = kit.Kit(UIKitPrefabFactory.SlotName, card.transform, "Slot");
        kit.PlaceTopLeft(slot.transform, 6f, 6f, 18f, 18f);
        Transform iconTransform = slot.transform.Find("Icon");
        Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (icon != null) icon.preserveAspect = true;

        TMP_Text title = kit.Text(UIKitPrefabFactory.TextName, card.transform, "Title", "Buy item?", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.Left);
        title.overflowMode = TextOverflowModes.Ellipsis;
        kit.PlaceTopLeft(title, 28f, 5f, 142f, 10f);
        TMP_Text detail = kit.Text(UIKitPrefabFactory.TextSmallName, card.transform, "Detail", "0", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(detail, 28f, 16f, 142f, 9f);

        GameObject confirm = kit.Kit(UIKitPrefabFactory.ButtonName, card.transform, "Confirm Button");
        kit.Place(confirm.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-6f, 5f), new Vector2(ButtonWidth, ButtonHeight));
        shell.SetButtonLabel(confirm, "Buy");
        GameObject cancel = kit.Kit(UIKitPrefabFactory.ButtonName, card.transform, "Cancel Button");
        kit.Place(cancel.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f - ButtonWidth, 5f), new Vector2(ButtonWidth, ButtonHeight));
        shell.SetButtonLabel(cancel, "Cancel");

        dimmer.gameObject.SetActive(false);
        return new ConfirmParts
        {
            Group = dimmer.gameObject,
            Icon = icon,
            Title = title,
            Detail = detail,
            Confirm = confirm.GetComponent<Button>(),
            Cancel = cancel.GetComponent<Button>(),
        };
    }
}

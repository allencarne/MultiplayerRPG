/// <summary>
/// ONE-TIME TOOL PART. Sizes for the notification badges and callout on one HUD, in UI pixels: the
/// mobile HUD's menu icons are nearly twice the desktop's, so everything scales with them.
/// </summary>
public class NotificationHudLayout
{
    public readonly string HudName;
    public readonly string MenuBarName;
    public readonly float BadgeHeight;
    public readonly int BadgePadding;
    public readonly float BadgeInset;
    public readonly string BadgeTextKit;
    public readonly UITextStyleRole BadgeTextRole;
    public readonly int PadLeft;
    public readonly int PadRight;
    public readonly int PadVertical;
    public readonly float Spacing;
    public readonly float IconSize;
    public readonly string MessageKit;
    public readonly UITextStyleRole MessageRole;
    public readonly float LineWidth;
    public readonly float Gap;

    public NotificationHudLayout(bool isMobile)
    {
        HudName = isMobile ? "___HUD_M" : "___HUD";
        MenuBarName = isMobile ? "Menu Bar Mobile" : "Menu Bar";
        BadgeHeight = isMobile ? 13f : 8f;
        BadgePadding = isMobile ? 2 : 1;
        BadgeInset = isMobile ? 4f : 2f;
        BadgeTextKit = isMobile ? UIKitPrefabFactory.TextName : UIKitPrefabFactory.TextSmallName;
        BadgeTextRole = isMobile ? UITextStyleRole.Body : UITextStyleRole.Small;
        PadLeft = isMobile ? 9 : 5;
        PadRight = isMobile ? 7 : 4;
        PadVertical = isMobile ? 4 : 2;
        Spacing = isMobile ? 5f : 3f;
        IconSize = isMobile ? 16f : 9f;
        MessageKit = isMobile ? UIKitPrefabFactory.TextHeaderName : UIKitPrefabFactory.TextName;
        MessageRole = isMobile ? UITextStyleRole.Header : UITextStyleRole.Body;
        LineWidth = isMobile ? 2f : 1f;
        Gap = isMobile ? 5f : 3f;
    }
}

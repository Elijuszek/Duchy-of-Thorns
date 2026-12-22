namespace DuchyOfThorns;

/// <summary>
/// A MarginContainer that adds the phone's notch and rounded corners to its own margins.
/// Its resized signal calls <see cref="UpdateMargins"/>, so it follows changes of the screen size.
/// </summary>
public partial class SafeArea : MarginContainer
{
    private static readonly StringName Left = "margin_left";
    private static readonly StringName Top = "margin_top";
    private static readonly StringName Right = "margin_right";
    private static readonly StringName Bottom = "margin_bottom";

    /// <summary>Off for something along the top of the screen, which doesn't come near the lower edge.</summary>
    [Export] private bool reachesBottom = true;

    /// <summary>The margins set in the editor: left, top, right, bottom. Null until ready.</summary>
    private Vector4I? editorMargins;

    public override void _Ready()
    {
        editorMargins = new Vector4I(GetThemeConstant(Left), GetThemeConstant(Top), GetThemeConstant(Right), GetThemeConstant(Bottom));
        UpdateMargins();
    }

    private void UpdateMargins()
    {
        // On a computer the safe area is the desktop without the taskbar, which says nothing about the window.
        if (editorMargins is not Vector4I margins || !OS.HasFeature("mobile"))
        {
            return;
        }
        Vector2 windowSize = DisplayServer.WindowGetSize();
        if (windowSize.X <= 0 || windowSize.Y <= 0)
        {
            return;
        }
        Rect2 safeArea = DisplayServer.GetDisplaySafeArea();
        // The safe area is in screen pixels; margins are in the stretched viewport's units.
        Vector2 scale = GetViewportRect().Size / windowSize;
        Vector2 topLeft = safeArea.Position * scale;
        Vector2 bottomRight = (windowSize - safeArea.End) * scale;
        SetMargin(Left, margins.X, topLeft.X);
        SetMargin(Top, margins.Y, topLeft.Y);
        SetMargin(Right, margins.Z, bottomRight.X);
        SetMargin(Bottom, margins.W, reachesBottom ? bottomRight.Y : 0);
    }

    private void SetMargin(StringName side, int margin, float inset) =>
        AddThemeConstantOverride(side, margin + Mathf.CeilToInt(Mathf.Max(inset, 0)));
}

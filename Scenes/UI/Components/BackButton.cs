namespace DuchyOfThorns;

/// <summary>
/// Closes a window. For a finger it is larger, around the same middle, and the finger may also be a little next to it.
/// </summary>
public partial class BackButton : Button
{
    // In the theme. The one for a finger only draws outside of its place, so nothing in the window moves.
    private static readonly StringName forMouse = "BackButton";
    private static readonly StringName forTouch = "BackButtonTouch";

    /// <summary>In pixels, on every side of its place: 9 of the picture and some more.</summary>
    private const float FingerRoom = 15;

    public override void _EnterTree()
    {
        Controls.Changed += Fit;
        Fit();
    }

    public override void _ExitTree() => Controls.Changed -= Fit;

    private void Fit() => ThemeTypeVariation = Controls.UsesTouch ? forTouch : forMouse;

    public override bool _HasPoint(Vector2 point) => new Rect2(Vector2.Zero, Size).Grow(Controls.UsesTouch ? FingerRoom : 0).HasPoint(point);
}

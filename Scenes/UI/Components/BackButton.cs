namespace DuchyOfThorns;

/// <summary>
/// Closes a window. It is small, so a finger may also be a little next to it.
/// </summary>
public partial class BackButton : Button
{
    /// <summary>In pixels, on every side.</summary>
    private const float FingerRoom = 13;

    public override bool _HasPoint(Vector2 point) => new Rect2(Vector2.Zero, Size).Grow(Controls.UsesTouch ? FingerRoom : 0).HasPoint(point);
}

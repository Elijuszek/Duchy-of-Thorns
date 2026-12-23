namespace DuchyOfThorns;

/// <summary>
/// Turns to a page of the <see cref="BookScreen"/>. Only its first letter sticks out of the book, until the mouse is
/// over it or a finger presses it: then it slides out as far as its name needs.
/// </summary>
public partial class Bookmark : Button
{
    [Export] private string title = "";
    /// <summary>Ends where the book begins.</summary>
    [Export] private Label letterLabel = null!;
    [Export] private Label titleLabel = null!;

    private const float Duration = 0.16f;
    /// <summary>Between the name and the book, in pixels.</summary>
    private const float Gap = 12;

    private float rest;
    private Tween? tween;

    public override void _Ready()
    {
        letterLabel.Text = title[..1];
        titleLabel.Text = title;
        rest = Position.X;
        MouseEntered += () => Slide(!Controls.UsesTouch);
        MouseExited += () => Slide(false);
        ButtonDown += () => Slide(true);
        ButtonUp += () => Slide(!Controls.UsesTouch && IsHovered());
    }

    private void Slide(bool goesOut)
    {
        float way = titleLabel.Position.X + titleLabel.GetMinimumSize().X + Gap - letterLabel.GetRect().End.X;
        tween?.Kill();
        tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "position:x", goesOut ? rest - way : rest, Duration);
        tween.TweenProperty(titleLabel, "modulate:a", goesOut ? 1 : 0, Duration);
        tween.TweenProperty(letterLabel, "modulate:a", goesOut ? 0 : 1, Duration);
    }
}

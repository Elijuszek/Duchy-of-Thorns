namespace DuchyOfThorns;

/// <summary>
/// Turns to a page of the <see cref="BookScreen"/>. Only its icon sticks out of the book, until the mouse is
/// over it or a finger presses it: then it slides out as far as its name needs.
/// </summary>
public partial class Bookmark : Button
{
    [Export] private string title = "";
    /// <summary>Not "icon": every button of Godot has that already, and in an exported game the value would end up there.</summary>
    [Export] private Texture2D picture = null!;
    /// <summary>Ends where the book begins.</summary>
    [Export] private TextureRect iconRect = null!;
    [Export] private Label titleLabel = null!;

    private const float Duration = 0.16f;
    /// <summary>Between the name and the book, in pixels.</summary>
    private const float Gap = 12;

    private float rest;
    private Tween? tween;

    public override void _Ready()
    {
        iconRect.Texture = picture;
        titleLabel.Text = title;
        rest = Position.X;
        MouseEntered += () => Slide(!Controls.UsesTouch);
        MouseExited += () => Slide(false);
        ButtonDown += () => Slide(true);
        ButtonUp += () => Slide(!Controls.UsesTouch && IsHovered());
    }

    private void Slide(bool goesOut)
    {
        float way = titleLabel.Position.X + titleLabel.GetMinimumSize().X + Gap - iconRect.GetRect().End.X;
        tween?.Kill();
        tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "position:x", goesOut ? rest - way : rest, Duration);
        tween.TweenProperty(titleLabel, "modulate:a", goesOut ? 1 : 0, Duration);
        tween.TweenProperty(iconRect, "modulate:a", goesOut ? 0 : 1, Duration);
    }
}

namespace DuchyOfThorns;

/// <summary>
/// Turns to a page of the <see cref="BookScreen"/>. Only its icon sticks out of the book, until the mouse is
/// over it or a finger presses it: then it slides out as far as its name needs. For a finger it is larger.
/// </summary>
public partial class Bookmark : Button
{
    [Export] private string title = "";
    /// <summary>Not "icon": every button of Godot has that already, and in an exported game the value would end up there.</summary>
    [Export] private Texture2D picture = null!;
    /// <summary>Ends where the book begins.</summary>
    [Export] private TextureRect iconRect = null!;
    [Export] private Label titleLabel = null!;
    /// <summary>Where it is and how large, for a finger. In the scene it is as for the mouse.</summary>
    [Export] private Rect2 touchPlace;
    /// <summary>The same for its icon.</summary>
    [Export] private Rect2 touchIcon;

    private const float Duration = 0.16f;
    /// <summary>Between the name and the book, in pixels.</summary>
    private const float Gap = 12;

    private Rect2 mousePlace;
    private Rect2 mouseIcon;
    private float rest;
    private Tween? tween;

    public override void _Ready()
    {
        iconRect.Texture = picture;
        titleLabel.Text = title;
        mousePlace = GetRect();
        mouseIcon = iconRect.GetRect();
        Controls.Changed += Fit;
        Fit();
        MouseEntered += () => Slide(!Controls.UsesTouch);
        MouseExited += () => Slide(false);
        ButtonDown += () => Slide(true);
        ButtonUp += () => Slide(!Controls.UsesTouch && IsHovered());
    }

    public override void _ExitTree() => Controls.Changed -= Fit;

    private void Fit()
    {
        tween?.Kill();
        Rect2 place = Controls.UsesTouch ? touchPlace : mousePlace;
        Position = place.Position;
        Size = place.Size;
        rest = place.Position.X;
        Rect2 icon = Controls.UsesTouch ? touchIcon : mouseIcon;
        iconRect.Position = icon.Position;
        iconRect.Size = icon.Size;
        (titleLabel.Modulate, iconRect.Modulate) = (Colors.Transparent, Colors.White);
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

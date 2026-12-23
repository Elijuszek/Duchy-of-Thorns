namespace DuchyOfThorns;

/// <summary>
/// Turns to a page of the <see cref="BookScreen"/>. Only the key of the page sticks out of the book, until the mouse is
/// over it or a finger presses it: then it slides out as far as its name needs.
/// </summary>
public partial class Bookmark : Button
{
    [Export] private BookPageType page;
    [Export] private string title = "";
    /// <summary>As wide as what always sticks out.</summary>
    [Export] private Label letterLabel = null!;
    [Export] private Label titleLabel = null!;

    private const float Duration = 0.16f;
    /// <summary>Between the name and the book, in pixels.</summary>
    private const float Gap = 11;
    /// <summary>A key with a longer name doesn't fit.</summary>
    private const int MostLetters = 2;

    private float rest;
    private Tween? tween;

    public override void _Ready()
    {
        titleLabel.Text = title;
        rest = Position.X;
        MouseEntered += () => Slide(!Controls.UsesTouch);
        MouseExited += () => Slide(false);
        ButtonDown += () => Slide(true);
        ButtonUp += () => Slide(!Controls.UsesTouch && IsHovered());
        Controls.Changed += ShowKey;
        ShowKey();
    }

    public override void _ExitTree() => Controls.Changed -= ShowKey;

    /// <summary>A phone has no keys, so there it is the first letter of the name.</summary>
    private void ShowKey()
    {
        string key = OS.HasFeature("mobile") ? "" : Controls.NameOf(InputActions.BookPages[(int)page]);
        letterLabel.Text = key.Length is > 0 and <= MostLetters ? key : title[..1];
    }

    private void Slide(bool goesOut)
    {
        float way = titleLabel.Position.X + titleLabel.GetMinimumSize().X + Gap - letterLabel.Size.X;
        tween?.Kill();
        tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "position:x", goesOut ? rest - way : rest, Duration);
        tween.TweenProperty(titleLabel, "modulate:a", goesOut ? 1 : 0, Duration);
        tween.TweenProperty(letterLabel, "modulate:a", goesOut ? 0 : 1, Duration);
    }
}

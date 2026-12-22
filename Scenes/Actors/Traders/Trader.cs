namespace DuchyOfThorns;

/// <summary>
/// Somebody in the camp who buys and sells. Traders stand at their place in peace, and hide during a wave.
/// </summary>
public partial class Trader : Actor
{
    private const float FadeSeconds = 0.4f;

    [Export] public ShopInfo Shop { get; private set; } = null!;
    [Export] private TroopLook look = null!;
    [Export] private Label nameLabel = null!;

    private Tween? fade;

    public override void _Ready()
    {
        base._Ready();
        nameLabel.Text = Shop.Name;
        character.TeamColor = look.TeamColor;
        character.Look = look.Create();
    }

    /// <summary>Above the head, for who comes near.</summary>
    public void ShowName(bool shown) => nameLabel.Visible = shown;

    public void SetPresent(bool present)
    {
        fade?.Kill();
        fade = CreateTween();
        if (present)
        {
            Show();
        }
        fade.TweenProperty(this, "modulate:a", present ? 1 : 0, FadeSeconds);
        if (!present)
        {
            fade.TweenCallback(Callable.From(Hide));
        }
    }
}

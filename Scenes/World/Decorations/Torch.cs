namespace DuchyOfThorns;

/// <summary>A torch on a post. It always burns, but only lights its surroundings at night: by day nobody would see that.</summary>
public partial class Torch : Node2D
{
    public static readonly StringName Group = "Torches";

    private const float FadeSeconds = 3;

    [Export] private PointLight2D light = null!;

    private float brightness;
    private Tween? fade;

    public override void _Ready()
    {
        brightness = light.Energy;
        light.Energy = 0;
        light.Hide();
    }

    /// <summary>Called for the whole group when night falls or ends.</summary>
    public void SetLit(bool lit)
    {
        fade?.Kill();
        light.Show();
        fade = CreateTween();
        fade.TweenProperty(light, "energy", lit ? brightness : 0, FadeSeconds);
        if (!lit)
        {
            fade.TweenCallback(Callable.From(light.Hide));
        }
    }
}

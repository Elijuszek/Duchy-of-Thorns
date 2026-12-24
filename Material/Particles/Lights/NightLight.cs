namespace DuchyOfThorns;

/// <summary>
/// The light of a fire. It lights its surroundings at night, and hardly or not at all by day, when nobody would see it.
/// Its energy in the scene is that of the night. It adds light: a light that mixes makes the ground black while it fades.
/// </summary>
public partial class NightLight : FlickeringLight
{
    public static readonly StringName Group = "NightLights";

    private const float FadeSeconds = 3;

    [Export] private float dayEnergy;

    private float nightEnergy;
    private Tween? fade;

    public override void _Ready()
    {
        base._Ready();
        nightEnergy = Energy;
        SetLit(DayNightCycle.Current is { IsNight: true }, true);
    }

    /// <summary>Called for the whole group when night falls or ends.</summary>
    /// <param name="atOnce">Without fading, for the first picture of a map.</param>
    public void SetLit(bool lit, bool atOnce)
    {
        if (!IsNodeReady())
        {
            // It looks for itself when it is.
            return;
        }
        fade?.Kill();
        float energy = lit ? nightEnergy : dayEnergy;
        if (atOnce)
        {
            Energy = energy;
            Visible = energy > 0;
            return;
        }
        Show();
        fade = CreateTween();
        fade.TweenProperty(this, "energy", energy, FadeSeconds);
        if (energy <= 0)
        {
            fade.TweenCallback(Callable.From(Hide));
        }
    }
}

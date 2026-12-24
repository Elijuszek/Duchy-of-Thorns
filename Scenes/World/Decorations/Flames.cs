namespace DuchyOfThorns;

/// <summary>
/// Painted flames. Each fire starts at another picture, so they don't all burn alike. Those in the group of the night lights
/// only burn at night.
/// </summary>
public partial class Flames : AnimatedSprite2D
{
    public override void _Ready()
    {
        Play();
        SetFrameAndProgress(GD.RandRange(0, SpriteFrames.GetFrameCount(Animation) - 1), GD.Randf());
        if (IsInGroup(NightLight.Group))
        {
            SetLit(DayNightCycle.Current is { IsNight: true }, true);
        }
    }

    /// <summary>Called for the whole group when night falls or ends. A fire has no light of its own that could fade.</summary>
    public void SetLit(bool lit, bool atOnce) => Visible = lit;
}

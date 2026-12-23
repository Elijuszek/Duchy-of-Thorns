namespace DuchyOfThorns;

/// <summary>Painted flames. Each fire starts at another picture, so they don't all burn alike.</summary>
public partial class Flames : AnimatedSprite2D
{
    public override void _Ready()
    {
        Play();
        SetFrameAndProgress(GD.RandRange(0, SpriteFrames.GetFrameCount(Animation) - 1), GD.Randf());
    }
}

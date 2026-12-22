namespace DuchyOfThorns;

/// <summary>
/// A pooled ring that spreads over the ground and fades, to show the reach of a skill.
/// </summary>
public partial class SkillRing : Sprite2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    private const float Seconds = 0.45f;
    private const float StartSize = 0.2f;

    public void Spread(Vector2 position, float range, Color color)
    {
        GlobalPosition = position;
        Modulate = color;
        Vector2 size = new Vector2(1, CharacterRenderer.GroundScale) * (range * 2 / Texture.GetWidth());
        Scale = size * StartSize;
        ResetPhysicsInterpolation();
        // Physics ticks, so physics interpolation draws it smoothly.
        Tween tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics).SetParallel();
        tween.TweenProperty(this, "scale", size, Seconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "modulate:a", 0, Seconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.Chain().TweenCallback(Callable.From(RemoveFromScene));
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        RemovedFromScene?.Invoke(this);
    }
}

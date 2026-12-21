namespace DuchyOfThorns;

/// <summary>
/// A pooled burst of blood particles that fades out.
/// </summary>
public partial class Blood : GpuParticles2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;
    private const float FadeSeconds = 2.5f;
    private Tween? tween;

    public void Spill(Vector2 position, float rotation)
    {
        GlobalPosition = position;
        Rotation = rotation;
        ResetPhysicsInterpolation();
        Modulate = Colors.White;
        Restart();
        tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 0, FadeSeconds);
        tween.TweenCallback(Callable.From(RemoveFromScene));
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        tween?.Kill();
        Emitting = false;
        RemovedFromScene?.Invoke(this);
    }
}

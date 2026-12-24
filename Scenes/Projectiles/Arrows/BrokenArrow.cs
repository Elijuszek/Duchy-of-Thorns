namespace DuchyOfThorns;

/// <summary>
/// The pooled pieces of an arrow that hit stone. They jump back and fall to the ground.
/// </summary>
public partial class BrokenArrow : Node2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    [Export] private Sprite2D[] splinters = [];
    [Export] private AudioStreamPlayer2D sound = null!;

    private const float FallSeconds = 0.5f;
    private const float FadeSeconds = 0.3f;
    /// <summary>How far the pieces jump back, and how far apart they land, in pixels.</summary>
    private const float JumpDistance = 16;
    private const float LandingWidth = 10;

    private Tween? tween;

    /// <param name="position">On the ground below the arrow.</param>
    public void Break(Vector2 position, float angle)
    {
        GlobalPosition = position;
        Modulate = Colors.White;
        sound.Play();
        Vector2 back = -Vector2.FromAngle(angle);
        tween = CreateTween().SetParallel();
        for (int i = 0; i < splinters.Length; i++)
        {
            Sprite2D splinter = splinters[i];
            splinter.Position = new Vector2(0, -CharacterSprite.ChestHeight);
            splinter.Rotation = angle;
            Vector2 landing = back * JumpDistance * Utilities.GetRandomFloat(0.6f, 1.4f) + new Vector2((i - (splinters.Length - 1) / 2f) * LandingWidth, 0);
            tween.TweenProperty(splinter, "position:x", landing.X, FallSeconds);
            tween.TweenProperty(splinter, "position:y", landing.Y, FallSeconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(splinter, "rotation", angle + Utilities.GetRandomFloat(-5, 5), FallSeconds);
        }
        tween.Chain().TweenProperty(this, "modulate:a", 0, FadeSeconds);
        tween.Chain().TweenCallback(Callable.From(RemoveFromScene));
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        tween?.Kill();
        RemovedFromScene?.Invoke(this);
    }
}

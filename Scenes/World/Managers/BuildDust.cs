namespace DuchyOfThorns;

/// <summary>
/// A pooled cloud of dust along the front of something that was just built. The puffs are drawn by its shader.
/// </summary>
public partial class BuildDust : Sprite2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    private static readonly StringName ageParameter = "age";
    private static readonly StringName sizeParameter = "size";
    private const float Seconds = 0.9f;
    /// <summary>How far the dust can go to both sides, and how high the picture is, in pixels.</summary>
    private const float Side = 48;
    private const float Height = 144;
    /// <summary>How far below the front the picture ends.</summary>
    private const float Below = 30;

    /// <param name="front">The middle of the front, on the map.</param>
    public void Spread(Vector2 front, float width)
    {
        Vector2 size = new(width + Side * 2, Height);
        GlobalPosition = front + new Vector2(0, Below - Height / 2);
        Scale = size / Texture.GetSize();
        ResetPhysicsInterpolation();
        SetInstanceShaderParameter(sizeParameter, size);
        ShowAge(0);
        Tween tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(ShowAge), 0f, 1f, Seconds);
        tween.TweenCallback(Callable.From(RemoveFromScene));
    }

    private void ShowAge(float age) => SetInstanceShaderParameter(ageParameter, age);

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        RemovedFromScene?.Invoke(this);
    }
}

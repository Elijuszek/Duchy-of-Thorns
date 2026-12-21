namespace DuchyOfThorns;

/// <summary>
/// TODO: should inherit from loot class
/// Class for coin functionality
/// </summary>
public partial class Coin : CharacterBody2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;
    [Export] public int Gold { get; set; } = 0;
    [Export] private Timer timer = null!;

    private Tween? tween;

    /// <summary>Places a coin taken from the pool.</summary>
    public void PlaceAt(Vector2 position)
    {
        GlobalPosition = position;
        ResetPhysicsInterpolation();
    }

    public void Move(Vector2 destination)
    {
        tween?.Kill();
        // Moved on physics ticks, so physics interpolation draws it smoothly.
        tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenProperty(this, "global_position", destination, 0.2f);
    }
    private void TimerTimeout() => RemoveFromScene();
    private void Area2DBodyEntered(Node body)
    {
        if (body is Player player)
        {
            player.GetGold(Gold);
            RemoveFromScene();
        }
    }
    private void Area2DSlideBodyEntered(Node body)
    {
        if (body is Player player)
        {
            Move(player.GlobalPosition);
        }
    }
    private void Area2DSlideBodyExited(Node body)
    {
        if (body is Player)
        {
            tween?.Kill();
        }
    }
    public void AddToScene()
    {
        timer.Start();
        Show();
    }
    public void RemoveFromScene()
    {
        Hide();
        tween?.Kill();
        timer.Stop();
        GlobalPosition = Vector2.Zero;
        RemovedFromScene?.Invoke(this);
    }
}

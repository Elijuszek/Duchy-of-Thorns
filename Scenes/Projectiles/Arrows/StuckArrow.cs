namespace DuchyOfThorns;

/// <summary>
/// A pooled arrow that sticks in something of wood. It stands on the ground below the arrow, so that whoever comes in front
/// of it covers it, and its picture is as high as the arrow flew.
/// </summary>
public partial class StuckArrow : Node2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    /// <summary>Drawn from its front end, around which it trembles.</summary>
    [Export] private Sprite2D picture = null!;
    [Export] private AudioStreamPlayer2D sound = null!;
    /// <summary>How long it stays, in seconds.</summary>
    [Export] private float staySeconds = 30;

    private const float TrembleSeconds = 0.2f;
    private const int Trembles = 5;
    private const float TrembleAngle = 0.12f;
    private const float FadeSeconds = 1.5f;

    /// <summary>What it sticks in.</summary>
    private Node? body;
    private Tween? tween;

    /// <summary>False when what it sticks in was broken, replaced or taken away.</summary>
    public bool IsHeld => IsInstanceValid(body) && body!.IsInsideTree() && (WallPiece.Of(body)?.IsInPlace(body) ?? true);

    /// <param name="position">On the ground below the arrow.</param>
    public void Stick(ProjectileType type, Vector2 position, float angle, Node stuckIn)
    {
        body = stuckIn;
        GlobalPosition = position;
        // In the picture, every kind of arrow has a row, with the one without its head at the right.
        picture.Frame = type switch
        {
            ProjectileType.FIRE_ARROW => 3,
            ProjectileType.STUN_ARROW => 5,
            _ => 1,
        };
        picture.Rotation = angle;
        picture.Position = new Vector2(0, -CharacterSprite.ChestHeight) + Vector2.FromAngle(angle) * -picture.Offset.X * picture.Scale.X;
        Modulate = Colors.White;
        sound.Play();
        tween = CreateTween();
        for (int i = 1; i <= Trembles; i++)
        {
            float swing = TrembleAngle * (Trembles - i) / Trembles * (i % 2 == 0 ? 1 : -1);
            tween.TweenProperty(picture, "rotation", angle + swing, TrembleSeconds / Trembles);
        }
        tween.TweenInterval(staySeconds);
        tween.TweenProperty(this, "modulate:a", 0, FadeSeconds);
        tween.TweenCallback(Callable.From(RemoveFromScene));
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        tween?.Kill();
        body = null;
        RemovedFromScene?.Invoke(this);
    }
}

namespace DuchyOfThorns;

/// <summary>
/// A building the player can walk into. The walls and roof disappear while the player is inside.
/// </summary>
public partial class EnterableBuilding : Building
{
    /// <summary>False for places to fight from, which stay open during a wave.</summary>
    [Export] private bool closesInWave = true;
    [Export] private Area2D insideArea = null!;
    /// <summary>The room, only there while the player is inside. A building of tiles always has it.</summary>
    [Export] private CanvasItem? inside;
    /// <summary>Shown while the door is closed.</summary>
    [Export] private Node2D? closedDoor;
    /// <summary>Blocks the doorway while the door is closed.</summary>
    [Export] private CollisionShape2D? doorway;
    /// <summary>Where its trader stands.</summary>
    [Export] private Marker2D? traderSpot;

    /// <summary>Raised when the room, with everybody in it, comes into sight or disappears.</summary>
    public event Action? InsideChanged;

    public bool HasPlayer { get; private set; }
    /// <summary>
    /// True while the room can be seen: from when the player walks in until the walls are back. Somebody who stands behind the
    /// building sees through its outside, but not who is in there.
    /// </summary>
    public bool ShowsInside => inside?.Visible ?? HasPlayer;
    public Vector2 TraderSpot => (traderSpot ?? (Node2D)this).GlobalPosition;

    /// <summary>Opens the door, or moves everyone out and closes it. Not for a physics callback.</summary>
    public void SetDoorOpen(bool open)
    {
        if (!closesInWave || closedDoor is null || doorway is null)
        {
            return;
        }
        if (!open)
        {
            foreach (Actor actor in insideArea.GetOverlappingBodies().OfType<Actor>())
            {
                actor.GlobalPosition = Doorstep;
                actor.ResetPhysicsInterpolation();
            }
        }
        closedDoor.Visible = !open;
        doorway.SetDeferred(CollisionShape2D.PropertyName.Disabled, open);
    }

    private void EnteredBuilding(Node2D body) => SetPlayerInside(body, true);
    private void ExitedBuilding(Node2D body) => SetPlayerInside(body, false);

    private void SetPlayerInside(Node2D body, bool isInside)
    {
        if (body is Player)
        {
            HasPlayer = isInside;
            Fade();
        }
    }

    protected override float Alpha => HasPlayer ? 0 : base.Alpha;

    protected override Tween Fade()
    {
        Tween fade = base.Fade();
        if (HasPlayer)
        {
            inside?.Show();
            InsideChanged?.Invoke();
        }
        else if (inside is not null)
        {
            fade.Chain().TweenCallback(Callable.From(HideInside));
        }
        return fade;
    }

    private void HideInside()
    {
        inside!.Hide();
        InsideChanged?.Invoke();
    }
}

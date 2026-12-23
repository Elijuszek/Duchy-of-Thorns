namespace DuchyOfThorns;

/// <summary>
/// A tower to fight from, also during a wave. Who walks into the door comes out on top, where no sword reaches and
/// shots go over the walls. The hatch leads back down, but not for who only walks past it.
/// On the map, somebody on top is where they are seen: at the place on the ground that is behind the platform.
/// </summary>
public partial class Watchtower : Building
{
    /// <summary>Where feet can be on the platform, from the origin of the tower.</summary>
    [Export] private Rect2 platform;
    [Export] private Rect2 hatch;
    /// <summary>Where the player comes out on top.</summary>
    [Export] private Vector2 arrival;
    /// <summary>For the archers who stand guard here.</summary>
    [Export] private Vector2[] posts = [];

    /// <summary>How long the player has to stay in the hatch to go down.</summary>
    private const double SecondsToClimbDown = 0.3;

    private Player? visitor;
    /// <summary>True once the player has stepped off the hatch after coming up.</summary>
    private bool leftHatch;
    private double secondsInHatch;

    public Vector2 PostOf(int archer) => GlobalPosition + posts[archer % posts.Length];

    private void DoorEntered(Node2D body)
    {
        if (body is Player { IsHighUp: false } player)
        {
            // Deferred: this is a physics callback, where bodies can't be moved.
            Callable.From(() => LetUp(player)).CallDeferred();
        }
    }

    private void LetUp(Player player)
    {
        visitor = player;
        leftHatch = false;
        secondsInHatch = 0;
        player.ClimbOn(this, GlobalPosition + arrival);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (visitor is null)
        {
            return;
        }
        if (!IsInstanceValid(visitor) || visitor.Tower != this)
        {
            visitor = null;
            return;
        }
        Vector2 feet = visitor.GlobalPosition - GlobalPosition;
        bool isInHatch = hatch.HasPoint(feet);
        leftHatch |= !isInHatch;
        secondsInHatch = isInHatch && leftHatch ? secondsInHatch + delta : 0;
        if (secondsInHatch > SecondsToClimbDown)
        {
            visitor.ClimbOff();
            visitor = null;
            return;
        }
        visitor.GlobalPosition = GlobalPosition + feet.Clamp(platform.Position, platform.End);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        // A tower that is replaced by a better one can't leave the player in the air.
        if (IsInstanceValid(visitor) && visitor!.Tower == this)
        {
            visitor.ClimbOff();
        }
    }
}

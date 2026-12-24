namespace DuchyOfThorns;

/// <summary>
/// A gate in the city wall. The people of the city walk through it, and enemies have to break it first.
/// It is open in peace. During a wave it opens for friends, while no enemy is near.
/// </summary>
public partial class Gate : WallPiece
{
    private static readonly StringName OpenAnimation = "Open";

    /// <summary>Physics ticks between two looks at who is near.</summary>
    private const int CheckInterval = 12;
    private const float FriendDistance = 90;
    private const float EnemyDistance = 200;

    [Export] private AnimationPlayer animationPlayer = null!;

    private bool isPeaceful = true;
    private bool isOpen;
    private int ticksToCheck;

    protected override bool LeadsThrough => true;

    public override bool IsInPlace(Node body) => base.IsInPlace(body) && !(body == barrier && isOpen);

    public void SetPeaceful(bool peaceful)
    {
        isPeaceful = peaceful;
        ticksToCheck = 0;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (--ticksToCheck > 0 || !IsStanding)
        {
            return;
        }
        ticksToCheck = CheckInterval;
        bool opens = isPeaceful || (IsNear(Team.PLAYER, FriendDistance) && !IsNear(Team.ENEMY, EnemyDistance));
        if (opens != isOpen)
        {
            isOpen = opens;
            if (isOpen)
            {
                animationPlayer.Play(OpenAnimation);
            }
            else
            {
                animationPlayer.PlayBackwards(OpenAnimation);
            }
        }
    }

    private bool IsNear(Team team, float distance) => Battlefield.Actors.Any(actor =>
        actor.Team == team && actor.GlobalPosition.DistanceTo(ClosestPoint(actor.GlobalPosition)) < distance);
}

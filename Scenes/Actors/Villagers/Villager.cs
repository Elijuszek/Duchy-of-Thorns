namespace DuchyOfThorns;

/// <summary>
/// Somebody who lives in the city: walks from one spot to another in peace, and runs home when a wave starts.
/// Villagers don't take part in battles: nobody attacks them, and nothing blocks them.
/// </summary>
public partial class Villager : Actor
{
    private enum Activity
    {
        RESTING,
        WALKING,
        RUNNING_HOME,
        HIDDEN
    }

    private const float RunSpeed = 130;
    private const float MinRestSeconds = 4;
    private const float MaxRestSeconds = 14;
    private const float FadeSeconds = 0.4f;

    [Export] private TroopLook[] looks = [];

    private VillagersManager manager = null!;
    private Marker2D spot = null!;
    private Activity activity = Activity.RESTING;
    private double restLeft;
    private Vector2[] path = [];
    private int pathIndex;
    private Tween? fade;

    /// <summary>Called once, before it enters the scene.</summary>
    public void Settle(VillagersManager home, Marker2D firstSpot)
    {
        manager = home;
        spot = firstSpot;
        Position = firstSpot.Position;
    }

    public override void _Ready()
    {
        base._Ready();
        character.TeamColor = CharacterChoices.ClothColors[CharacterChoices.ClothColors.Random()];
        character.Look = looks[Utilities.GetRandomInt(0, looks.Length)].Create();
        Facing = Vector2.FromAngle(spot.Rotation);
        Rest();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (activity == Activity.RESTING)
        {
            TurnToward(Vector2.FromAngle(spot.Rotation));
            restLeft -= delta;
            if (restLeft <= 0)
            {
                spot = manager.ChangeSpot(spot);
                Go(Activity.WALKING, spot.GlobalPosition);
            }
            return;
        }

        float speed = activity == Activity.RUNNING_HOME ? RunSpeed : Stats.Speed;
        if (pathIndex >= path.Length)
        {
            Arrive();
            return;
        }
        Direction = GlobalPosition.DirectionTo(path[pathIndex]);
        TurnToward(Direction);
        character.Move(speed);
        GlobalPosition = GlobalPosition.MoveToward(path[pathIndex], speed * (float)delta);
        if (GlobalPosition.IsEqualApprox(path[pathIndex]))
        {
            pathIndex++;
        }
    }

    /// <summary>Runs home and stays there, until <see cref="ComeOut"/>.</summary>
    public void HideAtHome() => Go(Activity.RUNNING_HOME, manager.ClosestHome(GlobalPosition));

    public void ComeOut()
    {
        Fade(1);
        Show();
        SetPhysicsProcess(true);
        Go(Activity.WALKING, spot.GlobalPosition);
    }

    private void Go(Activity how, Vector2 target)
    {
        activity = how;
        path = NavigationServer2D.MapGetPath(GetWorld2D().NavigationMap, GlobalPosition, target, optimize: true);
        pathIndex = 0;
    }

    private void Arrive()
    {
        character.Move(0);
        if (activity == Activity.WALKING)
        {
            Rest();
            return;
        }
        activity = Activity.HIDDEN;
        SetPhysicsProcess(false);
        Fade(0);
        fade!.TweenCallback(Callable.From(Hide));
    }

    private void Rest()
    {
        activity = Activity.RESTING;
        restLeft = Utilities.GetRandomFloat(MinRestSeconds, MaxRestSeconds);
    }

    private void Fade(float alpha)
    {
        fade?.Kill();
        fade = CreateTween();
        fade.TweenProperty(this, "modulate:a", alpha, FadeSeconds);
    }
}

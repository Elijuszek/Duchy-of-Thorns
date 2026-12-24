namespace DuchyOfThorns;

/// <summary>
/// Base class for all troops: walking, patrolling, finding enemies and attacking them.
///
/// Looking for a target and finding a path happen only a few times per second, in <see cref="Think"/>.
/// Every troop starts at a random moment, so that work is spread over the frames.
/// </summary>
public partial class Troop : Actor, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;
    /// <summary>Raised once when it leaves the battle: when it dies, before it falls, or when it is removed alive.</summary>
    public event Action<Troop>? LeftBattle;

    private const float PatrolRange = 50;
    /// <summary>Physics ticks between two decisions; 12 is five times per second.</summary>
    private const int ThinkInterval = 12;
    /// <summary>
    /// How close to a point of the path counts as reaching it. The paths keep 7 more pixels from a corner than a body needs
    /// (<c>agent_radius</c>); with less than those, it can turn there without touching the corner.
    /// </summary>
    private const float ReachedDistance = 5;
    /// <summary>In a crowd, being this close to the destination is good enough.</summary>
    private const float CrowdedReachedDistance = 48;
    /// <summary>A chased enemy must move this far before a new path is searched.</summary>
    private const float RepathDistance = 16;
    /// <summary>An attacking troop keeps attacking until the enemy is this much further than its attack range.</summary>
    private const float KeepAttackingRatio = 1.25f;
    /// <summary>How much further it sees and shoots from a tower.</summary>
    private const float TowerRangeRatio = 1.5f;
    /// <summary>How far ahead on its way it notices a closed gate.</summary>
    private const float NoticeWallDistance = 130;
    /// <summary>When this many attack a gate or a piece of wall, others go for one that is this close.</summary>
    private const int EnoughAttackers = 6;
    private const float OtherWallDistance = 260;
    /// <summary>Archers come this close to break something down, where the city's archers can reach them.</summary>
    private const float WallAttackDistance = 100;
    private const float FallSeconds = 0.9f;
    /// <summary>How long a dead troop stays, including the fall.</summary>
    private const float DeathSeconds = 2.5f;
    private const float FadeSeconds = 0.6f;

    [Export] private float detectionRange = 278;
    [Export] private float attackRange = 278;
    [Export] protected Weapon weapon = null!;
    [Export] protected Timer patrolTimer = null!;

    /// <summary>For the player to read.</summary>
    public float DamageWith(Stats stats) => weapon.Damage * stats.Get(DuchyOfThorns.Stats.DamageOf(weapon.DamageType));
    public float SecondsBetweenAttacks => weapon.SecondsBetweenAttacks;
    public float AttackRange => attackRange;

    public TroopState CurrentState { get; private set; } = TroopState.NONE;
    public Vector2 Origin { get; private set; }
    public Vector2 Destination { get; private set; }

    private Actor? enemy;
    /// <summary>The closed gate or piece of wall that an enemy of the city is breaking down, or walks to for that.</summary>
    private WallPiece? Wall
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            if (IsInstanceValid(field))
            {
                field!.Attackers--;
            }
            field = value;
            field?.Attackers += 1;
        }
    }
    /// <summary>Where it attacks.</summary>
    private Vector2 Target => Wall?.ClosestPoint(GlobalPosition) ?? enemy!.GlobalPosition;
    public override bool ShootsOver => base.ShootsOver || (Wall is null && enemy is { IsHighUp: true });
    private readonly Func<Actor, bool> canGoFor;
    /// <summary>Set by <see cref="Dress"/>, like what it wears.</summary>
    public TroopInfo Kind { get; private set; } = null!;
    private TroopGear? gear;
    private int ticksToThink;
    /// <summary>Away from actors that are too close; updated by <see cref="Think"/>.</summary>
    private Vector2 separation;
    private Vector2[] path = [];
    private int pathIndex;
    private Vector2 pathTarget;
    /// <summary>Which version of the map the path was made with. It changes when something is built or broken.</summary>
    private uint pathVersion;
    private Rid navigationMap;
    /// <summary>
    /// It walks, but something solid keeps it where it is. Others can push it behind a corner that it had already passed, and then
    /// the next point of its path lies behind the wall. A new path leads out from there.
    /// </summary>
    private bool isHeldUp;
    private Vector2 lastPlace;
    /// <summary>Less than this part of the way it could have walked.</summary>
    private const float HeldUpRatio = 0.25f;
    /// <summary>
    /// For so many decisions nobody pushes it, until it is past those who stand in its way. It also keeps its path so long: a new
    /// one can begin with a few steps back, and with another one after each of those it would never get on.
    /// </summary>
    private int unpushed;
    private const int UnpushedThinks = 5;
    private uint collisionLayer;
    private Tween? deathTween;

    public Troop() => canGoFor = CanGoFor;

    public override void _Ready()
    {
        base._Ready();
        // The world's default navigation map, which the map's NavigationRegion2D is part of.
        navigationMap = GetWorld2D().NavigationMap;
        collisionLayer = CollisionLayer;
        weapon.Initialize(this);
    }

    protected override void TurnWeapon(float angle) => weapon.Rotation = angle;

    /// <summary>Called for every troop in a pool when it is made, and when the city gives them something else.</summary>
    /// <param name="gear">What the city gives them, or null for what they wear of their own.</param>
    public void Dress(TroopInfo kind, TroopGear? gear)
    {
        Kind = kind;
        this.gear = gear;
        CharacterLook dressed = (gear?.Look ?? kind.Look).Create() with { Coat = kind.Look.Coat };
        string held = gear?.Weapon ?? weapon.Model;
        character.Style = weapon.Style;
        character.TeamColor = kind.Look.TeamColor;
        character.ChangeInto(weapon.IsLeftHanded ? dressed with { LeftHand = held } : dressed with { RightHand = held });
    }

    /// <summary>Places a troop taken from the pool and sends it to <paramref name="origin"/>.</summary>
    public void Spawn(Vector2 position, Vector2 origin)
    {
        Stats.Reset(gear?.Stats ?? Kind.Stats);
        GlobalPosition = position;
        ResetPhysicsInterpolation();
        Origin = origin;
        Destination = origin;
        Facing = position.DirectionTo(origin) is var direction && direction != Vector2.Zero ? direction : Vector2.Down;
        CollisionLayer = collisionLayer;
        ticksToThink = Utilities.GetRandomInt(1, ThinkInterval + 1);
        Battlefield.Enter(this);
        SetState(TroopState.ADVANCE);
    }

    /// <summary>Keeps it on top of a tower, where it was placed.</summary>
    public void StandGuardOn(Watchtower tower)
    {
        ClimbOn(tower, GlobalPosition);
        SetState(TroopState.GUARD);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CurrentState is TroopState.NONE or TroopState.DYING)
        {
            return;
        }
        if (UpdateStun(delta))
        {
            character.Move(0);
            Velocity = knockback;
            MoveAndSlide();
            return;
        }
        // An enemy that just died is replaced at once, and so is a wall that just broke.
        if (--ticksToThink <= 0 || enemy is { InBattle: false } || Wall is { IsStanding: false })
        {
            Think();
        }

        Vector2 velocity = knockback;
        float walkingSpeed = 0;
        switch (CurrentState)
        {
            case TroopState.ADVANCE when HasArrived():
                SetState(TroopState.PATROL);
                break;

            case TroopState.ADVANCE or TroopState.ENGAGE:
                velocity += GetWalkingVelocity();
                walkingSpeed = Stats.Speed;
                break;

            case TroopState.ATTACK:
                TurnToward(GlobalPosition.DirectionTo(Target));
                Attack();
                if (!IsHighUp)
                {
                    velocity += separation * Stats.Speed;
                }
                break;
        }

        character.Move(walkingSpeed, Direction);
        Velocity = velocity;
        if (velocity != Vector2.Zero)
        {
            MoveAndSlide();
        }
    }

    /// <summary>Picks a target, and whether to attack it, walk to it, or break down what is in the way.</summary>
    private void Think()
    {
        ticksToThink = ThinkInterval;
        float couldWalk = Stats.Speed * ThinkInterval * (float)GetPhysicsProcessDeltaTime();
        bool getsNowhere = unpushed == 0 && CurrentState is TroopState.ADVANCE or TroopState.ENGAGE
            && GlobalPosition.DistanceTo(lastPlace) < couldWalk * HeldUpRatio;
        lastPlace = GlobalPosition;
        isHeldUp = getsNowhere && GetSlideCollisionCount() > 0;
        // On the way to an enemy or a wall, others in front are a queue, which it waits in.
        unpushed = isHeldUp || (getsNowhere && CurrentState == TroopState.ADVANCE) ? UnpushedThinks : Math.Max(unpushed - 1, 0);
        separation = unpushed > 0 ? Vector2.Zero : Battlefield.GetSeparation(this);
        float sight = IsHighUp ? detectionRange * TowerRangeRatio : detectionRange;
        enemy = Battlefield.FindTarget(this, enemy, Battlefield.HuntingTeam == Team ? float.MaxValue : sight, canGoFor);
        if (enemy is not null && IsInRange(enemy.GlobalPosition) && HasClearShot(enemy))
        {
            Wall = null;
            StartState(TroopState.ATTACK);
        }
        else if (IsHighUp)
        {
            StartState(TroopState.GUARD);
        }
        // When the map changes, another gate or piece of wall can be open.
        else if (Wall is { IsStanding: true } && !IsPathOutdated && (enemy is null || Battlefield.IsWallBetween(GlobalPosition, enemy.GlobalPosition)))
        {
            GoForWall();
        }
        else
        {
            Wall = null;
            Walk();
            if (Team == Team.ENEMY && FindWallAhead() is WallPiece ahead)
            {
                Wall = ahead.Attackers < EnoughAttackers ? ahead : Battlefield.FindWall(GlobalPosition, OtherWallDistance) ?? ahead;
                GoForWall();
            }
        }
    }

    /// <summary>To the enemy it has seen, or on to where it was going.</summary>
    private void Walk()
    {
        if (enemy is not null)
        {
            WalkTo(enemy.GlobalPosition);
        }
        else if (CurrentState is TroopState.ENGAGE or TroopState.ATTACK)
        {
            SetState(TroopState.ADVANCE);
        }
        else if (CurrentState == TroopState.ADVANCE && (IsPathOutdated || isHeldUp))
        {
            FindPath(Destination);
        }
    }

    private void WalkTo(Vector2 target)
    {
        if (CurrentState != TroopState.ENGAGE || pathIndex >= path.Length || IsPathOutdated || isHeldUp || pathTarget.DistanceTo(target) > RepathDistance)
        {
            StartState(TroopState.ENGAGE);
            FindPath(target);
        }
    }

    private void GoForWall()
    {
        Vector2 point = Wall!.ClosestPoint(GlobalPosition);
        if (IsWithin(Mathf.Min(attackRange, WallAttackDistance), point) && HasClearShot(point))
        {
            StartState(TroopState.ATTACK);
        }
        else
        {
            WalkTo(point);
        }
    }

    private bool IsInRange(Vector2 target) => IsWithin(IsHighUp ? attackRange * TowerRangeRatio : attackRange, target);

    private bool IsWithin(float range, Vector2 target) =>
        GlobalPosition.DistanceTo(target) <= (CurrentState == TroopState.ATTACK ? range * KeepAttackingRatio : range);

    /// <summary>
    /// Leaves out who it can't get to. The city's own troops stay behind the walls while those hold, until they go
    /// after the last enemies.
    /// </summary>
    private bool CanGoFor(Actor target) => CanReach(target) || (IsInRange(target.GlobalPosition) && HasClearShot(target));

    private bool CanReach(Actor target) => !target.IsHighUp && !IsHighUp
        && (Team == Team.ENEMY || Battlefield.HuntingTeam == Team || !Battlefield.IsWallBetween(GlobalPosition, target.GlobalPosition));

    /// <summary>False when an attack can't reach somebody, however close; the troop then walks closer.</summary>
    protected virtual bool HasClearShot(Actor target) => !target.IsHighUp;

    /// <summary>The same for a place on a wall.</summary>
    protected virtual bool HasClearShot(Vector2 wall) => true;

    /// <summary>The first closed gate or piece of wall on its way that is close, or null.</summary>
    private WallPiece? FindWallAhead()
    {
        Vector2 from = GlobalPosition;
        float left = Mathf.Max(attackRange, NoticeWallDistance);
        for (int i = pathIndex; i < path.Length && left > 0; i++)
        {
            if (Battlefield.FindWallOn(from, from.MoveToward(path[i], left)) is WallPiece wall)
            {
                return wall;
            }
            left -= from.DistanceTo(path[i]);
            from = path[i];
        }
        return null;
    }

    /// <summary>The first solid thing between two places, or null.</summary>
    protected GodotObject? FindBody(Vector2 from, Vector2 to, uint layers)
    {
        using PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(from, to, layers);
        using Godot.Collections.Dictionary hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : hit["collider"].AsGodotObject();
    }

    private void StartState(TroopState state)
    {
        if (CurrentState != state)
        {
            SetState(state);
        }
    }

    private void SetState(TroopState newState)
    {
        CurrentState = newState;
        if (newState != TroopState.ATTACK && weapon.IsAttacking)
        {
            weapon.Cancel();
            character.StopAction();
        }
        if (newState == TroopState.PATROL)
        {
            patrolTimer.Start();
            return;
        }
        patrolTimer.Stop();
        if (newState == TroopState.ADVANCE)
        {
            FindPath(Destination);
        }
    }

    private void FindPath(Vector2 target)
    {
        pathTarget = target;
        path = NavigationServer2D.MapGetPath(navigationMap, GlobalPosition, target, optimize: true);
        pathVersion = NavigationServer2D.MapGetIterationId(navigationMap);
        pathIndex = 0;
    }

    private bool IsPathOutdated => pathVersion != NavigationServer2D.MapGetIterationId(navigationMap);

    private bool HasArrived()
    {
        SkipReachedPoints();
        return pathIndex >= path.Length ||
            (separation != Vector2.Zero && GlobalPosition.DistanceTo(path[^1]) < CrowdedReachedDistance);
    }

    private void SkipReachedPoints()
    {
        while (pathIndex < path.Length && GlobalPosition.DistanceTo(path[pathIndex]) < ReachedDistance)
        {
            pathIndex++;
        }
    }

    private Vector2 GetWalkingVelocity()
    {
        SkipReachedPoints();
        // At the end of the path to a chased enemy: walk straight at it until the next decision.
        Vector2 next = pathIndex < path.Length ? path[pathIndex] : pathTarget;
        Direction = GlobalPosition.DirectionTo(next);
        TurnToward(Direction);
        return (Direction + separation).LimitLength(1) * Stats.Speed;
    }

    private void Attack()
    {
        if (!weapon.CanAttack())
        {
            return;
        }
        weapon.Attack();
        character.PlayAttack(weapon.AttackDuration);
    }

    private void PatrolTimerTimeout()
    {
        Vector2 offset = new(Utilities.GetRandomFloat(-PatrolRange, PatrolRange), Utilities.GetRandomFloat(-PatrolRange, PatrolRange));
        Destination = NavigationServer2D.MapGetClosestPoint(navigationMap, Origin + offset);
        SetState(TroopState.ADVANCE);
    }

    public override void HandleHit(Hit hit, Vector2 impactPosition)
    {
        // Two hits can land in the same tick; the second one finds the troop already dead.
        if (CurrentState is TroopState.NONE or TroopState.DYING)
        {
            return;
        }
        float healthBefore = Stats.Health;
        float damage = Stats.TakeDamage(hit.Damage, hit.Type);
        // The player can be gone by the time an arrow lands.
        if (hit.Attacker is Player player && IsInstanceValid(player))
        {
            float taken = healthBefore - Stats.Health;
            player.GainExperience(hit.Type, Kind.Experience * taken / Stats.MaxHealth);
            player.StealLife(hit, taken);
        }
        if (Stats.Health <= 0)
        {
            Die();
            return;
        }
        ShowHit(damage, bleeds: damage > 9, impactPosition, hit.Critical);
        Stun(hit.StunSeconds);
    }

    protected override void Stun(float seconds)
    {
        if (seconds > 0 && weapon.IsAttacking)
        {
            weapon.Cancel();
        }
        base.Stun(seconds);
    }

    public override void Die()
    {
        if (Kind.Gold > 0)
        {
            Globals.Instance.DropCoins(Kind.Gold, GlobalPosition, true);
        }
        if (Kind.RollDrop() is ItemInfo item)
        {
            Globals.Instance.DropItem(item, GlobalPosition);
        }
        SetState(TroopState.DYING);
        Wall = null;
        Battlefield.Leave(this);
        StopKnockback();
        EndStun();
        // Deferred: a hit comes from a physics callback, where the physics world can't change.
        SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, 0);
        character.Play(CharacterAnimations.Death, FallSeconds, held: true);
        deathTween = CreateTween();
        deathTween.TweenProperty(this, "modulate:a", 0, FadeSeconds).SetDelay(DeathSeconds - FadeSeconds);
        deathTween.TweenCallback(Callable.From(RemoveFromScene));
        LeaveBattle();
    }

    private void LeaveBattle()
    {
        // Cleared first: a listener can spawn the next troop, or end the wave.
        Action<Troop>? listeners = LeftBattle;
        LeftBattle = null;
        listeners?.Invoke(this);
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        Battlefield.Leave(this);
        SetState(TroopState.NONE);
        enemy = null;
        Wall = null;
        if (IsHighUp)
        {
            ClimbOff();
        }
        separation = Vector2.Zero;
        StopKnockback();
        EndStun();
        deathTween?.Kill();
        Modulate = Colors.White;
        character.StopAction();
        Velocity = Vector2.Zero;
        GlobalPosition = Vector2.Zero;
        RemovedFromScene?.Invoke(this);
        LeaveBattle();
    }
}

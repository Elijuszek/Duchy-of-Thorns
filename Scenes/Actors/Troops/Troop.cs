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

    private const float PatrolRange = 50;
    /// <summary>Physics ticks between two decisions; 12 is five times per second.</summary>
    private const int ThinkInterval = 12;
    /// <summary>How close to a point of the path counts as reaching it.</summary>
    private const float ReachedDistance = 8;
    /// <summary>In a crowd, being this close to the destination is good enough.</summary>
    private const float CrowdedReachedDistance = 48;
    /// <summary>A chased enemy must move this far before a new path is searched.</summary>
    private const float RepathDistance = 16;
    /// <summary>An attacking troop keeps attacking until the enemy is this much further than its attack range.</summary>
    private const float KeepAttackingRatio = 1.25f;

    [Export] private float detectionRange = 278;
    [Export] private float attackRange = 278;
    [Export] protected AnimationPlayer animationPlayer = null!;
    [Export] protected Weapon weapon = null!;
    [Export] protected Timer patrolTimer = null!;

    public TroopState CurrentState { get; private set; } = TroopState.NONE;
    public Vector2 Origin { get; private set; }
    public Vector2 Destination { get; private set; }

    private Actor? enemy;
    private int gold;
    private int ticksToThink;
    /// <summary>Away from actors that are too close; updated by <see cref="Think"/>.</summary>
    private Vector2 separation;
    private Vector2[] path = [];
    private int pathIndex;
    private Vector2 pathTarget;
    private Rid navigationMap;
    /// <summary>The idle or walk animation this troop last started; it is only restarted when it changes.</summary>
    private StringName? movementAnimation;
    private bool attackAnimationPlaying;

    public override void _Ready()
    {
        base._Ready();
        // The world's default navigation map, which the map's NavigationRegion2D is part of.
        navigationMap = GetWorld2D().NavigationMap;
        animationPlayer.AnimationFinished += name => attackAnimationPlaying &= name != AnimationNames.Attack;
        weapon.Initialize(this);
    }

    /// <summary>Places a troop taken from the pool and sends it to <paramref name="origin"/>.</summary>
    public void Spawn(TroopInfo info, Vector2 position, Vector2 origin)
    {
        Stats.Reset(info.Stats);
        gold = info.Gold;
        GlobalPosition = position;
        ResetPhysicsInterpolation();
        Origin = origin;
        Destination = origin;
        ticksToThink = Utilities.GetRandomInt(1, ThinkInterval + 1);
        Battlefield.Enter(this);
        SetState(TroopState.ADVANCE);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CurrentState == TroopState.NONE)
        {
            return;
        }
        // An enemy that just died is replaced at once.
        if (--ticksToThink <= 0 || enemy is { InBattle: false })
        {
            Think();
        }

        Vector2 velocity = knockback;
        switch (CurrentState)
        {
            case TroopState.ADVANCE when HasArrived():
                SetState(TroopState.PATROL);
                break;

            case TroopState.ADVANCE or TroopState.ENGAGE:
                velocity += GetWalkingVelocity();
                break;

            case TroopState.ATTACK:
                RotateToward(enemy!.GlobalPosition);
                Attack();
                velocity += separation * Stats.Speed;
                break;
        }

        Velocity = velocity;
        if (velocity != Vector2.Zero)
        {
            MoveAndSlide();
        }
    }

    /// <summary>Picks a target, and whether to chase or attack it.</summary>
    private void Think()
    {
        ticksToThink = ThinkInterval;
        separation = Battlefield.GetSeparation(this);
        enemy = Battlefield.FindTarget(this, enemy, detectionRange);
        if (enemy is null)
        {
            if (CurrentState is TroopState.ENGAGE or TroopState.ATTACK)
            {
                SetState(TroopState.ADVANCE);
            }
            return;
        }

        Vector2 enemyPosition = enemy.GlobalPosition;
        float range = CurrentState == TroopState.ATTACK ? attackRange * KeepAttackingRatio : attackRange;
        if (GlobalPosition.DistanceTo(enemyPosition) <= range)
        {
            if (CurrentState != TroopState.ATTACK)
            {
                SetState(TroopState.ATTACK);
            }
            return;
        }
        if (CurrentState != TroopState.ENGAGE)
        {
            SetState(TroopState.ENGAGE);
            FindPath(enemyPosition);
        }
        else if (pathIndex >= path.Length || pathTarget.DistanceTo(enemyPosition) > RepathDistance)
        {
            FindPath(enemyPosition);
        }
    }

    private void SetState(TroopState newState)
    {
        CurrentState = newState;
        if (newState == TroopState.PATROL)
        {
            patrolTimer.Start();
            PlayMovementAnimation(AnimationNames.Idle);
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
        pathIndex = 0;
    }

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
        RotateToward(Direction.Angle());
        PlayMovementAnimation(AnimationNames.Walk);
        return (Direction + separation).LimitLength(1) * Stats.Speed;
    }

    /// <summary>Plays the idle or walk animation (with the weapon's) unless it is already playing.</summary>
    protected void PlayMovementAnimation(StringName animation)
    {
        if (animation == movementAnimation)
        {
            return;
        }
        movementAnimation = animation;
        attackAnimationPlaying = false;
        if (animation == AnimationNames.Walk)
        {
            weapon.Walking();
        }
        else
        {
            weapon.Idle();
        }
        animationPlayer.Play(animation);
    }

    private void Attack()
    {
        if (attackAnimationPlaying || !weapon.CanAttack())
        {
            return;
        }
        weapon.Attack();
        movementAnimation = null;
        attackAnimationPlaying = true;
        float customSpeed = (float)(animationPlayer.GetAnimation(AnimationNames.Attack).Length / weapon.AttackDuration);
        animationPlayer.Play(AnimationNames.Attack, -1, customSpeed);
    }

    private void PatrolTimerTimeout()
    {
        Vector2 offset = new(Utilities.GetRandomFloat(-PatrolRange, PatrolRange), Utilities.GetRandomFloat(-PatrolRange, PatrolRange));
        Destination = NavigationServer2D.MapGetClosestPoint(navigationMap, Origin + offset);
        SetState(TroopState.ADVANCE);
    }

    public override void HandleHit(float baseDamage, DamageType type, Vector2 impactPosition)
    {
        // Two hits can land in the same tick; the second one finds the troop already back in its pool.
        if (CurrentState == TroopState.NONE)
        {
            return;
        }
        float damage = Stats.TakeDamage(baseDamage, type);
        if (Stats.Health <= 0)
        {
            // TODO: animation doesn't play (FootmanEnemy)
            // animationPlayer.Play("Death");
            Die();
            return;
        }
        if (damage > 9)
        {
            Globals.Instance.SpillBlood(GlobalPosition, impactPosition.DirectionTo(GlobalPosition).Angle());
        }
        Globals.Instance.ShowDamage(ShownDamage(damage), DamagePopupType.Damage, this);
    }

    public override void Die()
    {
        if (gold > 0)
        {
            Globals.Instance.DropCoins(gold, GlobalPosition, true);
        }
        RemoveFromScene();
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        Battlefield.Leave(this);
        SetState(TroopState.NONE);
        enemy = null;
        separation = Vector2.Zero;
        StopKnockback();
        movementAnimation = null;
        attackAnimationPlaying = false;
        Velocity = Vector2.Zero;
        GlobalPosition = Vector2.Zero;
        RemovedFromScene?.Invoke(this);
    }
}

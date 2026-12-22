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
    /// <summary>How close to a point of the path counts as reaching it.</summary>
    private const float ReachedDistance = 8;
    /// <summary>In a crowd, being this close to the destination is good enough.</summary>
    private const float CrowdedReachedDistance = 48;
    /// <summary>A chased enemy must move this far before a new path is searched.</summary>
    private const float RepathDistance = 16;
    /// <summary>An attacking troop keeps attacking until the enemy is this much further than its attack range.</summary>
    private const float KeepAttackingRatio = 1.25f;
    private const float FallSeconds = 0.9f;
    /// <summary>How long a dead troop stays, including the fall.</summary>
    private const float DeathSeconds = 2.5f;
    private const float FadeSeconds = 0.6f;

    [Export] private float detectionRange = 278;
    [Export] private float attackRange = 278;
    [Export] protected Weapon weapon = null!;
    [Export] protected Timer patrolTimer = null!;

    public TroopState CurrentState { get; private set; } = TroopState.NONE;
    public Vector2 Origin { get; private set; }
    public Vector2 Destination { get; private set; }

    private Actor? enemy;
    /// <summary>What it is now; set by <see cref="Spawn"/>.</summary>
    private TroopInfo? kind;
    private int ticksToThink;
    /// <summary>Away from actors that are too close; updated by <see cref="Think"/>.</summary>
    private Vector2 separation;
    private Vector2[] path = [];
    private int pathIndex;
    private Vector2 pathTarget;
    private Rid navigationMap;
    private uint collisionLayer;
    private Tween? deathTween;

    public override void _Ready()
    {
        base._Ready();
        // The world's default navigation map, which the map's NavigationRegion2D is part of.
        navigationMap = GetWorld2D().NavigationMap;
        collisionLayer = CollisionLayer;
        weapon.Initialize(this);
    }

    protected override void TurnWeapon(float angle) => weapon.Rotation = angle;

    /// <summary>Makes its outfit ahead of time.</summary>
    public void PrepareLook() => CharacterRenderer.Current?.Meshes.Get(character.Look);

    /// <summary>Called once for every troop in a pool.</summary>
    public void Dress(TroopLook look)
    {
        CharacterLook dressed = look.Create();
        character.Style = weapon.Style;
        character.TeamColor = look.TeamColor;
        character.Look = weapon.IsLeftHanded ? dressed with { LeftHand = weapon.Model } : dressed with { RightHand = weapon.Model };
    }

    /// <summary>Places a troop taken from the pool and sends it to <paramref name="origin"/>.</summary>
    public void Spawn(TroopInfo info, Vector2 position, Vector2 origin)
    {
        Stats.Reset(info.Stats);
        kind = info;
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
        // An enemy that just died is replaced at once.
        if (--ticksToThink <= 0 || enemy is { InBattle: false })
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
                TurnToward(GlobalPosition.DirectionTo(enemy!.GlobalPosition));
                Attack();
                velocity += separation * Stats.Speed;
                break;
        }

        character.Move(walkingSpeed, Direction);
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
        enemy = Battlefield.FindTarget(this, enemy, Battlefield.HuntingTeam == Team ? float.MaxValue : detectionRange);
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
        if (GlobalPosition.DistanceTo(enemyPosition) <= range && HasClearShot(enemyPosition))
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

    /// <summary>False when something solid stands in the way of an attack; the troop then walks closer.</summary>
    protected virtual bool HasClearShot(Vector2 target) => true;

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
            player.GainExperience(hit.Type, kind!.Experience * taken / Stats.MaxHealth);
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
        if (kind!.Gold > 0)
        {
            Globals.Instance.DropCoins(kind.Gold, GlobalPosition, true);
        }
        if (kind.RollDrop() is ItemInfo item)
        {
            Globals.Instance.DropItem(item, GlobalPosition);
        }
        SetState(TroopState.DYING);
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

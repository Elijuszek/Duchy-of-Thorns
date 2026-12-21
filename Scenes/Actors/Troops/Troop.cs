namespace DuchyOfThorns;

/// <summary>
/// Base class for all troops: navigation, patrolling, detecting enemies and attacking them.
/// <see cref="Infantry"/> chases an enemy into melee range first; <see cref="Ranged"/> attacks as soon as it sees one.
/// </summary>
public partial class Troop : Actor, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    private const float PatrolRange = 50f;

    [Export] protected AnimationPlayer animationPlayer = null!;
    [Export] protected Weapon weapon = null!;
    [Export] protected Timer patrolTimer = null!;
    [Export] protected Area2D detectionZone = null!;
    [Export] protected NavigationAgent2D navAgent = null!;

    public TroopState CurrentState { get; private set; } = TroopState.NONE;
    public Vector2 Origin { get; private set; }
    public Vector2 Destination { get; private set; }

    protected Actor? enemy;
    private Rid navigationMap;
    /// <summary>The idle or walk animation this troop last started; it is only restarted when it changes.</summary>
    private StringName? movementAnimation;
    private bool attackAnimationPlaying;

    /// <summary>The state a troop switches to when an enemy enters its detection zone.</summary>
    protected virtual TroopState StateOnEnemyDetected => TroopState.ENGAGE;

    public override void _Ready()
    {
        base._Ready();
        // The agent uses the world's default navigation map, which the map's NavigationRegion2D is part of.
        navigationMap = GetWorld2D().NavigationMap;
        navAgent.VelocityComputed += OnVelocityComputed;
        navAgent.TargetPosition = GlobalPosition;
        animationPlayer.AnimationFinished += name => attackAnimationPlaying &= name != AnimationNames.Attack;
        weapon.Initialize(Team);
    }

    /// <summary>Places a troop taken from the pool and sends it to <paramref name="origin"/>.</summary>
    public void Spawn(Stats stats, Vector2 position, Vector2 origin)
    {
        Stats = stats;
        navAgent.MaxSpeed = Stats.Speed;
        GlobalPosition = position;
        ResetPhysicsInterpolation();
        Origin = origin;
        Destination = origin;
        SetState(TroopState.ADVANCE);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (enemy is not null && !IsInstanceValid(enemy))
        {
            enemy = null;
        }
        switch (CurrentState)
        {
            case TroopState.NONE:
                return;

            case TroopState.PATROL:
                Velocity = knockback;
                break;

            case TroopState.ADVANCE:
                if (navAgent.IsTargetReached())
                {
                    SetState(TroopState.PATROL);
                    return;
                }
                MoveAlongPath();
                break;

            case TroopState.ENGAGE or TroopState.ATTACK when enemy is null:
                SetState(TroopState.ADVANCE);
                break;

            case TroopState.ENGAGE:
                navAgent.TargetPosition = enemy.GlobalPosition; // The enemy moves, so the target follows it.
                MoveAlongPath();
                break;

            case TroopState.ATTACK:
                RotateToward(enemy.GlobalPosition);
                Attack();
                Velocity = knockback;
                break;
        }
        MoveAndSlide();
    }

    /// <summary>Switches state. Setting the current state again applies it again (for example a new target).</summary>
    public void SetState(TroopState newState)
    {
        switch (newState)
        {
            case TroopState.ADVANCE:
                patrolTimer.Stop();
                navAgent.TargetPosition = Destination;
                navAgent.AvoidanceEnabled = true;
                RefreshDetectionZone();
                break;

            case TroopState.PATROL:
                patrolTimer.Start();
                navAgent.AvoidanceEnabled = false;
                Velocity = Vector2.Zero;
                PlayMovementAnimation(AnimationNames.Idle);
                break;

            case TroopState.ENGAGE:
                patrolTimer.Stop();
                navAgent.AvoidanceEnabled = true;
                break;

            case TroopState.ATTACK:
                patrolTimer.Stop();
                navAgent.AvoidanceEnabled = false;
                Velocity = Vector2.Zero;
                break;

            case TroopState.NONE:
                patrolTimer.Stop();
                navAgent.AvoidanceEnabled = false;
                break;
        }
        CurrentState = newState;
    }

    private void MoveAlongPath()
    {
        Vector2 nextPosition = navAgent.GetNextPathPosition();
        Direction = GlobalPosition.DirectionTo(nextPosition);
        navAgent.Velocity = Velocity + Direction * Stats.Speed + knockback; // Emits VelocityComputed
        RotateToward(nextPosition);
    }

    private void OnVelocityComputed(Vector2 safeVelocity)
    {
        Velocity = safeVelocity + knockback;
        PlayMovementAnimation(AnimationNames.Walk);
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

    private void RefreshDetectionZone()
    {
        detectionZone.SetDeferred(Area2D.PropertyName.Monitoring, false);
        detectionZone.SetDeferred(Area2D.PropertyName.Monitoring, true);
    }

    // The detection zone's mask only contains the opposing team, set per troop scene.
    private void DetectionZoneBodyEntered(Node2D body)
    {
        if (body is Actor actor && actor.Team != Team &&
            CurrentState != TroopState.ENGAGE && CurrentState != TroopState.ATTACK)
        {
            enemy = actor;
            SetState(StateOnEnemyDetected);
        }
    }

    private void DetectionZoneBodyExited(Node2D body)
    {
        if (body == enemy && !IsQueuedForDeletion())
        {
            SetState(TroopState.ADVANCE);
            enemy = null;
            RefreshDetectionZone();
        }
    }

    private void PatrolTimerTimeout()
    {
        Vector2 offset = new(Utilities.GetRandomFloat(-PatrolRange, PatrolRange), Utilities.GetRandomFloat(-PatrolRange, PatrolRange));
        Destination = NavigationServer2D.MapGetClosestPoint(navigationMap, Origin + offset);
        SetState(TroopState.ADVANCE);
    }

    public override void HandleHit(float baseDamage, Vector2 impactPosition)
    {
        float damage = Mathf.Clamp(baseDamage - Stats.Armour, 0, Stats.MaxHealth);
        Stats.Health -= damage;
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
        Globals.Instance.ShowDamage((int)damage, DamagePopupType.Damage, this);
    }

    public override void Die()
    {
        if (Stats.Gold > 0)
        {
            Globals.Instance.DropCoins(Stats.Gold, GlobalPosition, true);
        }
        RemoveFromScene();
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        SetState(TroopState.NONE);
        enemy = null;
        movementAnimation = null;
        attackAnimationPlaying = false;
        Velocity = Vector2.Zero;
        GlobalPosition = Vector2.Zero;
        RemovedFromScene?.Invoke(this);
    }
}

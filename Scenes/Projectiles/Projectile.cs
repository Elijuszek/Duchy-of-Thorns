namespace DuchyOfThorns;

/// <summary>
/// A pooled projectile (arrow, fire arrow, spell). It flies in a straight line until it hits
/// something or has travelled <see cref="Range"/>. Each kind is a scene with different exports.
/// It is drawn at the height of a chest, while its collision shape follows the ground below it, where the
/// shapes of characters, trees and walls are.
/// </summary>
public partial class Projectile : Area2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;
    [Export] public ProjectileType Type { get; set; }
    /// <summary>Pixels per second.</summary>
    [Export] public float Speed { get; set; } = 240;
    [Export] public float Damage { get; set; } = 35;
    /// <summary>Distance in pixels before the projectile is removed.</summary>
    [Export] public float Range { get; set; } = 600;
    /// <summary>When true, flying into a fireplace turns this projectile into a fire arrow (an arrow); otherwise it flies through.</summary>
    [Export] private bool catchesFire;
    /// <summary>Particles that trail the projectile while it flies, such as fire and embers.</summary>
    [Export] private GpuParticles2D[] trailParticles = [];
    [Export] protected AudioStreamPlayer2D flyingSound = null!;
    [Export] private CollisionShape2D collisionShape = null!;

    private float traveledDistance;
    private Vector2 direction = Vector2.Zero;
    private Team team;
    private DamageType damageType;

    public override void _PhysicsProcess(double delta)
    {
        if (direction == Vector2.Zero)
        {
            return;
        }
        float moveAmount = (float)delta * Speed;
        GlobalPosition += direction * moveAmount;
        traveledDistance += moveAmount;
        if (traveledDistance > Range)
        {
            RemoveFromScene();
        }
    }

    /// <summary>The point on the ground below it.</summary>
    private Vector2 GroundPosition => GlobalPosition + Vector2.Down * CharacterSprite.ChestHeight;

    /// <summary>Starts a projectile taken from the pool, above a <paramref name="position"/> on the ground.</summary>
    public void Launch(float damage, DamageType damageType, Team team, Vector2 position, Vector2 direction)
    {
        Damage = damage;
        this.damageType = damageType;
        this.team = team;
        // Only the opposing team's actors are detected; obstacles and walls stay in the mask.
        CollisionMask = CollisionLayers.WithOpponentsOf(CollisionMask, team);
        GlobalPosition = position + Vector2.Up * CharacterSprite.ChestHeight;
        this.direction = direction;
        Rotation = direction.Angle();
        collisionShape.Position = GlobalTransform.AffineInverse() * GroundPosition;
        ResetPhysicsInterpolation();
    }

    private void OnBodyEntered(Node body)
    {
        switch (body)
        {
            case Actor actor when actor.Team != team:
                actor.HandleHit(Damage, damageType, GroundPosition);
                RemoveFromScene();
                break;
            case Actor:
                break;
            case Fireplace fireplace when catchesFire:
                fireplace.SetOnFire(Damage * 2, damageType, team, GroundPosition, direction);
                RemoveFromScene();
                break;
            case Fireplace:
                break;
            default:
                RemoveFromScene();
                break;
        }
    }

    public void AddToScene()
    {
        flyingSound.Play();
        foreach (GpuParticles2D particles in trailParticles)
        {
            particles.Emitting = true;
        }
        Show();
    }

    public void RemoveFromScene()
    {
        Hide();
        flyingSound.Stop();
        foreach (GpuParticles2D particles in trailParticles)
        {
            particles.Emitting = false;
        }
        direction = Vector2.Zero;
        GlobalPosition = Vector2.Zero;
        traveledDistance = 0;
        Rotation = 0;
        RemovedFromScene?.Invoke(this);
    }
}

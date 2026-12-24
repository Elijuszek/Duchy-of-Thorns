namespace DuchyOfThorns;

/// <summary>
/// A pooled projectile (arrow, fire arrow, spell). It flies in a straight line until it hits
/// something or has travelled <see cref="Range"/>. Each kind is a scene with different exports.
/// It is drawn at the height of a chest, while its collision shape follows the ground below it, where the
/// shapes of trees and walls are. Characters are hit where it is seen to go through them (<see cref="Battlefield.FindHit"/>).
/// </summary>
public partial class Projectile : Area2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;
    [Export] public ProjectileType Type { get; set; }
    /// <summary>Pixels per second.</summary>
    [Export] public float Speed { get; set; } = 240;
    /// <summary>Distance in pixels before the projectile is removed.</summary>
    [Export] public float Range { get; set; } = 600;
    /// <summary>When true, flying through the flames of a fireplace turns this projectile into a fire arrow.</summary>
    [Export] private bool catchesFire;
    /// <summary>Particles that trail the projectile while it flies, such as fire and embers.</summary>
    [Export] private GpuParticles2D[] trailParticles = [];
    /// <summary>Of what hits characters, in pixels.</summary>
    [Export] private float hitRadius = 2;
    [Export] protected AudioStreamPlayer2D flyingSound = null!;
    [Export] private CollisionShape2D collisionShape = null!;

    private float traveledDistance;
    private Vector2 direction = Vector2.Zero;
    private Shot shot;
    private Vector2 normalScale;
    /// <summary>What stops it. Enemies also hit gates, which people of the city shoot through.</summary>
    private uint obstacles;
    /// <summary>What flies down the screen more than this hits the back of a tree or wall, which can't be seen.</summary>
    private const float MostDown = 0.35f;

    public override void _Ready()
    {
        normalScale = Scale;
        // Only obstacles and walls stop it with their shapes.
        obstacles = CollisionLayers.WithoutActors(CollisionMask);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (direction == Vector2.Zero)
        {
            return;
        }
        // It starts at the tip of the weapon, which can be past somebody who stands very close.
        if (traveledDistance == 0 && (TryHit(shot.Position - direction * Projective.MuzzleDistance / 2) || TryHit(shot.Position)))
        {
            return;
        }
        float moveAmount = (float)delta * Speed * shot.Speed;
        GlobalPosition += direction * moveAmount;
        traveledDistance += moveAmount;
        if (TryHit(GroundPosition))
        {
            return;
        }
        if (catchesFire && Fireplace.FindFire(GlobalPosition) is Fireplace fire)
        {
            Shot burning = shot with { Hit = shot.Hit with { Damage = shot.Hit.Damage * 2 }, Position = GroundPosition };
            RemoveFromScene();
            fire.SetOnFire(burning);
            return;
        }
        if (traveledDistance > Range * shot.Range)
        {
            RemoveFromScene();
        }
    }

    /// <summary>Hits who is seen at a spot, and ends the flight.</summary>
    private bool TryHit(Vector2 ground)
    {
        if (Battlefield.FindHit(ground, hitRadius * shot.Size, shot.Hit.Team, shot.FliesOver) is not Actor target)
        {
            return false;
        }
        Hit hit = shot.Hit;
        RemoveFromScene();
        target.HandleHit(hit, ground);
        return true;
    }

    /// <summary>The point on the ground below it.</summary>
    private Vector2 GroundPosition => GlobalPosition + Vector2.Down * CharacterSprite.ChestHeight;

    /// <summary>Starts a projectile taken from the pool, above a point on the ground.</summary>
    public void Launch(Shot newShot)
    {
        shot = newShot;
        Scale = normalScale * shot.Size;
        GlobalPosition = shot.Position + Vector2.Up * CharacterSprite.ChestHeight;
        direction = shot.Direction;
        CollisionMask = shot.FliesOver ? 0 : obstacles | CollisionLayers.GatesFor(shot.Hit.Team);
        Rotation = direction.Angle();
        collisionShape.Position = GlobalTransform.AffineInverse() * GroundPosition;
        ResetPhysicsInterpolation();
    }

    private void OnBodyEntered(Node body)
    {
        // It can touch two bodies at once, such as the tower and the door of a gate.
        if (direction == Vector2.Zero)
        {
            return;
        }
        if (shot.Hit.Team == Team.ENEMY)
        {
            WallPiece.Of(body)?.TakeHit(shot.Hit);
        }
        if (Type is ProjectileType.ARROW or ProjectileType.FIRE_ARROW or ProjectileType.STUN_ARROW && direction.Y <= MostDown)
        {
            Globals.Instance.StopArrow(Type, GroundPosition, Rotation, body);
        }
        RemoveFromScene();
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

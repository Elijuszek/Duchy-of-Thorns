using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Projectile manager is dedicated to handle fired and removed projectiles in the scene
/// It also increases performance by using object pooling (projectiles will be instantiated only ounce)
/// Projectile manager mustn't be blocked by any other body in the scene, because collision 
/// will trigger unwanted arrowRemoved event
/// </summary>
public partial class ProjectileManager : Node2D
{
    [Export] private int startingCount = 10;
    [Export] private PackedScene arrowScene = null!;
    [Export] private PackedScene fireArrowScene = null!;
    [Export] private PackedScene fireSpellScene = null!;

    private Dictionary<ProjectileType, ObjectPool<Projectile>> projectilePool = null!;

    public override void _Ready()
    {
        base._Ready();
        projectilePool = new Dictionary<ProjectileType, ObjectPool<Projectile>>()
        {
            { ProjectileType.ARROW,  new ObjectPool<Projectile>(this, 
            arrowScene, startingCount)},
            { ProjectileType.FIRE_ARROW,  new ObjectPool<Projectile>(this, 
            fireArrowScene, startingCount)},
            { ProjectileType.FIRE_SPELL,  new ObjectPool<Projectile>(this,
            fireSpellScene, startingCount)}
        };
    }

    public void HandleProjectileFired(ProjectileType type, float damage, DamageType damageType, Team team, Vector2 position, Vector2 direction)
        => projectilePool[type].Take().Launch(damage, damageType, team, position, direction);
}

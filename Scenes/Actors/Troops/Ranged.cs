namespace DuchyOfThorns;

/// <summary>
/// Ranged troop: shoots as soon as its weapon is drawn, and only when nothing solid is in the way.
/// </summary>
public partial class Ranged : Troop
{
    private const float ShotSeconds = 0.35f;
    /// <summary>Half the width of the widest projectile, the fire spell.</summary>
    private const float ProjectileRadius = 10;

    /// <summary>Checks both edges of the projectile's way, so it can't get caught on a corner.</summary>
    protected override bool HasClearShot(Vector2 target)
    {
        Vector2 start = weapon.GlobalPosition;
        Vector2 side = start.DirectionTo(target).Orthogonal() * ProjectileRadius;
        return IsClear(start + side, target + side) && IsClear(start - side, target - side);
    }

    private bool IsClear(Vector2 from, Vector2 to)
    {
        using PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(from, to, CollisionLayers.Obstacle);
        using Godot.Collections.Dictionary hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
        // Projectiles fly through a fire.
        return hit.Count == 0 || hit["collider"].AsGodotObject() is Fireplace;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (weapon is Projective { IsReady: true } projective)
        {
            projective.Shoot();
            // Troops never run out of ammo.
            projective.SetCurrentAmmo(projective.MaxAmmo);
            character.Play(CharacterAnimations.ShotOf(projective.Style), ShotSeconds);
        }
    }
}

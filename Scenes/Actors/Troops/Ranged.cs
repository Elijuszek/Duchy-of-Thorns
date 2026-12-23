namespace DuchyOfThorns;

/// <summary>
/// Ranged troop: shoots as soon as its weapon is drawn, and only when nothing solid is in the way.
/// </summary>
public partial class Ranged : Troop
{
    private const float ShotSeconds = 0.35f;
    /// <summary>Half the width of the widest projectile, the fire spell.</summary>
    private const float ProjectileRadius = 10;

    protected override bool HasClearShot(Actor target) => IsHighUp || target.IsHighUp || HasClearWay(target.GlobalPosition);

    /// <summary>What it hits there is the wall itself, or the piece next to it.</summary>
    protected override bool HasClearShot(Vector2 wall)
    {
        Vector2 start = weapon.GlobalPosition;
        // A little further, or it could end just before the wall.
        Vector2 end = wall + start.DirectionTo(wall) * ProjectileRadius;
        return WallPiece.Of(FindBody(start, end, CollisionLayers.Obstacle | CollisionLayers.Wall)) is not null;
    }

    /// <summary>Checks both edges of the projectile's way, so it can't get caught on a corner.</summary>
    private bool HasClearWay(Vector2 target)
    {
        uint obstacles = CollisionLayers.Obstacle | CollisionLayers.GatesFor(Team);
        Vector2 start = weapon.GlobalPosition;
        Vector2 side = start.DirectionTo(target).Orthogonal() * ProjectileRadius;
        return FindBody(start + side, target + side, obstacles) is null && FindBody(start - side, target - side, obstacles) is null;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (weapon is Projective { IsReady: true } projective)
        {
            projective.Shoot();
            character.Play(CharacterAnimations.ShotOf(projective.Style), ShotSeconds);
        }
    }
}

namespace DuchyOfThorns;

/// <summary>
/// A projectile that leaves a weapon.
/// </summary>
/// <param name="Position">On the ground.</param>
/// <param name="Size">1 is the normal size, and the same for the speed and the range.</param>
/// <param name="FliesOver">True from or to the top of a tower: walls and trees don't stop it.</param>
public readonly record struct Shot(ProjectileType Type, Hit Hit, Vector2 Position, Vector2 Direction, float Size = 1, float Speed = 1, float Range = 1, bool FliesOver = false);

/// <summary>
/// What a skill makes of the next shot of a bow or staff.
/// </summary>
/// <param name="Damage">Times the damage of a normal shot, for each projectile.</param>
/// <param name="Count">Projectiles at once. Each arrow counts as ammo.</param>
public readonly record struct SpecialShot(ProjectileType Type, float Damage = 1, int Count = 1, float StunSeconds = 0, float Size = 1);

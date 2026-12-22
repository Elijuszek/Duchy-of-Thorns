namespace DuchyOfThorns;

/// <summary>
/// Bows and staffs. An attack draws the weapon; it is held like that until <see cref="Shoot"/>.
/// </summary>
public partial class Projective : Weapon
{
    [Signal] public delegate void WeaponAmmoChangedEventHandler(int newAmmo);

    /// <summary>How far in front of the wielder a projectile starts, in pixels.</summary>
    private const float MuzzleDistance = 30;

    [Export] public int MaxAmmo { get; set; }
    [Export] public int CurrentAmmo { get; set; }
    [Export] protected ProjectileType projectileType;

    /// <summary>True when the weapon is fully drawn.</summary>
    public bool IsReady => IsAttacking && AttackProgress >= 1;

    public override void Attack()
    {
        attackSound.Play();
        base.Attack();
    }

    /// <param name="deviation">How far the shot goes off target, in radians.</param>
    public void Shoot(float deviation = 0)
    {
        deliverSound.Play();
        Vector2 forward = Vector2.FromAngle(GlobalRotation);
        Globals.Instance.FireProjectile(projectileType, AttackDamage, damageType, team, GlobalPosition + forward * MuzzleDistance, forward.Rotated(deviation));
        SetCurrentAmmo(CurrentAmmo - 1);
        Finish();
    }

    public override void Cancel()
    {
        base.Cancel();
        attackSound.Stop();
    }

    public override bool CanAttack() => base.CanAttack() && CurrentAmmo > 0;

    public void SetCurrentAmmo(int newAmmo)
    {
        int actualAmmo = Mathf.Clamp(newAmmo, 0, MaxAmmo);
        if (actualAmmo != CurrentAmmo)
        {
            CurrentAmmo = actualAmmo;
            EmitSignalWeaponAmmoChanged(CurrentAmmo);
        }
    }
}

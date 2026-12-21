namespace DuchyOfThorns;

/// <summary>
/// Intermediate class for bows
/// </summary>
public partial class Projective : Weapon
{
    [Signal] public delegate void WeaponAmmoChangedEventHandler(int newAmmo);

    [Export] public bool CanAim { get; set; } = false;
    [Export] public int MaxAmmo { get; set; }
    [Export] public int CurrentAmmo { get; set; }
    [Export] public Marker2D WeaponDirection { get; set; } = null!;
    [Export] public Marker2D EndOfWeapon = null!;
    [Export] protected ProjectileType projectileType;

    public override void Attack()
    {
        attackSound.Play();
        base.Attack();
    }

    public override void Deliver()
    {
        attackSound.Stop();
        deliverSound.Play();
        Vector2 direction = (WeaponDirection.GlobalPosition - EndOfWeapon.GlobalPosition).Normalized();
        Globals.Instance.FireProjectile(projectileType, damage, team, EndOfWeapon.GlobalPosition, direction);
        SetCurrentAmmo(CurrentAmmo - 1);
        base.Deliver();
        Idle();
    }

    public override bool CanAttack() => base.CanAttack() && CurrentAmmo > 0;

    public void SetCurrentAmmo(int NewAmmo)
    {
        int actualAmmo = Mathf.Clamp(NewAmmo, 0, MaxAmmo);
        if (actualAmmo != CurrentAmmo)
        {
            CurrentAmmo = actualAmmo;
            EmitSignalWeaponAmmoChanged(CurrentAmmo);
        }
    }
}

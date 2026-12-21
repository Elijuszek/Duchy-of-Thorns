namespace DuchyOfThorns;

/// <summary>
/// Class for managing player weapons
/// </summary>
public partial class WeaponManager : Node2D
{
    [Signal] public delegate void WeaponChangedEventHandler(Weapon newWeapon);

    [Export] public Team Team { get; set; }
    [Export] public Weapon CurrentWeapon { get; set; } = null!;
    [Export] private Aiming aiming = null!;
    public Weapon[] weapons = null!;

    public override void _Ready() // TODO
    {
        weapons = new Weapon[3];
        int i = 0;
        foreach (Weapon weapon in GetChildren().OfType<Weapon>())
        {
            weapons[i++] = weapon;
            weapon.Initialize(Team);
            weapon.Hide();
        }
        CurrentWeapon.Show();
    }

    public void AddWeapon(Weapon weapon, int index)
    {
        if (weapons[index] != null)
        {
            weapons[index].QueueFree();
        }
        AddChild(weapon);
        weapon.Initialize(Team);
        weapons[index] = weapon;
        weapon.Hide();
    }

    public Weapon GetCurrentWeapon() => CurrentWeapon;

    public void ChangeWeapon() // Three main weapons Fists, melee, and bow / staff
    {
        int index = Array.IndexOf(weapons, CurrentWeapon);
        for (int i = index; i < weapons.Length - 1; i++)
        {
            if (weapons[i + 1] != null)
            {
                SwitchWeapon(weapons[i + 1]);
                return;
            }
        }
        SwitchWeapon(weapons[0]);
    }

    private void SwitchWeapon(Weapon weapon)
    {
        if (CurrentWeapon == weapon) return;
        CancelAttack();
        CurrentWeapon.Hide();
        weapon.Show();
        CurrentWeapon = weapon;
        EmitSignalWeaponChanged(CurrentWeapon);
    }

    public void Idle() => CurrentWeapon.Idle();

    public void Walking() => CurrentWeapon.Walking();

    public bool Attack()
    {
        if (!CurrentWeapon.CanAttack())
        {
            return false;
        }
        if (CurrentWeapon is Projective projective)
        {
            aiming.StartAiming(projective.CanAim, 2f, 0.1f, 2f, projective.AttackDuration); // start, end, duration, delay
        }
        CurrentWeapon.Attack();
        return true;
    }

    public void CancelAttack()
    {
        Idle();
        aiming.Cancel();
        CurrentWeapon.StartCooldown();
    }

    public void Deliver()
    {
        if (CurrentWeapon is Projective projective)
        {
            projective.WeaponDirection.Position = new Vector2(projective.WeaponDirection.Position.X, aiming.GetDirection());
        }
        CurrentWeapon.Deliver();
    }

    /// <summary>Slots 1 and 2; slot 0 is always the fists and is not saved.</summary>
    public WeaponsSave Save() => new(SaveSlot(weapons[1]), SaveSlot(weapons[2]));

    private static WeaponSave? SaveSlot(Weapon? weapon) => weapon switch
    {
        null => null,
        Projective projective => new WeaponSave(projective.SceneFilePath, projective.CurrentAmmo, projective.MaxAmmo),
        _ => new WeaponSave(weapon.SceneFilePath),
    };

    public void Load(WeaponsSave data)
    {
        LoadSlot(data.Primary, 1);
        LoadSlot(data.Secondary, 2);
    }

    private void LoadSlot(WeaponSave? slot, int index)
    {
        if (slot is null)
        {
            return;
        }
        Weapon weapon = ResourceLoader.Load<PackedScene>(slot.ScenePath).Instantiate<Weapon>();
        if (weapon is Projective projective && slot.Ammo is int ammo)
        {
            projective.CurrentAmmo = ammo;
            projective.MaxAmmo = slot.MaxAmmo ?? projective.MaxAmmo;
        }
        AddWeapon(weapon, index);
    }
}

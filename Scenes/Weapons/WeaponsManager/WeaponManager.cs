namespace DuchyOfThorns;

/// <summary>
/// Class for managing player weapons
/// </summary>
public partial class WeaponManager : Node2D
{
    [Signal] public delegate void WeaponChangedEventHandler(Weapon newWeapon);

    [Export] public Weapon CurrentWeapon { get; set; } = null!;
    [Export] private Aiming aiming = null!;

    /// <summary>The fists, the primary weapon and the secondary weapon; null when a slot is empty.</summary>
    private readonly Weapon?[] weapons = new Weapon?[3];
    private Player wielder = null!;

    /// <summary>Called once by the player, with only the fists in the scene.</summary>
    public void Initialize(Player player)
    {
        wielder = player;
        weapons[0] = CurrentWeapon;
        CurrentWeapon.Initialize(player);
    }

    /// <summary>Puts a weapon in its slot, replacing the one that was there. <paramref name="ammo"/> is null for a full quiver.</summary>
    public void Equip(ItemInfo item, int? ammo)
    {
        if (item.WeaponScene is null)
        {
            GD.PushError($"{item.ResourcePath} is in a weapon slot but has no weapon scene.");
            return;
        }
        int index = GetIndex(item.Slot);
        Weapon weapon = item.WeaponScene.Instantiate<Weapon>();
        weapon.Damage = item.Damage;
        if (weapon is Projective projective && ammo is int left)
        {
            projective.CurrentAmmo = left;
        }
        weapon.Hide();
        AddChild(weapon);
        weapon.Initialize(wielder);

        Weapon? replaced = weapons[index];
        weapons[index] = weapon;
        if (replaced is not null)
        {
            if (replaced == CurrentWeapon)
            {
                SwitchWeapon(weapon);
            }
            replaced.QueueFree();
        }
    }

    /// <summary>The ammo left for the weapon in a slot; null when it doesn't use any.</summary>
    public int? GetAmmo(ItemSlot slot) => (weapons[GetIndex(slot)] as Projective)?.CurrentAmmo;

    private static int GetIndex(ItemSlot slot) => slot switch
    {
        ItemSlot.PRIMARY_WEAPON => 1,
        ItemSlot.SECONDARY_WEAPON => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "Not a weapon slot."),
    };

    public Weapon GetCurrentWeapon() => CurrentWeapon;

    public void ChangeWeapon() // Three main weapons Fists, melee, and bow / staff
    {
        int index = Array.IndexOf(weapons, CurrentWeapon);
        for (int i = index; i < weapons.Length - 1; i++)
        {
            if (weapons[i + 1] is Weapon next)
            {
                SwitchWeapon(next);
                return;
            }
        }
        SwitchWeapon(weapons[0]!);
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
            aiming.StartAiming(2f, 0.1f, 2f, projective.AttackDuration); // start, end, duration, delay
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
}

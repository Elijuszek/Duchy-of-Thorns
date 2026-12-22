namespace DuchyOfThorns;

/// <summary>
/// Class for managing player weapons
/// </summary>
public partial class WeaponManager : Node2D
{
    [Signal] public delegate void WeaponChangedEventHandler(Weapon newWeapon);

    [Export] public Weapon CurrentWeapon { get; set; } = null!;
    [Export] private Aiming aiming = null!;
    /// <summary>Holds the weapons and turns with the player.</summary>
    [Export] private Node2D hands = null!;
    /// <summary>Turns the aim, at the height the shot will have.</summary>
    [Export] private Node2D aimPivot = null!;

    /// <summary>The distance at which <see cref="Aiming.GetDirection"/> is measured, in pixels.</summary>
    private const float AimDistance = 431;

    /// <summary>How wide the aim is at first and at its best, and how long it takes to get there, without skills.</summary>
    private const float AimStart = 2;
    private const float AimEnd = 0.2f;
    private const float AimSeconds = 2;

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
        int index = GetIndex(item.Slot);
        Weapon weapon = item.WeaponScene!.Instantiate<Weapon>();
        weapon.Damage = item.Damage;
        if (weapon is Projective projective && ammo is int left)
        {
            projective.CurrentAmmo = left;
        }
        hands.AddChild(weapon);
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

    /// <summary>Empties a slot. The player falls back to the fists when that weapon was in use.</summary>
    public void Unequip(ItemSlot slot)
    {
        int index = GetIndex(slot);
        if (weapons[index] is not Weapon removed)
        {
            return;
        }
        weapons[index] = null;
        if (removed == CurrentWeapon)
        {
            SwitchWeapon(weapons[0]!);
        }
        removed.QueueFree();
    }

    public void Turn(float angle)
    {
        hands.Rotation = angle;
        aimPivot.Rotation = angle;
    }

    /// <summary>The ammo left for the weapon in a slot; null when it doesn't use any.</summary>
    public int? GetAmmo(ItemSlot slot) => weapons[GetIndex(slot)] is Projective { UsesAmmo: true } weapon ? weapon.CurrentAmmo : null;

    /// <summary>The bow the player carries, in hand or not.</summary>
    public Projective? FindAmmoWeapon() => weapons.OfType<Projective>().FirstOrDefault(weapon => weapon.UsesAmmo);

    /// <summary>The primary weapon, or the best that is there without one.</summary>
    public Weapon FirstWeapon => weapons[1] ?? weapons[2] ?? weapons[0]!;
    public void DrawFirstWeapon() => SwitchWeapon(FirstWeapon);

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
        CurrentWeapon = weapon;
        EmitSignalWeaponChanged(CurrentWeapon);
    }

    public bool Attack()
    {
        if (!CurrentWeapon.CanAttack())
        {
            return false;
        }
        if (CurrentWeapon is Projective projective)
        {
            CharacterStats stats = wielder.Stats;
            aiming.StartAiming(AimStart, AimEnd * stats[StatType.AIM_SPREAD], AimSeconds / stats[StatType.AIM_SPEED], projective.AttackSeconds);
        }
        CurrentWeapon.Attack();
        return true;
    }

    public void CancelAttack()
    {
        CurrentWeapon.Cancel();
        aiming.Cancel();
        CurrentWeapon.StartCooldown();
    }

    /// <summary>Lets the shot go that is being aimed.</summary>
    /// <param name="special">What a skill makes of it; null for a normal shot.</param>
    public void Shoot(SpecialShot? special)
    {
        if (CurrentWeapon is Projective projective)
        {
            projective.Shoot(Mathf.Atan(aiming.GetDirection() / AimDistance), special);
        }
    }
}

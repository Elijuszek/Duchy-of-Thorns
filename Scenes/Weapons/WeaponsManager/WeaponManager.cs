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

    /// <summary>Puts a weapon in its slot, replacing the one that was there.</summary>
    public void Equip(ItemInfo item, ItemSlot slot)
    {
        int index = GetIndex(slot);
        Weapon weapon = item.WeaponScene!.Instantiate<Weapon>();
        weapon.Damage = item.Damage;
        weapon.Icon = item.Icon;
        if (item.Model.Length > 0)
        {
            weapon.Model = item.Model;
        }
        if (weapon is Projective shooter)
        {
            shooter.Quiver = weapon.DamageType == DamageType.RANGED ? wielder.Quiver : null;
            shooter.ManaCost = item.ManaCost;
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
        else if (CurrentWeapon == weapons[0])
        {
            // Nobody prefers bare hands.
            SwitchWeapon(weapon);
        }
    }

    /// <summary>Empties a slot. The player takes the other weapon, or the fists, when that one was in use.</summary>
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
            SwitchWeapon(FirstWeapon);
        }
        removed.QueueFree();
    }

    public void Turn(float angle)
    {
        hands.Rotation = angle;
        aimPivot.Rotation = angle;
    }

    /// <summary>True when the player carries a bow, in hand or not.</summary>
    public bool HasBow => weapons.Any(weapon => weapon is Projective { Quiver: not null });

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

    /// <summary>Goes round the fists, the primary and the secondary weapon.</summary>
    /// <param name="step">1 for the next, -1 for the previous.</param>
    public void ChangeWeapon(int step)
    {
        int index = Array.IndexOf(weapons, CurrentWeapon);
        do
        {
            index = Mathf.PosMod(index + step, weapons.Length);
        }
        while (weapons[index] is null);
        SwitchWeapon(weapons[index]!);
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

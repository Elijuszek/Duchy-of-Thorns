using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Class for player functionality
/// </summary>
public partial class Player : Actor
{
    [Signal] public delegate void PlayerHealthChangedEventHandler(float newHealth);
    [Signal] public delegate void PlayerGoldChangedEventHandler(int newGold, int oldGold);
    [Signal] public delegate void DiedEventHandler();

    [Export] public WeaponManager WeaponsManager { get; set; } = null!;
    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private RemoteTransform2D cameraTransform = null!;
    [Export] private AudioStreamPlayer coinsSound = null!;
    /// <summary>What a new player starts with.</summary>
    [Export] private ItemInfo[] startingItems = [];
    [Export] public int Gold { get; private set; } = 100;

    public PlayerProgress Progress { get; private set; } = new();
    private readonly Dictionary<ItemSlot, ItemInfo> equipment = [];

    /// <summary>
    /// How far a joystick must be moved to count, from 0 to 1. The actions' own dead zone is meant
    /// for keys; it would ignore the inner half of a joystick.
    /// </summary>
    private const float JoystickDeadzone = 0.05f;

    /// <summary>True from the start of an attack until it is released or cancelled.</summary>
    private bool attackHeld;
    /// <summary>True while the death animation plays.</summary>
    public bool IsDying { get; private set; }

    public override void _Ready()
    {
        base._Ready();
        // The health bar also shows the maximum, which skills and items change.
        Stats.Changed += () => EmitSignalPlayerHealthChanged(Stats.Health);
        WeaponsManager.Initialize(this);
        Battlefield.Enter(this);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Movement calculation
        // Normalized: the player always moves at full speed, however far the joystick is pushed.
        Direction = Input.GetVector(InputActions.Left, InputActions.Right, InputActions.Up, InputActions.Down, JoystickDeadzone).Normalized();

        Velocity = Direction * Stats.Speed;
        MoveAndSlide();

        // Attack
        if (attackHeld)
        {
            Vector2 aim = Input.GetVector(InputActions.AimLeft, InputActions.AimRight, InputActions.AimUp, InputActions.AimDown, JoystickDeadzone);
            if (aim != Vector2.Zero)
            {
                LookAt(aim + GlobalPosition);
            }
            TryAttack();
        }
        if (WeaponsManager.CurrentWeapon.IsAttacking)
        {
            if (!attackHeld)
            {
                WeaponsManager.Deliver();
                PlayIdle();
            }
            return;
        }

        // Walking
        if (Direction != Vector2.Zero)
        {
            LookAt(Direction + GlobalPosition);
            PlayWalking();
            WeaponsManager.Walking();
            return;
        }

        // Idle
        PlayIdle();
        WeaponsManager.Idle();
    }
    public override void HandleHit(float baseDamage, DamageType type, Vector2 impactPosition)
    {
        float damage = Stats.TakeDamage(baseDamage, type);
        EmitSignalPlayerHealthChanged(Stats.Health);
        if (Stats.Health <= 0 && !IsDying)
        {
            IsDying = true;
            Battlefield.Leave(this);
            SetPhysicsProcess(false);
            animationPlayer.Play(AnimationNames.Death);
        }
        else
        {
            Globals.Instance.SpillBlood(GlobalPosition, impactPosition.DirectionTo(GlobalPosition).Angle());
            Globals.Instance.ShowDamage(ShownDamage(damage), DamagePopupType.Damage, this);
        }
    }
    /// <summary>Called by the Death animation.</summary>
    public override void Die()
    {
        EmitSignalDied();
        QueueFree();
    }
    public void GetGold(int gold)
    {
        int oldGold = Gold;
        Gold += gold;
        coinsSound.Play();
        EmitSignalPlayerGoldChanged(Gold, oldGold);
    }
    public void SetGold(int gold)
    {
        Gold = gold;
        EmitSignalPlayerGoldChanged(gold, gold);
    }

    public void Heal(float hp)
    {
        Stats.SetHealth(Stats.Health + hp);
        EmitSignalPlayerHealthChanged(Stats.Health);
    }

    /// <summary>Attacks until <see cref="ReleaseAttack"/>, in the direction of the AIM actions or straight ahead.</summary>
    public void StartAttack()
    {
        if (IsDying)
        {
            return;
        }
        attackHeld = true;
        // Not left to the next physics tick, so a tap that ends before it still attacks.
        TryAttack();
    }

    /// <summary>Delivers the attack on the next physics tick.</summary>
    public void ReleaseAttack() => attackHeld = false;

    /// <summary>Stops an attack that is still held, without delivering it.</summary>
    public void CancelAttack()
    {
        if (!attackHeld)
        {
            return;
        }
        attackHeld = false;
        WeaponsManager.CancelAttack();
    }

    public void ChangeWeapon() => WeaponsManager.ChangeWeapon();
    // AnimationPlayer.Play does nothing when the animation is already playing, so these are cheap every frame.
    public void PlayIdle() => animationPlayer.Play(AnimationNames.Idle);
    public void PlayWalking() => animationPlayer.Play(AnimationNames.Walking);

    private void TryAttack()
    {
        if (WeaponsManager.Attack())
        {
            PlayAttackAnimation();
        }
    }

    private void PlayAttackAnimation()
    {
        StringName? animation = WeaponsManager.CurrentWeapon switch
        {
            Fists => AnimationNames.Punch,
            Bow => AnimationNames.ShootingBow,
            Sword => AnimationNames.SwordSwing,
            Spear => AnimationNames.SpearAttack,
            _ => null,
        };
        if (animation == null)
        {
            return;
        }
        animationPlayer.Play(animation);
        animationPlayer.SpeedScale = (float)(animationPlayer.CurrentAnimationLength / WeaponsManager.CurrentWeapon.AttackDuration);
    }

    public void SetCameraTransform(NodePath cameraPath) => cameraTransform.RemotePath = cameraPath;

    /// <summary>Puts on an item, replacing what is in its slot.</summary>
    public void Equip(ItemInfo item, int? ammo = null)
    {
        equipment[item.Slot] = item;
        Stats.SetModifiers(item.Slot, item.Modifiers);
        if (item.Slot is ItemSlot.PRIMARY_WEAPON or ItemSlot.SECONDARY_WEAPON)
        {
            WeaponsManager.Equip(item, ammo);
        }
    }

    /// <summary>Gives a new player its starting items.</summary>
    public void StartNew()
    {
        foreach (ItemInfo item in startingItems)
        {
            Equip(item);
        }
    }

    public PlayerSave Save() => new(
        Position.X,
        Position.Y,
        Stats.Health,
        Gold,
        [.. equipment.Values.Select(item => new EquippedItemSave(
            item.Id,
            item.Slot is ItemSlot.PRIMARY_WEAPON or ItemSlot.SECONDARY_WEAPON ? WeaponsManager.GetAmmo(item.Slot) : null))],
        Progress);

    public void Load(PlayerSave data)
    {
        Position = new Vector2(data.PosX, data.PosY);
        ResetPhysicsInterpolation();
        Progress = data.Progress;
        foreach ((string id, int level) in Progress.Skills)
        {
            if (GameData.FindSkill(id) is SkillInfo skill)
            {
                Stats.SetModifiers(skill, skill.Modifiers, level);
            }
        }
        foreach (EquippedItemSave saved in data.Equipment)
        {
            if (GameData.FindItem(saved.Item) is ItemInfo item)
            {
                Equip(item, saved.Ammo);
            }
        }
        // After the skills and items, which can raise the maximum.
        Stats.SetHealth(data.Health);
        SetGold(data.Gold);
        EmitSignalPlayerHealthChanged(Stats.Health);
    }
}

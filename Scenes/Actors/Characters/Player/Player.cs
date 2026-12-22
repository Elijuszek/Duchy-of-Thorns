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
    [Export] private RemoteTransform2D cameraTransform = null!;
    [Export] private AudioStreamPlayer coinsSound = null!;
    [Export] private AudioStreamPlayer deathSound = null!;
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
    private const float DeathSeconds = 1.2f;
    /// <summary>How long the player still aims after a shot.</summary>
    private const float ShotSeconds = 0.35f;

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
        WeaponsManager.WeaponChanged += _ => UpdateLook();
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
                Facing = aim.Normalized();
            }
            TryAttack();
        }
        else if (WeaponsManager.CurrentWeapon is Projective { IsAttacking: true } shooter)
        {
            // A shot leaves when the player lets go. A swing always finishes by itself.
            WeaponsManager.Shoot();
            character.Play(CharacterAnimations.ShotOf(shooter.Style), ShotSeconds);
        }

        character.Move(Direction == Vector2.Zero ? 0 : Stats.Speed);
        if (Direction != Vector2.Zero && !attackHeld && !character.IsActing)
        {
            Facing = Direction;
        }
    }

    protected override void TurnWeapon(float angle) => WeaponsManager.Turn(angle);

    public override void HandleHit(float baseDamage, DamageType type, Vector2 impactPosition)
    {
        float damage = Stats.TakeDamage(baseDamage, type);
        EmitSignalPlayerHealthChanged(Stats.Health);
        if (Stats.Health <= 0 && !IsDying)
        {
            IsDying = true;
            Battlefield.Leave(this);
            SetPhysicsProcess(false);
            WeaponsManager.CancelAttack();
            character.Play(CharacterAnimations.Death, DeathSeconds * 0.8f, held: true);
            deathSound.Play();
            CreateTween().TweenCallback(Callable.From(Die)).SetDelay(DeathSeconds);
        }
        else
        {
            ShowHit(damage, bleeds: true, impactPosition);
        }
    }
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

    /// <summary>Lets go: a shot leaves on the next physics tick.</summary>
    public void ReleaseAttack() => attackHeld = false;

    /// <summary>Stops an attack that is still held, without a shot.</summary>
    public void CancelAttack()
    {
        if (!attackHeld)
        {
            return;
        }
        attackHeld = false;
        WeaponsManager.CancelAttack();
        character.StopAction();
    }

    public void ChangeWeapon()
    {
        if (!IsDying)
        {
            WeaponsManager.ChangeWeapon();
        }
    }

    private void TryAttack()
    {
        if (WeaponsManager.Attack())
        {
            character.PlayAttack(WeaponsManager.CurrentWeapon.AttackDuration);
        }
    }

    /// <summary>Shows what the player wears and holds.</summary>
    private void UpdateLook()
    {
        Weapon weapon = WeaponsManager.CurrentWeapon;
        string ModelOf(ItemSlot slot, string bare = "") => equipment.TryGetValue(slot, out ItemInfo? item) ? item.Model : bare;
        CharacterLook plain = new();
        character.Style = weapon.Style;
        character.TeamColor = CharacterChoices.ClothColors.Pick(Progress, CharacterChoices.ClothColorKey);
        character.Look = plain with
        {
            Hair = CharacterChoices.Hair.Pick(Progress, CharacterChoices.HairKey),
            Beard = CharacterChoices.Beards.Pick(Progress, CharacterChoices.BeardKey),
            Width = CharacterChoices.Bodies.Pick(Progress, CharacterChoices.BodyKey),
            SkinColor = CharacterChoices.SkinColors.Pick(Progress, CharacterChoices.SkinColorKey),
            HairColor = CharacterChoices.HairColors.Pick(Progress, CharacterChoices.HairColorKey),
            Head = ModelOf(ItemSlot.HEAD),
            Shoulders = ModelOf(ItemSlot.SHOULDERS),
            Chest = ModelOf(ItemSlot.CHEST, plain.Chest),
            Gloves = ModelOf(ItemSlot.GLOVES, plain.Gloves),
            Legs = ModelOf(ItemSlot.LEGS, plain.Legs),
            Boots = ModelOf(ItemSlot.BOOTS, plain.Boots),
            RightHand = weapon.IsLeftHanded ? "" : weapon.Model,
            // A secondary weapon has no model as an item, only a shield does.
            LeftHand = weapon.IsLeftHanded ? weapon.Model : ModelOf(ItemSlot.SECONDARY_WEAPON),
        };
    }

    /// <summary>Changes one part of the appearance, such as <see cref="CharacterChoices.HairKey"/>.</summary>
    public void SetAppearance(string key, string choice)
    {
        Progress.Appearance[key] = choice;
        UpdateLook();
    }

    /// <summary>What is worn in a slot, or null.</summary>
    public ItemInfo? Equipped(ItemSlot slot) => equipment.GetValueOrDefault(slot);

    public void SetCameraTransform(NodePath cameraPath) => cameraTransform.RemotePath = cameraPath;

    /// <summary>Puts on an item, replacing what is in its slot.</summary>
    public void Equip(ItemInfo item, int? ammo = null)
    {
        equipment[item.Slot] = item;
        Stats.SetModifiers(item.Slot, item.Modifiers);
        if (item.WeaponScene is not null)
        {
            WeaponsManager.Equip(item, ammo);
        }
        else if (item.Slot == ItemSlot.SECONDARY_WEAPON)
        {
            // A shield takes the place of the second weapon.
            WeaponsManager.Unequip(item.Slot);
        }
        UpdateLook();
    }

    /// <summary>Takes off what is in a slot.</summary>
    public void Unequip(ItemSlot slot)
    {
        if (!equipment.Remove(slot))
        {
            return;
        }
        Stats.SetModifiers(slot, []);
        if (slot is ItemSlot.PRIMARY_WEAPON or ItemSlot.SECONDARY_WEAPON)
        {
            WeaponsManager.Unequip(slot);
        }
        UpdateLook();
    }

    /// <summary>Gives a new player its starting items.</summary>
    public void StartNew()
    {
        foreach (ItemInfo item in startingItems)
        {
            Equip(item);
        }
        UpdateLook();
    }

    public PlayerSave Save() => new(
        Position.X,
        Position.Y,
        Stats.Health,
        Gold,
        [.. equipment.Values.Select(item => new EquippedItemSave(
            item.Id,
            item.Slot is ItemSlot.PRIMARY_WEAPON or ItemSlot.SECONDARY_WEAPON ? WeaponsManager.GetAmmo(item.Slot) : null))],
        Progress.Copy());

    public void Load(PlayerSave data)
    {
        Position = new Vector2(data.PosX, data.PosY);
        ResetPhysicsInterpolation();
        Progress = data.Progress.Copy();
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
        UpdateLook();
        EmitSignalPlayerHealthChanged(Stats.Health);
    }
}

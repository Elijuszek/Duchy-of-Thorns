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
    /// <summary>In the order of <see cref="DamageType"/>.</summary>
    [Export] private ClassInfo[] classes = [];
    /// <summary>Shown while a skill makes the player stronger, and while a magic shield holds.</summary>
    [Export] private CanvasItem buffAura = null!;
    [Export] private CanvasItem shieldAura = null!;
    [Export] public int Gold { get; private set; } = 100;

    /// <summary>Raised when experience was gained, and separately when that gave a class level.</summary>
    public event Action? ExperienceChanged;
    public event Action<LevelUp>? LeveledUp;
    /// <summary>Raised when the player tries to attack with a weapon that misses something. Again and again while the attack is held.</summary>
    public event Action<AttackProblem>? CouldNotAttack;

    public PlayerProgress Progress { get; private set; } = new();
    public PlayerSkills Skills { get; }
    public SkillBook SkillBook { get; }
    public Inventory Inventory { get; }
    public Quiver Quiver { get; }
    /// <summary>How the player looks now, for a preview.</summary>
    public CharacterSprite Picture => character;
    /// <summary>The class of the weapon in hand.</summary>
    public ClassInfo ActiveClass => classes[(int)WeaponsManager.CurrentWeapon.DamageType];
    private readonly Dictionary<ItemSlot, ItemInfo> equipment = [];

    /// <summary>
    /// How far a joystick must be moved to count, from 0 to 1. The actions' own dead zone is meant
    /// for keys; it would ignore the inner half of a joystick.
    /// </summary>
    private const float JoystickDeadzone = 0.05f;
    private const float DeathSeconds = 1.2f;
    /// <summary>How long the player still aims after a shot.</summary>
    private const float ShotSeconds = 0.35f;
    /// <summary>A skill without a movement of its own, such as a heal, still takes this long.</summary>
    private const float SkillSeconds = 0.35f;
    private const float RaiseShieldSeconds = 0.18f;
    /// <summary>Times the normal speed.</summary>
    private const float HealingSpeed = 0.5f;
    private const float AttackingSpeed = 0.55f;
    /// <summary>How much of the speed comes or goes per second when an attack starts or ends.</summary>
    private const float SpeedChange = 4;
    /// <summary>A shield never stops more than this share of a hit.</summary>
    private const float MaxBlock = 0.95f;
    /// <summary>A shield covers this many degrees to each side.</summary>
    private const float BlockAngle = 75;
    /// <summary>On a touch screen, where nothing aims a shield, the player turns to an enemy this close.</summary>
    private const float BlockTurnRange = 200;

    /// <summary>True from the start of an attack until it is released or cancelled.</summary>
    private bool attackHeld;
    private bool blockHeld;
    /// <summary>True while the shield is up.</summary>
    public bool IsBlocking { get; private set; }
    /// <summary>The shield that is worn, unless the weapon needs both hands.</summary>
    public ItemInfo? Shield => !WeaponsManager.CurrentWeapon.IsLeftHanded && Equipped(ItemSlot.SECONDARY_WEAPON) is { Block: > 0 } shield ? shield : null;
    /// <summary>The share of the speed that is left while attacking.</summary>
    private float attackSlowdown = 1;
    /// <summary>Seconds left of a skill that needs the whole body, during which there are no other attacks.</summary>
    private float performing;
    /// <summary>Experience that isn't a whole point yet, for each class.</summary>
    private readonly float[] partialExperience = new float[Enum.GetValues<DamageType>().Length];
    /// <summary>Found gold that isn't a whole piece yet.</summary>
    private float partialGold;
    /// <summary>True while the death animation plays.</summary>
    public bool IsDying { get; private set; }

    public Player()
    {
        Skills = new PlayerSkills(this);
        SkillBook = new SkillBook(this);
        Inventory = new Inventory(this);
        Quiver = new Quiver(this);
    }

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
        Stats.RegenerateMana((float)delta);
        RegenerateHealth((float)delta);
        Skills.Update((float)delta);
        buffAura.Visible = Skills.HasStatBuff;
        shieldAura.Visible = Stats.Shield > 0;
        performing -= (float)delta;
        if (UpdateStun(delta))
        {
            LowerShield();
            character.Move(0);
            return;
        }

        // Movement calculation
        // Normalized: the player always moves at full speed, however far the joystick is pushed.
        Direction = Input.GetVector(InputActions.Left, InputActions.Right, InputActions.Up, InputActions.Down, JoystickDeadzone).Normalized();

        UpdateBlocking();
        bool attacks = attackHeld || performing > 0 || WeaponsManager.CurrentWeapon.IsAttacking;
        attackSlowdown = Mathf.MoveToward(attackSlowdown, attacks ? AttackingSpeed : 1, SpeedChange * (float)delta);
        float speed = Stats.Speed * (IsBlocking ? Stats[StatType.BLOCKING_SPEED] : Skills.IsHealing ? HealingSpeed : attackSlowdown);
        Velocity = Direction * speed;
        MoveAndSlide();

        // Attack
        if (IsBlocking)
        {
            FaceThreat();
        }
        else if (attackHeld)
        {
            FaceAim();
            TryAttack();
        }
        else if (WeaponsManager.CurrentWeapon is Projective { IsAttacking: true } shooter)
        {
            // A shot leaves when the player lets go. A swing always finishes by itself.
            WeaponsManager.Shoot(Skills.TakeShot());
            character.Play(CharacterAnimations.ShotOf(shooter.Style), ShotSeconds);
        }

        character.Move(Direction == Vector2.Zero ? 0 : speed, Direction);
        if (Direction != Vector2.Zero && !attackHeld && !character.IsActing)
        {
            Facing = Direction;
        }
    }

    private void RegenerateHealth(float seconds)
    {
        int shown = Mathf.CeilToInt(Stats.Health);
        Stats.RegenerateHealth(seconds);
        if (Mathf.CeilToInt(Stats.Health) != shown)
        {
            EmitSignalPlayerHealthChanged(Stats.Health);
        }
    }

    protected override void TurnWeapon(float angle) => WeaponsManager.Turn(angle);

    /// <summary>Turns to where the attack joystick or the mouse points.</summary>
    private void FaceAim()
    {
        // From the chest, where shots start and where others are aimed at.
        Vector2 aim = Controls.UsesTouch
            ? Input.GetVector(InputActions.AimLeft, InputActions.AimRight, InputActions.AimUp, InputActions.AimDown, JoystickDeadzone)
            : GetGlobalMousePosition() - (GlobalPosition + Vector2.Up * CharacterSprite.ChestHeight);
        if (aim != Vector2.Zero)
        {
            Facing = aim.Normalized();
        }
    }

    public override void HandleHit(Hit hit, Vector2 impactPosition)
    {
        if (IsDying)
        {
            return;
        }
        // The weapon can have been swapped since the last tick, to one without a shield.
        ItemInfo? shield = IsBlocking ? Shield : null;
        bool blocked = shield is not null && Mathf.Abs(Facing.AngleTo(GlobalPosition.DirectionTo(impactPosition))) < Mathf.DegToRad(BlockAngle);
        float damage = Stats.TakeDamage(blocked ? hit.Damage * (1 - Mathf.Min(shield!.Block + Stats[StatType.SHIELD_STRENGTH], MaxBlock)) : hit.Damage, hit.Type);
        EmitSignalPlayerHealthChanged(Stats.Health);
        if (Stats.Health <= 0)
        {
            IsDying = true;
            IsBlocking = false;
            EndStun();
            Battlefield.Leave(this);
            SetPhysicsProcess(false);
            WeaponsManager.CancelAttack();
            character.Play(CharacterAnimations.Death, DeathSeconds * 0.8f, held: true);
            deathSound.Play();
            CreateTween().TweenCallback(Callable.From(Die)).SetDelay(DeathSeconds);
        }
        else
        {
            ShowHit(damage, bleeds: !blocked, impactPosition, hit.Critical);
            if (!blocked)
            {
                Stun(hit.StunSeconds);
            }
            ReturnDamage(hit, damage);
        }
    }

    /// <summary>Hurts who hit the player from close by, with a share of that damage.</summary>
    private void ReturnDamage(Hit hit, float damage)
    {
        float returned = damage * Stats[StatType.THORNS];
        if (returned > 0 && hit.Type == DamageType.PHYSICAL && IsInstanceValid(hit.Attacker) && hit.Attacker!.InBattle)
        {
            hit.Attacker.HandleHit(new Hit(returned, DamageType.PHYSICAL, Team, this, Returned: true), GlobalPosition);
        }
    }

    /// <summary>Gives health back for the damage done with a melee weapon.</summary>
    public void StealLife(Hit hit, float damage)
    {
        float stolen = damage * Stats[StatType.LIFE_STEAL];
        if (stolen > 0 && hit is { Type: DamageType.PHYSICAL, Returned: false } && !IsDying)
        {
            Mend(stolen);
        }
    }

    protected override void Stun(float seconds)
    {
        if (seconds > 0)
        {
            WeaponsManager.CancelAttack();
        }
        base.Stun(seconds);
    }

    public override void Die()
    {
        EmitSignalDied();
        QueueFree();
    }
    /// <summary>On the ground: a tower isn't saved.</summary>
    private Vector2 SavedPosition => Tower?.Doorstep ?? Position;

    public void PlayPickUpSound() => coinsSound.Play();

    /// <summary>Takes gold that was found. Skills can make it more.</summary>
    public void GetGold(int gold)
    {
        int oldGold = Gold;
        float total = gold * Stats[StatType.GOLD_FOUND] + partialGold;
        int whole = Mathf.FloorToInt(total);
        partialGold = total - whole;
        Gold += whole;
        coinsSound.Play();
        EmitSignalPlayerGoldChanged(Gold, oldGold);
    }
    public void SetGold(int gold)
    {
        Gold = gold;
        EmitSignalPlayerGoldChanged(gold, gold);
    }

    public override float Mend(float amount)
    {
        float healed = base.Mend(amount);
        if (healed > 0)
        {
            EmitSignalPlayerHealthChanged(Stats.Health);
        }
        return healed;
    }

    /// <summary>Attacks until <see cref="ReleaseAttack"/>, in the direction of the attack joystick or the mouse.</summary>
    public void StartAttack()
    {
        if (IsDying)
        {
            return;
        }
        attackHeld = true;
        FaceAim();
        // Not left to the next physics tick, so a tap that ends before it still attacks.
        TryAttack();
    }

    /// <summary>Lets go: a shot leaves on the next physics tick.</summary>
    public void ReleaseAttack() => attackHeld = false;

    /// <summary>Stops an attack that is still held, without a shot. The selected skill isn't used.</summary>
    public void CancelAttack()
    {
        if (!attackHeld)
        {
            return;
        }
        attackHeld = false;
        WeaponsManager.CancelAttack();
        if (performing <= 0 && !IsBlocking)
        {
            character.StopAction();
        }
    }

    /// <param name="step">1 for the next, -1 for the previous.</param>
    public void ChangeWeapon(int step)
    {
        if (!IsDying)
        {
            WeaponsManager.ChangeWeapon(step);
        }
    }

    /// <summary>Selects a skill of the active class, counted from 0. Attacks then use it.</summary>
    public void SelectSkill(int slot)
    {
        if (!IsDying)
        {
            Skills.Select(slot);
        }
    }

    /// <summary>Holds the shield up, in place of attacking, until it is called with false.</summary>
    public void Block(bool held) => blockHeld = held;

    private void UpdateBlocking()
    {
        bool blocks = blockHeld && performing <= 0 && Shield is not null;
        if (!blocks)
        {
            LowerShield();
        }
        else if (!IsBlocking)
        {
            IsBlocking = true;
            if (WeaponsManager.CurrentWeapon.IsAttacking)
            {
                WeaponsManager.CancelAttack();
            }
            character.Play(CharacterAnimations.Block, RaiseShieldSeconds, held: true);
        }
    }

    private void LowerShield()
    {
        if (!IsBlocking)
        {
            return;
        }
        IsBlocking = false;
        // A stun has its own animation by now.
        if (!IsStunned)
        {
            character.StopAction();
        }
    }

    /// <summary>Turns the shield: to the mouse, or on a touch screen to the closest enemy.</summary>
    private void FaceThreat()
    {
        if (!Controls.UsesTouch)
        {
            FaceAim();
        }
        else if (Battlefield.FindTarget(this, null, BlockTurnRange) is Actor enemy)
        {
            Facing = GlobalPosition.DirectionTo(enemy.GlobalPosition);
        }
        else if (Direction != Vector2.Zero)
        {
            Facing = Direction;
        }
    }

    /// <summary>Does something with the whole body, in place of an attack that was going on.</summary>
    /// <param name="landAt">When <paramref name="land"/> is called, from 0 to 1.</param>
    public void Perform(StringName clip, float duration, float landAt, Action land)
    {
        if (WeaponsManager.CurrentWeapon.IsAttacking)
        {
            WeaponsManager.CancelAttack();
        }
        performing = duration;
        character.Play(clip, duration);
        WeaponsManager.CurrentWeapon.PlayAttackSound();
        CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics).TweenCallback(Callable.From(() =>
        {
            if (!IsDying && !IsStunned)
            {
                land();
            }
        })).SetDelay(duration * landAt);
    }

    /// <summary>The level of a class, from its own experience.</summary>
    public int LevelOf(ClassInfo info) => Levels.Of(ExperienceOf(info));
    public int LevelOf(DamageType type) => LevelOf(ClassOf(type));
    public ClassInfo ClassOf(DamageType type) => classes[(int)type];
    public int ExperienceOf(ClassInfo info) => Progress.Experience.GetValueOrDefault(info.Type);
    /// <summary>Of all classes together. It gives the common level, for the skills that every class has.</summary>
    public int CommonExperience => Progress.Experience.Values.Sum();
    public int CommonLevel => Levels.Of(CommonExperience);

    /// <summary>Adds experience to the class that did the damage.</summary>
    public void GainExperience(DamageType type, float amount)
    {
        float total = partialExperience[(int)type] + amount * Stats[StatType.EXPERIENCE_GAIN];
        int whole = Mathf.FloorToInt(total);
        partialExperience[(int)type] = total - whole;
        if (whole == 0)
        {
            return;
        }
        ClassInfo info = classes[(int)type];
        int levelBefore = LevelOf(info);
        int commonBefore = CommonLevel;
        Progress.AddExperience(type, whole);
        ExperienceChanged?.Invoke();
        int level = LevelOf(info);
        if (level > levelBefore || CommonLevel > commonBefore)
        {
            // The common level counts what all classes learn, so both often rise together.
            LeveledUp?.Invoke(new LevelUp(info.Name, level, SkillBook.PointsAt(level) - SkillBook.PointsAt(levelBefore),
                CommonLevel, SkillBook.PointsAt(CommonLevel) - SkillBook.PointsAt(commonBefore)));
        }
    }

    private void TryAttack()
    {
        // Only the skill keeps the player from attacking; a potion works at once.
        if (performing > 0 || IsStunned || IsBlocking || Skills.IsHealing)
        {
            return;
        }
        if (!WeaponsManager.CurrentWeapon.IsAttacking && Skills.TryUseSelected())
        {
            // A skill without a movement of its own.
            if (performing <= 0)
            {
                performing = SkillSeconds;
                character.Play(CharacterAnimations.SkillOf(WeaponsManager.CurrentWeapon.Style), SkillSeconds);
            }
            // Holding on repeats a swing, but must not aim a shot that was never meant.
            if (WeaponsManager.CurrentWeapon is Projective)
            {
                attackHeld = false;
            }
            return;
        }
        if (WeaponsManager.Attack())
        {
            character.PlayAttack(WeaponsManager.CurrentWeapon.AttackSeconds);
        }
        else if (WeaponsManager.CurrentWeapon is { IsAttacking: false, Problem: AttackProblem problem })
        {
            CouldNotAttack?.Invoke(problem);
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
            LeftHand = weapon.IsLeftHanded ? weapon.Model : Shield?.Model ?? "",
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

    /// <summary>Puts on an item, replacing what is in the slot. The bag is not changed; <see cref="Inventory.Wear"/> does that.</summary>
    /// <param name="chosen">For a weapon, which can go in two slots; without it, the item decides.</param>
    public void Equip(ItemInfo item, ItemSlot? chosen = null)
    {
        ItemSlot slot = chosen ?? item.Slot;
        equipment[slot] = item;
        Stats.SetModifiers(slot, item.Modifiers);
        if (item.IsWeapon)
        {
            WeaponsManager.Equip(item, slot);
        }
        else if (slot == ItemSlot.SECONDARY_WEAPON)
        {
            // A shield takes the place of the second weapon.
            WeaponsManager.Unequip(slot);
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

    /// <summary>Gives a new player the stats and items of a class.</summary>
    public void StartNew(DamageType startingClass)
    {
        Progress.StartingClass = startingClass;
        ClassInfo chosen = classes[(int)startingClass];
        Stats.SetBase(chosen.Stats);
        foreach (ItemInfo item in chosen.StartingItems)
        {
            if (item.Slot == ItemSlot.NONE)
            {
                Inventory.Add(item);
            }
            else
            {
                Equip(item);
            }
        }
        Quiver.Count = chosen.StartingArrows;
        WeaponsManager.DrawFirstWeapon();
        Stats.SetHealth(Stats.MaxHealth);
        Stats.SetMana(Stats.MaxMana);
        UpdateLook();
    }

    public PlayerSave Save() => new(
        SavedPosition.X,
        SavedPosition.Y,
        Stats.Health,
        Gold,
        [.. equipment.Select(worn => new EquippedItemSave(worn.Value.Id, worn.Key))],
        Progress.Copy(),
        Stats.Mana);

    public void Load(PlayerSave data)
    {
        Position = new Vector2(data.PosX, data.PosY);
        ResetPhysicsInterpolation();
        Progress = data.Progress.Copy();
        SkillBook.Load();
        Inventory.Load();
        foreach (EquippedItemSave saved in data.Equipment)
        {
            if (GameData.FindItem(saved.Item) is ItemInfo item)
            {
                Equip(item, saved.Slot);
            }
        }
        // Saves from before there were classes don't say which one it is, so that follows from the first weapon.
        Progress.StartingClass ??= WeaponsManager.FirstWeapon.DamageType;
        Stats.SetBase(classes[(int)Progress.StartingClass].Stats);
        // After the skills and items, which can raise the maximum.
        Stats.SetHealth(data.Health);
        Stats.SetMana(data.Mana ?? Stats.MaxMana);
        WeaponsManager.DrawFirstWeapon();
        SetGold(data.Gold);
        UpdateLook();
        EmitSignalPlayerHealthChanged(Stats.Health);
    }
}

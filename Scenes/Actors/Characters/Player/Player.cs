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

    /// <summary>
    /// How far a joystick must be moved to count, from 0 to 1. The actions' own dead zone is meant
    /// for keys; it would ignore the inner half of a joystick.
    /// </summary>
    private const float JoystickDeadzone = 0.05f;

    /// <summary>True from the start of an attack until it is released or cancelled.</summary>
    private bool attackHeld;
    private bool dying;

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
    public override void HandleHit(float baseDamage, Vector2 impactPosition)
    {
        float damage = Mathf.Clamp(baseDamage - Stats.Armour, 0, 100);
        Stats.Health -= damage;
        EmitSignalPlayerHealthChanged(Stats.Health);
        if (Stats.Health <= 0 && !dying)
        {
            dying = true;
            SetPhysicsProcess(false);
            animationPlayer.Play(AnimationNames.Death);
        }
        else
        {
            Globals.Instance.SpillBlood(GlobalPosition, impactPosition.DirectionTo(GlobalPosition).Angle());
            Globals.Instance.ShowDamage((int)damage, DamagePopupType.Damage, this);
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
        int oldGold = Stats.Gold;
        Stats.Gold += gold;
        coinsSound.Play();
        EmitSignalPlayerGoldChanged(Stats.Gold, oldGold);
    }
    public void SetGold(int gold)
    {
        Stats.Gold = gold;
        EmitSignalPlayerGoldChanged(gold, gold);
    }

    public void Heal(float hp)
    {
        Stats.Health = Math.Clamp(Stats.Health + hp, 0, Stats.MaxHealth);
        EmitSignalPlayerHealthChanged(Stats.Health);
    }

    /// <summary>Attacks until <see cref="ReleaseAttack"/>, in the direction of the AIM actions or straight ahead.</summary>
    public void StartAttack()
    {
        if (dying)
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

    public PlayerSave Save() => new(
        Position.X,
        Position.Y,
        Stats.Health,
        Stats.MaxHealth,
        Stats.DamageMultiplier,
        Stats.Armour,
        Stats.Speed,
        Stats.Gold,
        WeaponsManager.Save());

    public void Load(PlayerSave data)
    {
        Position = new Vector2(data.PosX, data.PosY);
        ResetPhysicsInterpolation();
        Stats.Health = data.Health;
        Stats.MaxHealth = data.MaxHealth;
        Stats.DamageMultiplier = data.DamageMultiplier;
        Stats.Armour = data.Armour;
        Stats.Speed = data.Speed;
        Stats.Gold = data.Gold;
        WeaponsManager.Load(data.Weapons);
        EmitSignalPlayerGoldChanged(Stats.Gold, Stats.Gold);
        EmitSignalPlayerHealthChanged(Stats.Health);
    }
}

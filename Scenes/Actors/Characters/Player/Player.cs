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

    private Joystick movementJoystick = null!;
    private Joystick attackJoystick = null!;
    private bool dying;

    /// <summary>The on-screen joysticks that move the player and aim attacks. Call before adding the player to the tree.</summary>
    public void SetControls(Joystick movement, Joystick attack)
    {
        movementJoystick = movement;
        attackJoystick = attack;
    }

    public override void _PhysicsProcess(double delta)
    {
        // Movement calculation
        Direction = movementJoystick.GetValue();
        if (Direction == Vector2.Zero)
        {
            Direction = Input.GetVector(InputActions.Left, InputActions.Right, InputActions.Up, InputActions.Down);
        }

        Velocity = Direction * Stats.Speed;
        MoveAndSlide();

        // Attack
        if (attackJoystick.OngoingDrag != -1)
        {
            LookAt(attackJoystick.GetValue() + GlobalPosition);
            if (WeaponsManager.Attack())
            {
                PlayAttackAnimation();
            }
        }
        if (WeaponsManager.CurrentWeapon.IsAttacking)
        {
            if (attackJoystick.OngoingDrag == -1)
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

    public void CancelAttack() => WeaponsManager.CancelAttack();
    public void ChangeWeapon() => WeaponsManager.ChangeWeapon();
    // AnimationPlayer.Play does nothing when the animation is already playing, so these are cheap every frame.
    public void PlayIdle() => animationPlayer.Play(AnimationNames.Idle);
    public void PlayWalking() => animationPlayer.Play(AnimationNames.Walking);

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

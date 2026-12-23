namespace DuchyOfThorns;

/// <summary>
/// Base class for all characters in the game
/// </summary>
public partial class Actor : CharacterBody2D
{
	[Export] public Team Team { get; set; } = Team.NEUTRAL;
	[Export] public Stats BaseStats { get; set; } = null!;
	public CharacterStats Stats { get; } = new();
	/// <summary>True while troops can see and attack this actor. Set by <see cref="Battlefield"/>.</summary>
	public bool InBattle { get; set; }
	/// <summary>The tower it stands on, where melee weapons don't reach. Null on the ground.</summary>
	public Watchtower? Tower { get; private set; }
	public bool IsHighUp => Tower is not null;
	/// <summary>True when its shots go over walls and trees.</summary>
	public virtual bool ShootsOver => IsHighUp;
	/// <summary>Where it walks.</summary>
	public Vector2 Direction { get; set; }
	/// <summary>Where it looks and attacks, on the screen. The body itself never rotates; its picture, weapon and hit area do.</summary>
	public Vector2 Facing
	{
		get;
		set
		{
			field = value;
			character.Facing = value;
			TurnWeapon(value.Angle());
		}
	} = Vector2.Down;
	[Export] protected CharacterSprite character = null!;
	[Export] private StunStars stunStars = null!;
	[Export] private HealAura healAura = null!;
	protected Vector2 knockback = Vector2.Zero;
	private Tween? knockbackTween;
	private const float FlinchSeconds = 0.35f;
	private float stunLeft;
	/// <summary>Its collision layer and mask while it isn't on a tower.</summary>
	private uint groundLayer;
	private uint groundMask;
	/// <summary>While stunned it can't walk, attack or use skills.</summary>
	public bool IsStunned => stunLeft > 0;

	public override void _Ready()
	{
		Stats.Reset(BaseStats);
		Facing = Vector2.Down;
	}
	public override void _ExitTree() => Battlefield.Leave(this);

	public virtual void HandleHit(Hit hit, Vector2 impactPosition) => GD.PrintErr("Calling HandleHit from Actor class");
	public virtual void Die() => GD.PrintErr("Calling Die from Actor class");
	/// <summary>A hit by this actor, made stronger by its stats. Each one can be critical.</summary>
	/// <param name="damage">With the damage stats, such as <see cref="Weapon.AttackDamage"/>.</param>
	public Hit CreateHit(float damage, DamageType type, float stunSeconds = 0)
	{
		bool critical = Stats.RollCritical(type);
		return new Hit(critical ? damage * Stats[StatType.CRITICAL_DAMAGE] : damage, type, Team, this, stunSeconds * Stats[StatType.STUN_DURATION], critical);
	}

	/// <summary>Puts it on top of a tower. Nothing on the ground is in its way there, and it isn't in the way of who walks behind the tower.</summary>
	public void ClimbOn(Watchtower tower, Vector2 position)
	{
		Tower = tower;
		groundLayer = CollisionLayer;
		groundMask = CollisionMask;
		CollisionLayer = 0;
		CollisionMask = 0;
		// In front of the picture of the tower, which stands closer to the camera.
		ZIndex++;
		GlobalPosition = position;
		ResetPhysicsInterpolation();
	}

	/// <summary>Puts it back on the ground, in front of the door.</summary>
	public void ClimbOff()
	{
		if (IsInstanceValid(Tower))
		{
			GlobalPosition = Tower!.Doorstep;
			ResetPhysicsInterpolation();
		}
		ZIndex--;
		CollisionLayer = groundLayer;
		CollisionMask = groundMask;
		Tower = null;
	}

	public void HandleKnockback(float amount, Vector2 impactPosition)
	{
		if (IsHighUp)
		{
			return;
		}
		Vector2 direction = impactPosition.DirectionTo(GlobalPosition);
		float strength = Mathf.Clamp(amount, 5f, 20000f);
		knockback = direction * strength;
		knockbackTween?.Kill();
		knockbackTween = CreateTween();
		knockbackTween.TweenMethod(Callable.From<Vector2>(value => knockback = value), knockback, Vector2.Zero, 1f);
		Velocity += knockback;
	}
	/// <summary>Gives health back at once and shows how much.</summary>
	public void Heal(float amount) => ShowHealed(Mend(amount));

	/// <summary>Gives health back with only a green glow. Returns how much it was.</summary>
	public virtual float Mend(float amount)
	{
		float before = Stats.Health;
		Stats.SetHealth(before + amount);
		float healed = Stats.Health - before;
		if (healed > 0)
		{
			healAura.Glow();
		}
		return healed;
	}

	public void ShowHealed(float amount)
	{
		int healed = Mathf.RoundToInt(amount);
		if (healed > 0)
		{
			Globals.Instance.ShowDamage(healed, DamagePopupType.Heal, this);
		}
	}

	/// <summary>Stops what it does for some seconds. A shorter stun doesn't replace a longer one.</summary>
	protected virtual void Stun(float seconds)
	{
		if (seconds <= stunLeft)
		{
			return;
		}
		stunLeft = seconds;
		stunStars.Start();
		character.Play(CharacterAnimations.Stunned, seconds);
	}

	/// <summary>Counts down on every physics tick. Returns true while stunned.</summary>
	protected bool UpdateStun(double delta)
	{
		if (stunLeft <= 0)
		{
			return false;
		}
		stunLeft -= (float)delta;
		if (stunLeft <= 0)
		{
			EndStun();
		}
		return true;
	}

	protected void EndStun()
	{
		stunLeft = 0;
		stunStars.Stop();
	}

	protected void StopKnockback()
	{
		knockbackTween?.Kill();
		knockback = Vector2.Zero;
	}
	protected virtual void TurnWeapon(float angle) { }
	/// <summary>Turns a little to a direction. Called on every physics tick until it looks there.</summary>
	protected void TurnToward(Vector2 direction)
	{
		if (direction != Vector2.Zero)
		{
			Facing = Vector2.FromAngle(Mathf.LerpAngle(Facing.Angle(), direction.Angle(), 0.1f));
		}
	}

	/// <summary>Shows a hit: blood, the damage, and a flinch when it isn't doing something else.</summary>
	protected void ShowHit(float damage, bool bleeds, Vector2 impactPosition, bool critical)
	{
		if (bleeds)
		{
			Vector2 chest = GlobalPosition + Vector2.Up * CharacterSprite.ChestHeight;
			Globals.Instance.SpillBlood(chest, impactPosition.DirectionTo(GlobalPosition).Angle());
		}
		Globals.Instance.ShowDamage(ShownDamage(damage), critical ? DamagePopupType.Critical : DamagePopupType.Damage, this);
		if (!character.IsActing)
		{
			character.Play(CharacterAnimations.Hit, FlinchSeconds);
		}
	}

	/// <summary>The number shown for a hit. Every hit does something, so it is never 0.</summary>
	private static int ShownDamage(float damage) => Math.Max(Mathf.RoundToInt(damage), 1);
}

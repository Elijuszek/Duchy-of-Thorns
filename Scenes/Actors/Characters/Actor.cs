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
	protected Vector2 knockback = Vector2.Zero;
	private Tween? knockbackTween;
	private const float FlinchSeconds = 0.35f;

	public override void _Ready()
	{
		Stats.Reset(BaseStats);
		Facing = Vector2.Down;
	}
	public override void _ExitTree() => Battlefield.Leave(this);

	public virtual void HandleHit(float baseDamage, DamageType type, Vector2 impactPosition) => GD.PrintErr("Calling HandleHit from Actor class");
	public virtual void Die() => GD.PrintErr("Calling Die from Actor class");
	public void HandleKnockback(float amount, Vector2 impactPosition)
	{
		Vector2 direction = impactPosition.DirectionTo(GlobalPosition);
		float strength = Mathf.Clamp(amount, 5f, 20000f);
		knockback = direction * strength;
		knockbackTween?.Kill();
		knockbackTween = CreateTween();
		knockbackTween.TweenMethod(Callable.From<Vector2>(value => knockback = value), knockback, Vector2.Zero, 1f);
		Velocity += knockback;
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
	protected void ShowHit(float damage, bool bleeds, Vector2 impactPosition)
	{
		if (bleeds)
		{
			Vector2 chest = GlobalPosition + Vector2.Up * CharacterSprite.ChestHeight;
			Globals.Instance.SpillBlood(chest, impactPosition.DirectionTo(GlobalPosition).Angle());
		}
		Globals.Instance.ShowDamage(ShownDamage(damage), DamagePopupType.Damage, this);
		if (!character.IsActing)
		{
			character.Play(CharacterAnimations.Hit, FlinchSeconds);
		}
	}

	/// <summary>The number shown for a hit. Every hit does something, so it is never 0.</summary>
	private static int ShownDamage(float damage) => Math.Max(Mathf.RoundToInt(damage), 1);
}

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
	public Vector2 Direction { get; set; }
	protected Vector2 knockback = Vector2.Zero;
	private Tween? knockbackTween;

	public override void _Ready() => Stats.Reset(BaseStats);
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
	public void RotateToward(Vector2 location) => RotateToward(GlobalPosition.DirectionTo(location).Angle());
	public void RotateToward(float angle) => Rotation = Mathf.Wrap(Mathf.LerpAngle(Rotation, angle, 0.1f), -Mathf.Pi, Mathf.Pi);

	/// <summary>The number shown for a hit. Every hit does something, so it is never 0.</summary>
	protected static int ShownDamage(float damage) => Math.Max(Mathf.RoundToInt(damage), 1);
}

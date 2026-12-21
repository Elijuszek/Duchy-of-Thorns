namespace DuchyOfThorns;

/// <summary>
/// Base class for all characters in the game
/// </summary>
public partial class Actor : CharacterBody2D
{
	[Export] public Team Team { get; set; } = Team.NEUTRAL;
	[Export] public Stats Stats { get; set; } = null!;
	public Vector2 Direction { get; set; }
	protected Vector2 knockback = Vector2.Zero;
	public virtual void HandleHit(float baseDamage, Vector2 impactPosition) => GD.PrintErr("Calling HandleHit from Actor class");
	public virtual void Die() => GD.PrintErr("Calling Die from Actor class");
	public void HandleKnockback(float amount, Vector2 impactPosition)
	{
		Vector2 direction = impactPosition.DirectionTo(GlobalPosition);
		float strength = Mathf.Clamp(amount, 5f, 20000f);
		knockback = direction * strength;
		Tween tween = CreateTween();
		tween.TweenMethod(Callable.From<Vector2>(value => knockback = value), knockback, Vector2.Zero, 1f);
		Velocity += knockback;
	}
	public void RotateToward(Vector2 location) => RotateToward(GlobalPosition.DirectionTo(location).Angle());
	public void RotateToward(float angle) => Rotation = Mathf.Wrap(Mathf.LerpAngle(Rotation, angle, 0.1f), -Mathf.Pi, Mathf.Pi);
}

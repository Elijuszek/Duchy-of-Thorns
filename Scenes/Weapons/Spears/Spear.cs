namespace DuchyOfThorns;

/// <summary>
/// Final melee weapon class
/// </summary>
public partial class Spear : Melee
{
	[Export] private float knockBack = 5;
	[Export] private AnimationPlayer animationPlayer = null!;
	public override void Idle()
	{
		base.Idle();
		animationPlayer.Play(AnimationNames.Idle);
	}
	public override void Attack()
	{
		base.Attack();
		animationPlayer.Play(AnimationNames.Attack);
	}
	public override void Deliver()
	{
		base.Deliver();
		animationPlayer.Play(AnimationNames.Idle);
	}
	public override void Walking() => animationPlayer.Play(AnimationNames.Walking);
	public override void Area2DBodyEntered(Node body)
	{
		if (body is Actor actor && actor.Team != team)
		{
			actor.HandleHit(damage, GlobalPosition);
			deliverSound.Play();
			actor.HandleKnockback(knockBack, GlobalPosition);
		}
	}
}

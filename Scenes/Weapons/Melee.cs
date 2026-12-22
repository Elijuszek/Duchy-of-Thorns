namespace DuchyOfThorns;

/// <summary>
/// Intermediate class for all melee weapons
/// </summary>
public partial class Melee : Weapon
{
	[Export] protected CollisionShape2D collisionShape = null!;

	public override void Initialize(Actor wielder)
	{
		base.Initialize(wielder);
		Area2D hitArea = collisionShape.GetParent<Area2D>();
		hitArea.CollisionMask = CollisionLayers.WithOpponentsOf(hitArea.CollisionMask, team);
	}

	public virtual void Area2DBodyEntered(Node body)
	{
		if (body is Actor actor && actor.Team != team)
		{
			actor.HandleHit(AttackDamage, damageType, GlobalPosition);
			deliverSound.Play();
		}
	}
}

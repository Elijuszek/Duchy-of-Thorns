namespace DuchyOfThorns;

/// <summary>
/// Final bow class
/// </summary>
public partial class Bow : Projective
{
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

    public override void Walking()
    {
        base.Walking();
        animationPlayer.Play(AnimationNames.Walk);
    }
}

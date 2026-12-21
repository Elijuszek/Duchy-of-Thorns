namespace DuchyOfThorns;

/// <summary>
/// Final melee weapon class
/// </summary>
public partial class Sword : Melee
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
        float speedScale = (float)(animationPlayer.GetAnimation(AnimationNames.Attack).Length / AttackDuration);
        animationPlayer.Play(AnimationNames.Attack, -1, speedScale);
        attackSound.Play();
    }
    public override void Deliver()
    {
        base.Deliver();
        animationPlayer.Play(AnimationNames.Idle);
    }
    public override void Walking()
    {
        base.Walking();
        animationPlayer.Play(AnimationNames.Walking);
    }
}

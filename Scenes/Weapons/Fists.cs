namespace DuchyOfThorns;

/// <summary>
/// Class for fists functionality, default player weapon
/// </summary>
public partial class Fists : Melee
{
    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private AudioStream[] punchSounds = [];
    private bool swinging;

    public override void _Ready() => animationPlayer.AnimationFinished += name => swinging &= name != AnimationNames.Attack;

    public override void Idle()
    {
        base.Idle();
        PlayIdle();
    }
    public override bool CanAttack() => base.CanAttack() && !swinging;
    public override void Attack()
    {
        base.Attack();
        swinging = true;
        animationPlayer.Play(AnimationNames.Attack);
        ChangePitch();
        attackSound.Play();
    }
    public override void Deliver()
    {
        base.Deliver();
        PlayIdle();
    }
    public override void Area2DBodyEntered(Node body)
    {
        if (body is Actor actor && actor.Team != team)
        {
            actor.HandleHit(AttackDamage, damageType, GlobalPosition);
            deliverSound.Stream = punchSounds[Random.Shared.Next(punchSounds.Length)];
            deliverSound.Play();
        }
    }
    public override void Walking() => PlayIdle();
    public void ChangePitch() => attackSound.PitchScale = Utilities.GetRandomFloat(0.8f, 1);

    private void PlayIdle()
    {
        swinging = false;
        animationPlayer.Play(AnimationNames.Idle);
    }
}

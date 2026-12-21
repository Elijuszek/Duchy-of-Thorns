namespace DuchyOfThorns;

/// <summary>
/// Melee troop: chases a detected enemy (ENGAGE) and attacks once it is in the attack zone.
/// </summary>
public partial class Infantry : Troop
{
    [Export] protected Area2D attackZone = null!;

    private void AttackZoneBodyEntered(PhysicsBody2D body)
    {
        if (body is Actor actor && actor.Team != Team)
        {
            enemy = actor;
            SetState(TroopState.ATTACK);
        }
    }

    private void AttackZoneBodyExited(PhysicsBody2D body)
    {
        if (body == enemy && !IsQueuedForDeletion())
        {
            SetState(TroopState.ENGAGE);
        }
    }
}

namespace DuchyOfThorns;

/// <summary>
/// TODO:
/// 1. Implement raycasting to check if there is a wall between the unit and the target,
/// if so the unit should move to a position where it can attack the target.
/// 2. Unit should cancel the attack if the target is out of range or dead.
///
/// Ranged troop: attacks a detected enemy straight away, from where it stands.
/// </summary>
public partial class Ranged : Troop
{
    protected override TroopState StateOnEnemyDetected => TroopState.ATTACK;

    /// <summary>Called by the Attack animation when the projectile leaves the weapon.</summary>
    private void Deliver()
    {
        weapon.Deliver();
        PlayMovementAnimation(AnimationNames.Idle);
    }
}

namespace DuchyOfThorns;

/// <summary>
/// TODO:
/// 1. Implement raycasting to check if there is a wall between the unit and the target,
/// if so the unit should move to a position where it can attack the target.
/// 2. Unit should cancel the attack if the target is out of range or dead.
///
/// Ranged troop: shoots as soon as its weapon is drawn.
/// </summary>
public partial class Ranged : Troop
{
    private const float ShotSeconds = 0.35f;

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (weapon is Projective { IsReady: true } projective)
        {
            projective.Shoot();
            // Troops never run out of ammo.
            projective.SetCurrentAmmo(projective.MaxAmmo);
            character.Play(CharacterAnimations.ShotOf(projective.Style), ShotSeconds);
        }
    }
}

namespace DuchyOfThorns;

/// <summary>
/// A potion with three doses; each press drinks one and shows how much is left.
/// </summary>
public partial class HealingPotion : TouchScreenButton
{
    private const float HealPerDose = 50;

    /// <summary>The sprite's animations, indexed by the number of doses left.</summary>
    private static readonly StringName[] FillAnimations = ["Empty", "BarelyFull", "HalfFull", "Full"];

    [Export] private AnimatedSprite2D sprite = null!;
    private int doses = FillAnimations.Length - 1;

    private void OnPressed()
    {
        if (doses == 0)
        {
            return;
        }
        doses--;
        sprite.Play(FillAnimations[doses]);
        Globals.Instance.DrinkHealingPotion(HealPerDose);
    }
}

namespace DuchyOfThorns;

/// <summary>
/// Shows pooled hit effects (blood and damage numbers), so a hit doesn't instantiate scenes.
/// </summary>
public partial class EffectsManager : Node2D
{
    [Export] private int startingCount = 10;
    [Export] private PackedScene bloodScene = null!;
    [Export] private PackedScene damagePopupScene = null!;
    [Export] private PackedScene skillRingScene = null!;
    [Export] private int startingRings = 3;

    private ObjectPool<Blood> bloodPool = null!;
    private ObjectPool<DamagePopup> damagePopupPool = null!;
    private ObjectPool<SkillRing> skillRingPool = null!;

    public override void _Ready()
    {
        bloodPool = new ObjectPool<Blood>(this, bloodScene, startingCount);
        damagePopupPool = new ObjectPool<DamagePopup>(this, damagePopupScene, startingCount);
        skillRingPool = new ObjectPool<SkillRing>(this, skillRingScene, startingRings);
    }

    public void HandleBloodSpilled(Vector2 position, float rotation) => bloodPool.Take().Spill(position, rotation);

    public void HandleDamageShown(int amount, DamagePopupType type, Node2D target) => damagePopupPool.Take().Display(amount, type, target);

    public void HandleSkillShown(Vector2 position, float range, Color color) => skillRingPool.Take().Spread(position, range, color);
}

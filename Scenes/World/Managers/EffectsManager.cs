using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Shows pooled hit effects (blood, damage numbers and what is left of arrows), so a hit doesn't instantiate scenes.
/// </summary>
public partial class EffectsManager : Node2D
{
    [Export] private int startingCount = 10;
    [Export] private PackedScene bloodScene = null!;
    [Export] private PackedScene damagePopupScene = null!;
    [Export] private PackedScene skillRingScene = null!;
    [Export] private int startingRings = 3;
    [ExportGroup("Arrows")]
    [Export] private PackedScene stuckArrowScene = null!;
    [Export] private PackedScene brokenArrowScene = null!;
    /// <summary>Holds the arrows that stick somewhere. It is sorted with the trees, buildings and characters.</summary>
    [Export] private Node2D arrows = null!;
    /// <summary>With more than this many, the oldest one goes.</summary>
    [Export] private int mostStuckArrows = 40;

    /// <summary>What breaks an arrow, instead of holding it. The scripts that write the scenes put bodies in it.</summary>
    private static readonly StringName StoneGroup = "Stone";

    private ObjectPool<Blood> bloodPool = null!;
    private ObjectPool<DamagePopup> damagePopupPool = null!;
    private ObjectPool<SkillRing> skillRingPool = null!;
    private ObjectPool<StuckArrow> stuckArrowPool = null!;
    private ObjectPool<BrokenArrow> brokenArrowPool = null!;
    /// <summary>The oldest first.</summary>
    private readonly List<StuckArrow> stuckArrows = [];

    public override void _Ready()
    {
        bloodPool = new ObjectPool<Blood>(this, bloodScene, startingCount);
        damagePopupPool = new ObjectPool<DamagePopup>(this, damagePopupScene, startingCount);
        skillRingPool = new ObjectPool<SkillRing>(this, skillRingScene, startingRings);
        stuckArrowPool = new ObjectPool<StuckArrow>(arrows, stuckArrowScene, startingCount, arrow => arrow.RemovedFromScene += _ => stuckArrows.Remove(arrow));
        brokenArrowPool = new ObjectPool<BrokenArrow>(arrows, brokenArrowScene, startingCount / 2);
    }

    public void HandleBloodSpilled(Vector2 position, float rotation) => bloodPool.Take().Spill(position, rotation);

    public void HandleDamageShown(int amount, DamagePopupType type, Node2D target) => damagePopupPool.Take().Display(amount, type, target);

    public void HandleSkillShown(Vector2 position, float range, Color color) => skillRingPool.Take().Spread(position, range, color);

    /// <param name="position">On the ground below the arrow.</param>
    /// <param name="body">What it hit: stone breaks it, and all the rest holds it.</param>
    public void HandleArrowStopped(ProjectileType type, Vector2 position, float rotation, Node body)
    {
        if (body.IsInGroup(StoneGroup))
        {
            brokenArrowPool.Take().Break(position, rotation);
            return;
        }
        if (stuckArrows.Count >= mostStuckArrows)
        {
            stuckArrows[0].RemoveFromScene();
        }
        StuckArrow arrow = stuckArrowPool.Take();
        stuckArrows.Add(arrow);
        arrow.Stick(type, position, rotation, body);
    }

    /// <summary>Called twice a second. An arrow doesn't stay in the air when what it sticks in is gone.</summary>
    private void DropLooseArrows()
    {
        for (int i = stuckArrows.Count - 1; i >= 0; i--)
        {
            if (!stuckArrows[i].IsHeld)
            {
                stuckArrows[i].RemoveFromScene();
            }
        }
    }
}

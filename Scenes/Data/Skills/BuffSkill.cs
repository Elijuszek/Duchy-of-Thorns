using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Makes the player stronger for a while: with stat modifiers, a shield that takes damage, or both.
/// </summary>
[GlobalClass]
public partial class BuffSkill : ActiveSkill
{
    [Export] public float Duration { get; set; } = 10;
    /// <summary>Counted once per level while it lasts.</summary>
    [Export] public StatModifier[] TemporaryModifiers { get; set; } = [];
    /// <summary>Damage a magic shield takes before the health does.</summary>
    [Export] public float Shield { get; set; }
    [Export] public float ShieldPerLevel { get; set; }

    private const float ShownRange = 60;

    public override void Use(Player player, int level)
    {
        player.Skills.StartBuff(this, level);
        Globals.Instance.ShowSkill(player.GlobalPosition, ShownRange, EffectColor);
    }

    protected override IEnumerable<(string Name, string Value)> UseAt(int level)
    {
        foreach ((string, string) effect in StatText.Describe(TemporaryModifiers, level))
        {
            yield return effect;
        }
        if (Shield > 0)
        {
            yield return ("Damage stopped", StatText.Number(GetShield(level)));
        }
        yield return ("Lasts", StatText.Seconds(Duration));
    }

    public float GetShield(int level) => Shield > 0 ? Shield + ShieldPerLevel * (level - 1) : 0;
}

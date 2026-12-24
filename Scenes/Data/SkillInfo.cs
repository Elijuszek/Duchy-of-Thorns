using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// A skill in the skill tree. One without a class of its own only changes stats.
/// </summary>
[GlobalClass]
public partial class SkillInfo : GameInfo
{
    /// <summary>Whose points it takes, one for each level.</summary>
    [Export] public SkillBranch Branch { get; set; }
    [Export] public int MaxLevel { get; set; } = 5;
    /// <summary>Levels that everyone has from the start.</summary>
    [Export] public int FreeLevels { get; set; }
    /// <summary>The class level needed for the first level, in each class it belongs to. In the middle of the tree it is the common level.</summary>
    [Export] public int RequiredLevel { get; set; } = 1;
    /// <summary>How many class levels more each next level needs.</summary>
    [Export] public int LevelStep { get; set; } = 1;
    /// <summary>How strong it is, which decides what its levels cost: 1 for most, up to 4 for the best.</summary>
    [Export(PropertyHint.Range, "1,4")] public int Power { get; set; } = 1;
    /// <summary>Skills that must be learned first.</summary>
    [Export] public SkillInfo[] Requires { get; set; } = [];
    /// <summary>Applied once per level.</summary>
    [Export] public StatModifier[] Modifiers { get; set; } = [];
    /// <summary>Applied once, at the highest level. Only for stats that start the same for everyone (<see cref="Stats.ForEveryone"/>).</summary>
    [Export] public StatModifier[] LastLevelModifiers { get; set; } = [];

    /// <summary>The gold for the first level, for each power from 1.</summary>
    private static readonly int[] prices = [20, 35, 60, 100];

    /// <summary>The gold for one of its levels, from 1. Each next level costs as much more as the first.</summary>
    public int PriceOf(int level) => prices[Power - 1] * level;

    /// <summary>The class level needed for one of its levels, from 1.</summary>
    public int RequiredLevelFor(int level) => RequiredLevel + LevelStep * (level - 1);

    /// <summary>What it does at a level, for the info popup: a name and a value. Every level gives the same names, in the same order.</summary>
    public virtual IEnumerable<(string Name, string Value)> EffectsAt(int level) =>
    [
        .. StatText.Describe(Modifiers, level),
        .. LastLevelModifiers.Select(modifier => (StatText.NameOf(modifier.Stat),
            StatText.Total(modifier.Stat, Stats.ForEveryone(modifier.Stat) + (level >= MaxLevel ? modifier.Amount : 0)))),
    ];
}

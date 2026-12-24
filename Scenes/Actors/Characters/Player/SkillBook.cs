using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What the player has learned in the skill tree, and the points for it. Each class level gives points for the
/// skills of that class, and each common level for the middle of the tree. An upgrade also costs gold.
/// <see cref="PlayerSkills"/> is for using skills.
/// </summary>
public sealed class SkillBook(Player player)
{
    /// <summary>The branches that have points of their own, in the order of <see cref="DamageType"/>.</summary>
    private static readonly SkillBranch[] classBranches = [SkillBranch.WARRIOR, SkillBranch.RANGER, SkillBranch.MAGE];

    /// <summary>One more point at every so many levels.</summary>
    private const int ExtraPointEvery = 3;

    /// <summary>Raised when a skill was learned, and when all were reset.</summary>
    public event Action? Changed;

    /// <summary>Only what was learned with points; the levels are with the free ones.</summary>
    private readonly Dictionary<SkillInfo, int> levels = [];

    public int LevelOf(SkillInfo skill) => levels.GetValueOrDefault(skill, skill.FreeLevels);

    /// <summary>All the points that a class, or the common level, has given by a level.</summary>
    public static int PointsAt(int level) => level - 1 + level / ExtraPointEvery;

    /// <summary>The points left for one branch.</summary>
    public int PointsFor(SkillBranch branch)
    {
        // Never below 0, also when a later version gives fewer points.
        int spent = levels.Sum(entry => Takes(entry.Key, branch) ? entry.Value - entry.Key.FreeLevels : 0);
        return Math.Max(PointsAt(LevelIn(branch)) - spent, 0);
    }

    /// <summary>All points that are left.</summary>
    public int PointsLeft => PointsFor(SkillBranch.GENERAL) + classBranches.Sum(PointsFor);

    /// <summary>What was learned with points, counted once for each branch that gave one.</summary>
    public int PointsSpent => levels.Sum(entry => (entry.Value - entry.Key.FreeLevels) * BranchesOf(entry.Key).Count());

    /// <summary>What a reset gives back. That is less than was spent when an older version gave more points.</summary>
    public int PointsBack => PointsAt(player.CommonLevel) + classBranches.Sum(branch => PointsAt(LevelIn(branch))) - PointsLeft;

    /// <summary>True when something was learned with points, which a reset gives back.</summary>
    public bool CanReset => levels.Count > 0;

    /// <summary>The player only sees what is learned and what comes right after that. The rest is a surprise.</summary>
    public bool IsRevealed(SkillInfo skill) =>
        LevelOf(skill) > 0 || skill.Requires.Length == 0 || skill.Requires.Any(required => LevelOf(required) > 0);

    public bool CanLearn(SkillInfo skill) => LevelOf(skill) < skill.MaxLevel && !MissingFor(skill).Any();

    /// <summary>True when the classes have the level that the next level of a skill needs.</summary>
    public bool HasLevelFor(SkillInfo skill) =>
        BranchesOf(skill).All(branch => LevelIn(branch) >= skill.RequiredLevelFor(LevelOf(skill) + 1));

    /// <summary>What the player still needs for the next level of a skill, as text.</summary>
    public IEnumerable<string> MissingFor(SkillInfo skill)
    {
        foreach (SkillInfo required in skill.Requires)
        {
            if (LevelOf(required) == 0)
            {
                yield return IsRevealed(required) ? required.Name : "a skill you haven't found";
            }
        }
        int level = skill.RequiredLevelFor(LevelOf(skill) + 1);
        foreach (SkillBranch branch in BranchesOf(skill))
        {
            if (LevelIn(branch) < level)
            {
                yield return branch == SkillBranch.GENERAL ? $"common level {level}" : $"{NameOf(branch).ToLowerInvariant()} level {level}";
            }
            if (PointsFor(branch) == 0)
            {
                yield return PointOf(branch);
            }
        }
        int price = NextPrice(skill);
        if (player.Gold < price)
        {
            yield return $"{price - player.Gold} more gold";
        }
    }

    private int NextPrice(SkillInfo skill) => skill.PriceOf(LevelOf(skill) + 1);

    /// <summary>What the next level of a skill takes, as text.</summary>
    public string CostOf(SkillInfo skill) => string.Join(", ", BranchesOf(skill).Select(PointOf).Append($"{NextPrice(skill)} gold"));

    /// <summary>Spends the points and the gold for one level. Returns false when that isn't possible.</summary>
    public bool Learn(SkillInfo skill)
    {
        if (!CanLearn(skill))
        {
            return false;
        }
        player.SetGold(player.Gold - NextPrice(skill));
        int level = LevelOf(skill) + 1;
        levels[skill] = level;
        player.Progress.Skills[skill.Id] = level;
        Apply(skill, level);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Gives all points back, but not the gold that was paid.</summary>
    public void Reset()
    {
        foreach (SkillInfo skill in levels.Keys)
        {
            Apply(skill, 0);
        }
        levels.Clear();
        player.Progress.Skills.Clear();
        player.Skills.ForgetUnlearned();
        Changed?.Invoke();
    }

    /// <summary>Takes the levels from the progress of a player who was just loaded.</summary>
    public void Load()
    {
        levels.Clear();
        foreach ((string id, int level) in player.Progress.Skills)
        {
            if (GameData.FindSkill(id) is SkillInfo skill && level > skill.FreeLevels)
            {
                levels[skill] = Math.Min(level, skill.MaxLevel);
                Apply(skill, levels[skill]);
            }
        }
    }

    private void Apply(SkillInfo skill, int level)
    {
        // Without this, a skill that gives stats for a while would lose them.
        if (skill.Modifiers.Length > 0)
        {
            player.Stats.SetModifiers(skill, skill.Modifiers, level);
        }
        if (skill.LastLevelModifiers.Length > 0)
        {
            player.Stats.SetModifiers(skill.LastLevelModifiers, skill.LastLevelModifiers, level >= skill.MaxLevel ? 1 : 0);
        }
    }

    /// <summary>The level of a class, or the common level.</summary>
    public int LevelIn(SkillBranch branch) => branch == SkillBranch.GENERAL
        ? player.CommonLevel
        : player.LevelOf((DamageType)Array.IndexOf(classBranches, branch));

    public string NameOf(SkillBranch branch) => branch == SkillBranch.GENERAL ? "Common" : player.ClassOf((DamageType)Array.IndexOf(classBranches, branch)).Name;

    private string PointOf(SkillBranch branch) =>
        branch == SkillBranch.GENERAL ? "1 common point" : $"1 {NameOf(branch).ToLowerInvariant()} point";

    private static bool Takes(SkillInfo skill, SkillBranch branch) =>
        branch == SkillBranch.GENERAL ? skill.Branch == SkillBranch.GENERAL : skill.Branch.HasFlag(branch);

    private static IEnumerable<SkillBranch> BranchesOf(SkillInfo skill) =>
        skill.Branch == SkillBranch.GENERAL ? [SkillBranch.GENERAL] : classBranches.Where(branch => skill.Branch.HasFlag(branch));
}

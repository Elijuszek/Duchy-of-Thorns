namespace DuchyOfThorns;

/// <summary>
/// A skill in the skill tree.
/// </summary>
[GlobalClass]
public partial class SkillInfo : GameInfo
{
    [Export] public int MaxLevel { get; set; } = 5;
    /// <summary>Skills that must be learned first.</summary>
    [Export] public SkillInfo[] Requires { get; set; } = [];
    /// <summary>Applied once per level.</summary>
    [Export] public StatModifier[] Modifiers { get; set; } = [];
}

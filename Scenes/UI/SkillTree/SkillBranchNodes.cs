namespace DuchyOfThorns;

/// <summary>
/// Holds the <see cref="SkillNode"/>s of one part of the skill tree, and gives them and their links a colour.
/// </summary>
public partial class SkillBranchNodes : Control
{
    [Export] public Color Color { get; set; } = Colors.White;
}

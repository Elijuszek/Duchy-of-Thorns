namespace DuchyOfThorns;

/// <summary>
/// One skill in the <see cref="SkillTree"/>. The ring around it fills with each level.
/// Its place in the scene is its place in the tree.
/// </summary>
public partial class SkillNode : TextureButton
{
    [Export] public SkillInfo Skill { get; set; } = null!;
    [Export] private TextureRect icon = null!;
    [Export] private TextureProgressBar ring = null!;
    /// <summary>Over a skill that isn't learned yet.</summary>
    [Export] private CanvasItem shade = null!;
    /// <summary>Around a skill that can be learned now.</summary>
    [Export] private CanvasItem halo = null!;

    /// <summary>In the tree, before it is moved and zoomed.</summary>
    public Vector2 Center => Position + Size / 2;

    public override void _Ready()
    {
        icon.Texture = Skill.Icon;
        ring.MaxValue = Skill.MaxLevel;
        ring.TintProgress = GetParent<SkillBranchNodes>().Color;
    }

    public void ShowState(int level, bool canLearn)
    {
        ring.Value = level;
        shade.Visible = level == 0;
        halo.Visible = canLearn;
    }
}

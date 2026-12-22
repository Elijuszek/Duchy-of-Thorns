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
    /// <summary>The star behind a skill that is learned, in the colour of the branch. It shines brighter with each level.</summary>
    [Export] private CanvasItem glow = null!;
    /// <summary>The same light on the skill itself.</summary>
    [Export] private CanvasItem core = null!;
    [Export] private CanvasItem burst = null!;
    [Export] private AnimationPlayer animationPlayer = null!;

    private static readonly StringName Strength = "strength";
    private static readonly StringName Phase = "phase";

    /// <summary>Null until the tree is filled for the first time.</summary>
    private int? shownLevel;

    /// <summary>In the tree, before it is moved and zoomed.</summary>
    public Vector2 Center => Position + Size / 2;

    public override void _Ready()
    {
        icon.Texture = Skill.Icon;
        ring.MaxValue = Skill.MaxLevel;
        Color color = GetParent<SkillBranchNodes>().Color;
        ring.TintProgress = color;
        glow.Modulate = color;
        glow.SetInstanceShaderParameter(Phase, (Position.X + Position.Y * 3) % 100);
        core.Modulate = color;
        burst.Modulate = color;
    }

    /// <summary>One that isn't revealed is only a faint star, which can't be pressed.</summary>
    public void ShowState(int level, bool canLearn, bool revealed)
    {
        Disabled = !revealed;
        icon.Visible = revealed;
        ring.Visible = revealed;
        ring.Value = level;
        shade.Visible = revealed && level == 0;
        halo.Visible = canLearn;
        float strength = (float)level / Skill.MaxLevel;
        glow.Visible = level > 0;
        glow.SetInstanceShaderParameter(Strength, strength);
        core.SelfModulate = new Color(1, 1, 1, strength);
        if (level > shownLevel)
        {
            animationPlayer.Stop();
            animationPlayer.Play(AnimationNames.Learned);
        }
        shownLevel = level;
    }
}

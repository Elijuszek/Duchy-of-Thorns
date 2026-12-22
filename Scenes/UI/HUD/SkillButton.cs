namespace DuchyOfThorns;

/// <summary>
/// Selects one skill of the active class, and shows whether it can be used now.
/// </summary>
public partial class SkillButton : TouchScreenButton
{
    [Signal] public delegate void SkillPressedEventHandler(int slot);

    /// <summary>Which skill of the class it is, from 0.</summary>
    [Export] private int slot;
    [Export] private Sprite2D icon = null!;
    /// <summary>Goes round while the skill cools down.</summary>
    [Export] private TextureProgressBar cooldown = null!;
    [Export] private Label cooldownLabel = null!;
    /// <summary>Over the icon while the skill can't be used for another reason.</summary>
    [Export] private CanvasItem unavailable = null!;
    [Export] private CanvasItem noMana = null!;
    /// <summary>The class level that is needed.</summary>
    [Export] private Label lockLabel = null!;
    /// <summary>Around the button while attacks use this skill.</summary>
    [Export] private CanvasItem selected = null!;

    private Player? player;
    private ActiveSkill? skill;
    private int shownSeconds;

    /// <summary>Called when there is a new player, and when the weapon in hand changes.</summary>
    public void ShowSkill(Player? owner)
    {
        player = owner;
        skill = owner?.Skills.Bar[slot];
        SetProcess(skill is not null);
        if (skill is not null)
        {
            icon.Texture = skill.Icon;
            lockLabel.Text = $"Lv {skill.UnlockLevel}";
        }
    }

    public override void _Ready() => SetProcess(false);

    public override void _Process(double delta)
    {
        SkillState state = player!.Skills.StateOf(skill!);
        unavailable.Visible = state is SkillState.LOCKED or SkillState.NO_MANA;
        lockLabel.Visible = state == SkillState.LOCKED;
        noMana.Visible = state == SkillState.NO_MANA;
        selected.Visible = player.Skills.Selected == skill;
        cooldown.Visible = state == SkillState.COOLING_DOWN;
        cooldownLabel.Visible = cooldown.Visible;
        if (!cooldown.Visible)
        {
            return;
        }
        float left = player.Skills.CooldownLeft(skill!);
        cooldown.Value = left / skill!.Cooldown;
        int seconds = Mathf.CeilToInt(left);
        if (seconds != shownSeconds)
        {
            shownSeconds = seconds;
            cooldownLabel.Text = seconds.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void OnPressed() => EmitSignalSkillPressed(slot);
}

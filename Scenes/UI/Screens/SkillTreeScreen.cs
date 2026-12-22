namespace DuchyOfThorns;

/// <summary>
/// The skill tree with the points that are left. The game is paused for as long as it is open.
/// </summary>
public partial class SkillTreeScreen : CanvasLayer
{
    [Export] private SkillTree tree = null!;
    /// <summary>The points of each class, in the order of <see cref="DamageType"/>, and those for the middle.</summary>
    [Export] private Label[] classPoints = [];
    [Export] private Label generalPoints = null!;
    [Export] private Label goldLabel = null!;
    [Export] private Button resetButton = null!;
    [Export] private CanvasLayer resetQuestion = null!;
    [Export] private Label resetLabel = null!;
    [Export] private AudioStreamPlayer click = null!;

    private Player player = null!;

    public void Initialize(Player player)
    {
        this.player = player;
        GetTree().Paused = true;
        // The game is paused behind the tree, so frames only need drawing when the tree changes.
        OS.LowProcessorUsageMode = true;
        tree.Explain(Describe);
        tree.SkillPressed += Learn;
        player.SkillBook.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree()
    {
        player.SkillBook.Changed -= Refresh;
        // Once closed this screen only waits for its click sound, and another one may be open.
        if (Visible)
        {
            OS.LowProcessorUsageMode = false;
        }
    }

    /// <summary>The key that opened it also closes it.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !(@event.IsActionPressed(InputActions.SkillTree) || @event.IsActionPressed(InputActions.Pause)))
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        click.Play();
        if (resetQuestion.Visible)
        {
            resetQuestion.Hide();
        }
        else
        {
            Close();
        }
    }

    private void Refresh()
    {
        SkillBook book = player.SkillBook;
        tree.ShowState(book);
        for (int i = 0; i < classPoints.Length; i++)
        {
            classPoints[i].Text = Text(book.PointsFor((SkillBranch)(1 << i)));
        }
        generalPoints.Text = Text(book.PointsFor(SkillBranch.GENERAL));
        goldLabel.Text = Text(player.Gold);
        int cost = book.ResetCost;
        resetButton.Disabled = cost == 0 || player.Gold < cost;
        resetButton.Text = cost == 0 ? "Reset" : $"Reset ({cost} gold)";
        resetLabel.Text = $"You get all points back, for {cost} gold.";
    }

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    private void Learn(SkillInfo skill)
    {
        if (player.SkillBook.Learn(skill))
        {
            click.Play();
        }
    }

    private void ResetConfirmed()
    {
        resetQuestion.Hide();
        player.SkillBook.Reset();
    }

    private void Close()
    {
        GetTree().Paused = false;
        OS.LowProcessorUsageMode = false;
        Hide();
        click.Finished += QueueFree;
    }

    private InfoContent Describe(SkillInfo skill)
    {
        SkillBook book = player.SkillBook;
        int level = book.LevelOf(skill);
        bool learned = level > 0;
        bool hasNext = level < skill.MaxLevel;
        var current = skill.EffectsAt(Math.Max(level, 1)).ToArray();
        var next = hasNext ? skill.EffectsAt(level + 1).ToArray() : current;
        return new InfoContent(skill.Name)
        {
            Icon = skill.Icon,
            Subtitle = learned ? $"Level {level} of {skill.MaxLevel}" : "Not learned",
            Description = skill.Description,
            NowTitle = learned ? "Now" : "",
            NextTitle = hasNext ? $"Level {level + 1}" : "",
            Rows = [.. current.Zip(next, (now, then) => new InfoRow(now.Name, now.Value, then.Value))],
            Cost = hasNext ? book.CostOf(skill) : "",
            Missing = hasNext ? [.. book.MissingFor(skill)] : [],
        };
    }
}

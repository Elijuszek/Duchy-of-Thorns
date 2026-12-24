namespace DuchyOfThorns;

/// <summary>
/// The skill tree, with the levels and the points that are left next to it.
/// </summary>
public partial class SkillsPage : BookPage
{
    [Export] private SkillTree tree = null!;
    /// <summary>In the order of <see cref="DamageType"/>.</summary>
    [Export] private LevelBar[] classBars = [];
    [Export] private LevelBar commonBar = null!;
    [Export] private Label goldLabel = null!;
    [Export] private Button resetButton = null!;
    [Export] private CanvasLayer resetQuestion = null!;
    [Export] private Label resetLabel = null!;
    [Export] private CanvasLayer upgradeQuestion = null!;
    [Export] private Label upgradeHeading = null!;
    [Export] private InfoView upgradeView = null!;
    [Export] private Button upgradeButton = null!;

    /// <summary>The skill the player is asked about.</summary>
    private SkillInfo? asked;

    protected override void Prepare()
    {
        tree.Explain(popup, Describe);
        tree.SkillPressed += AskUpgrade;
        tree.LookAtStart((SkillBranch)(1 << (int)player.ActiveClass.Type));
        player.SkillBook.Changed += Refresh;
    }

    public override void _ExitTree() => player.SkillBook.Changed -= Refresh;

    public override bool CloseQuestion()
    {
        bool asked = resetQuestion.Visible || upgradeQuestion.Visible;
        resetQuestion.Hide();
        upgradeQuestion.Hide();
        return asked;
    }

    public override void Refresh()
    {
        SkillBook book = player.SkillBook;
        tree.ShowState(book);
        for (int i = 0; i < classBars.Length; i++)
        {
            classBars[i].ShowLevel(player.ExperienceOf(player.ClassOf((DamageType)i)), book.PointsFor((SkillBranch)(1 << i)));
        }
        commonBar.ShowLevel(player.CommonExperience, book.PointsFor(SkillBranch.GENERAL));
        goldLabel.Text = player.Gold.ToString(CultureInfo.InvariantCulture);
        resetButton.Disabled = !book.CanReset;
    }

    /// <summary>The keys move the tree, but not behind a question or another page.</summary>
    private void UpdateKeys() => tree.SetProcess(IsVisibleInTree() && !resetQuestion.Visible && !upgradeQuestion.Visible);

    /// <summary>Shows what the next level changes. Points and gold are only spent after the player agrees.</summary>
    private void AskUpgrade(SkillInfo skill)
    {
        if (Describe(skill) is not InfoContent content)
        {
            return;
        }
        SkillBook book = player.SkillBook;
        int level = book.LevelOf(skill);
        asked = skill;
        popup.Close();
        click.Play();
        upgradeHeading.Text = level == skill.MaxLevel ? "Fully upgraded" : level == 0 ? "Learn skill?" : "Upgrade skill?";
        upgradeView.Fill(content);
        upgradeButton.Text = level == 0 ? "Learn" : "Upgrade";
        upgradeButton.Visible = level < skill.MaxLevel;
        upgradeButton.Disabled = !book.CanLearn(skill);
        upgradeQuestion.Show();
    }

    private void UpgradeConfirmed()
    {
        upgradeQuestion.Hide();
        player.SkillBook.Learn(asked!);
    }

    private void AskReset()
    {
        click.Play();
        SkillBook book = player.SkillBook;
        string points = book.PointsBack < book.PointsSpent ? $"{book.PointsBack} of your {book.PointsSpent} points" : "all points";
        resetLabel.Text = $"You get {points} back,\nbut not the gold you paid.";
        resetQuestion.Show();
    }

    private void ResetConfirmed()
    {
        resetQuestion.Hide();
        player.SkillBook.Reset();
    }

    /// <summary>Null for a skill the player doesn't know about yet.</summary>
    private InfoContent? Describe(SkillInfo skill)
    {
        SkillBook book = player.SkillBook;
        if (!book.IsRevealed(skill))
        {
            return null;
        }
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
            NowTitle = "Now",
            NextTitle = hasNext ? $"Level {level + 1}" : "",
            Rows = [.. current.Zip(next, (now, then) => new InfoRow(now.Name, learned ? now.Value : "-", then.Value))],
            Cost = hasNext ? book.CostOf(skill) : "",
            Missing = hasNext ? [.. book.MissingFor(skill)] : [],
        };
    }
}

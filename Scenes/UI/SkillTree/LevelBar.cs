namespace DuchyOfThorns;

/// <summary>
/// The level of one class, or of all together: the experience towards the next one, and the points that are left.
/// </summary>
public partial class LevelBar : Control
{
    [Export] private string title = "";
    [Export] private Label levelLabel = null!;
    [Export] private Label pointsLabel = null!;
    [Export] private ProgressBar bar = null!;
    [Export] private Label experienceLabel = null!;

    public void ShowLevel(int experience, int points)
    {
        int level = Levels.Of(experience);
        int start = Levels.ExperienceFor(level);
        int needed = Levels.ExperienceFor(level + 1) - start;
        levelLabel.Text = $"{title} {level}";
        pointsLabel.Text = points == 1 ? "1 point" : $"{points} points";
        bar.MaxValue = needed;
        bar.Value = experience - start;
        experienceLabel.Text = $"{experience - start}/{needed} XP";
    }
}

namespace DuchyOfThorns;

/// <summary>
/// Shows the gold earned in a wave, counting up. The game is paused until the player continues.
/// </summary>
public partial class AssaultOverScreen : CanvasLayer
{
    private const float CountUpTime = 2;
    private static readonly StringName VictoryLabel = "VictoryLabel";
    private static readonly StringName DefeatLabel = "DefeatLabel";

    [Signal] public delegate void ContinueEventHandler();
    [Export] private Label heading = null!;
    [Export] private Label lootLabel = null!;
    [Export] private Label rewardLabel = null!;
    /// <summary>What the city earns after every wave.</summary>
    [Export] private Label incomeLabel = null!;
    [Export] private Label earnedLabel = null!;
    [Export] private Label totalLabel = null!;
    [Export] private AudioStreamPlayer click = null!;

    public void Initialize(bool victory, int lootGold, int rewardGold, int incomeGold, int safeGold)
    {
        GetTree().Paused = true;
        heading.Text = victory ? "Victory!" : "Defeat!";
        heading.ThemeTypeVariation = victory ? VictoryLabel : DefeatLabel;

        Tween goldTween = CreateTween().SetParallel();
        CountUp(goldTween, lootLabel, lootGold);
        CountUp(goldTween, rewardLabel, rewardGold);
        CountUp(goldTween, incomeLabel, incomeGold);
        CountUp(goldTween, earnedLabel, lootGold + rewardGold + incomeGold);
        CountUp(goldTween, totalLabel, safeGold);
    }

    private static void CountUp(Tween tween, Label label, int gold) => tween.TweenMethod(
        Callable.From<int>(value => label.Text = value.ToString(CultureInfo.InvariantCulture)), 0, gold, CountUpTime);

    private void ContinueButtonPressed()
    {
        GetTree().Paused = false;
        Hide();
        click.Finished += QueueFree;
        EmitSignalContinue();
    }
}

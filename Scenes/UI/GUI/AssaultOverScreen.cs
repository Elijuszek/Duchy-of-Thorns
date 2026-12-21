namespace DuchyOfThorns;

/// <summary>
/// Class for assault over screen functionality
/// </summary>
public partial class AssaultOverScreen : CanvasLayer
{
    [Signal] public delegate void ContinueEventHandler();
    [Export] private Label title = null!;
    [Export] private Label lootLabel = null!;
    [Export] private Label rewardLabel = null!;
    [Export] private Label earnedLabel = null!;
    [Export] private Label totalLabel = null!;

    public void Initialize(bool victory, int lootGold, int rewardGold, int safeGold)
    {
        int earnedGold = lootGold + rewardGold;
        GetTree().Paused = true;
        if (victory)
        {
            title.Text = "Victory!";
            title.Modulate = Color.Color8(6, 125, 26);
        }
        else
        {
            title.Text = "Defeat!";
            title.Modulate = Color.Color8(158, 9, 22);
        }
        Tween goldTween = CreateTween();
        goldTween.SetTrans(Tween.TransitionType.Linear);
        goldTween.SetEase(Tween.EaseType.Out);
        goldTween.SetParallel(true);
        goldTween.TweenMethod(Callable.From<int>(ChangeLootText), 0, lootGold, 2f);
        goldTween.TweenMethod(Callable.From<int>(ChangeRewardText), 0, rewardGold, 2f);
        goldTween.TweenMethod(Callable.From<int>(ChangeEarnedText), 0, earnedGold, 2f);
        goldTween.TweenMethod(Callable.From<int>(ChangeTotalText), 0, safeGold, 2f);

    }
    private void ChangeLootText(int value)
    {
        lootLabel.Text = $"Loot: {value}";
    }
    private void ChangeRewardText(int value)
    {
        rewardLabel.Text = $"Reward: {value}";
    }
    private void ChangeEarnedText(int value)
    {
        earnedLabel.Text = $"Earned: {value}";
    }
    private void ChangeTotalText(int value)
    {
        totalLabel.Text = $"Total: {value}";
    }
    private void ContinueButtonPressed()
    {
        GetTree().Paused = false;
        EmitSignalContinue();
        QueueFree();
    }
}

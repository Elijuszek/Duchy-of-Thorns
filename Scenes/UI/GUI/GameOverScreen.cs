namespace DuchyOfThorns;

/// <summary>
/// Class for game over screen functionality
/// </summary>
public partial class GameOverScreen : CanvasLayer
{
    [Export] private Label title = null!;
    [Export] private Button loadGameButton = null!;
    public Player player { get; set; } = null!;

    public override void _Ready() => loadGameButton.Disabled = !SaveSystem.HasSave;

    public void SetTitle(bool win)
    {
        if (win)
        {
            title.Text = "Victory!";
            title.Modulate = Color.Color8(6, 125, 26);
        }
        else
        {
            title.Text = "Defeat!";
            title.Modulate = Color.Color8(158, 9, 22);
        }
    }
    private void RestartButtonPressed()
    {
        SceneChanger.Instance.ChangeScene(GetTree().CurrentScene.SceneFilePath, new WorldStart.CarryOver(player.Save()), transitionSpeed: 0.5f);
    }
    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame();
    private void MainMenuButtonPressed()
    {
        SceneChanger.Instance.ChangeScene(ScenePaths.TitleScreen);
    }
    private void QuitButtonPressed() => GetTree().Quit();
}

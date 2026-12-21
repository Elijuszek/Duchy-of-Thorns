namespace DuchyOfThorns;

/// <summary>
/// Class for pause screen functionality
/// </summary>
public partial class PauseScreen : CanvasLayer
{
    [Export] private PackedScene settingsScene = null!;
    [Export] private Button loadGameButton = null!;
    private SettingsScreen settingsScreen = null!;

    public override void _Ready()
    {
        GetTree().Paused = true;
        // The game is paused behind the menu, so frames only need drawing when the menu changes.
        OS.LowProcessorUsageMode = true;
        loadGameButton.Disabled = !SaveSystem.HasSave;

        settingsScreen = settingsScene.Instantiate<SettingsScreen>();
        settingsScreen.Visible = false;
        AddChild(settingsScreen);
    }
    public override void _ExitTree() => OS.LowProcessorUsageMode = false;

    private void ResumeButtonPressed()
    {
        GetTree().Paused = false;
        QueueFree();
    }
    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame();
    private void SettingsButtonPressed()
    {
        settingsScreen.Visible = true;
    }
    private void ExitToMainMenuButtonPressed()
    {
        SceneChanger.Instance.ChangeScene(ScenePaths.TitleScreen);
    }
}

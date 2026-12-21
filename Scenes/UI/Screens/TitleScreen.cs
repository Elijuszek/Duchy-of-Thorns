namespace DuchyOfThorns;

/// <summary>
/// Class for title screen functionality
/// </summary>
public partial class TitleScreen : Control
{
    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private AudioStreamPlayer click = null!;
    [Export] private PackedScene settingsScene = null!;
    [Export] private Button loadGameButton = null!;
    private SettingsScreen settingsScreen = null!;

    public override void _Ready()
    {
        settingsScreen = settingsScene.Instantiate<SettingsScreen>();
        settingsScreen.Visible = false;
        AddChild(settingsScreen);

        loadGameButton.Disabled = !SaveSystem.HasSave;
        RandomizeBackground();
        // A menu only needs a new frame when something on it changes.
        OS.LowProcessorUsageMode = true;
    }

    public override void _ExitTree() => OS.LowProcessorUsageMode = false;

    private void RandomizeBackground()
    {
        animationPlayer.Play("Background", customSpeed: 0.0f);
        animationPlayer.Seek(0d, false);
    }
    public void NewGameButtonPressed()
    {
        click.Play();
        SceneChanger.Instance.ChangeScene(ScenePaths.DefendWorld, new WorldStart.NewGame());
    }
    public void SavedGamesButtonPressed()
    {
        click.Play();
        SceneChanger.Instance.LoadSavedGame();
    }
    public void SettingsButtonPressed()
    {
        click.Play();

        settingsScreen.Visible = true;
    }
    public void QuitGameButtonPressed()
    {
        click.Play();
        GetTree().Quit();
    }
}

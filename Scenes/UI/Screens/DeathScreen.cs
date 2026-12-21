namespace DuchyOfThorns;

/// <summary>
/// Shown when the player dies: respawn, load the saved game or leave.
/// </summary>
public partial class DeathScreen : CanvasLayer
{
    [Signal] public delegate void RespawnPlayerEventHandler();
    [Export] private Button loadGameButton = null!;
    [Export] private AudioStreamPlayer click = null!;

    public override void _Ready() => loadGameButton.Disabled = !SaveSystem.HasSave;

    private void RespawnButtonPressed()
    {
        Hide();
        click.Finished += QueueFree;
        EmitSignalRespawnPlayer();
    }

    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame();
    private void MainMenuButtonPressed() =>
        SceneChanger.Instance.ChangeScene(ScenePaths.TitleScreen, transitionSpeed: SceneChanger.MenuTransitionSpeed);
}

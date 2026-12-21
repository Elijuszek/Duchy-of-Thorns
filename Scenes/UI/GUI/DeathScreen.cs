namespace DuchyOfThorns;

/// <summary>
/// Class for death screen functionality
/// </summary>
public partial class DeathScreen : CanvasLayer
{
    [Signal] public delegate void RespawnPlayerEventHandler();
    [Export] private Button loadGameButton = null!;

    public override void _Ready() => loadGameButton.Disabled = !SaveSystem.HasSave;

    private void RespawnButtonPressed()
    {
        EmitSignalRespawnPlayer();
        QueueFree();
    }
    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame();
    private void ExitToMainMenuButtonPressed()
    {
        SceneChanger.Instance.ChangeScene(ScenePaths.TitleScreen);
    }
}

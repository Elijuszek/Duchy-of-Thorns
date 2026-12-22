namespace DuchyOfThorns;

/// <summary>
/// Shown when the player dies: respawn after a wait, load the saved game or leave. The battle goes on behind it.
/// </summary>
public partial class DeathScreen : CanvasLayer
{
    [Signal] public delegate void RespawnPlayerEventHandler();
    [Export] private Button respawnButton = null!;
    [Export] private Timer waitTimer = null!;
    [Export] private Button loadGameButton = null!;
    [Export] private AudioStreamPlayer click = null!;

    /// <summary>Seconds until the player can respawn. Set before it enters the scene.</summary>
    public int Wait { get; set; }

    public override void _Ready()
    {
        loadGameButton.Disabled = !SaveSystem.HasSave;
        ShowWait();
    }

    /// <summary>Called by the timer, every second.</summary>
    private void SecondPassed()
    {
        Wait--;
        ShowWait();
    }

    private void ShowWait()
    {
        respawnButton.Disabled = Wait > 0;
        respawnButton.Text = Wait > 0 ? $"Respawn in {Wait}" : "Respawn";
        if (Wait <= 0)
        {
            waitTimer.Stop();
        }
    }

    private void RespawnButtonPressed()
    {
        Hide();
        click.Finished += QueueFree;
        EmitSignalRespawnPlayer();
    }

    private void LoadGameButtonPressed()
    {
        // Otherwise the battle could end, and save its result, while the older save loads. The new scene starts unpaused.
        if (SceneChanger.Instance.LoadSavedGame())
        {
            GetTree().Paused = true;
        }
    }
    private void MainMenuButtonPressed() =>
        SceneChanger.Instance.ChangeScene(ScenePaths.TitleScreen, transitionSpeed: SceneChanger.MenuTransitionSpeed);
}

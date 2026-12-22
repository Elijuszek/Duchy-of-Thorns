namespace DuchyOfThorns;

/// <summary>
/// Class for showing save game label
/// </summary>
public partial class SaveGameObject : StaticBody2D
{
    [Export] private Control saveGame = null!;
    [Export] private Label saveLabel = null!;

    private void Area2DBodyEntered(Player player) => saveGame.Show();
    private void Area2DBodyExited(Player player)
    {
        saveLabel.Hide();
        saveGame.Hide();
    }
    private void SaveGameButtonPressed()
    {
        if (GetTree().CurrentScene is World world)
        {
            world.Autosave();
            saveLabel.Show();
        }
    }
}

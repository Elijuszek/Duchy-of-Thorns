namespace DuchyOfThorns;

/// <summary>
/// Shortcuts for testing, added by <see cref="World"/> in debug builds only.
/// </summary>
public partial class DebugMenu : CanvasLayer
{
    private const int GoldStep = 1000;
    private const int ExperienceStep = 500;
    private const int BattleSize = 30;

    [Export] private Label performanceLabel = null!;
    [Export] private Label experienceLabel = null!;
    [Export] private SpinBox wave = null!;

    private DefendWorld? world;

    public override void _Ready()
    {
        world = GetParent() as DefendWorld;
        if (world is not null)
        {
            wave.MaxValue = world.WaveCount;
            wave.Value = world.CurrentWaveIndex + 1;
        }
    }

    /// <summary>Called by a timer, so showing the numbers doesn't cost frames itself.</summary>
    private void UpdatePerformance()
    {
        double fps = Performance.GetMonitor(Performance.Monitor.TimeFps);
        double physics = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000;
        double textures = Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1_000_000;
        performanceLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{fps:0} FPS   physics {physics:0.0} ms   textures {textures:0} MB");
    }

    private void JumpToWavePressed() => world?.JumpToWave((int)wave.Value - 1);

    private void AddGoldPressed() => world?.CurrentPlayer?.GetGold(GoldStep);

    /// <summary>Connected once for each class, with the damage type as extra argument.</summary>
    private void AddExperiencePressed(int type)
    {
        if (world?.CurrentPlayer is not Player player)
        {
            return;
        }
        player.Progress.AddExperience((DamageType)type, ExperienceStep);
        experienceLabel.Text = string.Join("   ", player.Progress.Experience.Select(entry => $"{entry.Key}: {entry.Value}"));
    }

    private void SpawnAlliesPressed() => world?.SpawnTestTroops(Team.PLAYER, 5);
    private void SpawnEnemiesPressed() => world?.SpawnTestTroops(Team.ENEMY, 5);

    /// <summary>The battle size the speed target is measured with.</summary>
    private void SpawnBattlePressed()
    {
        world?.SpawnTestTroops(Team.PLAYER, BattleSize / 2);
        world?.SpawnTestTroops(Team.ENEMY, BattleSize / 2);
    }

    private void ClearTroopsPressed() => world?.ClearTestTroops();
}

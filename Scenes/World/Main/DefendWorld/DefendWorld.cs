namespace DuchyOfThorns;

/// <summary>
/// Class of the map where player has to defend his bases from enemy attacks
/// </summary>
public partial class DefendWorld : World
{
    [Export] private AssaultWorldAI assaultWorldAI = null!;
    [Export] private DefendWorldAI defendWorldAI = null!;
    [Export] private CapturableBaseManager capturableBaseManager = null!;
    [Export] private PackedScene assaultOverScreen = null!;
    private int safeGold;
    public override void _Ready()
    {
        base._Ready();
        // TODO Signal is still emitted
        //capturableBaseManager.PlayerCapturedAllBases += HandlePlayerVictory;

        assaultWorldAI.PlayerVictory += HandlePlayerVictory;
        capturableBaseManager.PlayerLostAllBases += HandlePlayerDefeat;
        capturableBaseManager.SetTeam(Team.PLAYER);
        gui.NewWaveStarted += NewWave;
        gui.ToggleNewWaveButton(true);
    }
    private void HandlePlayerVictory(int reward)
    {
        defendWorldAI.ClearWorld();
        int loot = player?.Stats.Gold ?? 0;
        safeGold += loot + reward;
        ShowAssaultOver(true, loot, reward);
    }
    private void HandlePlayerDefeat()
    {
        defendWorldAI.ClearWorld();
        assaultWorldAI.ClearWorld();
        int loot = player?.Stats.Gold ?? 0;
        safeGold += loot;
        ShowAssaultOver(false, loot, 0);
    }
    private void ShowAssaultOver(bool victory, int loot, int reward)
    {
        AssaultOverScreen assaultOver = assaultOverScreen.Instantiate<AssaultOverScreen>();
        assaultOver.Continue += UpgradePhase;
        AddChild(assaultOver);
        assaultOver.Initialize(victory, loot, reward, safeGold);
    }
    private void UpgradePhase()
    {
        if (player is null)
        {
            // The player died during the wave: bring them back as they were when last created.
            foreach (DeathScreen screen in GetChildren().OfType<DeathScreen>())
            {
                screen.QueueFree();
            }
        }
        Player upgradingPlayer = player ?? CreatePlayer(playerAtStart);
        upgradingPlayer.Stats.Gold = 0;
        upgradingPlayer.GetGold(safeGold);
        capturableBaseManager.SetTeam(Team.PLAYER);
        SaveSystem.Save(this);
        gui.ToggleNewWaveButton(true);
    }
    private void NewWave()
    {
        if (player is null)
        {
            return;
        }
        safeGold = player.Stats.Gold;
        player.SetGold(0);

        assaultWorldAI.TargetBase = capturableBaseManager.GetNextCapturableBase(Team.ENEMY, BaseCaptureOrder.FIRST);
        assaultWorldAI.SpawnNextWave();
        defendWorldAI.SpawnAllGarrison();
    }
    public override WorldSave Save() => base.Save() with { Assault = assaultWorldAI.Save() };
    public override void Load(WorldSave save)
    {
        base.Load(save);
        if (save.Assault is not null)
        {
            assaultWorldAI.Load(save.Assault);
        }
    }
}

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
    [Export] private TroopsManager troopsManager = null!;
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
        int loot = CollectedGold;
        safeGold += loot + reward;
        ShowAssaultOver(true, loot, reward);
    }
    private void HandlePlayerDefeat()
    {
        if (!assaultWorldAI.WaveRunning)
        {
            // Only troops from the debug menu can take a base in peace.
            capturableBaseManager.SetTeam(Team.PLAYER);
            return;
        }
        defendWorldAI.ClearWorld();
        assaultWorldAI.ClearWorld();
        int loot = CollectedGold;
        safeGold += loot;
        ShowAssaultOver(false, loot, 0);
    }
    /// <summary>What the player picked up in this wave, also when they are dead as it ends.</summary>
    private int CollectedGold => player?.Gold ?? fallenPlayer?.Gold ?? 0;
    private void ShowAssaultOver(bool victory, int loot, int reward)
    {
        AssaultOverScreen assaultOver = assaultOverScreen.Instantiate<AssaultOverScreen>();
        assaultOver.Continue += UpgradePhase;
        AddChild(assaultOver);
        assaultOver.Initialize(victory, loot, reward, safeGold);
    }
    private void UpgradePhase()
    {
        if (player is { IsDying: true })
        {
            // The wave ended during the death animation.
            player.Die();
        }
        if (player is null)
        {
            // The player died during the wave: bring them back.
            foreach (DeathScreen screen in GetChildren().OfType<DeathScreen>())
            {
                screen.QueueFree();
            }
            RespawnPlayer();
        }
        player!.SetGold(0);
        player.GetGold(safeGold);
        capturableBaseManager.SetTeam(Team.PLAYER);
        SaveSystem.Save(this);
        gui.ToggleNewWaveButton(true);
    }
    /// <summary>Starts a wave straight away, ending the one that is running. For the debug menu.</summary>
    public void JumpToWave(int index)
    {
        if (player is null)
        {
            return;
        }
        if (assaultWorldAI.WaveRunning)
        {
            // Starting a wave puts the gold in the hand away, so give back what was put away before.
            player.SetGold(safeGold + player.Gold);
        }
        defendWorldAI.ClearWorld();
        assaultWorldAI.ClearWorld();
        assaultWorldAI.CurrentWaveIndex = index;
        gui.ToggleNewWaveButton(false);
        NewWave();
    }
    public int WaveCount => assaultWorldAI.WaveCount;
    public int CurrentWaveIndex => assaultWorldAI.CurrentWaveIndex;
    public Player? CurrentPlayer => player;

    /// <summary>Spawns troops of every kind of a team next to the player. For the debug menu.</summary>
    public void SpawnTestTroops(Team team, int count)
    {
        if (player is null)
        {
            return;
        }
        TroopInfo[] kinds = troopsManager.GetTroopsOf(team);
        Vector2 side = new(team == Team.PLAYER ? -120 : 120, 0);
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = side + new Vector2(Utilities.GetRandomFloat(-50, 50), Utilities.GetRandomFloat(-100, 100));
            troopsManager.HandleTroopSpawned(kinds[i % kinds.Length], player.Position + offset, player.Position);
        }
    }

    public void ClearTestTroops()
    {
        troopsManager.RemoveTeam(Team.PLAYER);
        troopsManager.RemoveTeam(Team.ENEMY);
    }

    private void NewWave()
    {
        if (player is null)
        {
            return;
        }
        safeGold = player.Gold;
        player.SetGold(0);

        assaultWorldAI.SpawnNextWave();
        defendWorldAI.SpawnAllGarrison();
    }
    protected override void AddMapModifiers(Player newPlayer) => defendWorldAI.ApplyModifiers(newPlayer);
    protected override WorldSave SaveWorld() => base.SaveWorld() with { Wave = assaultWorldAI.CurrentWaveIndex, Buildings = defendWorldAI.Save() };
    protected override void Load(SaveFile save)
    {
        // Before the player, whose stats depend on the buildings.
        assaultWorldAI.CurrentWaveIndex = Math.Clamp(save.World.Wave, 0, assaultWorldAI.WaveCount - 1);
        defendWorldAI.Load(save.World.Buildings);
        base.Load(save);
    }
}

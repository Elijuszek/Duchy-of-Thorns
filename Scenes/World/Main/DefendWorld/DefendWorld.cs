namespace DuchyOfThorns;

/// <summary>
/// Class of the map where player has to defend his bases from enemy attacks.
/// It goes round: peace, wave, result (<see cref="GamePhase"/>). The game can only be saved outside a wave.
/// </summary>
public partial class DefendWorld : World
{
    [Export] private AssaultWorldAI assaultWorldAI = null!;
    [Export] private DefendWorldAI defendWorldAI = null!;
    [Export] private CapturableBaseManager capturableBaseManager = null!;
    [Export] private PackedScene assaultOverScreen = null!;
    [Export] private TroopsManager troopsManager = null!;
    [Export] private VillagersManager villagersManager = null!;
    /// <summary>Seconds before the player can respawn: the first time in a wave, and how much longer each next time.</summary>
    [Export] private int respawnWait = 5;
    [Export] private int respawnWaitStep = 5;
    [Export] private int maxRespawnWait = 30;
    [Export] private TradersManager tradersManager = null!;
    [Export] private City city = null!;
    [Export] private PackedScene buildingScreenScene = null!;

    public GamePhase Phase { get; private set; } = GamePhase.PEACE;
    private int safeGold;
    private int deathsInWave;
    /// <summary>The trader the player can talk to now.</summary>
    private Trader? trader;
    /// <summary>What the player can build or upgrade now.</summary>
    private BuildSite? site;

    public override void _Ready()
    {
        base._Ready();
        city.Build();
        city.Changed += () =>
        {
            if (player is not null)
            {
                city.ApplyModifiers(player);
            }
            defendWorldAI.PrepareGarrison();
            Autosave();
        };
        city.PathsFound += () => city.Free(player);
        // TODO Signal is still emitted
        //capturableBaseManager.PlayerCapturedAllBases += HandlePlayerVictory;

        assaultWorldAI.PlayerVictory += HandlePlayerVictory;
        assaultWorldAI.AttackWarned += gui.WarnOfAttack;
        capturableBaseManager.PlayerLostAllBases += HandlePlayerDefeat;
        capturableBaseManager.SetTeam(Team.PLAYER);
        gui.NewWaveStarted += NewWave;
        gui.TalkPressed += () =>
        {
            if (trader is not null)
            {
                OpenShop(trader.Home);
            }
            else if (site is not null)
            {
                OpenBuilding(site);
            }
        };
        OfferNextWave();
    }

    public override void _PhysicsProcess(double delta)
    {
        bool canUse = Phase == GamePhase.PEACE && player is { IsDying: false, IsHighUp: false };
        Vector2 feet = canUse ? player!.GlobalPosition : Vector2.Zero;
        Trader? nearTrader = canUse ? tradersManager.FindNear(feet) : null;
        BuildSite? nearSite = canUse && nearTrader is null ? city.FindNear(feet) : null;
        if (nearTrader != trader || nearSite != site)
        {
            trader = nearTrader;
            site = nearSite;
            gui.Offer(trader is not null, site is not null);
        }
        (Trader? pointedTrader, BuildSite? pointedSite) = FindUnderMouse();
        tradersManager.ShowNames(trader, pointedTrader);
        city.ShowName(pointedSite ?? site, pointedSite is null ? feet : GetGlobalMousePosition());
    }

    /// <summary>What the mouse points at in peace. Nothing for a finger, which covers it.</summary>
    private (Trader? Trader, BuildSite? Site) FindUnderMouse()
    {
        if (Phase != GamePhase.PEACE || Controls.UsesTouch)
        {
            return default;
        }
        Vector2 mouse = GetGlobalMousePosition();
        Trader? pointedAt = tradersManager.FindAt(mouse);
        return (pointedAt, pointedAt is null ? city.FindAt(mouse) : null);
    }

    public override bool TryClick(bool doubleClick)
    {
        switch (FindUnderMouse())
        {
            case { Trader: Trader clicked }:
                if (doubleClick)
                {
                    OpenShop(clicked.Home);
                }
                return true;
            case { Site: BuildSite clicked }:
                if (doubleClick)
                {
                    OpenBuilding(clicked);
                }
                return true;
            default:
                return false;
        }
    }

    public void OpenBuilding(BuildSite place)
    {
        if (!CanOpenScreen || Phase != GamePhase.PEACE)
        {
            return;
        }
        BuildingScreen screen = buildingScreenScene.Instantiate<BuildingScreen>();
        AddChild(screen);
        screen.Built += () => gui.Notify(place.CurrentLevel!.Name, place == city.MainBuilding
            ? $"Your people live in a {BuildingText.NameOf(city.Stage)} now"
            : $"{place.Info.Name} level {place.Level}");
        screen.Initialize(player!, city, place);
    }

    public override int PrepareNext() => troopsManager.PrepareNext() + base.PrepareNext();

    /// <summary>During a wave the save from its start is kept.</summary>
    protected override bool CanSave => Phase != GamePhase.WAVE;

    protected override int TakeRespawnWait() => Phase == GamePhase.WAVE
        ? Math.Min(respawnWait + respawnWaitStep * deathsInWave++, maxRespawnWait)
        : 0;

    // Deferred: the last enemy dies in a physics callback, where the player can't be brought back.
    private void HandlePlayerVictory(int reward) => Callable.From(() => EndWave(true, reward)).CallDeferred();

    private void HandlePlayerDefeat()
    {
        if (!assaultWorldAI.WaveRunning)
        {
            // Only troops from the debug menu can take a base in peace.
            capturableBaseManager.SetTeam(Team.PLAYER);
            return;
        }
        assaultWorldAI.ClearWorld();
        Callable.From(() => EndWave(false, 0)).CallDeferred();
    }

    /// <summary>Settles and saves the result before showing it, so closing the game now loses nothing.</summary>
    private void EndWave(bool victory, int reward)
    {
        if (Phase != GamePhase.WAVE)
        {
            return;
        }
        Phase = GamePhase.RESULT;
        defendWorldAI.ClearWorld();
        capturableBaseManager.SetTeam(Team.PLAYER);
        gui.ClearWarnings();
        SetPeaceful(true);

        Player survivor = RevivePlayer();
        int loot = survivor.Gold;
        int income = city.Income;
        safeGold += loot + reward + income;
        survivor.SetGold(safeGold);
        lootManager.CollectItems(survivor);
        Autosave();

        AssaultOverScreen assaultOver = assaultOverScreen.Instantiate<AssaultOverScreen>();
        assaultOver.Continue += OfferNextWave;
        AddChild(assaultOver);
        assaultOver.Initialize(victory, loot, reward, income, safeGold);
    }

    private void OfferNextWave()
    {
        Phase = GamePhase.PEACE;
        defendWorldAI.PrepareGarrison();
        assaultWorldAI.PrepareNextWave();
        gui.OfferWave(assaultWorldAI.CurrentWaveIndex + 1);
    }

    private void SetPeaceful(bool peaceful)
    {
        city.SetPeaceful(peaceful);
        villagersManager.SetHiding(!peaceful);
        ambientMusic.SetPeaceful(peaceful);
    }

    private void NewWave()
    {
        if (Phase != GamePhase.PEACE || player is null or { IsDying: true })
        {
            return;
        }
        Autosave();
        Phase = GamePhase.WAVE;
        deathsInWave = 0;
        capturableBaseManager.SetTeam(Team.PLAYER);
        safeGold = player.Gold;
        player.SetGold(0);
        gui.HideWaveOffer();
        SetPeaceful(false);

        assaultWorldAI.SpawnNextWave();
        defendWorldAI.SpawnAllGarrison(assaultWorldAI.Roads);
    }

    /// <summary>Starts a wave straight away, ending the one that is running. For the debug menu.</summary>
    public void JumpToWave(int index)
    {
        if (Phase == GamePhase.RESULT || player is null or { IsDying: true })
        {
            return;
        }
        if (Phase == GamePhase.WAVE)
        {
            // Starting a wave puts the gold in the hand away, so give back what was put away before.
            player.SetGold(safeGold + player.Gold);
            Phase = GamePhase.PEACE;
        }
        defendWorldAI.ClearWorld();
        assaultWorldAI.ClearWorld();
        capturableBaseManager.SetTeam(Team.PLAYER);
        gui.ClearWarnings();
        assaultWorldAI.CurrentWaveIndex = index;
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

    protected override void AddMapModifiers(Player newPlayer) => city.ApplyModifiers(newPlayer);
    protected override WorldSave SaveWorld() => base.SaveWorld() with
    {
        Wave = assaultWorldAI.CurrentWaveIndex,
        Buildings = city.SaveLevels(),
        WallDamage = city.Walls.SaveDamage(),
    };
    protected override void Load(SaveFile save)
    {
        // Before the player, whose stats depend on the buildings.
        assaultWorldAI.CurrentWaveIndex = Math.Clamp(save.World.Wave, 0, assaultWorldAI.WaveCount - 1);
        city.Restore(save.World);
        base.Load(save);
    }
}

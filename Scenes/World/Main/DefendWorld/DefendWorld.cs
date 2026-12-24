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

    /// <summary>Two clicks on the same thing within this time are a double click, in milliseconds.</summary>
    private const ulong DoubleClickTime = 500;

    public GamePhase Phase { get; private set; } = GamePhase.PEACE;
    private int safeGold;
    private int deathsInWave;
    /// <summary>The trader the player can talk to now.</summary>
    private Trader? trader;
    /// <summary>What the player can build or upgrade now.</summary>
    private BuildSite? site;
    /// <summary>What the last click was on, and when.</summary>
    private Node? lastClicked;
    private ulong lastClickTime;
    /// <summary>After loading, until it is known that the player can walk to the city from where they are.</summary>
    private bool isPlaceUnsure;
    /// <summary>The paths in use when it was last asked; null until the first new ones are made.</summary>
    private uint? askedPaths;
    /// <summary>Asks again and again until there is an answer.</summary>
    private Tween? placeWatch;
    private const float SecondsBetweenChecks = 0.1f;
    /// <summary>The loading screen waits for the answer, but not longer than until this time, in milliseconds.</summary>
    private ulong? placeDeadline;
    private const ulong PlaceWait = 3000;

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
        city.Built += effectsManager.HandleBuilt;
        city.PathsFound += () =>
        {
            city.Free(player);
            askedPaths ??= city.PathsVersion;
        };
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
        BuildSite? pointedSite = PointAt(GetViewport().GetMousePosition());
        city.ShowName(pointedSite ?? site, pointedSite is null ? feet : GetGlobalMousePosition());
    }

    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationPaused || what == NotificationExitTree)
        {
            ShowHand(false);
        }
    }

    /// <summary>Shows the names of traders, and a hand when there is something to click. Returns the building there.</summary>
    private BuildSite? PointAt(Vector2 mouse)
    {
        (Trader? pointedTrader, BuildSite? pointedSite) = FindAt(mouse);
        tradersManager.ShowNames(trader, pointedTrader);
        ShowHand(pointedTrader is not null || pointedSite is not null);
        return pointedSite;
    }

    /// <summary>Not for touch: Godot tells everybody that the mouse moved when this changes, and that is what the last input would be.</summary>
    private static void ShowHand(bool shown)
    {
        if (!Controls.UsesTouch)
        {
            Input.SetDefaultCursorShape(shown ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
        }
    }

    /// <summary>What can be clicked at a place on the screen, in peace. Nothing for a finger, which covers it.</summary>
    private (Trader? Trader, BuildSite? Site) FindAt(Vector2 screenPosition)
    {
        if (Phase != GamePhase.PEACE || Controls.UsesTouch)
        {
            return default;
        }
        Vector2 position = GetCanvasTransform().AffineInverse() * screenPosition;
        Trader? found = tradersManager.FindAt(position);
        return (found, found is null ? city.FindAt(position) : null);
    }

    /// <summary>
    /// Opens what is clicked twice. Windows only says that it is a double click when the mouse stays within two pixels, and
    /// somebody who walks follows the building with the mouse. So this looks at what is clicked instead of where.
    /// </summary>
    public override bool TryClick(Vector2 position, bool doubleClick)
    {
        (Trader? clickedTrader, BuildSite? clickedSite) = FindAt(position);
        Node? clicked = (Node?)clickedTrader ?? clickedSite;
        ulong now = Time.GetTicksMsec();
        bool isSecond = clicked is not null && clicked == lastClicked && (doubleClick || now - lastClickTime <= DoubleClickTime);
        lastClicked = isSecond ? null : clicked;
        lastClickTime = now;
        if (isSecond && clickedTrader is not null)
        {
            OpenShop(clickedTrader.Home);
        }
        else if (isSecond)
        {
            OpenBuilding(clickedSite!);
        }
        return clicked is not null;
    }

    /// <summary>A wave has no time for the book, the traders or building.</summary>
    protected override bool CanOpenScreen => base.CanOpenScreen && Phase == GamePhase.PEACE;

    public void OpenBuilding(BuildSite place)
    {
        if (!CanOpenScreen)
        {
            return;
        }
        BuildingScreen screen = buildingScreenScene.Instantiate<BuildingScreen>();
        AddChild(screen);
        screen.Built += () => gui.Notify(place.DisplayName, place == city.MainBuilding
            ? $"Your people live in a {BuildingText.NameOf(city.Stage)} now"
            : $"Level {place.Level}");
        screen.Initialize(player!, city, place);
    }

    public override int PrepareNext()
    {
        CheckPlace();
        // Counted from here, as loading the city itself can take a phone seconds.
        placeDeadline ??= Time.GetTicksMsec() + PlaceWait;
        bool waits = isPlaceUnsure && Time.GetTicksMsec() < placeDeadline;
        return troopsManager.PrepareNext() + base.PrepareNext() + (waits ? 1 : 0);
    }

    /// <summary>
    /// Brings a player who can't walk to the city to the start, after loading. Older versions could save a game with the player
    /// locked up in the corner of the map. The paths are only used some time after they are made, and before that nobody can
    /// walk anywhere: so this waits until there are other ones, and they lead from the start to the city.
    /// </summary>
    private void CheckPlace()
    {
        if (!isPlaceUnsure)
        {
            return;
        }
        if (askedPaths is not uint asked || city.PathsVersion == asked)
        {
            return;
        }
        askedPaths = city.PathsVersion;
        if (!city.CanReachCentre(playerSpawn.GlobalPosition))
        {
            return;
        }
        isPlaceUnsure = false;
        placeWatch?.Kill();
        if (player is { IsHighUp: false } && !city.CanReachCentre(player.GlobalPosition))
        {
            player.GlobalPosition = playerSpawn.GlobalPosition;
            player.ResetPhysicsInterpolation();
        }
    }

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
        gui.AllowBook(peaceful);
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
        isPlaceUnsure = true;
        // It stands still behind the loading screen, and goes on after it when the paths come late.
        placeWatch = CreateTween().SetLoops();
        placeWatch.TweenCallback(Callable.From(CheckPlace)).SetDelay(SecondsBetweenChecks);
    }
}

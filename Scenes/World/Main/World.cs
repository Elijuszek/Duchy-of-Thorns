namespace DuchyOfThorns;

/// <summary>
/// Base class for all maps
/// </summary>
public partial class World : Node2D
{
    /// <summary>Turn on for the Debug button in the game. Release builds never have it.</summary>
    [Export] private bool debugMenu;

    /// <summary>Parent node of the map's TileMapLayer nodes.</summary>
    [Export] protected Node2D tileMap = null!;
    [Export] protected Marker2D playerSpawn = null!;
    [Export] protected Camera2D camera = null!;
    [Export] protected ProjectileManager projectileManager = null!;
    [Export] protected LootManager lootManager = null!;
    [Export] protected EffectsManager effectsManager = null!;
    [Export] protected AmbientMusic ambientMusic = null!;
    [Export] protected GUI gui = null!;
    /// <summary>Holds everyone, sorted from back to front.</summary>
    [Export] protected Node2D actors = null!;

    protected Player? player;
    /// <summary>The player who just died, with full health and back at the spawn point; used to respawn.</summary>
    protected PlayerSave? fallenPlayer;
    /// <summary>Seconds played in this game, over all sessions.</summary>
    private double playTime;
    /// <summary>False in a new game in which nothing has happened yet, so opening one doesn't replace an older save.</summary>
    private bool worthSaving;
    [Export] protected PackedScene playerScene = null!;
    [Export] protected PackedScene pauseMenuScene = null!;
    [Export] protected PackedScene deathScreenScene = null!;
    [Export] private PackedScene bookScene = null!;
    [Export] private PackedScene shopScene = null!;
    /// <summary>The least arrows a player with a bow has after respawning.</summary>
    [Export] private int respawnAmmo = 15;
    protected Globals globals = null!;

    public override void _Ready()
    {
        base._Ready();

        globals = Globals.Instance;

        globals.ProjectileFired += projectileManager.HandleProjectileFired;
        globals.CoinsDropped += lootManager.HandleCoinsSpawned;
        globals.BloodSpilled += effectsManager.HandleBloodSpilled;
        globals.DamageShown += effectsManager.HandleDamageShown;
        globals.SkillShown += effectsManager.HandleSkillShown;
        globals.ArrowStopped += effectsManager.HandleArrowStopped;
        globals.ItemDropped += lootManager.HandleItemDropped;

        switch (SceneChanger.Instance.TakeWorldStart())
        {
            case WorldStart.FromSave fromSave:
                Load(fromSave.Save);
                break;
            case WorldStart.CarryOver carryOver:
                CreatePlayer(carryOver.Player);
                break;
            case WorldStart.NewGame newGame:
                CreatePlayer(null, newGame.Class);
                break;
            default:
                CreatePlayer(null);
                break;
        }
        SetCameraLimits();
        PrepareDeathScreen();
        if (debugMenu && OS.IsDebugBuild())
        {
            // By path, so a release build never loads it.
            AddChild(ResourceLoader.Load<PackedScene>(ScenePaths.DebugMenu).Instantiate());
        }
    }

    /// <summary>Globals outlives this scene and would keep calling its freed managers.</summary>
    public override void _ExitTree()
    {
        globals.ProjectileFired -= projectileManager.HandleProjectileFired;
        globals.CoinsDropped -= lootManager.HandleCoinsSpawned;
        globals.BloodSpilled -= effectsManager.HandleBloodSpilled;
        globals.DamageShown -= effectsManager.HandleDamageShown;
        globals.SkillShown -= effectsManager.HandleSkillShown;
        globals.ArrowStopped -= effectsManager.HandleArrowStopped;
        globals.ItemDropped -= lootManager.HandleItemDropped;
    }

    public override void _Notification(int what)
    {
        if (!IsNodeReady())
        {
            return;
        }
        if (what == NotificationApplicationPaused || what == NotificationWMCloseRequest || what == NotificationWMGoBackRequest)
        {
            // The app can be stopped right after this.
            SaveProgress();
            SaveSystem.Flush();
            if (what == NotificationApplicationPaused)
            {
                // Deferred: no node can be added while the tree passes on a notification.
                CallDeferred(MethodName.PauseBattle);
            }
        }
        else if (what == NotificationApplicationFocusOut && !OS.HasFeature("mobile"))
        {
            SaveProgress();
        }
    }

    /// <summary>Opens the pause screen, so the battle waits until the player is back at the controls.</summary>
    private void PauseBattle()
    {
        if (player is { IsDying: false } && !GetTree().Paused && !SceneChanger.Instance.IsChanging)
        {
            Pause();
        }
    }

    /// <summary>Saves when leaving the game, unless it is a new one in which nothing has happened yet.</summary>
    public void SaveProgress()
    {
        if (worthSaving)
        {
            Autosave();
        }
    }

    /// <summary>
    /// Saves without holding up the game. Call it after anything the player would hate to lose, such as buying,
    /// building or spending points. It does nothing while <see cref="CanSave"/> is false.
    /// </summary>
    public void Autosave()
    {
        if (CanSave)
        {
            worthSaving = true;
            SaveSystem.Save(Save());
        }
    }

    protected virtual bool CanSave => true;

    // Doesn't run while the game is paused.
    public override void _Process(double delta)
    {
        playTime += delta;
        PrepareNext();
    }

    /// <summary>
    /// Makes something that would otherwise appear late, or hold up the game at the moment it is needed. Only a little at a
    /// time: in every frame of the game, and behind the loading screen, which stays until nothing is left.
    /// Returns how much is left.
    /// </summary>
    public virtual int PrepareNext() => CharacterRenderer.Current?.PrepareNext() ?? 0;

    /// <summary>Puts the camera in its place and draws everybody, for the first picture of the map. The game is still paused then.</summary>
    public void PrepareFirstPicture()
    {
        // The first line tells the camera where to go, the second puts it there, and the rest shows that.
        camera.ResetPhysicsInterpolation();
        camera.ResetSmoothing();
        camera.ResetPhysicsInterpolation();
        camera.ForceUpdateScroll();
        CharacterRenderer.Current?.Draw(0);
    }

    /// <summary>
    /// Adds the player at the spawn point and connects it to the camera, GUI and events.
    /// <paramref name="state"/> restores a saved or carried-over player; null makes a new one,
    /// of the class <paramref name="startingClass"/>.
    /// </summary>
    protected Player CreatePlayer(PlayerSave? state, DamageType startingClass = DamageType.PHYSICAL)
    {
        Player newPlayer = playerScene.Instantiate<Player>();
        newPlayer.Position = playerSpawn.Position;
        actors.AddChild(newPlayer);
        AddMapModifiers(newPlayer);
        if (state is null)
        {
            newPlayer.StartNew(startingClass);
        }
        else
        {
            newPlayer.Load(state);
        }
        newPlayer.SetCameraTransform(camera.GetPath());
        newPlayer.Died += ShowDeathScreen;
        // Points and gold that were spent are saved at once.
        newPlayer.SkillBook.Changed += Autosave;
        newPlayer.Inventory.Changed += Autosave;
        gui.SetPlayer(newPlayer);
        player = newPlayer;
        return newPlayer;
    }

    /// <summary>Lets a map change the stats of a new player, before its saved health is set.</summary>
    protected virtual void AddMapModifiers(Player newPlayer) { }

    public void ShowDeathScreen()
    {
        fallenPlayer = Recover(player!);
        player = null;
        gui.SetPlayer(null);
        DeathScreen deathScreen = deathScreenScene.Instantiate<DeathScreen>();
        deathScreen.Wait = TakeRespawnWait();
        deathScreen.RespawnPlayer += RespawnPlayer;
        AddChild(deathScreen);
    }

    /// <summary>
    /// Makes the death screen once behind the loading screen. The first time takes a tenth of a second on a phone, and
    /// would be in the middle of a battle.
    /// </summary>
    private void PrepareDeathScreen()
    {
        if (!SceneChanger.Instance.IsChanging)
        {
            return;
        }
        DeathScreen screen = deathScreenScene.Instantiate<DeathScreen>();
        AddChild(screen);
        RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(screen.QueueFree), (uint)ConnectFlags.OneShot);
    }

    /// <summary>The player as they come back after dying: healthy, at the spawn point.</summary>
    private PlayerSave Recover(Player fallen)
    {
        // Arrows are kept. A few are given to who ran out, or a ranger could do nothing until the wave ends.
        if (fallen.WeaponsManager.HasBow)
        {
            fallen.Quiver.FillTo(respawnAmmo);
        }
        return fallen.Save() with
        {
            // Limited to the maximum when it is loaded.
            Health = float.MaxValue,
            Mana = null,
            PosX = playerSpawn.Position.X,
            PosY = playerSpawn.Position.Y,
        };
    }

    /// <summary>Seconds before the player who just died can respawn. Called once for each death.</summary>
    protected virtual int TakeRespawnWait() => 0;

    protected void RespawnPlayer() => CreatePlayer(fallenPlayer);

    /// <summary>Brings the player back at once when they are dead or dying.</summary>
    protected Player RevivePlayer()
    {
        if (player is { IsDying: true })
        {
            player.Die();
        }
        if (player is null)
        {
            foreach (DeathScreen screen in GetChildren().OfType<DeathScreen>())
            {
                screen.QueueFree();
            }
            RespawnPlayer();
        }
        return player!;
    }

    /// <summary>A click of the mouse on the map. True when it was on something, so the player doesn't attack.</summary>
    /// <param name="position">On the screen.</param>
    /// <param name="doubleClick">What the system says. It doesn't count two clicks when the mouse moved in between.</param>
    public virtual bool TryClick(Vector2 position, bool doubleClick) => false;

    public void Pause()
    {
        PauseScreen pauseScreen = pauseMenuScene.Instantiate<PauseScreen>();
        AddChild(pauseScreen);
    }

    /// <summary>True when the player is there and no other screen is open. Not asked for the pause screen, which can always be opened.</summary>
    protected virtual bool CanOpenScreen => player is { IsDying: false } && !GetTree().Paused;

    public void OpenInventory() => OpenBook(BookPageType.INVENTORY);

    public void OpenSkillTree() => OpenBook(BookPageType.SKILLS);

    public void OpenBook(BookPageType page)
    {
        if (!CanOpenScreen)
        {
            return;
        }
        BookScreen screen = bookScene.Instantiate<BookScreen>();
        AddChild(screen);
        screen.Initialize(player!, page);
    }

    /// <param name="building">Where the trader lives.</param>
    public void OpenShop(BuildSite building)
    {
        if (!CanOpenScreen)
        {
            return;
        }
        ShopScreen screen = shopScene.Instantiate<ShopScreen>();
        AddChild(screen);
        screen.Initialize(player!, building);
    }

    protected void SetCameraLimits()
    {
        TileMapLayer[] layers = tileMap.GetChildren().OfType<TileMapLayer>().ToArray();
        Rect2I mapLimits = layers.Select(layer => layer.GetUsedRect())
            .Where(rect => rect.HasArea())
            .Aggregate(new Rect2I(), (total, rect) => total.HasArea() ? total.Merge(rect) : rect);
        Vector2 mapCellSize = layers[0].TileSet.TileSize;
        camera.LimitLeft = (int)(mapLimits.Position.X * mapCellSize.X);
        camera.LimitRight = (int)(mapLimits.End.X * mapCellSize.X);
        camera.LimitTop = (int)(mapLimits.Position.Y * mapCellSize.Y);
        camera.LimitBottom = (int)(mapLimits.End.Y * mapCellSize.Y);
    }

    public SaveFile Save() => new(
        SaveFile.CurrentVersion,
        DateTimeOffset.UtcNow,
        playTime,
        SaveWorld(),
        player switch
        {
            null => fallenPlayer!,
            { IsDying: true } => Recover(player),
            _ => player.Save(),
        });

    protected virtual WorldSave SaveWorld() => new(
        ResourceUid.IdToText(ResourceLoader.GetResourceUid(SceneFilePath)),
        Wave: 0,
        Buildings: []);

    protected virtual void Load(SaveFile save)
    {
        playTime = save.PlayTime;
        worthSaving = true;
        CreatePlayer(save.Player);
    }
}

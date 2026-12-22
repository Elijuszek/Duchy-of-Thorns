namespace DuchyOfThorns;

/// <summary>
/// Base class for all maps
/// </summary>
public partial class World : Node2D
{
    /// <summary>Parent node of the map's TileMapLayer nodes.</summary>
    [Export] protected Node2D tileMap = null!;
    [Export] protected Marker2D playerSpawn = null!;
    [Export] protected Camera2D camera = null!;
    [Export] protected ProjectileManager projectileManager = null!;
    [Export] protected LootManager lootManager = null!;
    [Export] protected EffectsManager effectsManager = null!;
    [Export] protected AudioStreamPlayer backgroundMusic = null!;
    [Export] protected GUI gui = null!;
    /// <summary>Holds everyone, sorted from back to front.</summary>
    [Export] protected Node2D actors = null!;

    protected Player? player;
    /// <summary>The player who just died, with full health and back at the spawn point; used to respawn.</summary>
    protected PlayerSave? fallenPlayer;
    /// <summary>Seconds played in this game, over all sessions.</summary>
    private double playTime;
    [Export] protected PackedScene playerScene = null!;
    [Export] protected PackedScene pauseMenuScene = null!;
    [Export] protected PackedScene deathScreenScene = null!;
    protected Globals globals = null!;

    public override void _Ready()
    {
        base._Ready();

        globals = Globals.Instance;

        globals.ProjectileFired += projectileManager.HandleProjectileFired;
        globals.CoinsDropped += lootManager.HandleCoinsSpawned;
        globals.BloodSpilled += effectsManager.HandleBloodSpilled;
        globals.DamageShown += effectsManager.HandleDamageShown;
        globals.HealingPotion += HealPlayer;

        switch (SceneChanger.Instance.TakeWorldStart())
        {
            case WorldStart.FromSave fromSave:
                Load(fromSave.Save);
                break;
            case WorldStart.CarryOver carryOver:
                CreatePlayer(carryOver.Player);
                break;
            default:
                CreatePlayer(null);
                break;
        }
        SetCameraLimits();
        //backgroundMusic.Play();
        if (OS.IsDebugBuild())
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
        globals.HealingPotion -= HealPlayer;
    }

    private void HealPlayer(float health) => player?.Heal(health);

    // Doesn't run while the game is paused.
    public override void _Process(double delta) => playTime += delta;

    /// <summary>
    /// Adds the player at the spawn point and connects it to the camera, GUI and events.
    /// <paramref name="state"/> restores a saved or carried-over player; null makes a new one.
    /// </summary>
    protected Player CreatePlayer(PlayerSave? state)
    {
        Player newPlayer = playerScene.Instantiate<Player>();
        newPlayer.Position = playerSpawn.Position;
        actors.AddChild(newPlayer);
        AddMapModifiers(newPlayer);
        if (state is null)
        {
            newPlayer.StartNew();
        }
        else
        {
            newPlayer.Load(state);
        }
        newPlayer.SetCameraTransform(camera.GetPath());
        newPlayer.Died += ShowDeathScreen;
        gui.SetPlayer(newPlayer);
        player = newPlayer;
        return newPlayer;
    }

    /// <summary>Lets a map change the stats of a new player, before its saved health is set.</summary>
    protected virtual void AddMapModifiers(Player newPlayer) { }

    public void ShowDeathScreen()
    {
        PlayerSave fallen = player!.Save();
        fallenPlayer = fallen with
        {
            // Limited to the maximum when it is loaded.
            Health = float.MaxValue,
            PosX = playerSpawn.Position.X,
            PosY = playerSpawn.Position.Y,
            // Weapons come back with their starting ammo; there is no other way to get more yet.
            Equipment = [.. fallen.Equipment.Select(item => item with { Ammo = null })],
        };
        player = null;
        gui.SetPlayer(null);
        DeathScreen deathScreen = deathScreenScene.Instantiate<DeathScreen>();
        deathScreen.RespawnPlayer += RespawnPlayer;
        AddChild(deathScreen);
    }

    protected void RespawnPlayer() => CreatePlayer(fallenPlayer);

    public void Pause()
    {
        PauseScreen pauseScreen = pauseMenuScene.Instantiate<PauseScreen>();
        AddChild(pauseScreen);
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
        (player ?? throw new InvalidOperationException("Can't save while the player is dead.")).Save());

    protected virtual WorldSave SaveWorld() => new(
        ResourceUid.IdToText(ResourceLoader.GetResourceUid(SceneFilePath)),
        Wave: 0,
        Buildings: []);

    protected virtual void Load(SaveFile save)
    {
        playTime = save.PlayTime;
        CreatePlayer(save.Player);
    }
}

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

    protected Player? player;
    /// <summary>The player as they were when last created (new, respawned or loaded); restored after a lost wave.</summary>
    protected PlayerSave? playerAtStart;
    [Export] protected PackedScene playerScene = null!;
    [Export] protected PackedScene pauseMenuScene = null!;
    [Export] protected PackedScene deathScreenScene = null!;
    protected Globals globals = null!;

    public override void _Ready()
    {
        base._Ready();

        globals = Globals.Instance;

        // Method groups (not lambdas) so Godot drops these connections when the
        // scene is freed; Globals is an autoload and outlives it.
        globals.ProjectileFired += projectileManager.HandleProjectileFired;
        globals.CoinsDropped += lootManager.HandleCoinsSpawned;
        globals.BloodSpilled += effectsManager.HandleBloodSpilled;
        globals.DamageShown += effectsManager.HandleDamageShown;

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
    }

    /// <summary>
    /// Adds the player at the spawn point and connects it to the camera, GUI and events.
    /// <paramref name="state"/> restores a saved or carried-over player; null makes a new one.
    /// </summary>
    protected Player CreatePlayer(PlayerSave? state)
    {
        Player newPlayer = playerScene.Instantiate<Player>();
        newPlayer.Position = playerSpawn.Position;
        newPlayer.SetControls(gui.MovementJoystick, gui.AttackJoystick);
        AddChild(newPlayer);
        if (state is null)
        {
            // Player.tscn's Stats resource is shared by every instance, so a respawned player starts with the dead one's.
            newPlayer.Stats.Health = 100;
        }
        else
        {
            newPlayer.Load(state);
        }
        newPlayer.SetCameraTransform(camera.GetPath());
        newPlayer.Died += ShowDeathScreen;
        globals.HealingPotion += newPlayer.Heal;
        gui.SetPlayer(newPlayer);
        playerAtStart = newPlayer.Save();
        player = newPlayer;
        return newPlayer;
    }

    public void ShowDeathScreen()
    {
        player = null;
        gui.SetPlayer(null);
        DeathScreen deathScreen = deathScreenScene.Instantiate<DeathScreen>();
        deathScreen.RespawnPlayer += RespawnPlayer;
        AddChild(deathScreen);
    }

    private void RespawnPlayer() => CreatePlayer(null);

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

    // ParentPath is always /root now that scenes change through SceneChanger; it stays in the
    // record so existing saves keep loading.
    public virtual WorldSave Save() => new(
        SceneFilePath,
        GetParent().GetPath().ToString(),
        Position.X,
        Position.Y,
        (player ?? throw new InvalidOperationException("Can't save while the player is dead.")).Save(),
        Assault: null);

    public virtual void Load(WorldSave save)
    {
        Position = new Vector2(save.PosX, save.PosY);
        CreatePlayer(save.Player);
    }
}

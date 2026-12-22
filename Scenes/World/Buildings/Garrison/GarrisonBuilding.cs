using Godot.Collections;
namespace DuchyOfThorns;

/// <summary>
/// A building that keeps troops in the field during a wave, replacing the ones that die.
/// </summary>
public partial class GarrisonBuilding : EnterableBuilding
{
    [Export] public BuildingInfo Info { get; private set; } = null!;
    /// <summary>Where on the map its troops stand guard.</summary>
    [Export] private Vector2 guardPosition;
    [Export] protected Array<Marker2D> spawnPoints = null!;
    [Export] private TroopsManager troopsManager = null!;

    private int level = 1;
    /// <summary>The upgrade level, from 1.</summary>
    public int Level
    {
        get => level;
        set => level = Math.Clamp(value, 1, Info.Levels.Length);
    }
    public BuildingLevel CurrentLevel => Info.Levels[Level - 1];

    private bool CanSpawn = true;

    public void SpawnGarrison()
    {
        CanSpawn = true;
        foreach (UnitInfo unit in CurrentLevel.Garrison)
        {
            for (int i = 0; i < unit.Count; i++)
            {
                SpawnUnit(unit.Troop);
            }
        }
    }

    private void SpawnUnit(TroopInfo troop)
    {
        Troop spawnedTroop = troopsManager.HandleTroopSpawned(troop, spawnPoints[Utilities.GetRandomInt(0, spawnPoints.Count)].GlobalPosition, guardPosition);

        RemovedFromSceneEventHandler? handler = null;
        handler = (source) =>
        {
            source.RemovedFromScene -= handler;
            HandleTroopRemoved(troop);
        };
        spawnedTroop.RemovedFromScene += handler;
    }

    private void HandleTroopRemoved(TroopInfo troop)
    {
        if (CanSpawn)
        {
            SpawnUnit(troop);
        }
    }

    public void Clear()
    {
        CanSpawn = false;
        troopsManager.RemoveTeam(Team.PLAYER);
    }
}

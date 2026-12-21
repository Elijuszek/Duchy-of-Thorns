using Godot.Collections;
namespace DuchyOfThorns;

public partial class GarrisonBuilding : EnterableBuilding
{
    [Export] protected GarrisonInfo GarrisonInfo { get; set; } = null!;
    [Export] protected Array<Marker2D> spawnPoints = null!;
    [Export] private TroopsManager troopsManager = null!;

    private bool CanSpawn = true;

    public void SpawnGarrison()
    {
        CanSpawn = true;
        for (int i = 0; i < GarrisonInfo.UnitQueue.Count; i++)
        {
            for (int j = 0; j < GarrisonInfo.UnitQueue[i].TroopsLeft; j++)
            {
                SpawnUnit(GarrisonInfo.UnitQueue[i], GarrisonInfo.UnitOrigins[i]);
            }
        }
    }

    private void SpawnUnit(UnitInfo unit, Vector2 origin)
    {
        Troop spawnedTroop = troopsManager.HandleTroopSpawned(unit.Type, unit.Stats, spawnPoints[Utilities.GetRandomInt(0, spawnPoints.Count)].GlobalPosition, origin);

        RemovedFromSceneEventHandler? handler = null;
        handler = (source) =>
        {
            source.RemovedFromScene -= handler;
            HandleTroopRemoved(unit, origin);
        };
        spawnedTroop.RemovedFromScene += handler;
    }

    private void HandleTroopRemoved(UnitInfo unit, Vector2 origin)
    {
        if (CanSpawn)
        {
            SpawnUnit(unit, origin);
        }
    }

    public void Clear()
    {
        CanSpawn = false;
        foreach (Troop troop in troopsManager.GetChildren().OfType<Troop>().Where(t => t.Team == Team.PLAYER))
        {
            if (troop.CurrentState != TroopState.NONE)
            {
                troop.RemoveFromScene();
            }
        }
    }
}

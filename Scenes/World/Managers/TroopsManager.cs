using System.Collections.Generic;

namespace DuchyOfThorns;

public partial class TroopsManager : Node2D
{
    [Export] private int startingCount = 1;
    [Export] private PackedScene allyFootmanScene = null!;
    [Export] private PackedScene allyArcherScene = null!;
    [Export] private PackedScene enemyFootmanScene = null!;
    [Export] private PackedScene enemyArcherScene = null!;
    [Export] private PackedScene enemyMageScene = null!;

    private Dictionary<TroopType, ObjectPool<Troop>> troopPool = null!;
    public override void _Ready()
    {
        base._Ready();
        troopPool = new Dictionary<TroopType, ObjectPool<Troop>>()
        {
            { TroopType.ALLY_FOOTMAN,  new ObjectPool<Troop>(this,
                           allyFootmanScene, startingCount)},
            { TroopType.ALLY_ARCHER,  new ObjectPool<Troop>(this,
                           allyArcherScene, startingCount)},

            { TroopType.ENEMY_FOOTMAN,  new ObjectPool<Troop>(this,
                           enemyFootmanScene, startingCount)},
            { TroopType.ENEMY_ARCHER,  new ObjectPool<Troop>(this,
                           enemyArcherScene, startingCount)},
                        { TroopType.ENEMY_MAGE,  new ObjectPool<Troop>(this,
                           enemyMageScene, startingCount)}
        };
    }
    public Troop HandleTroopSpawned(TroopType type, Stats stats, Vector2 spawnPosition, Vector2 origin)
    {
        Troop troop = troopPool[type].Take();
        troop.Spawn((Stats)stats.Duplicate(), spawnPosition, origin);
        return troop;
    }
}

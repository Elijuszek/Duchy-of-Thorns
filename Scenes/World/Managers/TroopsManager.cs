using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Spawns troops, with one pool for each kind.
/// </summary>
public partial class TroopsManager : Node2D
{
    [Export] private int startingCount = 1;
    /// <summary>Troops made while the map loads. Other kinds are made when they first spawn, which can cause a short stutter.</summary>
    [Export] public TroopInfo[] Troops { get; private set; } = [];

    private readonly Dictionary<TroopInfo, ObjectPool<Troop>> pools = [];

    public override void _Ready()
    {
        foreach (TroopInfo troop in Troops)
        {
            GetPool(troop);
        }
        // Their outfits are made while the map loads too, instead of when they first appear.
        foreach (Troop troop in GetChildren().OfType<Troop>())
        {
            troop.PrepareLook();
        }
    }

    public Troop HandleTroopSpawned(TroopInfo info, Vector2 spawnPosition, Vector2 origin)
    {
        Troop troop = GetPool(info).Take();
        troop.Spawn(info, spawnPosition, origin);
        return troop;
    }

    /// <summary>The kinds of troops that fight for a team.</summary>
    public TroopInfo[] GetTroopsOf(Team team) =>
        [.. Troops.Where(troop => troop.Team == team)];

    /// <summary>Removes every troop of a team without loot. Those already dead finish falling.</summary>
    public void RemoveTeam(Team team)
    {
        foreach (Troop troop in GetChildren().OfType<Troop>())
        {
            if (troop.Team == team && troop.CurrentState is not (TroopState.NONE or TroopState.DYING))
            {
                troop.RemoveFromScene();
            }
        }
    }

    private ObjectPool<Troop> GetPool(TroopInfo info)
    {
        if (!pools.TryGetValue(info, out ObjectPool<Troop>? pool))
        {
            pool = new ObjectPool<Troop>(this, info.Scene, startingCount, troop => troop.Dress(info.Look));
            pools.Add(info, pool);
        }
        return pool;
    }
}

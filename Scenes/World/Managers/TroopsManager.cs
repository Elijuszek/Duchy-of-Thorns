using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Spawns troops, with one pool for each kind.
/// </summary>
public partial class TroopsManager : Node2D
{
    [Export] private int startingCount = 1;
    /// <summary>The kinds of which there are always some.</summary>
    [Export] public TroopInfo[] Troops { get; private set; } = [];

    private readonly Dictionary<TroopInfo, ObjectPool<Troop>> pools = [];
    /// <summary>What everyone of a kind wears instead of their own clothes.</summary>
    private readonly Dictionary<TroopInfo, TroopGear?> worn = [];
    /// <summary>How many of a kind will soon be in the map at once, as long as some of them still have to be made.</summary>
    private readonly Dictionary<TroopInfo, int> expected = [];

    public override void _Ready()
    {
        foreach (TroopInfo troop in Troops)
        {
            GetPool(troop);
        }
    }

    public Troop HandleTroopSpawned(TroopInfo info, Vector2 spawnPosition, Vector2 origin)
    {
        Troop troop = GetPool(info).Take();
        troop.Spawn(spawnPosition, origin);
        return troop;
    }

    /// <summary>Gives everyone of a kind something else to wear, also those who are made later. Null is what they wear of their own.</summary>
    public void Equip(TroopInfo troop, TroopGear? gear)
    {
        if (worn.GetValueOrDefault(troop) == gear)
        {
            return;
        }
        worn[troop] = gear;
        foreach (Troop one in GetChildren().OfType<Troop>().Where(one => one.Kind == troop))
        {
            one.Dress(troop, gear);
        }
    }

    /// <summary>
    /// Says which units will be needed. <see cref="PrepareNext"/> then makes them one by one, so their arrival isn't a stutter.
    /// </summary>
    /// <param name="most">How many of one kind are on the map at once.</param>
    public void Expect(IEnumerable<UnitInfo> units, int most = int.MaxValue)
    {
        foreach (IGrouping<TroopInfo, int> kind in units.GroupBy(unit => unit.Troop, unit => unit.Count))
        {
            GetPool(kind.Key);
            expected[kind.Key] = Math.Max(expected.GetValueOrDefault(kind.Key), Math.Min(kind.Sum(), most));
        }
    }

    /// <summary>Makes a troop that is still missing. Returns how many are left.</summary>
    public int PrepareNext()
    {
        bool isMade = false;
        int left = 0;
        foreach ((TroopInfo kind, int count) in expected)
        {
            ObjectPool<Troop> pool = pools[kind];
            if (!isMade && pool.MissingFor(count) > 0)
            {
                pool.Make();
                isMade = true;
            }
            left += pool.MissingFor(count);
        }
        if (left == 0)
        {
            expected.Clear();
        }
        return left;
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
            pool = new ObjectPool<Troop>(this, info.Scene, startingCount, troop => troop.Dress(info, worn.GetValueOrDefault(info)));
            pools.Add(info, pool);
        }
        return pool;
    }
}

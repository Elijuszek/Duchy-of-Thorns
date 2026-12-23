using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// WorldAI which is dedicated for defend maps, acts as a wave manager
/// </summary>
public partial class AssaultWorldAI : Node2D
{
	[Signal] public delegate void PlayerVictoryEventHandler(int reward);
	/// <summary>A group arrives at an entrance in some seconds.</summary>
	[Signal] public delegate void AttackWarnedEventHandler(int road, Vector2 entrance, float seconds);

	/// <summary>When this few enemies are left, and no more come, the allies go after them.</summary>
	private const int LastEnemies = 3;

    // Export is used only for testing purposes
    [Export] public int CurrentWaveIndex { get; set; }
    [Export] protected CapturableBaseManager capturableBaseManager = null!;
    [Export] private WaveInfo[] waves = [];
    [Export] private AudioStreamPlayer warHorn = null!;
	[Export] private TroopsManager troopsManager = null!;
    [Export] private AudioStreamOggVorbis[] hornSounds = null!;
    [Export] private DayNightCycle dayNightCycle = null!;
    /// <summary>Where enemies enter the map: the far end of each road.</summary>
    [Export] private Marker2D[] entrances = [];
    /// <summary>How far from an entrance they can appear.</summary>
    [Export] private float entranceRadius = 50;
    /// <summary>How long before a group arrives the player is warned.</summary>
    [Export] private float warningSeconds = 5;
    /// <summary>How long the last enemies get to reach the tent before the allies go after them.</summary>
    [Export] private float huntAfterSeconds = 30;

	public int WaveCount => waves.Length;
	public bool WaveRunning { get; private set; }
	/// <summary>The roads this wave uses, in the order of the entrances.</summary>
	public IReadOnlyList<int> Roads => roads;

	/// <summary>Enemies that have arrived but don't fit on the map yet, with the road they come from.</summary>
	private readonly Queue<(TroopInfo Troop, int Road)> reserves = new();
	/// <summary>The roads this wave uses, as indexes in <see cref="entrances"/>.</summary>
	private int[] roads = [];
	private WaveInfo wave = null!;
	/// <summary>When each group arrives, on the <see cref="clock"/>.</summary>
	private double[] arrivals = [];
	/// <summary>Seconds into the wave. It skips ahead when there is nobody left to fight.</summary>
	private double clock;
	private int groupsWarned;
	private int groupsArrived;
	private double lastSpawn;
	private int troopsInScene;

	public override void _Ready() => SetPhysicsProcess(false);
	public override void _ExitTree() => Battlefield.HuntingTeam = null;

	/// <summary>Has the enemies made in peace, before their wave starts.</summary>
	public void PrepareNextWave() => troopsManager.Expect(waves[CurrentWaveIndex].Groups.SelectMany(group => group.Units), waves[CurrentWaveIndex].MaxUnits);

	public void SpawnNextWave()
	{
        wave = waves[CurrentWaveIndex];
        reserves.Clear();
        troopsInScene = 0;
        clock = 0;
        lastSpawn = 0;
        groupsWarned = 0;
        groupsArrived = 0;
        roads = [.. Enumerable.Range(0, entrances.Length)];
        Random.Shared.Shuffle(roads);
        roads = roads[..Math.Clamp(wave.AttackDirections, 1, entrances.Length)];
        arrivals = new double[wave.Groups.Length];
        double arrival = warningSeconds;
        for (int i = 0; i < arrivals.Length; i++)
        {
            arrival += wave.Groups[i].Delay;
            arrivals[i] = arrival;
        }
        dayNightCycle.Time = wave.DayTime;
        WaveRunning = true;
        SetPhysicsProcess(true);
    }

	public override void _PhysicsProcess(double delta)
	{
		clock += delta;
		if (troopsInScene == 0 && groupsWarned == groupsArrived && groupsWarned < arrivals.Length)
		{
			clock = Math.Max(clock, arrivals[groupsWarned] - warningSeconds);
		}
		while (groupsWarned < arrivals.Length && clock >= arrivals[groupsWarned] - warningSeconds)
		{
			Warn(RoadOf(groupsWarned++));
		}
		while (groupsArrived < arrivals.Length && clock >= arrivals[groupsArrived])
		{
			Arrive(groupsArrived++);
		}
		bool lastOnes = groupsArrived == arrivals.Length && reserves.Count == 0 && troopsInScene <= LastEnemies;
		Battlefield.HuntingTeam = lastOnes && clock - lastSpawn > huntAfterSeconds ? Team.PLAYER : null;
	}

	private int RoadOf(int group) => roads[group % roads.Length];

	private void Warn(int road)
	{
		EmitSignalAttackWarned(road, entrances[road].GlobalPosition, warningSeconds);
		if (!warHorn.Playing)
		{
			warHorn.Stream = hornSounds[Random.Shared.Next(hornSounds.Length)];
			warHorn.Play();
		}
	}

	private void Arrive(int group)
	{
		foreach (UnitInfo unit in wave.Groups[group].Units)
		{
			for (int i = 0; i < unit.Count; i++)
			{
				reserves.Enqueue((unit.Troop, RoadOf(group)));
			}
		}
		SpawnReserves();
	}

	private void SpawnReserves()
	{
		while (troopsInScene < wave.MaxUnits && reserves.TryDequeue(out (TroopInfo Troop, int Road) next))
		{
			SpawnUnit(next.Troop, entrances[next.Road].GlobalPosition);
		}
	}

	private void SpawnUnit(TroopInfo type, Vector2 entrance)
	{
		CapturableBase cbase = capturableBaseManager.GetNextCapturableBase(Team.ENEMY, BaseCaptureOrder.FIRST);
		Vector2 offset = new(Utilities.GetRandomFloat(-entranceRadius, entranceRadius), Utilities.GetRandomFloat(-entranceRadius, entranceRadius));
		Troop spawnedTroop = troopsManager.HandleTroopSpawned(type, entrance + offset, cbase.GetDestination());

        spawnedTroop.LeftBattle += HandleTroopLost;
		troopsInScene++;
		lastSpawn = clock;
	}

	private void HandleTroopLost(Troop troop)
	{
		if (!WaveRunning)
		{
			return;
		}
		troopsInScene--;
        SpawnReserves();
        if (troopsInScene == 0 && groupsArrived == arrivals.Length)
        {
            HandleVictory();
        }
    }

	private void HandleVictory()
	{
        int reward = wave.Reward;
		if (CurrentWaveIndex < waves.Length - 1)
		{
            CurrentWaveIndex++;
        }
        ClearWorld();
        EmitSignalPlayerVictory(reward);
    }

	/// <summary>Ends the wave: removes its enemies, and no new ones spawn.</summary>
	public void ClearWorld()
	{
        WaveRunning = false;
        SetPhysicsProcess(false);
        Battlefield.HuntingTeam = null;
        reserves.Clear();
        troopsManager.RemoveTeam(Team.ENEMY);
	}
}

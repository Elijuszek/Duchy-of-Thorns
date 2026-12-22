using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// WorldAI which is dedicated for defend maps, acts as a wave manager
/// </summary>
public partial class AssaultWorldAI : Node2D
{
	[Signal] public delegate void PlayerVictoryEventHandler(int reward);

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

	public int WaveCount => waves.Length;

	/// <summary>Enemies of this wave that still have to spawn.</summary>
	private readonly Queue<TroopInfo> reserves = new();
	/// <summary>The entrances this wave uses, taking turns.</summary>
	private Marker2D[] attackedFrom = [];
	private int spawned;
	public bool WaveRunning { get; private set; }
	private int troopsInScene;

	public void SpawnNextWave()
	{
        // TODO: currently fixed waves count
        WaveInfo wave = waves[CurrentWaveIndex];
        WaveRunning = true;
        troopsInScene = 0;
        spawned = 0;
        attackedFrom = [.. entrances];
        Random.Shared.Shuffle(attackedFrom);
        attackedFrom = attackedFrom[..Math.Clamp(wave.AttackDirections, 1, entrances.Length)];
        reserves.Clear();
        foreach (UnitInfo unit in wave.Units)
        {
            for (int i = 0; i < unit.Count; i++)
            {
                reserves.Enqueue(unit.Troop);
            }
        }
        dayNightCycle.Time = wave.DayTime;
		warHorn.Stream = hornSounds[Random.Shared.Next(hornSounds.Length)];
		warHorn.Play();

        for (int i = 0; i < wave.MaxUnits; i++)
		{
			SpawnUnit();
		}
    }

	private void SpawnUnit()
	{
		if (!reserves.TryDequeue(out TroopInfo? type))
		{
			return;
		}

		CapturableBase cbase = capturableBaseManager.GetNextCapturableBase(Team.ENEMY, BaseCaptureOrder.FIRST);
		Vector2 entrance = attackedFrom[spawned++ % attackedFrom.Length].GlobalPosition;
		Vector2 offset = new(Utilities.GetRandomFloat(-entranceRadius, entranceRadius), Utilities.GetRandomFloat(-entranceRadius, entranceRadius));
		Troop spawnedTroop = troopsManager.HandleTroopSpawned(type, entrance + offset, cbase.GetDestination());

        spawnedTroop.LeftBattle += HandleTroopLost;
		troopsInScene++;
	}

	private void HandleTroopLost(Troop troop)
	{
		if (!WaveRunning)
		{
			return;
		}
		troopsInScene--;
        SpawnUnit();
        if (troopsInScene == 0)
        {
            HandleVictory();
        }
    }

	private void HandleVictory()
	{
        int reward = waves[CurrentWaveIndex].Reward;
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
        reserves.Clear();
        troopsManager.RemoveTeam(Team.ENEMY);
	}
}

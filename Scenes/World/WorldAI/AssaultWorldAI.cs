using Godot.Collections;

namespace DuchyOfThorns;

/// <summary>
/// WorldAI which is dedicated for defend maps, acts as a wave manager
/// </summary>
public partial class AssaultWorldAI : Node2D
{
	[Signal] public delegate void PlayerVictoryEventHandler(int reward);

    // Export is used only for testing purposes
    [Export] public int CurrentWaveIndex { get; set; } = 0;
    [Export] protected CapturableBaseManager capturableBaseManager = null!;
    [Export] private Array<WaveInfo> waves = null!;
    [Export] private Timer waveTimer = null!;
    [Export] private AudioStreamPlayer warHorn = null!;
	[Export] private TroopsManager troopsManager = null!;
    [Export] private AudioStreamOggVorbis[] hornSounds = null!;
    [Export] private DayNightCycle dayNightCycle = null!;
    public CapturableBase TargetBase { get; set; } = null!;

	private WaveInfo currentWave = null!;

	private int troopsInScene;

	public void SpawnNextWave()
	{
        // TODO: currently fixed waves count

        // Deep copy including every UnitInfo and Stats: DequeueUnit changes the copy, not the wave asset.
        currentWave = (WaveInfo)waves[CurrentWaveIndex].DuplicateDeep(Resource.DeepDuplicateMode.All);
        dayNightCycle.Time = currentWave.DayTime;
        waveTimer.Start();
		warHorn.Stream = hornSounds[Random.Shared.Next(hornSounds.Length)];
		warHorn.Play();

        for (int i = 0; i < currentWave.MaxUnits; i++)
		{
			SpawnUnit();
		}
    }
	
	private void SpawnUnit()
	{
		TroopType type = currentWave.DequeueUnit();
		if (type == TroopType.NONE)
		{
            if (troopsInScene == 0)
			{
				HandleVictory();
			}
			return;
		}

		CapturableBase cbase = capturableBaseManager.GetNextCapturableBase(Team.ENEMY, BaseCaptureOrder.FIRST);
		// TODO: select spawn points
		Troop spawnedTroop = troopsManager.HandleTroopSpawned(type, currentWave.UnitQueue[0].Stats,
			new Vector2(Utilities.GetRandomFloat(200f, 400f), Utilities.GetRandomFloat(200f, 400f)),
			cbase.GetDestination());

        spawnedTroop.RemovedFromScene += HandleTroopRemoved;
		troopsInScene++;
	}

	private void HandleTroopRemoved(IPoolable source)
	{
        source.RemovedFromScene -= HandleTroopRemoved;
		troopsInScene--;
        SpawnUnit();
    }

	private void HandleVictory()
	{
		if (CurrentWaveIndex < waves.Count-1)
		{
            CurrentWaveIndex++;
        }
        EmitSignalPlayerVictory((int)currentWave.Reward);
        ClearWorld();
    }

	public void ClearWorld()
	{
        foreach (Troop troop in troopsManager.GetChildren().OfType<Troop>().Where(t => t.Team == Team.ENEMY))
        {
            if (troop.CurrentState != TroopState.NONE)
            {
                troop.RemoveFromScene();
            }
        }
        waveTimer.Stop();
	}

	private void ElapsedWaveTimeTimeout()
	{
		ClearWorld();
	}

    public AssaultSave Save() => new(CurrentWaveIndex);

    public void Load(AssaultSave data) => CurrentWaveIndex = data.CurrentWave;
}

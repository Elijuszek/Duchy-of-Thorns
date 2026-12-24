using System.Collections.Generic;

namespace DuchyOfThorns;

// TODO: Sepetate from AssaultWorldAI & implement defend WorldAI

/// <summary>
/// WorldAI which is dedicated for defend maps, acts as a garrison manager: every building keeps its troops in the
/// field during a wave, replacing the ones that die.
/// </summary>
public partial class DefendWorldAI : Node2D
{
	/// <summary>How far from the door troops can appear.</summary>
	private const float DoorstepRadius = 14;
	/// <summary>How long a place on a tower stays empty. Others need that time to walk.</summary>
	private const float TowerSeconds = 10;

	[Export] protected BaseCaptureOrder baseCaptureOrder = BaseCaptureOrder.FIRST;
	[Export] private City city = null!;
	[Export] private TroopsManager troopsManager = null!;
	/// <summary>Where the troops stand guard while there are no walls.</summary>
	[Export] private Vector2 guardPosition;

	private bool canSpawn;
	/// <summary>One for each replacement that is on its way to a tower.</summary>
	private readonly List<Tween> waits = [];
	/// <summary>In this wave, for each road that is used.</summary>
	private Vector2[] guardPositions = [];
	private int nextGuard;

	/// <summary>Has the garrison made in peace, before a wave starts, in what the city gives them to wear.</summary>
	public void PrepareGarrison()
	{
		UnitInfo[] units = [.. city.Plots.SelectMany(plot => plot.CurrentLevel?.Garrison ?? [])];
		foreach (TroopInfo troop in units.Select(unit => unit.Troop).Distinct())
		{
			troopsManager.Equip(troop, city.GearOf(troop));
		}
		troopsManager.Expect(units);
	}

	/// <param name="roads">Those the enemies come from. The troops wait behind their gates.</param>
	public void SpawnAllGarrison(IEnumerable<int> roads)
	{
		canSpawn = true;
		guardPositions = [.. roads.Select(road => city.Walls.GuardPoint(road) ?? guardPosition)];
		nextGuard = 0;
		foreach (BuildingPlot plot in city.Plots)
		{
			foreach (UnitInfo unit in plot.CurrentLevel?.Garrison ?? [])
			{
				for (int i = 0; i < unit.Count; i++)
				{
					SpawnUnit(plot, unit.Troop, i, guardPositions[nextGuard++ % guardPositions.Length]);
				}
			}
		}
	}

	/// <param name="number">Counts those of its kind in the building.</param>
	private void SpawnUnit(BuildingPlot plot, TroopInfo troop, int number, Vector2 guard)
	{
		Troop spawned;
		if (plot.Building is Watchtower tower)
		{
			spawned = troopsManager.HandleTroopSpawned(troop, tower.PostOf(number), tower.PostOf(number));
			spawned.StandGuardOn(tower);
		}
		else
		{
			Vector2 offset = new(Utilities.GetRandomFloat(-DoorstepRadius, DoorstepRadius), Utilities.GetRandomFloat(-DoorstepRadius, DoorstepRadius));
			spawned = troopsManager.HandleTroopSpawned(troop, plot.Building!.Doorstep + offset, guard);
		}
		spawned.LeftBattle += _ =>
		{
			if (!canSpawn)
			{
				return;
			}
			if (plot.Building is Watchtower)
			{
				Tween wait = CreateTween();
				wait.TweenInterval(TowerSeconds);
				wait.TweenCallback(Callable.From(() => SpawnUnit(plot, troop, number, guard)));
				waits.Add(wait);
			}
			else
			{
				SpawnUnit(plot, troop, number, guard);
			}
		};
	}

	public void ClearWorld()
	{
		canSpawn = false;
		foreach (Tween wait in waits)
		{
			wait.Kill();
		}
		waits.Clear();
		troopsManager.RemoveTeam(Team.PLAYER);
	}
}

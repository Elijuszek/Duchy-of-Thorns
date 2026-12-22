using System.Collections.Generic;

namespace DuchyOfThorns;

// TODO: Sepetate from AssaultWorldAI & implement defend WorldAI

/// <summary>
/// WorldAI which is dedicated for defend maps, acts as a garrison manager
/// </summary>
public partial class DefendWorldAI : Node2D
{
	[Export] protected BaseCaptureOrder baseCaptureOrder = BaseCaptureOrder.FIRST;
	[Export] protected Godot.Collections.Array<GarrisonBuilding> garrisons = null!;
	public void SpawnAllGarrison()
	{
		foreach(GarrisonBuilding garrison in garrisons)
		{
            garrison.SpawnGarrison();
        }
	}

	public void ClearWorld()
	{
        foreach (GarrisonBuilding garrison in garrisons)
        {
            garrison.Clear();
        }
    }

	/// <summary>Opens the doors, or moves everyone out and closes them.</summary>
	public void SetDoorsOpen(bool open)
	{
		foreach (EnterableBuilding building in GetChildren().OfType<EnterableBuilding>())
		{
			building.SetDoorOpen(open);
		}
	}

	/// <summary>Gives the player what the buildings add to their stats.</summary>
	public void ApplyModifiers(Player player)
	{
		foreach (GarrisonBuilding garrison in garrisons)
		{
			player.Stats.SetModifiers(garrison.Info, garrison.CurrentLevel.Modifiers);
		}
	}

	public Dictionary<string, int> Save() => garrisons.ToDictionary(garrison => garrison.Info.Id, garrison => garrison.Level);

	public void Load(Dictionary<string, int> levels)
	{
		foreach (GarrisonBuilding garrison in garrisons)
		{
			garrison.Level = levels.GetValueOrDefault(garrison.Info.Id, garrison.Level);
		}
	}
}

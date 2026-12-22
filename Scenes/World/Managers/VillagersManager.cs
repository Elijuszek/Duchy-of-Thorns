using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Puts villagers in the camp and sends them inside during a wave.
/// </summary>
public partial class VillagersManager : Node2D
{
    [Export] private PackedScene villagerScene = null!;
    /// <summary>There must be more spots than villagers, or they can't move.</summary>
    [Export] private int count = 5;
    /// <summary>Holds the places where a villager can stand; the direction of a marker is where they look.</summary>
    [Export] private Node2D spots = null!;
    /// <summary>Holds the places where they go inside, in front of tents and houses.</summary>
    [Export] private Node2D homes = null!;

    private readonly List<Marker2D> freeSpots = [];
    private readonly List<Villager> villagers = [];

    public override void _Ready()
    {
        freeSpots.AddRange(spots.GetChildren().OfType<Marker2D>());
        for (int i = Math.Min(count, freeSpots.Count - 1); i > 0; i--)
        {
            Villager villager = villagerScene.Instantiate<Villager>();
            villager.Settle(this, TakeSpot());
            villagers.Add(villager);
            AddChild(villager);
        }
    }

    public void SetHiding(bool hiding)
    {
        foreach (Villager villager in villagers)
        {
            if (hiding)
            {
                villager.HideAtHome();
            }
            else
            {
                villager.ComeOut();
            }
        }
    }

    /// <summary>Gives back a spot for another one that nobody uses.</summary>
    public Marker2D ChangeSpot(Marker2D old)
    {
        Marker2D next = TakeSpot();
        freeSpots.Add(old);
        return next;
    }

    public Vector2 ClosestHome(Vector2 position) =>
        homes.GetChildren().OfType<Marker2D>().Select(home => home.GlobalPosition).MinBy(position.DistanceSquaredTo);

    private Marker2D TakeSpot()
    {
        int index = Utilities.GetRandomInt(0, freeSpots.Count);
        Marker2D spot = freeSpots[index];
        freeSpots.RemoveAt(index);
        return spot;
    }
}

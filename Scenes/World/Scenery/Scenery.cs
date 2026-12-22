using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>Something tall that can hide the player.</summary>
public interface ICover
{
    /// <summary>The part of the map its picture hides.</summary>
    Rect2 CoverArea { get; }
    /// <summary>Where it stands. Whoever is above this line is behind it.</summary>
    float GroundLine { get; }
    /// <summary>Makes it see-through while the player is behind it.</summary>
    void SetSeeThrough(bool seeThrough);
}

/// <summary>
/// Fades what hides the player, and makes plants rustle when somebody walks through them.
/// It checks a few times per second with plain numbers, so trees and bushes need no areas or scripts that run.
/// </summary>
public partial class Scenery : Node
{
    /// <summary>Physics ticks between two checks; 6 is ten times per second.</summary>
    private const int CheckInterval = 6;
    /// <summary>How close to its foot somebody has to be to touch a plant.</summary>
    private const float TouchDistance = 24;
    private const float BodyWidth = 24;

    private static readonly List<ICover> covers = [];
    private static readonly List<SceneryObject> plants = [];

    private readonly HashSet<ICover> seenThrough = [];
    private int ticksToCheck;

    public static void AddCover(ICover cover) => covers.Add(cover);
    public static void RemoveCover(ICover cover) => covers.Remove(cover);
    public static void AddPlant(SceneryObject plant) => plants.Add(plant);
    public static void RemovePlant(SceneryObject plant) => plants.Remove(plant);

    public override void _PhysicsProcess(double delta)
    {
        if (--ticksToCheck > 0)
        {
            return;
        }
        ticksToCheck = CheckInterval;

        Player? player = null;
        foreach (Actor actor in Battlefield.Actors)
        {
            player ??= actor as Player;
            if (actor.Velocity != Vector2.Zero)
            {
                TouchPlants(actor.GlobalPosition);
            }
        }
        FadeCovers(player?.GlobalPosition);
    }

    private static void TouchPlants(Vector2 feet)
    {
        foreach (SceneryObject plant in plants)
        {
            if (plant.Foot.DistanceSquaredTo(feet) < TouchDistance * TouchDistance)
            {
                plant.Rustle();
            }
        }
    }

    private void FadeCovers(Vector2? feet)
    {
        foreach (ICover cover in covers)
        {
            bool hides = feet is Vector2 position && position.Y < cover.GroundLine
                && cover.CoverArea.Intersects(new Rect2(position - new Vector2(BodyWidth / 2, CharacterSprite.FullHeight), BodyWidth, CharacterSprite.FullHeight));
            if (hides ? seenThrough.Add(cover) : seenThrough.Remove(cover))
            {
                cover.SetSeeThrough(hides);
            }
        }
    }
}

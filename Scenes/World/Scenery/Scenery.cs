using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>Something tall that can hide the player.</summary>
public interface ICover
{
    /// <summary>The part of the map its picture hides.</summary>
    Rect2 CoverArea { get; }
    /// <summary>Where it stands. Whoever is above this line is behind it.</summary>
    float GroundLine { get; }
    /// <summary>True when it should show anybody who is behind it, instead of only the player.</summary>
    bool ShowsEveryone => false;
    /// <summary>Makes it see-through while somebody is behind it.</summary>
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
    /// <summary>What can be hidden of everybody on the ground.</summary>
    private readonly List<Rect2> bodies = [];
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

        Rect2? player = null;
        bodies.Clear();
        foreach (Actor actor in Battlefield.Actors)
        {
            Vector2 feet = actor.GlobalPosition;
            if (actor.Velocity != Vector2.Zero)
            {
                TouchPlants(feet);
            }
            if (!actor.IsHighUp)
            {
                Rect2 body = new(feet - new Vector2(BodyWidth / 2, CharacterSprite.FullHeight), BodyWidth, CharacterSprite.FullHeight);
                bodies.Add(body);
                if (actor is Player)
                {
                    player = body;
                }
            }
        }
        FadeCovers(player);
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

    private void FadeCovers(Rect2? player)
    {
        foreach (ICover cover in covers)
        {
            bool hides = cover.ShowsEveryone ? HidesAnybody(cover) : player is Rect2 body && Hides(cover, body);
            if (hides ? seenThrough.Add(cover) : seenThrough.Remove(cover))
            {
                cover.SetSeeThrough(hides);
            }
        }
    }

    private bool HidesAnybody(ICover cover)
    {
        foreach (Rect2 body in bodies)
        {
            if (Hides(cover, body))
            {
                return true;
            }
        }
        return false;
    }

    private static bool Hides(ICover cover, Rect2 body) => body.End.Y < cover.GroundLine && cover.CoverArea.Intersects(body);
}

using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Everyone who can be fought right now. Troops look for enemies here with plain distance checks a few
/// times per second, which costs far less than a large physics area around every troop.
/// Used from the main thread only.
/// </summary>
public static class Battlefield
{
    /// <summary>Troops closer together than this push each other away.</summary>
    private const float PersonalSpace = 18;

    /// <summary>
    /// How far a shot can be off and still go through the picture of a body. That reaches from the feet to
    /// <see cref="CharacterSprite.FullHeight"/>, and the shot is at <see cref="CharacterSprite.ChestHeight"/>.
    /// </summary>
    private const float BodyHalfWidth = 11;
    private const float BodyAbove = CharacterSprite.FullHeight - CharacterSprite.ChestHeight - 6;
    private const float BodyBelow = CharacterSprite.ChestHeight - 10;

    /// <summary>
    /// The current target counts as this much closer than it is, so troops don't keep switching. They also see it from
    /// further away: when the way to somebody leads back a little, they would lose them and find them again forever.
    /// </summary>
    private const float SwitchTargetRatio = 0.75f;

    /// <summary>The team that goes after its opponents wherever they are, when the last ones don't come to the tent.</summary>
    public static Team? HuntingTeam { get; set; }

    private static readonly List<Actor> actors = [];
    public static IReadOnlyList<Actor> Actors => actors;
    /// <summary>Every piece of the city wall, also those that are broken.</summary>
    public static List<WallPiece> Walls { get; } = [];

    public static void Enter(Actor actor)
    {
        if (!actor.InBattle)
        {
            actor.InBattle = true;
            actors.Add(actor);
        }
    }

    public static void Leave(Actor actor)
    {
        if (actor.InBattle)
        {
            actor.InBattle = false;
            actors.Remove(actor);
        }
    }

    /// <summary>The closest opponent within <paramref name="range"/>, preferring the <paramref name="current"/> one, which can be a bit further away.</summary>
    /// <param name="accepts">False for who can't be a target. It is only asked about who is close enough.</param>
    public static Actor? FindTarget(Actor seeker, Actor? current, float range, Func<Actor, bool>? accepts = null)
    {
        Vector2 position = seeker.GlobalPosition;
        Team team = seeker.Team;
        Actor? closest = null;
        float closestDistance = range;
        foreach (Actor actor in actors)
        {
            if (actor.Team == team)
            {
                continue;
            }
            float distance = position.DistanceTo(actor.GlobalPosition);
            if (actor == current)
            {
                distance *= SwitchTargetRatio;
            }
            if (distance > range)
            {
                continue;
            }
            if (distance <= closestDistance && (accepts is null || accepts(actor)))
            {
                closest = actor;
                closestDistance = distance;
            }
        }
        return closest;
    }

    /// <summary>
    /// The opponent that a shot flies through, or null. It counts what the player sees: a shot is drawn at the height
    /// of a chest and a body is taller than the spot it stands on, so the box around that spot is much taller than wide.
    /// </summary>
    /// <param name="ground">The spot below the shot.</param>
    /// <param name="reachesHigh">True when it can hit who stands on a tower.</param>
    public static Actor? FindHit(Vector2 ground, float radius, Team team, bool reachesHigh)
    {
        Actor? closest = null;
        float closestDistance = float.MaxValue;
        foreach (Actor actor in actors)
        {
            if (actor.Team == team || (actor.IsHighUp && !reachesHigh))
            {
                continue;
            }
            Vector2 offset = ground - actor.GlobalPosition;
            if (Mathf.Abs(offset.X) > BodyHalfWidth + radius || offset.Y < -BodyAbove - radius || offset.Y > BodyBelow + radius)
            {
                continue;
            }
            float distance = offset.LengthSquared();
            if (distance < closestDistance)
            {
                closest = actor;
                closestDistance = distance;
            }
        }
        return closest;
    }

    /// <summary>The first piece of wall that stands on a straight way, or null.</summary>
    public static WallPiece? FindWallOn(Vector2 from, Vector2 to)
    {
        WallPiece? first = null;
        float closest = float.MaxValue;
        foreach (WallPiece wall in Walls)
        {
            if (wall.IsStanding && FindEntry(wall.Ground, from, to - from) is float entry && entry < closest)
            {
                first = wall;
                closest = entry;
            }
        }
        return first;
    }

    /// <summary>True when the city wall holds between two places.</summary>
    public static bool IsWallBetween(Vector2 from, Vector2 to)
    {
        foreach (WallPiece wall in Walls)
        {
            if (wall.IsStanding && FindEntry(wall.Line, from, to - from) is not null)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Which share of a straight way lies before an area, or null when it doesn't go through. Far cheaper than a ray.</summary>
    private static float? FindEntry(Rect2 area, Vector2 from, Vector2 way)
    {
        float entry = 0;
        float exit = 1;
        for (int axis = 0; axis < 2; axis++)
        {
            float start = area.Position[axis] - from[axis];
            float end = area.End[axis] - from[axis];
            if (Mathf.IsZeroApprox(way[axis]))
            {
                if (start > 0 || end < 0)
                {
                    return null;
                }
                continue;
            }
            entry = Mathf.Max(entry, Mathf.Min(start / way[axis], end / way[axis]));
            exit = Mathf.Min(exit, Mathf.Max(start / way[axis], end / way[axis]));
        }
        return entry <= exit ? entry : null;
    }

    /// <summary>The piece of wall close to <paramref name="position"/> that the fewest troops attack, or null.</summary>
    public static WallPiece? FindWall(Vector2 position, float range) => Walls
        .Where(wall => wall.IsStanding && position.DistanceTo(wall.ClosestPoint(position)) <= range)
        .MinBy(wall => wall.Attackers);

    /// <summary>
    /// Everyone of a team, or everyone else, within <paramref name="range"/> of a point. A new list,
    /// so they can be hit while going through it, which can take them out of the battle.
    /// </summary>
    public static List<Actor> FindAll(Vector2 position, float range, Team team, bool opponents) =>
        [.. actors.Where(actor => actor.Team == team != opponents && position.DistanceTo(actor.GlobalPosition) <= range)];

    /// <summary>The direction away from actors standing too close, with a length from 0 to 1.</summary>
    public static Vector2 GetSeparation(Actor actor)
    {
        Vector2 position = actor.GlobalPosition;
        Vector2 push = Vector2.Zero;
        foreach (Actor other in actors)
        {
            if (other == actor || other.IsHighUp != actor.IsHighUp)
            {
                continue;
            }
            Vector2 away = position - other.GlobalPosition;
            float distance = away.Length();
            if (distance >= PersonalSpace)
            {
                continue;
            }
            // Exactly on top of each other: any direction will do, as long as they differ.
            Vector2 direction = distance > 0.01f ? away / distance : Vector2.FromAngle(Utilities.GetRandomFloat(0, Mathf.Tau));
            push += direction * (1 - distance / PersonalSpace);
        }
        return push.LimitLength(1);
    }
}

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

    /// <summary>A new target must be this much closer than the current one, so troops don't keep switching.</summary>
    private const float SwitchTargetRatio = 0.75f;

    /// <summary>The team that goes after its opponents wherever they are, when the last ones don't come to the tent.</summary>
    public static Team? HuntingTeam { get; set; }

    private static readonly List<Actor> actors = [];
    public static IReadOnlyList<Actor> Actors => actors;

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

    /// <summary>The closest opponent within <paramref name="range"/>, preferring the <paramref name="current"/> one.</summary>
    public static Actor? FindTarget(Actor seeker, Actor? current, float range)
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
            if (distance > range)
            {
                continue;
            }
            if (actor == current)
            {
                distance *= SwitchTargetRatio;
            }
            if (distance <= closestDistance)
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
    public static Actor? FindHit(Vector2 ground, float radius, Team team)
    {
        Actor? closest = null;
        float closestDistance = float.MaxValue;
        foreach (Actor actor in actors)
        {
            if (actor.Team == team)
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
            if (other == actor)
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

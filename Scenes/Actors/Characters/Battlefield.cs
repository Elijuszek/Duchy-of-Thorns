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

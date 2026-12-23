namespace DuchyOfThorns;

/// <summary>
/// The 2D physics layers named in the project settings, as bit masks.
/// </summary>
public static class CollisionLayers
{
    public const uint Player = 1 << 0;
    public const uint Ally = 1 << 1;
    public const uint Enemy = 1 << 2;
    public const uint Obstacle = 1 << 3;
    public const uint Projectile = 1 << 4;
    public const uint Loot = 1 << 5;
    /// <summary>Walls, and gates, which only stop enemies.</summary>
    public const uint Wall = 1 << 6;
    public const uint Ground = 1 << 7;

    /// <summary>Every layer an actor can be on.</summary>
    public const uint Actors = Player | Ally | Enemy;

    /// <summary>
    /// The actor layers a team can hit. Masking out the own team means the physics
    /// engine never tests same-team pairs, instead of the scripts ignoring them.
    /// </summary>
    public static uint OpponentsOf(Team team) => team switch
    {
        Team.PLAYER => Enemy,
        Team.ENEMY => Player | Ally,
        _ => Actors,
    };

    /// <summary>The layer of the gates, for a team that can't pass them.</summary>
    public static uint GatesFor(Team team) => team == Team.ENEMY ? Wall : 0;

    public static uint WithoutActors(uint mask) => mask & ~Actors;

    /// <summary>Replaces the actor bits of <paramref name="mask"/> with the opponents of <paramref name="team"/>.</summary>
    public static uint WithOpponentsOf(uint mask, Team team) => (mask & ~Actors) | OpponentsOf(team);
}

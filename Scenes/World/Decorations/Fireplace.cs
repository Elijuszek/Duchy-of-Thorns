using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// A burning fire. Arrows that are seen to fly through its flames go on as fire arrows.
/// </summary>
public partial class Fireplace : StaticBody2D
{
    /// <summary>How far from the middle of the flames an arrow catches fire, in pixels.</summary>
    private const float FlameRadius = 18;

    [Export] private AudioStreamPlayer2D setOnFirePlayer = null!;
    /// <summary>The middle of the flames.</summary>
    [Export] private Node2D flames = null!;

    private static readonly List<Fireplace> fires = [];

    public override void _EnterTree() => fires.Add(this);
    public override void _ExitTree() => fires.Remove(this);

    /// <summary>
    /// The fire whose flames are at a point in the picture, or null. Arrows are drawn at chest height, above the ground
    /// they fly over, so this compares what the player sees instead of the shapes on the ground.
    /// </summary>
    public static Fireplace? FindFire(Vector2 seenAt)
    {
        foreach (Fireplace fire in fires)
        {
            if (fire.flames.GlobalPosition.DistanceSquaredTo(seenAt) < FlameRadius * FlameRadius)
            {
                return fire;
            }
        }
        return null;
    }

    /// <summary>An arrow that flew into the fire goes on as a fire arrow.</summary>
    public void SetOnFire(Shot shot)
    {
        setOnFirePlayer.Play();
        Globals.Instance.FireProjectile(shot with { Type = ProjectileType.FIRE_ARROW });
    }
}

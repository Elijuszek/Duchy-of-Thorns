using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Changes the shot of a bow or staff while it is selected. The player aims and shoots as always, so it is as
/// accurate as any other shot, and it is paid for when the shot leaves.
/// </summary>
[GlobalClass]
public partial class ShotSkill : ActiveSkill
{
    [Export] public ProjectileType Projectile { get; set; }
    /// <summary>Times the damage of a normal shot, for each projectile.</summary>
    [Export] public float Damage { get; set; } = 1;
    [Export] public float DamagePerLevel { get; set; }
    /// <summary>Projectiles at once, for each level. The last number counts for all levels after it.</summary>
    [Export] public int[] Counts { get; set; } = [1];
    [Export] public float StunSeconds { get; set; }
    [Export] public float StunPerLevel { get; set; }
    /// <summary>Times the normal size of the projectile.</summary>
    [Export] public float Size { get; set; } = 1;

    public override void Use(Player player, int level) { }

    protected override IEnumerable<(string Name, string Value)> UseAt(int level)
    {
        SpecialShot shot = GetShot(level);
        yield return ("Damage", StatText.Percent(shot.Damage));
        if (Counts.Length > 1)
        {
            yield return ("Arrows", StatText.Number(shot.Count));
        }
        if (StunSeconds > 0)
        {
            yield return ("Stuns for", StatText.Seconds(shot.StunSeconds));
        }
    }

    public SpecialShot GetShot(int level) => new(
        Projectile,
        Damage + DamagePerLevel * (level - 1),
        Counts[Math.Min(level, Counts.Length) - 1],
        StunSeconds + StunPerLevel * (level - 1),
        Size);
}

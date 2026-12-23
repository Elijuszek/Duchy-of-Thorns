using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Hits everyone close by at once, in front of the player or all around.
/// </summary>
[GlobalClass]
public partial class StrikeSkill : ActiveSkill
{
    /// <summary>In pixels, from the player to the middle of who is hit.</summary>
    [Export] public float Range { get; set; } = 60;
    /// <summary>How wide it hits; 360 is all around.</summary>
    [Export(PropertyHint.Range, "10,360")] public float Arc { get; set; } = 360;
    /// <summary>Times the damage of the weapon.</summary>
    [Export] public float Damage { get; set; } = 1;
    [Export] public float DamagePerLevel { get; set; }
    [Export] public float StunSeconds { get; set; }
    [Export] public float StunPerLevel { get; set; }
    [Export] public float Knockback { get; set; }
    /// <summary>One of <see cref="CharacterAnimations"/>.</summary>
    [Export] public StringName Clip { get; set; } = "";
    [Export] public float Duration { get; set; } = 0.6f;
    /// <summary>When it hits, from 0 to 1.</summary>
    [Export] public float HitAt { get; set; } = 0.4f;

    public override void Use(Player player, int level)
    {
        // The weapon can be swapped before the hit.
        float damage = player.WeaponsManager.CurrentWeapon.AttackDamage;
        player.Perform(Clip, Duration, HitAt, () => Land(player, level, damage));
    }

    private float DamageAt(int level) => Damage + DamagePerLevel * (level - 1);
    private float StunAt(int level) => StunSeconds + StunPerLevel * (level - 1);

    protected override IEnumerable<(string Name, string Value)> UseAt(int level)
    {
        yield return ("Damage", StatText.Percent(DamageAt(level)));
        if (StunSeconds > 0)
        {
            yield return ("Stuns for", StatText.Seconds(StunAt(level)));
        }
    }

    private void Land(Player player, int level, float weaponDamage)
    {
        Vector2 position = player.GlobalPosition;
        bool landed = false;
        foreach (Actor target in Battlefield.FindAll(position, Range, player.Team, opponents: true))
        {
            float angle = Mathf.RadToDeg(Mathf.Abs(player.Facing.AngleTo(position.DirectionTo(target.GlobalPosition))));
            if (angle > Arc / 2 || target.IsHighUp != player.IsHighUp)
            {
                continue;
            }
            if (Knockback > 0)
            {
                target.HandleKnockback(Knockback, position);
            }
            target.HandleHit(player.CreateHit(weaponDamage * DamageAt(level), DamageType.PHYSICAL, StunAt(level)), position);
            landed = true;
        }
        if (landed)
        {
            player.WeaponsManager.CurrentWeapon.PlayHitSound();
        }
        Globals.Instance.ShowSkill(position, Range, EffectColor);
    }
}

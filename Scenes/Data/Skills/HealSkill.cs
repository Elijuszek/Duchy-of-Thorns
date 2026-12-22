using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Heals the player bit by bit, and allies nearby once its level is high enough. <see cref="PlayerSkills"/> keeps
/// it going, and the player walks slowly meanwhile.
/// </summary>
[GlobalClass]
public partial class HealSkill : ActiveSkill
{
    /// <summary>Everything together.</summary>
    [Export] public float Amount { get; set; } = 30;
    [Export] public float AmountPerLevel { get; set; } = 10;
    /// <summary>How long it takes, for each level. The last number counts for all levels after it.</summary>
    [Export] public float[] Seconds { get; set; } = [4];
    /// <summary>From this level allies are healed too; 0 for never.</summary>
    [Export] public int AlliesFromLevel { get; set; }
    /// <summary>In pixels.</summary>
    [Export] public float AllyRange { get; set; } = 170;
    /// <summary>The share that an ally at the edge of the range gets. Next to the player it is everything.</summary>
    [Export(PropertyHint.Range, "0,1")] public float ShareAtEdge { get; set; } = 0.3f;

    private const float OwnRange = 45;

    public float SecondsAt(int level) => Seconds[Math.Min(level, Seconds.Length) - 1];

    private bool HealsAllies(int level) => AlliesFromLevel > 0 && level >= AlliesFromLevel;

    /// <summary>Only when somebody in reach is hurt.</summary>
    public override bool IsUseful(Player player, int level) => player.Stats.Health < player.Stats.MaxHealth
        || (HealsAllies(level) && Battlefield.FindAll(player.GlobalPosition, AllyRange, player.Team, opponents: false).Any(ally => ally.Stats.Health < ally.Stats.MaxHealth));

    public override void Use(Player player, int level)
    {
        player.Skills.StartHealing(this, level);
        Globals.Instance.ShowSkill(player.GlobalPosition, HealsAllies(level) ? AllyRange : OwnRange, EffectColor);
    }

    protected override IEnumerable<(string Name, string Value)> UseAt(int level) =>
    [
        ("Health", StatText.Number(AmountAt(level))),
        ("Takes", StatText.Seconds(SecondsAt(level))),
        ("Heals allies", HealsAllies(level) ? "yes" : "no"),
    ];

    private float AmountAt(int level) => Amount + AmountPerLevel * (level - 1);

    /// <summary>Gives a share of the whole, from 0 to 1. Returns how much health the player got back.</summary>
    public float Mend(Player player, int level, float share)
    {
        float amount = AmountAt(level) * share;
        if (HealsAllies(level))
        {
            Vector2 position = player.GlobalPosition;
            foreach (Actor ally in Battlefield.FindAll(position, AllyRange, player.Team, opponents: false))
            {
                if (ally != player)
                {
                    ally.Mend(amount * Mathf.Lerp(1, ShareAtEdge, position.DistanceTo(ally.GlobalPosition) / AllyRange));
                }
            }
        }
        return player.Mend(amount);
    }
}

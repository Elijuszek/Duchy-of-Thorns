namespace DuchyOfThorns;

/// <summary>
/// One hit on an actor, before their resistance.
/// </summary>
/// <param name="Team">The team that hits; the attacker can be gone by the time an arrow lands.</param>
/// <param name="Attacker">Who gets the experience.</param>
/// <param name="StunSeconds">0 for a hit that doesn't stun.</param>
public readonly record struct Hit(float Damage, DamageType Type, Team Team, Actor? Attacker = null, float StunSeconds = 0);

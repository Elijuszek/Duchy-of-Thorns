namespace DuchyOfThorns;

/// <summary>
/// One hit on an actor, before their resistance.
/// </summary>
/// <param name="Team">The team that hits; the attacker can be gone by the time an arrow lands.</param>
/// <param name="Attacker">Who gets the experience.</param>
/// <param name="StunSeconds">0 for a hit that doesn't stun.</param>
/// <param name="Critical">Only for showing it: the damage is already higher.</param>
/// <param name="Returned">Done by being hit, not with a weapon, so it doesn't count as an attack.</param>
public readonly record struct Hit(float Damage, DamageType Type, Team Team, Actor? Attacker = null, float StunSeconds = 0, bool Critical = false, bool Returned = false);

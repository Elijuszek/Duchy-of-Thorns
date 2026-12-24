namespace DuchyOfThorns;

/// <summary>
/// Bows and staffs. An attack draws the weapon; it is held like that until <see cref="Shoot"/>.
/// </summary>
public partial class Projective : Weapon
{
    /// <summary>How far in front of the wielder a projectile starts, in pixels.</summary>
    public const float MuzzleDistance = 30;

    /// <summary>Where the arrows come from. Null for a weapon that never runs out, such as a staff or the bow of a troop.</summary>
    public Quiver? Quiver { get; set; }
    /// <summary>The mana that a normal shot takes. 0 for bows, and for troops, who have none.</summary>
    public float ManaCost { get; set; }
    [Export] protected ProjectileType projectileType;

    /// <summary>Radians between two arrows of one shot.</summary>
    private const float FanAngle = 0.12f;

    /// <summary>A chance above this counts as always, because five times 20% may not be exactly 1.</summary>
    private const float AlwaysSaved = 0.999f;

    /// <summary>True when the weapon is fully drawn.</summary>
    public bool IsReady => IsAttacking && AttackProgress >= 1;

    public override void Attack()
    {
        attackSound.Play();
        base.Attack();
    }

    /// <param name="deviation">How far the shot goes off target, in radians.</param>
    /// <param name="special">What a skill makes of this shot; null for a normal one.</param>
    public void Shoot(float deviation = 0, SpecialShot? special = null)
    {
        deliverSound.Play();
        SpecialShot shot = special ?? new SpecialShot(projectileType);
        CharacterStats stats = Wielder!.Stats;
        bool isArrow = DamageType == DamageType.RANGED;
        float speed = stats[isArrow ? StatType.ARROW_SPEED : StatType.SPELL_SPEED];
        float range = isArrow ? stats[StatType.ARROW_RANGE] : 1;
        float size = isArrow ? shot.Size : shot.Size * stats[StatType.SPELL_SIZE];
        // Who never loses an arrow needs only one, also for more at once.
        bool needsOne = stats[StatType.ARROW_SAVING] > AlwaysSaved;
        int count = Quiver is not null && !needsOne ? Math.Min(shot.Count, Quiver.Count) : shot.Count;
        int used = 0;
        Vector2 forward = Vector2.FromAngle(GlobalRotation);
        for (int i = 0; i < count; i++)
        {
            float angle = deviation + (i - (count - 1) / 2f) * FanAngle;
            Hit hit = Wielder.CreateHit(AttackDamage * shot.Damage, DamageType, shot.StunSeconds);
            Globals.Instance.FireProjectile(new Shot(shot.Type, hit, GlobalPosition + forward * MuzzleDistance, forward.Rotated(angle), size, speed, range, Wielder.ShootsOver));
            if (!needsOne && !stats.Roll(StatType.ARROW_SAVING))
            {
                used++;
            }
        }
        if (Quiver is not null && used > 0)
        {
            Quiver.Count -= used;
        }
        // A skill has already taken its own.
        if (special is null)
        {
            stats.SetMana(stats.Mana - ManaCost);
        }
        Finish();
    }

    public override void Cancel()
    {
        base.Cancel();
        attackSound.Stop();
    }

    public override AttackProblem? Problem =>
        Quiver is { Count: 0 } ? AttackProblem.NO_ARROWS
        : ManaCost > 0 && Wielder!.Stats.Mana < ManaCost ? AttackProblem.NO_MANA
        : null;
}

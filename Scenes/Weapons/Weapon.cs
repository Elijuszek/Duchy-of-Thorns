namespace DuchyOfThorns;

/// <summary>
/// Base class for all weapons. It sits at the feet of its wielder and turns with them. How it looks is part of
/// the wielder's picture (<see cref="Model"/>); this only has the timing, the damage and the sounds.
/// </summary>
public partial class Weapon : Node2D
{
    /// <summary>Shown on the weapon button.</summary>
    [Export] public Texture2D? Icon { get; set; }
    /// <summary>The mesh in Weapons.glb; empty for bare hands.</summary>
    [Export] public string Model { get; set; } = "";
    [Export] public WeaponStyle Style { get; set; }
    [Export] public float AttackDuration { get; set; } = 0.7f;
    /// <summary>Before the attacker's own damage stats.</summary>
    [Export] public float Damage { get; set; }
    /// <summary>Also the class the weapon belongs to.</summary>
    [Export] public DamageType DamageType { get; set; }
    [Export] protected Timer attackCooldown = null!;
    [Export] protected AudioStreamPlayer2D deliverSound = null!;
    [Export] protected AudioStreamPlayer2D attackSound = null!;

    public bool IsAttacking { get; private set; }
    public bool IsLeftHanded => Style == WeaponStyle.BOW;
    protected Team team;
    /// <summary>How far the attack is; 1 is the full <see cref="AttackDuration"/>.</summary>
    protected float AttackProgress { get; private set; }
    /// <summary>Set by <see cref="Initialize"/>, before the weapon is used.</summary>
    protected Actor? Wielder { get; private set; }

    /// <summary>The damage of an attack made now, with the stats of whoever holds the weapon.</summary>
    public float AttackDamage
    {
        get
        {
            float damage = Wielder!.Stats.ScaleDamage(Damage, DamageType);
            return Style == WeaponStyle.FISTS ? damage * Wielder.Stats[StatType.FIST_DAMAGE] : damage;
        }
    }

    /// <summary>How long an attack takes with the speed of whoever holds the weapon.</summary>
    public float AttackSeconds => AttackDuration / AttackSpeed;
    private float AttackSpeed => Wielder!.Stats.AttackSpeed(DamageType);
    /// <summary>From the start of one attack to the next, for a weapon that nobody has used yet.</summary>
    public float SecondsBetweenAttacks => AttackDuration + (float)attackCooldown.WaitTime;
    /// <summary>The cooldown set in the scene.</summary>
    private double normalCooldown;

    public override void _Ready()
    {
        normalCooldown = attackCooldown.WaitTime;
        SetPhysicsProcess(false);
    }

    public virtual void Initialize(Actor wielder)
    {
        Wielder = wielder;
        team = wielder.Team;
    }

    /// <summary>What is missing for an attack; null when nothing is.</summary>
    public virtual AttackProblem? Problem => null;

    public bool CanAttack() => !IsAttacking && attackCooldown.IsStopped() && Problem is null;

    public virtual void Attack()
    {
        IsAttacking = true;
        AttackProgress = 0;
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta) => AttackProgress += (float)delta / AttackSeconds;

    /// <summary>Stops an attack halfway.</summary>
    public virtual void Cancel()
    {
        IsAttacking = false;
        SetPhysicsProcess(false);
    }

    /// <summary>For a skill that uses the weapon in its own way.</summary>
    public void PlayAttackSound() => attackSound.Play();
    public void PlayHitSound() => deliverSound.Play();

    public void StartCooldown() => attackCooldown.Start(normalCooldown / AttackSpeed);

    protected void Finish()
    {
        Cancel();
        StartCooldown();
    }
}

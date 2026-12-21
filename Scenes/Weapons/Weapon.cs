namespace DuchyOfThorns;

/// <summary>
/// Base class for all weapons
/// </summary>
public partial class Weapon : Node2D
{
    /// <summary>Shown on the weapon button.</summary>
    [Export] public Texture2D? Icon { get; set; }
    [Export] public float AttackDuration { get; set; } = 0.7f;
    [Export] protected float damage;
    [Export] protected Timer attackCooldown = null!;
    [Export] protected AudioStreamPlayer2D deliverSound = null!;
    [Export] protected AudioStreamPlayer2D attackSound = null!;
    public bool IsAttacking { get; protected set; }
    protected Team team;

    public virtual bool CanAttack() => !IsAttacking && attackCooldown.IsStopped();
    public virtual void Initialize(Team team) => this.team = team;
    public void StartCooldown() => attackCooldown.Start();

    public virtual void Idle() => IsAttacking = false;
    public virtual void Walking() => IsAttacking = false;
    public virtual void Attack() => IsAttacking = true;
    public virtual void Deliver()
    {
        IsAttacking = false;
        attackCooldown.Start();
    }
}

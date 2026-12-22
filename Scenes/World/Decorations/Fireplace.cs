namespace DuchyOfThorns;

/// <summary>
/// Class for fireplace functionality
/// </summary>
public partial class Fireplace : StaticBody2D
{
    [Export] AudioStreamPlayer2D firePlayer = null!;
    [Export] AudioStreamPlayer2D setOnFirePlayer = null!;

    protected Globals globals = null!;

    public override void _Ready()
    {
        base._Ready();
        globals = Globals.Instance;
    }

    public void SetOnFire(float damage, DamageType damageType, Team team, Vector2 position, Vector2 direction)
    {
        setOnFirePlayer.Play();
        globals.FireProjectile(ProjectileType.FIRE_ARROW, damage, damageType, team, position, direction);
    }
}

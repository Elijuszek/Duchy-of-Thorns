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

    /// <summary>An arrow that flew into the fire goes on as a fire arrow.</summary>
    public void SetOnFire(Shot shot)
    {
        setOnFirePlayer.Play();
        globals.FireProjectile(shot with { Type = ProjectileType.FIRE_ARROW });
    }
}

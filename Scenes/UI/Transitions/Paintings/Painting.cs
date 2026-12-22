namespace DuchyOfThorns;

/// <summary>
/// A living painting, and how the loading bar looks in front of it. Its effects are settings of its material.
/// </summary>
public partial class Painting : TextureRect
{
    /// <summary>The size of the screen that the places of the particles are made for.</summary>
    private static readonly Vector2 designSize = new(1280, 720);

    /// <summary>Has the particles, and is in the middle of the bottom.</summary>
    [Export] private Control bottom = null!;

    [ExportGroup("Loading bar")]
    [Export] public Color BarLow { get; private set; } = new(0.45f, 0.16f, 0.05f);
    [Export] public Color BarHigh { get; private set; } = new(1f, 0.75f, 0.25f);
    [Export] public float BarFlow { get; private set; } = 1;
    [Export] public float BarBolts { get; private set; }
    [Export] public Texture2D Emblem { get; private set; } = null!;

    public override void _Ready()
    {
        Resized += FitParticles;
        FitParticles();
    }

    /// <summary>The painting grows until it covers the screen, and the particles have to stay on their place in it.</summary>
    private void FitParticles()
    {
        Vector2 growth = Size / designSize;
        bottom.Scale = Vector2.One * Mathf.Max(growth.X, growth.Y);
    }
}

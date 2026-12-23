namespace DuchyOfThorns;

/// <summary>
/// A light that flickers by changing its picture.
///
/// Godot copies the pictures of all lights into one shared texture, and makes that texture again as soon as a light gets
/// a picture that isn't in it. On a phone that took up to 50 ms, several times a second. So each picture here also belongs
/// to a light that shines nowhere: it stays in the shared texture for as long as this light is in the scene.
/// </summary>
public partial class FlickeringLight : PointLight2D
{
    [Export] private Texture2D[] pictures = [];
    [Export] private double secondsPerPicture = 0.13;

    /// <summary>The lights that shine nowhere, one for each picture.</summary>
    private Rid[] keepers = [];
    private double time;
    private int shown;

    public override void _Ready() => SetProcess(pictures.Length > 1);

    public override void _EnterTree() => keepers = [.. pictures.Select(Keep)];

    public override void _ExitTree()
    {
        foreach (Rid keeper in keepers)
        {
            // Taken away first, or Godot counts the picture as used forever.
            RenderingServer.CanvasLightSetTexture(keeper, default);
            RenderingServer.FreeRid(keeper);
        }
        keepers = [];
    }

    public override void _Process(double delta)
    {
        time += delta;
        int next = (int)(time / secondsPerPicture) % pictures.Length;
        if (next != shown)
        {
            shown = next;
            Texture = pictures[next];
        }
    }

    private static Rid Keep(Texture2D picture)
    {
        Rid keeper = RenderingServer.CanvasLightCreate();
        RenderingServer.CanvasLightSetTexture(keeper, picture.GetRid());
        return keeper;
    }
}

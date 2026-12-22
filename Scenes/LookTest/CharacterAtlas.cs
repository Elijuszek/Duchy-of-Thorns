namespace DuchyOfThorns;

/// <summary>
/// Draws all 3D characters into one shared texture, each in its own cell of a grid. A 2D sprite shows
/// one cell, so characters sort with trees and walls like any other sprite.
/// The models are drawn in a viewport inside this one, which adds the outline. Doing that here, on few
/// pixels, is much cheaper than in every sprite on the screen.
/// </summary>
public partial class CharacterAtlas : SubViewport
{
    /// <summary>World pixels per metre. A character of 1.8 m is about 65 pixels tall on the screen.</summary>
    public const float PixelsPerMetre = 46;

    /// <summary>Size of a cell in world pixels, wide enough for a swinging sword.</summary>
    public const int CellSize = 160;

    /// <summary>Where the feet are in a cell, in world pixels from its centre.</summary>
    public const float FeetOffset = 30;

    /// <summary>How far the camera looks down, matching the angle of the texture pack.</summary>
    private const float CameraPitch = 40;
    private const float CameraDistance = 50;

    [Export] private PackedScene modelScene = null!;
    [Export] private SubViewport models = null!;
    [Export] private Camera3D camera = null!;
    [Export] private Sprite2D outlined = null!;
    [Export] private int columns = 8;
    [Export] private int rows = 4;

    private static readonly StringName outlineWidth = "width";

    private HumanModel?[] cells = [];
    private int detail = 1;

    /// <summary>The inner viewport, to measure how long drawing the models takes.</summary>
    public Rid ModelsRid => models.GetViewportRid();

    public int Capacity => columns * rows;

    /// <summary>Texture pixels per world pixel: 1 looks like pixel art, 2 or more is smoother.</summary>
    public int Detail
    {
        get => detail;
        set
        {
            detail = value;
            Size = new Vector2I(columns, rows) * CellSize * detail;
            models.Size = Size;
            models.Msaa3D = detail > 1 ? Msaa.Msaa4X : Msaa.Disabled;
            ((ShaderMaterial)outlined.Material).SetShaderParameter(outlineWidth, (float)detail);
        }
    }

    public override void _Ready()
    {
        cells = new HumanModel?[Capacity];
        camera.RotationDegrees = new Vector3(-CameraPitch, 0, 0);
        camera.Position = camera.Basis.Z * CameraDistance;
        camera.Size = rows * CellSize / PixelsPerMetre;
        outlined.Texture = models.GetTexture();
        Detail = detail;
    }

    /// <summary>Draws the current poses once. The viewports don't draw on their own.</summary>
    public void Redraw()
    {
        models.RenderTargetUpdateMode = UpdateMode.Once;
        RenderTargetUpdateMode = UpdateMode.Once;
    }

    /// <summary>Adds a character in a free cell and returns the cell, or -1 when the atlas is full.</summary>
    public int Add(out HumanModel? model)
    {
        model = null;
        int cell = Array.IndexOf(cells, null);
        if (cell < 0)
        {
            return -1;
        }
        model = modelScene.Instantiate<HumanModel>();
        Vector2 offset = new Vector2(cell % columns + 0.5f - columns / 2f, cell / columns + 0.5f - rows / 2f) * CellSize;
        offset.Y += FeetOffset;
        model.Position = (camera.Basis.X * offset.X - camera.Basis.Y * offset.Y) / PixelsPerMetre;
        models.AddChild(model);
        cells[cell] = model;
        return cell;
    }

    public void Remove(int cell)
    {
        cells[cell]?.QueueFree();
        cells[cell] = null;
    }

    /// <summary>The part of the texture that shows a cell.</summary>
    public Rect2 Region(int cell) => new Rect2(cell % columns, cell / columns, 1, 1) * CellTransform;

    private Transform2D CellTransform => Transform2D.Identity.Scaled(Vector2.One * CellSize * detail);
}

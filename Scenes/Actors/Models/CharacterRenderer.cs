using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Draws the 3D characters into one shared texture, each in its own cell of a grid. A
/// <see cref="CharacterSprite"/> shows one cell, so characters sort like any other sprite.
/// The figures are drawn in a viewport inside this one, which adds the outline.
///
/// To stay cheap: only characters on the screen have a cell, the texture has only as many rows as were needed
/// so far, new outfits are made one per draw, and it is drawn <see cref="DrawsPerSecond"/> times a second, and not at all when nobody changed.
/// The sprites themselves still move at the full frame rate.
/// </summary>
public partial class CharacterRenderer : SubViewport
{
    /// <summary>World pixels per metre. A character of 1.8 m is about 65 pixels tall on the screen.</summary>
    public const float PixelsPerMetre = 46;
    /// <summary>In world pixels; wide enough for a spear.</summary>
    public const int CellSize = 144;
    /// <summary>Where the feet are in a cell, in world pixels below its centre.</summary>
    public const float FeetOffset = 24;
    /// <summary>How far the camera looks down, in degrees, matching the texture pack.</summary>
    private const float CameraPitch = 40;
    /// <summary>How much shorter a distance on the ground looks up the screen than across it: the sine of the pitch.</summary>
    public const float GroundScale = 0.643f;

    private const float CameraDistance = 50;
    private const double DrawsPerSecond = 30;
    private const int Columns = 8;
    /// <summary>Characters this far outside the screen, in world pixels, are drawn already.</summary>
    private const float ScreenMargin = 100;

    /// <summary>The renderer of the running scene.</summary>
    public static CharacterRenderer? Current { get; private set; }

    [Export] private PackedScene modelScene = null!;
    [Export] private PackedScene partsScene = null!;
    [Export] private PackedScene weaponsScene = null!;
    [Export] private SubViewport figures = null!;
    [Export] private Camera3D camera = null!;
    [Export] private Sprite2D outlined = null!;
    /// <summary>Figures made while the map loads, in rows of cells. More are made when needed, which can cause a short stutter.</summary>
    [Export] private int startingRows = 6;

    private readonly List<CharacterSprite> characters = [];
    /// <summary>One for each cell.</summary>
    private readonly List<CharacterModel> models = [];
    /// <summary>The lowest cells first, so the picture stays compact.</summary>
    private readonly PriorityQueue<int, int> freeCells = new();
    private AnimationLibrary? upperBodyLibrary;
    /// <summary>The rows the texture has now.</summary>
    private int shownRows;
    private double sinceDrawn;

    public CharacterMeshes Meshes { get; private set; } = null!;

    /// <summary>Not in _Ready: everything else in the scene can use it from its own _Ready.</summary>
    public override void _EnterTree()
    {
        Current = this;
        camera.RotationDegrees = new Vector3(-CameraPitch, 0, 0);
        AddRows(startingRows);
        ShowRows(1);
        Meshes = new CharacterMeshes(models[0].Skin, partsScene, weaponsScene);
    }

    public override void _Ready() => outlined.Texture = figures.GetTexture();

    public override void _ExitTree()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    public void Add(CharacterSprite character) => characters.Add(character);

    public void Remove(CharacterSprite character)
    {
        Release(character);
        characters.Remove(character);
    }

    public override void _Process(double delta)
    {
        sinceDrawn += delta;
        if (sinceDrawn < 1 / DrawsPerSecond)
        {
            return;
        }
        float elapsed = (float)sinceDrawn;
        // Keeps the rhythm when frames don't line up with it, without catching up after a stall.
        sinceDrawn = Math.Min(sinceDrawn - 1 / DrawsPerSecond, 1 / DrawsPerSecond);
        Viewport screen = GetParent().GetViewport();
        Rect2 view = (screen.GetCanvasTransform().AffineInverse() * screen.GetVisibleRect()).Grow(ScreenMargin);

        bool changed = false;
        bool madeOutfit = false;
        foreach (CharacterSprite character in characters)
        {
            if (!character.IsVisibleInTree() || !view.HasPoint(character.GlobalPosition))
            {
                Release(character);
                character.Advance(elapsed);
                continue;
            }
            if (character.Cell < 0)
            {
                bool isNew = !Meshes.IsMade(character.Look);
                if (isNew && madeOutfit)
                {
                    // Its turn comes at the next draw, a thirtieth of a second later.
                    character.Advance(elapsed);
                    continue;
                }
                madeOutfit |= isNew;
                Assign(character);
            }
            changed |= character.Advance(elapsed);
        }
        if (changed)
        {
            figures.RenderTargetUpdateMode = UpdateMode.Once;
            RenderTargetUpdateMode = UpdateMode.Once;
        }
    }

    private void Assign(CharacterSprite character)
    {
        if (freeCells.Count == 0)
        {
            AddRows(1);
        }
        int cell = freeCells.Dequeue();
        if (cell / Columns >= shownRows)
        {
            ShowRows(cell / Columns + 1);
        }
        models[cell].Show();
        character.ShowCell(cell, models[cell], GetTexture(), new Rect2(cell % Columns * CellSize, cell / Columns * CellSize, CellSize, CellSize));
    }

    private void Release(CharacterSprite character)
    {
        if (character.Cell < 0)
        {
            return;
        }
        models[character.Cell].Hide();
        freeCells.Enqueue(character.Cell, character.Cell);
        character.HideCell();
    }

    /// <summary>Makes the figures for more rows of cells.</summary>
    private void AddRows(int count)
    {
        for (int i = 0; i < count * Columns; i++)
        {
            int cell = models.Count;
            CharacterModel model = modelScene.Instantiate<CharacterModel>();
            // From the top left corner of the texture to the feet.
            Vector2 feet = new Vector2(cell % Columns + 0.5f, cell / Columns + 0.5f) * CellSize + new Vector2(0, FeetOffset);
            model.Position = (camera.Basis.X * feet.X - camera.Basis.Y * feet.Y) / PixelsPerMetre;
            model.Hide();
            figures.AddChild(model);
            upperBodyLibrary ??= model.CreateUpperBodyLibrary();
            model.UseUpperBodyLibrary(upperBodyLibrary);
            models.Add(model);
            freeCells.Enqueue(cell, cell);
        }
    }

    /// <summary>Makes the texture taller. The cells that are in use stay where they are in it.</summary>
    private void ShowRows(int rows)
    {
        shownRows = rows;
        Vector2I size = new Vector2I(Columns, rows) * CellSize;
        Size = figures.Size = size;
        camera.Size = size.Y / PixelsPerMetre;
        camera.Position = camera.Basis.Z * CameraDistance + (camera.Basis.X * size.X - camera.Basis.Y * size.Y) / (2 * PixelsPerMetre);
    }
}

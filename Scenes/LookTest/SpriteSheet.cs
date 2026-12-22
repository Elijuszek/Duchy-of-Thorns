using System.Threading.Tasks;

namespace DuchyOfThorns;

/// <summary>
/// The fallback drawing method: every pose drawn once from eight sides. Each mix of armour, weapon and
/// colour needs its own sheet. Built from a <see cref="CharacterAtlas"/>, so both methods look the same.
/// </summary>
public sealed class SpriteSheet
{
    public const int Directions = 8;
    private const int SheetColumns = 16;

    private static readonly (StringName Name, int Frames)[] animations =
    [
        (LookTestCharacter.Idle, 6),
        (LookTestCharacter.Walk, 12),
        .. LookTestCharacter.Swings.Select(swing => (swing, 11)),
    ];

    private readonly int cellSize;

    public Texture2D Texture { get; }

    private SpriteSheet(Image image, int cellSize)
    {
        Texture = ImageTexture.CreateFromImage(image);
        this.cellSize = cellSize;
    }

    public Rect2 Region(StringName animation, double progress, Vector2 facing)
    {
        int direction = Mathf.PosMod(Mathf.RoundToInt(facing.Angle() / Mathf.Tau * Directions), Directions);
        int first = 0;
        foreach ((StringName name, int frames) in animations)
        {
            if (name == animation)
            {
                int index = (first + Math.Min((int)(progress * frames), frames - 1)) * Directions + direction;
                return new Rect2(index % SheetColumns * cellSize, index / SheetColumns * cellSize, cellSize, cellSize);
            }
            first += frames;
        }
        return default;
    }

    /// <summary>Draws all poses with an empty atlas, a full atlas at a time.</summary>
    public static async Task<SpriteSheet> Bake(CharacterAtlas atlas, Color teamColor, bool armoured)
    {
        int size = CharacterAtlas.CellSize;
        int total = animations.Sum(animation => animation.Frames) * Directions;
        Image sheet = Image.CreateEmpty(SheetColumns * size, Mathf.CeilToInt((float)total / SheetColumns) * size, false, Image.Format.Rgba8);
        HumanModel[] models = new HumanModel[atlas.Capacity];
        for (int i = 0; i < models.Length; i++)
        {
            atlas.Add(out HumanModel? model);
            models[i] = model!;
            models[i].SetTeamColor(teamColor);
            models[i].Armoured = armoured;
        }

        var poses = animations.SelectMany(animation => Enumerable.Range(0, animation.Frames * Directions)
            .Select(i => (animation.Name, Progress: (double)(i / Directions) / animation.Frames, Direction: i % Directions))).ToArray();
        for (int start = 0; start < poses.Length; start += models.Length)
        {
            int count = Math.Min(models.Length, poses.Length - start);
            for (int i = 0; i < count; i++)
            {
                (StringName name, double progress, int direction) = poses[start + i];
                models[i].Face(Vector2.FromAngle(direction * Mathf.Tau / Directions));
                models[i].Pose(name, progress * models[i].LengthOf(name));
            }
            atlas.Redraw();
            await atlas.ToSignal(atlas.GetTree(), SceneTree.SignalName.ProcessFrame);
            await atlas.ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
            Image drawn = atlas.GetTexture().GetImage();
            drawn.Convert(Image.Format.Rgba8);
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                sheet.BlitRect(drawn, (Rect2I)atlas.Region(i), new Vector2I(index % SheetColumns, index / SheetColumns) * size);
            }
        }
        for (int i = 0; i < models.Length; i++)
        {
            atlas.Remove(i);
        }
        return new SpriteSheet(sheet, size);
    }
}

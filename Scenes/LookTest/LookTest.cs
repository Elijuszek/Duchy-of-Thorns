using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DuchyOfThorns;

/// <summary>
/// The phase 2 test: a small camp to judge the look, and a measurement of live 3D characters
/// against pre-rendered sprite sheets. Not part of the game.
/// </summary>
public partial class LookTest : Node2D
{
    private enum Drawing { LIVE, LIVE_30, SHEET, NONE }

    private const int CrowdSize = 30;
    private const int SmoothDetail = 3;
    private const double ReducedInterval = 1.0 / 30;
    private const double SettleSeconds = 1.5;
    private const double MeasureSeconds = 5;
    private const float SecondsPerHour = 30;
    private static readonly Color allyColor = new(0.16f, 0.27f, 0.55f);
    private static readonly Color enemyColor = new(0.55f, 0.13f, 0.12f);
    private static readonly float[] hours = [12, 19, 23.5f, 7];

    /// <summary>Filled from the model, so characters without one know how long an animation takes.</summary>
    public static Dictionary<StringName, double> AnimationLengths { get; } = [];

    [Export] private PackedScene characterScene = null!;
    [Export] private CharacterAtlas atlas = null!;
    [Export] private Node2D objects = null!;
    [Export] private Camera2D camera = null!;
    [Export] private DayNightCycle dayNight = null!;
    [Export] private Label performance = null!;
    [Export] private Label results = null!;
    [Export] private Control controls = null!;
    [Export] private Rect2 walkArea;

    private readonly List<LookTestCharacter> characters = [];
    private readonly List<double> frames = [];
    private SpriteSheet? allySheet;
    private SpriteSheet? enemySheet;
    private Drawing drawing = Drawing.LIVE;
    private double sinceDrawn;
    private double animating;
    private int hour;
    private bool measuring;

    public override void _Ready()
    {
        int cell = atlas.Add(out HumanModel? model);
        foreach (StringName name in new[] { LookTestCharacter.Idle, LookTestCharacter.Walk, LookTestCharacter.Swing })
        {
            AnimationLengths[name] = model!.LengthOf(name);
        }
        atlas.Remove(cell);

        LookTestCharacter player = AddCharacter(camera.Position, allyColor, true);
        player.Controlled = true;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        RenderingServer.ViewportSetMeasureRenderTime(atlas.GetViewportRid(), true);
        RenderingServer.ViewportSetMeasureRenderTime(atlas.ModelsRid, true);
    }

    public override void _Process(double delta)
    {
        camera.Position = characters[0].Position;
        if (measuring)
        {
            frames.Add(delta);
        }
        if (drawing is not (Drawing.LIVE or Drawing.LIVE_30))
        {
            return;
        }
        sinceDrawn += delta;
        if (drawing == Drawing.LIVE_30 && sinceDrawn < ReducedInterval)
        {
            return;
        }
        sinceDrawn = drawing == Drawing.LIVE_30 ? sinceDrawn % ReducedInterval : 0;
        long started = Stopwatch.GetTimestamp();
        foreach (LookTestCharacter character in characters)
        {
            character.UpdateModel();
        }
        animating += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        atlas.Redraw();
    }

    private LookTestCharacter AddCharacter(Vector2 position, Color color, bool armoured)
    {
        LookTestCharacter character = characterScene.Instantiate<LookTestCharacter>();
        character.Position = position;
        character.Area = walkArea;
        character.TeamColor = color;
        character.Armoured = armoured;
        objects.AddChild(character);
        characters.Add(character);
        Show(character);
        return character;
    }

    private void Show(LookTestCharacter character)
    {
        character.Visible = drawing != Drawing.NONE;
        if (drawing is Drawing.LIVE or Drawing.LIVE_30)
        {
            character.ShowFrom(atlas);
        }
        else if (drawing == Drawing.SHEET)
        {
            character.ShowFrom((character.TeamColor == allyColor ? allySheet : enemySheet)!, atlas.Detail);
        }
        else
        {
            character.Release();
        }
    }

    private async Task SwitchTo(Drawing method)
    {
        foreach (LookTestCharacter character in characters)
        {
            character.Release();
        }
        drawing = method;
        if (method == Drawing.SHEET && allySheet is null)
        {
            drawing = Drawing.NONE;
            allySheet = await SpriteSheet.Bake(atlas, allyColor, true);
            enemySheet = await SpriteSheet.Bake(atlas, enemyColor, false);
            drawing = method;
        }
        characters.ForEach(Show);
    }

    private void NextHourPressed()
    {
        hour = (hour + 1) % hours.Length;
        dayNight.Time = hours[hour] * SecondsPerHour;
    }

    private void ArmourPressed() => characters[0].Armoured = !characters[0].Armoured;

    private void AttackPressed() => characters[0].Attack();

    private void CrowdToggled(bool on)
    {
        if (on)
        {
            Vector2 centre = characters[0].Position;
            while (characters.Count < CrowdSize)
            {
                bool ally = characters.Count % 2 == 0;
                Vector2 offset = new((float)GD.RandRange(-330.0, 330.0), (float)GD.RandRange(-170.0, 170.0));
                LookTestCharacter added = AddCharacter((centre + offset).Clamp(walkArea.Position, walkArea.End), ally ? allyColor : enemyColor, ally);
                // Keeps the crowd on the screen, so every character is drawn while measuring.
                added.Area = new Rect2(centre - new Vector2(360, 190), new Vector2(720, 380)).Intersection(walkArea);
            }
            return;
        }
        foreach (LookTestCharacter character in characters.Skip(1))
        {
            character.Release();
            character.QueueFree();
        }
        characters.RemoveRange(1, characters.Count - 1);
    }

    private async void SheetToggled(bool on) => await SwitchTo(on ? Drawing.SHEET : Drawing.LIVE);

    private async void SmoothToggled(bool on)
    {
        atlas.Detail = on ? SmoothDetail : 1;
        allySheet = enemySheet = null;
        await SwitchTo(drawing);
    }

    private void UpdatePerformance() => performance.Text = string.Create(CultureInfo.InvariantCulture, $"{Engine.GetFramesPerSecond():0} FPS");

    /// <summary>Measures every method twice, the second time in reverse, so a warming phone doesn't favour one.</summary>
    private async void MeasurePressed()
    {
        controls.Hide();
        CrowdToggled(true);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Drawing[] order = [Drawing.LIVE, Drawing.LIVE_30, Drawing.SHEET, Drawing.NONE];
        List<string> lines = [];
        foreach (Drawing method in order.Concat(order.Reverse()))
        {
            await SwitchTo(method);
            await Wait(SettleSeconds);
            lines.Add($"{method}: {await Measure()}");
            results.Text = string.Join('\n', lines);
            GD.Print("LOOKTEST ", lines[^1]);
        }
        GD.Print("LOOKTEST sheet bytes ", allySheet!.Texture.GetImage().GetData().Length);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled);
        await SwitchTo(Drawing.LIVE);
        controls.Show();
    }

    private async Task<string> Measure()
    {
        Rid main = GetViewport().GetViewportRid(), shared = atlas.GetViewportRid(), models = atlas.ModelsRid;
        double cpu = 0, gpu = 0;
        int samples = 0;
        frames.Clear();
        animating = 0;
        measuring = true;
        for (ulong end = Time.GetTicksMsec() + (ulong)(MeasureSeconds * 1000); Time.GetTicksMsec() < end; samples++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            // An atlas that isn't drawn this frame keeps its last time, so count it by how often it is drawn.
            double share = drawing switch { Drawing.LIVE => 1, Drawing.LIVE_30 => Math.Min(1, GetProcessDeltaTime() / ReducedInterval), _ => 0 };
            cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(main) + share * (RenderingServer.ViewportGetMeasuredRenderTimeCpu(shared) + RenderingServer.ViewportGetMeasuredRenderTimeCpu(models));
            gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(main) + share * (RenderingServer.ViewportGetMeasuredRenderTimeGpu(shared) + RenderingServer.ViewportGetMeasuredRenderTimeGpu(models));
        }
        measuring = false;
        frames.Sort();
        double slowest = frames.TakeLast(Math.Max(1, frames.Count / 100)).Average();
        double textures = Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1_000_000;
        return string.Create(CultureInfo.InvariantCulture,
            $"{1 / frames.Average():0} FPS, slowest 1% {1 / slowest:0}, animation {animating / samples:0.00} ms, draw CPU {cpu / samples:0.00} ms, GPU {gpu / samples:0.00} ms, textures {textures:0} MB");
    }

    private SignalAwaiter Wait(double seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}

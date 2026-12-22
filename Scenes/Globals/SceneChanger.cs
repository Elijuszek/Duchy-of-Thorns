using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Autoload that changes scenes behind a <see cref="LoadingScreen"/>. The next scene loads on a background
/// thread, so the loading screen keeps moving. A game then appears in large pixels that get sharp.
/// </summary>
public partial class SceneChanger : Node
{
	/// <summary>The autoloaded instance. Set before any scene node's _Ready runs.</summary>
	public static SceneChanger Instance { get; private set; } = null!;

	/// <summary>
	/// Frames the new scene is drawn behind the loading screen before it shows. The first ones are slow,
	/// because the graphics card gets its textures and shaders ready.
	/// </summary>
	private const int SettleFrames = 6;
	/// <summary>How long the music of the previous scene takes to fade away, once the new one shows.</summary>
	private const float MusicFadeSeconds = 6;

	private string? loadingPath;
	/// <summary>False while the loading screen is not covering the screen yet; the scene is only swapped when it is covered.</summary>
	private bool readyToSwap;
	/// <summary>Counts down after the swap.</summary>
	private int framesToSettle;
	private LoadingScreen? loadingScreen;
	private WorldStart? pendingWorldStart;
	private readonly Godot.Collections.Array progress = [];
	/// <summary>Taken from the scene that is left, so it goes on while the next one loads.</summary>
	private readonly List<AudioStreamPlayer> lingeringMusic = [];

	public override void _EnterTree()
	{
		Instance = this;
		// Scene changes are requested from pause menus, so this must run while the tree is paused.
		ProcessMode = ProcessModeEnum.Always;
	}

	// Godot turns processing on for scripts with _Process when they become ready; it is only needed during a change.
	public override void _Ready() => SetProcess(false);

	/// <summary>True while a scene change is in progress; further requests are ignored.</summary>
	public bool IsChanging => loadingScreen is not null;

	/// <summary>
	/// Shows the loading screen, loads <paramref name="path"/> in the background and switches to it.
	/// A World scene starts as <paramref name="worldStart"/> (a new game when null).
	/// </summary>
	public void ChangeScene(string path, WorldStart? worldStart = null)
	{
		if (IsChanging)
		{
			return;
		}
		Error error = ResourceLoader.LoadThreadedRequest(path);
		if (error != Error.Ok)
		{
			GD.PushError($"Can't load scene {path}: {error}");
			return;
		}
		loadingPath = path;
		pendingWorldStart = worldStart;
		readyToSwap = false;
		// Loaded now instead of kept, so its pictures don't take memory during the game.
		loadingScreen = ResourceLoader.Load<PackedScene>(ScenePaths.LoadingScreen).Instantiate<LoadingScreen>();
		loadingScreen.ScreenCovered += () => readyToSwap = true;
		GetTree().Root.AddChild(loadingScreen);
		SetProcess(true);
	}

	/// <summary>
	/// Starts loading the saved game. Returns false, and changes nothing, when there is
	/// no save this version can load.
	/// </summary>
	public bool LoadSavedGame()
	{
		SaveFile? save = SaveSystem.Read();
		if (save is null)
		{
			return false;
		}
		ChangeScene(save.World.Map, new WorldStart.FromSave(save));
		return true;
	}

	/// <summary>Called by a World in _Ready: how it should start. A new game unless a scene change said otherwise.</summary>
	public WorldStart TakeWorldStart()
	{
		WorldStart start = pendingWorldStart ?? new WorldStart.NewGame();
		pendingWorldStart = null;
		return start;
	}

	public override void _Process(double delta)
	{
		if (loadingScreen is null)
		{
			return;
		}
		if (loadingPath is null)
		{
			framesToSettle--;
			if (framesToSettle <= 0 && loadingScreen.IsBarFull)
			{
				Reveal();
			}
			return;
		}

		ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(loadingPath, progress);
		if (status == ResourceLoader.ThreadLoadStatus.InProgress)
		{
			loadingScreen.Progress = progress[0].AsDouble();
			return;
		}
		loadingScreen.Progress = 1;
		if (readyToSwap)
		{
			Swap(loadingPath, status);
		}
	}

	private void Swap(string path, ResourceLoader.ThreadLoadStatus status)
	{
		loadingPath = null;
		framesToSettle = SettleFrames;
		if (status == ResourceLoader.ThreadLoadStatus.Loaded && ResourceLoader.LoadThreadedGet(path) is PackedScene scene)
		{
			KeepMusic();
			// The new scene waits, so no battle starts before the player can see it.
			GetTree().Paused = true;
			GetTree().ChangeSceneToPacked(scene);
		}
		else
		{
			GD.PushError($"Can't load scene {path}: {status}");
			pendingWorldStart = null;
		}
	}

	/// <summary>Takes over the music of the scene that is about to be removed: every player in the group <see cref="Groups.LingeringMusic"/>.</summary>
	private void KeepMusic()
	{
		foreach (AudioStreamPlayer music in GetTree().GetNodesInGroup(Groups.LingeringMusic).OfType<AudioStreamPlayer>())
		{
			if (!music.Playing)
			{
				continue;
			}
			// Leaving the scene stops it.
			float position = music.GetPlaybackPosition();
			music.Autoplay = false;
			music.RemoveFromGroup(Groups.LingeringMusic);
			music.Reparent(this);
			music.Play(position);
			lingeringMusic.Add(music);
		}
	}

	private void FadeMusic()
	{
		foreach (AudioStreamPlayer music in lingeringMusic)
		{
			Tween tween = music.CreateTween();
			tween.TweenProperty(music, "volume_linear", 0.0f, MusicFadeSeconds);
			tween.TweenCallback(Callable.From(music.QueueFree));
		}
		lingeringMusic.Clear();
	}

	private void Reveal()
	{
		FadeMusic();
		// Also when loading failed: the menu that asked for it had paused the game.
		GetTree().Paused = false;
		if (GetTree().CurrentScene is World)
		{
			// Below the loading screen, so that fades away to large pixels.
			GetTree().Root.AddChild(ResourceLoader.Load<PackedScene>(ScenePaths.PixelationTransition).Instantiate());
		}
		loadingScreen?.Leave();
		loadingScreen = null;
		SetProcess(false);
	}
}

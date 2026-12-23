using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Autoload that changes scenes behind a <see cref="LoadingScreen"/>. The next scene loads on a background
/// thread, so the loading screen keeps moving. A map also makes everybody in it before the loading screen
/// goes away. It then appears in large pixels that get sharp.
/// The previous scene is gone before the next one starts: a phone has too little memory for both.
/// </summary>
public partial class SceneChanger : Node
{
	/// <summary>The autoloaded instance. Set before any scene node's _Ready runs.</summary>
	public static SceneChanger Instance { get; private set; } = null!;

	/// <summary>What happens behind the loading screen, in this order.</summary>
	private enum Step
	{
		LOAD,
		UNLOAD,
		PREPARE,
		SETTLE,
	}

	/// <summary>Frames without a scene. The graphics card only gives back the memory of the previous one after a few.</summary>
	private const int UnloadFrames = 4;
	/// <summary>
	/// Frames the new scene is drawn behind the loading screen before it shows. The first ones are slow,
	/// because the graphics card gets its textures and shaders ready.
	/// </summary>
	private const int SettleFrames = 6;
	/// <summary>How long a new map can work in each frame to get ready. Short enough for the loading screen to keep moving.</summary>
	private const int PrepareMilliseconds = 8;
	/// <summary>How full the bar is when the scene is loaded. The rest is for what a map still makes after that.</summary>
	private const double LoadedProgress = 0.8;
	/// <summary>How long the music of the previous scene takes to fade away, once the new one shows.</summary>
	private const float MusicFadeSeconds = 6;

	private Step step;
	private string loadingPath = "";
	/// <summary>False while the loading screen is not covering the screen yet; the scene is only swapped when it is covered.</summary>
	private bool readyToSwap;
	/// <summary>Loaded, but not started yet.</summary>
	private PackedScene? nextScene;
	/// <summary>Counts down in the steps that only wait.</summary>
	private int framesLeft;
	/// <summary>The most things that the new map still had to make.</summary>
	private int mostToPrepare;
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

	public override void _Ready()
	{
		// Godot turns processing on for scripts with _Process when they become ready; it is only needed during a change.
		SetProcess(false);
		CodePreparer.Start();
	}

	public override void _ExitTree() => CodePreparer.Stop();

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
		mostToPrepare = 1;
		step = Step.LOAD;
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
		switch (step)
		{
			case Step.LOAD:
				loadingScreen.Progress = Load();
				break;
			case Step.UNLOAD:
				if (--framesLeft <= 0)
				{
					GetTree().ChangeSceneToPacked(nextScene);
					nextScene = null;
					step = Step.PREPARE;
				}
				break;
			case Step.PREPARE:
				loadingScreen.Progress = Prepare();
				break;
			case Step.SETTLE:
				if (--framesLeft <= 0 && loadingScreen.IsBarFull)
				{
					Reveal();
				}
				break;
		}
	}

	/// <summary>Waits for the next scene, and until the previous one is covered, which then goes away. Returns how full the bar is.</summary>
	private double Load()
	{
		ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(loadingPath, progress);
		if (status == ResourceLoader.ThreadLoadStatus.InProgress)
		{
			return progress[0].AsDouble() * LoadedProgress;
		}
		if (!readyToSwap)
		{
			return LoadedProgress;
		}
		nextScene = status == ResourceLoader.ThreadLoadStatus.Loaded ? ResourceLoader.LoadThreadedGet(loadingPath) as PackedScene : null;
		if (nextScene is null)
		{
			GD.PushError($"Can't load scene {loadingPath}: {status}");
			pendingWorldStart = null;
			step = Step.SETTLE;
			return 1;
		}
		KeepMusic();
		GetTree().UnloadCurrentScene();
		// The next scene waits, so no battle starts before the player can see it.
		GetTree().Paused = true;
		// Or the pictures of the previous scene stay in memory until C# happens to clean up.
		GC.Collect();
		framesLeft = UnloadFrames;
		step = Step.UNLOAD;
		return LoadedProgress;
	}

	/// <summary>Lets a new map make some of what it needs. Returns how full the bar is.</summary>
	private double Prepare()
	{
		if (GetTree().CurrentScene is World world)
		{
			ulong start = Time.GetTicksMsec();
			while (world.PrepareNext() is int left and > 0)
			{
				mostToPrepare = Math.Max(mostToPrepare, left);
				if (Time.GetTicksMsec() - start >= PrepareMilliseconds)
				{
					return Mathf.Lerp(1, LoadedProgress, (double)left / mostToPrepare);
				}
			}
			world.PrepareFirstPicture();
		}
		// C# cleans up now and then, which holds up the game for a moment. Nobody sees that here, and then a battle can start without it.
		GC.Collect();
		framesLeft = SettleFrames;
		step = Step.SETTLE;
		return 1;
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

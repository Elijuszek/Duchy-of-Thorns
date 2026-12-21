namespace DuchyOfThorns;

/// <summary>
/// Autoload that changes scenes. The next scene loads on a background thread, so the
/// current scene (or the transition) keeps animating instead of the screen freezing.
/// </summary>
public partial class SceneChanger : Node
{
	/// <summary>The autoloaded instance. Set before any scene node's _Ready runs.</summary>
	public static SceneChanger Instance { get; private set; } = null!;

	/// <summary>Transition speed for changes between the title screen and the game.</summary>
	public const float MenuTransitionSpeed = 1.5f;

	// A script autoload has no scene to assign exports in, so it loads by uid.
	private readonly PackedScene transitionScene = ResourceLoader.Load<PackedScene>(ScenePaths.PixelationTransition);
	private string? loadingPath;
	/// <summary>False while a transition is still covering the screen; the scene is only swapped when it is covered.</summary>
	private bool readyToSwap;
	private PixelationTransition? transition;
	private WorldStart? pendingWorldStart;

	public override void _EnterTree()
	{
		Instance = this;
		// Scene changes are requested from pause menus, so this must run while the tree is paused.
		ProcessMode = ProcessModeEnum.Always;
	}

	// Godot turns processing on for scripts with _Process when they become ready; it is only needed during a change.
	public override void _Ready() => SetProcess(false);

	/// <summary>True while a scene change is in progress; further requests are ignored.</summary>
	public bool IsChanging => loadingPath is not null;

	/// <summary>
	/// Loads <paramref name="path"/> in the background and switches to it.
	/// A World scene starts as <paramref name="worldStart"/> (a new game when null).
	/// With a <paramref name="transitionSpeed"/> above 0 the pixelation transition covers the change.
	/// </summary>
	public void ChangeScene(string path, WorldStart? worldStart = null, float transitionSpeed = 0)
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
		readyToSwap = transitionSpeed <= 0;
		if (!readyToSwap)
		{
			transition = transitionScene.Instantiate<PixelationTransition>();
			transition.ScreenCovered += () => readyToSwap = true;
			GetTree().Root.AddChild(transition);
			transition.PlayInOut(transitionSpeed);
		}
		SetProcess(true);
	}

	/// <summary>
	/// Starts loading the saved game. Returns false, and changes nothing, when there is
	/// no save this version can load.
	/// </summary>
	public bool LoadSavedGame(float transitionSpeed = 0)
	{
		SaveFile? save = SaveSystem.Read();
		if (save is null)
		{
			return false;
		}
		ChangeScene(save.World.ScenePath, new WorldStart.FromSave(save.World), transitionSpeed);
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
		if (loadingPath is null || !readyToSwap)
		{
			return;
		}
		ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(loadingPath);
		if (status == ResourceLoader.ThreadLoadStatus.InProgress)
		{
			return;
		}

		string path = loadingPath;
		loadingPath = null;
		SetProcess(false);
		if (status == ResourceLoader.ThreadLoadStatus.Loaded && ResourceLoader.LoadThreadedGet(path) is PackedScene scene)
		{
			// Menus pause the game; the old scene stays paused while the new one loads, and the new one starts unpaused.
			GetTree().Paused = false;
			GetTree().ChangeSceneToPacked(scene);
		}
		else
		{
			GD.PushError($"Can't load scene {path}: {status}");
			pendingWorldStart = null;
		}
		transition?.Reveal();
		transition = null;
	}
}

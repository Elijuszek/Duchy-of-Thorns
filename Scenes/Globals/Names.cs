namespace DuchyOfThorns;

// Passing a string literal to a Godot API that takes a StringName creates a new StringName
// on every call. These are used every frame, so they are created once here.

/// <summary>Animation names of the world and UI AnimationPlayers. Those of characters are in <see cref="CharacterAnimations"/>.</summary>
public static class AnimationNames
{
    public static readonly StringName DayNightCycle = "DayNightCycle";
    public static readonly StringName PixelateInOut = "PixelateInOut";
    public static readonly StringName HealthFlash = "HealthFlash";
}

/// <summary>Input map actions from the project settings.</summary>
public static class InputActions
{
    public static readonly StringName Left = "LEFT";
    public static readonly StringName Right = "RIGHT";
    public static readonly StringName Up = "UP";
    public static readonly StringName Down = "DOWN";
    public static readonly StringName AimLeft = "AIM_LEFT";
    public static readonly StringName AimRight = "AIM_RIGHT";
    public static readonly StringName AimUp = "AIM_UP";
    public static readonly StringName AimDown = "AIM_DOWN";
}

/// <summary>Scenes loaded by path. Uids keep working when a scene file is moved or renamed.</summary>
public static class ScenePaths
{
    public const string TitleScreen = "uid://d00f7s8w5in73";
    public const string DefendWorld = "uid://cmr2iieop7qy0";
    public const string DebugMenu = "res://Scenes/UI/Debug/DebugMenu.tscn";
    public const string PixelationTransition = "uid://ci0vgh7ujaxm2";
}

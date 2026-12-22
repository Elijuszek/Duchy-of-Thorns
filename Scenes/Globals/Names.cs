namespace DuchyOfThorns;

// Passing a string literal to a Godot API that takes a StringName creates a new StringName
// on every call. These are used every frame, so they are created once here.

/// <summary>Animation names shared by the actor, weapon and world AnimationPlayers.</summary>
public static class AnimationNames
{
    public static readonly StringName Idle = "Idle";
    public static readonly StringName Walk = "Walk";
    public static readonly StringName Walking = "Walking";
    public static readonly StringName Attack = "Attack";
    public static readonly StringName Death = "Death";
    public static readonly StringName Punch = "Punch";
    public static readonly StringName ShootingBow = "ShootingBow";
    public static readonly StringName SwordSwing = "SwordSwing";
    public static readonly StringName SpearAttack = "SpearAttack";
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

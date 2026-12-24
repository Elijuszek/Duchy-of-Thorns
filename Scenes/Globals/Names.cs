namespace DuchyOfThorns;

// Passing a string literal to a Godot API that takes a StringName creates a new StringName
// on every call. These are used every frame, so they are created once here.

/// <summary>Animation names of the world and UI AnimationPlayers. Those of characters are in <see cref="CharacterAnimations"/>.</summary>
public static class AnimationNames
{
    public static readonly StringName DayNightCycle = "DayNightCycle";
    public static readonly StringName LoadingLeave = "Leave";
    public static readonly StringName HealthFlash = "HealthFlash";
    public static readonly StringName ManaFlash = "ManaFlash";
    public static readonly StringName Build = "Build";
    public static readonly StringName Notice = "Notice";
    public static readonly StringName Learned = "Learned";
}

/// <summary>Groups of nodes that code looks for.</summary>
public static class Groups
{
    /// <summary>Music that plays on while another scene loads, and fades away once that shows.</summary>
    public static readonly StringName LingeringMusic = "LingeringMusic";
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
    // The rest is for keyboard and mouse only; on a touch screen the buttons do this.
    public static readonly StringName Attack = "ATTACK";
    public static readonly StringName Cancel = "CANCEL";
    public static readonly StringName[] Skills = ["SKILL_1", "SKILL_2", "SKILL_3", "SKILL_4"];
    public static readonly StringName Block = "BLOCK";
    public static readonly StringName Potion = "POTION";
    public static readonly StringName ManaPotion = "MANA_POTION";
    /// <summary>To whoever is next to the player.</summary>
    public static readonly StringName Talk = "TALK";
    /// <summary>To the next weapon.</summary>
    public static readonly StringName SwapWeapon = "SWAP_WEAPON";
    public static readonly StringName PreviousWeapon = "PREVIOUS_WEAPON";
    public static readonly StringName Pause = "PAUSE";
    public static readonly StringName SkillTree = "SKILL_TREE";
    public static readonly StringName Inventory = "INVENTORY";
    public static readonly StringName Map = "MAP";
    public static readonly StringName Quests = "QUESTS";
    /// <summary>In the order of <see cref="BookPageType"/>.</summary>
    public static readonly StringName[] BookPages = [Inventory, SkillTree, Map, Quests];
    /// <summary>Closes what is open. Use <see cref="GoesBack"/>, because the pause key does that too.</summary>
    public static readonly StringName Back = "BACK";

    public static bool GoesBack(InputEvent @event) => @event.IsActionPressed(Back) || @event.IsActionPressed(Pause);

    /// <summary>The page of the book that a key belongs to; null for every other input.</summary>
    public static BookPageType? PageOf(InputEvent @event)
    {
        int index = Array.FindIndex(BookPages, action => @event.IsActionPressed(action));
        return index < 0 ? null : (BookPageType)index;
    }
}

/// <summary>Scenes loaded by path. Uids keep working when a scene file is moved or renamed.</summary>
public static class ScenePaths
{
    public const string TitleScreen = "uid://d00f7s8w5in73";
    public const string DefendWorld = "uid://cmr2iieop7qy0";
    public const string DebugMenu = "res://Scenes/UI/Debug/DebugMenu.tscn";
    public const string LoadingScreen = "res://Scenes/UI/Transitions/LoadingScreen.tscn";
    public const string PixelationTransition = "uid://ci0vgh7ujaxm2";
}

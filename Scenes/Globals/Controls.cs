using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Autoload that knows whether the player uses the touch screen or keyboard and mouse, which can change at any
/// moment, and keeps the keys the player has chosen.
/// </summary>
public partial class Controls : Node
{
    private const string Section = "Controls";
    private const string KeyPrefix = "key:";
    private const string MousePrefix = "mouse:";
    /// <summary>As the device of an action: input from any device counts.</summary>
    private const int AllDevices = -1;

    /// <summary>What the player can change. An action can have a second key, which stays as it is.</summary>
    private static readonly StringName[] rebindable =
    [
        InputActions.Up, InputActions.Down, InputActions.Left, InputActions.Right,
        InputActions.Attack, InputActions.Cancel, InputActions.Block, .. InputActions.Skills,
        InputActions.Potion, InputActions.ManaPotion, InputActions.SwapWeapon, InputActions.Talk,
        InputActions.Inventory, InputActions.SkillTree, InputActions.Pause,
    ];

    /// <summary>Raised when the player switches between touch and keyboard, and when a key is changed.</summary>
    public static event Action? Changed;

    /// <summary>True while the player uses the touch screen; false for keyboard and mouse.</summary>
    public static bool UsesTouch { get; private set; }

    public override void _EnterTree()
    {
        // Menus pause the game, and the player can switch there too.
        ProcessMode = ProcessModeEnum.Always;
        UsesTouch = OS.HasFeature("mobile");
        LoadKeys();
    }

    public override void _Input(InputEvent @event)
    {
        // Godot also makes touches from the mouse and mouse events from touches.
        if (@event.Device == InputEvent.DeviceIdEmulation)
        {
            return;
        }
        bool? touch = @event switch
        {
            InputEventScreenTouch or InputEventScreenDrag => true,
            // Phones send volume and back buttons as keys.
            InputEventKey key => key.PhysicalKeycode is Key.None or Key.Back or Key.Volumeup or Key.Volumedown or Key.Volumemute ? null : false,
            InputEventMouse => false,
            _ => null,
        };
        if (touch is bool uses && uses != UsesTouch)
        {
            UsesTouch = uses;
            Changed?.Invoke();
        }
    }

    /// <summary>The name of the key or mouse button of an action, on the player's own keyboard layout.</summary>
    public static string NameOf(StringName action) => MainInput(action) switch
    {
        // Phones can't tell the layout, and log an error when asked.
        InputEventKey key => OS.GetKeycodeString(OS.HasFeature("mobile") ? key.PhysicalKeycode : DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode)),
        InputEventMouseButton { ButtonIndex: MouseButton.Left } => "Left mouse",
        InputEventMouseButton { ButtonIndex: MouseButton.Right } => "Right mouse",
        InputEventMouseButton { ButtonIndex: MouseButton.Middle } => "Middle mouse",
        InputEventMouseButton button => $"Mouse {(int)button.ButtonIndex}",
        _ => "",
    };

    /// <summary>
    /// Gives an action another key or mouse button, and saves it. When another action has that one, they swap.
    /// Returns false for input that can't be used.
    /// </summary>
    public static bool Rebind(StringName action, InputEvent input)
    {
        if (Describe(input) is not string wanted || Read(wanted) is not InputEvent chosen)
        {
            return false;
        }
        InputEvent? old = MainInput(action);
        foreach (StringName other in rebindable)
        {
            if (other == action)
            {
                continue;
            }
            Godot.Collections.Array<InputEvent> inputs = InputMap.ActionGetEvents(other);
            for (int i = 0; i < inputs.Count; i++)
            {
                if (Describe(inputs[i]) != wanted)
                {
                    continue;
                }
                if (i == 0 && old is not null)
                {
                    SetMainInput(other, old);
                }
                else
                {
                    InputMap.ActionEraseEvent(other, inputs[i]);
                }
            }
        }
        SetMainInput(action, chosen);
        SaveKeys();
        Changed?.Invoke();
        return true;
    }

    public static void ResetKeys()
    {
        InputMap.LoadFromProjectSettings();
        SaveKeys();
        Changed?.Invoke();
    }

    private static InputEvent? MainInput(StringName action) => InputMap.ActionGetEvents(action).FirstOrDefault();

    /// <summary>Replaces the first input of an action and keeps the others.</summary>
    private static void SetMainInput(StringName action, InputEvent input)
    {
        IEnumerable<InputEvent> others = InputMap.ActionGetEvents(action).Skip(1).Where(other => Describe(other) != Describe(input)).ToArray();
        InputMap.ActionEraseEvents(action);
        InputMap.ActionAddEvent(action, input);
        foreach (InputEvent other in others)
        {
            InputMap.ActionAddEvent(action, other);
        }
    }

    /// <summary>How an input is written in the settings file; null for one that can't be a key.</summary>
    private static string? Describe(InputEvent input) => input switch
    {
        InputEventKey { PhysicalKeycode: not Key.None } key => KeyPrefix + (long)key.PhysicalKeycode,
        InputEventMouseButton button => MousePrefix + (long)button.ButtonIndex,
        _ => null,
    };

    private static InputEvent? Read(string text)
    {
        if (text.StartsWith(KeyPrefix, StringComparison.Ordinal) && long.TryParse(text[KeyPrefix.Length..], CultureInfo.InvariantCulture, out long key))
        {
            return new InputEventKey { PhysicalKeycode = (Key)key, Device = AllDevices };
        }
        if (text.StartsWith(MousePrefix, StringComparison.Ordinal) && long.TryParse(text[MousePrefix.Length..], CultureInfo.InvariantCulture, out long button))
        {
            return new InputEventMouseButton { ButtonIndex = (MouseButton)button, Device = AllDevices };
        }
        return null;
    }

    private static void SaveKeys()
    {
        using var config = new ConfigFile();
        // The file also has the volumes. It may not exist yet.
        config.Load(SettingsScreen.SettingsPath);
        foreach (StringName action in rebindable)
        {
            if (MainInput(action) is InputEvent input && Describe(input) is string text)
            {
                config.SetValue(Section, action, text);
            }
        }
        config.Save(SettingsScreen.SettingsPath);
    }

    private static void LoadKeys()
    {
        using var config = new ConfigFile();
        if (config.Load(SettingsScreen.SettingsPath) != Error.Ok)
        {
            return;
        }
        foreach (StringName action in rebindable)
        {
            if (config.HasSectionKey(Section, action) && Read(config.GetValue(Section, action).AsString()) is InputEvent input)
            {
                SetMainInput(action, input);
            }
        }
        // An action that is newer than the saved keys can have a key that the player already uses for something else.
        foreach (StringName action in rebindable)
        {
            if (!config.HasSectionKey(Section, action) && MainInput(action) is InputEvent unsaved
                && rebindable.Any(other => config.HasSectionKey(Section, other) && MainInput(other) is InputEvent main && Describe(main) == Describe(unsaved)))
            {
                InputMap.ActionEraseEvent(action, unsaved);
            }
        }
        // Only the first keys are saved, so the second ones that were taken by another action are back.
        foreach (StringName action in rebindable)
        {
            foreach (InputEvent second in InputMap.ActionGetEvents(action).Skip(1))
            {
                if (rebindable.Any(other => other != action && MainInput(other) is InputEvent main && Describe(main) == Describe(second)))
                {
                    InputMap.ActionEraseEvent(action, second);
                }
            }
        }
    }
}

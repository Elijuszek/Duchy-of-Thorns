namespace DuchyOfThorns;

/// <summary>
/// Shows the key of an action. After pressing it, the next key becomes the new one, or the next mouse button
/// that is pressed on it. Escape or a click elsewhere leaves it as it was.
/// </summary>
public partial class KeyButton : Button
{
    [Export] private StringName action = "";
    private bool listening;

    public override void _Ready()
    {
        SetProcessInput(false);
        Controls.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Controls.Changed -= Refresh;

    private void Refresh() => Text = listening ? "Press a key" : Controls.NameOf(action);

    private void OnPressed() => Listen(true);

    private void Listen(bool value)
    {
        listening = value;
        SetProcessInput(value);
        Refresh();
    }

    /// <summary>Only runs while listening. The input goes no further, so it doesn't press anything.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event.Device == InputEvent.DeviceIdEmulation || !@event.IsPressed() || @event is not (InputEventKey or InputEventMouseButton))
        {
            return;
        }
        if (@event is InputEventMouseButton && !new Rect2(Vector2.Zero, Size).HasPoint(((InputEventMouseButton)MakeInputLocal(@event)).Position))
        {
            // Not handled, so what is clicked still works.
            Listen(false);
            return;
        }
        GetViewport().SetInputAsHandled();
        if (@event is InputEventKey { PhysicalKeycode: Key.Escape } && action != InputActions.Pause)
        {
            Listen(false);
            return;
        }
        if (!IsVisibleInTree() || Controls.Rebind(action, @event))
        {
            Listen(false);
        }
    }
}

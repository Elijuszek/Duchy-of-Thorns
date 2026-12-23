namespace DuchyOfThorns;

/// <summary>
/// Lets the player choose the class of a new game. It is part of the title screen.
/// </summary>
public partial class ClassScreen : CanvasLayer
{
    [Signal] public delegate void ClassChosenEventHandler(int type);

    [Export] private AudioStreamPlayer click = null!;

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && InputActions.GoesBack(@event))
        {
            GetViewport().SetInputAsHandled();
            click.Play();
            Hide();
        }
    }

    private void OnCardChosen(int type)
    {
        Hide();
        EmitSignalClassChosen(type);
    }
}

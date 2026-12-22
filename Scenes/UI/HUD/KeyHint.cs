namespace DuchyOfThorns;

/// <summary>
/// Shows the key of an action on its button while the player uses keyboard and mouse.
/// </summary>
public partial class KeyHint : Label
{
    /// <summary>Empty for a button without a key.</summary>
    [Export] public StringName Action { get; set; } = "";

    public override void _Ready()
    {
        Controls.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Controls.Changed -= Refresh;

    private void Refresh()
    {
        Visible = !Controls.UsesTouch && !Action.IsEmpty;
        if (Visible)
        {
            Text = Controls.NameOf(Action);
        }
    }
}

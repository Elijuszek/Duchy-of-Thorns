namespace DuchyOfThorns;

/// <summary>
/// One class on the <see cref="ClassScreen"/>.
/// </summary>
public partial class ClassCard : PanelContainer
{
    [Signal] public delegate void ChosenEventHandler(int type);

    [Export] private ClassInfo info = null!;
    [Export] private TextureRect icon = null!;
    [Export] private Label nameLabel = null!;
    [Export] private Label descriptionLabel = null!;

    public override void _Ready()
    {
        icon.Texture = info.Icon;
        nameLabel.Text = info.Name;
        descriptionLabel.Text = info.Description;
    }

    private void ChooseButtonPressed() => EmitSignalChosen((int)info.Type);
}

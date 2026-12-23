namespace DuchyOfThorns;

/// <summary>
/// Somebody who buys and sells, inside a building of their own. What they sell depends on how good that is.
/// </summary>
public partial class Trader : Actor
{
    [Export] public BuildingPlot Home { get; private set; } = null!;
    [Export] private TroopLook look = null!;
    [Export] private Label nameLabel = null!;

    public ShopInfo Shop => Home.Info.Shop!;
    /// <summary>True while the player is in the same room.</summary>
    public bool CanTalk => Home.Building is EnterableBuilding { HasPlayer: true };

    public override void _Ready()
    {
        base._Ready();
        nameLabel.Text = Shop.Name;
        character.TeamColor = look.TeamColor;
        character.Look = look.Create();
        Home.Changed += MoveIn;
        MoveIn();
    }

    public override void _ExitTree() => Home.Changed -= MoveIn;

    private void MoveIn()
    {
        Visible = Home.Building is EnterableBuilding;
        if (Home.Building is EnterableBuilding building)
        {
            GlobalPosition = building.TraderSpot;
        }
    }

    /// <summary>Above the head, for who comes near.</summary>
    public void ShowName(bool shown) => nameLabel.Visible = shown;
}

namespace DuchyOfThorns;

/// <summary>
/// Shows the keys and lets the player change them. It is part of the settings screen.
/// </summary>
public partial class ControlsScreen : CanvasLayer
{
    private void ResetButtonPressed() => Controls.ResetKeys();
}

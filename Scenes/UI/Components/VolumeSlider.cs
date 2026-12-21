namespace DuchyOfThorns;

/// <summary>
/// A slider that sets the volume of one audio bus.
/// </summary>
public partial class VolumeSlider : HSlider
{
    [Export] private string busName = null!;
    private int busIndex;

    public override void _Ready()
    {
        busIndex = AudioServer.GetBusIndex(busName);
        Value = Mathf.DbToLinear(AudioServer.GetBusVolumeDb(busIndex));
    }

    private void OnValueChanged(float value) => AudioServer.SetBusVolumeDb(busIndex, Mathf.LinearToDb(value));
}

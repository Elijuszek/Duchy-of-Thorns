namespace DuchyOfThorns;

/// <summary>
/// The number of arrows, in a colour that warns when only a few are left.
/// </summary>
public partial class AmmoLabel : Label
{
    // In the theme.
    private static readonly StringName normal = "NumberLabel";
    private static readonly StringName few = "FewLabel";
    private static readonly StringName veryFew = "VeryFewLabel";

    private int count;

    public int Count
    {
        get => count;
        set
        {
            if (count == value)
            {
                return;
            }
            count = value;
            Text = count.ToString(CultureInfo.InvariantCulture);
            ThemeTypeVariation = count <= Quiver.VeryFew ? veryFew : count <= Quiver.Few ? few : normal;
        }
    }

    public override void _Ready()
    {
        // The text in the scene is only an example.
        Text = "0";
        ThemeTypeVariation = veryFew;
    }
}

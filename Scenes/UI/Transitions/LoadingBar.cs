namespace DuchyOfThorns;

/// <summary>
/// A bar in the colours of a painting, with an emblem that rides on its end.
/// </summary>
public partial class LoadingBar : ColorRect
{
    private static readonly StringName valueName = "value";
    private static readonly StringName marginName = "margin";

    [Export] private TextureRect emblem = null!;

    private ShaderMaterial shader = null!;
    private float margin;

    /// <summary>How full it is, from 0 to 1.</summary>
    public float Value
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            Show(value);
        }
    }

    public override void _Ready()
    {
        shader = (ShaderMaterial)Material;
        margin = (float)shader.GetShaderParameter(marginName);
        Show(Value);
    }

    public void Dress(Painting painting)
    {
        shader.SetShaderParameter("low", painting.BarLow);
        shader.SetShaderParameter("high", painting.BarHigh);
        shader.SetShaderParameter("flow", painting.BarFlow);
        shader.SetShaderParameter("bolts", painting.BarBolts);
        emblem.Texture = painting.Emblem;
    }

    private void Show(float value)
    {
        shader.SetShaderParameter(valueName, value);
        emblem.Position = new Vector2(Mathf.Lerp(margin, Size.X - margin, value), Size.Y / 2) - emblem.Size / 2;
    }
}

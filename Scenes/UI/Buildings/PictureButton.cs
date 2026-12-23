namespace DuchyOfThorns;

/// <summary>
/// A small picture of something that an upgrade gives, such as troops or goods. It does nothing when pressed: an
/// <see cref="InfoPopup"/> explains it.
/// </summary>
public partial class PictureButton : Button
{
    [Export] private TextureRect picture = null!;
    [Export] private Label corner = null!;

    /// <param name="text">In the corner, such as how many there are.</param>
    public void Display(Texture2D? icon, string text = "")
    {
        picture.Texture = icon;
        corner.Text = text;
    }
}

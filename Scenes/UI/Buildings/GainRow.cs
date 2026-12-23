namespace DuchyOfThorns;

/// <summary>
/// One kind of things that an upgrade gives, as small pictures behind a name. It is hidden while it has none.
/// </summary>
public partial class GainRow : HBoxContainer
{
    [Export] private Container pictures = null!;
    [Export] private PackedScene buttonScene = null!;

    public void Clear()
    {
        foreach (Node picture in pictures.GetChildren())
        {
            picture.QueueFree();
        }
        Hide();
    }

    /// <param name="text">In the corner of the picture.</param>
    public void Add(InfoPopup popup, Texture2D? icon, string text, Func<InfoContent> content)
    {
        PictureButton button = buttonScene.Instantiate<PictureButton>();
        pictures.AddChild(button);
        button.Display(icon, text);
        popup.Attach(button, content);
        Show();
    }
}

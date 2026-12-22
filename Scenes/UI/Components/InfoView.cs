namespace DuchyOfThorns;

/// <summary>
/// Shows an <see cref="InfoContent"/>, inside an <see cref="InfoPopup"/> or a question.
/// </summary>
public partial class InfoView : VBoxContainer
{
    [Export] private TextureRect icon = null!;
    [Export] private Label title = null!;
    [Export] private Label subtitle = null!;
    [Export] private Label description = null!;
    [Export] private Control table = null!;
    [Export] private Label names = null!;
    [Export] private Label now = null!;
    [Export] private Label next = null!;
    [Export] private Label cost = null!;
    [Export] private Label missing = null!;

    public void Fill(InfoContent content)
    {
        icon.Texture = content.Icon;
        icon.Visible = content.Icon is not null;
        title.Text = content.Title;
        SetText(subtitle, content.Subtitle);
        SetText(description, content.Description);
        table.Visible = content.Rows.Count > 0;
        names.Text = string.Join('\n', content.Rows.Select(row => row.Name).Prepend(""));
        now.Text = string.Join('\n', content.Rows.Select(row => row.Now).Prepend(content.NowTitle));
        next.Text = string.Join('\n', content.Rows.Select(row => row.Next).Prepend(content.NextTitle));
        now.Visible = content.NowTitle.Length > 0;
        next.Visible = content.NextTitle.Length > 0;
        SetText(cost, content.Cost.Length > 0 ? $"Costs {content.Cost}" : "");
        SetText(missing, content.Missing.Count > 0 ? $"Needs {string.Join(", ", content.Missing)}" : "");
    }

    private static void SetText(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }
}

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
    [Export] private Control nextColumn = null!;
    [Export] private Label next = null!;
    /// <summary>Lies over the other, with only the numbers that are worse.</summary>
    [Export] private Label nextWorse = null!;
    /// <summary>The same for the title of the column and the numbers that don't change.</summary>
    [Export] private Label nextSame = null!;
    [Export] private Label cost = null!;
    [Export] private CanvasItem price = null!;
    [Export] private Label priceLabel = null!;
    /// <summary>Instead of the other, when the player has too little gold.</summary>
    [Export] private Label priceTooHigh = null!;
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
        next.Text = string.Join('\n', content.Rows.Select(row => row.Worse || row.IsSame ? "" : row.Next).Prepend(""));
        nextWorse.Text = string.Join('\n', content.Rows.Select(row => row.Worse ? row.Next : "").Prepend(""));
        nextSame.Text = string.Join('\n', content.Rows.Select(row => row.IsSame ? row.Next : "").Prepend(content.NextTitle));
        now.Visible = content.NowTitle.Length > 0;
        nextColumn.Visible = content.NextTitle.Length > 0;
        SetText(cost, content.Cost.Length > 0 ? $"Costs {content.Cost}" : "");
        price.Visible = content.Price > 0;
        string gold = content.Price.ToString(CultureInfo.InvariantCulture);
        SetText(priceLabel, content.CanPay ? gold : "");
        SetText(priceTooHigh, content.CanPay ? "" : gold);
        SetText(missing, content.Missing.Count > 0 ? $"Needs {string.Join(", ", content.Missing)}" : "");
    }

    private static void SetText(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }
}

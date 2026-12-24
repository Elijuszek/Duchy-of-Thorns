namespace DuchyOfThorns;

/// <summary>Something the player can do with an item. It is told how many the player chose.</summary>
public sealed record ItemAnswer(string Text, Action<int> Do, bool Enabled = true);

/// <summary>
/// Shows an item with everything that can be done with it, and lets the player choose how many when there can be more than one.
/// There is always a way back, also when nothing can be done yet.
/// </summary>
public partial class ItemQuestion : CanvasLayer
{
    [Export] private InfoView view = null!;
    /// <summary>The most answers there can be.</summary>
    [Export] private Button[] buttons = [];
    [Export] private CanvasItem amount = null!;
    [Export] private Slider slider = null!;
    [Export] private Label countLabel = null!;
    [Export] private Label totalLabel = null!;

    private ItemAnswer[] answers = [];
    private int price;
    private int size;

    public void Ask(InfoContent content, params ItemAnswer[] answers) => Ask(content, 1, 1, answers);

    /// <param name="most">The end of the slider.</param>
    /// <param name="size">How many there are in one, such as the arrows in a bundle.</param>
    public void Ask(InfoContent content, int most, int size, params ItemAnswer[] answers)
    {
        this.answers = answers;
        this.size = size;
        price = content.Price;
        amount.Visible = most > 1;
        // The total is next to the slider then.
        view.Fill(amount.Visible ? content with { Price = 0 } : content);
        slider.MaxValue = Math.Max(most, 1);
        slider.Value = 1;
        ShowAmount();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].Visible = i < answers.Length;
            if (i < answers.Length)
            {
                buttons[i].Text = answers[i].Text;
                buttons[i].Disabled = !answers[i].Enabled;
            }
        }
        Show();
    }

    private void ShowAmount()
    {
        int count = (int)slider.Value;
        countLabel.Text = (count * size).ToString(CultureInfo.InvariantCulture);
        totalLabel.Text = (count * price).ToString(CultureInfo.InvariantCulture);
    }

    private void SliderChanged(double value) => ShowAmount();

    /// <summary>It closes first, so an answer can ask something else.</summary>
    private void AnswerPressed(int index)
    {
        Hide();
        answers[index].Do((int)slider.Value);
    }
}

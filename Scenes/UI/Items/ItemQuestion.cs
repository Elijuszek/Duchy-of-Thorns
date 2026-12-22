namespace DuchyOfThorns;

/// <summary>Something the player can do with an item.</summary>
public sealed record ItemAnswer(string Text, Action Do, bool Enabled = true);

/// <summary>
/// Shows an item with everything that can be done with it.
/// </summary>
public partial class ItemQuestion : CanvasLayer
{
    [Export] private InfoView view = null!;
    /// <summary>The most answers there can be.</summary>
    [Export] private Button[] buttons = [];

    private ItemAnswer[] answers = [];

    public void Ask(InfoContent content, params ItemAnswer[] answers)
    {
        this.answers = answers;
        view.Fill(content);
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

    /// <summary>It closes first, so an answer can ask something else.</summary>
    private void AnswerPressed(int index)
    {
        Hide();
        answers[index].Do();
    }
}

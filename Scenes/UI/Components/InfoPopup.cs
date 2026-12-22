namespace DuchyOfThorns;

/// <summary>
/// Explains something with an icon: what it does now and at the next level, what it costs and what is still needed.
/// One popup serves a whole screen. Call <see cref="Attach"/> for everything it should explain; it then opens
/// when the mouse is over that, or when a finger holds it, and closes when they leave. Holding never presses a button.
/// </summary>
public partial class InfoPopup : Control
{
    [Export] private Control panel = null!;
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
    [Export] private Timer holdTimer = null!;

    /// <summary>A finger that moves further than this, in pixels, isn't holding.</summary>
    private const float HoldDistance = 14;
    /// <summary>Between the popup and what it explains, and to the edges of the screen.</summary>
    private const float Gap = 14;

    private Control? target;
    private Func<InfoContent>? getContent;
    private int finger;
    private Vector2 holdStart;

    /// <summary>True while it is open because a finger holds something.</summary>
    public bool IsHeld { get; private set; }

    public override void _Ready()
    {
        SetProcess(false);
        Controls.Changed += Close;
    }

    public override void _ExitTree() => Controls.Changed -= Close;

    /// <summary>Explains <paramref name="control"/> with this popup. The content is asked for each time it opens.</summary>
    public void Attach(Control control, Func<InfoContent> content)
    {
        control.MouseEntered += () =>
        {
            if (!Controls.UsesTouch)
            {
                Open(control, content);
            }
        };
        control.MouseExited += () =>
        {
            if (target == control && !Controls.UsesTouch)
            {
                Close();
            }
        };
        control.GuiInput += @event => FollowFinger(control, content, @event);
    }

    /// <summary>Shows the newest numbers when it is open, such as after buying what it explains.</summary>
    public void Refresh()
    {
        if (Visible)
        {
            Fill(getContent!());
        }
    }

    public void Close()
    {
        holdTimer.Stop();
        IsHeld = false;
        target = null;
        SetProcess(false);
        Hide();
    }

    /// <summary>Positions in the event are those of the control, which can be scaled.</summary>
    private void FollowFinger(Control control, Func<InfoContent> content, InputEvent @event)
    {
        // Godot also makes touches from the mouse.
        if (@event.Device == InputEvent.DeviceIdEmulation)
        {
            return;
        }
        switch (@event)
        {
            case InputEventScreenTouch { Pressed: true } touch when touch.Index == 0:
                Close();
                finger = touch.Index;
                target = control;
                getContent = content;
                holdStart = control.GetGlobalTransform() * touch.Position;
                holdTimer.Start();
                break;
            case InputEventScreenTouch { Pressed: true }:
                // A second finger zooms.
                Close();
                break;
            case InputEventScreenTouch touch when touch.Index == finger && target == control:
                Close();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click when target == control:
                // The mouse has opened it already, but holding the button is still not a click.
                if (click.Pressed)
                {
                    holdTimer.Start();
                }
                else
                {
                    holdTimer.Stop();
                }
                break;
            case InputEventScreenDrag drag when !IsHeld && drag.Index == finger && holdStart.DistanceTo(control.GetGlobalTransform() * drag.Position) > HoldDistance:
                holdTimer.Stop();
                break;
        }
    }

    private void HoldTimerTimeout()
    {
        if (!IsInstanceValid(target) || !target!.IsVisibleInTree())
        {
            return;
        }
        // As when a list starts to scroll: a button forgets that it was pressed.
        target.Notification((int)NotificationScrollBegin);
        if (!Controls.UsesTouch)
        {
            return;
        }
        IsHeld = true;
        Open(target, getContent!);
    }

    private void Open(Control control, Func<InfoContent> content)
    {
        target = control;
        getContent = content;
        Fill(content());
        Show();
        SetProcess(true);
        Place();
    }

    private void Fill(InfoContent content)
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
        panel.ResetSize();
    }

    private static void SetText(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }

    /// <summary>What it explains can move, and the size is only known after the text is laid out.</summary>
    public override void _Process(double delta) => Place();

    /// <summary>Next to what it explains, on the side with the most room, and not lower: below is the hand.</summary>
    private void Place()
    {
        if (!IsInstanceValid(target) || !target!.IsVisibleInTree())
        {
            Close();
            return;
        }
        Rect2 about = target.GetGlobalRect();
        // Shrinks again when a wrapped text needed fewer lines than was thought.
        if (panel.Size.Y > panel.GetCombinedMinimumSize().Y)
        {
            panel.ResetSize();
        }
        Vector2 size = panel.Size;
        bool toTheLeft = about.GetCenter().X > Size.X / 2;
        Vector2 place = new(toTheLeft ? about.Position.X - Gap - size.X : about.End.X + Gap, about.End.Y - size.Y);
        panel.GlobalPosition = place.Clamp(Vector2.One * Gap, (Size - size - Vector2.One * Gap).Max(Vector2.One * Gap)).Round();
    }
}

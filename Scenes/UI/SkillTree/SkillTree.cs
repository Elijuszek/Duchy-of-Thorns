using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// All skills on a round map that can be moved with one finger, the mouse or the walking keys, and zoomed with two fingers or the wheel.
/// The skills are placed in the editor; the lines between them follow from <see cref="SkillInfo.Requires"/>.
/// </summary>
public partial class SkillTree : Control
{
    /// <summary>What moves and zooms. Its origin is the middle of the tree.</summary>
    [Export] private Control map = null!;
    /// <summary>Behind the stars, but moves and zooms with the map.</summary>
    [Export] private Control sky = null!;
    /// <summary>Tiles of stars that move less than the map, so they seem further away. The first is the furthest.</summary>
    [Export] private Control[] stars = [];
    [Export] private Node2D links = null!;
    [Export] private PackedScene linkScene = null!;
    /// <summary>Lies over the right side of the tree, so what is looked at is in the middle of the rest.</summary>
    [Export] private Control? covered;
    /// <summary>From the middle to the edge, in pixels.</summary>
    [Export] private float radius = 1640;
    [Export] private float startZoom = 0.62f;
    [Export] private float maxZoom = 1.6f;
    /// <summary>With the keys, in pixels of the screen per second.</summary>
    [Export] private float keySpeed = 900;

    /// <summary>Moving less than this, in pixels, is still a tap.</summary>
    private const float DragDistance = 14;
    /// <summary>How much of the movement of the map the first layer of stars has. The second has twice as much.</summary>
    private const float StarMovement = 0.12f;
    private const float StarTile = 512;
    /// <summary>The first skill of a class is at the edge. This part of that distance shows what follows it too.</summary>
    private const float StartDistance = 0.82f;
    private const float WheelStep = 1.15f;

    /// <summary>Raised when a skill is tapped or clicked, but not when it is held or dragged.</summary>
    public event Action<SkillInfo>? SkillPressed;

    private InfoPopup popup = null!;
    private SkillNode[] nodes = [];
    private readonly List<SkillLink> shownLinks = [];
    /// <summary>Where each finger is, by its index. The mouse has a number of its own.</summary>
    private readonly Dictionary<int, Vector2> pointers = [];
    private const int MousePointer = -1;
    private Vector2 dragStart;
    private bool dragging;
    /// <summary>The place in the tree that is in the middle of what is shown.</summary>
    private Vector2 center;
    private float zoom;

    public override void _Ready()
    {
        nodes = [.. FindChildren("*", nameof(TextureButton), owned: false).OfType<SkillNode>()];
        Dictionary<SkillInfo, SkillNode> places = nodes.ToDictionary(node => node.Skill);
        foreach (SkillNode node in nodes)
        {
            node.Pressed += () => SkillPressed?.Invoke(node.Skill);
            foreach (SkillInfo required in node.Skill.Requires)
            {
                SkillLink link = linkScene.Instantiate<SkillLink>();
                links.AddChild(link);
                link.Connect(places[required], node);
                shownLinks.Add(link);
            }
        }
        zoom = startZoom;
        UpdateView();
    }

    /// <summary>The walking keys, so a controller works too once its stick is one of their inputs.</summary>
    public override void _Process(double delta)
    {
        Vector2 way = Input.GetVector(InputActions.Left, InputActions.Right, InputActions.Up, InputActions.Down);
        if (way == Vector2.Zero)
        {
            return;
        }
        if (popup.Visible)
        {
            popup.Close();
        }
        center += way * (float)(keySpeed * delta) / zoom;
        UpdateView();
    }

    /// <summary>Looks at the place where the skills of a class begin.</summary>
    public void LookAtStart(SkillBranch branch)
    {
        center = nodes.First(node => node.Skill.Branch == branch && node.Skill.Requires.Length == 0).Center * StartDistance;
        UpdateView();
    }

    /// <summary>Lets the popup explain every skill. It tells nothing when that is null. It isn't inside the tree, which cuts off what goes over its edge.</summary>
    public void Explain(InfoPopup popup, Func<SkillInfo, InfoContent?> describe)
    {
        this.popup = popup;
        foreach (SkillNode node in nodes)
        {
            popup.Attach(node, () => describe(node.Skill));
        }
    }

    public void ShowState(SkillBook book)
    {
        foreach (SkillNode node in nodes)
        {
            node.ShowState(book.LevelOf(node.Skill), book.CanLearn(node.Skill), book.IsRevealed(node.Skill));
        }
        foreach (SkillLink link in shownLinks)
        {
            link.ShowState(book);
        }
        popup.Refresh();
    }

    /// <summary>Also gets what happens on the skills, because they pass it on. Godot makes touches of the mouse and the other way around; those are left out.</summary>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event.Device == InputEvent.DeviceIdEmulation)
        {
            return;
        }
        switch (@event)
        {
            case InputEventScreenTouch touch:
                Press(touch.Index, touch.Position, touch.Pressed);
                break;
            case InputEventScreenDrag drag:
                Drag(drag.Index, drag.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click:
                Press(MousePointer, click.Position, click.Pressed);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } wheel:
                Zoom(WheelStep, wheel.Position, wheel.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } wheel:
                Zoom(1 / WheelStep, wheel.Position, wheel.Position);
                break;
            case InputEventMouseMotion motion when !motion.ButtonMask.HasFlag(MouseButtonMask.Left):
                // The release is missed when it happens in another window.
                pointers.Remove(MousePointer);
                break;
            case InputEventMouseMotion motion:
                Drag(MousePointer, motion.Position);
                break;
        }
    }

    private void Press(int pointer, Vector2 position, bool pressed)
    {
        if (!pressed)
        {
            pointers.Remove(pointer);
            return;
        }
        pointers[pointer] = position;
        if (pointers.Count == 1)
        {
            dragStart = position;
            dragging = false;
        }
        else
        {
            StartDragging();
        }
    }

    private void Drag(int pointer, Vector2 position)
    {
        // While a finger holds a skill to read about it, the tree stays where it is.
        if (!pointers.TryGetValue(pointer, out Vector2 before) || popup.IsHeld)
        {
            return;
        }
        if (!dragging)
        {
            if (position.DistanceTo(dragStart) < DragDistance)
            {
                return;
            }
            StartDragging();
        }
        if (pointers.Count == 1)
        {
            center -= (position - before) / zoom;
            UpdateView();
        }
        else
        {
            // The first other finger. More than two don't add anything.
            Vector2 other = pointers.First(entry => entry.Key != pointer).Value;
            float distance = Mathf.Max(before.DistanceTo(other), 1);
            Zoom(position.DistanceTo(other) / distance, (before + other) / 2, (position + other) / 2);
        }
        pointers[pointer] = position;
    }

    /// <summary>From now on it isn't a tap or a hold: the skill under the finger forgets that it was pressed.</summary>
    private void StartDragging()
    {
        dragging = true;
        popup.Close();
        map.PropagateNotification((int)NotificationScrollBegin);
    }

    /// <summary>Zooms so that the place in the tree under one point of the control ends up under another.</summary>
    private void Zoom(float factor, Vector2 from, Vector2 to)
    {
        Vector2 place = center + (from - Middle) / zoom;
        zoom = Mathf.Clamp(zoom * factor, MinZoom, maxZoom);
        center = place - (to - Middle) / zoom;
        UpdateView();
    }

    /// <summary>With this the whole tree fits.</summary>
    private float MinZoom => Mathf.Min(Mathf.Min(Middle.X, Middle.Y) / radius, startZoom);

    /// <summary>Of the part that nothing covers.</summary>
    private Vector2 Middle => new Vector2(Size.X - (covered?.Size.X ?? 0), Size.Y) / 2;

    /// <summary>Called too when its size changes.</summary>
    private void UpdateView()
    {
        center = center.LimitLength(radius);
        map.Scale = Vector2.One * zoom;
        map.Position = Middle - center * zoom;
        sky.Scale = map.Scale;
        sky.Position = map.Position;
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].Position = (-center * zoom * StarMovement * (i + 1)).PosMod(StarTile) - Vector2.One * StarTile;
        }
    }
}

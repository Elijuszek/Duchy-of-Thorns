namespace DuchyOfThorns;

/// <summary>
/// Class for receiving player movement or attack input.
/// The knob eases back to the centre when released; it only processes frames while doing that.
/// </summary>
public partial class Joystick : TouchScreenButton
{
	private const float Boundary = 540;
	private const float ReturnAcceleration = 20;
	private const float Threshold = 10;
	/// <summary>Below this distance from the centre (in local pixels) the knob counts as back at rest.</summary>
	private const float RestDistance = 0.5f;
	private static readonly Vector2 Radius = new(270, 270);

	public int OngoingDrag { get; private set; } = -1;
	private Sprite2D pad = null!;

	public override void _Ready()
	{
		pad = GetParent<Sprite2D>();
		SetProcess(false);
	}

	public override void _Process(double delta)
	{
		Vector2 toCentre = -Radius - Position;
		if (toCentre.Length() < RestDistance)
		{
			Position = -Radius;
			SetProcess(false);
			return;
		}
		Position += toCentre * ReturnAcceleration * (float)delta;
	}

	public override void _Input(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventScreenTouch { Pressed: true } touch:
				HandleInput(touch.Position, touch.Index);
				break;
			case InputEventScreenTouch touch when touch.Index == OngoingDrag:
				OngoingDrag = -1;
				SetProcess(true);
				break;
			case InputEventScreenDrag drag:
				HandleInput(drag.Position, drag.Index);
				break;
		}
	}

	private void HandleInput(Vector2 eventPosition, int index)
	{
		float distanceFromCentre = (eventPosition - pad.GlobalPosition).Length();
		if (distanceFromCentre <= Boundary * GlobalScale.X || index == OngoingDrag)
		{
			GlobalPosition = eventPosition - Radius * GlobalScale;
			if (GetButtonPosition().Length() > Boundary)
			{
				Position = GetButtonPosition().Normalized() * Boundary - Radius;
			}
			OngoingDrag = index;
			SetProcess(false);
		}
	}

	private Vector2 GetButtonPosition() => Position + Radius;

	public Vector2 GetValue() => GetButtonPosition().Length() > Threshold ? GetButtonPosition().Normalized() : Vector2.Zero;
}

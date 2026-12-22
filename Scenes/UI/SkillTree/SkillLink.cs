namespace DuchyOfThorns;

/// <summary>
/// The line from a skill to one that needs it. It curves around the middle of the tree, so the tree stays round.
/// </summary>
public partial class SkillLink : Node2D
{
    [Export] private Line2D[] lines = [];
    /// <summary>On top while the first skill is learned.</summary>
    [Export] private CanvasItem lit = null!;

    /// <summary>In pixels, between two points of the curve.</summary>
    private const float PointDistance = 16;

    private SkillInfo from = null!;
    private SkillInfo to = null!;

    public void Connect(SkillNode start, SkillNode end)
    {
        from = start.Skill;
        to = end.Skill;
        Modulate = end.GetParent<SkillBranchNodes>().Color;
        Vector2[] points = Curve(start.Center, end.Center);
        foreach (Line2D line in lines)
        {
            line.Points = points;
        }
    }

    public void ShowState(SkillBook book)
    {
        Visible = book.IsRevealed(from) && book.IsRevealed(to);
        lit.Visible = book.LevelOf(from) > 0;
    }

    private static Vector2[] Curve(Vector2 start, Vector2 end)
    {
        // The middle itself has no direction.
        float startAngle = start.Length() < 1 ? end.Angle() : start.Angle();
        float turn = Mathf.AngleDifference(startAngle, end.Angle());
        float length = Mathf.Abs(turn) * Mathf.Max(start.Length(), end.Length()) + Mathf.Abs(start.Length() - end.Length());
        int steps = Math.Max(Mathf.CeilToInt(length / PointDistance), 1);
        Vector2[] points = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float part = i / (float)steps;
            points[i] = Vector2.FromAngle(startAngle + turn * part) * Mathf.Lerp(start.Length(), end.Length(), part);
        }
        return points;
    }
}

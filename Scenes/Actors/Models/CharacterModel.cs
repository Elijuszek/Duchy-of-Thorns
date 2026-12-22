using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The 3D figure in one cell of the <see cref="CharacterRenderer"/>. It has no look or pose of its own:
/// the character that is shown in the cell gives it both.
/// </summary>
public partial class CharacterModel : Node3D
{
    private static readonly StringName teamColorParameter = "team_color";
    private static readonly StringName upperBodyLibrary = "Upper";
    /// <summary>The bones that follow the steps while the rest of the body attacks.</summary>
    private static readonly string[] stepBones = ["Hips", "Thigh", "Shin", "Foot"];
    private static readonly Dictionary<StringName, StringName> upperBodyNames = [];

    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private MeshInstance3D body = null!;

    private StringName? current;
    private double length;

    public Skin Skin => body.Skin;

    public void Dress(ArrayMesh mesh, Color teamColor)
    {
        body.Mesh = mesh;
        body.SetInstanceShaderParameter(teamColorParameter, teamColor);
    }

    /// <summary>Turns the figure to a direction on the screen.</summary>
    public void Face(Vector2 direction) =>
        // The ground is seen at an angle, so going up the screen is further than it looks.
        Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Y / CharacterRenderer.GroundScale), 0);

    /// <summary>Shows one moment of a clip, from 0 to 1. The caller keeps the time, so nothing runs on its own.</summary>
    public void Pose(StringName clip, float progress)
    {
        if (current != clip)
        {
            current = clip;
            animationPlayer.Play(clip);
            length = animationPlayer.CurrentAnimationLength;
        }
        // Just before the end: at the end the player would stop, and no longer listen to Seek.
        animationPlayer.Seek(Math.Min(progress, 0.999f) * length, true);
    }

    /// <summary>Like <see cref="Pose"/>, but leaves the hips and legs as they are.</summary>
    public void PoseUpperBody(StringName clip, float progress)
    {
        if (!upperBodyNames.TryGetValue(clip, out StringName? name))
        {
            name = $"{upperBodyLibrary}/{clip}";
            upperBodyNames[clip] = name;
        }
        Pose(name, progress);
    }

    /// <summary>Makes the clips for <see cref="PoseUpperBody"/>. Models share them.</summary>
    public AnimationLibrary CreateUpperBodyLibrary()
    {
        AnimationLibrary library = new();
        foreach (StringName name in animationPlayer.GetAnimationLibrary("").GetAnimationList())
        {
            Animation clip = (Animation)animationPlayer.GetAnimation(name).Duplicate();
            for (int track = clip.GetTrackCount() - 1; track >= 0; track--)
            {
                string bone = clip.TrackGetPath(track).GetConcatenatedSubNames();
                if (stepBones.Any(step => bone.StartsWith(step, StringComparison.Ordinal)))
                {
                    clip.RemoveTrack(track);
                }
            }
            library.AddAnimation(name, clip);
        }
        return library;
    }

    public void UseUpperBodyLibrary(AnimationLibrary library) => animationPlayer.AddAnimationLibrary(upperBodyLibrary, library);
}

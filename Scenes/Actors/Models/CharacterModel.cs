using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The 3D figure in one cell of the <see cref="CharacterRenderer"/>. It has no look or pose of its own:
/// the character that is shown in the cell gives it both.
/// </summary>
public partial class CharacterModel : Node3D
{
    private static readonly StringName teamColorParameter = "team_color";
    private static readonly StringName accentParameter = "accent";
    private static readonly StringName upperBodyLibrary = "Upper";
    private const string HipsName = "Hips";
    private const string ChestName = "Chest";
    /// <summary>The bones that follow the steps while the rest of the body attacks.</summary>
    private static readonly string[] stepBones = [HipsName, "Thigh", "Shin", "Foot"];
    /// <summary>How far the waist can twist, in radians. The legs turn the rest of the way below the hips.</summary>
    private const float MaxTwist = 1.2f;
    /// <summary>Seconds between the keys that are made for the chest.</summary>
    private const double ChestKeySeconds = 1 / 30.0;
    private static readonly Dictionary<StringName, StringName> upperBodyNames = [];

    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private MeshInstance3D body = null!;

    private Skeleton3D skeleton = null!;
    private int hips;
    private int chest;
    /// <summary>Where the chest is above the hips. A clip can move it aside, as for a bow.</summary>
    private Vector3 chestRest;
    private int[] thighs = [];
    private StringName? current;
    private double length;

    public Skin Skin => body.Skin;

    public override void _Ready()
    {
        skeleton = body.GetParent<Skeleton3D>();
        hips = skeleton.FindBone(HipsName);
        chest = skeleton.FindBone(ChestName);
        chestRest = skeleton.GetBoneRest(chest).Origin;
        thighs = [.. Enumerable.Range(0, skeleton.GetBoneCount()).Where(bone => skeleton.GetBoneName(bone).StartsWith("Thigh", StringComparison.Ordinal))];
    }

    /// <param name="accent">How clear the edge in the team colour is, from 0 to 1.</param>
    public void Dress(ArrayMesh mesh, Color teamColor, float accent = 0)
    {
        body.Mesh = mesh;
        body.SetInstanceShaderParameter(teamColorParameter, teamColor);
        body.SetInstanceShaderParameter(accentParameter, accent);
    }

    /// <summary>Turns the figure to a direction on the screen.</summary>
    public void Face(Vector2 direction) => Rotation = new Vector3(0, GroundAngle(direction), 0);

    /// <summary>The turn of a figure that faces a direction on the screen.</summary>
    public static float GroundAngle(Vector2 direction) =>
        // The ground is seen at an angle, so going up the screen is further than it looks.
        Mathf.Atan2(direction.X, direction.Y / CharacterRenderer.GroundScale);

    /// <summary>Shows one moment of a clip, from 0 to 1. The caller keeps the time, so nothing runs on its own.</summary>
    public void Pose(StringName clip, float progress)
    {
        if (current != clip)
        {
            current = clip;
            animationPlayer.Play(clip);
            length = animationPlayer.CurrentAnimationLength;
        }
        // Most clips don't move it, so they wouldn't bring it back either.
        skeleton.SetBonePosePosition(chest, chestRest);
        // Just before the end: at the end the player would stop, and no longer listen to Seek.
        animationPlayer.Seek(Math.Min(progress, 0.999f) * length, true);
    }

    /// <summary>
    /// Walks with one clip and does something else with the rest of the body. Everything above the hips is held exactly
    /// as in its own clip, whatever the legs do, so a weapon keeps pointing where it should.
    /// </summary>
    /// <param name="legsTurn">Radians between where the figure faces and where its legs go.</param>
    public void PoseWalking(StringName steps, float stepsProgress, float legsTurn, StringName clip, float progress)
    {
        Pose(steps, stepsProgress);
        PoseUpperBody(clip, progress);
        // CreateUpperBodyLibrary gave the chest its turn in the whole figure, instead of on top of the hips.
        Quaternion chestTurn = skeleton.GetBonePoseRotation(chest);
        float chestAngle = (chestTurn * Vector3.Back) is var ahead ? Mathf.Atan2(ahead.X, ahead.Z) : 0;
        float hipsTurn = chestAngle + Mathf.Clamp(Mathf.AngleDifference(chestAngle, legsTurn), -MaxTwist, MaxTwist);
        Quaternion hipsPose = new Quaternion(Vector3.Up, hipsTurn) * skeleton.GetBonePoseRotation(hips);
        skeleton.SetBonePoseRotation(hips, hipsPose);
        skeleton.SetBonePoseRotation(chest, hipsPose.Inverse() * chestTurn);
        skeleton.SetBonePosePosition(chest, chestRest + hipsPose.Inverse() * (skeleton.GetBonePosePosition(chest) - chestRest));
        float rest = Mathf.AngleDifference(hipsTurn, legsTurn);
        if (Mathf.Abs(rest) > 0.01f)
        {
            Quaternion turn = new((hipsPose.Inverse() * Vector3.Up).Normalized(), rest);
            foreach (int thigh in thighs)
            {
                skeleton.SetBonePoseRotation(thigh, turn * skeleton.GetBonePoseRotation(thigh));
            }
        }
    }

    private void PoseUpperBody(StringName clip, float progress)
    {
        if (!upperBodyNames.TryGetValue(clip, out StringName? name))
        {
            name = $"{upperBodyLibrary}/{clip}";
            upperBodyNames[clip] = name;
        }
        Pose(name, progress);
    }

    /// <summary>Makes the clips for <see cref="PoseWalking"/>. Models share them.</summary>
    public AnimationLibrary CreateUpperBodyLibrary()
    {
        AnimationLibrary library = new();
        foreach (StringName name in animationPlayer.GetAnimationLibrary("").GetAnimationList())
        {
            Animation clip = (Animation)animationPlayer.GetAnimation(name).Duplicate();
            FreeChest(clip, chestRest);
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

    /// <summary>Makes the turn and the place of the chest in a clip include the turn of the hips below it.</summary>
    private static void FreeChest(Animation clip, Vector3 chestRest)
    {
        int[] FindTracks(string bone, Animation.TrackType type) => [.. Enumerable.Range(0, clip.GetTrackCount())
            .Where(track => clip.TrackGetType(track) == type && clip.TrackGetPath(track).GetConcatenatedSubNames() == bone)];

        int hipsTrack = FindTracks(HipsName, Animation.TrackType.Rotation3D)[0];
        int chestTrack = FindTracks(ChestName, Animation.TrackType.Rotation3D)[0];
        foreach (int place in FindTracks(ChestName, Animation.TrackType.Position3D))
        {
            for (int key = 0; key < clip.TrackGetKeyCount(place); key++)
            {
                Vector3 aside = clip.TrackGetKeyValue(place, key).AsVector3() - chestRest;
                clip.TrackSetKeyValue(place, key, chestRest + clip.RotationTrackInterpolate(hipsTrack, clip.TrackGetKeyTime(place, key)) * aside);
            }
        }
        int freed = clip.AddTrack(Animation.TrackType.Rotation3D);
        clip.TrackSetPath(freed, clip.TrackGetPath(chestTrack));
        int last = Mathf.CeilToInt(clip.Length / ChestKeySeconds);
        for (int key = 0; key <= last; key++)
        {
            double time = Math.Min(key * ChestKeySeconds, clip.Length);
            clip.RotationTrackInsertKey(freed, time, clip.RotationTrackInterpolate(hipsTrack, time) * clip.RotationTrackInterpolate(chestTrack, time));
        }
        clip.RemoveTrack(chestTrack);
    }

    public void UseUpperBodyLibrary(AnimationLibrary library) => animationPlayer.AddAnimationLibrary(upperBodyLibrary, library);
}

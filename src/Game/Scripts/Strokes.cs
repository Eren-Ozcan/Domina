using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The authored strokes, read off the animations in <c>Art/Strokes</c>.
/// </summary>
/// <remarks>
/// Open <c>Bed/stroke_bench.tscn</c> in the editor to change one: its animation player holds the three clips and moves
/// a real figure. Each track is one field of <see cref="RigPose"/> by its name, and the method key
/// <see cref="LandKey"/> is the moment the blade connects.
/// </remarks>
internal static class Strokes
{
    /// <summary>The method key that marks the blow.</summary>
    public const string LandKey = "Land";

    /// <summary>How many poses a clip is read into; the animator goes straight between two of them.</summary>
    private const int Poses = 121;

    private static readonly Dictionary<StrokeKind, StrokeClip?> _read = [];

    /// <summary>The clip of one motion, or <c>null</c> when it cannot be read and the procedural swing must do.</summary>
    public static StrokeClip? Of(StrokeKind kind)
    {
        if (!_read.TryGetValue(kind, out StrokeClip? clip))
        {
            string path = $"res://Art/Strokes/{kind.ToString().ToLowerInvariant()}.tres";
            clip = ResourceLoader.Exists(path) && GD.Load<Animation>(path) is { } drawn ? Read(drawn) : null;
            if (clip is null)
            {
                GD.PushWarning($"The stroke {path} could not be read; the plain swing is drawn instead.");
            }

            _read[kind] = clip;
        }

        return clip;
    }

    /// <summary>Reads an animation into poses. <c>null</c> when nothing in it says where the blade lands.</summary>
    internal static StrokeClip? Read(Animation drawn)
    {
        double land = 0;
        Dictionary<string, int> tracks = [];
        for (int track = 0; track < drawn.GetTrackCount(); track++)
        {
            if (drawn.TrackGetType(track) == Animation.TrackType.Method)
            {
                for (int key = 0; key < drawn.TrackGetKeyCount(track); key++)
                {
                    if (drawn.MethodTrackGetName(track, key) == LandKey)
                    {
                        land = drawn.TrackGetKeyTime(track, key) / drawn.Length;
                    }
                }
            }
            else if (drawn.TrackGetType(track) == Animation.TrackType.Value)
            {
                tracks[drawn.TrackGetPath(track).GetConcatenatedSubNames()] = track;
            }
        }

        if (land is <= 0 or >= 1)
        {
            return null;
        }

        RigPose[] poses = new RigPose[Poses];
        for (int i = 0; i < Poses; i++)
        {
            double at = drawn.Length * i / (Poses - 1);
            float Bone(string name) =>
                tracks.TryGetValue(name, out int track) ? drawn.ValueTrackInterpolate(track, at).AsSingle() : 0;

            poses[i] = new RigPose
            {
                Visible = true,
                RootRotation = Bone(nameof(RigPose.RootRotation)),
                RootOffsetX = Bone(nameof(RigPose.RootOffsetX)),
                RootOffsetY = Bone(nameof(RigPose.RootOffsetY)),
                HipOffsetX = Bone(nameof(RigPose.HipOffsetX)),
                HipOffsetY = Bone(nameof(RigPose.HipOffsetY)),
                Torso = Bone(nameof(RigPose.Torso)),
                Head = Bone(nameof(RigPose.Head)),
                NearShoulder = Bone(nameof(RigPose.NearShoulder)),
                NearElbow = Bone(nameof(RigPose.NearElbow)),
                FarShoulder = Bone(nameof(RigPose.FarShoulder)),
                FarElbow = Bone(nameof(RigPose.FarElbow)),
                NearHip = Bone(nameof(RigPose.NearHip)),
                NearKnee = Bone(nameof(RigPose.NearKnee)),
                FarHip = Bone(nameof(RigPose.FarHip)),
                FarKnee = Bone(nameof(RigPose.FarKnee)),
                Weapon = Bone(nameof(RigPose.Weapon)),
            };
        }

        return new StrokeClip(poses, land);
    }
}

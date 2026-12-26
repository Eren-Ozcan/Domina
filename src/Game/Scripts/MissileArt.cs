using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>What is thrown and shot, drawn small: in the hand before it leaves and in the air after.</summary>
/// <remarks>Every one of them points forward, along the positive X, and hangs by the place it is held.</remarks>
internal static class MissileArt
{
    private const float Outline = 2.4f;

    /// <summary>A forged head: cooler and darker than the paper of the set, or it reads as a hole in it.</summary>
    private static readonly Color Steel = new(0.62f, 0.66f, 0.70f);

    /// <summary>The missile of a weapon in the throwing slot; the bow's is its arrow. <c>null</c> for anything else.</summary>
    public static Node2D? Of(ItemArtKind thrown) => thrown switch
    {
        ItemArtKind.Yumi => Shaft(back: 0, front: 100, thick: 3f, head: 13, feathers: true),
        ItemArtKind.ThrowingSpear => Shaft(back: -62, front: 62, thick: 5f, head: 24, feathers: false),
        ItemArtKind.Shuriken => Star(poisoned: false),
        ItemArtKind.PoisonedShuriken => Star(poisoned: true),
        _ => null,
    };

    /// <summary>How far ahead of the place it is held its point is.</summary>
    public static float PointOf(ItemArtKind thrown) => thrown switch
    {
        ItemArtKind.Yumi => 113,
        ItemArtKind.ThrowingSpear => 86,
        _ => 15,
    };

    /// <summary>Does it turn over itself in the air?</summary>
    public static bool Spins(ItemArtKind thrown) => thrown is ItemArtKind.Shuriken or ItemArtKind.PoisonedShuriken;

    private static Node2D Shaft(float back, float front, float thick, float head, bool feathers)
    {
        Node2D missile = new();
        Vector2[] line = [new(back, 0), new(front, 0)];
        missile.AddChild(new Line2D { Points = line, Width = thick + Outline, DefaultColor = SceneryInk.Sumi });
        missile.AddChild(new Line2D { Points = line, Width = thick, DefaultColor = SceneryInk.WoodLit });
        Shape(missile, Steel, [new(front - 2, -head * 0.36f), new(front + head, 0), new(front - 2, head * 0.36f)]);
        if (feathers)
        {
            Shape(missile, SceneryInk.Moon, [new(back + 3, -5), new(back + 20, -4), new(back + 25, 0), new(back + 20, 4), new(back + 3, 5), new(back + 7, 0)]);
        }

        return missile;
    }

    private static Node2D Star(bool poisoned)
    {
        Node2D missile = new();
        Vector2[] points = new Vector2[8];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = Vector2.FromAngle(Mathf.Pi * i / 4) * (i % 2 == 0 ? 15f : 5.5f);
        }

        Shape(missile, poisoned ? SceneryInk.PineLit : SceneryInk.TileLit, points);
        return missile;
    }

    private static void Shape(Node2D on, Color fill, Vector2[] points)
    {
        on.AddChild(new Polygon2D { Polygon = points, Color = fill });
        on.AddChild(new Line2D { Points = points, Closed = true, Width = Outline, DefaultColor = SceneryInk.Sumi, JointMode = Line2D.LineJointMode.Round });
    }
}

/// <summary>The long bow in a man's hand, held below its middle, with a string that follows the hand drawing it.</summary>
internal sealed partial class HeldBow : Node2D
{
    private static readonly Vector2 TopEnd = new(-30, -122);
    private static readonly Vector2 FootEnd = new(-26, 72);

    private readonly Line2D _string = new() { Width = 1.8f, DefaultColor = SceneryInk.Moon };

    public HeldBow()
    {
        Vector2[] stave = [TopEnd, new(-14, -108), new(0, -78), new(5, -44), new(0, -12), new(0, 12), new(5, 34), new(-4, 56), FootEnd];
        AddChild(_string);
        AddChild(new Line2D { Points = stave, Width = 9f, DefaultColor = SceneryInk.Sumi, JointMode = Line2D.LineJointMode.Round });
        AddChild(new Line2D { Points = stave, Width = 5f, DefaultColor = SceneryInk.Wood, JointMode = Line2D.LineJointMode.Round });
        AddChild(new Line2D { Points = [new(0, -12), new(0, 12)], Width = 8f, DefaultColor = SceneryInk.StrawLit });
        Pull(null);
    }

    /// <summary>Bends the string to the hand on it, or lets it go straight.</summary>
    /// <param name="hand">The drawing hand in the bow's own space; one ahead of the string is not on it.</param>
    public void Pull(Vector2? hand) =>
        _string.Points = hand is { } at && at.X < TopEnd.X ? [TopEnd, at, FootEnd] : [TopEnd, FootEnd];
}

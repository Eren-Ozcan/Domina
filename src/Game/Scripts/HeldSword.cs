using Godot;

namespace Domina.Game;

/// <summary>
/// A sword as it is held: the bound grip, the guard, the blade and its lit edge, cut for a hand's length on the screen.
/// </summary>
/// <remarks>
/// <para>
/// The sword was the one thing in a man's hand drawn thinner than the line round his sleeve, and on the ground of the
/// field it was a scratch. The rack's own print is no help here: it lies there with its scabbard, long and at rest.
/// This one is as long as the drawing it stands for, so a blade still ends where the fight has it end, and only as
/// broad as it takes to be seen.
/// </para>
/// <para>
/// In the rig's own points, the hand at the origin and the point down the bone. The edge is on the near side of a
/// blade held out in front, which is the side a cut is made with.
/// </para>
/// </remarks>
public static class HeldSword
{
    private static readonly Color Contour = new(0.055f, 0.045f, 0.035f);
    private static readonly Color Back = new(0.47f, 0.50f, 0.55f);
    private static readonly Color Edge = new(0.95f, 0.95f, 0.91f);
    private static readonly Color Bronze = new(0.72f, 0.55f, 0.27f);
    private static readonly Color Wrap = new(0.15f, 0.16f, 0.23f);
    private static readonly Color Skin = new(0.84f, 0.78f, 0.65f);
    private static readonly Color Wood = new(0.62f, 0.45f, 0.28f);
    private static readonly Color Poison = new(0.42f, 0.66f, 0.45f);

    /// <summary>Hangs the one-handed sword on a joint.</summary>
    public static void Katana(Node2D at, float stature)
    {
        Node2D sword = On(at, stature);
        Cut(sword, Contour, Scenery.Points(-7.2f, 4, 6.8f, 4, 7.6f, 34, 12.6f, 66, 13.4f, 77.5f, 3.4f, 68.5f, -3.8f, 40, -7.2f, 20));
        Cut(sword, Back, Scenery.Points(-4.6f, 6, 4.2f, 6, 5.0f, 34, 10.0f, 66, 10.8f, 73, 4.4f, 66, -1.4f, 40, -4.6f, 20));
        Cut(sword, Edge, Scenery.Points(-4.6f, 6, -0.4f, 6, 0.6f, 34, 6.4f, 63, 10.8f, 73, 4.4f, 66, -1.4f, 40, -4.6f, 20));

        Grip(sword, -19, 5, Wrap, Skin);
        Cut(sword, Contour, Scenery.Points(-11.5f, 1.4f, 11.5f, 1.4f, 11.5f, 9.4f, -11.5f, 9.4f));
        Cut(sword, Bronze, Scenery.Points(-9, 3.7f, 9, 3.7f, 9, 7.1f, -9, 7.1f));
    }

    /// <summary>Hangs the short one on a joint: plain wood, a collar where the other has a guard.</summary>
    public static void Tanto(Node2D at, float stature, bool poisoned)
    {
        Node2D sword = On(at, stature);
        Cut(sword, Contour, Scenery.Points(-6.6f, 3, 6.4f, 3, 7.0f, 26, 6.6f, 45.5f, -2.4f, 35, -6.6f, 22));
        Cut(sword, Back, Scenery.Points(-4.1f, 5, 3.9f, 5, 4.5f, 26, 4.4f, 39.5f, -0.4f, 33, -4.1f, 21));
        Cut(sword, poisoned ? Poison : Edge, Scenery.Points(-4.1f, 5, 0.2f, 5, 0.8f, 25, 4.4f, 39.5f, -0.4f, 33, -4.1f, 21));

        Grip(sword, -14, 4, Wood, Wrap);
        Cut(sword, Contour, Scenery.Points(-8, 1.2f, 8, 1.2f, 8, 7.6f, -8, 7.6f));
        Cut(sword, Bronze, Scenery.Points(-5.7f, 3.3f, 5.7f, 3.3f, 5.7f, 5.6f, -5.7f, 5.6f));
    }

    private static void Grip(Node2D sword, float butt, float guard, Color wrap, Color between)
    {
        Cut(sword, Contour, Scenery.Points(-6.4f, butt - 2, 6.4f, butt - 2, 6.4f, guard, -6.4f, guard));
        Cut(sword, wrap, Scenery.Points(-4.1f, butt + 0.4f, 4.1f, butt + 0.4f, 4.1f, guard, -4.1f, guard));

        for (float y = butt + 4.6f; y < guard - 1; y += 6.6f)
        {
            Cut(sword, between, Scenery.Points(-3.1f, y, 0, y - 2.4f, 3.1f, y, 0, y + 2.4f));
        }
    }

    private static Node2D On(Node2D at, float stature)
    {
        ArgumentNullException.ThrowIfNull(at);
        Node2D sword = new() { Scale = Vector2.One * stature };
        at.AddChild(sword);
        return sword;
    }

    private static void Cut(Node2D sword, Color colour, Vector2[] outline) =>
        sword.AddChild(new Polygon2D { Polygon = outline, Color = colour, Antialiased = true });
}

using Godot;

namespace Domina.Game;

/// <summary>
/// Something that has come off a man, on its way to the ground and lying there: a plate that broke, a severed limb.
/// </summary>
/// <remarks>
/// <para>
/// Drawing only: the core knows nothing of it and nobody can pick it up. The way it goes is worked out when it leaves
/// him, from what it is and nothing else, so the same fight drops it on the same spot.
/// </para>
/// <para>
/// It is a node of the field, so it stands still with the fight, and it lies where a dropped weapon lies: on the
/// ground, under every man's feet and over the rings.
/// </para>
/// </remarks>
public sealed partial class FallenPiece : Node2D
{
    /// <summary>The draw order of what lies on the ground.</summary>
    public const int OnTheGround = BattleArena.SetZ + 3;

    private const float Gravity = 1150f;

    /// <summary>How flat a thing lying on the ground is drawn: the ground is seen from low down.</summary>
    private const float Flat = 0.62f;

    /// <summary>The one small hop it takes where it lands, and how long that lasts.</summary>
    private const float Hop = 9f;

    private const float HopSeconds = 0.16f;

    private static readonly Color Blood = new(0.36f, 0.045f, 0.04f);

    /// <summary>What is on the ground stands back from the men, like the dead do.</summary>
    private static readonly Color Lying = new(0.80f, 0.78f, 0.76f);

    private readonly Node2D _turning = new();

    private Vector2 _off;
    private float _lift;
    private float _turn;
    private float _takes;
    private float _size;
    private float _age;
    private Vector2? _bleeds;
    private Polygon2D? _pool;

    /// <summary>What else settles on the way down, told how far it has come (0-1): an elbow, a knee.</summary>
    public Action<float>? Settle { get; set; }

    /// <summary>Drops a drawing off a man, from where it is on him to the ground at his feet.</summary>
    /// <param name="man">The man it comes off; the piece is left beside him, among what is on the field.</param>
    /// <param name="piece">The drawing, or the joint that carries several. It is taken from him.</param>
    /// <param name="middle">What it turns about, in the piece's own points.</param>
    /// <param name="along">Which way it is long, in the piece's own points: that way ends level on the ground.</param>
    /// <param name="aside">How far from his feet it comes down: ahead of him, or behind him when it is negative.</param>
    /// <param name="nearer">How far in front of his feet, toward the eye.</param>
    /// <param name="bleeds">Where blood comes from it on the ground, in the piece's own points.</param>
    public static FallenPiece Drop(
        Node2D man,
        Node2D piece,
        Vector2 middle,
        Vector2 along,
        float aside,
        float nearer,
        Vector2? bleeds = null)
    {
        ArgumentNullException.ThrowIfNull(man);
        ArgumentNullException.ThrowIfNull(piece);

        Node field = man.GetParent();
        Transform2D placed = (field is Node2D under ? under.GlobalTransform.AffineInverse() : Transform2D.Identity) * piece.GlobalTransform;
        Vector2 at = placed * middle;
        float size = Mathf.Abs(man.Scale.Y);
        Vector2 ground = new(at.X + (aside * man.Scale.X), man.Position.Y + (nearer * size));

        FallenPiece fallen = new()
        {
            Position = ground,
            ZIndex = Mathf.Min(man.ZIndex + 5, (int)RenderingServer.CanvasItemZMax),
            _off = at - ground,
            _lift = 34f * size,
            _size = size,
        };

        // Up a little and then down: the time until it is at the ground.
        float speed = Mathf.Sqrt(2 * Gravity * size * fallen._lift);
        float high = Mathf.Max(0, -fallen._off.Y) + fallen._lift;
        fallen._takes = (speed / (Gravity * size)) + Mathf.Sqrt(2 * high / (Gravity * size));

        // Level at the end, after half a turn at least, over the way it is going.
        float now = (placed.BasisXform(along)).Angle();
        float level = Mathf.Wrap(-now, -Mathf.Pi / 2, Mathf.Pi / 2);
        float way = aside * man.Scale.X < 0 ? -1 : 1;
        fallen._turn = level + (way * Mathf.Pi);

        piece.GetParent().RemoveChild(piece);
        field.AddChild(fallen);
        fallen.AddChild(fallen._turning);
        fallen._turning.Position = fallen._off;
        fallen._turning.AddChild(piece);
        piece.Transform = placed.Translated(-at);
        piece.ZIndex = 1;
        fallen._bleeds = bleeds is { } wound ? piece.Transform * wound : null;
        return fallen;
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        float t = Mathf.Min(1, _age / _takes);
        float seconds = Mathf.Min(_age, _takes);
        float speed = Mathf.Sqrt(2 * Gravity * _size * _lift);
        float hop = Mathf.Clamp((_age - _takes) / HopSeconds, 0, 1);

        float y = t < 1
            ? _off.Y - (speed * seconds) + (Gravity * _size * seconds * seconds / 2)
            : -Hop * _size * 4 * hop * (1 - hop);
        _turning.Position = new Vector2(_off.X * (1 - t), y);

        // The last of the turn is taken in the hop, so it lands on an edge and falls flat.
        float done = (0.9f * t) + (0.1f * hop);
        _turning.Rotation = _turn * done;
        float flat = Mathf.Clamp((t - 0.7f) / 0.3f, 0, 1);
        Scale = new Vector2(1, Mathf.Lerp(1, Flat, flat));
        Modulate = Colors.White.Lerp(Lying, flat);
        Settle?.Invoke(t);

        if (t >= 1)
        {
            ZIndex = OnTheGround;
            Bleed();
        }

        // The pool goes on spreading a moment after the rest is still.
        float spread = Mathf.Clamp((_age - _takes) / 0.7f, 0, 1);
        if (_pool is not null)
        {
            _pool.Scale = Vector2.One * (0.35f + (0.65f * Mathf.Sqrt(spread)));
        }

        if (hop >= 1 && (_pool is null || spread >= 1))
        {
            SetProcess(false);
        }
    }

    /// <summary>The blood under the end that was cut.</summary>
    private void Bleed()
    {
        if (_pool is not null || _bleeds is not { } wound)
        {
            return;
        }

        _pool = new Polygon2D
        {
            Polygon = Scenery.Points(-21, -3, -9, -10, 6, -8, 20, -11, 27, -2, 19, 7, 3, 6, -8, 11, -20, 6),
            Color = Blood,
            Position = wound.Rotated(_turn),
            Antialiased = true,
        };
        AddChild(_pool);
        MoveChild(_pool, 0);
    }
}

using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>What a blow throws up where it lands: flat drops, sparks, dust or splinters, gone in half a second.</summary>
/// <remarks>
/// Drawn as flat shapes with no glow, like everything else on the field (GDD §12). The blood is the one red out here.
/// It is a node of the field, so it stands still with the fight.
/// </remarks>
public sealed partial class HitBurst : Node2D
{
    private static readonly Color Blood = new(0.42f, 0.055f, 0.05f);
    private static readonly Color Spark = new(0.96f, 0.84f, 0.56f);
    private static readonly Color Dust = new(0.62f, 0.56f, 0.46f, 0.42f);
    private static readonly Color Lacquer = new(0.13f, 0.1f, 0.09f);

    private readonly List<(Vector2 Way, float Size, float Turn)> _pieces = [];
    private float _age;
    private float _life;
    private float _weight;

    public HitMark Mark { get; init; }

    /// <summary>Which way the blow went: 1 to the right, -1 to the left, 0 for straight up.</summary>
    public float Way { get; init; }

    /// <summary>How much of it there is, 0-1.</summary>
    public float Strength { get; init; } = 1;

    public override void _Ready()
    {
        (int most, float speed, float size, _life, _weight) = Mark switch
        {
            HitMark.Blood => (14, 330f, 7f, 0.5f, 900f),
            HitMark.Sparks => (12, 520f, 3.2f, 0.22f, 500f),
            HitMark.Splinters => (9, 300f, 9f, 0.6f, 1000f),
            _ => (10, 230f, 10f, 0.45f, -60f),
        };

        // Looks only, so it takes Godot's dice: the fight's own are never touched from here.
        int count = Mathf.CeilToInt(most * (0.4f + (0.6f * Strength)));
        for (int i = 0; i < count; i++)
        {
            float spread = (float)GD.RandRange(-0.9, 0.9);
            Vector2 way = Way == 0
                ? Vector2.Up.Rotated(spread * 1.5f)
                : new Vector2(Way, 0).Rotated(spread - (0.35f * Way));
            _pieces.Add((
                way * speed * (float)GD.RandRange(0.35, 1.0) * (0.6f + (0.4f * Strength)),
                size * (float)GD.RandRange(0.5, 1.0),
                (float)GD.RandRange(-9.0, 9.0)));
        }
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _life)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        float gone = _age / _life;
        foreach ((Vector2 way, float size, float turn) in _pieces)
        {
            Vector2 at = (way * _age) + new Vector2(0, _weight * _age * _age / 2);
            Vector2 along = (way + new Vector2(0, _weight * _age)).Normalized();

            switch (Mark)
            {
                case HitMark.Blood:
                    Drop(at, along, size * (1 - (gone * 0.6f)), size * 2.4f, Blood);
                    break;
                case HitMark.Sparks:
                    DrawLine(at - (along * size * 7 * (1 - gone)), at, Spark, size * (1 - (gone * 0.7f)));
                    break;
                case HitMark.Splinters:
                    Drop(at, Vector2.Right.Rotated(turn * _age), size * 0.6f, size, Lacquer);
                    break;
                default:
                    DrawCircle(at, size * (0.6f + gone), new Color(Dust, Dust.A * (1 - gone)));
                    break;
            }
        }
    }

    /// <summary>A flat four-cornered piece, longer one way than the other.</summary>
    private void Drop(Vector2 at, Vector2 along, float thick, float far, Color colour)
    {
        Vector2 across = along.Orthogonal() * thick / 2;
        DrawColoredPolygon([at + (along * far / 3), at + across, at - (along * far), at - across], colour);
    }
}

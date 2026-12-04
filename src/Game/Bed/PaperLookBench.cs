using Domina.Core.Combat;
using Domina.Core.Model;
using Godot;

namespace Domina.Game;

/// <summary>
/// A test stage for the print look: a side-on bridge in rain, two men on it, every layer drawn with
/// its own kind of line, wood grain on the far fills only and one sheet of paper over everything.
/// </summary>
/// <remarks>
/// <para>
/// Nothing in the game opens this scene; it is a bench, the same arrangement as the engine bed. It
/// exists to show that the look concept images were made for comes out of the engine on its own,
/// and comes out the same every time: the drawing is flat colour and lines, and the texture is two
/// shaders, never a baked picture.
/// </para>
/// <para>
/// The line rule is the layer's, not the picture's: far layers have no outline or a thin grey one,
/// the bridge is ruled straight in ink, and the thickest black is the fight ground's front edge and
/// the men themselves. Run with <c>-- --shot=path.png</c> to save one frame and quit.
/// </para>
/// </remarks>
public sealed partial class PaperLookBench : Node2D
{
    // Drawn a little past the design size: the window stretches to fit and must not show an edge.
    private const float Width = 2200f;
    private const float Height = 1080f;

    /// <summary>The line the men stand on: the deck's front edge.</summary>
    private const float DeckY = 770f;

    private static readonly Color Ink = new(0.10f, 0.09f, 0.08f);
    private static readonly Color FarLine = new(0.55f, 0.57f, 0.58f);
    private static readonly Color SkyTop = new(0.78f, 0.80f, 0.82f);
    private static readonly Color SkyLow = new(0.95f, 0.92f, 0.85f);
    private static readonly Color Mountain = new(0.70f, 0.74f, 0.78f);
    private static readonly Color FarTrees = new(0.79f, 0.80f, 0.79f);
    private static readonly Color Water = new(0.72f, 0.77f, 0.80f);
    private static readonly Color Cliff = new(0.66f, 0.62f, 0.55f);
    private static readonly Color Wood = new(0.62f, 0.50f, 0.38f);
    private static readonly Color WoodDark = new(0.46f, 0.36f, 0.27f);
    private static readonly Color Bark = new(0.40f, 0.29f, 0.20f);
    private static readonly Color Needles = new(0.22f, 0.26f, 0.24f);

    private static readonly Color PlayerTint = new(0.42f, 0.62f, 0.86f);
    private static readonly Color EnemyTint = new(0.80f, 0.38f, 0.34f);

    private readonly Random _random = new(22);
    private readonly List<WarriorRig> _rigs = [];
    private ShaderMaterial _grain = null!;
    private string? _shot;
    private int _frames;

    public override void _Ready()
    {
        _shot = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shot=", StringComparison.Ordinal))?[7..];
        _grain = new ShaderMaterial { Shader = GD.Load<Shader>("res://Art/Shaders/woodgrain.gdshader") };

        Sky();
        FarMountain();
        DistantTrees();
        River();
        CliffAndPine();
        Bridge();
        Men();
        Rain();
        Paper();
    }

    public override void _Process(double delta)
    {
        // Both men on guard, facing each other: the stance a duel opens in.
        foreach (WarriorRig rig in _rigs)
        {
            rig.Advance(CombatState.Blocking, 0, delta);
        }

        // A few frames first, so the rigs have taken their stance and the screen texture is filled.
        if (_shot is null || ++_frames < 8)
        {
            return;
        }

        GetViewport().GetTexture().GetImage().SavePng(_shot);
        GetTree().Quit();
    }

    /// <summary>Pale at the horizon, darker overhead: the printer's bokashi, done with vertex colours.</summary>
    private void Sky()
    {
        var sky = new Polygon2D
        {
            Polygon = [new(0, 0), new(Width, 0), new(Width, 700), new(0, 700)],
            VertexColors = [SkyTop, SkyTop, SkyLow, SkyLow],
            Material = _grain,
        };
        AddChild(sky);
    }

    /// <summary>Far away: a low flat silhouette, no outline and no rock veins.</summary>
    private void FarMountain()
    {
        AddChild(new Polygon2D
        {
            Polygon =
            [
                new(560, 700), new(760, 610), new(900, 560), new(1000, 540), new(1080, 552),
                new(1200, 585), new(1360, 640), new(1560, 700),
            ],
            Color = Mountain,
        });
    }

    /// <summary>Distant trees as soft masses: no branch, no leaf, no line.</summary>
    private void DistantTrees()
    {
        for (int i = 0; i < 22; i++)
        {
            float x = 1330 + (float)_random.NextDouble() * 870;
            float y = 640 + (float)_random.NextDouble() * 50;
            float r = 26 + (float)_random.NextDouble() * 30;
            AddChild(new Polygon2D { Polygon = Ellipse(new Vector2(x, y), r, r * 0.8f, 18), Color = FarTrees });
        }

        AddChild(new Polygon2D { Polygon = [new(1300, 660), new(Width, 660), new(Width, 702), new(1300, 702)], Color = FarTrees });
    }

    /// <summary>The river: a flat colour with thin grey wave lines, all horizontal.</summary>
    private void River()
    {
        AddChild(new Polygon2D
        {
            Polygon = [new(0, 700), new(Width, 700), new(Width, Height), new(0, Height)],
            Color = Water,
            Material = _grain,
        });

        for (int i = 0; i < 26; i++)
        {
            float y = 840 + (float)_random.NextDouble() * 230;
            float x = (float)_random.NextDouble() * Width;
            float length = 60 + (float)_random.NextDouble() * 140;
            Line([new(x, y), new(x + length * 0.5f, y - 4), new(x + length, y)], 1.6f, FarLine);
        }
    }

    /// <summary>
    /// Rock is built of straight strokes, three at a time, all vertical and heavier at the foot; the pine
    /// on it is all curves, its needles radiating like wheel spokes.
    /// </summary>
    private void CliffAndPine()
    {
        Vector2[] cliff =
        [
            new(0, 140), new(120, 150), new(190, 240), new(230, 330), new(300, 420), new(320, 560),
            new(360, 700), new(380, Height), new(0, Height),
        ];
        AddChild(new Polygon2D { Polygon = cliff, Color = Cliff, Material = _grain });
        Line([.. cliff[..8]], 3f, Ink);

        for (int group = 0; group < 16; group++)
        {
            float top = 230 + (float)_random.NextDouble() * 380;
            // Keep each group inside the rock face, which widens as it falls.
            float edge = Mathf.Min(300, 120 + (top - 150) * 0.45f);
            float x = 14 + (float)_random.NextDouble() * (edge - 50);
            for (int k = 0; k < 3; k++)
            {
                // Two close together and one apart.
                float dx = k switch { 0 => 0, 1 => 7, _ => 22 };
                float length = 40 + (float)_random.NextDouble() * 50 + (top - 230) * 0.08f;
                float width = 1.6f + (top - 230) / 380f * 1.6f;
                Line([new(x + dx, top), new(x + dx + 2, top + length)], width, Ink);
            }
        }

        // Pine: an ink trunk with the bark colour inside it, then needle clusters.
        Vector2[] trunk = [new(230, 330), new(250, 260), new(300, 220), new(330, 160), new(400, 130), new(470, 150)];
        Line(trunk, 22f, Ink);
        Line(trunk, 15f, Bark);
        Vector2[] branch = [new(300, 220), new(380, 240), new(450, 230)];
        Line(branch, 14f, Ink);
        Line(branch, 8f, Bark);

        foreach (Vector2 centre in new Vector2[] { new(470, 140), new(450, 225), new(330, 150), new(390, 115), new(260, 250) })
        {
            AddChild(new Polygon2D { Polygon = Ellipse(centre, 58, 22, 20), Color = Needles });
            for (int s = 0; s < 22; s++)
            {
                float angle = Mathf.Pi + s / 21f * Mathf.Pi;
                Vector2 dir = new(Mathf.Cos(angle), Mathf.Sin(angle) * 0.45f);
                Line([centre, centre + dir * 62], 1.4f, Ink);
            }
        }
    }

    /// <summary>
    /// Ruled straight: posts vertical, rails and the deck edge horizontal, nothing converging. The railing
    /// runs only along the far side, so nothing stands in front of the men.
    /// </summary>
    private void Bridge()
    {
        // Far railing.
        Line([new(0, 690), new(Width, 690)], 5f, Ink);
        Line([new(0, 690), new(Width, 690)], 2f, Wood);
        Line([new(0, 728), new(Width, 728)], 4f, Ink);
        for (float x = 60; x < Width; x += 150)
        {
            AddChild(new Polygon2D { Polygon = Rect(x - 7, 680, 14, DeckY - 680), Color = Wood });
            Line([new(x - 7, 680), new(x - 7, DeckY)], 2.4f, Ink);
            Line([new(x + 7, 680), new(x + 7, DeckY)], 2.4f, Ink);
        }

        // Deck: a band seen exactly edge-on, its front edge the thickest line on the stage.
        AddChild(new Polygon2D { Polygon = Rect(0, DeckY, Width, 44), Color = Wood });
        AddChild(new Polygon2D { Polygon = Rect(0, DeckY + 44, Width, 14), Color = WoodDark });
        Line([new(0, DeckY), new(Width, DeckY)], 7f, Ink);
        Line([new(0, DeckY + 58), new(Width, DeckY + 58)], 4f, Ink);
        for (float x = 40; x < Width; x += 64)
        {
            Line([new(x, DeckY + 4), new(x, DeckY + 44)], 2f, Ink);
        }

        // Supports down into the water.
        for (float x = 200; x < Width; x += 420)
        {
            AddChild(new Polygon2D { Polygon = Rect(x - 18, DeckY + 58, 36, 150), Color = WoodDark });
            Line([new(x - 18, DeckY + 58), new(x - 18, DeckY + 208)], 3f, Ink);
            Line([new(x + 18, DeckY + 58), new(x + 18, DeckY + 208)], 3f, Ink);
        }
    }

    /// <summary>The two men, from the game's own rig and cut-out drawings, each over a flat ink blot.</summary>
    private void Men()
    {
        CutoutArt? indigo = CutoutArt.Load("indigo");
        CutoutArt? ochre = CutoutArt.Load("ochre");

        Man(new WarriorId(1), "Kenji", indigo, PlayerTint, 1f, 780);
        Man(new WarriorId(2), "Daisuke", ochre, EnemyTint, -1f, 1140);
    }

    private void Man(WarriorId id, string name, CutoutArt? art, Color tint, float facing, float x)
    {
        const float scale = 1.35f;
        AddChild(new Polygon2D { Polygon = Ellipse(new Vector2(x, DeckY + 2), 95, 11, 28), Color = new Color(Ink, 0.85f) });

        var rig = new WarriorRig { Art = art };
        AddChild(rig);
        rig.Build(id, name, tint, facing);
        rig.Position = new Vector2(x, DeckY);
        rig.Scale = new Vector2(facing * scale, scale);
        _rigs.Add(rig);
    }

    /// <summary>Two layers of fine straight rain at slightly different angles, one pale and one dark.</summary>
    private void Rain()
    {
        RainLayer(140, 0.14f, new Color(0.35f, 0.37f, 0.40f, 0.35f), 1.1f);
        RainLayer(70, 0.20f, new Color(0.12f, 0.12f, 0.13f, 0.45f), 1.3f);
    }

    private void RainLayer(int count, float slant, Color color, float width)
    {
        for (int i = 0; i < count; i++)
        {
            float x = (float)_random.NextDouble() * (Width + 300) - 150;
            float y = (float)_random.NextDouble() * Height - 200;
            float length = 160 + (float)_random.NextDouble() * 260;
            Line([new(x, y), new(x - length * slant, y + length)], width, color);
        }
    }

    /// <summary>The sheet of paper over everything.</summary>
    private void Paper()
    {
        var layer = new CanvasLayer { Layer = 100 };
        AddChild(layer);
        layer.AddChild(new ColorRect
        {
            AnchorRight = 1,
            AnchorBottom = 1,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Art/Shaders/paper.gdshader") },
        });
    }

    private void Line(Vector2[] points, float width, Color color) =>
        AddChild(new Line2D
        {
            Points = points,
            Width = width,
            DefaultColor = color,
            JointMode = Line2D.LineJointMode.Round,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            Antialiased = true,
        });

    private static Vector2[] Rect(float x, float y, float w, float h) =>
        [new(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h)];

    private static Vector2[] Ellipse(Vector2 centre, float rx, float ry, int steps)
    {
        var points = new Vector2[steps];
        for (int i = 0; i < steps; i++)
        {
            float a = i * Mathf.Tau / steps;
            points[i] = centre + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }

        return points;
    }
}

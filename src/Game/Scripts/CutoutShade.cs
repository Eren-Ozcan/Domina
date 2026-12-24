using Godot;

namespace Domina.Game;

/// <summary>
/// The night's light on the drawn men: a heavier contour, a lit edge, a shaded side.
/// </summary>
/// <remarks>
/// <para>
/// The drawings are two flat tones and a fine line, made to be seen large. On the ground of the yard the line is
/// thinner than a point and the two blues are one. The scenery is cut with a line of two points and a lit and a
/// shaded side on everything, so the same is laid over the men here, in points of the screen and not of the drawing:
/// it is as heavy on a small man as on a large one. The drawings themselves are not touched.
/// </para>
/// <para>
/// It only darkens and lightens the colour that is there, so indigo stays indigo and ochre ochre. The light comes
/// from in front of a man and above, which is where the drawings have it: the moon for the ones who face right, the
/// lamp for the ones who face left.
/// </para>
/// </remarks>
public static class CutoutShade
{
    private const string Code = """
        shader_type canvas_item;

        uniform float ink = 1.5;
        varying vec2 light;
        varying float each;

        void vertex() {
            mat2 placed = mat2(MODEL_MATRIX[0].xy, MODEL_MATRIX[1].xy);
            mat2 back = inverse(placed);
            light = back * vec2(0.62 * sign(determinant(placed)), -0.78);
            each = length(back[0]);
        }

        void fragment() {
            float edge = 1.0;
            for (int i = 0; i < 8; i++) {
                float turn = float(i) * 0.7854;
                vec2 at = UV + (vec2(cos(turn), sin(turn)) * ink * each * TEXTURE_PIXEL_SIZE);
                vec2 on = step(vec2(0.0), at) * step(at, vec2(1.0));
                edge = min(edge, texture(TEXTURE, at).a * on.x * on.y);
            }

            vec2 before = UV + (light * (ink + 2.2) * TEXTURE_PIXEL_SIZE);
            vec2 behind = UV - (light * (ink + 4.6) * TEXTURE_PIXEL_SIZE);
            vec2 b = step(vec2(0.0), before) * step(before, vec2(1.0));
            vec2 s = step(vec2(0.0), behind) * step(behind, vec2(1.0));
            float lit = 1.0 - smoothstep(0.35, 0.65, texture(TEXTURE, before).a * b.x * b.y);
            float shaded = 1.0 - smoothstep(0.35, 0.65, texture(TEXTURE, behind).a * s.x * s.y);

            vec3 tone = COLOR.rgb;
            float value = dot(tone, vec3(0.299, 0.587, 0.114));
            tone *= mix(0.80, 1.12, smoothstep(0.17, 0.23, value));
            tone *= mix(1.0, 0.64, shaded * (1.0 - lit));
            tone = mix(tone, tone * (1.0 + (0.55 * (1.0 - smoothstep(0.20, 0.80, value)))) + (vec3(0.07, 0.066, 0.054) * smoothstep(0.10, 0.20, value) * (1.0 - value)), lit);
            COLOR.rgb = mix((COLOR.rgb * 0.10) + vec3(0.012, 0.010, 0.008), tone, smoothstep(0.35, 0.65, edge));
        }
        """;

    private static readonly Lazy<Shader> Cut = new(() => new Shader { Code = Code });

    /// <summary>For the parts of a body and what is worn on them.</summary>
    public static ShaderMaterial Body => Bodies.Value;

    /// <summary>For a head, which is cut with its own contour and has none where the neck goes into the collar.</summary>
    public static ShaderMaterial Head => Heads.Value;

    private static readonly Lazy<ShaderMaterial> Bodies = new(() => Of(1.5f));
    private static readonly Lazy<ShaderMaterial> Heads = new(() => Of(0.6f));

    /// <summary>
    /// The two things that make a robe a robe from across the yard, laid over the drawing's own: the pale edge of the
    /// collar and a dark belt.
    /// </summary>
    /// <param name="torso">The drawing of the body or of the cloth on it.</param>
    /// <param name="part">Which of the two; anything else has a front of its own.</param>
    public static void Tie(Sprite2D torso, string part)
    {
        ArgumentNullException.ThrowIfNull(torso);
        (Vector2[] collar, Vector2[] belt) = part switch
        {
            "torso" => (Scenery.Points(96, 40, 128, 54, 160, 76, 173, 108, 190, 124, 204, 148),
                Scenery.Points(70, 345, 110, 349, 170, 350, 226, 346, 226, 388, 170, 394, 110, 390, 70, 383)),
            "torso_cloth" => (Scenery.Points(92, 24, 126, 42, 157, 68, 178, 104, 193, 146),
                Scenery.Points(47, 303, 100, 306, 160, 305, 214, 302, 216, 325, 160, 328, 100, 329, 47, 326)),
            _ => ([], []),
        };
        if (collar.Length == 0)
        {
            return;
        }

        torso.AddChild(new Polygon2D { Polygon = belt, Offset = torso.Offset, Color = new Color(0.075f, 0.075f, 0.10f), Antialiased = true });
        torso.AddChild(Line(collar, torso.Offset, 21, SceneryInk.Sumi));
        torso.AddChild(Line(collar, torso.Offset, 12, new Color(0.80f, 0.76f, 0.66f)));
    }

    private static Line2D Line(Vector2[] along, Vector2 off, float width, Color colour) => new()
    {
        Points = along,
        Position = off,
        Width = width,
        DefaultColor = colour,
        JointMode = Line2D.LineJointMode.Round,
        BeginCapMode = Line2D.LineCapMode.Round,
        EndCapMode = Line2D.LineCapMode.Round,
        Antialiased = true,
    };

    private static ShaderMaterial Of(float ink)
    {
        ShaderMaterial made = new() { Shader = Cut.Value };
        made.SetShaderParameter("ink", ink);
        return made;
    }
}

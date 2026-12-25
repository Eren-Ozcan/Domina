using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>One man's plate, asking for a place over the field.</summary>
/// <param name="Feet">Where his feet are painted.</param>
/// <param name="Head">How high over them the top of his head is.</param>
/// <param name="Wide">How wide the plate is, which is a matter of his name.</param>
/// <param name="Face">The middle of his face as he is bent now; <c>null</c> for a man standing straight.</param>
public readonly record struct PlateAsk(WarriorId Id, ScenePoint Feet, float Head, float Wide, ScenePoint? Face = null);

/// <summary>
/// Finds every name plate a place where it hides neither another plate nor anybody's face.
/// </summary>
/// <remarks>
/// <para>
/// A plate over a man's head is in front of whoever stands behind him, and in a crowd that is another man's
/// head. So a plate gives way: a little to the side, or up, whichever is nearer.
/// </para>
/// <para>
/// A plate keeps the place it has until another is clearly better, and slides there: one that chose afresh
/// every frame would hop about while it is being read.
/// </para>
/// </remarks>
public sealed class PlateSpread
{
    /// <summary>How high a plate is.</summary>
    public const float High = 40f;

    /// <summary>How far over the crown of a man the top of his plate is, with nobody in the way.</summary>
    private const float Over = 52f;

    /// <summary>The air kept between two plates.</summary>
    private const float Air = 3f;

    /// <summary>A head's share of a man's height, across and down.</summary>
    private const float HeadShare = 0.22f;

    /// <summary>What a covered piece of a plate costs, and a covered piece of a head, against a step out of place.</summary>
    private const float PlateCost = 10f;

    private const float HeadCost = 4f;

    /// <summary>How much better a new place has to be before a plate leaves the one it has.</summary>
    private const float Settled = 500f;

    /// <summary>The clear room round its own place that calls a plate home again.</summary>
    private const float Home = 16f;

    /// <summary>How fast a plate goes to its new place, in e-foldings a second.</summary>
    private const float Ease = 10f;

    private static readonly (float X, float Y)[] Ways =
        [.. from y in new[] { 0f, -46f, -92f, -138f }
            from x in new[] { 0f, -30f, 30f, -60f, 60f, -90f, 90f, -120f, 120f }
            select (x, y)];

    private readonly Dictionary<WarriorId, (int Way, ScenePoint Shown)> _kept = [];

    /// <summary>The middle of a plate's upper edge when nothing is in its way.</summary>
    public static ScenePoint OverHead(ScenePoint feet, float head) => new(feet.X, feet.Y - head - Over);

    /// <summary>Works out the frame's places: the middle of the upper edge of each plate.</summary>
    /// <param name="top">The line no plate is moved above.</param>
    public IReadOnlyDictionary<WarriorId, ScenePoint> Place(IReadOnlyList<PlateAsk> asks, float top, double delta)
    {
        ArgumentNullException.ThrowIfNull(asks);

        float step = 1f - MathF.Exp(-Ease * (float)delta);
        List<Box> heads = [.. asks.Select(HeadOf)];
        List<Box> taken = [];
        Dictionary<WarriorId, ScenePoint> places = [];

        // From the back of the field to the front: the ones behind have the least room to give way in.
        foreach (PlateAsk ask in asks.OrderBy(one => one.Feet.Y).ThenBy(one => one.Id.Value))
        {
            ScenePoint home = OverHead(ask.Feet, ask.Head);
            bool known = _kept.TryGetValue(ask.Id, out (int Way, ScenePoint Shown) was);
            int best = 0;
            float least = float.MaxValue;

            // With nobody near its own place a plate goes back there, however well it lies where it is.
            Box around = PlateOf(ask, home, Ways[0]).Grown(Home);
            bool free = !heads.Concat(taken).Any(one => one.Shared(around) > 0 && one != HeadOf(ask));

            for (int way = 0; way < (free ? 1 : Ways.Length); way++)
            {
                if (Ways[way].Y < 0 && home.Y + Ways[way].Y < top)
                {
                    continue;
                }

                float cost = CostOf(PlateOf(ask, home, Ways[way]), Ways[way], heads, taken) - (known && way == was.Way ? Settled : 0);
                if (cost < least)
                {
                    (best, least) = (way, cost);
                }
            }

            ScenePoint shown = known
                ? new(was.Shown.X + ((Ways[best].X - was.Shown.X) * step), was.Shown.Y + ((Ways[best].Y - was.Shown.Y) * step))
                : new(Ways[best].X, Ways[best].Y);
            _kept[ask.Id] = (best, shown);
            taken.Add(PlateOf(ask, home, Ways[best]));
            places[ask.Id] = new ScenePoint(home.X + shown.X, home.Y + shown.Y);
        }

        return places;
    }

    private static float CostOf(Box plate, (float X, float Y) way, List<Box> heads, List<Box> taken) =>
        (taken.Sum(one => one.Shared(plate)) * PlateCost)
        + (heads.Sum(one => one.Shared(plate)) * HeadCost)
        + MathF.Abs(way.X) + (MathF.Abs(way.Y) * 1.2f);

    private static Box PlateOf(PlateAsk ask, ScenePoint home, (float X, float Y) way) => new(
        home.X + way.X - (ask.Wide / 2) - Air, home.Y + way.Y - Air, ask.Wide + (2 * Air), High + (2 * Air));

    private static Box HeadOf(PlateAsk ask)
    {
        float size = ask.Head * HeadShare;
        ScenePoint face = ask.Face ?? new ScenePoint(ask.Feet.X, ask.Feet.Y - ask.Head + (size / 2));
        return new Box(face.X - (size / 2), face.Y - (size / 2), size, size);
    }

    private readonly record struct Box(float X, float Y, float Wide, float High)
    {
        /// <summary>The same with room round it.</summary>
        public Box Grown(float by) => new(X - by, Y - by, Wide + (2 * by), High + (2 * by));

        /// <summary>How much of the one the other covers.</summary>
        public float Shared(Box other) =>
            Math.Max(0, Math.Min(X + Wide, other.X + other.Wide) - Math.Max(X, other.X))
            * Math.Max(0, Math.Min(Y + High, other.Y + other.High) - Math.Max(Y, other.Y));
    }
}

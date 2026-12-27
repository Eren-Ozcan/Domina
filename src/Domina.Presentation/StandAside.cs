using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>The ground a man who is down is drawn on, what he still holds with him.</summary>
public readonly record struct FallenGround(float Left, float Top, float Right, float Bottom)
{
    /// <summary>The ground under a man, from the pieces of him as he lies.</summary>
    public static FallenGround Under(IReadOnlyList<BodyPiece> body)
    {
        ArgumentNullException.ThrowIfNull(body);

        FallenGround all = new(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
        foreach (BodyPiece piece in body)
        {
            // How far it reaches past the line down its middle.
            float x = piece.To.X - piece.From.X;
            float y = piece.To.Y - piece.From.Y;
            float half = piece.Thick / 2 / MathF.Max(1e-3f, MathF.Sqrt((x * x) + (y * y)));
            float beyondX = MathF.Abs(y) * half;
            float beyondY = MathF.Abs(x) * half;
            all = new FallenGround(
                Math.Min(all.Left, Math.Min(piece.From.X, piece.To.X) - beyondX),
                Math.Min(all.Top, Math.Min(piece.From.Y, piece.To.Y) - beyondY),
                Math.Max(all.Right, Math.Max(piece.From.X, piece.To.X) + beyondX),
                Math.Max(all.Bottom, Math.Max(piece.From.Y, piece.To.Y) + beyondY));
        }

        return all;
    }
}

/// <summary>
/// Says where each man still standing goes once the fight is over, so that nobody is left standing on a dead one.
/// </summary>
/// <remarks>
/// <para>
/// The fight stops on its last blow, and the man who struck it is often on top of whom he struck: the dead lie across
/// the ground they were fought over (<see cref="FieldSpread"/> parts the living from the living and the dead from the
/// dead, never the one from the other). It cannot do so while they fight without drawing them somewhere they are not.
/// Afterwards there is nothing left to tell wrong, and the living step aside.
/// </para>
/// <para>
/// It is drawing and nothing else: it is asked after the result is written, it reads where the figures are painted, and
/// it throws no die. The same end always gives the same places.
/// </para>
/// </remarks>
public sealed class StandAside(ArenaLayout layout)
{
    /// <summary>How wide a man standing is drawn.</summary>
    public const float ManWide = 84f;

    /// <summary>From the middle of his feet to the nearest of a dead man: half of himself and one body's width of ground.</summary>
    public const float Room = ManWide * 1.5f;

    /// <summary>What a step along the ground measures on the picture when it goes into the field instead of across it.</summary>
    public const float DepthShare = 0.45f;

    /// <summary>The room two men keep from each other, across the field and into it: a sword held low ends short of the next man.</summary>
    private const float ApartX = 240f;

    /// <inheritdoc cref="ApartX"/>
    private const float ApartY = 150f;

    /// <summary>How tall a man standing is drawn: what lies behind that is hidden by him.</summary>
    private const float Tall = 240f;

    /// <summary>Half the length of a weapon on the ground.</summary>
    private const float LooseHalf = 70f;

    private const float EdgeRoom = 70f;
    private const float RopeRoom = 20f;
    private const float Grid = 20f;
    private const float Step = 10f;

    /// <summary>What a step over a dead man costs against one on open ground: he goes round where there is a way round.</summary>
    private const float OverTheDead = 24f;

    /// <summary>What hiding the whole of a dead man behind him costs, in steps.</summary>
    private const float Hides = 120f;

    /// <summary>May he go into the field and out of it, or only along it? On the bridge there is water on both sides.</summary>
    public bool IntoTheField { get; init; } = true;

    /// <summary>The ground between a man's feet and a dead man, as it would be paced off.</summary>
    public static float Between(ScenePoint feet, in FallenGround dead)
    {
        float x = Math.Max(0, Math.Max(dead.Left - feet.X, feet.X - dead.Right));
        float y = Math.Max(0, Math.Max(dead.Top - feet.Y, feet.Y - dead.Bottom)) / DepthShare;
        return MathF.Sqrt((x * x) + (y * y));
    }

    /// <summary>How far it is from one spot to another, as it would be paced off.</summary>
    public static float Paces(ScenePoint from, ScenePoint to)
    {
        float x = to.X - from.X;
        float y = (to.Y - from.Y) / DepthShare;
        return MathF.Sqrt((x * x) + (y * y));
    }

    /// <summary>Where each man goes. One who is clear of all of them keeps his place.</summary>
    /// <param name="standing">The men standing, and where their feet are painted.</param>
    /// <param name="dead">The ground the fallen lie on.</param>
    /// <param name="loose">Where a weapon lies that nobody holds.</param>
    public IReadOnlyDictionary<WarriorId, ScenePoint> Places(
        IReadOnlyList<(WarriorId Id, ScenePoint Feet)> standing,
        IReadOnlyList<FallenGround> dead,
        IReadOnlyList<ScenePoint> loose)
    {
        ArgumentNullException.ThrowIfNull(standing);
        ArgumentNullException.ThrowIfNull(dead);
        ArgumentNullException.ThrowIfNull(loose);

        Dictionary<WarriorId, ScenePoint> places = [];
        List<ScenePoint> taken = [];
        foreach ((WarriorId id, ScenePoint feet) in standing.Where(one => Clear(one.Feet, dead)))
        {
            places[id] = feet;
            taken.Add(feet);
        }

        foreach ((WarriorId id, ScenePoint feet) in standing.Where(one => !Clear(one.Feet, dead)))
        {
            // A weapon is given up before the dead are: on a crowded field he may have to stand in front of one.
            ScenePoint to = Nearest(feet, dead, loose, taken) ?? Nearest(feet, dead, [], taken) ?? feet;
            places[id] = to;
            taken.Add(to);
        }

        return places;
    }

    private static bool Clear(ScenePoint feet, IReadOnlyList<FallenGround> dead)
    {
        foreach (FallenGround one in dead)
        {
            if (Between(feet, one) < Room)
            {
                return false;
            }
        }

        return true;
    }

    private ScenePoint? Nearest(
        ScenePoint from,
        IReadOnlyList<FallenGround> dead,
        IReadOnlyList<ScenePoint> loose,
        List<ScenePoint> taken)
    {
        ScenePoint? best = null;
        float least = float.MaxValue;
        float back = IntoTheField ? layout.BackGroundY + RopeRoom : from.Y;
        float front = IntoTheField ? layout.FrontGroundY : from.Y;

        for (float y = back; y <= front; y += Grid)
        {
            for (float x = EdgeRoom; x <= layout.Width - EdgeRoom; x += Grid)
            {
                ScenePoint to = new(x, y);
                float cost = Paces(from, to);
                if (cost >= least || !Clear(to, dead) || !Free(to, loose, taken))
                {
                    continue;
                }

                cost += Hidden(to, dead);
                cost += cost < least ? Stepped(from, to, dead, taken) : 0;
                if (cost < least)
                {
                    (best, least) = (to, cost);
                }
            }
        }

        return best;
    }

    /// <summary>Is the spot nobody else's, with no weapon under him or behind him?</summary>
    private static bool Free(ScenePoint to, IReadOnlyList<ScenePoint> loose, List<ScenePoint> taken)
    {
        foreach (ScenePoint man in taken)
        {
            if (Near(to, man, 1f))
            {
                return false;
            }
        }

        foreach (ScenePoint thing in loose)
        {
            if (MathF.Abs(thing.X - to.X) < (ManWide / 2) + LooseHalf && thing.Y > to.Y - Tall && thing.Y < to.Y + RopeRoom)
            {
                return false;
            }
        }

        return true;
    }

    private static bool Near(ScenePoint one, ScenePoint other, float share)
    {
        float x = (one.X - other.X) / (ApartX * share);
        float y = (one.Y - other.Y) / (ApartY * share);
        return (x * x) + (y * y) < 1;
    }

    /// <summary>What standing there hides of the dead behind him.</summary>
    private static float Hidden(ScenePoint to, IReadOnlyList<FallenGround> dead)
    {
        float cost = 0;
        foreach (FallenGround one in dead)
        {
            if (one.Bottom < to.Y && one.Top > to.Y - Tall)
            {
                float covered = Math.Min(one.Right, to.X + (ManWide / 2)) - Math.Max(one.Left, to.X - (ManWide / 2));
                cost += Math.Max(0, covered) / ManWide * Hides;
            }
        }

        return cost;
    }

    /// <summary>What the straight way there costs on top of its length, over the dead and through the living.</summary>
    private static float Stepped(ScenePoint from, ScenePoint to, IReadOnlyList<FallenGround> dead, List<ScenePoint> taken)
    {
        int steps = Math.Max(1, (int)(Paces(from, to) / Step));
        float cost = 0;
        for (int i = 1; i <= steps; i++)
        {
            ScenePoint at = ScenePoint.Lerp(from, to, (float)i / steps);
            foreach (FallenGround one in dead)
            {
                // Off the one he is standing on there is no way but over him.
                cost += Between(at, one) <= 0 ? Between(from, one) <= 0 ? Step : Step * OverTheDead : 0;
            }

            foreach (ScenePoint man in taken)
            {
                cost += Near(at, man, 0.5f) ? Step * OverTheDead : 0;
            }
        }

        return cost;
    }
}

/// <summary>One man's walk from where the fight left him to where he goes to stand.</summary>
/// <param name="From">Where he starts.</param>
/// <param name="To">Where he ends.</param>
public readonly record struct AsideWalk(ScenePoint From, ScenePoint To)
{
    /// <summary>How fast he goes, in paced points a second: a man with nowhere to be.</summary>
    public const float Speed = 135f;

    /// <summary>How long he takes to come to that speed, and to come off it again.</summary>
    private const float Ramp = 0.35f;

    /// <summary>The seconds the whole of it takes.</summary>
    public float Seconds => Length <= 0 ? 0 : (Length / Top) + Ramp;

    private float Length => StandAside.Paces(From, To);

    /// <summary>The speed he comes to: a way of two steps is over before he is at his full one.</summary>
    private float Top => Math.Min(Speed, Length / Ramp);

    /// <summary>Which way he faces on it, or 0 when it goes neither to the one side nor to the other.</summary>
    public int Facing => MathF.Abs(To.X - From.X) < 5 ? 0 : Math.Sign(To.X - From.X);

    /// <summary>Where he is this long after he set out, how far he has gone, and at what part of his speed he goes.</summary>
    public (ScenePoint At, float Gone, float Pace) After(double seconds)
    {
        float all = Seconds;
        float t = Math.Clamp((float)seconds, 0, all);
        if (all <= 0 || t >= all)
        {
            return (To, Length, 0);
        }

        float left = all - t;
        float gone = t < Ramp ? Top * t * t / (2 * Ramp)
            : left < Ramp ? Length - (Top * left * left / (2 * Ramp))
            : Top * (t - (Ramp / 2));
        return (ScenePoint.Lerp(From, To, gone / Length), gone, Math.Min(1, Math.Min(t, left) / Ramp));
    }
}

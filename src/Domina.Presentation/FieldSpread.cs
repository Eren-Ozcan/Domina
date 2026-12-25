using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>Where a man is drawn, beside the ground the simulation says he stands on.</summary>
/// <param name="True">The projected position out of the simulation.</param>
/// <param name="Drawn">Where the figure is painted this frame.</param>
public readonly record struct FieldSpot(ScenePoint True, ScenePoint Drawn);

/// <summary>
/// Opens a knot of men up so every one of them can be seen, without moving anybody in the fight.
/// </summary>
/// <remarks>
/// <para>
/// The resolver lets seven men stand on one spot; drawn there, the picture is one heap and nobody can say
/// who is winning. <b>The spread is drawing and nothing else</b>: it reads the snapshots and hands back a
/// place to paint. Positions, events, results and the journal never see it, and a fight ends the same with
/// it or without it.
/// </para>
/// <para>
/// What the picture still says truthfully: who is to the left of whom, who is nearer, who is alive. What it
/// no longer says is the exact reach between two blades, which is why the caller marks the true spot and
/// ties it to the figure.
/// </para>
/// <para>
/// Each frame starts from the last one's answer rather than from nothing. Two men on one spot can be parted
/// in any direction, and a solver that chose afresh sixty times a second would shake them.
/// </para>
/// </remarks>
public sealed class FieldSpread(ArenaLayout layout)
{
    /// <summary>How wide a man is, side by side with another.</summary>
    public float ReachX { get; init; } = 172f;

    /// <summary>How far behind another man he has to stand before his head clears him.</summary>
    public float ReachY { get; init; } = 150f;

    /// <summary>The furthest a figure is painted to the side of its own ground.</summary>
    public float LimitX { get; init; } = 200f;

    /// <summary>The furthest it is painted in front of or behind it.</summary>
    public float LimitY { get; init; } = 150f;

    /// <summary>The furthest a figure is ever painted from its own ground, whichever way.</summary>
    public float Limit => MathF.Sqrt((LimitX * LimitX) + (LimitY * LimitY));

    /// <summary>How fast the figures open and close, in e-foldings a second.</summary>
    public float Ease { get; init; } = 5f;

    /// <summary>How fast a falling man reaches the place he will lie in: before he is on the ground.</summary>
    private const float Drop = 9f;

    /// <summary>The room a man lying down takes, along the ground and into it.</summary>
    private const float BodyX = 250f;

    /// <inheritdoc cref="BodyX"/>
    private const float BodyY = 84f;

    /// <summary>How fast an offset nobody is asking for any more is let go, in e-foldings a second.</summary>
    private const float LetGo = 6f;

    /// <summary>
    /// How much of a man's offset counts when the men are put in order. Two men trading a pixel of ground
    /// keep the places they are drawn in until one of them has really passed the other.
    /// </summary>
    private const float Memory = 0.15f;

    /// <summary>The least part of a push that goes sideways, in the widths of a man.</summary>
    private const float LeastAside = 0.35f;

    private const int Rounds = 24;

    /// <summary>How close to the edge of the field a man who is not leaving may be painted.</summary>
    private const float EdgeRoom = 70f;

    private const float RopeRoom = 20f;

    /// <summary>The offset the last frame worked out, and the one the eye has been shown so far.</summary>
    private readonly Dictionary<WarriorId, (ScenePoint Aim, ScenePoint Shown)> _offsets = [];

    /// <summary>The offsets the fallen come to rest with, and where that puts them.</summary>
    private readonly Dictionary<WarriorId, ScenePoint> _rests = [];

    private readonly List<ScenePoint> _lying = [];

    /// <summary>Works out the frame's spots. Called once a frame with that frame's snapshots.</summary>
    public IReadOnlyDictionary<WarriorId, FieldSpot> Place(
        IReadOnlyList<CombatantSnapshot> men,
        ArenaChoreography choreography,
        double delta)
    {
        ArgumentNullException.ThrowIfNull(men);
        ArgumentNullException.ThrowIfNull(choreography);

        float held = MathF.Exp(-LetGo * (float)delta);
        float step = 1f - MathF.Exp(-Ease * (float)delta);

        List<Figure> knot = [];

        foreach (CombatantSnapshot man in men)
        {
            if (InTheKnot(man))
            {
                ScenePoint ground = choreography.Layout.Project(man.Position);
                ScenePoint aim = _offsets.GetValueOrDefault(man.Id).Aim;
                knot.Add(new Figure(man.Id, knot.Count, ground, aim, held));
            }
        }

        Open(knot);

        Dictionary<WarriorId, ScenePoint> aims = knot.ToDictionary(
            figure => figure.Id,
            figure => new ScenePoint(figure.X - figure.Ground.X, figure.Y - figure.Ground.Y));

        Dictionary<WarriorId, FieldSpot> spots = [];

        foreach (CombatantSnapshot man in men)
        {
            ScenePoint shown = _offsets.GetValueOrDefault(man.Id).Shown;

            // A man who is down is let fall clear of those already lying, and then stays: a body does not slide
            // once it is on the ground. One who is leaving
            // has nothing asked of him, so he closes onto his own ground and is seen to cross the edge
            // where he does cross it.
            if (man.State != CombatState.Dead)
            {
                ScenePoint aim = aims.GetValueOrDefault(man.Id);
                shown = new ScenePoint(
                    shown.X + ((aim.X - shown.X) * step),
                    shown.Y + ((aim.Y - shown.Y) * step));
                _offsets[man.Id] = (aim, shown);
            }
            else
            {
                if (!_rests.TryGetValue(man.Id, out ScenePoint rest))
                {
                    rest = RestFor(choreography.Layout.Project(man.Position), shown);
                    _rests[man.Id] = rest;
                    _lying.Add(new ScenePoint(
                        choreography.Layout.Project(man.Position).X + rest.X,
                        choreography.Layout.Project(man.Position).Y + rest.Y));
                }

                float falling = 1f - MathF.Exp(-Drop * (float)delta);
                shown = new ScenePoint(shown.X + ((rest.X - shown.X) * falling), shown.Y + ((rest.Y - shown.Y) * falling));
                _offsets[man.Id] = (rest, shown);
            }

            // The lean of a gathered blow is the choreography's own decoration and belongs to the figure,
            // not to the ground: the mark on the ground stays where the core says he is.
            ScenePoint ground = choreography.Layout.Project(man.Position);
            ScenePoint leaning = choreography.PositionFor(man);

            spots[man.Id] = new FieldSpot(
                ground,
                new ScenePoint(leaning.X + shown.X, leaning.Y + shown.Y));
        }

        return spots;
    }

    /// <summary>The offset a man comes to rest with: the nearest one that leaves the men already down in sight.</summary>
    private ScenePoint RestFor(ScenePoint ground, ScenePoint shown)
    {
        ScenePoint best = shown;
        float least = float.MaxValue;

        for (int across = -4; across <= 4; across++)
        {
            for (int back = -4; back <= 4; back++)
            {
                float x = Math.Clamp(ground.X + shown.X + (across * BodyX / 4), EdgeRoom, layout.Width - EdgeRoom);
                float y = Math.Clamp(ground.Y + shown.Y + (back * BodyY / 2), layout.BackGroundY + RopeRoom, layout.FrontGroundY);
                ScenePoint to = new(
                    Math.Clamp(x - ground.X, -LimitX, LimitX),
                    Math.Clamp(y - ground.Y, -LimitY, LimitY));

                float cost = 0;
                foreach (ScenePoint one in _lying)
                {
                    float dx = (ground.X + to.X - one.X) / BodyX;
                    float dy = (ground.Y + to.Y - one.Y) / BodyY;
                    cost += Math.Max(0, 1 - MathF.Sqrt((dx * dx) + (dy * dy))) * 4;
                }

                // Of two free places the nearer one: he falls where he stood, or as near to it as he can.
                cost += (MathF.Abs(to.X - shown.X) / BodyX) + (MathF.Abs(to.Y - shown.Y) / BodyY * 0.5f);
                if (cost < least)
                {
                    (best, least) = (to, cost);
                }
            }
        }

        return best;
    }

    /// <summary>The depth scale of a drawn spot, read back off the layout's own projection.</summary>
    public float ScaleAt(in ScenePoint drawn)
    {
        float back = (layout.FrontGroundY - drawn.Y) / (layout.FrontGroundY - layout.BackGroundY);
        return 1f - (Math.Clamp(back, 0f, 1f) * (1f - layout.BackScale));
    }

    /// <summary>Is he one of the men standing in the fight, rather than down or on his way out of it?</summary>
    private static bool InTheKnot(in CombatantSnapshot man) =>
        man.IsActive && man.State != CombatState.Retreating;

    /// <summary>Pushes the men apart until each can be seen, or until the limits say no further.</summary>
    private void Open(List<Figure> knot)
    {
        if (knot.Count < 2)
        {
            foreach (Figure alone in knot)
            {
                Hold(alone);
            }

            return;
        }

        List<Figure> across = [.. knot.OrderBy(one => one.KeyX).ThenBy(one => one.Place)];

        // Men on exactly one spot are laid out alternately near and far; ordered the same way across and
        // back they would open into a single slanting line.
        List<Figure> back = [.. knot.OrderBy(one => one.KeyY).ThenBy(one => one.Place & 1).ThenBy(one => one.Place)];

        for (int i = 0; i < knot.Count; i++)
        {
            across[i].Across = i;
            back[i].Back = i;
        }

        for (int round = 0; round < Rounds; round++)
        {
            for (int a = 0; a < knot.Count; a++)
            {
                for (int b = a + 1; b < knot.Count; b++)
                {
                    Part(knot[a], knot[b]);
                }
            }

            Straighten(across, one => one.X, (one, value) => one.X = value);
            Straighten(back, one => one.Y, (one, value) => one.Y = value);

            foreach (Figure one in knot)
            {
                Hold(one);
            }
        }
    }

    /// <summary>Pushes one overlapping pair apart, along the way they already stand.</summary>
    private void Part(Figure a, Figure b)
    {
        float dx = (b.X - a.X) / ReachX;
        float dy = (b.Y - a.Y) / ReachY;
        float apart = MathF.Sqrt((dx * dx) + (dy * dy));

        if (apart >= 1f)
        {
            return;
        }

        float push = (1f - apart) * 0.5f;

        if (apart < 0.05f)
        {
            // Two men on one spot have no way between them, so their order says which way each goes.
            dx = a.Across < b.Across ? 0.6f : -0.6f;
            dy = a.Back < b.Back ? 0.8f : -0.8f;
        }

        // One man straight behind another is hidden by him and by the plate over his head, however far back
        // the field lets him be pushed. Such a pair is always parted a little to the side as well.
        float side = Math.Max(MathF.Abs(dx), LeastAside);
        dx = a.Across < b.Across ? side : -side;
        float length = MathF.Sqrt((dx * dx) + (dy * dy));

        float x = dx / length * push * ReachX;
        float y = dy / length * push * ReachY;

        a.X -= x;
        a.Y -= y;
        b.X += x;
        b.Y += y;
    }

    /// <summary>
    /// Puts a line of men back in their order: whoever has been pushed past his neighbour meets him
    /// halfway instead.
    /// </summary>
    private static void Straighten(List<Figure> line, Func<Figure, float> read, Action<Figure, float> write)
    {
        List<(float Sum, int Count)> runs = [];

        foreach (Figure one in line)
        {
            (float Sum, int Count) run = (read(one), 1);

            while (runs.Count > 0 && runs[^1].Sum / runs[^1].Count > run.Sum / run.Count)
            {
                run = (run.Sum + runs[^1].Sum, run.Count + runs[^1].Count);
                runs.RemoveAt(runs.Count - 1);
            }

            runs.Add(run);
        }

        int at = 0;

        foreach ((float sum, int count) in runs)
        {
            for (int i = 0; i < count; i++)
            {
                write(line[at++], sum / count);
            }
        }
    }

    /// <summary>Keeps a figure on the field, and always within reach of his own ground.</summary>
    private void Hold(Figure one)
    {
        float x = Math.Clamp(one.X, EdgeRoom, layout.Width - EdgeRoom);
        float y = Math.Clamp(one.Y, layout.BackGroundY + RopeRoom, layout.FrontGroundY);

        one.X = Math.Clamp(x, one.Ground.X - LimitX, one.Ground.X + LimitX);
        one.Y = Math.Clamp(y, one.Ground.Y - LimitY, one.Ground.Y + LimitY);
    }

    /// <summary>One man while the frame is being worked out.</summary>
    private sealed class Figure
    {
        public Figure(WarriorId id, int place, ScenePoint ground, ScenePoint aim, float held)
        {
            Id = id;
            Place = place;
            Ground = ground;
            X = ground.X + (aim.X * held);
            Y = ground.Y + (aim.Y * held);
            KeyX = ground.X + (aim.X * Memory);
            KeyY = ground.Y + (aim.Y * Memory);
        }

        public WarriorId Id { get; }

        /// <summary>His place in the battle's own order, which never changes during a fight.</summary>
        public int Place { get; }

        public ScenePoint Ground { get; }

        public float KeyX { get; }

        public float KeyY { get; }

        public float X { get; set; }

        public float Y { get; set; }

        /// <summary>His place counted from the left.</summary>
        public int Across { get; set; }

        /// <summary>His place counted from the far edge.</summary>
        public int Back { get; set; }
    }
}

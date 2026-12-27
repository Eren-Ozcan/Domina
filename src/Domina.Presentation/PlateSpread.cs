using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>One man's plate, asking for a place over the field.</summary>
/// <param name="Feet">Where his feet are painted.</param>
/// <param name="Head">How high over them the top of his head is.</param>
/// <param name="Wide">How wide the plate is, which is a matter of his name.</param>
/// <param name="Face">The middle of his face as he is bent now; <c>null</c> for a man standing straight.</param>
/// <param name="Body">
/// Reads his body as he is posed now, arms and weapon with it; <c>null</c> when nobody can say. It is asked for when his
/// turn comes and not every frame, since going over a whole figure is the dear part. What it gives is used up at once.
/// </param>
public readonly record struct PlateAsk(
    WarriorId Id,
    ScenePoint Feet,
    float Head,
    float Wide,
    ScenePoint? Face = null,
    Func<IReadOnlyList<BodyPiece>>? Body = null);

/// <summary>
/// Finds every name plate a place where it hides nobody's face, no other plate, and as little as it can of the men.
/// </summary>
/// <remarks>
/// <para>
/// A plate over a man's head is in front of whoever stands behind him, and in a crowd that is another man's
/// head, or his arm and the weapon in it. So a plate gives way: to the side, up, or down beside its own man's
/// head, whichever is nearest. What it may not do comes in this order: cover a face, cover a plate, cover a body.
/// </para>
/// <para>
/// A plate keeps the place it has until another is clearly better, and slides there: one that chose afresh
/// every frame would hop about while it is being read. A body is never still, so what a place covers of the men is
/// read over the last moments and not off one frame: a sword that swings past sends no plate away.
/// </para>
/// <para>
/// For the same reason the men take turns: each is looked at, and his plate given its best place, a few times a
/// second, and never all of them in one frame. Faces and other plates do not wait for a turn. They are looked at
/// every frame, and a plate that has come to lie on one moves in that frame.
/// </para>
/// </remarks>
public sealed class PlateSpread
{
    /// <summary>How high a plate is.</summary>
    public const float High = 40f;

    /// <summary>How far over the crown of a man the top of his plate is, with nobody in the way.</summary>
    private const float Over = 52f;

    /// <summary>The air a new place should have round it. The place a plate already has needs none: a touch is what moves it.</summary>
    private const float Air = 8f;

    /// <summary>What is left between two plates that met on their way.</summary>
    private const float Gap = 2f;

    /// <summary>What a head or a plate inside that air counts, against one that is covered.</summary>
    private const float AirShare = 0.03f;

    /// <summary>What one on the way to a new place counts: a plate goes round a face where it can.</summary>
    private const float PathShare = 0.02f;

    /// <summary>What the plate of a man further in front counts, which has still to choose and can give way itself.</summary>
    private const float LaterShare = 0.3f;

    /// <summary>A head's share of a man's height, across and down.</summary>
    private const float HeadShare = 0.22f;

    /// <summary>
    /// What a covered point of a head, of a plate and of another man costs, against a step out of place. They are so
    /// far apart that a sliver of the one weighs more than the whole of the next.
    /// </summary>
    private const float HeadCost = 1000f;

    private const float PlateCost = 10f;

    private const float BodyCost = 0.18f;

    /// <summary>What a covered point of the man himself costs: the plate is his, and over his own shoulder it misleads nobody.</summary>
    private const float OwnCost = 0.04f;

    /// <summary>
    /// How far from its man a plate still reads as his by itself. From there on every step costs more than twice the
    /// first ones: the clear sky over a crowd is of no use to a plate nobody can follow home.
    /// </summary>
    private const float Near = 160f;

    /// <summary>
    /// What a point nearer to another man's head than to its own man's costs, and the most of it: there a plate reads
    /// as the other man's, whatever ties it to its own.
    /// </summary>
    private const float StrangerCost = 1f;

    private const float StrangerMost = 90f;

    /// <summary>How much better a new place has to be before a plate leaves the one it has.</summary>
    private const float Settled = 140f;

    /// <summary>How long a plate stays before a body, or its own place standing empty, may move it again, in seconds.</summary>
    private const float Rest = 1.5f;

    /// <summary>The clear room round its own place that calls a plate home again.</summary>
    private const float Home = 16f;

    /// <summary>How fast a plate goes to its new place, in e-foldings a second.</summary>
    private const float Ease = 10f;

    /// <summary>How fast what is seen of the bodies replaces what was seen before, in e-foldings a second.</summary>
    private const float Look = 1.8f;

    /// <summary>How long it is from one turn of a man to his next, in seconds.</summary>
    private const float Turn = 0.14f;

    /// <summary>The most turns taken in one frame, however long the frame was: a slow machine is not given more to do.</summary>
    private const int MostTurns = 2;

    /// <summary>How long a plate that found nothing better than to lie on a face or a plate waits before it looks again.</summary>
    private const float Again = 0.05f;

    private const float LeastX = -150f;
    private const float MostX = 150f;
    private const float LeastY = -138f;
    private const float MostY = 69f;

    /// <summary>The places looked at, from its own: down beside the head, and up to three plates' height over it.</summary>
    private static readonly (float X, float Y)[] Ways =
        [.. from y in new[] { 0f, -23f, -46f, -69f, -92f, -115f, LeastY, 23f, 46f, MostY }
            from x in new[] { 0f, -25f, 25f, -50f, 50f, -75f, 75f, -100f, 100f, -125f, 125f, LeastX, MostX }
            select (x, y)];

    private readonly Dictionary<WarriorId, Kept> _kept = [];

    /// <summary>The men of this frame, from the back of the field to the front.</summary>
    private readonly List<Kept> _men = [];

    private readonly BodyCover _bodies = new();

    private readonly Dictionary<WarriorId, ScenePoint> _places = [];

    /// <summary>The ways out tried for a plate that has met another: how far across, and how far down.</summary>
    private readonly List<float> _across = [];

    private readonly List<float> _down = [];

    /// <summary>The part of a turn that is owed since the last one.</summary>
    private float _owed;

    private float _clock;

    /// <summary>How wide the field is: no plate is moved over either end of it.</summary>
    public float Wide { get; init; } = 1920f;

    /// <summary>The middle of a plate's upper edge when nothing is in its way.</summary>
    public static ScenePoint OverHead(ScenePoint feet, float head) => new(feet.X, feet.Y - head - Over);

    /// <summary>Works out the frame's places: the middle of the upper edge of each plate.</summary>
    /// <remarks>What it gives is written over by the next call.</remarks>
    /// <param name="top">The line no plate is moved above.</param>
    public IReadOnlyDictionary<WarriorId, ScenePoint> Place(IReadOnlyList<PlateAsk> asks, float top, double delta)
    {
        ArgumentNullException.ThrowIfNull(asks);

        _clock += (float)delta;
        Muster(asks);
        TakeTurns(top, (float)delta);

        float step = 1f - MathF.Exp(-Ease * (float)delta);
        _places.Clear();
        for (int man = 0; man < _men.Count; man++)
        {
            Kept kept = _men[man];
            bool fresh = kept.Way < 0;
            if (fresh || MustGiveWay(man, top))
            {
                kept.Asked = _clock;
                Go(kept, Choose(man, top));
            }

            (float X, float Y) way = Ways[kept.Way];
            kept.Shown = fresh
                ? new ScenePoint(way.X, way.Y)
                : new ScenePoint(kept.Shown.X + ((way.X - kept.Shown.X) * step), kept.Shown.Y + ((way.Y - kept.Shown.Y) * step));
        }

        KeepApart(top);
        foreach (Kept kept in _men)
        {
            _places[kept.Ask.Id] = new ScenePoint(kept.Home.X + kept.Shown.X, kept.Home.Y + kept.Shown.Y);
        }

        return _places;
    }

    /// <summary>Sees to it that no two plates are drawn over each other, on their way to a place or carried there by their men.</summary>
    /// <remarks>
    /// The places are chosen apart, but a plate slides to its own and may meet another on the way. The one of the man
    /// further in front is then drawn beside the other, on the side that is the shortest way out, and slides on from there.
    /// </remarks>
    private void KeepApart(float top)
    {
        for (int man = 1; man < _men.Count; man++)
        {
            Kept kept = _men[man];
            if (Clear(man, kept.Shown))
            {
                continue;
            }

            // The shortest way out of all of them is along the edge of one, or in the corner between two.
            _across.Clear();
            _down.Clear();
            _across.Add(kept.Shown.X);
            _down.Add(kept.Shown.Y);
            for (int other = 0; other < man; other++)
            {
                Box its = ShownOf(_men[other]);
                float left = kept.Home.X - (kept.Ask.Wide / 2);
                _across.Add(its.X - kept.Ask.Wide - Gap - left);
                _across.Add(its.X + its.Wide + Gap - left);
                _down.Add(its.Y - High - Gap - kept.Home.Y);
                _down.Add(its.Y + High + Gap - kept.Home.Y);
            }

            ScenePoint best = kept.Shown;
            float least = float.MaxValue;
            foreach (float x in _across)
            {
                foreach (float y in _down)
                {
                    float far = MathF.Abs(x - kept.Shown.X) + MathF.Abs(y - kept.Shown.Y);
                    ScenePoint at = new(x, y);
                    if (far < least && OnTheField(at, kept, top) && Clear(man, at))
                    {
                        (best, least) = (at, far);
                    }
                }
            }

            kept.Shown = best;
        }
    }

    /// <summary>Would a plate drawn there lie on none of the plates of the men further back?</summary>
    private bool Clear(int man, ScenePoint shown)
    {
        Box box = PlateOf(_men[man], (shown.X, shown.Y));
        for (int other = 0; other < man; other++)
        {
            if (box.Shared(ShownOf(_men[other])) > 0)
            {
                return false;
            }
        }

        return true;
    }

    private static Box ShownOf(Kept kept) => PlateOf(kept, (kept.Shown.X, kept.Shown.Y));

    /// <summary>Reads where everybody is now, and puts them in order from the back of the field to the front.</summary>
    /// <remarks>The ones behind choose first: they have the least room to give way in.</remarks>
    private void Muster(IReadOnlyList<PlateAsk> asks)
    {
        // One who is no longer asked for is down or gone, and covers nothing any more.
        foreach (Kept one in _men)
        {
            one.Here = false;
        }

        for (int i = 0; i < asks.Count; i++)
        {
            PlateAsk ask = asks[i];
            if (!_kept.TryGetValue(ask.Id, out Kept? kept))
            {
                _kept[ask.Id] = kept = new Kept { Number = _kept.Count, Looked = -1, Asked = float.MinValue };
            }

            kept.Ask = ask;
            kept.Home = OverHead(ask.Feet, ask.Head);
            kept.Face = HeadOf(ask);
            if (!kept.Here && !_men.Contains(kept))
            {
                _men.Add(kept);
            }

            kept.Here = true;
        }

        for (int i = _men.Count - 1; i >= 0; i--)
        {
            if (!_men[i].Here)
            {
                _bodies.Lay(_men[i].Number, []);
                _men.RemoveAt(i);
            }
        }

        // They are in last frame's order already, all but one or two.
        for (int i = 1; i < _men.Count; i++)
        {
            for (int at = i; at > 0 && Before(_men[at], _men[at - 1]); at--)
            {
                (_men[at], _men[at - 1]) = (_men[at - 1], _men[at]);
            }
        }
    }

    private static bool Before(Kept one, Kept other) =>
        one.Ask.Feet.Y < other.Ask.Feet.Y || (one.Ask.Feet.Y == other.Ask.Feet.Y && one.Ask.Id.Value < other.Ask.Id.Value);

    /// <summary>Gives the men who have waited longest their turn, as many as the time since the last frame is worth.</summary>
    private void TakeTurns(float top, float delta)
    {
        _owed = Math.Min(_owed + (delta * _men.Count / Turn), MostTurns);
        for (; _owed >= 1; _owed--)
        {
            int next = -1;
            for (int man = 0; man < _men.Count; man++)
            {
                if (_men[man].Way >= 0 && (next < 0 || _men[man].Looked < _men[next].Looked))
                {
                    next = man;
                }
            }

            if (next < 0)
            {
                return;
            }

            // The first look stands as it is and is acted on at once; before it a plate only knows of faces and plates.
            // After that it goes by the time since he was last looked at, so that the frame rate and the number of men do not matter.
            Kept kept = _men[next];
            _bodies.Lay(kept.Number, kept.Ask.Body?.Invoke() ?? []);
            bool first = kept.Looked < 0;
            Watch(kept, first ? 1f : 1f - MathF.Exp(-Look * (_clock - kept.Looked)));
            kept.Looked = _clock;
            if (first)
            {
                // The place it was given blind has no claim to be kept.
                kept.Way = -1;
            }

            if (first || _clock - kept.Since >= Rest)
            {
                Go(kept, Choose(next, top));
            }
        }
    }

    private void Go(Kept kept, int way)
    {
        if (way != kept.Way)
        {
            (kept.Way, kept.Since) = (way, _clock);
        }
    }

    /// <summary>Has a face or a plate from further back come under this one, or has it gone off the field?</summary>
    private bool MustGiveWay(int man, float top)
    {
        Kept kept = _men[man];
        return _clock - kept.Asked >= Again
            && (!Fits(kept.Way, kept, top) || HardCost(PlateOf(kept, Ways[kept.Way]), man) > 0);
    }

    /// <summary>Reads what each place would cover of the men, on top of what it would have covered a moment ago.</summary>
    /// <param name="fresh">How much of what is seen now replaces what was seen before, 0 to 1.</param>
    private void Watch(Kept kept, float fresh)
    {
        // A man bent over his blow is looked for where his head is, and a plate out of its place goes to that side of him.
        PlateAsk ask = kept.Ask;
        Box head = kept.Face;
        ScenePoint upright = new(ask.Feet.X, ask.Feet.Y - ask.Head + (head.High / 2));
        kept.Lean = new ScenePoint(
            kept.Lean.X + ((head.X + (head.Wide / 2) - upright.X - kept.Lean.X) * fresh),
            kept.Lean.Y + ((head.Y + (head.High / 2) - upright.Y - kept.Lean.Y) * fresh));

        float left = kept.Home.X - (ask.Wide / 2);
        _bodies.Sum(kept.Number, left + LeastX, kept.Home.Y + LeastY, ask.Wide + MostX - LeastX, High + MostY - LeastY);
        for (int way = 0; way < Ways.Length; way++)
        {
            (float x, float y) = Ways[way];
            (float others, float own) = _bodies.Under(left + x, kept.Home.Y + y, ask.Wide, High);
            kept.Others[way] += (others - kept.Others[way]) * fresh;
            kept.Own[way] += (own - kept.Own[way]) * fresh;
        }
    }

    private int Choose(int man, float top)
    {
        Kept kept = _men[man];

        // With nobody near its own place a plate goes back there, however well it lies where it is.
        if (kept.Others[0] < Speck && HardCost(PlateOf(kept, Ways[0]).Grown(Home), man, itself: false) <= 0)
        {
            return 0;
        }

        int best = 0;
        float least = float.MaxValue;

        for (int way = 0; way < Ways.Length; way++)
        {
            // What is known without looking at anybody comes first: most places are lost on it already.
            bool has = way == kept.Way;
            float cost = (kept.Others[way] * BodyCost)
                + (kept.Own[way] * OwnCost)
                + AwayCost(Ways[way].X - kept.Lean.X, Ways[way].Y - kept.Lean.Y)
                - (has ? Settled : 0);
            if (cost >= least || !Fits(way, kept, top))
            {
                continue;
            }

            Box plate = PlateOf(kept, Ways[way]);
            cost += HardCost(plate, man) + LaterCost(plate, man) + StrangeCost(plate, man);
            if (!has && cost < least)
            {
                cost += HardCost(plate.Grown(Air), man) * AirShare;
                cost += kept.Way < 0 ? 0 : HardCost(PlateOf(kept, Between(kept.Shown, Ways[way])), man) * PathShare;
            }

            if (cost < least)
            {
                (best, least) = (way, cost);
            }
        }

        return best;
    }

    private static (float X, float Y) Between(ScenePoint from, (float X, float Y) to) => ((from.X + to.X) / 2, (from.Y + to.Y) / 2);

    /// <summary>What a place may still cover of the men and count as clear.</summary>
    private const float Speck = 40f;

    private static float AwayCost(float x, float y)
    {
        float away = MathF.Abs(x) + (MathF.Abs(y) * 1.2f);
        return away + (away * away / Near);
    }

    private float StrangeCost(Box plate, int man)
    {
        float nearest = float.MaxValue;
        for (int other = 0; other < _men.Count; other++)
        {
            nearest = other == man ? nearest : MathF.Min(nearest, plate.Far(_men[other].Face));
        }

        return Math.Clamp((plate.Far(_men[man].Face) - nearest) * StrangerCost, 0, StrangerMost);
    }

    /// <summary>Is the place on the field and under the cards? Its own place always is.</summary>
    private bool Fits(int way, Kept kept, float top) =>
        way == 0 || OnTheField(new ScenePoint(Ways[way].X, Ways[way].Y), kept, top);

    private bool OnTheField(ScenePoint way, Kept kept, float top)
    {
        (float x, float y) = (way.X, way.Y);
        return (y >= 0 || kept.Home.Y + y >= top)
            && (x >= 0 || kept.Home.X + x - (kept.Ask.Wide / 2) >= 0)
            && (x <= 0 || kept.Home.X + x + (kept.Ask.Wide / 2) <= Wide);
    }

    /// <summary>What a box covers of the faces, and of the plates of the men further back.</summary>
    /// <param name="itself">Does his own face count too?</param>
    private float HardCost(Box box, int man, bool itself = true)
    {
        float cost = 0;
        for (int other = 0; other < _men.Count; other++)
        {
            Kept one = _men[other];
            cost += other == man && !itself ? 0 : one.Face.Shared(box) * HeadCost;
            cost += other < man && one.Way >= 0 ? PlateOf(one, Ways[one.Way]).Shared(box) * PlateCost : 0;
        }

        return cost;
    }

    /// <summary>What a box covers of the plates of the men further in front.</summary>
    private float LaterCost(Box box, int man)
    {
        float cost = 0;
        for (int other = man + 1; other < _men.Count; other++)
        {
            Kept one = _men[other];
            cost += one.Way >= 0 ? PlateOf(one, Ways[one.Way]).Shared(box) * PlateCost * LaterShare : 0;
        }

        return cost;
    }

    private static Box PlateOf(Kept kept, (float X, float Y) way) =>
        new(kept.Home.X + way.X - (kept.Ask.Wide / 2), kept.Home.Y + way.Y, kept.Ask.Wide, High);

    private static Box HeadOf(PlateAsk ask)
    {
        float size = ask.Head * HeadShare;
        ScenePoint face = ask.Face ?? new ScenePoint(ask.Feet.X, ask.Feet.Y - ask.Head + (size / 2));
        return new Box(face.X - (size / 2), face.Y - (size / 2), size, size);
    }

    /// <summary>What is remembered of one man's plate.</summary>
    private sealed class Kept
    {
        /// <summary>The place it has, or is on its way to; under zero before it has any.</summary>
        public int Way { get; set; } = -1;

        /// <summary>Where it is seen, from its own place.</summary>
        public ScenePoint Shown { get; set; }

        /// <summary>How far from where it is on a man standing straight his head has been of late.</summary>
        public ScenePoint Lean { get; set; }

        /// <summary>What he asks for this frame, and what follows from it: his plate's own place and the box round his head.</summary>
        public PlateAsk Ask { get; set; }

        public ScenePoint Home { get; set; }

        public Box Face { get; set; }

        /// <summary>His number among the bodies.</summary>
        public int Number { get; init; }

        /// <summary>Is he asked for this frame?</summary>
        public bool Here { get; set; }

        /// <summary>When it came to its place, when his turn was last (under zero before the first), and when it last had to give way, on the clock of the plates.</summary>
        public float Since { get; set; }

        public float Looked { get; set; }

        public float Asked { get; set; }

        /// <summary>What each place covers of the other men, and of the man himself.</summary>
        public float[] Others { get; } = new float[Ways.Length];

        public float[] Own { get; } = new float[Ways.Length];
    }

    private readonly record struct Box(float X, float Y, float Wide, float High)
    {
        /// <summary>The same with room round it.</summary>
        public Box Grown(float by) => new(X - by, Y - by, Wide + (2 * by), High + (2 * by));

        /// <summary>How far the middle of the one is from the middle of the other.</summary>
        public float Far(Box other)
        {
            float x = X + (Wide / 2) - other.X - (other.Wide / 2);
            float y = Y + (High / 2) - other.Y - (other.High / 2);
            return MathF.Sqrt((x * x) + (y * y));
        }

        /// <summary>How much of the one the other covers.</summary>
        public float Shared(Box other) =>
            Math.Max(0, Math.Min(X + Wide, other.X + other.Wide) - Math.Max(X, other.X))
            * Math.Max(0, Math.Min(Y + High, other.Y + other.High) - Math.Max(Y, other.Y));
    }
}

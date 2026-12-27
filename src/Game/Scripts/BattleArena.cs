using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Game.Combat;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The scene that turns phase 1's event stream into a watchable fight.
/// </summary>
/// <remarks>
/// <para>
/// <b>The arrow points one way:</b> this class consumes the core, the core knows nothing of this class.
/// The visualisation cannot change the fight's outcome — the single exception is the player's "pull
/// out" command, and that goes through <see cref="ILiveFight.CommandRetreat"/> (see CLAUDE.md → Architecture rule).
/// </para>
/// <para>
/// The fight is <b>stepped in real time</b>, not run in advance and replayed: because the player can
/// intervene while the fight runs, the decision has to land in the live simulation.
/// </para>
/// <para>
/// The visuals are driven by two channels: the <b>continuous</b> state from the snapshots (pose,
/// position, health), the <b>instant</b> reactions from the event stream (<see cref="ReactionReader"/>).
/// That separation must hold — events are one-off and cannot be replayed.
/// </para>
/// <para>
/// The decisions themselves are not here but in <c>Domina.Presentation</c>: who stands where, which
/// event produces which reaction, what the key says. What is left to this class is building the scene
/// and applying the result to the nodes — so the presentation logic can be tested without opening the engine.
/// </para>
/// </remarks>
public sealed partial class BattleArena : Node2D
{
    private static readonly Color PlayerTint = new(0.42f, 0.62f, 0.86f);
    private static readonly Color EnemyTint = new(0.80f, 0.38f, 0.34f);

    /// <summary>
    /// The layer the set is drawn on. It must be under <b>every</b> man on the field.
    /// </summary>
    /// <remarks>
    /// A man's draw order is minus his depth times <see cref="ArenaChoreography.DepthStep"/>
    /// (<see cref="ArenaChoreography.DrawOrderFor"/>), so a warrior standing at the back of the plane
    /// sits at a z of about -2520. Anything painted at a shallower depth than that swallows him: the set
    /// is put below the whole range (Godot's floor is -4096) rather than at a number that happens to
    /// work for the front rank.
    /// </remarks>
    internal const int SetZ = -3500;

    /// <summary>
    /// How far off his own depth a man on the narrow bridge may be painted: any further and he would stand on
    /// the water. The knot opens along the deck there.
    /// </summary>
    private const float OnTheDeck = 10f;

    /// <summary>
    /// How far under the living the dead are drawn: past the deepest order a living man can have, and
    /// still over the set.
    /// </summary>
    private const int UnderTheLiving = 1700;

    /// <summary>The draw order of what is in the air: over every man, under the name plates.</summary>
    private const int OverTheMen = 3900;

    /// <summary>Where a missile left the hand, kept on its own node.</summary>
    private static readonly StringName LeftFrom = "left_from";

    /// <summary>The same for one that missed: where it passed its man, where it goes in, how long that takes, and that it has.</summary>
    private static readonly StringName WentPast = "went_past";

    private static readonly StringName GoesInto = "goes_into";

    private static readonly StringName Takes = "takes";

    private static readonly StringName Lies = "lies";

    /// <summary>Where the HUD's cards end, two rows deep: nothing of the field is drawn above it.</summary>
    private const float UnderTheCards = 335f;

    /// <summary>How much of the window's foot the log and the order take.</summary>
    private const float FootBand = 194f;

    /// <summary>What a man on the near edge draws under his feet: the lower half of his ring.</summary>
    private const float FootRing = 26f;

    private readonly Dictionary<WarriorId, WarriorRig> _rigs = [];

    /// <summary>Reads the ground each figure covers, for the plates over them.</summary>
    private readonly Dictionary<WarriorId, Func<IReadOnlyList<BodyPiece>>> _reach = [];

    private readonly ReactionReader _reactions = new();

    /// <summary>How each man was killed, which is how he falls.</summary>
    private DeathReader _deaths = null!;

    /// <summary>What is heard, and what flies off a blow.</summary>
    private FightCueReader _cues = null!;

    private FightSound _sound = null!;

    /// <summary>Who still has plate on his body.</summary>
    private readonly HashSet<WarriorId> _plated = [];

    /// <summary>What flies off a blow later than its event: the dust under a man who falls.</summary>
    private readonly List<(double Left, FightCue Cue)> _bursts = [];

    /// <summary>What turns real time into the fight's steps, and what makes it stand still.</summary>
    private readonly FightPace _pace = new();

    private readonly FieldMarks _rings = new() { Underfoot = true, ZIndex = SetZ + 2 };

    private readonly FieldMarks _plates = new() { ZIndex = 4000, Top = UnderTheCards };

    private readonly Dictionary<WarriorId, string> _marks = [];

    /// <summary>What each man has in his hand while it is not empty: his own weapon, or one he took up.</summary>
    private readonly Dictionary<WarriorId, ItemArtKind> _held = [];

    /// <summary>What lies on the ground, by the thing the fight keeps for it.</summary>
    private readonly Dictionary<GroundWeapon, Node2D> _fallen = [];

    /// <summary>What is in the air, by the fight's own events.</summary>
    private readonly ProjectileTracker _air = new();

    private readonly Dictionary<ProjectileView, Node2D> _missiles = [];

    private int _eventsRead;

    private ArenaChoreography _choreography = null!;
    private FieldSpread _spread = null!;
    private BattleSetup _setup = null!;
    private ILiveFight _battle = null!;
    private BattleHud _hud = null!;
    private bool _reported;

    /// <summary>Seconds since the last blow.</summary>
    private double _over;

    /// <summary>How long after the last blow the living step off the dead: the last man is down by then and every stroke finished.</summary>
    private const double StepsAsideAt = 0.9;

    /// <summary>Who walks aside after the fight, and where; <c>null</c> until it is time.</summary>
    private Dictionary<WarriorId, AsideWalk>? _aside;

    /// <summary>The fight's seed. The same seed gives the same fight — watching it again is free.</summary>
    [Export]
    public long Seed { get; set; } = 20260806;

    /// <summary>Playback speed. 1 = real time; for speeding up while looking at balance.</summary>
    [Export]
    public double SpeedMultiplier { get; set; } = 1.0;

    /// <summary>
    /// The fight to play. If <c>null</c>, the demo roster is built.
    /// </summary>
    /// <remarks>
    /// The expedition layer sets the fight up with <c>Expedition.Prepare</c> and hands it here; the
    /// arena does no setup, it only plays. If the arena built its own roster, the fight watched and the
    /// fight the dojo closed its books on would be two different fights.
    /// </remarks>
    public BattleSetup? Bout { get; set; }

    /// <summary>Is this a bout of the last night? The order costs something else there, and says so.</summary>
    public bool LastNight { get; set; }

    /// <summary>The crowd watching the fight; <c>null</c> for a fight no crowd judges, and nothing is shown of one.</summary>
    public FightCrowd? Crowd { get; set; }

    /// <summary>How much of what a blade does is drawn. Set before the fight and not changed in it.</summary>
    public GoreLevel Gore { get; set; } = GoreLevel.AsDrawn;

    /// <summary>
    /// Called when the fight ends — this is the side that closes the books.
    /// </summary>
    /// <remarks>
    /// The arena writes no accounting (death, infirmary, reward, day): <c>Expedition.Settle</c> does
    /// that. The only thing that comes out of here is the <b>raw result</b>.
    /// </remarks>
    public Action<BattleResult>? Finished { get; set; }

    /// <summary>Called with the second of the fight the pull-out key was pressed at, refused presses included.</summary>
    public Action<double>? Pulled { get; set; }

    public override void _Ready()
    {
        // The roster is built once: the rigs and the fight must see the same warrior objects.
        _setup = Bout ?? DemoRoster.Setup();

        // The command line only drives the demo fight: the seed of a fight coming from the expedition
        // layer is the day's seed and cannot be changed from outside — the same save must give the same fight.
        if (Bout is null)
        {
            ArenaArguments arguments = ArenaArguments.Parse(OS.GetCmdlineUserArgs());
            Seed = arguments.Seed ?? Seed;
            SpeedMultiplier = arguments.SpeedMultiplier ?? SpeedMultiplier;
            Gore = arguments.Gore;
        }

        _battle = EngineFightRunner.Open(_setup, new SeededRandom((ulong)Seed));
        _choreography = new ArenaChoreography(new ArenaLayout());
        _spread = _setup.Field == FieldFeature.Bridge
            ? new FieldSpread(_choreography.Layout) { LimitY = OnTheDeck }
            : new FieldSpread(_choreography.Layout);

        BuildArena();
        SpawnRigs();
        AddChild(_rings);
        AddChild(_plates);
        Centre();
        GetViewport().SizeChanged += Centre;

        _hud = new BattleHud();
        AddChild(_hud);
        _hud.Build(_battle, _setup, Seed, LastNight, CommandRetreat, _pace, Crowd);

        Dictionary<WarriorId, ItemArtKind> carried = new(_held);
        _deaths = new DeathReader(id => carried.GetValueOrDefault(id));
        _cues = new FightCueReader(id => _held.GetValueOrDefault(id), _plated.Contains);
        _sound = new FightSound { Lit = ArenaArt.Flames(_choreography.Layout, _setup.Field, _setup.Tuning).Any(), Watched = Crowd is not null };
        AddChild(_sound);

        GD.Print($"Fight started: seed {Seed}, {_rigs.Count} warriors on the field.");
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Centre;

    /// <summary>
    /// Stands the field in the middle of the window. The arena is 1920 wide whatever the screen is, so
    /// on a wide one it would otherwise sit against the left edge with nothing beside it.
    /// </summary>
    /// <remarks>
    /// The large letters make the canvas lower while the two bands of the HUD stay as deep as they are,
    /// so the field is drawn smaller there: it always fits between the cards and the foot band. Only the
    /// drawing shrinks; the fight knows nothing of it.
    /// </remarks>
    private void Centre()
    {
        Vector2 window = GetViewportRect().Size;
        float open = _choreography.Layout.FrontGroundY + FootRing - UnderTheCards;
        float left = window.Y - FootBand - UnderTheCards;
        float scale = Mathf.Clamp(left / open, 0.5f, 1f);

        Scale = new Vector2(scale, scale);
        Position = new Vector2(
            (window.X - (_choreography.Layout.Width * scale)) / 2,
            UnderTheCards * (1 - scale));
    }

    public override void _Process(double delta)
    {
        // While the fight stands still the picture does too: no step, no swing half finished on its own, no
        // limb still falling. The interface goes on, or there would be no way to let the fight run again.
        bool still = _pace.StandsStill;
        Hold(still);

        if (!still)
        {
            AdvanceBattle(delta);
            PlayReactions();
            DriveRigs(delta);
            PlayCues(delta * SpeedMultiplier);
            FlyMissiles(delta * SpeedMultiplier);
        }

        _hud.Refresh(_battle);
    }

    /// <summary>Stops, or lets go, whatever on the figures moves by itself.</summary>
    private void Hold(bool still)
    {
        ProcessModeEnum mode = still ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;

        // Everything drawn on the field, a limb that has left its man included. The interface is a layer of
        // its own and is not among them.
        foreach (Node drawn in GetChildren())
        {
            if (drawn is Node2D)
            {
                drawn.ProcessMode = mode;
            }
        }
    }

    // ------------------------------------------------------------- simulation

    /// <summary>Converts real time into the fight's fixed step (<see cref="FightPace"/>).</summary>
    private void AdvanceBattle(double delta)
    {
        if (!_battle.IsFinished)
        {
            _pace.Advance(delta * SpeedMultiplier, CombatTuning.Default.TickSeconds, _battle.Step);
        }
    }

    /// <summary>The "pull out" key — the command covers the whole party (see docs/GDD.md §5).</summary>
    private void CommandRetreat()
    {
        if (_battle.IsFinished)
        {
            return;
        }

        double pressed = _battle.ElapsedSeconds;
        HudModel.GivePull(_battle);
        Pulled?.Invoke(pressed);
    }

    // ------------------------------------------------------------- event stream

    /// <summary>Plays the visual reactions of the events produced since the last frame.</summary>
    private void PlayReactions()
    {
        foreach (RigReaction reaction in _reactions.Drain(_battle.Events))
        {
            Rig(reaction.Warrior)?.React(reaction);
        }

        LetFall();

        for (; _eventsRead < _battle.Events.Count; _eventsRead++)
        {
            if (_battle.Events[_eventsRead] is WeaponPickedUp found)
            {
                _held[found.Warrior] = ItemArtKinds.OfWeapon(found.Weapon);
            }
            else if (_battle.Events[_eventsRead] is ArmorDestroyed { Slot: HitLocation.Torso } broken)
            {
                _plated.Remove(broken.Warrior);
            }
        }

        LayWeapons();

        if (_battle.IsFinished && !_reported)
        {
            _reported = true;
            _sound.Close();
            GD.Print($"Fight ended: {_battle.Result!.Outcome} ({_battle.Result.ElapsedSeconds:F1} s)");
            Finished?.Invoke(_battle.Result);
        }
    }

    /// <summary>Tells the figure of every man killed since the last frame what killed him, and from which side.</summary>
    private void LetFall()
    {
        IReadOnlyList<WarriorFall> falls = _deaths.Drain(_battle.Events);
        if (falls.Count == 0)
        {
            return;
        }

        Dictionary<WarriorId, CombatantSnapshot> men = _battle.Snapshots().ToDictionary(man => man.Id);
        foreach (WarriorFall fall in falls)
        {
            CombatantSnapshot man = men[fall.Warrior];
            bool behind = fall.By is { } by && DeathFall.Behind(man.Facing, man.Position.X, men[by].Position.X);
            Rig(fall.Warrior)?.Fall(new DeathFall(fall.Kind, behind, fall.Lost));
        }
    }

    /// <summary>Hears and draws what the blows since the last frame threw up.</summary>
    /// <remarks>After the figures are placed: a burst belongs to where its man is painted.</remarks>
    private void PlayCues(double delta)
    {
        _sound.Advance(delta);
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            (double left, FightCue cue) = _bursts[i];
            if (left - delta > 0)
            {
                _bursts[i] = (left - delta, cue);
                continue;
            }

            _bursts.RemoveAt(i);
            Burst(cue);
        }

        foreach (FightCue cue in _cues.Drain(_battle.Events))
        {
            _sound.Hear(cue);
            if (cue.Delay > 0)
            {
                _bursts.Add((cue.Delay, cue));
            }
            else
            {
                Burst(cue);
            }
        }
    }

    private void Burst(in FightCue cue)
    {
        if (cue.Mark == HitMark.None || cue.At is not { } id || Rig(id) is not { } at)
        {
            return;
        }

        float scale = at.Scale.Y;
        float way = cue.From is { } from && Rig(from) is { } striker ? Mathf.Sign(at.Position.X - striker.Position.X) : 0;

        HitMark mark = GoreModel.MarkOf(cue.Mark, Gore);

        // Blood and splinters leave the body; sparks are between the two men, and a fall raises its dust at the feet.
        Vector2 off = mark switch
        {
            HitMark.Sparks => new Vector2(-34 * way, -175),
            HitMark.Dust when cue.Sound == SoundCue.Fall => new Vector2(0, -8),
            HitMark.Dust => new Vector2(-24 * way, -165),
            _ => new Vector2(-8 * way, -165),
        };
        AddChild(new HitBurst
        {
            Mark = mark,
            Way = mark == HitMark.Sparks ? -way : way,
            Strength = (float)cue.Strength,
            Position = at.Position + (off * scale),
            Scale = Vector2.One * scale,
            ZIndex = OverTheMen,
        });
    }

    /// <summary>Puts what fell where the fight says it lies, and takes away what was picked up.</summary>
    /// <remarks>
    /// The fight decides the spot and the men walk to it, so it is read from there and nowhere else. It lies on the
    /// ground, under every man's feet and over the rings.
    /// </remarks>
    private void LayWeapons()
    {
        if (_battle is not EngineFight fight || CutoutArt.ForSide(player: true) is not { } art)
        {
            return;
        }

        foreach (GroundWeapon gone in _fallen.Keys.Except(fight.OnTheGround).ToArray())
        {
            _fallen[gone].QueueFree();
            _fallen.Remove(gone);
        }

        foreach (GroundWeapon lying in fight.OnTheGround)
        {
            if (_fallen.ContainsKey(lying))
            {
                continue;
            }

            // The ground is seen from low down: a thing flat on it is as wide as it is long and a third as deep.
            ScenePoint at = _choreography.Layout.Project(lying.Position);
            float scale = _choreography.Layout.ScaleAt(lying.Position.Y);
            Node2D spot = new() { Position = new Vector2(at.X, at.Y), Scale = new Vector2(scale, scale * 0.45f), ZIndex = SetZ + 3 };
            Node2D thing = new() { Rotation = -Mathf.Pi / 2 + 0.5f, Position = new Vector2(-40, 0) };
            FaceArt.Hang(thing, art, ItemArtKinds.Of(lying.Weapon), 1f);
            spot.AddChild(thing);
            AddChild(spot);
            _fallen[lying] = spot;
        }
    }

    private void DriveRigs(double delta)
    {
        IReadOnlyList<CombatantSnapshot> snapshots = _battle.Snapshots();

        IReadOnlyDictionary<WarriorId, FieldSpot> spots = _spread.Place(snapshots, _choreography, delta);
        List<FieldMark> marks = [];
        _over += _battle.IsFinished ? delta : 0;
        if (_aside is null && _over >= StepsAsideAt)
        {
            _aside = WalksAside(snapshots, spots);
        }

        foreach (CombatantSnapshot snapshot in snapshots)
        {
            if (!_rigs.TryGetValue(snapshot.Id, out WarriorRig? rig))
            {
                continue;
            }

            (CombatState state, double progress) = _battle.IsFinished
                ? RigAnimator.Settled(snapshot.State, snapshot.StateProgress, _over)
                : (snapshot.State, snapshot.StateProgress);

            // After the fight nobody is left standing on a dead man: he walks off him, and his ring goes with him.
            FieldSpot spot = spots[snapshot.Id];
            int facing = snapshot.Facing;
            if (_aside is not null && _aside.TryGetValue(snapshot.Id, out AsideWalk walk))
            {
                (ScenePoint at, float gone, float pace) = walk.After(_over - StepsAsideAt);
                spot = new FieldSpot(ScenePoint.Lerp(spot.True, at, (float)Math.Min(1, (_over - StepsAsideAt) / 0.4)), at);
                facing = walk.Facing == 0 ? facing : walk.Facing;
                rig.Walk(gone / _spread.ScaleAt(at), pace);
            }

            rig.Advance(state, progress, delta);
            rig.Carry(snapshot.Disarmed ? ItemArtKind.Fists : _held[snapshot.Id]);

            // The figure is painted beside the ground the simulation puts it on when that ground is
            // crowded. That is drawing and nothing else: the fight, its events and its record never hear
            // of it (see FieldSpread), and the mark under him keeps showing where he truly stands.
            // Scale and draw order are read off the painted spot, so a man moved back is smaller and
            // behind, and the plane still holds together.
            float scale = _spread.ScaleAt(spot.Drawn);

            rig.Position = new Vector2(spot.Drawn.X, spot.Drawn.Y);

            // The facing is given by mirroring the root (the pose code always assumes facing right),
            // and the depth scale rides on the same Scale.
            rig.Scale = new Vector2(facing * scale, scale);

            // The dead lie under the living. A body drawn over a man still fighting hides the one of
            // the two the player has to read.
            int order = -(int)(_choreography.Layout.FrontGroundY - spot.Drawn.Y) * ArenaChoreography.DepthStep;
            bool down = snapshot.State == CombatState.Dead;
            rig.ZIndex = down ? order - UnderTheLiving : order;

            if (down)
            {
                // Spent, and not in the shade: dark enough to stand back from the living, light enough to be a man.
                rig.Modulate = new Color(0.62f, 0.59f, 0.58f);
            }

            marks.Add(new FieldMark(
                _marks.GetValueOrDefault(snapshot.Id, string.Empty),
                snapshot.Team == EngineFight.PlayerTeam,
                snapshot.IsActive,
                (float)snapshot.HealthFraction,
                spot,
                rig.StandingHeight * scale) { Id = snapshot.Id, Face = FaceOf(rig), Body = _reach[snapshot.Id] });
        }

        _rings.Marks = marks;
        _rings.QueueRedraw();
        _plates.Marks = marks;
        _plates.Lay(delta);
        _plates.QueueRedraw();
    }

    /// <summary>Finds everybody who is left standing on a dead man, or right beside one, a place clear of all of them.</summary>
    /// <remarks>
    /// Drawing only. It is asked once, after the result is written, and tells the fight nothing (<see cref="StandAside"/>).
    /// </remarks>
    private Dictionary<WarriorId, AsideWalk> WalksAside(
        IReadOnlyList<CombatantSnapshot> men, IReadOnlyDictionary<WarriorId, FieldSpot> spots)
    {
        List<(WarriorId Id, ScenePoint Feet)> standing = [];
        List<FallenGround> dead = [];
        foreach (CombatantSnapshot man in men)
        {
            if (man.State == CombatState.Dead)
            {
                dead.Add(FallenGround.Under(_reach[man.Id]()));
            }
            else if (man.IsActive)
            {
                standing.Add((man.Id, spots[man.Id].Drawn));
            }
        }

        ScenePoint[] loose = _battle is EngineFight fight
            ? [.. fight.OnTheGround.Select(one => _choreography.Layout.Project(one.Position))]
            : [];
        StandAside aside = new(_choreography.Layout) { IntoTheField = _setup.Field != FieldFeature.Bridge };
        IReadOnlyDictionary<WarriorId, ScenePoint> places = aside.Places(standing, dead, loose);
        return standing
            .Where(one => places[one.Id] != one.Feet)
            .ToDictionary(one => one.Id, one => new AsideWalk(one.Feet, places[one.Id]));
    }

    /// <summary>Draws every arrow, star and spear on its way from the hand that let it go to the man it was sent at.</summary>
    /// <remarks>
    /// The fight says when it leaves and how long it flies and no more, so the line between the two figures as they are
    /// painted is the whole path. It ends on the step the fight resolves it.
    /// </remarks>
    private void FlyMissiles(double delta)
    {
        _air.Advance(_battle.Events, delta);
        foreach (ProjectileView gone in _missiles.Keys.Except(_air.InFlight).Except(_air.Spent).ToArray())
        {
            _missiles[gone].QueueFree();
            _missiles.Remove(gone);
        }

        foreach (ProjectileView flying in _air.InFlight)
        {
            if (Rig(flying.Attacker) is not { } from || Rig(flying.Defender) is not { } at)
            {
                continue;
            }

            ItemArtKind kind = ItemArtKinds.OfWeapon(flying.Weapon);
            if (!_missiles.TryGetValue(flying, out Node2D? drawn))
            {
                if (MissileArt.Of(kind) is not { } made)
                {
                    continue;
                }

                // It leaves the spot he stood on when he let it go, however he moves after that.
                drawn = made;
                drawn.ZIndex = OverTheMen;
                drawn.SetMeta(LeftFrom, from.Position + new Vector2(from.Scale.X * 60, from.Scale.Y * -184));
                drawn.Scale = Vector2.One * from.Scale.Y;
                AddChild(drawn);
                _missiles[flying] = drawn;
            }

            Vector2 start = drawn.GetMeta(LeftFrom).AsVector2();
            Vector2 end = at.Position + new Vector2(0, at.Scale.Y * -165);

            // It is the point that arrives, not the tail; from up close there is hardly a way to go.
            Vector2 way = (end - start).LimitLength(Mathf.Max(0, start.DistanceTo(end) - (MissileArt.PointOf(kind) * drawn.Scale.Y)));
            drawn.Position = start + (way * (float)flying.Progress);
            drawn.Rotation = MissileArt.Spins(kind) ? (float)(flying.Elapsed * 30) : (end - start).Angle();
        }

        foreach (ProjectileView wasted in _air.Spent)
        {
            FlyPast(wasted);
        }
    }

    /// <summary>Carries one that missed past its man and into the ground behind him, where it stays.</summary>
    /// <remarks>Drawing only: the fight is done with it, and nobody can pick it up.</remarks>
    private void FlyPast(ProjectileView wasted)
    {
        if (!_missiles.TryGetValue(wasted, out Node2D? drawn) || drawn.HasMeta(Lies) || Rig(wasted.Defender) is not { } man)
        {
            return;
        }

        if (!drawn.HasMeta(WentPast))
        {
            // Where it goes is settled as it passes him; he may walk on after that.
            Vector2 left = drawn.GetMeta(LeftFrom).AsVector2();
            float side = drawn.Position.X >= left.X ? 1 : -1;
            float pace = left.DistanceTo(drawn.Position) / (float)wasted.FlightSeconds;
            Vector2 into = new(drawn.Position.X + (side * 230 * drawn.Scale.X), man.Position.Y - (6 * drawn.Scale.Y));
            drawn.SetMeta(WentPast, drawn.Position);
            drawn.SetMeta(GoesInto, into);
            drawn.SetMeta(Takes, Mathf.Clamp(drawn.Position.DistanceTo(into) / Mathf.Max(pace, 1f), 0.12f, 0.35f));

            // Behind the man it missed: over him it would look like it went in.
            drawn.ZIndex = man.ZIndex - 5;
        }

        ItemArtKind kind = ItemArtKinds.OfWeapon(wasted.Weapon);
        Vector2 from = drawn.GetMeta(WentPast).AsVector2();
        Vector2 ground = drawn.GetMeta(GoesInto).AsVector2();
        float way = Mathf.Min(1, (float)wasted.Beyond / drawn.GetMeta(Takes).AsSingle());

        // It drops faster the further it has gone, so it leaves him level and goes into the ground slanting.
        Vector2 At(float t) => new(Mathf.Lerp(from.X, ground.X, t), Mathf.Lerp(from.Y, ground.Y, t * t));
        Vector2 point = At(way);
        float angle = (At(Mathf.Min(1, way + 0.05f)) - At(Mathf.Min(0.95f, way))).Angle();
        drawn.Rotation = MissileArt.Spins(kind) ? drawn.Rotation + 0.5f : angle;

        // The place is where its point is; it hangs by the hand's place, which is behind that.
        float reach = MissileArt.Spins(kind) ? 0 : MissileArt.PointOf(kind) * drawn.Scale.Y * way;
        drawn.Position = point - (Vector2.FromAngle(drawn.Rotation) * reach);

        if (way >= 1)
        {
            drawn.SetMeta(Lies, true);
            drawn.ZIndex = SetZ + 3;
        }
    }

    private static ScenePoint FaceOf(WarriorRig rig)
    {
        Vector2 face = rig.Transform * rig.Face;
        return new ScenePoint(face.X, face.Y);
    }

    private WarriorRig? Rig(WarriorId id) => _rigs.GetValueOrDefault(id);

    // --------------------------------------------------------------- kurulum

    private void SpawnRigs()
    {
        Vector2 window = GetViewport().GetScreenTransform().Scale;
        Vector2I Pixels(float width, float height) => ItemArtIcon.PixelsOf(window, new Vector2(width, height));
        ItemArtJob.MakeAll(
            FightArt.Needed(_setup.PlayerSide, enemy: false, Pixels).Concat(FightArt.Needed(_setup.EnemySide, enemy: true, Pixels)));

        Spawn(_setup.PlayerSide, EngineFight.PlayerTeam);
        Spawn(_setup.EnemySide, EngineFight.EnemyTeam);
    }

    private void Spawn(IReadOnlyList<Warrior> side, int team)
    {
        bool isPlayer = team == EngineFight.PlayerTeam;
        IReadOnlyDictionary<WarriorId, string> faces = FightArt.Faces(side, enemy: !isPlayer);

        for (int i = 0; i < side.Count; i++)
        {
            Warrior warrior = side[i];

            // The starting position is given by the core; only the node is built here.
            var rig = new WarriorRig { Art = CutoutArt.ForSide(isPlayer), Gore = Gore };
            AddChild(rig);
            string face = faces[warrior.Id];
            WarriorKit kit = WarriorKit.Of(warrior);
            rig.Build(warrior.Id, face, isPlayer ? PlayerTint : EnemyTint, isPlayer ? 1f : -1f, kit);

            BodyPartSet lost = FightArt.LostBy(warrior);
            rig.Stand(lost);
            _held[warrior.Id] = ItemArtKinds.Of(warrior.UsableWeapon);
            FaceArt.Dress(rig, WarriorLook.Of(warrior.Id, face), kit.Head, lost.Has(BodyPart.Eye), _held[warrior.Id]);

            if (kit.Torso >= PlateWeight.Plate)
            {
                _plated.Add(warrior.Id);
            }

            rig.Throws = ItemArtKinds.Of(warrior.Thrown);
            _rigs[warrior.Id] = rig;
            _reach[warrior.Id] = new BodyReach(rig).Read;

            // Read once here: the first reading goes over the whole figure, and belongs to the loading of the fight.
            _ = _reach[warrior.Id]();

            // Ours are known by name. Theirs are known by the number on their card: four men of one
            // school carry one name, and a name printed four times points at nobody.
            _marks[warrior.Id] = isPlayer ? HudModel.CallName(warrior.Name) : $"{i + 1}";
        }
    }

    private void BuildArena()
    {
        ArenaLayout layout = _choreography.Layout;

        // The set is drawn from the same layout the men are stood on, so the far edge on the paper is
        // the far edge the choreography walks them to (see ArenaArt). The hills, the rope and the dirt go
        // on past both ends of the field, so a wide window shows more of the same place.
        const float Beyond = 1400f;

        AddChild(new SceneryStand
        {
            Block = ArenaArt.Ground(
                layout, _setup.Field, _setup.Tuning, height: 1800f, beyond: Beyond, watched: Crowd is not null, lastNight: LastNight),
            ZIndex = SetZ,
        });

        foreach (Vector2 root in ArenaArt.Flames(layout, _setup.Field, _setup.Tuning))
        {
            AddChild(new SceneryFlame { Position = root, ZIndex = SetZ + 1 });
        }

        foreach ((SceneryBlock block, int order) in ArenaArt.Among(
            layout, _setup.Field, _setup.Tuning, height: 1800f, beyond: Beyond))
        {
            AddChild(new SceneryStand { Block = block, ZIndex = order });
        }
    }
}

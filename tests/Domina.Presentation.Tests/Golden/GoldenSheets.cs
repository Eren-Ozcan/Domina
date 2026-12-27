using Domina.Chat;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests.Golden;

/// <summary>
/// Every sheet, in states set up by hand to reach the sentences a played term seldom says.
/// </summary>
internal static class GoldenSheets
{
    private static readonly WarriorId _ayame = new(1);
    private static readonly WarriorId _goro = new(2);
    private static readonly WarriorId _stranger = new(77);
    private static readonly string[] _names = ["Ayame", "Goro", "Hana", "Kenji", "Ren", "Sora"];

    public static void Write(GoldenPage page)
    {
        Counting(page);
        TheFightsLines(page);
        TheOrders(page);
        TheDaysLines(page);
        ComingHome(page);
        TheSeason(page);
        TheTurningPoints(page);
        TheCrowd(page);
        TheChat(page);
        TheGoal(page);
        TheHut(page);
        TheBoard(page);
        TheRoad(page);
        TheGate(page);
        TheProvince(page);
        TheGuide(page);
        TheSchoolAndTheStores(page);
        TheCounter(page);
        ANewTerm(page);
        TheKeys(page);
    }

    private static DojoState Dojo(int men = 3, int gold = 2000, int food = 200, SeasonTuning? season = null)
    {
        DojoState dojo = new(seed: 12, events: new EventTuning { ChancePerDay = 0 }, season: season);
        dojo.SetPurse(new Resources(Gold: gold, Food: food, Water: 200, Medicine: 20));
        foreach (string name in _names.Take(men))
        {
            dojo.Roster.Recruit(name);
        }

        return dojo;
    }

    private static void Counting(GoldenPage page)
    {
        page.Section("counting");
        foreach (int many in new[] { 0, 1, 2, 3, 4, 11, 12, 13, 21, 22, 23, 101, 111 })
        {
            page.Say("days", Words.Days(many));
            page.Say("when", Words.When(many));
            page.Say("men", Words.Men(many));
            page.Say("place", Words.Ordinal(many));
        }

        foreach (FieldFeature field in Enum.GetValues<FieldFeature>())
        {
            page.Say($"ground {field}", Words.Ground(field));
            page.Say($"ground {field}", Words.GroundClause(field));
        }

        Warrior[] kinds =
        [
            .. Adversaries.All.Append(Adversaries.KuroganeHead).Select((kind, i) => kind.Spawn(new WarriorId(100 + i), 1)),
        ];
        foreach (Warrior kind in kinds)
        {
            page.Say("sighting", Words.Sighting([kind]));
            page.Say("sighting", Words.Sighting([kind, kind]));
        }

        page.Say("sighting", Words.Sighting([kinds[0], kinds[0], kinds[2]]));
    }

    private static void TheFightsLines(GoldenPage page)
    {
        page.Section("the fight's lines");
        Dictionary<WarriorId, string> names = new() { [_ayame] = "Ayame", [_goro] = "Goro" };
        BattleEvent[] happenings =
        [
            new WarriorDied(1, _ayame, DeathCause.GrievousBlow),
            new WarriorDied(1, _ayame, DeathCause.Wounds),
            new WarriorDied(1, _ayame, DeathCause.Poison),
            .. Enum.GetValues<BodyPart>().Select(part => new WarriorDismembered(1, _ayame, part)),
            new WarriorYielded(1, _ayame),
            new RetreatStarted(1, _ayame),
            new RetreatBuffered(1, _ayame),
            new WarriorStunned(1, _goro, _ayame, 1),
            new WeaponDropped(1, _ayame, "Katana", _goro),
            new WeaponDropped(1, _ayame, "Katana", null),
            new WeaponPickedUp(1, _ayame, "Throwing spear"),
            new ArmorDestroyed(1, _ayame, HitLocation.Torso, "Dō-maru cuirass"),
            new AttackLanded(1, _goro, _ayame, 10, 50),
            new AttackLanded(1, _goro, _ayame, 10, 0),
            new AttackLanded(1, _ayame, _goro, 10, 50),
            new ProjectileHit(1, _goro, _ayame, 10, 50),
            new WarriorDied(1, _stranger, DeathCause.Wounds),
            new WarriorPoisoned(1, _goro, _ayame, 1, 5),
            .. Enum.GetValues<BattleOutcome>().Select(outcome => new BattleEnded(1, outcome)),
        ];
        foreach (BattleEvent happening in happenings)
        {
            FightLine? line = FightLog.Tell(happening, names, new HashSet<WarriorId> { _ayame });
            page.Say(happening.GetType().Name, line?.Text);
            if (line is FightLine folds && folds.Fold is not null)
            {
                FightTelling telling = new(room: 6);
                for (int blow = 0; blow < 3; blow++)
                {
                    telling.Tell(folds);
                }

                page.Say($"{happening.GetType().Name}, three times", telling.Lines.Select(told => told.Text));
            }
        }

        page.Say("yielded", FightLog.Tell(
            new BattleEnded(1, BattleOutcome.PlayerWithdrawal), names, new HashSet<WarriorId>(), sideYielded: true)?.Text);
    }

    private static void TheOrders(GoldenPage page)
    {
        page.Section("the orders");
        CombatantSnapshot ready = TestSnapshots.Of(1);
        CombatantSnapshot held = TestSnapshots.Of(2, canCancel: false);
        CombatantSnapshot leaving = TestSnapshots.Of(3, state: CombatState.Retreating);
        CombatantSnapshot away = TestSnapshots.Of(4, state: CombatState.Escaped);
        CombatantSnapshot dead = TestSnapshots.Of(5, state: CombatState.Dead);
        CombatantSnapshot[][] fields =
        [
            [ready], [ready, ready], [ready, held], [ready, held, held], [held], [held, held], [leaving], [away, dead], [ready, away],
        ];
        foreach (CombatantSnapshot[] field in fields)
        {
            page.Say("order", HudModel.DescribeRetreat(field, contactMade: false).Text);
            page.Say("order", HudModel.DescribeRetreat(field, contactMade: true).Text);
            page.Say("pull", HudModel.DescribePull(field));
            page.Say("side", HudModel.DescribeSide(field, ours: true));
        }

        foreach ((bool lastNight, bool judged) in new[] { (false, false), (true, false), (false, true) })
        {
            page.Say("cost", HudModel.PullCosts(lastNight, judged).Select(cost => $"{cost.Label}: {cost.What}. {cost.Clause}"));
        }

        foreach (CombatState state in Enum.GetValues<CombatState>())
        {
            page.Say("state", HudModel.DescribeState(TestSnapshots.Of(1, state: state)));
        }

        page.Say("state", HudModel.DescribeState(TestSnapshots.Of(1, poisoned: true)));
        page.Say("state", HudModel.DescribeState(TestSnapshots.Of(1, disarmed: true, poisoned: true)));
        page.Say("state", HudModel.DescribeState(TestSnapshots.Of(1, retreatRequested: true, poisoned: true)));

        foreach (BattleOutcome outcome in Enum.GetValues<BattleOutcome>())
        {
            page.Say("status", HudModel.DescribeStatus(42, 12.34, outcome));
        }

        page.Say("status", HudModel.DescribeStatus(42, 12.34, Ended(BattleOutcome.PlayerWithdrawal, yielded: true), FieldFeature.Night));
        page.Say("status", HudModel.DescribeStatus(42, 0, result: null, FieldFeature.Tate));
        page.Say("refusal", HudModel.DescribeRefusal(1, 0).Text);
        page.Say("refusal", HudModel.DescribeRefusal(HudModel.TauntPressCount, 0).Text);
        page.Say("refusal", HudModel.DescribeRefusal(1, HudModel.TeachingNoticeLimit).Text);

        foreach (string name in new[] { "Ayame", "Senior Student 2", "Generous_Viewer_1", "Kurogane no Sadamune — Two-Faced" })
        {
            page.Say("call", HudModel.CallName(name));
            page.Say("plate", HudModel.NameThatFits(name, text => text.Length <= 10));
        }
    }

    private static BattleResult Ended(BattleOutcome outcome, bool yielded = false) => new(
        outcome,
        30,
        yielded
            ? [new WarriorBattleSummary(_ayame, "Ayame", Battle.PlayerTeam, CombatState.Yielded, 10, 1, 1, 1, 0, 5, 90, false)]
            : []);

    private static DayReport Day(int hungry = 0, int recovered = 0, DayEvent? happening = null) => new(
        Day: 12,
        Recovered: [.. Enumerable.Range(1, recovered).Select(id => new WarriorId(id))],
        Trained: [],
        Upkeep: new UpkeepReport(
            GoldSpent: 14,
            Food: 3,
            Water: 3,
            Medicine: 0,
            Hungry: new HashSet<WarriorId>(Enumerable.Range(1, hungry).Select(id => new WarriorId(id))),
            Medicated: new HashSet<WarriorId>()),
        Event: happening);

    private static void TheDaysLines(GoldenPage page)
    {
        page.Section("the day's lines");
        page.Say("quiet", DayLog.Line(Day()));
        page.Say("one", DayLog.Line(Day(hungry: 1, recovered: 1)));
        page.Say("three", DayLog.Line(Day(hungry: 3, recovered: 3)));

        DayReport day = Day();
        page.Say("staff", DayLog.Line(day with { Upkeep = day.Upkeep with { Walked = [StaffRole.Physician] } }));
        page.Say("staff", DayLog.Line(day with { Upkeep = day.Upkeep with { Walked = [StaffRole.Smith, StaffRole.Cook, StaffRole.Monk] } }));
        page.Say("built", DayLog.Line(day with { Opened = [SchoolNodeId.Infirmary, SchoolNodeId.Barracks] }));
        page.Say("week", DayLog.Line(day with { MissedWeek = true, HonorLost = 5 }));
        page.Say("promise", DayLog.Line(day with { BountyBroken = true }));
        page.Say("sack", DayLog.Line(day with { Sacked = new SackReport(120, 8) }));
        foreach (ProvinceMoveKind kind in Enum.GetValues<ProvinceMoveKind>())
        {
            page.Say("rival", DayLog.Line(day with { RivalMove = new ProvinceMove(kind, 2, 1) }));
        }

        foreach (SeppukuOutcome outcome in Enum.GetValues<SeppukuOutcome>())
        {
            page.Say("tribunal", DayLog.Line(day with
            {
                Tribunal = new TribunalVerdict(_ayame, "Ayame", outcome, CrowdVerdict.Silent, DecidedByAudience: false),
            }));
        }

        // The mishaps are drawn by the core, one kind at a time, from a full store and from an empty one.
        foreach (DayEventKind kind in Enum.GetValues<DayEventKind>())
        {
            DayEventTable table = new(new EventTuning { ChancePerDay = 1, Weights = [(kind, 1)] });
            foreach (DojoState dojo in new[] { Dojo(), Dojo(men: 0, gold: 0) })
            {
                for (ulong seed = 1; seed <= 4; seed++)
                {
                    page.Say($"mishap {kind}", DayLog.Lines(Day(happening: table.Roll(dojo, new SeededRandom(seed))))[^1]);
                }
            }
        }
    }

    private static WarriorAftermath Man(WarriorId id, bool died = false, int days = 0, params BodyPart[] lost) =>
        new(id, died, lost, [], days, HonorDelta: 0);

    private static void ComingHome(GoldenPage page)
    {
        page.Section("coming home");
        foreach (bool night in new[] { false, true })
        {
            foreach (string lost in new[] { "", "Lost an arm" })
            {
                foreach (int days in new[] { 0, 1, 9 })
                {
                    HomecomingMan man = new(_ayame, "Ayame", false, days > 0, days, lost, night);
                    string label = $"{(night ? "night" : "road")}, {days}, {(lost.Length > 0 ? "maimed" : "whole")}";
                    page.Say(label, [man.Says, man.Line ?? "(nothing)"]);
                    page.Say($"{label}, condemned", [(man with { Condemned = true }).Says, (man with { Condemned = true }).Line!]);
                }
            }
        }

        HomecomingMan dead = new(_ayame, "Ayame", true, false, 0, string.Empty);
        page.Say("dead", [dead.Says, dead.Line!, (dead with { Condemned = true }).Says, (dead with { Condemned = true }).Line!]);
        page.Say("patched", new HomecomingMan(_ayame, "Ayame", false, true, 0, string.Empty).Says);

        DojoState dojo = Dojo();
        WarriorId first = dojo.Roster.Living.First().Id;
        BodyPart[][] losses =
        [
            [BodyPart.SwordArm], [BodyPart.LeftLeg], [BodyPart.Eye], [BodyPart.SwordArm, BodyPart.OffArm],
            [BodyPart.RightLeg, BodyPart.LeftLeg], [BodyPart.OffArm, BodyPart.LeftLeg, BodyPart.Eye],
        ];
        foreach (BodyPart[] lost in losses)
        {
            HomecomingMan man = Homecoming.MenOf(
                dojo, new AftermathReport(BattleOutcome.PlayerVictory, [Man(first, lost: lost)])).Single();
            page.Say("lost", [man.Says, man.Line!]);
        }

        page.Say("gone", Homecoming.MenOf(
            dojo, new AftermathReport(BattleOutcome.PlayerVictory, [Man(new WarriorId(500))])).Single().Name);

        foreach (BattleOutcome outcome in Enum.GetValues<BattleOutcome>())
        {
            AftermathReport books = new(outcome, [Man(first)]);
            foreach (int fee in new[] { 0, 120 })
            {
                Homecoming home = Homecoming.Of(dojo, new ExpeditionResult(Ended(outcome), books, fee, Day()));
                page.Say($"road {outcome}", home.Text);
                page.Say($"road {outcome}", home.FinishedUnwatched().Day[0]);
            }
        }

        BountyContract contract = Contract();
        foreach (bool claimed in new[] { true, false })
        {
            page.Say("bounty", Homecoming.Of(dojo, new BountyResult(
                contract,
                Ended(BattleOutcome.PlayerVictory),
                new AftermathReport(BattleOutcome.PlayerVictory, []),
                claimed ? 300 : 0,
                claimed,
                Day())).Text);
        }

        dojo.Roster.Living.First().Injure(3);
        foreach ((bool won, bool yielded, SeasonPhase phase) in new[]
        {
            (true, false, SeasonPhase.FinalNight),
            (true, false, SeasonPhase.Triumph),
            (false, false, SeasonPhase.Fallen),
            (false, true, SeasonPhase.Fallen),
        })
        {
            BattleOutcome outcome = won ? BattleOutcome.PlayerVictory : BattleOutcome.PlayerWithdrawal;
            page.Say("night", Homecoming.Of(dojo, new FinalRoundResult(
                2, Ended(outcome, yielded), new AftermathReport(outcome, [Man(first, days: 3)]), won, phase)).Text);
        }
    }

    private static BountyContract Contract(int daysLeft = 5) => new(
        1,
        1 + daysLeft,
        new Warrior(new WarriorId(900), "Jubei — Two-Faced", WarriorStats.Recruit()),
        ThreatBand.Heavy,
        300,
        "a temple priest",
        6.5,
        10);

    private static void TheSeason(GoldenPage page)
    {
        page.Section("the season");
        SeasonBanner banner = new(
            Day: 40, Days: 180, DaysLeft: 141, DaysToTick: 3, FiledThisWeek: true, AtRisk: false, Heads: 1, Gate: 3,
            Phase: SeasonPhase.Running, Yours: 2, His: 4, DaysToMove: 5);
        SeasonBanner[] banners =
        [
            banner,
            banner with { FiledThisWeek = false, AtRisk = true },
            banner with { FiledThisWeek = false, AtRisk = true, DaysToTick = 0, DaysToMove = 0 },
            banner with { FiledThisWeek = false, DaysToTick = 1, DaysToMove = 1 },
            banner with { Heads = 3 },
            banner with { Heads = 3, Day = 180, DaysLeft = 1 },
            banner with { Pressed = "Ayabe" },
            banner with { Pressed = "Ayabe", DaysToMove = 0 },
            banner with { UnderRaid = true },
        ];
        page.Say("line", banners.Select(SeasonModel.Line));

        SeasonTuning tuning = new() { Days = 180 };
        foreach (int round in Enumerable.Range(1, tuning.FinalRounds))
        {
            page.Say("bout", Words.Sighting(FinalNight.Opponents(tuning, round)));
        }

        DojoState running = Dojo();
        page.Say("end", SeasonModel.Close(running).Headline);

        DojoState emptied = Dojo(men: 1);
        emptied.Roster.Kill(emptied.Roster.Living.Single().Id);
        page.Say("end, nobody left", SeasonModel.Close(emptied).Headline);

        DojoState shut = Dojo(season: new SeasonTuning { Days = 2 });
        shut.Decline();
        shut.Decline();
        page.Say("end, too few heads", SeasonModel.Close(shut).Headline);

        // The remaining endings are phases of the season; a save is the one way to stand in each without playing it.
        DojoSnapshot saved = DojoSaveFile.Capture(Dojo());
        foreach (SeasonPhase phase in Enum.GetValues<SeasonPhase>())
        {
            if (saved.Season is SeasonSnapshot season
                && DojoSaveFile.Restore(saved with { Season = season with { Phase = phase, HeadsTaken = 3 } }).State is DojoState state)
            {
                page.Say($"end, {phase}", SeasonModel.Close(state).Headline);
            }
        }
    }

    private static void TheTurningPoints(GoldenPage page)
    {
        page.Section("the turning points");
        DojoSnapshot saved = DojoSaveFile.Capture(Dojo());
        foreach (TermMarkKind kind in Enum.GetValues<TermMarkKind>())
        {
            foreach (int count in new[] { 1, 3 })
            {
                DojoState state = DojoSaveFile.Restore(saved with { Marks = [new TermMark(9, kind, "Ayabe", count)] }).State!;
                page.Say($"{kind}", TurningPoints.Describe(state).Select(point => $"{point.Day}: {point.Line}"));
            }
        }
    }

    private static void TheCrowd(GoldenPage page)
    {
        page.Section("the crowd");
        static HomecomingMan Heard(double honour, bool atEnd = false) =>
            new(_ayame, "Ayame", honour == 0, false, 0, string.Empty) { CrowdHonor = honour, AtHonorsEnd = atEnd };
        static Homecoming Home(int fee, params HomecomingMan[] men) => new("Victory", men, []) { Fee = fee };

        LiveHonorResult[] voices =
        [
            new(new CrowdVerdict(0, 0), 0, 1),
            new(new CrowdVerdict(9, 3), 6, 1.125),
            new(new CrowdVerdict(0, 1), -12, 0.75),
            new(new CrowdVerdict(4, 4), 0, 1),
        ];
        foreach (LiveHonorResult said in voices)
        {
            foreach (bool fee in new[] { true, false })
            {
                CrowdReading reading = CrowdModel.Live(said, fee);
                page.Say("voices", $"{reading.Bushi} / {reading.Ronin} / {reading.Effect}");
                page.Say("voices, stalled", CrowdModel.Dropped(reading).Effect);
            }

            page.Say("after", CrowdModel.Aftermath(said, Home(180, Heard(said.HonorDelta))));
            page.Say("after, at the end of it", CrowdModel.Aftermath(said, Home(0, Heard(said.HonorDelta, atEnd: true))));
        }

        page.Say("after, nobody back", CrowdModel.Aftermath(voices[1], Home(0, Heard(0))));

        foreach (AudienceMood mood in Enum.GetValues<AudienceMood>())
        {
            AudienceReading reading = new(0.7, 4.8, 1.1, mood, default);
            foreach ((bool fee, bool canSpeak, bool stalled) in new[] { (true, true, false), (false, false, false), (true, true, true) })
            {
                AudienceLine line = CrowdModel.Live(reading, fee, canSpeak, stalled);
                page.Say($"onlookers {mood}", $"{line.Mood} / {line.Effect}");
            }

            page.Say($"onlookers {mood}, after", CrowdModel.Aftermath(reading, Home(150, Heard(4.8)), chatIsOn: true));
            page.Say($"onlookers {mood}, after", CrowdModel.Aftermath(
                reading with { HonorDelta = 0, RewardMultiplier = 1 }, Home(150), chatIsOn: false));
        }

        page.Say("heading", CrowdModel.Heading(null));
        page.Say("heading", CrowdModel.Heading(new CrowdSaid(voices[1], null)));
    }

    private static void TheChat(GoldenPage page)
    {
        page.Section("the chat");
        static NamedHonorSettled Spoke(int man, double honour = 0.4, int voices = 1) => new(new WarriorId(man), honour, voices);
        static HeroRefused Gave(int bits) => new(
            new ChatDonation(ChatPlatform.Fake, "Generous_1", DateTimeOffset.UnixEpoch, bits, string.Empty), HeroRefusal.NoScale);

        ChatOutcome[][] heard =
        [
            [Spoke(0)],
            [Spoke(0, -0.8, voices: 3)],
            [Spoke(0, 0)],
            [Spoke(0), Spoke(1)],
            [Spoke(0), Spoke(1), Spoke(2), Spoke(3)],
            [Spoke(0), Spoke(1, -0.8, voices: 2), Spoke(2), Spoke(3), Spoke(4)],
            [Gave(1)],
            [Gave(100), Gave(50)],
            [Spoke(0), Gave(1)],
            [Spoke(0), Spoke(1), Gave(100), Gave(50)],
            [new GoalRaised(1, 1)],
            [new GoalRaised(40, 40), new GoalRaised(50, 90)],
            [Spoke(0), new GoalRaised(40, 40)],
        ];
        foreach (ChatOutcome[] said in heard)
        {
            ChatTidings tidings = new();
            tidings.Hear(said, id => _names[id.Value], now: 0);
            ChatSlip slip = tidings.Next(5, seen: true)!.Value;
            page.Say("slip", $"{slip.Title}: {slip.Line}");
        }

        ChatSettings on = new() { Enabled = true, Channel = "dojo" };
        foreach (ChatConnectionState state in Enum.GetValues<ChatConnectionState>())
        {
            foreach (string? problem in new[] { null, "It was lost." })
            {
                page.Say($"strip {state}", new ChatStanding().Read(on, state, problem)?.Text);
                page.Say($"sheet {state}", ChatStanding.Explain(on, state, problem));
            }
        }

        ChatStanding lost = new();
        lost.Read(on, ChatConnectionState.Connected, null);
        page.Say("strip, lost", lost.Read(on, ChatConnectionState.Connecting, null)?.Text);
        page.Say("sheet, off", ChatStanding.Explain(ChatSettings.Off, ChatConnectionState.Stopped, null));
        page.Say("sheet, off", ChatStanding.Explain(on with { Enabled = false }, ChatConnectionState.Stopped, null));
        page.Say("sheet, no channel", ChatStanding.Explain(on with { Channel = "" }, ChatConnectionState.Stopped, null));
        page.Say("sheet, bad channel", ChatStanding.Explain(on with { Channel = "a/b" }, ChatConnectionState.Stopped, null));
        page.Say("trouble", ChatStanding.Trouble(on, null, "It was lost.", 1));
        page.Say("trouble", ChatStanding.Trouble(on, null, null, 40));
        page.Say("words", ChatWords.All.Select(word => $"{word.Typed}: {word.Does}"));

        foreach (string typed in new[] { "", new string('a', 200), "123", "word" })
        {
            page.Say("filter", ChatStanding.Say(UsernameFilter.Refuses(typed, out _)));
        }
    }

    private static void TheGoal(GoldenPage page)
    {
        page.Section("the goal");
        DojoState dojo = Dojo();
        void Read(bool freeBed = true)
        {
            GoalSheet? sheet = GoalModel.Describe(dojo.Goal, dojo.Day, freeBed);
            page.Say("goal", $"{sheet?.Title} / {sheet?.Count} / {sheet?.Line}");
        }

        dojo.RaiseGoal(90);
        Read();
        dojo.RaiseGoal(10_000);
        Read();
        Read(freeBed: false);

        // It sends six men a term, a week apart; with five come the count of the rest is one.
        for (int man = 0; man < CommunityGoal.MostATerm; man++)
        {
            dojo.CallGoalRecruit();
            Read();
            dojo.SendGoalRecruitAway();
            Read();
            for (int day = 0; day < CommunityGoal.DaysBetween; day++)
            {
                dojo.SetPurse(new Resources(Gold: 2000, Food: 200, Water: 200, Medicine: 20));
                dojo.Decline();
            }
        }

        page.Say("bits", [GoalModel.Bits(0), GoalModel.Bits(1), GoalModel.Bits(1500)]);
    }

    private static void TheHut(GoldenPage page)
    {
        page.Section("the hut");
        DojoState dojo = Dojo();
        List<RosterEntry> men = [.. dojo.Roster.Living];
        men[1].Injure(4);
        men[2].Injure(9);
        men[2].Warrior.AddDisability(BodyPart.Eye);
        men[0].Warrior.Honor = 5;
        void Read(ChatVoteStage stage = ChatVoteStage.NotAsked, int seconds = 0)
        {
            HutSheet sheet = TribunalModel.Describe(dojo, stage, TimeSpan.FromSeconds(seconds));
            page.Say("called", $"{sheet.Called}: {sheet.Record}");
            page.Say($"tally {stage}", sheet.Tally);
            page.Say("ends", sheet.Ends.Select(end => $"{end.Name}. {end.What} {end.Cost}"));
            page.Say("abed", sheet.Abed.Select(man => $"{man.Name}: {man.Line}"));
        }

        Read();
        dojo.Decline();
        foreach (ChatVoteStage stage in Enum.GetValues<ChatVoteStage>())
        {
            Read(stage, 75);
        }

        dojo.CastVote("one", bushi: true);
        Read(ChatVoteStage.Open, 4000);
        Read(ChatVoteStage.Over);
        dojo.CastVote("two", bushi: false);
        dojo.CastVote("three", bushi: false);
        Read(ChatVoteStage.Open, 5);
        Read(ChatVoteStage.Over);

        ChatVote vote = new(_ayame, "Ayame", new CrowdVerdict(2, 1), TimeSpan.FromSeconds(75));
        page.Say("strip", [TribunalModel.Strip(vote), TribunalModel.StripShort(vote)]);
        page.Say("end the vote", TribunalModel.EndVote);
        page.Say("end the vote", TribunalModel.Ending(vote.Tally));
        page.Say("end the vote", TribunalModel.Ending(CrowdVerdict.Silent));
        page.Say("waits", TribunalModel.Waits("Ayame"));
        page.Say("who decides", TribunalModel.WhoDecides);

        page.Say("the blade", DayLog.Line(dojo.Decline()));
    }

    private static void TheBoard(GoldenPage page)
    {
        page.Section("the board");
        OfferCard card = new(3, ThreatBand.Rising, "Collector", null, 4, 120, FullReward: 120);
        OfferCard[] cards =
        [
            card,
            card with { DaysLeft = 2 },
            card with { DaysLeft = 4, Field = FieldFeature.Bridge },
            card with { DaysLeft = 3, AgeDays = 1 },
            card with { DaysLeft = 2, AgeDays = 1, PromisedReward = 90 },
            card with { DaysLeft = 1, AgeDays = 2, PromisedReward = 60, Field = FieldFeature.Night },
            card with { IsRaid = true },
        ];
        foreach (OfferCard one in cards)
        {
            page.Say("card", [one.Stands, one.Row, one.Clause]);
        }

        foreach (Seats seats in new[] { new Seats(4, Exact: false), new Seats(1, Exact: true) })
        {
            page.Say("seats", [seats.Rule, seats.Taken(0), seats.Taken(4)]);
        }

        page.Say("road read", OfferModel.Road([]));
        page.Say("road read", OfferModel.Road([new("Collector", "Katana", null)]));
        page.Say("road read", OfferModel.Road([new("Collector", "Katana", null), new("Collector", "Katana", null), new("Duelist", "Yari", null)]));
        page.Say("road read", OfferModel.Road([new("Collector", "Katana", null), new("Duelist", "Yari", null), new("Cutthroat", "Tantō", null)]));
        page.Say("tier", Enum.GetValues<StandingTier>().Select(OfferModel.TierName));
        page.Say("patron", OfferModel.Patrons(Dojo()).Select(patron => $"{patron.Name}: {patron.Effect}"));

        DojoState seeing = Dojo(gold: 20_000);
        Build(seeing, SchoolNodeId.DivinerHut);
        page.Say("hut", OfferModel.ReadOffer(seeing, seeing.Board[0]).Select(line => $"{line.Name}, {line.Weapon}, {line.Stats}"));
        seeing.Hire(StaffRole.Diviner);
        page.Say("hut, with its diviner", OfferModel.ReadOffer(seeing, seeing.Board[0])
            .Select(line => $"{line.Name}, {line.Weapon}, {line.Stats}"));
    }

    private static void Build(DojoState dojo, SchoolNodeId node)
    {
        dojo.BuySchoolNode(node);
        while (!dojo.School.Has(node) && dojo.School.IsBuilding(node))
        {
            dojo.Decline();
        }
    }

    private static void TheRoad(GoldenPage page)
    {
        page.Section("the road");
        DojoState dojo = Dojo();
        List<WarriorId> one = [dojo.Roster.Living.First().Id];
        EncounterOffer posting = dojo.Board[0];
        void Read(DojoState of, EncounterOffer road)
        {
            Sheet(page, SortieModel.Describe(of, road, one));
        }

        Read(dojo, posting with { RequiredPartySize = null });
        Read(dojo, posting with { RequiredPartySize = 1 });
        Read(dojo, posting with { RequiredPartySize = 3 });
        foreach (FieldFeature field in Enum.GetValues<FieldFeature>())
        {
            Read(dojo, posting with { Field = field });
        }

        foreach (ThreatBand threat in Enum.GetValues<ThreatBand>())
        {
            page.Say("threat", SortieModel.ThreatName(threat));
        }

        dojo.Decline();
        foreach (EncounterOffer standing in dojo.Board)
        {
            Read(dojo, standing);
        }

        DojoState empty = Dojo(men: 0);
        Read(empty, empty.Board[0]);

        DojoState waged = Dojo(gold: 20_000);
        Build(waged, SchoolNodeId.Infirmary);
        waged.Hire(StaffRole.Physician);
        Read(waged, waged.Board[0]);

        // He comes to the gate when a village of his has been left alone for long enough.
        DojoState raided = Dojo();
        foreach (Settlement village in raided.Province.Settlements)
        {
            raided.Province.Place(village.Index, Allegiance.His);
        }

        for (int day = 0; day < 120 && !raided.UnderRaid; day++)
        {
            raided.SetPurse(new Resources(Gold: 2000, Food: 200, Water: 200, Medicine: 20));
            raided.Decline();
        }

        Read(raided, raided.Offer);
        page.Say("raid", SeasonModel.Line(SeasonModel.Describe(raided)));
        page.Say("raid, unanswered", DayLog.Line(raided.Decline()));

        foreach (int daysLeft in new[] { 5, 1 })
        {
            BountyCard head = new("Jubei — Two-Faced", "a temple priest", ThreatBand.Dire, 300, daysLeft, 6.5, 10, Accepted: true);
            Sheet(page, SortieModel.Describe(dojo, head, one));
        }

        // The epithets and those who post them, as the board draws them.
        for (ulong seed = 1; seed <= 25; seed++)
        {
            DojoState posted = new(seed: seed);
            for (int day = 0; day < 40 && posted.Bounty is null; day++)
            {
                posted.Decline();
            }

            if (OfferModel.DescribeBounty(posted) is BountyCard card)
            {
                page.Say("wanted", $"{card.TargetName}, by {card.Patron}");
            }
        }
    }

    private static void Sheet(GoldenPage page, SortieSheet sheet)
    {
        page.Say("sheet", [sheet.Heading, sheet.Line]);
        page.Say("term", sheet.Pays.Concat(sheet.Costs).Select(term => $"{term.Label}: {term.Value}"));
    }

    private static void TheGate(GoldenPage page)
    {
        page.Section("the gate");
        static RecruitOffer Aoi(double health = 100, double talent = 1, WarriorClass taught = WarriorClass.None) =>
            new("Aoi", new WarriorStats { MaxHealth = health }, talent, Price: 0) { Class = taught };
        void Read(DojoState dojo, RecruitOffer man)
        {
            GateSheet sheet = GateModel.Describe(dojo, man);
            page.Say("line", $"{sheet.Name}: {sheet.Line}");
            page.Say("card", sheet.Cards.Select(card => $"{card.Label}: {card.Figure}. {card.Line}"));
            page.Say("refusal", sheet.Refusal);
        }

        foreach (double talent in new[] { 0.6, 1, 1.1, 1.4 })
        {
            Read(Dojo(), Aoi(talent: talent));
        }

        foreach (WarriorClass taught in Enum.GetValues<WarriorClass>())
        {
            Read(Dojo(), Aoi(taught: taught));
        }

        DojoState mixed = Dojo(men: 1);
        mixed.Roster.Recruit("Weak", new WarriorStats { MaxHealth = 50 });
        Read(mixed, Aoi(health: 1));
        Read(mixed, Aoi(health: 60));
        Read(mixed, Aoi(health: 900));
        Read(Dojo(men: 0), Aoi());
        Read(Dojo(food: 1), Aoi());
        Read(Dojo(food: 3, gold: 1), Aoi());
        Read(Dojo(food: 0, gold: 7), Aoi());

        DojoState full = Dojo(men: 0);
        for (int man = 1; full.HasRoomForAnother; man++)
        {
            full.Roster.Recruit($"Man {man}");
        }

        Read(full, Aoi());

        DojoState drilled = Dojo(gold: 20_000);
        Build(drilled, SchoolNodeId.TrainingGround);
        drilled.Hire(StaffRole.DrillMaster);
        Read(drilled, Aoi());

        page.Say("chat", GateModel.FromTheChat(new GateArrival("Viewer_1", Aoi(), OfTheGoal: true)));
        page.Say("chat", GateModel.FromTheChat(new GateArrival(null, Aoi(), OfTheGoal: true)));
        page.Say("chat", GateModel.FromTheChat(new GateArrival("Viewer_1", Aoi())));
        page.Say("chat", GateModel.FromTheChat(new GateArrival(null, Aoi())));
    }

    private static void TheProvince(GoldenPage page)
    {
        page.Section("the province");
        page.Say("village", Province.Names);
        foreach (Allegiance held in Enum.GetValues<Allegiance>())
        {
            foreach (int warning in new[] { 0, 1, 2 })
            {
                foreach (bool pressed in new[] { false, true })
                {
                    SettlementTile tile = new("Ayabe", held, warning, 2, 1, warning == 2 ? 1 : 3, pressed);
                    page.Say($"{held}", [ProvinceModel.Line(tile), ProvinceModel.Held(tile), ProvinceModel.Pressure(tile) ?? "(nothing)"]);
                }
            }
        }
    }

    private static void TheGuide(GoldenPage page)
    {
        page.Section("the guide");
        GuideDay today = GuideDay.Of(Dojo());
        page.Say("mark", GuideWords.Mark);
        foreach (GuideMoment moment in Enum.GetValues<GuideMoment>())
        {
            page.Say(moment.ToString(), $"{GuideWords.Title(moment)}: {GuideWords.Line(moment, today, "Space")}");
        }
    }

    private static void TheSchoolAndTheStores(GoldenPage page)
    {
        page.Section("the school and the stores");
        DojoState dojo = Dojo();
        page.Say("building", SchoolModel.Describe(dojo).SelectMany(branch => branch.Nodes).Select(node => node.Name));
        page.Say("post", SchoolModel.Posts(dojo).Select(post => $"{post.Name}, {post.Building}"));
        page.Say("role", Enum.GetValues<StaffRole>().Select(SchoolModel.RoleName));
        page.Say("talent", Enum.GetValues<TalentBand>().Select(MarketModel.NameOf));

        WarriorStats his = WarriorStats.Recruit() with { Strength = 70, Accuracy = 20 };
        page.Say("against", MarketModel.Against(his, WarriorStats.Recruit()).Select(line => $"{line.Name}: {line.Told}"));
        page.Say("against nobody", MarketModel.Against(his, null).Select(line => $"{line.Name}: {line.Told}"));

        foreach (DojoState of in new[] { dojo, Dojo(food: 3), Dojo(men: 0) })
        {
            StripLine strip = StripModel.Describe(of);
            page.Say("strip", $"{strip.Day} {strip.Term}: {string.Join(", ", strip.Stores.Select(store => store.Name))}");
        }
    }

    private static void TheCounter(GoldenPage page)
    {
        page.Section("the counter");
        DojoState dojo = Dojo();
        RosterEntry ayame = dojo.Roster.Living.First();
        CounterCard counter = QuartermasterModel.Describe(dojo, ayame.Id)!;
        page.Say("carries", counter.WeaponName);
        page.Say("rack", QuartermasterModel.Rack(dojo, ayame.Id)!.Offers.Select(offer => offer.Weapon.Name));
        page.Say("thrown", counter.Thrown.Select(offer => offer.Thrown.Name));
        foreach (ArmorSlotRow slot in counter.Slots)
        {
            page.Say($"armour, {slot.Slot}", slot.Offers.Select(offer => offer.Piece.Name));
        }

        page.Say("suit", [Armor.None().Name, Armor.Light().Name, Armor.Medium().Name]);
        page.Say("charm", Omamori.All.Select(charm => charm.Name));

        Warrior man = ayame.Warrior;
        man.Weapon = Weapon.Katana();
        page.Say("reforge", QuartermasterModel.ForgeCosts(man, 40));
        man.Mastery.Set("Katana", 0.42);
        page.Say("reforge", QuartermasterModel.ForgeCosts(man, 40));
        man.Weapon = Weapon.Forged(man.Weapon, 1.1);
        page.Say("reforged", man.Weapon.Name);

        man.AddDisability(BodyPart.SwordArm);
        man.Weapon = Weapon.Nodachi();
        page.Say("one-armed", RosterModel.Describe(dojo).Select(row => $"{row.Name}: {row.WeaponName}, {row.ArmorName}"));
    }

    private static void ANewTerm(GoldenPage page)
    {
        page.Section("a new term");
        page.Say("province", NewTermModel.Provinces.Select(choice => $"{choice.Name}: {choice.Cost}"));
        foreach (DifficultyTier tier in Enum.GetValues<DifficultyTier>())
        {
            page.Say($"preview {tier}", NewTermModel.Preview(7, tier).Select(line => $"{line.Label}: {line.Reading}"));
        }

        page.Say("seed", NewTermModel.Spell(1_234_567_890));
    }

    private static void TheKeys(GoldenPage page)
    {
        page.Section("the keys");
        const long special = 1L << 22;
        page.Say("act", KeyBook.Acts.Select(KeyBook.NameOf));
        page.Say("button", Enumerable.Range(0, 12).Select(KeyBook.ButtonName));
        foreach (long key in new[] { special | 1, special | 0x13, special | 0x14, 65 })
        {
            page.Say("key", KeyBook.KeyName(key, "the engine's own name"));
        }

        KeyBook keys = new();
        foreach (long key in new[] { special | 0x0F, special | 2, special | 0x15, 200, 65 })
        {
            page.Say("ask for a key", keys.AskKey(HandAct.Take, key).Refused);
        }

        foreach (int button in new[] { 11, 5, 2 })
        {
            page.Say("ask for a button", keys.AskButton(HandAct.Take, button).Refused);
        }
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using Domina.Core.Campaign;
using Domina.Core.Model;

namespace Domina.Core.Dojo.Save;

/// <summary>Writes and reads the dojo's save.</summary>
/// <remarks>
/// <para>
/// Three rules come from GDD §2: <b>versioned</b> (the file states its own format),
/// <b>merge-on-load</b> (a missing field is filled with its default, an unrecognised field is ignored)
/// and <b>try/catch</b> (a corrupted file does not crash the game, it carries what it can).
/// </para>
/// <para>
/// Loading therefore <b>never throws</b>: it returns a <see cref="LoadResult"/> and writes what it
/// could not rescue into the warning list. A single corrupted warrior record does not take the rest of
/// the roster with it — everyone else loads and that warrior is skipped.
/// </para>
/// </remarks>
public static class DojoSaveFile
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Produces a save object from the live state.</summary>
    public static DojoSnapshot Capture(DojoState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        List<WarriorSnapshot> warriors = [];
        foreach (RosterEntry entry in state.Roster.Entries)
        {
            Warrior w = entry.Warrior;
            warriors.Add(new WarriorSnapshot(
                w.Id.Value,
                w.Name,
                w.BaseStats,
                w.Honor,
                w.IsAlive,
                [.. w.Disabilities.Select(d => d.Part)],
                w.ArmorWear,
                WeaponSnapshot.From(w.Weapon),
                ArmorSnapshot.From(w.Armor),
                w.Thrown is null ? null : ThrownWeaponSnapshot.From(w.Thrown),
                entry.RecoveryDaysRemaining,
                entry.TrainingDays,
                w.Talent,
                entry.Drill,
                w.Path,
                w.Class,
                w.Morale,
                entry.Released,
                w.Mastery.Learned.Count == 0 ? null : new Dictionary<string, double>(w.Mastery.Learned),
                w.Charms.Count == 0 ? null : [.. w.Charms],
                entry.Retired,
                entry.Victories,
                entry.Activity == DojoActivity.Training,
                w.Face,
                entry.ViewerNamed,
                entry.NamedToday));
        }

        return new DojoSnapshot(
            DojoSnapshot.CurrentVersion,
            state.Day,
            state.Resources,
            warriors,
            state.Seed,
            state.AcceptedBountyDay,
            state.ClaimedBountyDay,
            [.. state.School.Owned],
            [.. state.HiredToday],
            [.. state.Staff.Posts.Select(p => new PostSnapshot(p.Key, p.Value?.Value))],
            [.. state.School.UnderConstruction.Select(s => new BuildSiteSnapshot(s.Key, s.Value))],
            state.LastFeastDay,
            SeasonSnapshot.From(state.Season),
            Capture(state.Tribunal),
            state.Difficulty,
            [.. state.CharmStore.Select(pair => new CharmStackSnapshot(pair.Key, pair.Value))],
            CaptureProvince(state),
            [.. Enum.GetValues<Patron>().Select(p => new StandingSnapshot(
                p,
                state.Standing.Of(p),
                state.Standing.GiftsTo(p),
                state.Standing.LastFiled(p)))],
            [.. state.TakenOffers],
            state.Name,
            [.. state.Marks],
            state.Instructor,
            state.RecruitStallTerms,
            [.. state.StaffHiredToday],
            state.Trial == TrialRules.None ? null : TrialRulesText.Format(state.Trial),
            state.Goal.IsUntouched
                ? null
                : new CommunityGoalSnapshot(state.Goal.Bits, state.Goal.Came, state.Goal.LastDay, state.Goal.Man),
            state.Departed is null ? null : DepartureSnapshot.From(state.Departed));
    }

    private static ProvinceSnapshot CaptureProvince(DojoState state) => new(
        [.. state.Province.Settlements.Select(s =>
            new SettlementSnapshot(s.Index, s.Held, s.Warning, s.Contracts, s.ChangedDay))],
        state.Province.NextMoveDay,
        state.Province.Deniability,
        state.Province.RaidPending,
        state.Province.TargetKnownUntil,
        state.Province.AnsweredForMoveDay,
        state.Sacks);

    private static TribunalSnapshot Capture(Tribunal tribunal) => new(
        tribunal.Standing is Summons standing ? Capture(standing) : null,
        [.. tribunal.Queue.Select(Capture)],
        [.. tribunal.Immunity.Select(pair => new ImmunitySnapshot(pair.Key.Value, pair.Value))],
        tribunal.Voters.Count == 0 ? null : [.. tribunal.Voters]);

    private static SummonsSnapshot Capture(Summons summons) => new(
        summons.Warrior.Value,
        summons.Name,
        summons.Honor,
        summons.Willpower,
        summons.OpenedDay,
        summons.Tally.Bushi,
        summons.Tally.Ronin,
        summons.Vote);

    public static string Write(DojoState state) =>
        JsonSerializer.Serialize(Capture(state), _options);

    /// <summary>
    /// Reads the save text. It <b>does not throw</b>: when it cannot read, it returns a failed result.
    /// </summary>
    public static LoadResult Load(string? json, DojoTuning? tuning = null)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return LoadResult.Failed(new LoadWarning(LoadTrouble.EmptySave));
        }

        DojoSnapshot? snapshot;
        try
        {
            snapshot = JsonSerializer.Deserialize<DojoSnapshot>(json, _options);
        }
        catch (JsonException e)
        {
            return LoadResult.Failed(new LoadWarning(LoadTrouble.Unreadable) { Problem = e.Message });
        }

        if (snapshot is null)
        {
            return LoadResult.Failed(new LoadWarning(LoadTrouble.EmptyObject));
        }

        try
        {
            return Restore(snapshot, tuning);
        }
        catch (Exception e)
        {
            // Whole as JSON and impossible in what it says. Thrown on, it would keep the backup from being tried.
            return LoadResult.Failed(new LoadWarning(LoadTrouble.CannotRestore) { Problem = e.Message });
        }
    }

    /// <summary>
    /// Reads the save, falling back to yesterday's copy if today's cannot be read at all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Open Decision #15, closed 2026-09-12: the backup exists for a <b>corrupted file</b> and for
    /// nothing else. It is never offered as a choice, there is no "go back to the previous day" in the
    /// game, and the fallback happens only when the current save cannot be read — a save that loads
    /// with warnings is a save that loaded, and merge-on-load has already done its work on it.
    /// </para>
    /// <para>
    /// In a game with permadeath an undo door is the one thing that would empty every other rule of
    /// its cost, so the door is not built at all rather than built and hidden behind a confirmation.
    /// The player who really wants it can copy a file on disk — that is a deliberate line, and it is
    /// outside the game.
    /// </para>
    /// <para>
    /// When the fallback does fire it says so: the warning is the same honesty merge-on-load owes,
    /// because a player who has lost a day must be told rather than left to notice.
    /// </para>
    /// </remarks>
    /// <param name="json">The current save's text.</param>
    /// <param name="backup">Yesterday's text, if there is one.</param>
    /// <param name="tuning">The day-loop settings the restored dojo runs on.</param>
    public static LoadResult LoadWithBackup(string? json, string? backup, DojoTuning? tuning = null)
    {
        LoadResult current = Load(json, tuning);
        if (current.Succeeded || string.IsNullOrWhiteSpace(backup))
        {
            return current;
        }

        LoadResult older = Load(backup, tuning);
        if (!older.Succeeded)
        {
            return current;
        }

        return new LoadResult(
            older.State,
            [
                new LoadWarning(LoadTrouble.OlderLoaded),
                .. current.Warnings,
                .. older.Warnings,
            ]);
    }

    /// <summary>Turns the save object into live state, writing what it could not rescue as warnings.</summary>
    public static LoadResult Restore(DojoSnapshot snapshot, DojoTuning? tuning = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        List<LoadWarning> warnings = [];
        if (snapshot.Version > DojoSnapshot.CurrentVersion)
        {
            warnings.Add(new LoadWarning(LoadTrouble.NewerVersion) { Number = snapshot.Version });
        }

        // The tier is the one balance-shaped thing that does come out of the file, because it is a
        // decision the player made rather than a number the patch owns: the multipliers themselves are
        // re-derived here from the code's own tables.
        Difficulty difficulty = Difficulty.Of(snapshot.Difficulty);

        DojoState state = new(
            tuning,
            difficulty.Apply(new EconomyTuning()),
            encounters: difficulty.Apply(new EncounterTuning()),
            difficulty: snapshot.Difficulty)
        {
            Resources = snapshot.Resources,
            Trial = TrialOf(snapshot, warnings),
        };

        if (snapshot.Day < 1)
        {
            warnings.Add(new LoadWarning(LoadTrouble.InvalidDay) { Number = snapshot.Day });
        }

        state.RestoreDay(Math.Max(1, snapshot.Day));
        state.RestoreSeed(snapshot.Seed);
        state.RestoreBounty(snapshot.AcceptedBountyDay, snapshot.ClaimedBountyDay);
        state.RestoreTakenOffers(snapshot.TakenOffers);

        state.RestoreMarks(snapshot.Marks);

        // A term written before the school could be named loads with the name it always had.
        if (!string.IsNullOrWhiteSpace(snapshot.Name))
        {
            state.Name = snapshot.Name;
        }

        // And a term written before the instructor could be named loads kept by the post.
        if (!string.IsNullOrWhiteSpace(snapshot.Instructor))
        {
            state.Instructor = snapshot.Instructor;
        }
        state.RestoreSchool(
            snapshot.School ?? [],
            snapshot.Sites ?? []);
        state.RestoreStaff(
            (snapshot.Staff ?? []).Select(p =>
                (p.Role, p.Master is int id ? new WarriorId(id) : (WarriorId?)null)));
        state.RestoreFeast(snapshot.LastFeastDay);
        state.RestoreHiredToday(snapshot.HiredRecruits ?? []);
        state.RestoreRecruitStall(snapshot.RecruitStall);
        state.RestoreStaffHiredToday(snapshot.StaffHiredToday);
        if (snapshot.Province is ProvinceSnapshot province)
        {
            state.RestoreProvince(province);
        }

        if (snapshot.Standing is { Count: > 0 })
        {
            state.RestoreStanding(snapshot.Standing);
        }

        state.RestoreCharms(
            (snapshot.Charms ?? []).Select(c => new KeyValuePair<OmamoriKind, int>(c.Kind, c.Count)));
        state.RestoreSeason(snapshot.Season ?? new SeasonSnapshot());
        state.RestoreTribunal(snapshot.Tribunal ?? new TribunalSnapshot());

        if (snapshot.Goal is CommunityGoalSnapshot goal)
        {
            state.Goal.Restore(goal.Bits, goal.Came, goal.LastDay, goal.Man);
        }

        foreach (WarriorSnapshot? record in snapshot.Warriors ?? [])
        {
            if (record is null)
            {
                warnings.Add(new LoadWarning(LoadTrouble.EmptyRecord));
                continue;
            }

            try
            {
                RestoreWarrior(state, record, warnings);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException)
            {
                warnings.Add(new LoadWarning(LoadTrouble.ManSkipped) { Number = record.Id, Problem = e.Message });
            }
        }

        ForgetTheMissing(state, warnings);

        state.VerifyPosts(warnings);

        if (snapshot.Departed is DepartureSnapshot departed)
        {
            state.Depart(departed.ToDeparture());
        }

        return new LoadResult(state, warnings);
    }

    /// <summary>Takes a man who did not load off the tribunal's books: a day with a verdict on him cannot close.</summary>
    private static void ForgetTheMissing(DojoState state, List<LoadWarning> warnings)
    {
        List<Summons> called = [.. state.Tribunal.Queue];
        if (state.Tribunal.Standing is Summons standing)
        {
            called.Add(standing);
        }

        foreach (Summons summons in called.Where(s => state.Roster.Find(s.Warrior) is null))
        {
            state.Tribunal.Forget(summons.Warrior);
            warnings.Add(new LoadWarning(LoadTrouble.SummonsDropped) { Name = summons.Name });
        }
    }

    /// <summary>The trial's rules the file names; an unreadable set loads as none, and says so.</summary>
    private static TrialRules TrialOf(DojoSnapshot snapshot, List<LoadWarning> warnings)
    {
        if (snapshot.Trial is null)
        {
            return TrialRules.None;
        }

        if (TrialRulesText.TryParse(snapshot.Trial, out TrialRules trial))
        {
            return trial;
        }

        warnings.Add(new LoadWarning(LoadTrouble.UnknownTrial) { Name = snapshot.Trial });
        return TrialRules.None;
    }

    /// <summary>Puts one man back on the roster, or says why he is left out.</summary>
    private static void RestoreWarrior(DojoState state, WarriorSnapshot record, List<LoadWarning> warnings)
    {
        if (record.Armor is { } worn
            && (worn.Head is null || worn.Torso is null || worn.SwordArm is null
                || worn.OffArm is null || worn.RightLeg is null || worn.LeftLeg is null))
        {
            warnings.Add(new LoadWarning(LoadTrouble.ArmourMissing) { Number = record.Id });
            return;
        }

        string name = record.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = $"Nameless {record.Id}";
            warnings.Add(new LoadWarning(LoadTrouble.Unnamed) { Number = record.Id, Given = name });
        }

        if (record.IsAlive && state.Roster.IsNameTaken(name))
        {
            string unique = $"{name} ({record.Id})";
            warnings.Add(new LoadWarning(LoadTrouble.NameTaken) { Name = name, Given = unique });
            name = unique;
        }

        Warrior warrior = new(
            new WarriorId(record.Id),
            name,
            record.Stats,
            record.Weapon?.ToWeapon(),
            record.Armor?.ToArmor(),
            record.Thrown?.ToThrownWeapon())
        {
            Honor = HonorScale.Clamp(record.Honor),
            ArmorWear = record.ArmorWear,
            Talent = record.Talent <= 0 ? 1 : record.Talent,
            Path = record.Path,
            Class = record.Class,
            Morale = MoraleScale.Clamp(record.Morale),
            Face = string.IsNullOrWhiteSpace(record.Face) ? null : record.Face,
        };

        // A weapon nobody in this build knows is kept rather than dropped: the mastery is stored by
        // name, and merge-on-load must not quietly delete what a later build may hand back.
        if (record.Mastery is not null)
        {
            warrior.RestoreMastery(record.Mastery);
        }

        // The slots are not checked on load: the cap belongs to the shrine standing <b>today</b>, and a
        // dojo that lost its monk must not have the charms already on its men quietly deleted. What it
        // cannot do is fit another one until it is back under the cap.
        foreach (OmamoriKind charm in record.Charms ?? [])
        {
            warrior.Wear(charm);
        }

        foreach (BodyPart part in record.Disabilities ?? [])
        {
            warrior.AddDisability(part);
        }

        if (state.Roster.Find(warrior.Id) is not null)
        {
            warnings.Add(new LoadWarning(LoadTrouble.IdTaken) { Number = record.Id });
            return;
        }

        RosterEntry entry = state.Roster.Add(warrior);
        entry.Injure(Math.Max(0, record.RecoveryDaysRemaining));
        entry.TrainingDays = Math.Max(0, record.TrainingDays);
        entry.Drill = record.Drill;
        entry.Victories = Math.Max(0, record.Victories);
        entry.ViewerNamed = record.ViewerNamed;
        entry.NamedToday = double.IsFinite(record.NamedToday) ? record.NamedToday : 0;

        if (record.Training)
        {
            entry.Train();
        }

        if (!record.IsAlive)
        {
            state.Roster.Kill(warrior.Id);
        }
        else if (record.Released)
        {
            state.Roster.Release(warrior.Id);
        }
        else if (record.Retired)
        {
            state.Roster.Retire(warrior.Id);
        }
    }
}

/// <summary>The result of a load attempt.</summary>
/// <remarks>
/// The warnings are carried so that they <b>do not stay silent</b>: the price of merge-on-load is the
/// file loading incompletely without a word. The interface must be able to show them to the player.
/// </remarks>
public sealed record LoadResult(DojoState? State, IReadOnlyList<LoadWarning> Warnings)
{
    public bool Succeeded => State is not null;

    public static LoadResult Failed(LoadWarning reason) => new(null, [reason]);
}

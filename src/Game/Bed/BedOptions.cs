using System.Globalization;
using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Game.Combat;

namespace Domina.Game.Bed;

/// <summary>Which fight the bed runs.</summary>
internal enum BedFighter
{
    /// <summary>The harness's own stand-in fight, built from Godot nodes (<see cref="TrivialFight"/>).</summary>
    Trivial,

    /// <summary>The engine-free resolver behind the door, run inside Godot's runtime as a calibration.</summary>
    Core,

    /// <summary>
    /// The engine's fight, <see cref="EngineFight"/>: the resolver Phase C moves into Godot decision by
    /// decision, on Godot's physics server.
    /// </summary>
    Engine,

    /// <summary>
    /// The engine-free resolver carrying out its steps on Godot's physics server (Phase B): the fighter each
    /// Phase C slice is read against fight for fight.
    /// </summary>
    Space,
}

/// <summary>Who steps the fight.</summary>
internal enum BedLane
{
    /// <summary>The bed's own loop: a fight is stepped tick after tick inside one engine frame.</summary>
    Manual,

    /// <summary>The engine's fixed physics step: one tick per physics frame, many fights side by side.</summary>
    Frame,
}

/// <summary>What a fighter's body is on the physics server.</summary>
internal enum BedBody
{
    /// <summary>A <c>StaticBody2D</c>: a moved transform reaches the server's broadphase at once.</summary>
    Static,

    /// <summary>A <c>CharacterBody2D</c>: kinematic, so the server applies a moved transform on its next step.</summary>
    Character,
}

/// <summary>How the frame the blow lands is found.</summary>
internal enum BedClip
{
    /// <summary>The fighter's <c>AnimationPlayer</c> is advanced every tick and its method key calls the blow.</summary>
    Mixer,

    /// <summary>The method key's time is read off the same clip once, and the tick count is compared to it.</summary>
    Keys,
}

/// <summary>How the blade finds the man it is swung at.</summary>
internal enum BedBlade
{
    /// <summary>A shape query against the fight's physics space (<c>IntersectShape</c>).</summary>
    Query,

    /// <summary>The blade's shape tested against the target's body shape alone (<c>Shape2D.Collide</c>).</summary>
    Shape,
}

/// <summary>The engine bed's command line (the arguments after Godot's <c>--</c>).</summary>
/// <param name="Fixes">
/// Which of the reference resolver's bugs the engine's fight fixes; <c>none</c> is the resolver line for line.
/// </param>
/// <param name="Match">The bed's own sweep fought as a match (<c>BattleSetup.Match</c>), where a broken man yields.</param>
/// <param name="Field">The ground the bed's own sweep is fought on; the sim has its own <c>--field</c>.</param>
/// <param name="Sim">
/// The sim's own arguments, everything after <c>--sim</c>: the bed runs that measurement over its
/// fighter instead of a sweep of its own. Null for the bed's own sweep.
/// </param>
/// <param name="ReportPath">Where the sim's report is written; the console if left out.</param>
internal sealed record BedOptions(
    BedFighter Fighter,
    BedLane Lane,
    BedBody Body,
    BedClip Clip,
    BedBlade Blade,
    ArenaMotion Motion,
    EngineGround Ground,
    ResolverFixes Fixes,
    bool Match,
    FieldFeature Field,
    int Fights,
    ulong FirstSeed,
    int Slots,
    bool Rebuild,
    bool Profile,
    string? DigestPath,
    IReadOnlyList<string>? Sim,
    string? ReportPath)
{
    /// <summary>The balance trial's rules the bed's own sweep is fought under; the sim has its own <c>--trial</c>.</summary>
    public TrialRules Trial { get; init; }

    public const string Usage =
        "engine bed: -- [--fighter trivial|core|engine|space] [--lane manual|frame] [--body static|character] "
        + "[--clip mixer|keys] [--blade query|shape] [--motion every|contact] [--ground slide|server] [--fixes all|none|bind,freehits,crowd,yield,chargecount] [--match] [--field open|fog|mud|bridge|night|tate] [--trial all|none|1,2,3,4,5,12a,12b,18,19] [--fights N] [--seed S] [--slots K] [--rebuild] [--profile] [--digest <file>]\n"
        + "  the frame lane needs Godot's own --fixed-fps 20 before the --, or it runs in real time\n"
        + "engine bed, the sim's measurement: -- --fighter core|engine|space [--motion every|contact] [--ground slide|server] [--fixes ...] [--report <file>] [--profile] --sim <the sim's arguments>";

    public static BedOptions Default { get; } = new(
        BedFighter.Trivial, BedLane.Manual, BedBody.Static, BedClip.Keys, BedBlade.Shape, ArenaMotion.Contact, EngineGround.Slide, ResolverFixes.All, false, FieldFeature.Open, 10_000, 1, 256, false, false, null,
        null, null);

    /// <summary>Reads the arguments; an unknown or malformed one is an error, never a silent default.</summary>
    public static BedOptions Parse(IReadOnlyList<string> arguments, out string? error)
    {
        BedOptions options = Default;
        error = null;

        for (int i = 0; i < arguments.Count; i++)
        {
            string name = arguments[i];
            string? value = i + 1 < arguments.Count ? arguments[i + 1] : null;
            bool takesValue = true;

            switch (name)
            {
                case "--fighter" when Enum.TryParse(value, true, out BedFighter fighter):
                    options = options with { Fighter = fighter };
                    break;
                case "--lane" when Enum.TryParse(value, true, out BedLane lane):
                    options = options with { Lane = lane };
                    break;
                case "--body" when Enum.TryParse(value, true, out BedBody body):
                    options = options with { Body = body };
                    break;
                case "--clip" when Enum.TryParse(value, true, out BedClip clip):
                    options = options with { Clip = clip };
                    break;
                case "--blade" when Enum.TryParse(value, true, out BedBlade blade):
                    options = options with { Blade = blade };
                    break;
                case "--motion" when Enum.TryParse(value, true, out ArenaMotion motion):
                    options = options with { Motion = motion };
                    break;
                case "--ground" when Enum.TryParse(value, true, out EngineGround ground):
                    options = options with { Ground = ground };
                    break;
                case "--fixes" when Enum.TryParse(value, true, out ResolverFixes fixes) && (fixes & ~ResolverFixes.All) == 0:
                    options = options with { Fixes = fixes };
                    break;
                case "--match":
                    options = options with { Match = true };
                    takesValue = false;
                    break;
                case "--field" when Enum.TryParse(value, true, out FieldFeature field) && Enum.IsDefined(field):
                    options = options with { Field = field };
                    break;
                case "--trial" when TrialRulesText.TryParse(value, out TrialRules trial)
                    && (trial is TrialRules.None || trial.Has(TrialRulesText.InTheFight)):
                    options = options with { Trial = trial & TrialRulesText.InTheFight };
                    break;
                case "--fights" when int.TryParse(value, CultureInfo.InvariantCulture, out int fights) && fights > 0:
                    options = options with { Fights = fights };
                    break;
                case "--seed" when ulong.TryParse(value, CultureInfo.InvariantCulture, out ulong seed):
                    options = options with { FirstSeed = seed };
                    break;
                case "--slots" when int.TryParse(value, CultureInfo.InvariantCulture, out int slots) && slots > 0:
                    options = options with { Slots = slots };
                    break;
                case "--digest" when !string.IsNullOrEmpty(value):
                    options = options with { DigestPath = value };
                    break;
                case "--report" when !string.IsNullOrEmpty(value):
                    options = options with { ReportPath = value };
                    break;
                case "--sim":
                    // Everything after it is the sim's: its switches are its own and are read by it.
                    return Checked(options with { Sim = [.. arguments.Skip(i + 1)] }, out error);
                case "--rebuild":
                    options = options with { Rebuild = true };
                    takesValue = false;
                    break;
                case "--profile":
                    options = options with { Profile = true };
                    takesValue = false;
                    break;
                default:
                    error = $"cannot read '{name}{(value is null ? string.Empty : " " + value)}'";
                    return options;
            }

            if (takesValue)
            {
                i++;
            }
        }

        return Checked(options, out error);
    }

    /// <summary>The combinations that cannot be run, refused.</summary>
    private static BedOptions Checked(BedOptions options, out string? error)
    {
        error = null;

        if (options.Fixes != ResolverFixes.All && options.Fighter != BedFighter.Engine)
        {
            error = "--fixes is the engine fight's: the resolver keeps its bugs";
            return options;
        }

        if (options.Trial != TrialRules.None && options.Fighter != BedFighter.Engine)
        {
            error = "--trial is the engine fight's: the resolver has none of its rules";
            return options;
        }

        if (options.Field != FieldFeature.Open || AsksFor(options.Sim, "--field", except: "open"))
        {
            if (options.Fighter != BedFighter.Engine)
            {
                error = "--field is the engine fight's: the resolver has no rules for it";
                return options;
            }

            if (options.OnTheServer && (options.Field == FieldFeature.Bridge || AsksFor(options.Sim, "--field", "bridge")))
            {
                error = "the narrow bridge is fought on the slide: the physics server's ground has no edges to narrow";
                return options;
            }
        }

        if (options.Sim is null)
        {
            if (options.Rebuild && options.Fighter != BedFighter.Trivial)
            {
                error = "--rebuild is the stand-in fight's: the resolver's space is pooled";
            }
            else if (options.Match && options.Fighter == BedFighter.Trivial)
            {
                error = "--match needs a resolver's fight: --fighter core, engine or space";
            }
            else if (options.ReportPath is not null)
            {
                error = "--report is the sim's report: it needs --sim";
            }

            return options;
        }

        if (options.Fighter == BedFighter.Trivial)
        {
            error = "--sim needs a resolver to fight its fights: --fighter core, engine or space";
        }
        else if (options with { Fighter = Default.Fighter, Motion = Default.Motion, Ground = Default.Ground, Fixes = Default.Fixes, Sim = null, ReportPath = null, Profile = false } != Default)
        {
            // The sim's run has its own fight count, seeds and lane; a sweep switch of the bed's would be
            // silently ignored.
            error = "with --sim the bed reads only --fighter, --motion, --ground, --fixes, --report and --profile; the rest is the sim's";
        }
        else if (options.OnTheServer && AsksFor(options.Sim, "--ground", "kinematic"))
        {
            error = "the physics server has no push-out ground: --ground kinematic needs --fighter core, or engine off the server";
        }

        return options;
    }

    /// <summary>Do the sim's arguments set a switch to this value — or, with neither named, to any but one?</summary>
    private static bool AsksFor(IReadOnlyList<string>? sim, string name, string? value = null, string? except = null) =>
        sim is not null && sim
            .Zip(sim.Skip(1))
            .Any(pair => pair.First == name
                && (value is null || pair.Second.Equals(value, StringComparison.OrdinalIgnoreCase))
                && !pair.Second.Equals(except, StringComparison.OrdinalIgnoreCase));

    public string Describe() => Sim is not null
        ? $"fighter={Fighter}{(OnTheServer ? $" motion={Motion}" : string.Empty)}{GroundNote} sim".ToLowerInvariant()
            + $" \"{string.Join(' ', Sim)}\""
        : (Fighter == BedFighter.Trivial
        ? $"fighter=trivial lane={Lane} body={Body} clip={Clip} blade={Blade} slots={(Lane == BedLane.Frame ? Slots : 1)} "
            + $"rebuild={(Rebuild ? "yes" : "no")}"
        : $"fighter={Fighter} lane={Lane}{(OnTheServer ? $" motion={Motion}" : string.Empty)}{GroundNote} "
            + $"slots={(Lane == BedLane.Frame ? Slots : 1)}").ToLowerInvariant();

    /// <summary>Does the fighter stand on Godot's physics server?</summary>
    public bool OnTheServer => Fighter == BedFighter.Space || (Fighter == BedFighter.Engine && Ground == EngineGround.Server);

    /// <summary>Does the bed build the engine's runner (the engine's fight on either ground, or the space fighter)?</summary>
    public bool EngineRunner => Fighter is BedFighter.Engine or BedFighter.Space;

    private string GroundNote =>
        (Fighter == BedFighter.Engine ? $" ground={Ground} fixes={Fixes.ToString().Replace(", ", "+")}" : string.Empty)
        + (Match ? " match" : string.Empty)
        + (Field == FieldFeature.Open ? string.Empty : $" field={Field}")
        + (Trial == TrialRules.None ? string.Empty : $" trial={TrialRulesText.Format(Trial)}");
}

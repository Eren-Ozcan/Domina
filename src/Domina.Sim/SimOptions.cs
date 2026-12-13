using System.Globalization;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;

namespace Domina.Sim;

/// <summary>The run settings parsed from the command line.</summary>
/// <param name="PlayerArmor">
/// If given, it overrides the kit in the scenario; if <c>null</c> the scenario's own is used.
/// </param>
internal sealed record SimOptions(
    Scenario Scenario,
    int Battles,
    ulong FirstSeed,
    IRetreatPolicy? RetreatPolicy,
    string PolicyLabel,
    string? CsvPath,
    CombatTuning Tuning,
    Armor? PlayerArmor,
    string ArmorLabel,
    double? PlayerSpeed = null,
    CampaignOptions? Campaign = null,
    MoraleBand MoraleBand = default,
    double? PlayerMorale = null,
    double? PlayerMastery = null,
    MasteryBand MasteryBand = default,
    ImplementSpec Implements = default,
    FieldFeature Field = FieldFeature.Open)
{
    /// <summary>The balance trial's rules the run is measured under (<c>--trial</c>); none unless asked for.</summary>
    public TrialRules Trial { get; init; }

    /// <summary>The band actually used — an unset record field defaults to zeroes, not to the design's band.</summary>
    public MoraleBand EffectiveMoraleBand =>
        MoraleBand == default ? Domina.Core.Model.MoraleBand.Default : MoraleBand;

    /// <inheritdoc cref="EffectiveMoraleBand"/>
    public MasteryBand EffectiveMasteryBand =>
        MasteryBand == default ? Domina.Core.Model.MasteryBand.Default : MasteryBand;
}

/// <summary>The parse result: settings, a help request, or an error.</summary>
internal sealed record ParsedArgs(SimOptions? Options, string? Error, bool HelpRequested)
{
    public static ParsedArgs Help() => new(null, null, HelpRequested: true);

    public static ParsedArgs Fail(string message) => new(null, message, HelpRequested: false);

    public static ParsedArgs Ok(SimOptions options) => new(options, null, HelpRequested: false);
}

internal static class SimArgs
{
    public const int DefaultBattles = 10_000;
    public const ulong DefaultSeed = 1;
    public const string DefaultScenario = "3v3";

    public static ParsedArgs Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        string scenarioName = DefaultScenario;
        int battles = DefaultBattles;
        ulong firstSeed = DefaultSeed;
        string policySpec = "never";
        string? csvPath = null;
        CombatTuning tuning = CombatTuning.Default;
        Armor? playerArmor = null;
        string armorLabel = "from the scenario";
        double? playerSpeed = null;
        bool campaign = false;
        int days = CampaignOptions.DefaultDays;
        int campaigns = CampaignOptions.DefaultCampaigns;
        int partySize = CampaignOptions.DefaultPartySize;
        int rosterTarget = CampaignOptions.DefaultRosterTarget;
        int startingGold = CampaignOptions.DefaultStartingGold;
        double repairAt = CampaignOptions.DefaultRepairAtWearShare;
        int reserveDays = CampaignOptions.DefaultReserveDays;
        bool useOffers = false;
        ThreatBand acceptUpTo = ThreatBand.Dire;
        bool cautiousWhenThin = false;
        EncounterTuning encounters = new();
        EventTuning events = new();
        bool useMarket = false;
        MarketPick marketPick = MarketPick.Value;
        MarketTuning marketTuning = new();
        bool useBounties = false;
        EconomyTuning economy = new();
        TrainingTuning training = new();
        double? acceptRatio = null;
        bool useSchool = false;
        SchoolBranch? schoolOnly = null;
        bool usePaths = false;
        bool useStaff = false;
        MoraleTuning moraleTuning = new();
        MasteryTuning masteryTuning = new();
        double? playerMastery = null;
        ImplementSpec implements = default;
        MasteryBand masteryBand = MasteryBand.Default;
        bool useCharms = false;
        bool acceptCountsCharms = false;
        CharmFit charmFit = CharmFit.IronGate;
        ThrownFit thrownFit = ThrownFit.None;
        ArmFit armFit = ArmFit.None;
        WarriorClass? classFit = null;
        OfferPick offerPick = OfferPick.Newest;
        ProvinceTuning provinceTuning = new();
        bool meetRaids = true;
        bool useAudience = false;
        RetirementPolicy retirement = RetirementPolicy.None;
        bool smithUpgrades = false;
        StandingTuning standingTuning = new();
        bool trainClasses = false;
        HonorTuning honorTuning = new();
        double honorDecayPerDay = new DojoTuning().HonorDecayPerDay;
        int retireVictories = new DojoTuning().VictoriesForRetirement;
        double? playerMorale = null;
        MoraleBand moraleBand = MoraleBand.Default;
        SchoolTuning schoolTuning = new();
        StaffTuning staffTuning = new();
        DifficultyTier difficulty = DifficultyTier.Master;
        int rosterCapacity = new DojoTuning().RosterCapacity;
        SeasonTuning seasonTuning = new();
        bool hide = false;
        int finalRest = 0;
        FieldFeature field = FieldFeature.Open;
        HashSet<FieldFeature> numbersOf = [];
        TrialRules trial = TrialRules.None;
        bool shoulderNumber = false;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];

            if (arg is "-h" or "--help")
            {
                return ParsedArgs.Help();
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                return ParsedArgs.Fail($"Unexpected argument: {arg}");
            }

            if (i + 1 >= args.Count)
            {
                return ParsedArgs.Fail($"{arg} expects a value.");
            }

            string value = args[++i];

            switch (arg)
            {
                case "--scenario":
                    scenarioName = value;
                    break;

                case "--battles":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out battles)
                        || battles <= 0)
                    {
                        return ParsedArgs.Fail($"--battles must be a positive integer: {value}");
                    }

                    break;

                case "--seed":
                    if (!ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out firstSeed))
                    {
                        return ParsedArgs.Fail($"--seed must be a non-negative integer: {value}");
                    }

                    break;

                case "--policy":
                    policySpec = value;
                    break;

                case "--out":
                    csvPath = value;
                    break;

                case "--grievous":
                    if (!TryFraction(value, out double grievous))
                    {
                        return ParsedArgs.Fail($"--grievous must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { GrievousSeverityThreshold = grievous };
                    break;

                case "--sever":
                    if (!TryFraction(value, out double sever))
                    {
                        return ParsedArgs.Fail($"--sever must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { BaseDismembermentChance = sever };
                    break;

                case "--charge-chance":
                    if (!TryFraction(value, out double chargeChance))
                    {
                        return ParsedArgs.Fail($"--charge-chance must be between 0 and 1: {value}");
                    }

                    // Flattens the Aggression curve so the axis stays flat: pulling both ends to the
                    // same value fixes the probability independently of the warrior.
                    tuning = tuning with
                    {
                        ChargeChanceAtZeroAggression = chargeChance,
                        ChargeChanceAtMaxAggression = chargeChance,
                    };
                    break;

                case "--speed":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double speedValue)
                        || speedValue is < 0 or > 100)
                    {
                        return ParsedArgs.Fail($"--speed must be between 0 and 100: {value}");
                    }

                    playerSpeed = speedValue;
                    break;

                case "--charge-chance-min":
                    if (!TryFraction(value, out double chanceMin))
                    {
                        return ParsedArgs.Fail($"--charge-chance-min must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { ChargeChanceAtZeroAggression = chanceMin };
                    break;

                case "--charge-chance-max":
                    if (!TryFraction(value, out double chanceMax))
                    {
                        return ParsedArgs.Fail($"--charge-chance-max must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { ChargeChanceAtMaxAggression = chanceMax };
                    break;

                case "--class-charge":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double classCharge)
                        || classCharge < 0)
                    {
                        return ParsedArgs.Fail($"--class-charge must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PoisonChargeAppetite = classCharge };
                    break;

                case "--player-charge":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double playerCharge)
                        || playerCharge < 0)
                    {
                        return ParsedArgs.Fail($"--player-charge must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PlayerChargeAppetite = playerCharge };
                    break;

                case "--enemy-charge":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double enemyCharge)
                        || enemyCharge < 0)
                    {
                        return ParsedArgs.Fail($"--enemy-charge must be a non-negative number: {value}");
                    }

                    tuning = tuning with { EnemyChargeAppetite = enemyCharge };
                    break;

                case "--backstep":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double backstep)
                        || backstep < 0)
                    {
                        return ParsedArgs.Fail($"--backstep must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PoisonBackstepSeconds = backstep };
                    break;

                case "--backstep-reach":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double backstepReach)
                        || backstepReach < 0)
                    {
                        return ParsedArgs.Fail($"--backstep-reach must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PoisonBackstepReachShare = backstepReach };
                    break;

                case "--backstep-headroom":
                    if (!TryFraction(value, out double backstepHeadroom))
                    {
                        return ParsedArgs.Fail($"--backstep-headroom must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { PoisonBackstepHeadroom = backstepHeadroom };
                    break;

                case "--charge-windup":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double chargeWindup)
                        || chargeWindup < 0)
                    {
                        return ParsedArgs.Fail($"--charge-windup must be a non-negative number: {value}");
                    }

                    tuning = tuning with { ChargeWindupSeconds = chargeWindup };
                    break;

                case "--charge-speed":
                    if (!TryMultiplier(value, out double chargeSpeed))
                    {
                        return ParsedArgs.Fail($"--charge-speed must be 1 or more: {value}");
                    }

                    tuning = tuning with { ChargeSpeedMultiplier = chargeSpeed };
                    break;

                case "--charge-damage":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double chargeDamage)
                        || chargeDamage < 0)
                    {
                        return ParsedArgs.Fail($"--charge-damage must be a non-negative number: {value}");
                    }

                    tuning = tuning with { ChargeDamageAtFullSpeed = chargeDamage };
                    break;

                case "--charge-counter":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double chargeCounter)
                        || chargeCounter is < 0 or > 1)
                    {
                        return ParsedArgs.Fail($"--charge-counter must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { ChargeTargetCounterChance = chargeCounter };
                    break;

                case "--armor-attack-penalty":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double armorAttack)
                        || armorAttack < 0)
                    {
                        return ParsedArgs.Fail($"--armor-attack-penalty must be a non-negative number: {value}");
                    }

                    tuning = tuning with { ArmorAttackSlowdownAtFullWeight = armorAttack };
                    break;

                case "--stun-chance":
                    if (!TryFraction(value, out double stunChance))
                    {
                        return ParsedArgs.Fail($"--stun-chance must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { BaseStunChance = stunChance };
                    break;

                case "--stun-disarm":
                    if (!TryFraction(value, out double stunDisarm))
                    {
                        return ParsedArgs.Fail($"--stun-disarm must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { StunDisarmChance = stunDisarm };
                    break;

                case "--stun-threshold":
                    if (!TryFraction(value, out double stunThreshold))
                    {
                        return ParsedArgs.Fail($"--stun-threshold must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { StunSeverityThreshold = stunThreshold };
                    break;

                case "--stun-seconds":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double stunSeconds)
                        || stunSeconds < 0)
                    {
                        return ParsedArgs.Fail($"--stun-seconds must be a non-negative number: {value}");
                    }

                    tuning = tuning with { StunSeconds = stunSeconds };
                    break;

                case "--stun-head":
                    if (!TryMultiplier(value, out double stunHead))
                    {
                        return ParsedArgs.Fail($"--stun-head must be 1 or more: {value}");
                    }

                    tuning = tuning with { StunHeadMultiplier = stunHead };
                    break;

                case "--stun-armor-share":
                    if (!TryFraction(value, out double stunArmorShare))
                    {
                        return ParsedArgs.Fail($"--stun-armor-share must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { ArmorStunResistanceShare = stunArmorShare };
                    break;

                case "--catch-chance":
                    if (!TryFraction(value, out double catchChance))
                    {
                        return ParsedArgs.Fail($"--catch-chance must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { BaseCatchChance = catchChance };
                    break;

                case "--catch-bind":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double catchBind)
                        || catchBind < 0)
                    {
                        return ParsedArgs.Fail($"--catch-bind must be a non-negative number: {value}");
                    }

                    tuning = tuning with { CatchBindSeconds = catchBind };
                    break;

                case "--catch-two-handed":
                    if (!TryFraction(value, out double catchTwoHanded))
                    {
                        return ParsedArgs.Fail($"--catch-two-handed must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { CatchTwoHandedFactor = catchTwoHanded };
                    break;

                case "--attack-stamina":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double attackStamina)
                        || attackStamina < 0)
                    {
                        return ParsedArgs.Fail($"--attack-stamina must be a non-negative number: {value}");
                    }

                    tuning = tuning with { AttackStaminaCost = attackStamina };
                    break;

                case "--dodge-stamina":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double dodgeStamina)
                        || dodgeStamina < 0)
                    {
                        return ParsedArgs.Fail($"--dodge-stamina must be a non-negative number: {value}");
                    }

                    tuning = tuning with { DodgeStaminaCost = dodgeStamina };
                    break;

                case "--block-stamina":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double blockStamina)
                        || blockStamina < 0)
                    {
                        return ParsedArgs.Fail($"--block-stamina must be a non-negative number: {value}");
                    }

                    tuning = tuning with { BlockStaminaCost = blockStamina };
                    break;

                case "--enemy-profiles":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--enemy-profiles must be on or off: {value}");
                    }

                    tuning = tuning with
                    {
                        TargetProfiles = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase),
                    };
                    break;

                case "--class-profiles":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--class-profiles must be on or off: {value}");
                    }

                    tuning = tuning with
                    {
                        ClassProfiles = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase),
                    };
                    break;

                case "--ground":
                    if (!Enum.TryParse(value, ignoreCase: true, out ArenaGround ground) || !Enum.IsDefined(ground))
                    {
                        return ParsedArgs.Fail($"--ground must be slide or kinematic: {value}");
                    }

                    tuning = tuning with { Ground = ground };
                    break;

                case "--field":
                    if (!Enum.TryParse(value, ignoreCase: true, out field) || !Enum.IsDefined(field))
                    {
                        return ParsedArgs.Fail($"--field must be open, fog, mud, bridge, night or tate: {value}");
                    }

                    break;

                case "--bridge-order":
                    if (!Enum.TryParse(value, ignoreCase: true, out BridgeOrder order) || !Enum.IsDefined(order))
                    {
                        return ParsedArgs.Fail(
                            $"--bridge-order must be roster, strongest, weakest, healthiest, armoured or shortestreach: {value}");
                    }

                    tuning = tuning with { BridgeOrder = order };
                    break;

                case "--trial":
                    if (!TrialRulesText.TryParse(value, out trial))
                    {
                        return ParsedArgs.Fail($"--trial must be all, none or some of {TrialRulesText.Known}: {value}");
                    }

                    break;

                case "--shoulder-block":
                    if (!TryFraction(value, out double shoulderBlock))
                    {
                        return ParsedArgs.Fail($"--shoulder-block must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { ShoulderBlockBonus = shoulderBlock };
                    shoulderNumber = true;
                    break;

                case "--fog-sight":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double fogSight)
                        || fogSight is < 0 or > 1)
                    {
                        return ParsedArgs.Fail($"--fog-sight must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { FogSight = fogSight };
                    numbersOf.Add(FieldFeature.Fog);
                    break;

                case "--mud-speed":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mudSpeed)
                        || mudSpeed is <= 0 or > 1)
                    {
                        return ParsedArgs.Fail($"--mud-speed must be above 0 and at most 1: {value}");
                    }

                    tuning = tuning with { MudSpeed = mudSpeed };
                    numbersOf.Add(FieldFeature.Mud);
                    break;

                case "--mud-armor":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mudArmor)
                        || mudArmor < 0)
                    {
                        return ParsedArgs.Fail($"--mud-armor must be a non-negative number: {value}");
                    }

                    tuning = tuning with { MudArmorPenaltyAtFullWeight = mudArmor };
                    numbersOf.Add(FieldFeature.Mud);
                    break;

                case "--mud-charge":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mudCharge)
                        || mudCharge is < 0 or > 1)
                    {
                        return ParsedArgs.Fail($"--mud-charge must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { MudCharge = mudCharge };
                    numbersOf.Add(FieldFeature.Mud);
                    break;

                case "--bridge-width":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double bridgeWidth)
                        || bridgeWidth < 0)
                    {
                        return ParsedArgs.Fail($"--bridge-width must be a non-negative number: {value}");
                    }

                    tuning = tuning with { BridgeWidth = bridgeWidth };
                    numbersOf.Add(FieldFeature.Bridge);
                    break;

                case "--night-accuracy":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double nightAccuracy)
                        || nightAccuracy is < 0 or > 1)
                    {
                        return ParsedArgs.Fail($"--night-accuracy must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { NightAccuracy = nightAccuracy };
                    numbersOf.Add(FieldFeature.Night);
                    break;

                case "--night-first-blow":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double nightFirstBlow)
                        || nightFirstBlow < 1)
                    {
                        return ParsedArgs.Fail($"--night-first-blow must be at least 1: {value}");
                    }

                    tuning = tuning with { NightFirstBlow = nightFirstBlow };
                    numbersOf.Add(FieldFeature.Night);
                    break;

                case "--tate-width":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double tateWidth)
                        || tateWidth < 0)
                    {
                        return ParsedArgs.Fail($"--tate-width must be a non-negative number: {value}");
                    }

                    tuning = tuning with { TateWidth = tateWidth };
                    numbersOf.Add(FieldFeature.Tate);
                    break;

                case "--tate-cover":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double tateCover)
                        || tateCover < 0)
                    {
                        return ParsedArgs.Fail($"--tate-cover must be a non-negative number: {value}");
                    }

                    tuning = tuning with { TateCover = tateCover };
                    numbersOf.Add(FieldFeature.Tate);
                    break;

                case "--tate-protection":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double tateProtection)
                        || tateProtection is < 0 or > 1)
                    {
                        return ParsedArgs.Fail($"--tate-protection must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { TateProtection = tateProtection };
                    numbersOf.Add(FieldFeature.Tate);
                    break;

                case "--stamina-regen":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double staminaRegen)
                        || staminaRegen < 0)
                    {
                        return ParsedArgs.Fail($"--stamina-regen must be a non-negative number: {value}");
                    }

                    tuning = tuning with { StaminaRegenPerSecond = staminaRegen };
                    break;

                case "--catch-stamina":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double catchStamina)
                        || catchStamina < 0)
                    {
                        return ParsedArgs.Fail($"--catch-stamina must be a non-negative number: {value}");
                    }

                    tuning = tuning with { CatchStaminaCost = catchStamina };
                    break;

                case "--catch-accuracy":
                    if (!TryFraction(value, out double catchAccuracy))
                    {
                        return ParsedArgs.Fail($"--catch-accuracy must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { CatchAccuracyBonusAtMax = catchAccuracy };
                    break;

                case "--morale":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double moraleAt)
                        || moraleAt is < 0 or > 100)
                    {
                        return ParsedArgs.Fail($"--morale must be between 0 and 100: {value}");
                    }

                    playerMorale = moraleAt;
                    break;

                case "--panic-chance":
                    if (!TryFraction(value, out double panicChance))
                    {
                        return ParsedArgs.Fail($"--panic-chance must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { BasePanicChance = panicChance };
                    break;

                case "--panic-health":
                    if (!TryFraction(value, out double panicHealth))
                    {
                        return ParsedArgs.Fail($"--panic-health must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { PanicHealthShare = panicHealth };
                    break;

                case "--will-resist":
                    if (!TryFraction(value, out double willResist))
                    {
                        return ParsedArgs.Fail($"--will-resist must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { WillPanicResistance = willResist };
                    break;

                case "--morale-swing":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double swing)
                        || swing < 0)
                    {
                        return ParsedArgs.Fail($"--morale-swing must be a non-negative number: {value}");
                    }

                    tuning = tuning with { MoralePanicSwing = swing };
                    break;

                case "--morale-floor":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double floor)
                        || floor <= 0)
                    {
                        return ParsedArgs.Fail($"--morale-floor must be a positive number: {value}");
                    }

                    moraleBand = moraleBand with { AtZero = floor };
                    break;

                case "--morale-ceiling":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double moraleCeiling)
                        || moraleCeiling <= 0)
                    {
                        return ParsedArgs.Fail($"--morale-ceiling must be a positive number: {value}");
                    }

                    moraleBand = moraleBand with { AtFull = moraleCeiling };
                    break;

                case "--mastery":
                    if (!TryFraction(value, out double masteryAt))
                    {
                        return ParsedArgs.Fail($"--mastery must be between 0 and 1: {value}");
                    }

                    playerMastery = masteryAt;
                    break;

                case "--mastery-accuracy":
                    if (!TryFraction(value, out double masteryAccuracy))
                    {
                        return ParsedArgs.Fail($"--mastery-accuracy must be between 0 and 1: {value}");
                    }

                    masteryBand = masteryBand with { AccuracyAtFull = masteryAccuracy };
                    break;

                case "--mastery-rate":
                    if (!TryFraction(value, out double masteryRate))
                    {
                        return ParsedArgs.Fail($"--mastery-rate must be between 0 and 1: {value}");
                    }

                    masteryTuning = masteryTuning with { GainPerDay = masteryRate };
                    break;

                case "--mastery-fight":
                    if (!TryFraction(value, out double masteryFight))
                    {
                        return ParsedArgs.Fail($"--mastery-fight must be between 0 and 1: {value}");
                    }

                    masteryTuning = masteryTuning with { FightGain = masteryFight };
                    break;

                case "--funeral-relief":
                    if (!TryFraction(value, out double funeralRelief))
                    {
                        return ParsedArgs.Fail($"--funeral-relief must be between 0 and 1: {value}");
                    }

                    staffTuning = staffTuning with { FuneralRelief = funeralRelief };
                    break;

                case "--province":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--province must be on or off: {value}");
                    }

                    provinceTuning = provinceTuning with
                    {
                        Active = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase),
                    };
                    break;

                case "--province-warning":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int warning)
                        || warning < 1)
                    {
                        return ParsedArgs.Fail($"--province-warning must be a positive integer: {value}");
                    }

                    provinceTuning = provinceTuning with { WarningToFall = warning };
                    break;

                case "--province-contracts":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int freeContracts)
                        || freeContracts < 1)
                    {
                        return ParsedArgs.Fail($"--province-contracts must be a positive integer: {value}");
                    }

                    provinceTuning = provinceTuning with
                    {
                        ContractsForNeutral = freeContracts,
                        ContractsForHis = freeContracts + 1,
                    };
                    break;

                case "--province-pushback":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pushBack)
                        || pushBack < 0)
                    {
                        return ParsedArgs.Fail($"--province-pushback must be a non-negative integer: {value}");
                    }

                    provinceTuning = provinceTuning with { PushBackDays = pushBack };
                    break;

                case "--deniability":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bound)
                        || bound < 1)
                    {
                        return ParsedArgs.Fail($"--deniability must be a positive integer: {value}");
                    }

                    provinceTuning = provinceTuning with { Deniability = bound };
                    break;

                case "--settlement-reward":
                    if (!TryFraction(value, out double settlementReward))
                    {
                        return ParsedArgs.Fail($"--settlement-reward must be between 0 and 1: {value}");
                    }

                    provinceTuning = provinceTuning with { RewardSharePerSettlement = settlementReward };
                    break;

                case "--raid-size":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int raidBase)
                        || raidBase < 1)
                    {
                        return ParsedArgs.Fail($"--raid-size must be a positive integer: {value}");
                    }

                    provinceTuning = provinceTuning with { RaidBase = raidBase };
                    break;

                case "--raid-most":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int raidMost)
                        || raidMost < 1)
                    {
                        return ParsedArgs.Fail($"--raid-most must be a positive integer: {value}");
                    }

                    provinceTuning = provinceTuning with { RaidMost = raidMost };
                    break;

                case "--meet-raids":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--meet-raids must be on or off: {value}");
                    }

                    meetRaids = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--charm-price":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double charmPrice)
                        || charmPrice < 0)
                    {
                        return ParsedArgs.Fail($"--charm-price must be a non-negative number: {value}");
                    }

                    economy = economy with { CharmPriceFactor = charmPrice };
                    break;

                case "--master-worth":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double masterWorth)
                        || masterWorth <= 0)
                    {
                        return ParsedArgs.Fail($"--master-worth must be a positive number: {value}");
                    }

                    staffTuning = staffTuning with { MasterEfficiency = masterWorth };
                    break;

                case "--smith-upgrades":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--smith-upgrades must be on or off: {value}");
                    }

                    smithUpgrades = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--forged-damage":
                    if (!TryFraction(value, out double forgedDamage))
                    {
                        return ParsedArgs.Fail($"--forged-damage must be between 0 and 1: {value}");
                    }

                    schoolTuning = schoolTuning with { ForgedWeaponDamage = forgedDamage };
                    break;

                case "--train-classes":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--train-classes must be on or off: {value}");
                    }

                    trainClasses = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--classed-chance":
                    if (!TryFraction(value, out double classedChance))
                    {
                        return ParsedArgs.Fail($"--classed-chance must be between 0 and 1: {value}");
                    }

                    marketTuning = marketTuning with { ClassedChance = classedChance };
                    break;

                case "--classed-price":
                    if (!TryMultiplier(value, out double classedPrice))
                    {
                        return ParsedArgs.Fail($"--classed-price must be 1 or more: {value}");
                    }

                    marketTuning = marketTuning with { ClassedPriceFactor = classedPrice };
                    break;

                case "--standing":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--standing must be on or off: {value}");
                    }

                    // Off means the three parties still move, and nothing they think is worth
                    // anything — the control the question needs.
                    standingTuning = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        ? standingTuning
                        : standingTuning with
                        {
                            ClerkRewardPerTier = 0,
                            GuildPricePerTier = 0,
                            TempleCharmPerTier = 0,
                        };
                    break;

                case "--ai-crowd":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--ai-crowd must be on or off: {value}");
                    }

                    useAudience = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--retire":
                    retirement = value.ToLowerInvariant() switch
                    {
                        "off" => RetirementPolicy.None,
                        "all" => RetirementPolicy.Everyone,
                        "maimed" => RetirementPolicy.Maimed,
                        _ => (RetirementPolicy?)null,
                    } ?? RetirementPolicy.None;

                    if (!new[] { "off", "all", "maimed" }.Contains(value.ToLowerInvariant()))
                    {
                        return ParsedArgs.Fail($"--retire must be off, all or maimed: {value}");
                    }

                    break;

                case "--retire-victories":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int careers)
                        || careers < 1)
                    {
                        return ParsedArgs.Fail($"--retire-victories must be a positive integer: {value}");
                    }

                    retireVictories = careers;
                    break;

                case "--charms":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--charms must be on or off: {value}");
                    }

                    useCharms = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--charm-fit":
                    if (!Enum.TryParse(value, ignoreCase: true, out charmFit))
                    {
                        return ParsedArgs.Fail(
                            "--charm-fit must be first, weakest or a charm name "
                            + $"(steadyhand, irongate, longbreath, quietmind, swiftfoot): {value}");
                    }

                    break;

                case "--offer-pick":
                    if (!Enum.TryParse(value, ignoreCase: true, out offerPick))
                    {
                        return ParsedArgs.Fail(
                            $"--offer-pick must be newest, richest, stores or patient: {value}");
                    }

                    break;

                case "--offer-life":
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int offerLife)
                        || offerLife < 1)
                    {
                        return ParsedArgs.Fail($"--offer-life must be a day count of 1 or more: {value}");
                    }

                    encounters = encounters with { OfferLifeDays = offerLife };
                    break;

                case "--stale-fee":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double staleFee)
                        || staleFee < 0)
                    {
                        return ParsedArgs.Fail($"--stale-fee must be a share of 0 or more: {value}");
                    }

                    encounters = encounters with { StaleFeePerDay = staleFee };
                    break;

                case "--thrown-fit":
                    if (!Enum.TryParse(value, ignoreCase: true, out thrownFit))
                    {
                        return ParsedArgs.Fail(
                            $"--thrown-fit must be none, bow or everyone: {value}");
                    }

                    break;

                case "--arm-fit":
                    if (!Enum.TryParse(value, ignoreCase: true, out armFit))
                    {
                        return ParsedArgs.Fail($"--arm-fit must be none or class: {value}");
                    }

                    break;

                case "--weapon-gold":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double weaponGold)
                        || weaponGold < 0)
                    {
                        return ParsedArgs.Fail($"--weapon-gold must be a non-negative number: {value}");
                    }

                    economy = economy with { WeaponGoldPerDamageRate = weaponGold };
                    break;

                case "--class-fit":
                    if (!Enum.TryParse(value, ignoreCase: true, out WarriorClass wantedClass)
                        || wantedClass == WarriorClass.None)
                    {
                        return ParsedArgs.Fail($"--class-fit must be torite, dokushi or kyudo: {value}");
                    }

                    classFit = wantedClass;
                    break;

                case "--thrown-gold":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double thrownGold)
                        || thrownGold < 0)
                    {
                        return ParsedArgs.Fail($"--thrown-gold must be a non-negative number: {value}");
                    }

                    economy = economy with { ThrownGoldPerDamage = thrownGold };
                    break;

                case "--thrown-poison":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double thrownPoison)
                        || thrownPoison < 0)
                    {
                        return ParsedArgs.Fail($"--thrown-poison must be a non-negative number: {value}");
                    }

                    economy = economy with { ThrownPoisonPremium = thrownPoison };
                    break;

                case "--accept-charms":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--accept-charms must be on or off: {value}");
                    }

                    acceptCountsCharms = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--will-brake":
                    if (!TryFraction(value, out double willBrake))
                    {
                        return ParsedArgs.Fail($"--will-brake must be between 0 and 1: {value}");
                    }

                    moraleTuning = moraleTuning with { WillBrake = willBrake };
                    break;

                case "--class-catch-floor":
                    if (!TryFraction(value, out double catchFloor))
                    {
                        return ParsedArgs.Fail($"--class-catch-floor must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { UnskilledCatchImplementFactor = catchFloor };
                    break;

                case "--class-poison-share":
                    if (!TryFraction(value, out double poisonShare))
                    {
                        return ParsedArgs.Fail($"--class-poison-share must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { UnclassedPoisonFactor = poisonShare };
                    break;

                case "--class-range-share":
                    if (!TryFraction(value, out double rangeShare))
                    {
                        return ParsedArgs.Fail($"--class-range-share must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { UnclassedRangeFactor = rangeShare };
                    break;

                case "--implement-damage":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double implementDamage)
                        || implementDamage < 0)
                    {
                        return ParsedArgs.Fail(
                            $"--implement-damage must be a non-negative number: {value}");
                    }

                    implements = implements with { Damage = implementDamage };
                    break;

                case "--implement-cycle":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double implementCycle)
                        || implementCycle <= 0)
                    {
                        return ParsedArgs.Fail($"--implement-cycle must be a positive number: {value}");
                    }

                    implements = implements with { Cycle = implementCycle };
                    break;

                case "--blade-damage":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double bladeDamage)
                        || bladeDamage < 0)
                    {
                        return ParsedArgs.Fail($"--blade-damage must be a non-negative number: {value}");
                    }

                    implements = implements with { BladeDamage = bladeDamage };
                    break;

                case "--dose":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double dose)
                        || dose < 0)
                    {
                        return ParsedArgs.Fail($"--dose must be a non-negative number: {value}");
                    }

                    implements = implements with { Dose = dose };
                    break;

                case "--poison-damage":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double poisonDamage)
                        || poisonDamage < 0)
                    {
                        return ParsedArgs.Fail($"--poison-damage must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PoisonDamagePerTick = poisonDamage };
                    break;

                case "--poison-seconds":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double poisonSeconds)
                        || poisonSeconds < 0)
                    {
                        return ParsedArgs.Fail($"--poison-seconds must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PoisonSeconds = poisonSeconds };
                    break;

                case "--poison-tick":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double poisonTick)
                        || poisonTick <= 0)
                    {
                        return ParsedArgs.Fail($"--poison-tick must be a positive number: {value}");
                    }

                    tuning = tuning with { PoisonTickSeconds = poisonTick };
                    break;

                case "--poison-dose":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double poisonDose)
                        || poisonDose < 0)
                    {
                        return ParsedArgs.Fail($"--poison-dose must be a non-negative number: {value}");
                    }

                    tuning = tuning with { PoisonMaxDose = poisonDose };
                    break;

                case "--sick-accuracy":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double sickAim)
                        || sickAim < 0 || sickAim > 1)
                    {
                        return ParsedArgs.Fail($"--sick-accuracy must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { PoisonAccuracyPenaltyAtMaxDose = sickAim };
                    break;

                case "--sick-evasion":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double sickFeet)
                        || sickFeet < 0 || sickFeet > 1)
                    {
                        return ParsedArgs.Fail($"--sick-evasion must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { PoisonEvasionPenaltyAtMaxDose = sickFeet };
                    break;

                case "--sick-slow":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double sickSlow)
                        || sickSlow < 0 || sickSlow > 1)
                    {
                        return ParsedArgs.Fail($"--sick-slow must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { PoisonSlowAtMaxDose = sickSlow };
                    break;

                case "--armor-durability":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double durability)
                        || durability < 0)
                    {
                        return ParsedArgs.Fail($"--armor-durability must be a non-negative number: {value}");
                    }

                    tuning = tuning with { ArmorDurabilityScale = durability };
                    break;

                case "--block-chance":
                    if (!TryFraction(value, out double blockChance))
                    {
                        return ParsedArgs.Fail($"--block-chance must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { MaxBlockChance = blockChance };
                    break;

                case "--block-seconds":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double blockSeconds)
                        || blockSeconds < 0)
                    {
                        return ParsedArgs.Fail($"--block-seconds must be a non-negative number: {value}");
                    }

                    tuning = tuning with { BlockSeconds = blockSeconds };
                    break;

                case "--block-reduction":
                    if (!TryFraction(value, out double blockReduction))
                    {
                        return ParsedArgs.Fail($"--block-reduction must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { BlockDamageReduction = blockReduction };
                    break;

                case "--target-wounded":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double targetWounded)
                        || targetWounded < 0)
                    {
                        return ParsedArgs.Fail($"--target-wounded must be a non-negative number: {value}");
                    }

                    tuning = tuning with { TargetWoundedWeight = targetWounded };
                    break;

                case "--target-exposed":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double targetExposed)
                        || targetExposed < 0)
                    {
                        return ParsedArgs.Fail($"--target-exposed must be a non-negative number: {value}");
                    }

                    tuning = tuning with { TargetExposedWeight = targetExposed };
                    break;

                case "--target-crowd":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double targetCrowd)
                        || targetCrowd < 0)
                    {
                        return ParsedArgs.Fail($"--target-crowd must be a non-negative number: {value}");
                    }

                    tuning = tuning with { TargetCrowdPenalty = targetCrowd };
                    break;

                case "--target-sticky":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double targetSticky)
                        || targetSticky < 0)
                    {
                        return ParsedArgs.Fail($"--target-sticky must be a non-negative number: {value}");
                    }

                    tuning = tuning with { TargetStickiness = targetSticky };
                    break;

                case "--disarm-chance":
                    if (!TryFraction(value, out double disarmChance))
                    {
                        return ParsedArgs.Fail($"--disarm-chance must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { BaseDisarmChance = disarmChance };
                    break;

                case "--disarm-catch":
                    if (!TryFraction(value, out double disarmCatch))
                    {
                        return ParsedArgs.Fail($"--disarm-catch must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { CatchDisarmChance = disarmCatch };
                    break;

                case "--disarm-armor-share":
                    if (!TryFraction(value, out double disarmArmorShare))
                    {
                        return ParsedArgs.Fail($"--disarm-armor-share must be between 0 and 1: {value}");
                    }

                    tuning = tuning with { ArmorHardnessShare = disarmArmorShare };
                    break;

                case "--drop-distance":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double dropDistance)
                        || dropDistance < 0)
                    {
                        return ParsedArgs.Fail($"--drop-distance must be a non-negative number: {value}");
                    }

                    tuning = tuning with { WeaponDropDistance = dropDistance };
                    break;

                case "--pickup-radius":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double pickupRadius)
                        || pickupRadius < 0)
                    {
                        return ParsedArgs.Fail($"--pickup-radius must be a non-negative number: {value}");
                    }

                    tuning = tuning with { WeaponPickupRadius = pickupRadius };
                    break;

                case "--armor":
                    if (!TryParseArmor(value, out playerArmor))
                    {
                        return ParsedArgs.Fail(
                            $"Unknown kit: {value} (none | light | medium | heavy)");
                    }

                    armorLabel = playerArmor!.Name;
                    break;

                case "--mode":
                    if (!string.Equals(value, "battle", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "campaign", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--mode must be battle or campaign: {value}");
                    }

                    campaign = string.Equals(value, "campaign", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--days":
                    if (!TryCount(value, out days))
                    {
                        return ParsedArgs.Fail($"--days must be a positive integer: {value}");
                    }

                    break;

                case "--campaigns":
                    if (!TryCount(value, out campaigns))
                    {
                        return ParsedArgs.Fail($"--campaigns must be a positive integer: {value}");
                    }

                    break;

                case "--party":
                    if (!TryCount(value, out partySize) || partySize > 4)
                    {
                        return ParsedArgs.Fail($"--party must be between 1 and 4: {value}");
                    }

                    break;

                case "--roster":
                    if (!TryCount(value, out rosterTarget))
                    {
                        return ParsedArgs.Fail($"--roster must be a positive integer: {value}");
                    }

                    break;

                case "--gold":
                    if (!TryAmount(value, out startingGold))
                    {
                        return ParsedArgs.Fail($"--gold must be a non-negative integer: {value}");
                    }

                    break;

                case "--repair-at":
                    if (!TryFraction(value, out repairAt))
                    {
                        return ParsedArgs.Fail($"--repair-at must be between 0 and 1: {value}");
                    }

                    break;

                case "--reserve-days":
                    if (!TryAmount(value, out reserveDays))
                    {
                        return ParsedArgs.Fail($"--reserve-days must be a non-negative integer: {value}");
                    }

                    break;

                case "--offers":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--offers must be on or off: {value}");
                    }

                    useOffers = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--accept-up-to":
                    if (!Enum.TryParse(value, ignoreCase: true, out acceptUpTo))
                    {
                        return ParsedArgs.Fail(
                            $"--accept-up-to must be faint | rising | heavy | dire: {value}");
                    }

                    break;

                case "--cautious":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--cautious must be on or off: {value}");
                    }

                    cautiousWhenThin = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--market":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--market must be on or off: {value}");
                    }

                    useMarket = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--bounty":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--bounty must be on or off: {value}");
                    }

                    useBounties = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--market-refresh":
                    if (!TryCount(value, out int refreshDays))
                    {
                        return ParsedArgs.Fail(
                            $"--market-refresh must be a positive integer: {value}");
                    }

                    marketTuning = marketTuning with { RefreshDays = refreshDays };
                    break;

                case "--market-candidates":
                    if (!TryCount(value, out int candidates))
                    {
                        return ParsedArgs.Fail(
                            $"--market-candidates must be a positive integer: {value}");
                    }

                    marketTuning = marketTuning with { Candidates = candidates };
                    break;

                case "--market-ceiling":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double ceiling)
                        || ceiling < 0)
                    {
                        return ParsedArgs.Fail(
                            $"--market-ceiling must be a non-negative number: {value}");
                    }

                    marketTuning = marketTuning with { BestFollowCeiling = ceiling };
                    break;

                case "--risk-premium":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double premium)
                        || premium < 0)
                    {
                        return ParsedArgs.Fail($"--risk-premium must be a non-negative number: {value}");
                    }

                    economy = economy with { RiskPremium = premium };
                    break;

                case "--risk-free-health":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double riskFree)
                        || riskFree <= 0)
                    {
                        return ParsedArgs.Fail($"--risk-free-health must be a positive number: {value}");
                    }

                    economy = economy with { RiskFreeEnemyHealth = riskFree };
                    break;

                case "--accept-ratio":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double ratio)
                        || ratio <= 0)
                    {
                        return ParsedArgs.Fail($"--accept-ratio must be a positive number: {value}");
                    }

                    acceptRatio = ratio;
                    break;

                case "--school":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--school must be on or off: {value}");
                    }

                    useSchool = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--school-only":
                    if (string.Equals(value, "any", StringComparison.OrdinalIgnoreCase))
                    {
                        schoolOnly = null;
                        break;
                    }

                    if (!Enum.TryParse(value, ignoreCase: true, out SchoolBranch branch))
                    {
                        return ParsedArgs.Fail(
                            $"--school-only must be training | infirmary | steward | any: {value}");
                    }

                    schoolOnly = branch;
                    break;

                case "--staff":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--staff must be on or off: {value}");
                    }

                    useStaff = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--branch-wage":
                    if (!TryAmount(value, out int branchWage))
                    {
                        return ParsedArgs.Fail($"--branch-wage must be a non-negative integer: {value}");
                    }

                    staffTuning = staffTuning with { BranchWagePerDay = branchWage };
                    break;

                case "--staff-wage":
                    if (!TryAmount(value, out int situationalWage))
                    {
                        return ParsedArgs.Fail($"--staff-wage must be a non-negative integer: {value}");
                    }

                    staffTuning = staffTuning with { SituationalWagePerDay = situationalWage };
                    break;

                case "--empty-share":
                    if (!TryFraction(value, out double emptyShare))
                    {
                        return ParsedArgs.Fail($"--empty-share must be between 0 and 1: {value}");
                    }

                    staffTuning = staffTuning with { EmptyFacilityShare = emptyShare };
                    break;

                case "--mortal-save":
                    if (!TryFraction(value, out double mortalSave))
                    {
                        return ParsedArgs.Fail($"--mortal-save must be between 0 and 1: {value}");
                    }

                    staffTuning = staffTuning with { MortalSaveChance = mortalSave };
                    break;

                case "--limb-save":
                    if (!TryFraction(value, out double limbSave))
                    {
                        return ParsedArgs.Fail($"--limb-save must be between 0 and 1: {value}");
                    }

                    staffTuning = staffTuning with { LimbSaveChance = limbSave };
                    break;

                case "--school-price":
                    if (!double.TryParse(
                            value,
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double schoolPrice)
                        || schoolPrice < 0)
                    {
                        return ParsedArgs.Fail($"--school-price must be a non-negative number: {value}");
                    }

                    schoolTuning = schoolTuning with { PriceFactor = schoolPrice };
                    break;

                case "--class-price":
                    if (!double.TryParse(
                            value,
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double classPrice)
                        || classPrice < 0)
                    {
                        return ParsedArgs.Fail($"--class-price must be a non-negative number: {value}");
                    }

                    schoolTuning = schoolTuning with { ClassHallPriceFactor = classPrice };
                    break;

                case "--build-days":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double buildDays)
                        || buildDays < 0)
                    {
                        return ParsedArgs.Fail($"--build-days must be a non-negative number: {value}");
                    }

                    schoolTuning = schoolTuning with { BuildDaysFactor = buildDays };
                    break;

                case "--paths":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--paths must be on or off: {value}");
                    }

                    usePaths = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--path-days":
                    if (!TryCount(value, out int pathDays))
                    {
                        return ParsedArgs.Fail($"--path-days must be a positive integer: {value}");
                    }

                    training = training with { PathTrainingDays = pathDays };
                    break;

                case "--train-rate":
                    if (!TryFraction(value, out double trainRate))
                    {
                        return ParsedArgs.Fail($"--train-rate must be between 0 and 1: {value}");
                    }

                    training = training with { GapClosedPerDay = trainRate };
                    break;

                case "--will-focus":
                    if (!TryFraction(value, out double willFocus))
                    {
                        return ParsedArgs.Fail($"--will-focus must be between 0 and 1: {value}");
                    }

                    training = training with { WillFocus = willFocus };
                    break;

                case "--seppuku-threshold":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double seppuku)
                        || seppuku is < 0 or > 100)
                    {
                        return ParsedArgs.Fail($"--seppuku-threshold must be between 0 and 100: {value}");
                    }

                    honorTuning = honorTuning with { SeppukuThreshold = seppuku };
                    break;

                case "--retreat-honor":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double retreatHonor)
                        || retreatHonor < 0)
                    {
                        return ParsedArgs.Fail($"--retreat-honor must be a non-negative number: {value}");
                    }

                    honorTuning = honorTuning with { RetreatHonorPenalty = retreatHonor };
                    break;

                case "--honor-decay":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double honorDecay)
                        || honorDecay < 0)
                    {
                        return ParsedArgs.Fail($"--honor-decay must be a non-negative number: {value}");
                    }

                    honorDecayPerDay = honorDecay;
                    break;

                case "--missed-week-honor":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double missedWeek)
                        || missedWeek < 0)
                    {
                        return ParsedArgs.Fail(
                            $"--missed-week-honor must be a non-negative number: {value}");
                    }

                    seasonTuning = seasonTuning with { MissedWeekHonorPenalty = missedWeek };
                    break;

                case "--roster-cap":
                    if (!TryCount(value, out int rosterCap))
                    {
                        return ParsedArgs.Fail($"--roster-cap must be a positive integer: {value}");
                    }

                    rosterCapacity = rosterCap;
                    break;

                case "--difficulty":
                    if (!Enum.TryParse(value, ignoreCase: true, out difficulty))
                    {
                        return ParsedArgs.Fail(
                            $"--difficulty must be apprentice, master or legend: {value}");
                    }

                    break;

                case "--season-days":
                    if (!TryCount(value, out int seasonDays))
                    {
                        return ParsedArgs.Fail($"--season-days must be a positive integer: {value}");
                    }

                    seasonTuning = seasonTuning with { Days = seasonDays };
                    break;

                case "--week-fit-days":
                    if (!TryAmount(value, out int fitDays))
                    {
                        return ParsedArgs.Fail($"--week-fit-days must be a non-negative integer: {value}");
                    }

                    seasonTuning = seasonTuning with { FitDaysBeforeCharged = fitDays };
                    break;

                case "--grace-weeks":
                    if (!TryAmount(value, out int graceWeeks))
                    {
                        return ParsedArgs.Fail($"--grace-weeks must be a non-negative integer: {value}");
                    }

                    seasonTuning = seasonTuning with { GraceWeeks = graceWeeks };
                    break;

                case "--final-powers":
                    {
                        List<double> powers = [];
                        foreach (string part in value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            if (!double.TryParse(
                                    part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double power)
                                || power <= 0)
                            {
                                return ParsedArgs.Fail($"--final-powers takes positive numbers: {value}");
                            }

                            powers.Add(power);
                        }

                        if (powers.Count == 0)
                        {
                            return ParsedArgs.Fail("--final-powers needs at least one power.");
                        }

                        seasonTuning = seasonTuning with { FinalRoundPowers = powers };
                        break;
                    }

                case "--final-enemies":
                    {
                        List<int> counts = [];
                        foreach (string part in value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            if (!TryCount(part.Trim(), out int count))
                            {
                                return ParsedArgs.Fail($"--final-enemies takes positive integers: {value}");
                            }

                            counts.Add(count);
                        }

                        if (counts.Count == 0)
                        {
                            return ParsedArgs.Fail("--final-enemies needs at least one count.");
                        }

                        seasonTuning = seasonTuning with { FinalRoundEnemies = counts };
                        break;
                    }

                case "--night-power":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double nightPower)
                        || nightPower <= 0)
                    {
                        return ParsedArgs.Fail($"--night-power must be a positive number: {value}");
                    }

                    // The five bouts keep their shape and move together: the question is whether the
                    // night as a whole is priced right, not which bout is.
                    seasonTuning = seasonTuning with
                    {
                        FinalRoundPowers = [.. seasonTuning.FinalRoundPowers.Select(p => p * nightPower)],
                    };
                    break;

                case "--night-wound-day":
                    if (!TryFraction(value, out double woundDay))
                    {
                        return ParsedArgs.Fail($"--night-wound-day must be between 0 and 1: {value}");
                    }

                    seasonTuning = seasonTuning with { NightWoundHealthPerDay = woundDay };
                    break;

                case "--night-wound-floor":
                    if (!TryFraction(value, out double woundFloor))
                    {
                        return ParsedArgs.Fail($"--night-wound-floor must be between 0 and 1: {value}");
                    }

                    seasonTuning = seasonTuning with { NightWoundHealthFloor = woundFloor };
                    break;

                case "--night-max-wound":
                    if (!TryAmount(value, out int maxWound))
                    {
                        return ParsedArgs.Fail($"--night-max-wound must be a non-negative integer: {value}");
                    }

                    seasonTuning = seasonTuning with { NightMaxWoundDays = maxWound };
                    break;

                case "--final-rest":
                    if (!TryAmount(value, out finalRest))
                    {
                        return ParsedArgs.Fail($"--final-rest must be a non-negative integer: {value}");
                    }

                    break;

                case "--hide":
                    if (!string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
                    {
                        return ParsedArgs.Fail($"--hide must be on or off: {value}");
                    }

                    hide = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                    break;

                case "--fight-rate":
                    if (!TryFraction(value, out double fightRate))
                    {
                        return ParsedArgs.Fail($"--fight-rate must be between 0 and 1: {value}");
                    }

                    training = training with { FightGapClosed = fightRate };
                    break;

                case "--train-ceiling":
                    if (!double.TryParse(
                            value, NumberStyles.Float, CultureInfo.InvariantCulture, out double trainCeiling)
                        || trainCeiling <= 0)
                    {
                        return ParsedArgs.Fail($"--train-ceiling must be a positive number: {value}");
                    }

                    training = training with { SkillCeiling = trainCeiling };
                    break;

                case "--market-pick":
                    if (!Enum.TryParse(value, ignoreCase: true, out marketPick))
                    {
                        return ParsedArgs.Fail($"--market-pick must be value or best: {value}");
                    }

                    break;

                case "--event-chance":
                    if (!TryFraction(value, out double eventChance))
                    {
                        return ParsedArgs.Fail($"--event-chance must be between 0 and 1: {value}");
                    }

                    events = events with { ChancePerDay = eventChance };
                    break;

                case "--power-start":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double powerStart)
                        || powerStart <= 0)
                    {
                        return ParsedArgs.Fail($"--power-start must be a positive number: {value}");
                    }

                    encounters = encounters with { StartingPower = powerStart };
                    break;

                case "--power-per-day":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double perDay)
                        || perDay < 0)
                    {
                        return ParsedArgs.Fail($"--power-per-day must be a non-negative number: {value}");
                    }

                    encounters = encounters with { PowerPerDay = perDay };
                    break;

                case "--power-variance":
                    if (!TryFraction(value, out double variance))
                    {
                        return ParsedArgs.Fail($"--power-variance must be between 0 and 1: {value}");
                    }

                    encounters = encounters with { DailyVariance = variance };
                    break;

                case "--power-max":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double powerMax)
                        || powerMax <= 0)
                    {
                        return ParsedArgs.Fail($"--power-max must be a positive number: {value}");
                    }

                    encounters = encounters with { MaxPower = powerMax };
                    break;

                case "--duel-chance":
                    if (!TryFraction(value, out double duelChance))
                    {
                        return ParsedArgs.Fail($"--duel-chance must be between 0 and 1: {value}");
                    }

                    encounters = encounters with { DuelChance = duelChance };
                    break;

                case "--reward":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double reward)
                        || reward < 0)
                    {
                        return ParsedArgs.Fail($"--reward must be a non-negative number: {value}");
                    }

                    economy = economy with { VictoryGoldPerEnemyHealth = reward };
                    break;

                case "--spoils-food":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double spoilFood)
                        || spoilFood < 0)
                    {
                        return ParsedArgs.Fail($"--spoils-food must be a non-negative number: {value}");
                    }

                    economy = economy with { VictoryFoodPerEnemy = spoilFood };
                    break;

                case "--spoils-swing":
                    if (!double.TryParse(
                            value,
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double spoilSwing)
                        || spoilSwing < 0)
                    {
                        return ParsedArgs.Fail($"--spoils-swing must be a non-negative number: {value}");
                    }

                    economy = economy with { SpoilsSwing = spoilSwing };
                    break;

                case "--spoils-water":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double spoilWater)
                        || spoilWater < 0)
                    {
                        return ParsedArgs.Fail($"--spoils-water must be a non-negative number: {value}");
                    }

                    economy = economy with { VictoryWaterPerEnemy = spoilWater };
                    break;

                case "--armor-gold":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double armorGold)
                        || armorGold < 0)
                    {
                        return ParsedArgs.Fail($"--armor-gold must be a non-negative number: {value}");
                    }

                    economy = economy with { ArmorGoldPerDurability = armorGold };
                    break;

                case "--repair-gold":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double repairGold)
                        || repairGold < 0)
                    {
                        return ParsedArgs.Fail($"--repair-gold must be a non-negative number: {value}");
                    }

                    economy = economy with { RepairGoldPerWear = repairGold };
                    break;

                case "--food-price":
                    if (!TryAmount(value, out int foodPrice))
                    {
                        return ParsedArgs.Fail($"--food-price must be a non-negative integer: {value}");
                    }

                    economy = economy with { FoodPrice = foodPrice };
                    break;

                case "--water-price":
                    if (!TryAmount(value, out int waterPrice))
                    {
                        return ParsedArgs.Fail($"--water-price must be a non-negative integer: {value}");
                    }

                    economy = economy with { WaterPrice = waterPrice };
                    break;

                case "--medicine-price":
                    if (!TryAmount(value, out int medicinePrice))
                    {
                        return ParsedArgs.Fail($"--medicine-price must be a non-negative integer: {value}");
                    }

                    economy = economy with { MedicinePrice = medicinePrice };
                    break;

                case "--recruit-price":
                    if (!TryAmount(value, out int recruitPrice))
                    {
                        return ParsedArgs.Fail($"--recruit-price must be a non-negative integer: {value}");
                    }

                    economy = economy with { RecruitPrice = recruitPrice };
                    break;

                default:
                    return ParsedArgs.Fail($"Unknown option: {arg}");
            }
        }

        Scenario? scenario = Scenarios.Find(scenarioName);
        if (scenario is null)
        {
            string known = string.Join(", ", Scenarios.All.Select(s => s.Name));
            return ParsedArgs.Fail($"Unknown scenario: {scenarioName} (known: {known})");
        }

        if (!TryParsePolicy(policySpec, out IRetreatPolicy? policy, out string label))
        {
            return ParsedArgs.Fail(
                $"Unknown retreat policy: {policySpec} "
                + "(never | below:<0-1> | losing:<0-1> | at:<seconds>)");
        }

        if (FieldRefusal(field, numbersOf, tuning.Ground, campaign) is string refusal)
        {
            return ParsedArgs.Fail(refusal);
        }

        if (TrialRefusal(trial, shoulderNumber, tuning.Ground, campaign, useOffers) is string untried)
        {
            return ParsedArgs.Fail(untried);
        }

        if (useAudience && !(campaign && useOffers))
        {
            return ParsedArgs.Fail("--ai-crowd needs --mode campaign --offers on: only a season's own work pays a fee it can move");
        }

        CampaignOptions? campaignOptions = campaign
            ? new CampaignOptions(
                scenario,
                days,
                campaigns,
                partySize,
                rosterTarget,
                startingGold,
                repairAt,
                reserveDays,
                Difficulty.Of(difficulty).Apply(economy),
                new DojoTuning
                {
                    Training = training,
                    Morale = moraleTuning,
                    Mastery = masteryTuning,
                    RosterCapacity = rosterCapacity,
                    VictoriesForRetirement = retireVictories,
                    HonorDecayPerDay = honorDecayPerDay,
                },
                tuning,
                policy,
                useOffers,
                Difficulty.Of(difficulty).Apply(encounters),
                acceptUpTo,
                cautiousWhenThin,
                events,
                useMarket,
                marketTuning,
                marketPick,
                useBounties,
                acceptRatio,
                useSchool,
                schoolOnly,
                usePaths,
                schoolTuning,
                staffTuning,
                useStaff,
                moraleBand,
                seasonTuning,
                hide,
                finalRest,
                masteryBand,
                useCharms,
                provinceTuning,
                meetRaids,
                retirement,
                smithUpgrades,
                standingTuning,
                honorTuning,
                trainClasses,
                acceptCountsCharms,
                charmFit,
                thrownFit,
                armFit,
                classFit,
                offerPick)
            {
                UseAudience = useAudience,
                Trial = trial,
            }
            : null;

        return ParsedArgs.Ok(new SimOptions(
            scenario, battles, firstSeed, policy, label, csvPath, tuning, playerArmor, armorLabel,
            playerSpeed, campaignOptions, moraleBand, playerMorale, playerMastery, masteryBand,
            implements, field)
        {
            Trial = trial,
        });
    }

    /// <summary>What a trial set cannot be measured on, or <c>null</c>; refused for the reason a field is.</summary>
    private static string? TrialRefusal(
        TrialRules trial, bool shoulderNumber, ArenaGround ground, bool campaign, bool useOffers)
    {
        if (shoulderNumber && !trial.Has(TrialRules.ShoulderBlock))
        {
            return "--shoulder-block is the trial's number: it needs --trial 2 or all";
        }

        if (trial != TrialRules.None && !campaign && !trial.Has(TrialRulesText.InTheFight))
        {
            return "--trial 17, 24, 27, 28 and 29 are a season's rules: they need --mode campaign";
        }

        if (campaign && trial.Has(TrialRules.BoardFields) && !useOffers)
        {
            return "--trial 17 deals fields to the board's jobs: it needs --offers on";
        }

        return campaign && trial.Has(TrialRules.BoardFields) && ground != ArenaGround.Slide
            ? "--trial 17 needs --ground slide: the push-out ground has no edges to narrow for a bridge"
            : null;
    }

    /// <summary>What cannot be measured on a field, or <c>null</c>.</summary>
    /// <remarks>Each of these would otherwise be ignored in silence, and the report would read as if it had been.</remarks>
    private static string? FieldRefusal(
        FieldFeature field, HashSet<FieldFeature> numbersOf, ArenaGround ground, bool campaign)
    {
        if (numbersOf.Any(f => f != field))
        {
            return $"a field's numbers need that field: --field {numbersOf.First(f => f != field).ToString().ToLowerInvariant()}";
        }

        if (field != FieldFeature.Open && campaign)
        {
            return "--field is the duel bed's: no campaign deals a field out";
        }

        return field == FieldFeature.Bridge && ground != ArenaGround.Slide
            ? "--field bridge needs --ground slide: the push-out ground has no edges to narrow"
            : null;
    }

    /// <summary>
    /// Parses the kit to be forced onto the player's side.
    /// </summary>
    /// <remarks>
    /// Because armour is now slot by slot, the claim "good armour = less limb loss" can only be measured
    /// while the rest of the scenario is held fixed. This option is that measurement's tool.
    /// </remarks>
    private static bool TryParseArmor(string spec, out Armor? armor)
    {
        armor = spec.ToLowerInvariant() switch
        {
            "none" => Armor.None(),
            "light" => Armor.Light(),
            "medium" => Armor.Medium(),
            "heavy" => Armor.Heavy(),
            _ => null,
        };

        return armor is not null;
    }

    /// <summary>Multiplier axes: below 1 would turn a charge into a punishment, so there is nothing below that.</summary>
    private static bool TryMultiplier(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && value >= 1;

    private static bool TryFraction(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && value is >= 0 and <= 1;

    /// <summary>
    /// Parses the retreat policy.
    /// </summary>
    /// <remarks>
    /// In the game the retreat decision comes from the player's key; here a policy stands in for it.
    /// Measuring the difference in death and maiming between a player who "never pulls out" and one who
    /// "pulls out at 30% health" is the only way to balance the limb-loss mechanic — limb loss only
    /// happens in fights where you intervene in time.
    /// </remarks>
    private static bool TryParsePolicy(string spec, out IRetreatPolicy? policy, out string label)
    {
        if (string.Equals(spec, "never", StringComparison.OrdinalIgnoreCase))
        {
            policy = NeverRetreat.Instance;
            label = "never pull out";
            return true;
        }

        if (spec.StartsWith("at:", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(
                spec["at:".Length..],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double atSecond)
            && atSecond >= 0)
        {
            policy = new RetreatAtSecond(atSecond);
            label = string.Create(CultureInfo.InvariantCulture, $"pull out at second {atSecond:0.##}");
            return true;
        }

        if (spec.StartsWith("losing:", StringComparison.OrdinalIgnoreCase)
            && TryFraction(spec["losing:".Length..], out double losingAt))
        {
            policy = new RetreatWhenLosing(losingAt);
            label = string.Create(
                CultureInfo.InvariantCulture,
                $"pull out when outnumbered and health falls below {losingAt * 100:0.#}%");
            return true;
        }

        if (spec.StartsWith("below:", StringComparison.OrdinalIgnoreCase))
        {
            string number = spec["below:".Length..];
            if (double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double fraction)
                && fraction is >= 0 and <= 1)
            {
                policy = new RetreatBelowHealth(fraction);
                label = string.Create(
                    CultureInfo.InvariantCulture,
                    $"pull out when health falls below {fraction * 100:0.#}%");
                return true;
            }
        }

        policy = null;
        label = string.Empty;
        return false;
    }

    private static bool TryCount(string value, out int count) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out count) && count > 0;

    private static bool TryAmount(string value, out int amount) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out amount) && amount >= 0;

    public static void WriteUsage(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.WriteLine("Domina batch combat simulation — for balance measurement.");
        writer.WriteLine();
        writer.WriteLine("Usage:");
        writer.WriteLine("  Domina.Sim [--scenario <ad>] [--battles <N>] [--seed <S>]");
        writer.WriteLine("             [--policy never|below:<share>|losing:<share>|at:<sec>]");
        writer.WriteLine("             [--out <file.csv>]");
        writer.WriteLine("             [--grievous <0-1>] [--sever <0-1>]");
        writer.WriteLine("             [--armor none|light|medium|heavy] [--speed <0-100>]");
        writer.WriteLine("             [--charge-chance <0-1>] [--charge-chance-min/-max <0-1>]");
        writer.WriteLine("             [--class-charge <multiplier>]");
        writer.WriteLine("             [--player-charge <multiplier>] [--enemy-charge <multiplier>]");
        writer.WriteLine("             [--backstep <sec>] [--backstep-reach <share>]");
        writer.WriteLine("             [--backstep-headroom <0-1>]");
        writer.WriteLine("             [--charge-speed <>=1>] [--charge-damage <>=0>]");
        writer.WriteLine("             [--charge-windup <sec>] [--charge-counter <0-1>]");
        writer.WriteLine("             [--armor-attack-penalty <>=0>]");
        writer.WriteLine("             [--stun-chance <0-1>] [--stun-threshold <0-1>]");
        writer.WriteLine("             [--stun-seconds <sec>] [--stun-head <>=1>]");
        writer.WriteLine("             [--stun-disarm <0-1>]");
        writer.WriteLine("             [--stun-armor-share <0-1>]");
        writer.WriteLine("             [--catch-chance <0-1>] [--catch-bind <sec>]");
        writer.WriteLine("             [--catch-two-handed <0-1>] [--catch-stamina <number>]");
        writer.WriteLine("             [--catch-accuracy <0-1>]");
        writer.WriteLine("             [--mastery <0-1>] [--mastery-accuracy <0-1>]");
        writer.WriteLine("             [--mastery-rate <0-1>] [--mastery-fight <0-1>]");
        writer.WriteLine("             [--funeral-relief <0-1>] [--charms on|off] [--accept-charms on|off]");
        writer.WriteLine("             [--class-catch-floor <0-1>] [--class-poison-share <0-1>]");
        writer.WriteLine("             [--class-range-share <0-1>]");
        writer.WriteLine("             [--poison-damage <number>] [--poison-seconds <sec>]");
        writer.WriteLine("             [--poison-tick <sec>] [--poison-dose <number>]");
        writer.WriteLine("             [--sick-accuracy <0-1>] [--sick-evasion <0-1>] [--sick-slow <0-1>]");
        writer.WriteLine("             [--armor-durability <multiplier>]");
        writer.WriteLine("             [--target-wounded <points>] [--target-exposed <points>]");
        writer.WriteLine("             [--target-crowd <points>] [--target-sticky <points>]");
        writer.WriteLine("             [--block-chance <0-1>] [--block-seconds <sec>]");
        writer.WriteLine("             [--block-reduction <0-1>]");
        writer.WriteLine("             [--disarm-chance <0-1>] [--disarm-catch <0-1>]");
        writer.WriteLine("             [--disarm-armor-share <0-1>] [--drop-distance <units>]");
        writer.WriteLine("             [--pickup-radius <units>]");
        writer.WriteLine("             [--field open|fog|mud|bridge|night|tate] (the engine's fight only)");
        writer.WriteLine("             [--trial all|none|1,2,3,4,5,12a,12b,17,18,19,24,27,28,29] [--shoulder-block <0-1>] (the engine's fight only, but for 24, 27, 28 and 29)");
        writer.WriteLine("             [--bridge-order roster|strongest|weakest|healthiest|armoured|shortestreach] (who stands first on a bridge; before --trial 19, and roster asks for nobody)");
        writer.WriteLine("             [--fog-sight <0-1>] [--bridge-width <units>]");
        writer.WriteLine("             [--mud-speed <0-1>] [--mud-armor <number>] [--mud-charge <0-1>]");
        writer.WriteLine("             [--night-accuracy <0-1>] [--night-first-blow <>=1>]");
        writer.WriteLine("             [--tate-width <units>] [--tate-cover <units>]");
        writer.WriteLine("             [--tate-protection <0-1>]");
        writer.WriteLine();
        writer.WriteLine("Options:");
        writer.WriteLine($"  --scenario  The matchup to run (default: {DefaultScenario})");
        writer.WriteLine($"  --battles   Number of fights (default: {DefaultBattles})");
        writer.WriteLine($"  --seed      The first seed; the rest increment by one (default: {DefaultSeed})");
        writer.WriteLine("  --policy    never | below:<share> | losing:<share> | at:<sec>");
        writer.WriteLine("              (default: never)");
        writer.WriteLine("              below   = pull out when health drops (a crude baseline)");
        writer.WriteLine("              losing  = pull out when outnumbered and health drops (player model)");
        writer.WriteLine("              at      = pull out at the given second, whatever is happening");
        writer.WriteLine("  --out       CSV file to write one line per fight to");
        writer.WriteLine("  --grievous  Heavy-blow threshold (blow/max health ratio)");
        writer.WriteLine("  --sever     Base dismemberment chance on a heavy blow");
        writer.WriteLine("  --armor     Overrides the player side's kit (isolates the armour axis)");
        writer.WriteLine("  --speed     Overrides the player side's Speed stat (isolates the speed axis)");
        writer.WriteLine("  --charge-chance    Fixes the charge probability (flattens the Aggression curve)");
        writer.WriteLine("  --charge-chance-min/-max  The two ends of the Aggression curve");
        writer.WriteLine("  --class-charge     Multiplies the poison class's charge appetite (1 = unchanged)");
        writer.WriteLine("  --player-charge    Multiplies the dojo side's charge appetite (1 = unchanged)");
        writer.WriteLine("  --enemy-charge     The same for the other side — the control for it");
        writer.WriteLine("  --backstep         Seconds a poisoner steps out of reach after dosing his man (0 = off)");
        writer.WriteLine("  --backstep-reach   How far past his reach the step takes him, as a share of it");
        writer.WriteLine("  --backstep-headroom  The share of the dose cap at which a strike is wasted and he waits");
        writer.WriteLine("  --charge-windup    The windup before the run (0 = no windup)");
        writer.WriteLine("  --charge-speed     The speed multiplier during a charge");
        writer.WriteLine("  --charge-damage    Damage share added to the arrival blow at maximum speed");
        writer.WriteLine("  --charge-counter   The charge target's counter-hit probability");
        writer.WriteLine("  --armor-speed-penalty    Walking speed lost at full armour");
        writer.WriteLine("  --armor-attack-penalty   How much the attack cycle stretches at full armour");
        writer.WriteLine("  --stun-chance      Base stun chance on a heavy blow");
        writer.WriteLine("  --stun-disarm      The chance a stunned warrior lets go of his own weapon");
        writer.WriteLine("  --stun-threshold   The blow/max health ratio at which the stun die is rolled");
        writer.WriteLine("  --stun-seconds     How long a stunned warrior is frozen");
        writer.WriteLine("  --stun-head        The stun multiplier for a blow to the head");
        writer.WriteLine("  --stun-armor-share The share of armour's dismemberment resistance counted against stun");
        writer.WriteLine("  --catch-chance     Base chance of catching an incoming strike with a catching implement");
        writer.WriteLine("  --catch-bind       How long the attacker whose weapon is caught stays exposed");
        writer.WriteLine("  --catch-two-handed The multiplier applied to a two-handed weapon's catch chance");
        writer.WriteLine("  --catch-stamina    The stamina cost of a catch");
        writer.WriteLine("  --attack-stamina   The stamina an attack spends");
        writer.WriteLine("  --dodge-stamina    The stamina a dodge spends");
        writer.WriteLine("  --block-stamina    The stamina a block spends");
        writer.WriteLine("  --stamina-regen    Stamina recovered per second of fighting");
        writer.WriteLine("  --catch-accuracy   The share added to catch chance at Accuracy 100");
        writer.WriteLine("  --staff            on|off — the campaign fills every post it can pay for");
        writer.WriteLine("  --branch-wage      The daily wage of a branch post (drill master, physician, smith, steward)");
        writer.WriteLine("  --staff-wage       The daily wage of a situational post");
        writer.WriteLine("  --empty-share      What a building with nobody in it produces (0-1)");
        writer.WriteLine("  --limb-save        The chance the physician's branch keeps a limb the fight took");
        writer.WriteLine("  --mortal-save      The chance the physician turns a mortal wound around");
        writer.WriteLine("  --panic-chance     Per-check chance that a warrior in trouble breaks on his own");
        writer.WriteLine("  --panic-health     The health share below which a warrior starts checking");
        writer.WriteLine("  --will-resist      How much of the panic check Will takes off (0-1)");
        writer.WriteLine("  --morale           Forces the player side's morale (0-100) for the run");
        writer.WriteLine("  --morale-swing     How far morale bends the panic check at the ends");
        writer.WriteLine("  --morale-floor     The stat multiplier at morale 0");
        writer.WriteLine("  --morale-ceiling   The stat multiplier at morale 100");
        writer.WriteLine("  --will-brake       How much of a morale fall Will absorbs at Will 100");
        writer.WriteLine("  --mastery          Forces the player side's mastery of its weapon (0-1)");
        writer.WriteLine("  --mastery-accuracy What full mastery adds to Accuracy (0-1)");
        writer.WriteLine("  --mastery-rate     The share of the gap a drill day closes (campaign)");
        writer.WriteLine("  --will-focus       The share of a drill day's gain willpower carries (campaign)");
        writer.WriteLine("  --mastery-fight    The share a fight closes (campaign)");
        writer.WriteLine("  --funeral-relief   The share of a comrade's death the rite takes off");
        writer.WriteLine("  --charms on|off    The policy buys temple charms and fits them (campaign)");
        writer.WriteLine("  --accept-charms on|off  Whether the accept rule counts the charms a man wears (campaign, default off)");
        writer.WriteLine("  --charm-fit first|weakest|<charm name>  Which charm the policy buys for a man (campaign, default irongate)");
        writer.WriteLine("  --charm-price      A multiplier over what the temple asks for a charm");
        writer.WriteLine("  --offer-pick newest|richest|stores|patient  Which standing job the policy takes (campaign, default newest)");
        writer.WriteLine("  --offer-life <days>  How many days a posted job stands on the board (campaign, default 3)");
        writer.WriteLine("  --stale-fee <share> Fee a standing job loses per day of age (campaign, default 0.25)");
        writer.WriteLine("  --class-fit torite|dokushi|kyudo  Which class the policy trains first (campaign)");
        writer.WriteLine("  --class-price N          Multiplier on a class hall's gold price (campaign)");
        writer.WriteLine("  --thrown-fit none|bow|everyone  Whose throwing slot the policy fills (campaign, default none)");
        writer.WriteLine("  --arm-fit none|class  Whom the policy arms off the rack (campaign, default none)");
        writer.WriteLine("  --weapon-gold      The rack's price per point of damage a weapon deals in a second");
        writer.WriteLine("  --thrown-gold      The stall's price per point of a full quiver's damage");
        writer.WriteLine("  --thrown-poison    What a full dose adds to a thrown implement's price, as a share");
        writer.WriteLine("  --enemy-profiles on|off  Whether each enemy kind reads the field its own way (default on)");
        writer.WriteLine("  --ground slide|kinematic  How the bodies collide: stop and slide, or the push-out every figure before 2026-10-02 was read on (default slide)");
        writer.WriteLine("  --province on|off  Whether the settlement map runs at all (campaign)");
        writer.WriteLine("  --meet-raids on|off Whether the policy goes out to meet a raid");
        writer.WriteLine("  --retire off|all|maimed  Who the policy takes off the field into a post");
        writer.WriteLine("  --master-worth     What a retired man is worth in a post he was trained for");
        writer.WriteLine("  --smith-upgrades on|off  The policy fits full plate and reforges blades");
        writer.WriteLine("  --standing on|off  Whether the three parties' tiers are worth anything");
        writer.WriteLine("  --ai-crowd on|off  The artificial crowd judges every fight (campaign, needs --offers on, default off)");
        writer.WriteLine("  --train-classes on|off  The policy trains its own men into a class");
        writer.WriteLine("  --classed-chance   How often the stall puts out a ready-classed candidate");
        writer.WriteLine("  --classed-price    What the stall charges for one, as a multiple");
        writer.WriteLine("  --seppuku-threshold  The honour a warrior is tried below");
        writer.WriteLine("  --retreat-honor    What pulling out of a fight costs the man");
        writer.WriteLine("  --honor-decay      How far honour drifts back to neutral each day");
        writer.WriteLine("  --forged-damage    What the dojo's own forge adds to a weapon");
        writer.WriteLine("  --retire-victories Fights behind a man before he may retire");
        writer.WriteLine("  --raid-size        The men he brings before his holdings are counted");
        writer.WriteLine("  --raid-most        The most men he ever brings");
        writer.WriteLine("  --province-warning How many moves a settlement takes before it falls");
        writer.WriteLine("  --province-pushback The days an answered move is put back");
        writer.WriteLine("  --province-contracts Contracts that win a free village (his costs one more)");
        writer.WriteLine("  --deniability      How far the rival can go before the raid opens");
        writer.WriteLine("  --settlement-reward What one held settlement adds to the day's pay");
        writer.WriteLine("  --build-days       Multiplier on every building's construction time (0 = instant)");
        writer.WriteLine("  --school-price     Multiplier on every building's gold price");
        writer.WriteLine("  --class-catch-floor  What a catching warrior's die is worth with the wrong implement");
        writer.WriteLine("  --class-poison-share The share of a dose a warrior of no poison class carries");
        writer.WriteLine("  --class-range-share  The share of the throw hit chance outside the range class");
        writer.WriteLine("  --implement-damage What a jitte or a sai deals in a blow (Open Decision #19)");
        writer.WriteLine("  --implement-cycle  The seconds between their blows (the sai keeps its extra 0.05)");
        writer.WriteLine("  --blade-damage     What the poisoned tanto's steel deals");
        writer.WriteLine("  --dose             The strength of the dose on that blade");
        writer.WriteLine("  --poison-damage    Damage poison deals in one tick (at dose 1)");
        writer.WriteLine("  --poison-seconds   The lifetime of one dose");
        writer.WriteLine("  --poison-tick      The interval at which poison deals damage");
        writer.WriteLine("  --poison-dose      The maximum dose that can accumulate on one warrior");
        writer.WriteLine("  --sick-accuracy    The Accuracy a full dose takes from the poisoned");
        writer.WriteLine("  --sick-evasion     The Evasion a full dose takes from the poisoned");
        writer.WriteLine("  --sick-slow        The attack cycle a full dose stretches, and the walk it shortens");
        writer.WriteLine("  --armor-durability The multiplier for armour durability pools (0 = no wear)");
        writer.WriteLine("  --disarm-chance    Base chance of the weapon falling on a strike landing on armour");
        writer.WriteLine("  --disarm-catch     The chance a caught weapon leaves the palm");
        writer.WriteLine("  --disarm-armor-share The hardness share of the struck piece's dismemberment resistance");
        writer.WriteLine("  --drop-distance    How far a dropped weapon is flung from the warrior");
        writer.WriteLine("  --pickup-radius    The distance at which a weapon on the ground can be picked up");
        writer.WriteLine("  --roster-cap       Beds the dojo starts with, before the quarters branch");
        writer.WriteLine("  --difficulty       apprentice | master | legend (master is the measured tier)");
        writer.WriteLine("  --season-days      The season's length in days");
        writer.WriteLine("  --missed-week-honor  What a week with no fight filed costs every living warrior");
        writer.WriteLine("  --week-fit-days    Days with somebody fit before a quiet week counts as hiding");
        writer.WriteLine("  --grace-weeks      Consecutive hidden weeks that cost nothing");
        writer.WriteLine("  --night-wound-day  Health a warrior loses per infirmary day he carries into a bout");
        writer.WriteLine("  --night-power      A multiplier over all five bouts' powers");
        writer.WriteLine("  --night-wound-floor  The least health an accumulated wound can leave him");
        writer.WriteLine("  --night-max-wound  The infirmary days past which he cannot answer the bell");
        writer.WriteLine("  --final-powers     The five bouts' powers, comma separated");
        writer.WriteLine("  --final-enemies    How many men each bout puts on the field, comma separated");
        writer.WriteLine("  --final-rest       Days before the last night the dojo stops taking the field");
        writer.WriteLine("  --hide             on|off — the dojo never files a fight (the exploit as a policy)");
        writer.WriteLine();
        writer.WriteLine("Scenarios:");
        foreach (Scenario s in Scenarios.All)
        {
            writer.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {s.Name,-10} {s.Description}"));
        }
    }
}

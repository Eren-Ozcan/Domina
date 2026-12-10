using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's strikes in the engine's fight, on both ends of the blade: the hit die of his melee strike, the
/// damage it carries, the stamina it costs; and, as the man struck, where the blow lands, what his Defence
/// and the struck piece leave of it, the stun and grievous-blow dice, the limb it takes; with the counts
/// of both sides.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 7 (docs/engine-bed/2026-12-phase-c-7-striking/): the strike of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/> (<c>AttacksMade</c>, <c>HitsLanded</c>, <c>TimesHit</c>,
/// <c>DamageDealt</c>, <c>DamageTaken</c>, <c>TimesStunned</c>, <c>StunsInflicted</c>, <c>LostLimb</c>) and in
/// the resolver's strike and blow, moved onto the men it passes between; the limbs lost in the fight, which the
/// resolver kept in one table for all men, are now each man's own. What stays the fight's: whether the strike
/// comes from behind (the flank, a question of where the two men stand — the read slice 5 left with the fight)
/// and whether the target is in reach, the charge's momentum (slice 8), his health and stamina (the fight's
/// state; the cost is priced here and taken there), the events and the order the dice are rolled in.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §4, §5 and §7): the hit die is the base chance
/// plus Accuracy (as the dose leaves it), scaled by the stamina factor, with the bonuses for a defender who
/// cannot defend and for a strike from behind, clamped to 0.05-0.98. The damage is the weapon's, raised by
/// Strength, scaled by the stamina factor, the flank's multiplier and the charge's. The blow lands on a region
/// drawn by weight; Defence takes its share off, the struck piece its flat reduction, never under the minimum.
/// A heavy blow rolls the grievous die on the struck piece's resistance and, if it holds, takes a limb; a blow
/// that leaves him standing rolls the stun die.
/// </para>
/// </remarks>
internal sealed class Striking(Warrior warrior, CombatTuning tuning, FieldRules field)
{
    /// <summary>The limbs he lost in this fight.</summary>
    private BodyPartSet _lostParts;

    /// <summary>How many strikes and throws he made — the ones that came down, landed or not.</summary>
    public int AttacksMade { get; private set; }

    /// <summary>How many of his blows landed (melee and thrown).</summary>
    public int HitsLanded { get; private set; }

    /// <summary>How many blows landed on him.</summary>
    public int TimesHit { get; private set; }

    /// <summary>The damage he dealt: his blows, and the poison he put in other men's blood.</summary>
    public double DamageDealt { get; private set; }

    /// <summary>The damage he took: blows, poison and a stumble on the way out.</summary>
    public double DamageTaken { get; private set; }

    /// <summary>How many times a blow froze him.</summary>
    public int TimesStunned { get; private set; }

    /// <summary>How many times his blow froze another man.</summary>
    public int StunsInflicted { get; private set; }

    /// <summary>Did he lose a limb in this fight?</summary>
    public bool LostLimb { get; private set; }

    /// <summary>The limbs he lost in this fight.</summary>
    public BodyPartSet LostParts => _lostParts;

    /// <summary>The stamina a strike costs him as it comes down.</summary>
    public double StaminaCost => tuning.AttackStaminaCost;

    /// <summary>How long a stun holds him.</summary>
    public double StunSeconds => tuning.StunSeconds;

    /// <summary>A strike or a throw comes down: counted.</summary>
    public void Attack() => AttacksMade++;

    /// <summary>What a low stamina leaves of his strike: the hit die and the damage are both scaled by it.</summary>
    /// <param name="stamina">The stamina he has left.</param>
    /// <param name="maxStamina">His full stamina.</param>
    public double StaminaFactor(double stamina, double maxStamina)
    {
        double fraction = stamina / maxStamina;
        return fraction < tuning.LowStaminaThreshold ? tuning.LowStaminaPenalty : 1.0;
    }

    /// <summary>Rolls whether his melee strike lands.</summary>
    /// <param name="accuracy">His Accuracy as the dose leaves it (0-100).</param>
    /// <param name="staminaFactor">His <see cref="StaminaFactor"/>.</param>
    /// <param name="defenderCanDefend">The man struck is not pulling out.</param>
    /// <param name="flanking">The strike comes from behind the man struck — the fight's read.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Lands(
        double accuracy,
        double staminaFactor,
        bool defenderCanDefend,
        bool flanking,
        IRandomSource random,
        double hitShare = 1)
    {
        double hitChance = (tuning.BaseHitChance + (accuracy * tuning.AccuracyHitBonus)) * staminaFactor;

        if (!defenderCanDefend)
        {
            hitChance += tuning.RetreatingHitBonus;
        }

        if (flanking)
        {
            hitChance += tuning.FlankHitBonus;
        }

        return random.Chance(Math.Max(0.05, Math.Clamp(hitChance, 0.05, 0.98) * hitShare));
    }

    /// <summary>The damage his melee strike carries before the stance, Defence and armour.</summary>
    /// <param name="weapon">The weapon in his hand.</param>
    /// <param name="strength">His Strength.</param>
    /// <param name="staminaFactor">His <see cref="StaminaFactor"/>.</param>
    /// <param name="flanking">The strike comes from behind — the fight's read.</param>
    /// <param name="chargeMultiplier">What the charge's momentum adds — the striker's (<see cref="Charging.SpendMomentum"/>, slice 8).</param>
    public double Damage(
        Weapon weapon,
        double strength,
        double staminaFactor,
        bool flanking,
        double chargeMultiplier) =>
        weapon.Damage
        * (1 + (strength / 100.0 * tuning.StrengthDamageBonusAtMax))
        * staminaFactor
        * (flanking ? tuning.FlankDamageMultiplier : 1.0)
        * chargeMultiplier;

    /// <summary>
    /// What a melee blow landing on him now is multiplied by for being unseen: at night the first blow to land on
    /// a man finds him unready (docs/GDD.md §4). Once anything has hit him he knows he is in a fight.
    /// </summary>
    public double Surprise => TimesHit == 0 ? field.FirstBlow : 1;

    /// <summary>Where a blow lands on him — a weighted die, a single draw.</summary>
    /// <param name="random">The fight's one seeded source.</param>
    public HitLocation Location(IRandomSource random)
    {
        double torso = tuning.TorsoHitWeight;
        double rightLeg = torso + tuning.LegHitWeight;
        double leftLeg = rightLeg + tuning.LegHitWeight;
        double swordArm = leftLeg + tuning.ArmHitWeight;
        double offArm = swordArm + tuning.ArmHitWeight;
        double total = offArm + tuning.HeadHitWeight;

        double roll = random.NextDouble() * total;
        if (roll < torso)
        {
            return HitLocation.Torso;
        }

        if (roll < rightLeg)
        {
            return HitLocation.RightLeg;
        }

        if (roll < leftLeg)
        {
            return HitLocation.LeftLeg;
        }

        if (roll < swordArm)
        {
            return HitLocation.SwordArm;
        }

        return roll < offArm ? HitLocation.OffArm : HitLocation.Head;
    }

    /// <summary>What his Defence leaves of a blow, before the struck piece.</summary>
    /// <param name="raw">The blow's damage.</param>
    /// <param name="defense">His Defence.</param>
    public double AfterDefense(double raw, double defense) =>
        raw * (1 - (defense / 100.0 * tuning.MaxDefenseReduction));

    /// <summary>What the struck piece leaves of it: its flat reduction, never under the minimum.</summary>
    /// <param name="afterDefense">The blow as his Defence leaves it.</param>
    /// <param name="struckPiece">The piece the blow landed on.</param>
    public double Through(double afterDefense, ArmorPiece struckPiece) =>
        Math.Max(tuning.MinimumDamage, afterDefense - struckPiece.DamageReduction);

    /// <summary>His blow landed on <paramref name="defender"/>: counted on both men.</summary>
    /// <param name="defender">The struck man's strikes.</param>
    /// <param name="damage">The damage that went through.</param>
    public void Land(Striking defender, double damage)
    {
        defender.TimesHit++;
        defender.DamageTaken += damage;
        HitsLanded++;
        DamageDealt += damage;
    }

    /// <summary>Damage he took outside a blow — the poison's tick, a stumble on the way out.</summary>
    /// <param name="damage">The damage.</param>
    public void Take(double damage) => DamageTaken += damage;

    /// <summary>Damage he dealt outside a blow — the poison he put in another man's blood.</summary>
    /// <param name="damage">The damage.</param>
    public void Deal(double damage) => DamageDealt += damage;

    /// <summary>
    /// Rolls the grievous die for a blow that landed on him: only a heavy blow rolls it, on the struck piece's
    /// resistance (the piece the blow landed on, not the limb that comes off).
    /// </summary>
    /// <param name="damage">The damage that went through.</param>
    /// <param name="maxHealth">His full health.</param>
    /// <param name="struckPiece">The piece the blow landed on.</param>
    /// <param name="dismembermentFactor">The blow's dismemberment factor.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Grievous(
        double damage,
        double maxHealth,
        ArmorPiece struckPiece,
        double dismembermentFactor,
        IRandomSource random)
    {
        double severity = damage / maxHealth;
        if (severity < tuning.GrievousSeverityThreshold)
        {
            return false;
        }

        double chance = tuning.BaseDismembermentChance
                        * dismembermentFactor
                        * (1 - struckPiece.DismembermentResistance);

        return random.Chance(chance);
    }

    /// <summary>
    /// The limb a grievous blow takes from him; <c>null</c> if he has none left to lose. The struck limb if it
    /// is still his, otherwise a choice among the rest by the region weights — the torso excluded, so a torso
    /// blow still costs a limb (docs/GDD.md §7: the key saves a life but is not free).
    /// </summary>
    /// <param name="location">Where the blow landed.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public BodyPart? SeverablePart(HitLocation location, IRandomSource random)
    {
        BodyPart? direct = location switch
        {
            HitLocation.SwordArm => BodyPart.SwordArm,
            HitLocation.OffArm => BodyPart.OffArm,
            HitLocation.RightLeg => BodyPart.RightLeg,
            HitLocation.LeftLeg => BodyPart.LeftLeg,
            HitLocation.Head => BodyPart.Eye,
            _ => null,
        };

        if (direct is BodyPart hit && !AlreadyLost(hit))
        {
            return hit;
        }

        Span<double> weights =
        [
            Weight(BodyPart.SwordArm, tuning.ArmHitWeight),
            Weight(BodyPart.OffArm, tuning.ArmHitWeight),
            Weight(BodyPart.RightLeg, tuning.LegHitWeight),
            Weight(BodyPart.LeftLeg, tuning.LegHitWeight),
            Weight(BodyPart.Eye, tuning.HeadHitWeight),
        ];

        double total = 0;
        foreach (double w in weights)
        {
            total += w;
        }

        if (total <= 0)
        {
            return null;
        }

        double roll = random.NextDouble() * total;
        double running = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            running += weights[i];
            if (roll < running)
            {
                return (BodyPart)i;
            }
        }

        return BodyPart.Eye;

        double Weight(BodyPart part, double weight) => AlreadyLost(part) ? 0 : weight;
    }

    /// <summary>He loses the limb.</summary>
    /// <param name="part">The limb.</param>
    public void Sever(BodyPart part)
    {
        LostLimb = true;
        _lostParts |= part.AsFlag();
    }

    /// <summary>
    /// Rolls the stun die for a blow that landed on him. A man pulling out or already stunned rolls nothing
    /// (no new die on top of the escape promise, no stun stacking); a light blow rolls nothing.
    /// </summary>
    /// <param name="state">His state.</param>
    /// <param name="retreatRequested">He has been ordered to pull out.</param>
    /// <param name="damage">The damage that went through.</param>
    /// <param name="maxHealth">His full health.</param>
    /// <param name="location">Where the blow landed.</param>
    /// <param name="struckPiece">The piece the blow landed on.</param>
    /// <param name="stunFactor">The blow's stun factor.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Stuns(
        CombatState state,
        bool retreatRequested,
        double damage,
        double maxHealth,
        HitLocation location,
        ArmorPiece struckPiece,
        double stunFactor,
        IRandomSource random)
    {
        if (state is CombatState.Retreating or CombatState.Stunned || retreatRequested)
        {
            return false;
        }

        if (damage / maxHealth < tuning.StunSeverityThreshold)
        {
            return false;
        }

        double resistance = struckPiece.DismembermentResistance * tuning.ArmorStunResistanceShare;
        double chance = tuning.BaseStunChance
                        * stunFactor
                        * (location == HitLocation.Head ? tuning.StunHeadMultiplier : 1.0)
                        * (1 - resistance);

        return random.Chance(Math.Clamp(chance, 0, 1));
    }

    /// <summary>A blow froze him: counted on him and on the man who struck it.</summary>
    /// <param name="attacker">The striker's strikes.</param>
    public void Stun(Striking attacker)
    {
        TimesStunned++;
        attacker.StunsInflicted++;
    }

    private bool AlreadyLost(BodyPart part) => warrior.HasDisability(part) || _lostParts.Has(part);
}

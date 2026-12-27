namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="SchoolModel"/> and the school screen say; the sentences that follow a rule are put together by
/// <see cref="SchoolLines"/>.
/// </summary>
internal static class SchoolText
{
    public static readonly Phrase DrillMaster = Phrase.Todo("Drill master");
    public static readonly Phrase KataMaster = Phrase.Todo("Kata master");
    public static readonly Phrase WeaponMaster = Phrase.Todo("Weapon master");
    public static readonly Phrase Physician = Phrase.Todo("Physician");
    public static readonly Phrase Smith = Phrase.Todo("Smith");
    public static readonly Phrase Steward = Phrase.Todo("Steward");
    public static readonly Phrase Broker = Phrase.Todo("Broker");
    public static readonly Phrase Bard = Phrase.Todo("Bard");
    public static readonly Phrase Monk = Phrase.Todo("Monk");
    public static readonly Phrase Cook = Phrase.Todo("Cook");
    public static readonly Phrase Diviner = Phrase.Todo("Diviner");

    // The head of the sheet.
    public static readonly Phrase Title = Phrase.Todo("the post");
    public static readonly Phrase Purpose = Phrase.Todo(
        "A day given to the post is a day not earning. It is also how a man stops dying — and what the dojo builds for him to train against.");

    // The figures over the tree, each after its caption.
    public static readonly Phrase Purse = Phrase.Todo("purse");
    public static readonly Phrase Facilities = Phrase.Todo("facilities");
    public static readonly Phrase GoingUp = Phrase.Todo("going up");
    public static readonly Phrase Posts = Phrase.Todo("posts");
    public static readonly Phrase AffordableToday = Phrase.Todo("affordable today");
    public static readonly Phrase NextCost = Phrase.Todo("next cost");
    public static readonly Phrase OwnedOf = Phrase.Todo("{owned} of {total}");
    public static readonly Phrase StaffedAt = Phrase.Todo("{n} at {wage} gold/day");
    public static readonly Phrase TreeComplete = Phrase.Todo("the tree is complete");

    // The branches.
    public static readonly Phrase TrainingBranch = Phrase.Todo("Training ground");
    public static readonly Phrase InfirmaryBranch = Phrase.Todo("Infirmary");
    public static readonly Phrase StewardBranch = Phrase.Todo("Steward");
    public static readonly Phrase EquipmentBranch = Phrase.Todo("Forge");
    public static readonly Phrase SupportBranch = Phrase.Todo("Support");
    public static readonly Phrase ClassBranch = Phrase.Todo("Class halls");
    public static readonly Phrase QuartersBranch = Phrase.Todo("Quarters");

    // The end of a building's tile.
    public static readonly Phrase TileBought = Phrase.Todo("bought");
    public static readonly Phrase TileBuilding = Phrase.Todo("up in {n:day|days}");
    public static readonly Phrase TileLocked = Phrase.Todo("locked");

    // The payroll. Dismissing hired staff is not the roster's "Let him go", which ends a man's term.
    public static readonly Phrase Payroll = Phrase.Todo("the payroll");
    public static readonly Phrase PostOfMaster = Phrase.Todo("a master of the house, no wage");
    public static readonly Phrase PostFilled = Phrase.Todo("{wage} gold/day  ·  in post");
    public static readonly Phrase PostEmpty = Phrase.Todo("{wage} gold/day  ·  empty");
    public static readonly Phrase Dismiss = Phrase.Todo("Let him go");
    public static readonly Phrase Hire = Phrase.Todo("Hire ({wage} a day)");

    // What a post waits for, one for each building that carries one.
    public static readonly Phrase WaitsForTrainingGround = Phrase.Todo("waits for the training ground");
    public static readonly Phrase WaitsForKataHall = Phrase.Todo("waits for the kata hall");
    public static readonly Phrase WaitsForArmoury = Phrase.Todo("waits for the armoury");
    public static readonly Phrase WaitsForInfirmary = Phrase.Todo("waits for the infirmary");
    public static readonly Phrase WaitsForForge = Phrase.Todo("waits for the forge");
    public static readonly Phrase WaitsForSteward = Phrase.Todo("waits for the steward");
    public static readonly Phrase WaitsForBroker = Phrase.Todo("waits for the broker");
    public static readonly Phrase WaitsForBardHall = Phrase.Todo("waits for the bard's hall");
    public static readonly Phrase WaitsForShrine = Phrase.Todo("waits for the shrine");
    public static readonly Phrase WaitsForKitchen = Phrase.Todo("waits for the kitchen");
    public static readonly Phrase WaitsForDivinerHut = Phrase.Todo("waits for the diviner's hut");

    // The chosen building.
    public static readonly Phrase Terms = Phrase.Todo("{cost} gold  ·  {branch} branch, tier {tier}");
    public static readonly Phrase StandsBought = Phrase.Todo("This facility is bought; its bonus works every day.");
    public static readonly Phrase StandsTooExpensive = Phrase.Todo("Its turn has come; the purse is short.");
    public static readonly Phrase StandsAffordable =
        Phrase.Todo("Affordable today. A facility is paid up front and cannot be sold back.");
    public static readonly Phrase AlreadyBought = Phrase.Todo("It is already bought.");
    public static readonly Phrase GoingUpFor = Phrase.Todo("It is going up: {n:more day|more days}.");
    public static readonly Phrase MustComeFirst = Phrase.Todo("{building} must be bought first.");
    public static readonly Phrase TierMustComeFirst = Phrase.Todo("The previous tier must be bought first.");
    public static readonly Phrase NotNow = Phrase.Todo("This facility cannot be bought now.");

    // What each building does.
    public static readonly Phrase TrainingGroundDoes = Phrase.Todo("A training day gains more.");
    public static readonly Phrase KataHallDoes = Phrase.Todo("The stat ceiling a warrior can approach rises.");
    public static readonly Phrase InnerDojoDoes = Phrase.Todo("Training speeds up again.");
    public static readonly Phrase InfirmaryDoes = Phrase.Todo("Natural healing takes off one more day.");
    public static readonly Phrase HerbalistDoes = Phrase.Todo("Medicine takes off one more day.");
    public static readonly Phrase BoneSetterDoes =
        Phrase.Todo("More damage counts as a scratch — fewer infirmary days.");
    public static readonly Phrase StewardDoes = Phrase.Todo("Daily food, water and medicine get cheaper.");
    public static readonly Phrase PatronDoes = Phrase.Todo("Victory pays more.");
    public static readonly Phrase BrokerDoes = Phrase.Todo("Hiring warriors and repairing armour get cheaper.");
    public static readonly Phrase ForgeDoes = Phrase.Todo("Repairs cost less, and the smith's post opens.");
    public static readonly Phrase PlateWorksDoes =
        Phrase.Todo("Full ō-yoroi can be fitted — the smith has to be in post.");
    public static readonly Phrase SwordForgeDoes =
        Phrase.Todo("A weapon can be reforged into a better one of its own kind.");
    public static readonly Phrase KitchenDoes = Phrase.Todo("The day's food need falls.");
    public static readonly Phrase ArmouryDoes =
        Phrase.Todo("The weapon master's post opens; mastery of a weapon is taught there.");
    public static readonly Phrase ShrineDoes = Phrase.Todo("Temple charms can be bought and worn.");
    public static readonly Phrase BardHallDoes = Phrase.Todo("The roster's spirits rise every day.");
    public static readonly Phrase DivinerHutDoes = Phrase.Todo("The day's offer can be read before going in.");
    public static readonly Phrase ToriteHallDoes = Phrase.Todo("The catching class can be trained.");
    public static readonly Phrase PoisonGardenDoes = Phrase.Todo("The poison class can be trained.");
    public static readonly Phrase ArcheryRangeDoes = Phrase.Todo("The range class can be trained.");
    public static readonly Phrase QuartersDo = Phrase.Todo("The dojo can house more men.");
}

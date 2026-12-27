namespace Domina.Presentation.Text;

/// <summary>What the roster screen says; the sentences that follow a rule are put together by <see cref="RosterLines"/>.</summary>
internal static class RosterText
{
    // The head of the sheet.
    public static readonly Phrase Title = Phrase.Todo("the men");
    public static readonly Phrase Purpose = Phrase.Todo(
        "Everyone who sleeps in the hut: what he has become, what he is carrying it with, and what the season has taken out of him.");
    public static readonly Phrase Summary = Phrase.Todo(
        "Day {day}  ·  Roster {living}/{beds}  ·  Ready {fit}  ·  Infirmary {hurt}  ·  Dead {dead}  ·  Party of at most {party}  ·  Spirits {band} ({morale:0})");
    public static readonly Phrase SummaryWithFreed = Phrase.Todo(
        "Day {day}  ·  Roster {living}/{beds}  ·  Ready {fit}  ·  Infirmary {hurt}  ·  Dead {dead}  ·  Walked out {freed}  ·  Party of at most {party}  ·  Spirits {band} ({morale:0})");
    public static readonly Phrase TheDead = Phrase.Todo("The dead");
    public static readonly Phrase Place = Phrase.Todo("{place} of {count}");
    public static readonly Phrase NobodyBefore = Phrase.Todo("Nobody stands before him on the list.");
    public static readonly Phrase NobodyAfter = Phrase.Todo("Nobody stands after him on the list.");

    // The man's page.
    public static readonly Phrase TheMan = Phrase.Todo("the man");
    public static readonly Phrase Carries = Phrase.Todo("what he carries");
    public static readonly Phrase Asked = Phrase.Todo("what is asked of him");
    public static readonly Phrase Rack = Phrase.Todo("the rack");
    public static readonly Phrase Charms = Phrase.Todo("charms");
    public static readonly Phrase EmptyRoster = Phrase.Todo("The roster is empty.");
    public static readonly Phrase StatusWithDays = Phrase.Todo("{status}, {n:day|days}");
    public static readonly Phrase TrainingDays = Phrase.Todo("Training days {n}");
    public static readonly Phrase DiedRecord = Phrase.Todo("This warrior died — the record stays on the roster.");
    public static readonly Phrase Honour = Phrase.Todo("honour");
    public static readonly Phrase Spirits = Phrase.Todo("spirits");
    public static readonly Phrase SpiritsFigure = Phrase.Todo("{band} ({morale:0})");
    public static readonly Phrase FallenCaption = Phrase.Todo("fallen");

    // How he is, as one word of the spirits scale.
    public static readonly Phrase Broken = Phrase.Todo("broken");
    public static readonly Phrase Low = Phrase.Todo("low");
    public static readonly Phrase Steady = Phrase.Todo("steady");
    public static readonly Phrase Good = Phrase.Todo("good");
    public static readonly Phrase High = Phrase.Todo("high");

    // His numbers; the charms bless the same ones, and the will besides.
    public static readonly Phrase Health = Phrase.Todo("health");
    public static readonly Phrase Stamina = Phrase.Todo("stamina");
    public static readonly Phrase Aggression = Phrase.Todo("aggression");
    public static readonly Phrase Strength = Phrase.Todo("strength");
    public static readonly Phrase Accuracy = Phrase.Todo("accuracy");
    public static readonly Phrase Speed = Phrase.Todo("speed");
    public static readonly Phrase Defence = Phrase.Todo("defence");
    public static readonly Phrase Evasion = Phrase.Todo("evasion");
    public static readonly Phrase Will = Phrase.Todo("will");

    // What he has on him.
    public static readonly Phrase Weapon = Phrase.Todo("weapon");
    public static readonly Phrase Armour = Phrase.Todo("armour");
    public static readonly Phrase Mastery = Phrase.Todo("mastery {share:0}%");
    public static readonly Phrase NoMastery = Phrase.Todo("no mastery yet");
    public static readonly Phrase Wear = Phrase.Todo("wear {wear:0.0}");
    public static readonly Phrase Limbs = Phrase.Todo("limbs");
    public static readonly Phrase Path = Phrase.Todo("path");
    public static readonly Phrase NoneLost = Phrase.Todo("none lost");
    public static readonly Phrase SwordArm = Phrase.Todo("sword arm");
    public static readonly Phrase OffArm = Phrase.Todo("off arm");
    public static readonly Phrase RightLeg = Phrase.Todo("right leg");
    public static readonly Phrase LeftLeg = Phrase.Todo("left leg");
    public static readonly Phrase Eye = Phrase.Todo("eye");
    public static readonly Phrase AndAlso = Phrase.Todo("{first}, {last}");

    // Statuses, drills and paths.
    public static readonly Phrase Training = Phrase.Todo("training");
    public static readonly Phrase Infirmary = Phrase.Todo("infirmary");
    public static readonly Phrase Dead = Phrase.Todo("dead");
    public static readonly Phrase WalkedOutFree = Phrase.Todo("walked out free");
    public static readonly Phrase Master = Phrase.Todo("master of the house");
    public static readonly Phrase Ready = Phrase.Todo("ready");
    public static readonly Phrase StrikingDrill = Phrase.Todo("Striking drill");
    public static readonly Phrase GuardDrill = Phrase.Todo("Guard drill");
    public static readonly Phrase FootworkDrill = Phrase.Todo("Footwork drill");
    public static readonly Phrase Conditioning = Phrase.Todo("Conditioning");
    public static readonly Phrase Blade = Phrase.Todo("Blade");
    public static readonly Phrase Stone = Phrase.Todo("Stone");
    public static readonly Phrase Shadow = Phrase.Todo("Shadow");
    public static readonly Phrase NoPath = Phrase.Todo("not chosen");

    // The line on a man's card in the list.
    public static readonly Phrase CardInfirmary = Phrase.Todo("Infirmary — {n}d  ·  spirits {morale:0}");
    public static readonly Phrase CardDead = Phrase.Todo("Dead");
    public static readonly Phrase CardFreed = Phrase.Todo("Walked out free");
    public static readonly Phrase CardMaster = Phrase.Todo("Master of the house  ·  {n} won");
    public static readonly Phrase CardTraining = Phrase.Todo("{drill}  ·  spirits {morale:0}");
    public static readonly Phrase CardTrainingDrilled =
        Phrase.Todo("{drill} · drilled {days}/{of}  ·  spirits {morale:0}");
    public static readonly Phrase CardReady = Phrase.Todo("Ready  ·  spirits {morale:0}");
    public static readonly Phrase CardReadyDrilled = Phrase.Todo("Ready · drilled {days}/{of}  ·  spirits {morale:0}");

    // The name.
    public static readonly Phrase NewName = Phrase.Todo("New name");
    public static readonly Phrase Rename = Phrase.Todo("Rename");
    public static readonly Phrase NobodyToName = Phrase.Todo("There is nobody to name.");
    public static readonly Phrase DeadKeepNames = Phrase.Todo("The dead keep the name they had.");
    public static readonly Phrase NameTaken = Phrase.Todo("A living warrior has this name.");
    public static readonly Phrase NameUnchanged = Phrase.Todo("The name is already this.");
    public static readonly Phrase NameFirst = Phrase.Todo("Write the new name first.");

    // Drill and feast.
    public static readonly Phrase NobodyToDrill = Phrase.Todo("There is nobody to drill.");
    public static readonly Phrase NoDrill = Phrase.Todo("no drill — choose one");
    public static readonly Phrase CannotDrill = Phrase.Todo("Only a man who can stand on the ground is given a drill.");
    public static readonly Phrase HoldAFeast = Phrase.Todo("Hold a feast");
    public static readonly Phrase HoldAFeastFor = Phrase.Todo("Hold a feast ({sake} sake)");
    public static readonly Phrase FeastTooRecent = Phrase.Todo("The last feast was too recent — {n:day|days}.");
    public static readonly Phrase SakeInStore = Phrase.Todo("Sake in store: {sake}");
    public static readonly Phrase SakeShort = Phrase.Todo("Sake in store: {sake}; a feast wants {wanted}.");

    // The path.
    public static readonly Phrase PathChosen = Phrase.Todo("Path chosen: {path} — it cannot be undone.");
    public static readonly Phrase PathAhead = Phrase.Todo(
        "Drilled {n:day|days} of {of} — the path opens on the last of them. A fight he learned something from counts as one.");
    public static readonly Phrase PathFor = Phrase.Todo("{path} for {name}");
    public static readonly Phrase OnePath =
        Phrase.Todo("A man walks one path for the rest of his life. The other two are closed to him.");
    public static readonly Phrase SetHimOnIt = Phrase.Todo("Set him on it");
    public static readonly Phrase LeaveItOpen = Phrase.Todo("Leave it open");

    // The end of his term.
    public static readonly Phrase EndHisTerm = Phrase.Todo("End his term");
    public static readonly Phrase HurtStaysIn = Phrase.Todo("A man in the infirmary is not sent out of the gate.");
    public static readonly Phrase TermOver = Phrase.Todo("His term is over. He walked out of the gate.");
    public static readonly Phrase EndingTermOf = Phrase.Todo("Ending the term of {name}");
    public static readonly Phrase EndingTermUnnamed = Phrase.Todo("Ending the term of this man");
    public static readonly Phrase Leaving = Phrase.Todo(
        "He walks out of the gate alive, with what he wears and carries, and does not come back. He is counted at the end of the season.");
    public static readonly Phrase LetHimGo = Phrase.Todo("Let him go");
    public static readonly Phrase KeepHim = Phrase.Todo("Keep him");

    // Retirement and the posts.
    public static readonly Phrase RetireHim = Phrase.Todo("Retire him");
    public static readonly Phrase Retiring = Phrase.Todo("Retiring {name}");
    public static readonly Phrase RetiringUnnamed = Phrase.Todo("Retiring this man");
    public static readonly Phrase RetiringCosts = Phrase.Todo(
        "He never takes the field again. He draws no wage and eats nothing, and the posts he was trained for are his.");
    public static readonly Phrase TakeHimOff = Phrase.Todo("Take him off the field");
    public static readonly Phrase KeepHisSword = Phrase.Todo("Keep his sword");
    public static readonly Phrase HoldsPost = Phrase.Todo("A master of the house — {role}, for no wage.");
    public static readonly Phrase MayHoldPost = Phrase.Todo("A master: he eats nothing and can hold a post.");
    public static readonly Phrase FightsBehind = Phrase.Todo("{n:win|wins} behind him.");
    public static readonly Phrase NotACareer = Phrase.Todo("{n:win|wins} behind him — not a career yet.");

    // Leaving a post, one for each building that carries one.
    public static readonly Phrase LeaveTrainingGround = Phrase.Todo("Leave the training ground");
    public static readonly Phrase LeaveKataHall = Phrase.Todo("Leave the kata hall");
    public static readonly Phrase LeaveArmoury = Phrase.Todo("Leave the armoury");
    public static readonly Phrase LeaveInfirmary = Phrase.Todo("Leave the infirmary");
    public static readonly Phrase LeaveForge = Phrase.Todo("Leave the forge");
    public static readonly Phrase LeaveSteward = Phrase.Todo("Leave the steward");
    public static readonly Phrase LeaveBroker = Phrase.Todo("Leave the broker");
    public static readonly Phrase LeaveBardHall = Phrase.Todo("Leave the bard's hall");
    public static readonly Phrase LeaveShrine = Phrase.Todo("Leave the shrine");
    public static readonly Phrase LeaveKitchen = Phrase.Todo("Leave the kitchen");
    public static readonly Phrase LeaveDivinerHut = Phrase.Todo("Leave the diviner's hut");

    // The rack.
    public static readonly Phrase DeadHand = Phrase.Todo("Nothing is put in a dead man's hand.");
    public static readonly Phrase HeCarries = Phrase.Todo("He carries {weapon}.");
    public static readonly Phrase HeCarriesMastered =
        Phrase.Todo("He carries {weapon}, {share:0}% mastered. Changing weapon leaves that behind.");
    public static readonly Phrase WeaponTerms = Phrase.Todo("{damage:0} damage every {seconds:0.00}s");
    public static readonly Phrase WeaponTermsWasted =
        Phrase.Todo("{damage:0} damage every {seconds:0.00}s\nwasted: untrained hand");
    public static readonly Phrase TwoHanded = Phrase.Todo("two-handed");
    public static readonly Phrase ArmHim = Phrase.Todo("Arm him ({price})");
    public static readonly Phrase GoneFromRoster = Phrase.Todo("He has left the roster; nothing is put in his hand.");
    public static readonly Phrase PurseShort = Phrase.Todo("The purse will not cover it.");
    public static readonly Phrase AlreadyInHand = Phrase.Todo("It is already in his hand.");

    // The slip for a purchase the rack turned away.
    public static readonly Phrase ArmOrdered = Phrase.Todo("{name} · armed with {weapon} · {price} gold");
    public static readonly Phrase ArmRefused = Phrase.Todo(
        "The rack would not sell it: the purse will not cover it, or it is the weapon already in his hand ({weapon}).");
    public static readonly Phrase ArmCost = Phrase.Todo("He marches with the weapon he has.");
    public static readonly Phrase ArmNotCost =
        Phrase.Todo("Nothing. The money never left the chest, and the rack will take the same order tomorrow.");

    // The charms.
    public static readonly Phrase NoShrine = Phrase.Todo(
        "The shrine is not standing.\nIt is bought at the post. Once it stands, charms can be bought and worn here.");
    public static readonly Phrase ShrineGoingUp = Phrase.Todo(
        "The shrine is going up, {n:day|days} to go.\nOnce it stands, charms can be bought and worn here.");
    public static readonly Phrase HeWears = Phrase.Todo("He wears {worn} of {slots}.");
    public static readonly Phrase TakeOff = Phrase.Todo("Take off — {charm}");
    public static readonly Phrase CharmTerms = Phrase.Todo("+{bonus:0.#} {stat}\nin store {held}");
    public static readonly Phrase Buy = Phrase.Todo("Buy ({price})");
    public static readonly Phrase Fit = Phrase.Todo("Fit");
    public static readonly Phrase Sell = Phrase.Todo("Sell");
    public static readonly Phrase NoneInStore = Phrase.Todo("There is none of it in the store.");
    public static readonly Phrase CharmNotForHim = Phrase.Todo("A charm is worn by a man who still fights for the house.");
    public static readonly Phrase NoRoomForCharm = Phrase.Todo("He has no room for another charm.");
}

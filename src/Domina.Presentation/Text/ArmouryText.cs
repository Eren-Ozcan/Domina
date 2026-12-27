namespace Domina.Presentation.Text;

/// <summary>What the armoury screen says; the sentences that follow a rule are put together by <see cref="ArmouryLines"/>.</summary>
internal static class ArmouryText
{
    // The head of the sheet.
    public static readonly Phrase Title = Phrase.Todo("the rack");
    public static readonly Phrase Purpose = Phrase.Todo(
        "One man at a time: what he wears on each of his six parts, what his kit costs to mend, and what he carries to throw. Pick a man on the left, buy on the right. Nothing is bought back.");
    public static readonly Phrase MenToEquip = Phrase.Todo("men to equip");
    public static readonly Phrase NobodyLeft = Phrase.Todo("Nobody left to equip.");

    // The sections.
    public static readonly Phrase TheMen = Phrase.Todo("The men");
    public static readonly Phrase HisKit = Phrase.Todo("His kit");
    public static readonly Phrase WhereCovered = Phrase.Todo("Where he is covered");
    public static readonly Phrase Armour = Phrase.Todo("Armour — six parts, each hit on its own");
    public static readonly Phrase TheBlade = Phrase.Todo("The blade");
    public static readonly Phrase ThrowingSlot = Phrase.Todo("The throwing slot — one thing only");

    // The six parts.
    public static readonly Phrase Head = Phrase.Todo("Head");
    public static readonly Phrase Torso = Phrase.Todo("Torso");
    public static readonly Phrase SwordArm = Phrase.Todo("Sword arm");
    public static readonly Phrase OffArm = Phrase.Todo("Off arm");
    public static readonly Phrase RightLeg = Phrase.Todo("Right leg");
    public static readonly Phrase LeftLeg = Phrase.Todo("Left leg");

    // One part's card.
    public static readonly Phrase Bare = Phrase.Todo("bare");
    public static readonly Phrase Worn = Phrase.Todo("worn {wear:0.0} of {durability:0}");
    public static readonly Phrase Mend = Phrase.Todo("Mend");
    public static readonly Phrase MendFor = Phrase.Todo("Mend ({price})");
    public static readonly Phrase PieceFor = Phrase.Todo("{piece} ({price})");

    // The blade and the forge.
    public static readonly Phrase KitMending = Phrase.Todo("{weapon}  ·  mending the whole kit costs {price} gold");
    public static readonly Phrase Reforge = Phrase.Todo("Reforge ({price})");
    public static readonly Phrase Reforging = Phrase.Todo("Reforge the {weapon} of {name}");
    public static readonly Phrase ReforgeIt = Phrase.Todo("Reforge it");
    public static readonly Phrase LeaveIt = Phrase.Todo("Leave it as it is");

    // The throwing slot.
    public static readonly Phrase NothingToThrow = Phrase.Todo("nothing to throw");
    public static readonly Phrase SlotEmpty = Phrase.Todo("His throwing slot is empty.");
    public static readonly Phrase HeCarries = Phrase.Todo("He carries {thrown} — {ammo} throws of {damage:0} damage.");
    public static readonly Phrase ThrownTerms =
        Phrase.Todo("{thrown}  ·  {ammo} × {damage:0} damage  ·  range {range:0}");
    public static readonly Phrase ThrownTermsWasted = Phrase.Todo(
        "{thrown}  ·  {ammo} × {damage:0} damage  ·  range {range:0}  ·  wasted in an untrained hand");

    // Why the counter refuses.
    public static readonly Phrase AlreadyHis = Phrase.Todo("He already has it.");
    public static readonly Phrase NeedsSmith = Phrase.Todo("Plate is fitted by a smith of your own, in a plate works.");
    public static readonly Phrase NeedsForge =
        Phrase.Todo("The sword forge and its smith — and a blade forged once is not forged twice.");
    public static readonly Phrase NothingToMend = Phrase.Todo("There is nothing to mend.");

    // What an order came to.
    public static readonly Phrase Fitted = Phrase.Todo("{piece} fitted for {price} gold.");
    public static readonly Phrase NotSold = Phrase.Todo("The counter would not sell it.");
    public static readonly Phrase Mended = Phrase.Todo("{part} mended for {price} gold.");
    public static readonly Phrase NotMended = Phrase.Todo("It could not be mended.");
    public static readonly Phrase Reforged =
        Phrase.Todo("Reforged for {price} gold — the years he spent on the old blade are gone with it.");
    public static readonly Phrase NotReforged = Phrase.Todo("The forge would not take it.");
    public static readonly Phrase ThrownBought = Phrase.Todo("{thrown} bought for {price} gold.");
    public static readonly Phrase ThrownReplaced =
        Phrase.Todo("{thrown} bought for {price} gold. What he carried ({had}) is gone.");
    public static readonly Phrase ThrownNotSold = Phrase.Todo("The stall would not sell it.");

    // The slip for an order the counter turned away.
    public static readonly Phrase MendOrdered = Phrase.Todo("{name} · {part} mended · {price} gold");
    public static readonly Phrase MendRefused = Phrase.Todo(
        "The counter would not mend it: there is nothing worn enough to mend there, or the purse will not cover the work.");
    public static readonly Phrase ForgeOrdered = Phrase.Todo("{name} · the blade reforged · {price} gold");
    public static readonly Phrase ForgeRefused = Phrase.Todo(
        "The forge would not take it: there is no sword forge with a smith in it, or the blade has been through the fire once already.");
    public static readonly Phrase ForgeCost = Phrase.Todo("He marches with the blade he has.");
    public static readonly Phrase NotCost = Phrase.Todo(
        "Nothing. The money never left the chest, no day of the term was spent on it, and the counter will take the same order again tomorrow.");

    // What a refused mending leaves him with, one for each part.
    public static readonly Phrase HeadAsItIs = Phrase.Todo("He marches with the head as it is.");
    public static readonly Phrase TorsoAsItIs = Phrase.Todo("He marches with the torso as it is.");
    public static readonly Phrase SwordArmAsItIs = Phrase.Todo("He marches with the sword arm as it is.");
    public static readonly Phrase OffArmAsItIs = Phrase.Todo("He marches with the off arm as it is.");
    public static readonly Phrase RightLegAsItIs = Phrase.Todo("He marches with the right leg as it is.");
    public static readonly Phrase LeftLegAsItIs = Phrase.Todo("He marches with the left leg as it is.");
}

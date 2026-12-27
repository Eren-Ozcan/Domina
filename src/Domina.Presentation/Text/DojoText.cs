namespace Domina.Presentation.Text;

/// <summary>What every screen opened over the yard says alike.</summary>
internal static class DojoText
{
    // The way out of a screen that takes the whole stage; a sheet's own corner has a × after it.
    public static readonly Phrase BackToTheYard = Phrase.Todo("back to the yard");

    // An order that came back undone. The two cards' heads are in capitals because the letters are set apart.
    public static readonly Phrase CameBack = Phrase.Todo("it came back undone, at the counter");
    public static readonly Phrase NotTaken = Phrase.Todo("The work was not taken");
    public static readonly Phrase WhatItCost = Phrase.Todo("WHAT IT COST");
    public static readonly Phrase WhatItDidNotCost = Phrase.Todo("WHAT IT DID NOT COST");
    public static readonly Phrase AskAgain = Phrase.Todo("Ask again");
    public static readonly Phrase LetItStand = Phrase.Todo("Let it stand");
}

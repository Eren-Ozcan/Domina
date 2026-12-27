namespace Domina.Core.Dojo.Save;

/// <summary>What kind of thing went wrong with a load.</summary>
public enum LoadTrouble
{
    /// <summary>There is no save to read.</summary>
    NoSave,

    /// <summary>Nothing is kept in the slot.</summary>
    EmptySlot,

    /// <summary>The file could not be opened, and <see cref="LoadWarning.Problem"/> says why.</summary>
    CannotOpen,

    /// <summary>There is no text in the save.</summary>
    EmptySave,

    /// <summary>The save is not what a save is written in, and <see cref="LoadWarning.Problem"/> says where.</summary>
    Unreadable,

    /// <summary>The save reads as nothing at all.</summary>
    EmptyObject,

    /// <summary>The save can be read and cannot be true, and <see cref="LoadWarning.Problem"/> says why.</summary>
    CannotRestore,

    /// <summary>The last save could not be read, and the one before it was loaded.</summary>
    OlderLoaded,

    /// <summary>The save is of version <see cref="LoadWarning.Number"/>, which this build does not know.</summary>
    NewerVersion,

    /// <summary>The save stood on day <see cref="LoadWarning.Number"/>, which is no day.</summary>
    InvalidDay,

    /// <summary>The trial rules <see cref="LoadWarning.Name"/> are not known, and none are in force.</summary>
    UnknownTrial,

    /// <summary>A man's record had nothing in it.</summary>
    EmptyRecord,

    /// <summary>The man with the id <see cref="LoadWarning.Number"/> was left out, and <see cref="LoadWarning.Problem"/> says why.</summary>
    ManSkipped,

    /// <summary>He was left out because a piece of his armour is missing.</summary>
    ArmourMissing,

    /// <summary>He was left out because another man has his id.</summary>
    IdTaken,

    /// <summary>He had no name, and was given <see cref="LoadWarning.Given"/>.</summary>
    Unnamed,

    /// <summary>He had another living man's <see cref="LoadWarning.Name"/>, and was given <see cref="LoadWarning.Given"/>.</summary>
    NameTaken,

    /// <summary>The summons of <see cref="LoadWarning.Name"/> was dropped: he is not on the roster.</summary>
    SummonsDropped,

    /// <summary><see cref="LoadWarning.Name"/> held several posts, and <see cref="LoadWarning.Post"/> was taken from him.</summary>
    PostEmptied,
}

/// <summary>One thing a load could not carry: what kind of thing it is, and what it is about.</summary>
/// <remarks>
/// The screen words it in the player's language. <see cref="ToString"/> is the line the journal keeps, which is
/// English whatever the screen speaks.
/// </remarks>
/// <param name="Trouble">What kind of thing it is; it says which of the rest are filled in.</param>
public sealed record LoadWarning(LoadTrouble Trouble)
{
    /// <summary>A man's id, a day or a version.</summary>
    public int Number { get; init; }

    /// <summary>The name the file had.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The name that was given instead.</summary>
    public string Given { get; init; } = string.Empty;

    /// <summary>The post that stands empty.</summary>
    public StaffRole Post { get; init; }

    /// <summary>What the system said, in its own words.</summary>
    public string Problem { get; init; } = string.Empty;

    /// <summary>The line for the journal.</summary>
    public override string ToString() => Trouble switch
    {
        LoadTrouble.NoSave => "No save found.",
        LoadTrouble.EmptySlot => "The slot is empty.",
        LoadTrouble.CannotOpen => $"The term could not be opened: {Problem}",
        LoadTrouble.EmptySave => "The save is empty.",
        LoadTrouble.Unreadable => $"The save could not be read: {Problem}",
        LoadTrouble.EmptyObject => "The save resolved to an empty object.",
        LoadTrouble.CannotRestore => $"The save could not be restored: {Problem}",
        LoadTrouble.OlderLoaded => "The last save could not be read; the day before it was loaded instead.",
        LoadTrouble.NewerVersion =>
            $"The save is from a newer version ({Number} > {DojoSnapshot.CurrentVersion}); "
            + "unrecognised fields were ignored.",
        LoadTrouble.InvalidDay => $"The day counter was invalid ({Number}); it was pulled back to day 1.",
        LoadTrouble.UnknownTrial =>
            $"The trial rules '{Name}' are not known to this version; the term loaded with none.",
        LoadTrouble.EmptyRecord => "An empty warrior record was skipped.",
        LoadTrouble.ManSkipped => $"A warrior record was skipped (Id {Number}): {Problem}",
        LoadTrouble.ArmourMissing =>
            $"A warrior record was skipped (Id {Number}): a piece of his armour is missing.",
        LoadTrouble.IdTaken => $"A warrior record was skipped (Id {Number}): W{Number} is already on the roster.",
        LoadTrouble.Unnamed => $"Id {Number} had no name; it was given '{Given}'.",
        LoadTrouble.NameTaken =>
            $"The name '{Name}' appeared on two living warriors; the second became '{Given}'.",
        LoadTrouble.SummonsDropped => $"The summons of '{Name}' was dropped: he is not on the roster.",
        LoadTrouble.PostEmptied => $"{Name} can hold only one post now; one of his others ({Post}) stands empty.",
        _ => Trouble.ToString(),
    };
}

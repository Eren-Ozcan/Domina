using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;

namespace Domina.Presentation.Tests;

public class LoadLinesTests
{
    private static readonly (LoadWarning Warning, string Said)[] Everything =
    [
        (new(LoadTrouble.NoSave), "No save found."),
        (new(LoadTrouble.EmptySlot), "The slot is empty."),
        (new(LoadTrouble.CannotOpen) { Problem = "Held {elsewhere}." }, "The term could not be opened: Held {elsewhere}."),
        (new(LoadTrouble.EmptySave), "The save is empty."),
        (new(LoadTrouble.Unreadable) { Problem = "Not JSON." }, "The save could not be read: Not JSON."),
        (new(LoadTrouble.EmptyObject), "The save resolved to an empty object."),
        (new(LoadTrouble.CannotRestore) { Problem = "Null." }, "The save could not be restored: Null."),
        (new(LoadTrouble.OlderLoaded), "The last save could not be read; the day before it was loaded instead."),
        (new(LoadTrouble.NewerVersion) { Number = 2 },
            "The save is from a newer version (2 > 1); unrecognised fields were ignored."),
        (new(LoadTrouble.InvalidDay) { Number = -5 }, "The day counter was invalid (-5); it was pulled back to day 1."),
        (new(LoadTrouble.UnknownTrial) { Name = "28,99" },
            "The trial rules '28,99' are not known to this version; the term loaded with none."),
        (new(LoadTrouble.EmptyRecord), "An empty warrior record was skipped."),
        (new(LoadTrouble.ManSkipped) { Number = 4, Problem = "He cannot be." },
            "A warrior record was skipped (Id 4): He cannot be."),
        (new(LoadTrouble.ArmourMissing) { Number = 4 },
            "A warrior record was skipped (Id 4): a piece of his armour is missing."),
        (new(LoadTrouble.IdTaken) { Number = 1 }, "A warrior record was skipped (Id 1): W1 is already on the roster."),
        (new(LoadTrouble.Unnamed) { Number = 9, Given = "Nameless 9" },
            "Id 9 had no name; it was given 'Nameless 9'."),
        (new(LoadTrouble.NameTaken) { Name = "kenji", Given = "kenji (2)" },
            "The name 'kenji' appeared on two living warriors; the second became 'kenji (2)'."),
        (new(LoadTrouble.SummonsDropped) { Name = "Hana" },
            "The summons of 'Hana' was dropped: he is not on the roster."),
        (new(LoadTrouble.PostEmptied) { Name = "Hana", Post = StaffRole.DrillMaster },
            "Hana can hold only one post now; one of his others (DrillMaster) stands empty."),
    ];

    [Fact]
    public void EveryTroubleHasItsSentence()
    {
        Assert.Equal(Enum.GetValues<LoadTrouble>(), Everything.Select(one => one.Warning.Trouble));
        Assert.Equal(Everything.Select(one => one.Said), Everything.Select(one => LoadLines.Say(one.Warning)));
    }

    /// <summary>The journal's line is the core's own; in English the two are the same.</summary>
    [Fact]
    public void TheJournalKeepsTheSameEnglish() =>
        Assert.Equal(Everything.Select(one => one.Said), Everything.Select(one => one.Warning.ToString()));

    [Fact]
    public void EveryPostIsCalledInTheScreensLineAsInTheJournals() => Assert.All(
        Enum.GetValues<StaffRole>(),
        role =>
        {
            LoadWarning emptied = new(LoadTrouble.PostEmptied) { Name = "Hana", Post = role };
            Assert.Equal(emptied.ToString(), LoadLines.Say(emptied));
        });

    [Fact]
    public void ALoadTellsEachThingOnItsOwnLine() => Assert.Equal(
        "The save is empty.\nNo save found.",
        LoadLines.Say([new LoadWarning(LoadTrouble.EmptySave), new LoadWarning(LoadTrouble.NoSave)]));

    /// <summary>What a damaged record is left out for, as the file itself brings it about.</summary>
    [Fact]
    public void AManLeftOutIsSaidWithTheReason()
    {
        const string Json = """
            {
              "version": 1, "day": 1,
              "warriors": [
                { "id": 1, "name": "Kenji", "isAlive": true },
                { "id": 1, "name": "Clashing", "isAlive": true },
                { "id": 3, "name": "Hana", "isAlive": true, "armor": { "name": "None" } }
              ]
            }
            """;

        LoadResult result = DojoSaveFile.Load(Json);

        Assert.Equal(["Kenji"], result.State!.Roster.Entries.Select(man => man.Name));
        Assert.Equal(
            "A warrior record was skipped (Id 1): W1 is already on the roster.\n"
            + "A warrior record was skipped (Id 3): a piece of his armour is missing.",
            LoadLines.Say(result.Warnings));
    }
}

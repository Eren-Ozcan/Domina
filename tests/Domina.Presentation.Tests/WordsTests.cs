using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>The word after a figure: one of a thing, any other number of it, and its place in a line.</summary>
public class WordsTests
{
    [Theory]
    [InlineData(0, "0 days")]
    [InlineData(1, "1 day")]
    [InlineData(2, "2 days")]
    [InlineData(1000, "1000 days")]
    public void DaysAreCounted(int many, string said) => Assert.Equal(said, Words.Days(many));

    [Theory]
    [InlineData(1, "1 man")]
    [InlineData(4, "4 men")]
    public void MenAreCounted(int many, string said) => Assert.Equal(said, Words.Men(many));

    [Fact]
    public void AWordOfSeveralPartsTakesItsEnding() => Assert.Equal("3 more days", Words.Count(3, "more day"));

    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(12, "12th")]
    [InlineData(13, "13th")]
    [InlineData(21, "21st")]
    [InlineData(22, "22nd")]
    [InlineData(100, "100th")]
    [InlineData(111, "111th")]
    [InlineData(123, "123rd")]
    public void APlaceIsSaidTheWayItIsRead(int place, string said) => Assert.Equal(said, Words.Ordinal(place));

    [Fact]
    public void EachKindIsSaidInItsOwnNumber()
    {
        Warrior[] two = [Of(Adversaries.SeniorStudent, 1), Of(Adversaries.SeniorStudent, 2)];
        Warrior[] mixed = [Of(Adversaries.Kabukimono, 1), Of(Adversaries.Kabukimono, 2), Of(Adversaries.Duelist, 3)];

        Assert.Equal("2 Senior Students", Words.Sighting(two));
        Assert.Equal("Senior Student", Words.Sighting([two[0]]));
        Assert.Equal("2 Kabukimono and Duelist", Words.Sighting(mixed));
    }

    /// <summary>The core's own lines keep their sentences; only the word after a figure is put right.</summary>
    [Fact]
    public void AnOfferKeepsItsSentence()
    {
        Warrior[] two = [Of(Adversaries.Collector, 1), Of(Adversaries.Collector, 2)];

        Assert.Equal("2 Collectors", Words.Sighting(new EncounterOffer(1, two, ThreatBand.Faint, "2 Collector", null)));
        Assert.Equal(
            "2 of Kurogane's men are at the gate",
            Words.Sighting(new EncounterOffer(1, two, ThreatBand.Dire, "2 of Kurogane's men are at the gate", null)));
        Assert.Equal(
            "Collector calls you to a duel",
            Words.Sighting(new EncounterOffer(1, [two[0]], ThreatBand.Faint, "Collector calls you to a duel", 1)));
    }

    [Fact]
    public void NoSheetSaysOneDays()
    {
        DojoState dojo = new(seed: 5);
        dojo.SetPurse(new Resources(Gold: 500, Food: 400, Water: 400, Medicine: 20));
        dojo.Roster.Recruit("Ayame");

        for (int day = 0; day < 40; day++)
        {
            string line = SeasonModel.Line(SeasonModel.Describe(dojo));
            Assert.DoesNotMatch(@"(^|\D)1 days", line);
            Assert.DoesNotMatch(@"(^|\D)1 days", string.Join(' ', StripModel.Describe(dojo).Stores.Select(s => s.Name)));
            dojo.AdvanceDay();
        }
    }

    private static Warrior Of(EnemyKind kind, int id) => kind.Spawn(new WarriorId(1000 + id), 1.0);
}

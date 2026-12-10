namespace Domina.Presentation.Tests;

/// <summary>What the four lines under the fight keep when more happens than they can hold.</summary>
public class FightTellingTests
{
    private static FightLine Blow(string man) => new(
        $"{man} takes a blow.", FightVoice.Ours, new FightFold($"{man} takes ", " blows."));

    private static FightLine News(string text) => new(text, FightVoice.Plain);

    private static string[] Told(FightTelling telling) => [.. telling.Lines.Select(line => line.Text)];

    [Fact]
    public void RepeatedBlowsAreCountedIntoOneLine()
    {
        FightTelling telling = new(4);
        telling.Tell(Blow("Hana"));
        telling.Tell(Blow("Jiro"));
        telling.Tell(Blow("Hana"));
        telling.Tell(Blow("Hana"));

        Assert.Equal(["Hana takes 3 blows.", "Jiro takes a blow."], Told(telling));
    }

    [Fact]
    public void BlowStruckAfterADeathIsToldUnderIt()
    {
        FightTelling telling = new(4);
        telling.Tell(Blow("Hana"));
        telling.Tell(News("Jiro is killed."));
        telling.Tell(Blow("Hana"));

        Assert.Equal(["Hana takes a blow.", "Jiro is killed.", "Hana takes a blow."], Told(telling));
    }

    [Fact]
    public void DeathsOutliveBlows()
    {
        FightTelling telling = new(3);
        telling.Tell(News("Jiro is killed."));
        telling.Tell(Blow("Hana"));
        telling.Tell(News("Rin loses his left leg."));
        telling.Tell(News("Rin drops his sword."));

        Assert.Equal(["Jiro is killed.", "Rin loses his left leg.", "Rin drops his sword."], Told(telling));
    }

    [Fact]
    public void WhatHasJustHappenedIsNeverTheLineLetGo()
    {
        FightTelling telling = new(2);
        telling.Tell(News("one"));
        telling.Tell(News("two"));
        telling.Tell(Blow("Hana"));

        Assert.Equal(["two", "Hana takes a blow."], Told(telling));
    }
}

using System.Text.Json.Nodes;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;

namespace Domina.Core.Tests;

/// <summary>A vote on a called man in the save: a term can be closed in the middle of one and lose nothing.</summary>
public class TribunalSaveTests
{
    private static DojoState Called()
    {
        DojoState dojo = NewGame.Create(7);
        RosterEntry man = dojo.Roster.Living.First();
        dojo.HearNamed(man.Id, 10 - man.Warrior.Honor);
        dojo.AdvanceDay();
        Assert.Equal(man.Id, dojo.Tribunal.Standing?.Warrior);
        return dojo;
    }

    private static DojoState Reload(DojoState dojo) => DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;

    [Fact]
    public void AnOpenVoteIsOpenAfterAReload()
    {
        DojoState dojo = Called();
        Assert.True(dojo.OpenVote());
        Assert.False(dojo.OpenVote());
        dojo.CastVote("viewer-a", bushi: true);
        dojo.CastVote("viewer-b", bushi: false);
        dojo.CastVote("viewer-c", bushi: false);

        DojoState after = Reload(dojo);

        Assert.Equal(SummonsVote.Open, after.Tribunal.Standing!.Vote);
        Assert.Equal(new CrowdVerdict(1, 2), after.Tribunal.Standing.Tally);
        Assert.Equal(["viewer-a", "viewer-b", "viewer-c"], after.Tribunal.Voters);
        Assert.False(after.CastVote("VIEWER-A", bushi: true));
        Assert.True(after.CastVote("viewer-d", bushi: true));
    }

    [Fact]
    public void AnEndedVoteTakesNoVoiceAndStaysEnded()
    {
        DojoState dojo = Called();
        dojo.OpenVote();
        dojo.CastVote("viewer-a", bushi: true);
        Assert.True(dojo.EndVote());
        Assert.False(dojo.EndVote());

        DojoState after = Reload(dojo);

        Assert.Equal(SummonsVote.Over, after.Tribunal.Standing!.Vote);
        Assert.False(after.OpenVote());
        Assert.False(after.CastVote("viewer-b", bushi: false));
        Assert.Equal(SeppukuOutcome.Pardoned, after.AdvanceDay().Tribunal!.Outcome);
    }

    /// <summary>A file from before the voices were kept: the man still stands, and nobody has spoken.</summary>
    [Fact]
    public void AFileWithoutTheVoicesLoads()
    {
        DojoState dojo = Called();
        dojo.OpenVote();
        dojo.CastVote("viewer-a", bushi: true);

        JsonNode file = JsonNode.Parse(DojoSaveFile.Write(dojo))!;
        JsonObject books = file["Tribunal"]!.AsObject();
        Assert.True(books.Remove("Voters"));
        JsonObject standing = books["Standing"]!.AsObject();
        Assert.True(standing.Remove("Bushi") && standing.Remove("Ronin") && standing.Remove("Vote"));
        foreach (JsonNode? man in file["Warriors"]!.AsArray())
        {
            Assert.True(man!.AsObject().Remove("ViewerNamed"));
        }

        Assert.True(file.AsObject().Remove("Goal"));

        LoadResult loaded = DojoSaveFile.Load(file.ToJsonString());

        Assert.Empty(loaded.Warnings);
        Assert.Equal(dojo.Tribunal.Standing!.Warrior, loaded.State!.Tribunal.Standing!.Warrior);
        Assert.Equal(SummonsVote.NotAsked, loaded.State.Tribunal.Standing.Vote);
        Assert.False(loaded.State.Tribunal.Standing.Tally.HasVotes);
        Assert.Empty(loaded.State.Tribunal.Voters);
        Assert.True(loaded.State.Goal.IsUntouched);
        Assert.DoesNotContain(loaded.State.Roster.Entries, man => man.ViewerNamed);
    }

    /// <summary>The voices were for one man; the next one starts with none.</summary>
    [Fact]
    public void TheNextManStartsWithNoVoters()
    {
        DojoState dojo = Called();
        RosterEntry second = dojo.Roster.Living.Last();
        dojo.HearNamed(second.Id, 5 - second.Warrior.Honor);
        dojo.OpenVote();
        dojo.CastVote("viewer-a", bushi: true);
        dojo.EndVote();
        dojo.AdvanceDay();

        Assert.Equal(second.Id, dojo.Tribunal.Standing!.Warrior);
        Assert.Equal(SummonsVote.NotAsked, dojo.Tribunal.Standing.Vote);
        Assert.Empty(dojo.Tribunal.Voters);
        Assert.True(dojo.CastVote("viewer-a", bushi: true));
    }
}

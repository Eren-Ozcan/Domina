using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>The live seppuku vote (GDD §6): the queue, the 60 seconds, and what silence means.</summary>
public class SeppukuVotingTests
{
    private readonly ManualClock _clock = new();
    private readonly StubCrowd _crowd = new(pardon: true);
    private readonly SeppukuVoting _voting;

    public SeppukuVotingTests() => _voting = new SeppukuVoting(new SeededRandom(1), _clock, fallback: _crowd);

    [Fact]
    public void TheWindowIsSixtySeconds()
    {
        _voting.Consider(Men.Of(1, 10));
        Assert.Null(_voting.Advance());
        Assert.NotNull(_voting.Open);
        _voting.Cast("aoi", bushi: false);

        _clock.Advance(TimeSpan.FromSeconds(59.9));
        Assert.Null(_voting.Advance());

        _clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.NotNull(_voting.Advance());
        Assert.Null(_voting.Open);
    }

    [Fact]
    public void ASingleVoteDecidesAndTheCrowdIsNotAsked()
    {
        SeppukuVoteResult result = Judge(Men.Of(1, 10), () => _voting.Cast("aoi", bushi: false));

        Assert.Equal(SeppukuOutcome.Seppuku, result.Outcome);
        Assert.Equal(VoteDecider.Chat, result.DecidedBy);
        Assert.Null(result.HonorAfter);
        Assert.Equal(0, _crowd.Asked);
    }

    [Fact]
    public void ZeroVotesAreToldApartFromAVote()
    {
        SeppukuVoteResult result = Judge(Men.Of(1, 10), () => { });

        Assert.Equal(VoteDecider.ArtificialCrowd, result.DecidedBy);
        Assert.False(result.Verdict.HasVotes);
        Assert.Equal(1, _crowd.Asked);
    }

    [Fact]
    public void OneVotePerUserAndTheFirstStands()
    {
        SeppukuVoteResult result = Judge(Men.Of(1, 10), () =>
        {
            Assert.True(_voting.Cast("aoi", bushi: true));
            Assert.False(_voting.Cast("AOI", bushi: false));
            Assert.False(_voting.Cast(" aoi ", bushi: false));
        });

        Assert.Equal(new CrowdVerdict(1, 0), result.Verdict);
        Assert.Equal(HonorTuning.Default.PardonedHonor, result.HonorAfter);
    }

    [Fact]
    public void APardonBuysFifteenMinutes()
    {
        Warrior man = Men.Of(1, 10);
        Judge(man, () => _voting.Cast("aoi", bushi: true));

        _clock.Advance(TimeSpan.FromMinutes(14));
        Assert.False(_voting.Consider(man));

        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(_voting.Consider(man));
    }

    [Fact]
    public void VotesWaitForTheFightAndRunOneAtATimeInOrder()
    {
        _voting.FightInProgress = true;
        Assert.True(_voting.Consider(Men.Of(1, 10)));
        Assert.True(_voting.Consider(Men.Of(2, 10)));
        Assert.False(_voting.Consider(Men.Of(2, 10)));
        _voting.Advance();
        Assert.Null(_voting.Open);

        _voting.FightInProgress = false;
        _voting.Advance();
        Assert.Equal(new WarriorId(1), _voting.Open?.WarriorId);
        Assert.Equal(1, _voting.Waiting);

        _clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(new WarriorId(1), _voting.Advance()?.Warrior);
        _voting.Advance();
        Assert.Equal(new WarriorId(2), _voting.Open?.WarriorId);
    }

    /// <summary>He fell below the threshold in a fight, and then died in it.</summary>
    [Fact]
    public void AManWhoDiedWhileWaitingIsNotJudged()
    {
        Warrior dead = Men.Of(1, 10);
        _voting.FightInProgress = true;
        _voting.Consider(dead);
        _voting.Consider(Men.Of(2, 10));
        dead.Kill();

        _voting.FightInProgress = false;
        _voting.Advance();

        Assert.Equal(new WarriorId(2), _voting.Open?.WarriorId);
    }

    [Fact]
    public void AForgottenMansOpenVoteClosesWithNoResult()
    {
        _voting.Consider(Men.Of(1, 10));
        _voting.Advance();

        _voting.Forget(new WarriorId(1));

        Assert.Null(_voting.Open);
        _clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Null(_voting.Advance());
    }

    private SeppukuVoteResult Judge(Warrior warrior, Action vote)
    {
        Assert.True(_voting.Consider(warrior));
        _voting.Advance();
        vote();
        _clock.Advance(TimeSpan.FromSeconds(60));
        return Assert.IsType<SeppukuVoteResult>(_voting.Advance());
    }
}

using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>What the screens say of a job off the open field and of a dojo that closed on its own men.</summary>
public class BalanceTrialTextTests
{
    /// <summary>The card and the terms sheet name the ground before the men go, and say nothing of the open field.</summary>
    [Theory]
    [InlineData(FieldFeature.Fog, "in fog")]
    [InlineData(FieldFeature.Mud, "in mud")]
    [InlineData(FieldFeature.Bridge, "on a narrow bridge")]
    [InlineData(FieldFeature.Night, "at night")]
    [InlineData(FieldFeature.Tate, "round a planted shield")]
    public void TheGroundIsSaidBeforeTheMenGo(FieldFeature field, string said)
    {
        DojoState dojo = NewGame.Create(4);
        EncounterOffer open = dojo.Board[0];
        EncounterOffer job = open with { Field = field };
        List<WarriorId> party = [.. dojo.Roster.FitForCampaign.Take(2).Select(e => e.Id)];

        Assert.EndsWith($" · {said}", OfferModel.Describe(dojo, job).Row, StringComparison.Ordinal);
        Assert.DoesNotContain(said, OfferModel.Describe(dojo, open).Row, StringComparison.Ordinal);

        SortieTerm ground = SortieModel.Describe(dojo, job, party).Costs.Single(t => t.Label == "the ground");
        Assert.StartsWith(said, ground.Value, StringComparison.Ordinal);
        Assert.DoesNotContain(SortieModel.Describe(dojo, open, party).Costs, t => t.Label == "the ground");

        Assert.StartsWith(said, HudModel.DescribeStatus(7, 3, null, field), StringComparison.Ordinal);
        Assert.Equal(HudModel.DescribeStatus(7, 3, null), HudModel.DescribeStatus(7, 3, null, FieldFeature.Open));
    }

    /// <summary>A term that closes early on living men gives its own reason, not the missing heads.</summary>
    [Fact]
    public void AStrandedDojoIsToldWhyItClosed()
    {
        SeasonTuning tuning = new() { Days = 2 };
        DojoState dojo = new(events: new EventTuning { ChancePerDay = 0 }, season: tuning);
        dojo.Roster.Recruit("Sora");

        dojo.Season.Close(1, rosterStanding: false);
        Assert.Contains("nothing left to sell", SeasonModel.Close(dojo).Headline, StringComparison.Ordinal);
    }
}

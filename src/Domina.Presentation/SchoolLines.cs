using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the school screen that follow a rule: which one is said, and what fills it.
/// </summary>
public static class SchoolLines
{
    /// <summary>What stands under a post's name: who is in it and for what, or the building it waits for.</summary>
    public static string Post(PostRow post) =>
        !post.Standing ? WaitsFor(post.Role)
        : !post.Filled ? SchoolText.PostEmpty.With(("wage", post.Wage))
        : post.HeldByMaster ? SchoolText.PostOfMaster.ToString()
        : SchoolText.PostFilled.With(("wage", post.Wage));

    /// <summary>The one button a post has.</summary>
    public static string PostButton(PostRow post) =>
        post.Filled ? SchoolText.Dismiss.ToString() : SchoolText.Hire.With(("wage", post.Wage));

    /// <summary>What a post waits for, by the building that carries it.</summary>
    public static string WaitsFor(StaffRole role) => (role switch
    {
        StaffRole.DrillMaster => SchoolText.WaitsForTrainingGround,
        StaffRole.KataMaster => SchoolText.WaitsForKataHall,
        StaffRole.WeaponMaster => SchoolText.WaitsForArmoury,
        StaffRole.Physician => SchoolText.WaitsForInfirmary,
        StaffRole.Smith => SchoolText.WaitsForForge,
        StaffRole.Steward => SchoolText.WaitsForSteward,
        StaffRole.Broker => SchoolText.WaitsForBroker,
        StaffRole.Bard => SchoolText.WaitsForBardHall,
        StaffRole.Monk => SchoolText.WaitsForShrine,
        StaffRole.Cook => SchoolText.WaitsForKitchen,
        _ => SchoolText.WaitsForDivinerHut,
    }).ToString();

    /// <summary>What the next building costs, or that there is none left.</summary>
    public static string NextCost(int? cost) =>
        cost is int next ? OfferText.Gold.With(("n", next)) : SchoolText.TreeComplete.ToString();

    /// <summary>The figure at the end of a building's tile.</summary>
    public static string Tile(SchoolNodeRow node) => node.State switch
    {
        SchoolNodeState.Owned => SchoolText.TileBought.ToString(),
        SchoolNodeState.Building => SchoolText.TileBuilding.With(("n", node.DaysLeft)),
        SchoolNodeState.Locked => SchoolText.TileLocked.ToString(),
        _ => OfferText.Gold.With(("n", node.Cost)),
    };

    /// <summary>How the chosen building stands today.</summary>
    public static string State(SchoolNodeRow node) => node.State switch
    {
        SchoolNodeState.Owned => SchoolText.StandsBought.ToString(),
        SchoolNodeState.Building => SchoolText.GoingUpFor.With(("n", node.DaysLeft)),
        SchoolNodeState.Locked => MustComeFirst(node.Requires),
        SchoolNodeState.TooExpensive => SchoolText.StandsTooExpensive.ToString(),
        _ => SchoolText.StandsAffordable.ToString(),
    };

    /// <summary>Why a building cannot be bought; <c>null</c> when it can.</summary>
    public static string? Refusal(SchoolNodeRow node) => node.State switch
    {
        SchoolNodeState.Affordable => null,
        SchoolNodeState.Owned => SchoolText.AlreadyBought.ToString(),
        SchoolNodeState.Building => SchoolText.GoingUpFor.With(("n", node.DaysLeft)),
        SchoolNodeState.Locked => MustComeFirst(node.Requires),
        _ => MarketText.PurseShort.With(("missing", node.GoldShort)),
    };

    /// <summary>What has to be bought before a locked building.</summary>
    /// <param name="required">The building before it; <c>null</c> when it is not known.</param>
    public static string MustComeFirst(SchoolNodeId? required) => required is SchoolNodeId id
        ? SchoolText.MustComeFirst.With(("building", Names.Building(SchoolTree.Find(id).Name)))
        : SchoolText.TierMustComeFirst.ToString();

    /// <summary>What the node sells — in one sentence.</summary>
    /// <remarks>
    /// The text stands on screen and the number lives in <see cref="SchoolTuning"/>: the size of the bonuses
    /// is a balance number and changes with measurement; the sentence does not.
    /// </remarks>
    public static string Effect(SchoolNodeId id) => (id switch
    {
        SchoolNodeId.TrainingGround => SchoolText.TrainingGroundDoes,
        SchoolNodeId.FormsMaster => SchoolText.KataHallDoes,
        SchoolNodeId.InnerDojo => SchoolText.InnerDojoDoes,
        SchoolNodeId.Infirmary => SchoolText.InfirmaryDoes,
        SchoolNodeId.Herbalist => SchoolText.HerbalistDoes,
        SchoolNodeId.BoneSetter => SchoolText.BoneSetterDoes,
        SchoolNodeId.Steward => SchoolText.StewardDoes,
        SchoolNodeId.Patron => SchoolText.PatronDoes,
        SchoolNodeId.Broker => SchoolText.BrokerDoes,
        SchoolNodeId.Forge => SchoolText.ForgeDoes,
        SchoolNodeId.PlateWorks => SchoolText.PlateWorksDoes,
        SchoolNodeId.SwordForge => SchoolText.SwordForgeDoes,
        SchoolNodeId.Kitchen => SchoolText.KitchenDoes,
        SchoolNodeId.Armoury => SchoolText.ArmouryDoes,
        SchoolNodeId.Shrine => SchoolText.ShrineDoes,
        SchoolNodeId.BardHall => SchoolText.BardHallDoes,
        SchoolNodeId.DivinerHut => SchoolText.DivinerHutDoes,
        SchoolNodeId.ToriteHall => SchoolText.ToriteHallDoes,
        SchoolNodeId.PoisonGarden => SchoolText.PoisonGardenDoes,
        SchoolNodeId.ArcheryRange => SchoolText.ArcheryRangeDoes,
        _ => SchoolText.QuartersDo,
    }).ToString();

    /// <summary>A branch's name, over its column.</summary>
    public static string Branch(SchoolBranch branch) => (branch switch
    {
        SchoolBranch.Training => SchoolText.TrainingBranch,
        SchoolBranch.Infirmary => SchoolText.InfirmaryBranch,
        SchoolBranch.Steward => SchoolText.StewardBranch,
        SchoolBranch.Equipment => SchoolText.EquipmentBranch,
        SchoolBranch.Support => SchoolText.SupportBranch,
        SchoolBranch.Class => SchoolText.ClassBranch,
        _ => SchoolText.QuartersBranch,
    }).ToString();
}

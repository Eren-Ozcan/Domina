namespace Domina.Core.Dojo;

/// <summary>Whether the yard can feed one more man today (<see cref="DojoState.FoodForOneMore"/>).</summary>
/// <param name="Needed">What the yard eats today with him in it.</param>
/// <param name="Store">The food in the store.</param>
/// <param name="Affords">The food the gold in the purse would buy today.</param>
public readonly record struct OneMoreMouth(int Needed, int Store, int Affords)
{
    /// <summary>What has to be bought for everybody to eat.</summary>
    public int Buys => Math.Max(0, Needed - Store);

    /// <summary>Do they all eat, out of the store and out of the purse?</summary>
    public bool Fed => Buys <= Affords;
}

using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>Every thing the catalogue sells has a drawing, and no two of them share one.</summary>
public class ItemArtKindTests
{
    private static readonly Weapon[] _weapons =
    [
        Weapon.Katana(), Weapon.Nodachi(), Weapon.Yari(), Weapon.Tetsubo(), Weapon.Jitte(), Weapon.Sai(),
        Weapon.Tanto(), Weapon.PoisonedTanto(), Weapon.Fists(),
    ];

    [Fact]
    public void EveryWeaponAndEveryThrownThingHasItsOwn()
    {
        ItemArtKind[] kinds =
        [
            .. _weapons.Select(ItemArtKinds.Of),
            ItemArtKinds.Of(ThrownWeapon.Shuriken()),
            ItemArtKinds.Of(ThrownWeapon.PoisonedShuriken()),
            ItemArtKinds.Of(ThrownWeapon.ThrowingSpear()),
            ItemArtKinds.Of(ThrownWeapon.Yumi()),
        ];

        Assert.DoesNotContain(ItemArtKind.None, kinds);
        Assert.Equal(kinds.Length, kinds.Distinct().Count());
    }

    [Fact]
    public void EveryPieceOfArmourHasItsOwn()
    {
        ArmorPiece[] pieces = [.. Enum.GetValues<HitLocation>().SelectMany(ArmorPiece.For).DistinctBy(piece => piece.Name)];
        ItemArtKind[] kinds = [.. pieces.Select(piece => ItemArtKinds.OfArmour(piece.Name))];

        Assert.DoesNotContain(ItemArtKind.None, kinds);
        Assert.Equal(kinds.Length, kinds.Distinct().Count());
        Assert.Equal(ItemArtKind.None, ItemArtKinds.OfArmour(ArmorPiece.Bare.Name));
    }

    [Fact]
    public void EveryCharmHasItsOwn()
    {
        ItemArtKind[] kinds = [.. Omamori.All.Select(charm => ItemArtKinds.Of(charm.Kind))];

        Assert.DoesNotContain(ItemArtKind.None, kinds);
        Assert.Equal(kinds.Length, kinds.Distinct().Count());
    }

    [Fact]
    public void TheDrawingKnowsWhichWeaponsNeedBothHands()
    {
        foreach (Weapon weapon in _weapons)
        {
            Assert.Equal(weapon.TwoHanded, ItemArtKinds.TakesBothHands(ItemArtKinds.Of(weapon)));
        }
    }

    [Fact]
    public void AReforgedBladeIsStillThatBlade()
    {
        foreach (Weapon weapon in _weapons)
        {
            Assert.Equal(ItemArtKinds.Of(weapon), ItemArtKinds.OfWeapon($"Forged {weapon.Name.ToLowerInvariant()}"));
        }
    }

    [Fact]
    public void AnUnknownThingIsNotDrawnAsSomethingElse()
    {
        Assert.Equal(ItemArtKind.None, ItemArtKinds.OfWeapon("Kusarigama"));
        Assert.Equal(ItemArtKind.None, ItemArtKinds.OfWeapon(null));
        Assert.Equal(ItemArtKind.None, ItemArtKinds.Of((Weapon?)null));
    }
}

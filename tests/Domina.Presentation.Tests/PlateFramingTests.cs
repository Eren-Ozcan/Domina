namespace Domina.Presentation.Tests;

/// <summary>A man's full-length plate has the point of his sword on it, and he is not made small for it.</summary>
public class PlateFramingTests
{
    /// <summary>How he stands on a plate, with a blade carried low or a haft held upright.</summary>
    private static RigPose Stands(bool upright) => new()
    {
        Visible = true,
        Torso = -0.02f,
        NearShoulder = -0.22f,
        NearElbow = -0.62f,
        FarShoulder = 0.16f,
        FarElbow = -0.34f,
        Weapon = (upright ? -MathF.PI + 0.06f : -0.66f) + 0.86f,
    };

    /// <summary>The roster's plate at both letter sizes and the counter's, for the shortest, slightest man and the tallest, broadest.</summary>
    [Theory]
    [InlineData(212, 352)]
    [InlineData(196, 326)]
    [InlineData(138, 196)]
    [InlineData(104, 138)]
    public void EveryWeaponATwoArmedManCarriesIsOnThePlate(float wide, float high)
    {
        foreach ((float stature, float girth) in new[] { (0.94f, 0.86f), (1f, 1f), (1.06f, 1.2f) })
        {
            foreach (ItemArtKind weapon in new[]
            {
                ItemArtKind.Katana, ItemArtKind.Tanto, ItemArtKind.Jitte, ItemArtKind.Sai, ItemArtKind.Nodachi, ItemArtKind.Yari, ItemArtKind.Tetsubo,
            })
            {
                bool upright = weapon is ItemArtKind.Nodachi or ItemArtKind.Yari or ItemArtKind.Tetsubo;
                float full = (high - 28) / (256 * stature);
                float ahead = PlateFraming.Ahead(Stands(upright), weapon, stature, offHand: false);

                (float x, float scale) = PlateFraming.Place(wide, full, ahead, girth);

                Assert.True(x + (ahead * scale) <= wide, $"the {weapon} is cut off");
                Assert.True(x - (34 * girth * scale) >= 0, $"his back is cut off beside the {weapon}");
                Assert.True(scale >= full * 0.97f, $"he is drawn small for the {weapon}");
            }
        }
    }

    [Fact]
    public void AManWithRoomKeepsHisPlace()
    {
        Assert.Equal((340 * PlateFraming.OwnPlace, 1.4f), PlateFraming.Place(340, 1.4f, 112, 1));
        Assert.Equal((212 * PlateFraming.OwnPlace, 1.26f), PlateFraming.Place(212, 1.26f, 60, 1));
    }

    /// <summary>His sword is held straight out: it is cut, and he is neither shrunk nor pushed against the other edge.</summary>
    [Fact]
    public void AOneArmedManIsLeftWhereHeStood()
    {
        float ahead = PlateFraming.Ahead(Stands(upright: false), ItemArtKind.Katana, 1, offHand: true);

        Assert.Equal((212 * PlateFraming.OwnPlace, 1.26f), PlateFraming.Place(212, 1.26f, ahead, 1));
    }
}

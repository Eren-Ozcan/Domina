using Domina.Core.Dojo;

namespace Domina.Presentation.Tests;

/// <summary>What is drawn on a face, read off the look and nothing else.</summary>
public class FaceArtTraitsTests
{
    [Fact]
    public void EveryFeatureIsOneTheDrawingHas()
    {
        for (int i = 0; i < 4000; i++)
        {
            FaceArtTraits face = FaceArtTraits.Of(WarriorLook.Of($"man {i}"));

            Assert.InRange(face.Skin, 0, FaceArtTraits.Skins - 1);
            Assert.InRange(face.Hair, 0, FaceArtTraits.Hairs - 1);
            Assert.InRange(face.Nose, 0, 3);
            Assert.InRange(face.Brow, 0, 3);
            Assert.InRange(face.Eye, 0, 2);
            Assert.InRange(face.Jaw, 0, 2);
        }
    }

    /// <summary>
    /// Two looks can differ by a hundredth of stature, which nobody sees on a face. What is drawn has to differ.
    /// </summary>
    [Fact]
    public void TheMenOfADojoAndItsCartAreDrawnApart()
    {
        for (ulong seed = 1; seed <= 40; seed++)
        {
            DojoState dojo = NewGame.Create(seed);
            string[] names = [.. dojo.Roster.Living.Select(man => man.Name).Concat(dojo.Recruits.Select(man => man.Name)).Distinct()];

            HashSet<object> faces = [.. names.Select(name => Drawn(WarriorLook.Of(name)))];

            Assert.Equal(names.Length, faces.Count);
        }
    }

    [Fact]
    public void ARenamedManKeepsHisFeatures()
    {
        DojoState dojo = new(seed: 3);
        RosterEntry man = dojo.Roster.Recruit("Sasaki");
        FaceArtTraits came = FaceArtTraits.Of(WarriorLook.Of(man.Warrior));

        Assert.True(dojo.RenameWarrior(man.Id, "Aoi_the_viewer"));

        Assert.Equal(came, FaceArtTraits.Of(WarriorLook.Of(man.Warrior)));
    }

    private static object Drawn(WarriorLook look) =>
        (look.Hair, look.Beard, look.Headband, look.Scar, FaceArtTraits.Of(look));
}

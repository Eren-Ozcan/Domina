using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// One man's own face. What is tested is <b>the rules, not the dials</b>: the same man is drawn the
/// same way every time, two men are not drawn the same way, and nothing a dial produces can be put on
/// the rig as a broken number.
/// </summary>
public class WarriorLookTests
{
    private static readonly string[] _names =
    [
        "Takeda", "Sasaki", "Ito", "Hanzo", "Kuro", "Genji", "Musashi", "Rin",
        "Yoshi", "Kaede", "Toshiro", "Saburo", "Ichiro", "Hideo", "Ryu", "Nobu",
    ];

    [Fact]
    public void TheSameManIsDrawnTheSameWayTwice()
    {
        Assert.Equal(WarriorLook.Of(new WarriorId(4), "Takeda"), WarriorLook.Of(new WarriorId(4), "Takeda"));
    }

    /// <summary>
    /// The market's candidate and the man bought from it are the same figure. The look is keyed on the
    /// name for this reason: a candidate has no id until the purchase goes through.
    /// </summary>
    [Fact]
    public void TheManBoughtIsTheManWhoStoodAtTheStall()
    {
        WarriorLook atTheStall = WarriorLook.Of("Sasaki");
        WarriorLook inTheYard = WarriorLook.Of(new WarriorId(37), "Sasaki");

        Assert.Equal(atTheStall, inTheYard);
    }

    [Fact]
    public void TwoMenAreNotDrawnTheSameWay()
    {
        HashSet<WarriorLook> looks = [.. _names.Select(WarriorLook.Of)];

        // A collision is possible in principle; a roster's worth of names colliding is not, and that is
        // the case the screens care about.
        Assert.True(looks.Count >= _names.Length - 1, $"{_names.Length} men gave {looks.Count} faces.");
    }

    /// <summary>
    /// A viewer's name goes on a man; his face stays. Every place that draws him has to agree on it.
    /// </summary>
    [Fact]
    public void AManWhoTakesAnotherNameKeepsHisFace()
    {
        DojoState dojo = new(seed: 3);
        RosterEntry man = dojo.Roster.Recruit("Sasaki");
        WarriorLook came = WarriorLook.Of(man.Warrior);

        Assert.True(dojo.RenameWarrior(man.Id, "Aoi_the_viewer"));
        Assert.True(dojo.RenameWarrior(man.Id, "Goro"));

        Assert.Equal(came, WarriorLook.Of(man.Warrior));
        Assert.Equal(came, WarriorLook.Of(man.Id, RosterModel.Describe(dojo).Single().Face));
        Assert.Equal(came, WarriorLook.Of(man.Id, OfferModel.Candidates(dojo).Single().Face));

        man.Warrior.Honor = 5;
        dojo.AdvanceDay();
        HutSheet hut = TribunalModel.Describe(dojo);
        Assert.Equal("Goro", hut.Called);
        Assert.Equal(came, WarriorLook.Of(man.Id, hut.Face));

        dojo.Roster.Kill(man.Id);
        SeasonEndCard end = SeasonModel.Close(dojo);
        Assert.Equal(["Goro"], end.Dead);
        Assert.Equal(["Sasaki"], end.DeadFaces!);
    }

    [Fact]
    public void ANamelessManStillHasAFace()
    {
        Assert.NotEqual(WarriorLook.Of(new WarriorId(1), null), WarriorLook.Of(new WarriorId(2), null));
    }

    [Fact]
    public void EveryDialLandsWhereTheRigCanDrawIt()
    {
        foreach (string name in _names)
        {
            WarriorLook look = WarriorLook.Of(name);

            Assert.InRange(look.Height, 0.9f, 1.1f);
            Assert.InRange(look.Girth, 0.8f, 1.3f);
            Assert.InRange(look.HeadSize, 0.9f, 1.1f);
            Assert.InRange(look.Shade, -0.15f, 0.15f);
            Assert.InRange(look.Accent, 0, WarriorLook.AccentCount - 1);
            Assert.True(Enum.IsDefined(look.Hair));
            Assert.True(Enum.IsDefined(look.Beard));
        }
    }

    /// <summary>The dials must not agree with each other — one hash driving them all gives one face.</summary>
    [Fact]
    public void TheDialsDoNotMoveTogether()
    {
        WarriorLook[] looks = [.. _names.Select(WarriorLook.Of)];

        Assert.True(looks.Select(l => l.Hair).Distinct().Count() > 1);
        Assert.True(looks.Select(l => l.Beard).Distinct().Count() > 1);
        Assert.True(looks.Select(l => l.Accent).Distinct().Count() > 2);
        Assert.Contains(looks, l => l.Headband);
        Assert.Contains(looks, l => !l.Headband);
    }

    [Fact]
    public void MenOfOneSchoolDoNotShareAFace()
    {
        string[] side = ["Cutthroat", "Cutthroat", "Collector", "Cutthroat"];

        IReadOnlyList<string> faces = WarriorLook.Apart(side);

        Assert.Equal("Cutthroat", faces[0]);
        Assert.Equal(faces, WarriorLook.Apart(side));
        Assert.Equal(4, faces.Select(WarriorLook.Of).Select(look => (look.Hair, look.Beard, look.Headband, look.Scar)).Distinct().Count());
    }
}

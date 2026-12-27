using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>A plate says whose the figure under it is, so it may hide neither a name nor a face.</summary>
public class PlateSpreadTests
{
    private const double Frame = 1 / 60.0;
    private const float Tall = 230f;

    private static PlateAsk Man(int id, float x, float y, float wide = 110) => new(new WarriorId(id), new ScenePoint(x, y), Tall, wide);

    private static IReadOnlyDictionary<WarriorId, ScenePoint> Settle(PlateSpread spread, PlateAsk[] men, int frames = 120)
    {
        IReadOnlyDictionary<WarriorId, ScenePoint> places = spread.Place(men, 335, Frame);
        for (int i = 1; i < frames; i++)
        {
            places = spread.Place(men, 335, Frame);
        }

        return places;
    }

    private static bool Meet(ScenePoint a, float wideA, float highA, ScenePoint b, float wideB, float highB) =>
        MathF.Abs(a.X - b.X) < (wideA + wideB) / 2 && a.Y < b.Y + highB && b.Y < a.Y + highA;

    [Fact]
    public void PlateOfAManAloneIsStraightOverHisHead()
    {
        PlateAsk man = Man(1, 900, 800);

        Assert.Equal(PlateSpread.OverHead(man.Feet, Tall), Settle(new PlateSpread(), [man])[man.Id]);
    }

    /// <summary>The front man's plate sits at the height of the head of the man behind him.</summary>
    [Fact]
    public void PlateGivesWayToTheFaceOfTheManBehind()
    {
        PlateAsk behind = Man(1, 900, 700);
        PlateAsk front = Man(2, 920, 750);
        ScenePoint place = Settle(new PlateSpread(), [behind, front])[front.Id];
        ScenePoint face = new(behind.Feet.X, behind.Feet.Y - Tall);

        Assert.False(Meet(place, front.Wide, PlateSpread.High, face, 40, 45), place.ToString());
    }

    /// <summary>A knot opens again, and a plate left hanging to one side then points at nobody.</summary>
    [Fact]
    public void PlateGoesHomeWhenTheWayIsClear()
    {
        PlateSpread spread = new();
        PlateAsk front = Man(2, 920, 750);
        ScenePoint home = PlateSpread.OverHead(front.Feet, Tall);
        Assert.NotEqual(home, Settle(spread, [Man(1, 900, 700), front])[front.Id]);

        ScenePoint back = Settle(spread, [Man(1, 400, 700), front], 300)[front.Id];
        Assert.Equal(home.X, back.X, 0.5);
        Assert.Equal(home.Y, back.Y, 0.5);
    }

    [Fact]
    public void FaceOfABentManIsLookedForWhereItIs()
    {
        // He stands clear of the plate and leans under it.
        PlateAsk front = Man(2, 920, 750);
        ScenePoint home = PlateSpread.OverHead(front.Feet, Tall);
        PlateAsk bent = Man(1, 780, 700) with { Face = new ScenePoint(home.X, home.Y + 20) };

        Assert.NotEqual(home, Settle(new PlateSpread(), [bent, front])[front.Id]);
    }

    [Fact]
    public void NoTwoPlatesOfAFightOfEightLieOverEachOther()
    {
        PlateAsk[] men =
        [
            Man(1, 700, 620), Man(2, 800, 640), Man(3, 720, 700), Man(4, 830, 720),
            Man(5, 900, 660, 58), Man(6, 940, 700, 58), Man(7, 880, 780, 58), Man(8, 760, 800),
        ];
        IReadOnlyDictionary<WarriorId, ScenePoint> places = Settle(new PlateSpread(), men);

        foreach (PlateAsk a in men)
        {
            foreach (PlateAsk b in men.Where(one => one.Id.Value > a.Id.Value))
            {
                Assert.False(
                    Meet(places[a.Id], a.Wide, PlateSpread.High, places[b.Id], b.Wide, PlateSpread.High), $"{a.Id} and {b.Id}");
            }
        }
    }

    [Fact]
    public void NoPlateIsMovedUpUnderTheCards()
    {
        PlateAsk[] men = [.. Enumerable.Range(1, 6).Select(id => Man(id, 900, 620 + id))];

        Assert.All(Settle(new PlateSpread(), men).Values, place => Assert.True(place.Y >= 335));
    }

    /// <summary>Two men trading a pixel must not send a plate from one side to the other and back.</summary>
    [Fact]
    public void PlateDoesNotHopWhileTheMenSway()
    {
        PlateSpread spread = new();
        ScenePoint last = Settle(spread, [Man(1, 900, 700), Man(2, 900, 750)])[new WarriorId(2)];

        for (int i = 0; i < 120; i++)
        {
            float sway = i % 2 == 0 ? 2 : -2;
            ScenePoint now = spread.Place([Man(1, 900 + sway, 700), Man(2, 900 - sway, 750)], 335, Frame)[new WarriorId(2)];
            Assert.InRange(MathF.Abs(now.X - last.X) + MathF.Abs(now.Y - last.Y), 0, 6);
            last = now;
        }
    }

    /// <summary>A man behind and to the left, his arm and his blade held out across the way of the front man's plate.</summary>
    private static PlateAsk Reaching(float tip = 960) => Man(1, 780, 700) with
    {
        Body = () =>
        [
            new BodyPiece(new ScenePoint(780, 500), new ScenePoint(780, 690), 50),
            new BodyPiece(new ScenePoint(790, 535), new ScenePoint(870, 510), 18),
            new BodyPiece(new ScenePoint(870, 510), new ScenePoint(tip, 480), 12),
        ],
    };

    private static float Covered(ScenePoint place, float wide, PlateAsk man)
    {
        BodyCover cover = new();
        cover.Lay(0, man.Body!());
        cover.Sum(1, 0, 0, 1920, 1080);
        return cover.Under(place.X - (wide / 2), place.Y, wide, PlateSpread.High).Others;
    }

    [Fact]
    public void PlateGivesWayToAnArmAndTheWeaponInIt()
    {
        PlateAsk front = Man(2, 920, 750, 58);
        ScenePoint home = PlateSpread.OverHead(front.Feet, Tall);
        Assert.True(Covered(home, front.Wide, Reaching()) > 0);

        ScenePoint place = Settle(new PlateSpread(), [Reaching(), front])[front.Id];
        // A sliver of a sleeve is not worth a walk; a tenth of the plate is the most of it.
        Assert.InRange(Covered(place, front.Wide, Reaching()), 0, front.Wide * PlateSpread.High / 10);
        Assert.InRange(MathF.Abs(place.X - home.X) + MathF.Abs(place.Y - home.Y), 1, 120);
    }

    /// <summary>A plate that keeps off a body by lying on a face has gained nothing.</summary>
    [Fact]
    public void FaceCountsForMoreThanAnyBody()
    {
        // His whole ground is one body, and the only bare place in it is where the face is.
        ScenePoint face = new(920, 490);
        PlateAsk crowd = Man(1, 780, 700) with
        {
            Face = face,
            Body = () =>
            [
                new BodyPiece(new ScenePoint(500, 500), new ScenePoint(885, 500), 700),
                new BodyPiece(new ScenePoint(955, 500), new ScenePoint(1400, 500), 700),
            ],
        };
        PlateAsk front = Man(2, 920, 750, 58);

        ScenePoint place = Settle(new PlateSpread(), [crowd, front])[front.Id];
        float size = Tall * 0.22f;
        Assert.False(Meet(place, front.Wide, PlateSpread.High, new ScenePoint(face.X, face.Y - (size / 2)), size, size), place.ToString());
    }

    /// <summary>His plate is his: his own arm over his head does not send it away.</summary>
    [Fact]
    public void PlateStaysOverAManWhoLiftsHisOwnWeapon()
    {
        PlateAsk man = Man(1, 900, 800) with { Body = () => [new BodyPiece(new ScenePoint(900, 640), new ScenePoint(900, 480), 14)] };

        Assert.Equal(PlateSpread.OverHead(man.Feet, Tall), Settle(new PlateSpread(), [man])[man.Id]);
    }

    [Fact]
    public void PlateDoesNotRunFromABladeThatSwingsPast()
    {
        PlateSpread spread = new();
        PlateAsk front = Man(2, 920, 750, 58);
        ScenePoint home = Settle(spread, [Reaching(tip: 872), front])[front.Id];

        // A tenth of a second across it, once a second.
        for (int i = 0; i < 300; i++)
        {
            ScenePoint now = spread.Place([Reaching(i % 60 < 6 ? 960 : 872), front], 335, Frame)[front.Id];
            Assert.Equal(home, now);
        }
    }

    [Fact]
    public void NoPlateIsMovedOverTheEndOfTheField()
    {
        PlateAsk[] men = [.. Enumerable.Range(1, 4).Select(id => Man(id, 70, 700 + (id * 20)))];

        Assert.All(Settle(new PlateSpread(), men), place => Assert.True(place.Value.X >= 55 || place.Value.X == 70));
    }

    /// <summary>Going over a whole figure is dear: never many in one frame, and each man a few times a second at any rate.</summary>
    [Theory]
    [InlineData(20)]
    [InlineData(60)]
    [InlineData(400)]
    public void BodiesAreReadInTurnsWhateverTheFrameRate(int rate)
    {
        int[] reads = new int[8];
        PlateAsk[] men =
        [
            .. Enumerable.Range(0, 8).Select(i => Man(i + 1, 600 + (i * 90), 700) with
            {
                Body = () =>
                {
                    reads[i]++;
                    return [];
                },
            }),
        ];
        PlateSpread spread = new();
        int most = 0;

        for (int i = 0; i < rate * 3; i++)
        {
            int before = reads.Sum();
            spread.Place(men, 335, 1.0 / rate);
            most = Math.Max(most, reads.Sum() - before);
        }

        Assert.InRange(most, 1, 2);
        Assert.All(reads, count => Assert.InRange(count, 14, 23));
    }

    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    public void PlateComesToTheSamePlaceAtTheSameTimeAtAnyFrameRate(int rate)
    {
        ScenePoint At(int frames)
        {
            PlateSpread spread = new();
            PlateAsk front = Man(2, 920, 750, 58);
            ScenePoint place = default;
            for (int i = 0; i < frames * 4; i++)
            {
                // The arm comes across after two seconds and stays.
                place = spread.Place([Reaching(i < frames * 2 ? 872 : 960), front], 335, 1.0 / frames)[front.Id];
            }

            return place;
        }

        ScenePoint usual = At(60);
        ScenePoint here = At(rate);
        Assert.Equal(usual.X, here.X, 1.0);
        Assert.Equal(usual.Y, here.Y, 1.0);
    }

    /// <summary>A face does not wait for anybody's turn.</summary>
    [Fact]
    public void FaceThatComesUnderAPlateIsAnsweredInThatFrame()
    {
        PlateSpread spread = new();
        PlateAsk front = Man(2, 920, 750);
        ScenePoint home = Settle(spread, [Man(1, 500, 700), front])[front.Id];

        PlateAsk under = Man(1, 780, 700) with { Face = new ScenePoint(home.X + 20, home.Y + 20) };
        Assert.NotEqual(home, spread.Place([under, front], 335, Frame)[front.Id]);
    }

    /// <summary>One who fell is no longer asked for, and what he covered is free ground again.</summary>
    [Fact]
    public void PlateGoesHomeWhenTheManInItsWayIsDown()
    {
        PlateSpread spread = new();
        PlateAsk front = Man(2, 920, 750, 58);
        ScenePoint home = PlateSpread.OverHead(front.Feet, Tall);
        Assert.NotEqual(home, Settle(spread, [Reaching(), front])[front.Id]);

        ScenePoint back = Settle(spread, [front], 400)[front.Id];
        Assert.Equal(home.X, back.X, 0.5);
        Assert.Equal(home.Y, back.Y, 0.5);
    }
}

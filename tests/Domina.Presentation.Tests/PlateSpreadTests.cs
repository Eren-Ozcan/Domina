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
}

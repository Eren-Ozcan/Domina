using System.Globalization;
using Domina.Core.Dojo;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The province, walked out to: a drawn sheet with the twelve villages pinned on it.
/// </summary>
/// <remarks>
/// <para>
/// The board was a list of tiles, which is the one thing a map is not. It is a sheet of paper the size
/// of the stage now — coast, river and roads drawn on it, the dojo in the middle of it, the villages
/// where they stand, and the two panels the design puts at its feet: what the bounty gate is waiting
/// for, and what a day on the road costs (design canvas → 5c).
/// </para>
/// <para>
/// It is a <b>picture, not a screen the player acts on</b> (GDD open decision #2): nothing on it can
/// be pressed, no journey is planned from it, and a village changes hands on the work taken at the
/// board. What it adds over the list is where those villages are in relation to each other and to the
/// man taking them.
/// </para>
/// <para>
/// The map carries no blood: it is drawn, and the ground is the only place that is not.
/// </para>
/// </remarks>
public sealed partial class ProvinceScreen : DojoScreen
{
    /// <inheritdoc/>
    /// <remarks>
    /// The map is somewhere the player has walked to, out through the gate, so there is no yard behind
    /// it to dim — only the strip, and a way back (design canvas → 7a, 7c).
    /// </remarks>
    protected override bool TakesTheStage => true;

    /// <inheritdoc/>
    protected override Color StageGround => UiKit.Pressed;

    /// <summary>Where each of the twelve villages sits on the sheet, in the design's own coordinates.</summary>
    /// <remarks>
    /// The places are fixed rather than drawn from the seed: a province whose map moved between terms
    /// would teach the player nothing, and the villages' names are fixed in the core for the same
    /// reason. They are laid out around the dojo so that the coast road, the river and the pass each
    /// carry a few of them.
    /// </remarks>
    private static readonly Vector2[] Places =
    [
        new(420, 10), new(800, 10), new(1180, 10),
        new(20, 150), new(20, 370), new(20, 560),
        new(1580, 150), new(1580, 370), new(1580, 560),
        new(420, 565), new(800, 565), new(1180, 565),
    ];

    /// <summary>The sheet the places above are measured on.</summary>
    private static readonly Vector2 DrawnOn = new(1800, 834);

    /// <summary>How far the land is drawn past the sheet, on every side a wide or a tall window can show.</summary>
    private const float Beyond = 1600f;

    /// <summary>How wide a card on the map is allowed to be.</summary>
    private const int CardWidth = 250;

    /// <summary>Where the coast runs behind a headland: off the top of the sheet.</summary>
    private const float Headland = -60f;

    private DojoState _dojo = null!;
    private Control _map = null!;

    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage(
            "the province",
            "Twelve villages, the man taking them, and what a day on the road costs. Nothing here "
            + "can be pressed — a village changes hands on the work you take at the board.");

        Control sheet = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        page.AddChild(sheet);

        // The map is drawn to one size and shrunk whole when the canvas is smaller than that, which is
        // what the large letters do to it: its cards stand at fixed places and would go over the edge.
        _map = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        sheet.AddChild(_map);
        sheet.Resized += () => Fit(sheet);
        Fit(sheet);

        Refresh();
    }

    public override void Refresh()
    {
        Clear(_map);

        DrawSheet();

        ProvinceBoard board = ProvinceModel.Describe(_dojo);

        for (int i = 0; i < board.Settlements.Count && i < Places.Length; i++)
        {
            Pin(board.Settlements[i], Places[i]);
        }

        Dojo();
        Patrons();
        Gate(board);
        Distance();
    }

    /// <summary>The sheet itself: the coast, the river and the roads, drawn once.</summary>
    private void DrawSheet()
    {
        PaperPicture drawn = new(DrawnOn, (pen, _) => PaperMap.Land(pen, DrawnOn, Beyond, Coast, Roads()))
        {
            AnchorRight = 1,
            AnchorBottom = 1,
            ClipContents = false,
        };

        _map.AddChild(drawn);
    }

    /// <summary>How far down the sheet the coast runs, at one place along it.</summary>
    /// <remarks>
    /// The three villages along the top stand on headlands that run off the sheet, with the sea in the bays between.
    /// </remarks>
    private static float Coast(float x)
    {
        float shore = 130f - (x * 40f / 1860f);
        foreach (float left in new[] { Places[0].X, Places[1].X, Places[2].X })
        {
            float outside = Mathf.Max(left - 4 - x, x - (left + CardWidth + 4));
            shore = Mathf.Lerp(Headland, shore, Mathf.SmoothStep(0f, 34f, outside));
        }

        return shore;
    }

    /// <summary>The roads, as the sheet draws them — from the dojo outward.</summary>
    private static Vector2[][] Roads() =>
    [
        [new Vector2(860, 380), new Vector2(560, 300), new Vector2(240, 190)],
        [new Vector2(860, 380), new Vector2(1240, 300), new Vector2(1590, 192)],
        [new Vector2(860, 380), new Vector2(560, 560), new Vector2(240, 620)],
        [new Vector2(860, 380), new Vector2(1240, 560), new Vector2(1590, 626)],
        [new Vector2(860, 380), new Vector2(870, 480), new Vector2(880, 565)],
    ];

    /// <summary>One village, where it stands, with who it pays written under it.</summary>
    private void Pin(SettlementTile tile, Vector2 at)
    {
        VBoxContainer column = new() { Position = at - new Vector2(0, 17) };
        column.AddThemeConstantOverride("separation", -1);
        _map.AddChild(column);

        Color colour = Tint(tile);

        // The village itself stands on the edge of its card, under the flag of whoever it pays.
        column.AddChild(new PaperPicture(new Vector2(CardWidth, 40), (pen, room) =>
            PaperMap.Village(pen, room, colour, held: tile.Held != Allegiance.None, (int)(at.X + at.Y))));

        PanelContainer card = new() { CustomMinimumSize = new Vector2(CardWidth, 0) };
        card.AddThemeStyleboxOverride(
            "panel",
            UiKit.Leaf(
                tile.Pressed ? Colors.White.Lerp(UiKit.Fresh, 0.4f) : UiKit.Fresh,
                line: tile.Pressed ? UiKit.Brick : UiKit.Ink,
                strip: colour,
                shadow: tile.Pressed ? 6 : 4,
                width: tile.Pressed ? 2.6f : 1.4f));
        column.AddChild(card);

        VBoxContainer said = UiKit.Padded(card, 11, 7);
        said.AddThemeConstantOverride("separation", 1);
        said.AddChild(UiKit.OnPaper(tile.Name, UiKit.Ink, UiKit.BodySize + 1, display: true));
        said.AddChild(UiKit.Body(Held(tile), UiKit.Muted, UiKit.NoteSize, wrap: false));

        if (tile.Pressed)
        {
            said.AddChild(UiKit.Note("this is the one he moves on next", UiKit.Brick, wrap: false));
        }
    }

    /// <summary>The dojo itself, in the middle of everything it can reach.</summary>
    private void Dojo()
    {
        VBoxContainer column = new() { Position = new Vector2(790, 288) };
        column.AddThemeConstantOverride("separation", -4);
        _map.AddChild(column);

        column.AddChild(new PaperPicture(new Vector2(250, 96), PaperMap.Compound));

        PanelContainer card = new();
        card.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Ink, Line = UiKit.Ink, Inner = UiKit.OchreLit, Inset = 4, Fibre = 0.08f, Shadow = 5 });
        UiKit.Padded(card, 14, 8).AddChild(
            UiKit.OnNight($"{_dojo.Name} · yours", UiKit.PaperInk, UiKit.HeadSize - 3, display: true));
        column.AddChild(card);
    }

    /// <summary>The three parties the dojo answers to, each where its business is.</summary>
    private void Patrons()
    {
        (Patron Who, string What, Vector2 At)[] parties =
        [
            (Patron.Clerk, "the offer queue", new Vector2(1160, 430)),
            (Patron.Guild, "what the market asks", new Vector2(440, 430)),
            (Patron.Temple, "charms, and the rite", new Vector2(800, 190)),
        ];

        foreach ((Patron who, string what, Vector2 at) in parties)
        {
            StandingTier tier = _dojo.Standing.TierOf(who);
            double worth = _dojo.Standing.Of(who);

            PanelContainer card = new() { Position = at, CustomMinimumSize = new Vector2(CardWidth, 0) };
            card.AddThemeStyleboxOverride("panel", UiKit.Leaf(line: UiKit.Indigo, shadow: 4, width: 1.8f));
            _map.AddChild(card);

            HBoxContainer row = new();
            row.AddThemeConstantOverride("separation", 10);
            UiKit.Padded(card, 10, 7).AddChild(row);
            row.AddChild(new PaperPicture(new Vector2(46, 46), (pen, room) => PaperPictures.PatronMark(pen, room, who))
            {
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            });
            VBoxContainer said = new();
            row.AddChild(said);
            said.AddThemeConstantOverride("separation", 1);
            said.AddChild(UiKit.OnPaper(
                $"{who.ToString()} · {tier.ToString().ToLowerInvariant()}",
                UiKit.Ink,
                UiKit.BodySize,
                display: true));
            said.AddChild(UiKit.Body(what, UiKit.Muted, UiKit.NoteSize, wrap: false));
            said.AddChild(UiKit.Body(
                $"standing {worth.ToString("0", CultureInfo.InvariantCulture)} of 100",
                UiKit.Muted,
                UiKit.NoteSize,
                wrap: false));
        }
    }

    /// <summary>What the bounty gate is still waiting for, counted in heads.</summary>
    private void Gate(ProvinceBoard board)
    {
        int taken = _dojo.Season.HeadsTaken;
        int wanted = _dojo.Season.Tuning.BountyGate;

        PanelContainer panel = new();
        AtTheFoot(panel, 1160);
        panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(line: UiKit.Ink, shadow: 8));
        _map.AddChild(panel);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 20);
        UiKit.Padded(panel, 20, 16).AddChild(row);

        VBoxContainer said = new() { CustomMinimumSize = new Vector2(410, 0) };
        said.AddThemeConstantOverride("separation", 3);
        said.AddChild(UiKit.SectionLabel("The bounty gate"));
        said.AddChild(UiKit.OnPaper(
            $"{taken.ToString(CultureInfo.InvariantCulture)} of "
            + $"{wanted.ToString(CultureInfo.InvariantCulture)} heads taken",
            UiKit.Ink,
            UiKit.HeadSize + 2,
            display: true));
        said.AddChild(UiKit.Note(
            taken >= wanted
                ? "The gate is open; the last night will be called when the term runs out."
                : "The term closes without a last night unless the rest are brought in."));
        row.AddChild(said);

        // The heads as tags on a cord: an inked one is taken, a bare one is still on its owner.
        HBoxContainer heads = new() { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        heads.AddThemeConstantOverride("separation", 4);
        row.AddChild(heads);

        for (int i = 0; i < wanted; i++)
        {
            bool cut = i < taken;
            heads.AddChild(new PaperPicture(new Vector2(46, 62), (pen, room) => PaperMap.Tag(pen, room, cut)));
        }

        _ = board;
    }

    /// <summary>What a day on the road costs, in the stores it actually takes.</summary>
    private void Distance()
    {
        Resources draw = _dojo.DailyDraw();
        Resources purse = _dojo.Resources;

        PanelContainer panel = new();
        AtTheFoot(panel, 20);
        panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(line: UiKit.Ink, shadow: 8));
        _map.AddChild(panel);

        // Two columns and not one: the map's lowest villages leave this panel a band to stand in, and
        // stacked it ran off the foot of the window with the figures on it.
        HBoxContainer halves = new();
        halves.AddThemeConstantOverride("separation", 32);
        UiKit.Padded(panel, 20, 14).AddChild(halves);

        VBoxContainer told = new() { CustomMinimumSize = new Vector2(430, 0) };
        told.AddThemeConstantOverride("separation", 6);
        halves.AddChild(told);

        VBoxContainer said = new() { CustomMinimumSize = new Vector2(360, 0) };
        said.AddThemeConstantOverride("separation", 6);
        halves.AddChild(said);

        told.AddChild(UiKit.SectionLabel("What distance costs"));
        told.AddChild(UiKit.Body(
            $"A day away is {draw.Food.ToString(CultureInfo.InvariantCulture)} rice and "
            + $"{draw.Water.ToString(CultureInfo.InvariantCulture)} water whether anything happens on "
            + "it or not, and the wages are owed either way."));

        said.AddChild(Reading("Rice at the present drain", Days(purse.Food, draw.Food)));
        said.AddChild(Reading("Water", Days(purse.Water, draw.Water)));
        said.AddChild(Reading(
            "The rival moves again",
            ProvinceModel.Describe(_dojo).UnderRaid
                ? "he is at the gate"
                : $"in {Words.Days(ProvinceModel.Describe(_dojo).DaysToMove)}"));
    }

    /// <summary>Prints the map as large as it was drawn, or as large as the sheet under it can hold.</summary>
    private void Fit(Control sheet)
    {
        if (sheet.Size.X <= 0 || sheet.Size.Y <= 0)
        {
            return;
        }

        float scale = Math.Min(1f, Math.Min(sheet.Size.X / DrawnOn.X, sheet.Size.Y / DrawnOn.Y));
        _map.Scale = new Vector2(scale, scale);
        _map.Size = new Vector2(DrawnOn.X, sheet.Size.Y / scale);
        _map.Position = new Vector2((sheet.Size.X - (DrawnOn.X * scale)) / 2, 0);
    }

    /// <summary>Stands a panel on the foot of the map, however tall the window is.</summary>
    private static void AtTheFoot(Control panel, float left)
    {
        panel.AnchorTop = 1;
        panel.AnchorBottom = 1;
        panel.OffsetLeft = left;
        panel.OffsetTop = -14;
        panel.OffsetBottom = -14;
        panel.GrowVertical = Control.GrowDirection.Begin;
    }

    /// <summary>A line with its figure set against the right edge.</summary>
    private static Control Reading(string what, string figure) => UiKit.Reading(what, figure);

    private static string Days(int stock, int draw) =>
        draw <= 0
            ? "nothing drawn"
            : Words.Days(stock / draw);

    /// <summary>Who the village pays, in one short line that fits a card on a map.</summary>
    private static string Held(SettlementTile tile) => tile.Held switch
    {
        Allegiance.Yours => "speaks for you",
        Allegiance.His => $"pays him · {Count(tile)}",
        _ => $"pays nobody · {Count(tile)}",
    };

    /// <summary>How far the dojo has got with winning it over.</summary>
    private static string Count(SettlementTile tile) =>
        $"{tile.Contracts.ToString(CultureInfo.InvariantCulture)} of "
        + Words.Count(tile.ContractsNeeded, "contract");

    /// <summary>Whose the village is, read at a glance.</summary>
    private static Color Tint(SettlementTile tile) => tile.Held switch
    {
        Allegiance.Yours => UiKit.Indigo,
        Allegiance.His => UiKit.Brick,
        _ => UiKit.Muted,
    };
}

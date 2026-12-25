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
        new(20, 140), new(20, 336), new(20, 528),
        new(1580, 140), new(1580, 336), new(1580, 528),
        new(420, 528), new(800, 528), new(1180, 528),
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
            "Pale villages speak for you, black ones pay him, the rest pay nobody; a filled mark is one push of his. "
            + "Nothing here is pressed: the board's work moves them.");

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
        [new Vector2(860, 380), new Vector2(560, 545), new Vector2(240, 588)],
        [new Vector2(860, 380), new Vector2(1240, 545), new Vector2(1590, 594)],
        [new Vector2(860, 380), new Vector2(870, 480), new Vector2(880, 540)],
    ];

    /// <summary>One village, where it stands, with who it pays written under it.</summary>
    /// <remarks>
    /// Whose it is can be told from across the map by the value of its card alone: pale for the dojo's, black for
    /// his, the dun of old paper for one that pays nobody. The flag over it and the words on it say the same.
    /// </remarks>
    private void Pin(SettlementTile tile, Vector2 at)
    {
        const int Roofs = 46;
        VBoxContainer column = new() { Position = at - new Vector2(0, Roofs - 23) };
        column.AddThemeConstantOverride("separation", -1);
        _map.AddChild(column);

        // The village itself stands on the edge of its card, under the flag of whoever it pays.
        column.AddChild(new PaperPicture(new Vector2(CardWidth, Roofs), (pen, room) =>
            PaperMap.Village(pen, room, tile.Held, (int)(at.X + at.Y))));

        bool his = tile.Held == Allegiance.His;
        PanelContainer card = new() { CustomMinimumSize = new Vector2(CardWidth, 0) };
        card.AddThemeStyleboxOverride("panel", CardOf(tile));
        column.AddChild(card);

        VBoxContainer rows = new();
        rows.AddThemeConstantOverride("separation", 0);
        card.AddChild(rows);

        VBoxContainer said = UiKit.Padded(rows, 13, 6);
        said.AddThemeConstantOverride("separation", 0);

        HBoxContainer head = new();
        head.AddThemeConstantOverride("separation", 8);
        said.AddChild(head);
        Label name = UiKit.OnPaper(tile.Name, his ? UiKit.PaperInk : UiKit.Ink, UiKit.BodySize + 1, display: true);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(name);

        // What already pays him is not pressed again, so it is given no marks to fill.
        if (!his)
        {
            head.AddChild(new PaperPicture(new Vector2(20 * tile.WarningLevels, 20), (pen, room) =>
                PaperMap.Pushes(pen, room, tile.Warning, tile.WarningLevels, onNight: false))
            {
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            });
        }

        said.AddChild(UiKit.Body(ProvinceModel.Held(tile), his ? UiKit.NightUnit : UiKit.Muted, UiKit.NoteSize, wrap: false));

        if (ProvinceModel.Pressure(tile) is not string pressure)
        {
            return;
        }

        if (!tile.Pressed)
        {
            said.AddChild(UiKit.Note(pressure, UiKit.Brick, wrap: false));
            return;
        }

        // The one he comes for next has a band of its own across the foot of its card.
        PanelContainer band = new();
        band.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Brick, Fibre = 0.10f }.Room(13, 3));
        band.AddChild(UiKit.OnNight(pressure, UiKit.PaperInk, UiKit.NoteSize));
        rows.AddChild(band);
    }

    /// <summary>The paper a village is written on.</summary>
    private static PaperBox CardOf(SettlementTile tile) => tile.Held switch
    {
        Allegiance.His => UiKit.NightSlip(solid: 1, shadow: 5, strip: UiKit.BrickLit),
        Allegiance.Yours => UiKit.Leaf(Colors.White.Lerp(UiKit.Fresh, 0.5f), line: UiKit.Ink, strip: UiKit.Indigo, shadow: 5, width: tile.Pressed ? 3 : 2),
        _ => UiKit.Leaf(UiKit.Pressed, line: UiKit.Ink, shadow: 5, width: tile.Pressed ? 3 : 1.4f),
    };

    /// <summary>The dojo itself, in the middle of everything it can reach.</summary>
    private void Dojo()
    {
        VBoxContainer column = new() { Position = new Vector2(790, 288) };
        column.AddThemeConstantOverride("separation", -4);
        _map.AddChild(column);

        column.AddChild(new PaperPicture(new Vector2(250, 96), PaperMap.Compound));

        PanelContainer card = new();
        card.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Indigo, Line = UiKit.Ink, Inner = UiKit.PaperInk, Inset = 4, Fibre = 0.08f, Shadow = 5 });
        UiKit.Padded(card, 14, 8).AddChild(
            UiKit.OnNight($"{_dojo.Name} · yours", UiKit.PaperInk, UiKit.HeadSize - 3, display: true));
        column.AddChild(card);
    }

    /// <summary>The three parties the dojo answers to, each where its business is.</summary>
    private void Patrons()
    {
        (Patron Who, string What, Vector2 At)[] parties =
        [
            (Patron.Clerk, "the offer queue", new Vector2(1160, 396)),
            (Patron.Guild, "what the market asks", new Vector2(440, 396)),
            (Patron.Temple, "charms, and the rite", new Vector2(800, 190)),
        ];

        foreach ((Patron who, string what, Vector2 at) in parties)
        {
            StandingTier tier = _dojo.Standing.TierOf(who);
            double worth = _dojo.Standing.Of(who);

            PanelContainer card = new() { Position = at, CustomMinimumSize = new Vector2(CardWidth, 0) };
            card.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Surface, Line = UiKit.Ink, Inner = UiKit.Ink, Inset = 4, Width = 1.6f, Fibre = 0.20f, Shadow = 5 });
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
}

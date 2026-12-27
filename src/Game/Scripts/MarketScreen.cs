using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The market screen: the candidates, their stats, the talent band and the price (GDD §10).
/// </summary>
/// <remarks>
/// <para>
/// What it says and the order of the rows are decided by <see cref="MarketModel"/> (engine-free,
/// tested); the job here is building the nodes and printing the text. A purchase goes through
/// <see cref="Quartermaster"/> — that is the side that deducts the price and writes the candidate onto the roster.
/// </para>
/// <para>
/// The candidate's stats are printed side by side with <b>the roster's best</b>: the market's real
/// question is not "is this candidate good" but "is he better than what I have". A number standing
/// alone does not answer that.
/// </para>
/// </remarks>
public sealed partial class MarketScreen : DojoScreen
{
    /// <inheritdoc/>
    protected override string SheetTitle => "the cart";

    /// <inheritdoc/>
    protected override string SheetLine =>
        "Who the cart brought, what he is asking, and what he would be worth on a road. It is gone when the season moves on.";

    /// <summary>
    /// Asks the chat for a name for a man who has just been bought; it gives back the name he now has, or
    /// <c>null</c> when he keeps his own.
    /// </summary>
    public Func<WarriorId, string?>? Named { get; set; }

    /// <summary>Strikes a viewer's name off a man and gives back the one he goes by now.</summary>
    public Func<WarriorId, string?>? Struck { get; set; }

    /// <summary>The man just named after a viewer, while the sheet still says so.</summary>
    private WarriorId? _fresh;
    private Button _strike = null!;

    private DojoState _dojo = null!;
    private VBoxContainer _list = null!;
    private Label _summary = null!;
    private Label _name = null!;
    private Label _talent = null!;
    private Label _price = null!;
    private Control _asked = null!;
    private Label _standing = null!;
    private GridContainer _against = null!;
    private WarriorPortrait _face = null!;
    private Button _buyButton = null!;
    private Label _notice = null!;
    private Label _sakeLabel = null!;
    private readonly List<(int Measures, Button Button)> _sakeButtons = [];
    private int? _selected;

    /// <summary>Builds the screen and prints the stall.</summary>
    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage();
        if (GameSettings.LargeText)
        {
            page.AddThemeConstantOverride("separation", 7);
        }

        _summary = new Label();
        page.AddChild(_summary);

        // The cart, the man on it, and what else is sold there. The man has the middle and most of the width:
        // he is what the sheet is open for.
        HBoxContainer split = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        split.AddThemeConstantOverride("separation", 12);
        page.AddChild(split);

        ScrollContainer scroll = new()
        {
            CustomMinimumSize = new Vector2(430, 0),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        split.AddChild(scroll);

        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(_list);
        PaperFold.On(scroll, UiKit.Mount);

        BuildMan(split);
        BuildSake(split);

        Refresh();
    }

    /// <summary>The man under the hand: his face, his price, his figures against the best the dojo has.</summary>
    private void BuildMan(Control split)
    {
        VBoxContainer panel = UiKit.Section(split, "The man on the cart", fill: true, ratio: 2.6f);

        // The candidate stands beside his own numbers. His look is keyed on his name, so the man weighed
        // at the stall is the man who walks into the yard when he is bought — the face does not change
        // at the moment of the purchase, which is the moment the player is looking at him.
        HBoxContainer weighed = new();
        weighed.AddThemeConstantOverride("separation", 16);
        panel.AddChild(weighed);

        _face = new WarriorPortrait(PortraitCrop.Bust, new Vector2(196, 216));
        weighed.AddChild(_face);

        VBoxContainer named = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        named.AddThemeConstantOverride("separation", 4);
        weighed.AddChild(named);

        _name = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.TitleSize, display: true);
        _name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        named.AddChild(_name);
        HBoxContainer asked = new();
        asked.AddThemeConstantOverride("separation", 8);
        asked.AddChild(ItemArtIcon.Of(ItemArtKind.Gold, ItemArtIcon.PurseSize, plate: false));
        _price = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.FigureSize, display: true);
        asked.AddChild(_price);
        _asked = asked;
        named.AddChild(asked);
        _talent = UiKit.Body();
        named.AddChild(_talent);
        _standing = UiKit.Body();
        named.AddChild(_standing);

        // The act stands by the name and over the table: under it, the large letters pushed it off the paper.
        _notice = UiKit.Body(string.Empty, WarningColor);
        named.AddChild(_notice);

        _strike = UiKit.Strike(Strike);
        _strike.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _strike.Visible = false;
        named.AddChild(UiKit.Explains(_strike, Chalk, UiKit.StrikeClause));

        _buyButton = UiKit.Act(new Button { Text = "Buy", SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        _buyButton.CustomMinimumSize = new Vector2(210, 0);
        _buyButton.Pressed += Guarded(_dojo, Buy);
        weighed.AddChild(_buyButton);

        panel.AddChild(UiKit.Rule());
        _against = new GridContainer { Columns = 5, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _against.AddThemeConstantOverride("h_separation", 20);
        _against.AddThemeConstantOverride("v_separation", GameSettings.LargeText ? 0 : 14);
        panel.AddChild(_against);
    }

    /// <summary>
    /// Sake is the one stock the day's bill never buys for the dojo (docs/GDD.md §3, #14), so it is the one
    /// stock that needs a button: it sits in the store until the player calls a feast.
    /// </summary>
    private void BuildSake(Control split)
    {
        VBoxContainer side = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        side.AddThemeConstantOverride("separation", 14);
        split.AddChild(side);
        VBoxContainer panel = UiKit.Section(side, "Sake");

        // Under it, the cart itself as it stands in the yard.
        side.AddChild(YardScreen.Mounted(
            new Rect2(1404, 590, 370, 290),
            (SceneryBlock.Once("Cart", YardArt.Cart), new Vector2(1424, 618))));
        ItemArtIcon flask = ItemArtIcon.Of(ItemArtKind.Sake, ItemArtIcon.FlaskPlate);
        flask.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        panel.AddChild(flask);
        _sakeLabel = UiKit.Body();
        panel.AddChild(_sakeLabel);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(row);

        foreach (int measures in (int[])[1, 5])
        {
            int wanted = measures;
            Button button = new() { Text = $"Buy {wanted}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _sakeButtons.Add((wanted, button));
            button.Pressed += Guarded(_dojo, () =>
            {
                if (_dojo.BuySake(wanted) > 0)
                {
                    Persist();
                }

                Refresh();
            });

            row.AddChild(button);
        }
    }

    /// <summary>Reprints the stall and the selected candidate's detail.</summary>
    public override void Refresh()
    {
        Clear(_list);

        IReadOnlyList<MarketRow> rows = MarketModel.Describe(_dojo);
        if (_selected is null && rows.Count > 0)
        {
            _selected = rows[0].Index;
        }

        foreach (MarketRow row in rows)
        {
            // The same card the roster and the party list print. A candidate was a line of text with a
            // price on it, which is the one screen in the game where the player is choosing a <b>man</b>
            // — and the face he is weighing at the stall is the face that walks into the yard, because
            // the look is keyed on the name (see WarriorLook).
            Button button = UiKit.UnitButton(
                row.Name,
                BandName(row.Band),
                Worth(row.Band),
                RowText(row),
                bar: RowColor(row),
                selected: row.Index == _selected,
                nameColor: row.Bought ? MutedColor : null);

            int index = row.Index;
            button.Pressed += Guarded(_dojo, () =>
            {
                _selected = index;
                Refresh();
            });

            _list.AddChild(button);
        }

        MarketSummary summary = MarketModel.Summarize(_dojo);
        _summary.Text =
            $"{Words.Count(summary.Candidates, "man", "men")} on the cart"
            + (summary.Bought > 0 ? $"  ·  {summary.Bought} bought today" : string.Empty)
            + $"  ·  {summary.Affordable} you could buy today"
            + $"  ·  {summary.Roster} of {summary.Capacity} beds taken"
            + $"  ·  the cart changes in {Words.Days(summary.DaysToRefresh)}";

        _sakeLabel.Text =
            $"{_dojo.Resources.Sake} in the store. {_dojo.Economy.SakePrice} gold a measure. It is drunk at a feast.";

        foreach ((int _, Button button) in _sakeButtons)
        {
            // Five are asked for and as many as the purse covers are bought, so one is enough to open both.
            Shut(button, _dojo.Resources.Gold >= _dojo.Economy.SakePrice ? null : "The purse does not cover a single measure.");
        }

        ShowDetail(rows.FirstOrDefault(r => r.Index == _selected));
    }

    private void ShowDetail(MarketRow row)
    {
        Clear(_against);

        if (row.Name is null)
        {
            _name.Text = "Nobody at the stall today.";
            _asked.Visible = false;
            _talent.Text = string.Empty;
            _standing.Text = string.Empty;
            _face.Clear();
            Shut(_buyButton, "There is nobody on the cart.");
            _notice.Text = string.Empty;
            return;
        }

        RosterEntry? best = MarketModel.BestLiving(_dojo);

        _face.Print(default, row.Name);
        _name.Text = row.Name;
        _asked.Visible = true;
        _price.Text = $"{row.Price} gold";
        _price.AddThemeColorOverride("font_color", row.Affordable || row.Bought ? UiKit.Ink : UiKit.Warning);
        _talent.Text = $"{BandName(row.Band)} talent, which multiplies what training gains";
        _standing.Text = best is null
            ? "The roster is empty. There is nobody to hold him against."
            : row.BetterInRoster == 0
                ? "Nobody on the roster is better."
                : row.BetterInRoster == 1
                    ? "One man on the roster is better."
                    : $"{Words.Men(row.BetterInRoster)} on the roster are better.";

        Compare(MarketModel.Against(row.Stats, best?.Warrior.BaseStats), best?.Name);

        // Two things keep a man on the cart and the row knows only that one of them does, so each is
        // asked for by name: a purse that covers him said "-1132 gold missing" when the beds were full.
        int missing = row.Price - _dojo.Resources.Gold;
        string? because = row.Bought
            ? "He is already on the roster."
            : !_dojo.HasRoomForAnother
                ? "The quarters are full: there is no mat for him."
                : missing > 0
                    ? $"The purse is short: {missing} gold missing."
                    : null;
        Shut(_buyButton, because);
        _buyButton.Text = row.Bought ? "Bought" : $"Buy ({row.Price} gold)";
        _notice.Text = row.Bought ? string.Empty : because ?? string.Empty;
    }

    /// <summary>
    /// Buys the selected candidate.
    /// </summary>
    /// <remarks>
    /// The purchase goes through <see cref="DojoState.HireRecruit"/>: the side that records the bought candidate
    /// and the side that stops the same man being sold twice is the core. With the screen keeping its
    /// own mark, reloading the save and buying the same candidate again would stay open.
    /// </remarks>
    private void Buy()
    {
        if (_selected is not int index)
        {
            return;
        }

        if (_dojo.HireRecruit(index) is not RosterEntry hired)
        {
            _notice.Text = "This candidate cannot be bought now.";
            return;
        }

        string? viewer = Named?.Invoke(hired.Id);
        _fresh = viewer is null ? null : hired.Id;
        Persist();
        Refresh();

        if (viewer is not null)
        {
            _notice.Text = $"He goes by {viewer} now, after a viewer in the chat. The roster can call him something else.";
        }

        _strike.Visible = _fresh is not null;
    }

    private void Strike()
    {
        if (_fresh is WarriorId man && Struck?.Invoke(man) is string now)
        {
            _notice.Text = $"He goes by {now} now.";
        }

        _fresh = null;
        _strike.Visible = false;
    }

    /// <summary>The table: each stat, his figure, the best man's, and the difference between the two.</summary>
    /// <remarks>
    /// The figures stand on their right edges, so tens are under tens. A run of "111 (130)" has to be read;
    /// a column is only looked down.
    /// </remarks>
    private void Compare(IReadOnlyList<StatAgainst> lines, string? best)
    {
        _against.AddChild(new Control());
        _against.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _against.AddChild(Cell("he has", UiKit.Muted, UiKit.NoteSize));
        _against.AddChild(Cell(best is null ? string.Empty : "your best has", UiKit.Muted, UiKit.NoteSize));
        _against.AddChild(Cell(best is null ? string.Empty : "difference", UiKit.Muted, UiKit.NoteSize));

        foreach (StatAgainst line in lines)
        {
            Label name = UiKit.Body(line.Name, UiKit.Ink, UiKit.BodySize, wrap: false);
            _against.AddChild(name);

            // His run, with the best man's mark across it. Health and wind go past a hundred and the rest do not.
            double most = line.Stat is MarketStat.Health or MarketStat.Stamina ? 180 : 100;
            _against.AddChild(ItemArtGauge.Of(line.His / most, UiKit.Muted, mark: line.Best is int held ? held / most : -1));
            _against.AddChild(Cell(Figure(line.His), UiKit.Ink, UiKit.BodySize + 1));
            _against.AddChild(Cell(line.Best is int other ? Figure(other) : string.Empty, UiKit.Muted, UiKit.BodySize + 1));
            _against.AddChild(Cell(
                line.Told,
                line.Difference switch
                {
                    > 0 => UiKit.Good,
                    < 0 => UiKit.Brick,
                    _ => UiKit.Muted,
                },
                UiKit.BodySize + 1));
        }

        if (best is not null)
        {
            _standing.Text += $" The best you have is {best}.";
        }
    }

    private static Label Cell(string text, Color colour, int size)
    {
        Label cell = UiKit.Body(text, colour, size, wrap: false);
        cell.HorizontalAlignment = HorizontalAlignment.Right;
        cell.CustomMinimumSize = new Vector2(text.Length > 6 ? 0 : 64, 0);
        return cell;
    }

    private static string Figure(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The line under a candidate's bar. His name is the card's heading, so it is not repeated.</summary>
    private string RowText(MarketRow row) => row.Bought
        ? "Bought — he is on the roster"
        : $"{row.Price} gold" + (row.Price > _dojo.Resources.Gold ? "  ·  more than the purse holds" : string.Empty);

    /// <summary>
    /// The bar on a candidate's card: his talent, which is the only thing about him that cannot be
    /// trained into him later.
    /// </summary>
    /// <remarks>
    /// The stall's cards carry a bar because every other card in the game does, and an empty one would
    /// read as a man with nothing left. What it cannot carry is his spirits — a man nobody owns has
    /// none — so it carries the number the whole purchase turns on instead.
    /// </remarks>
    private static double Worth(TalentBand band) => band switch
    {
        TalentBand.Dull => 0.25,
        TalentBand.Fair => 0.5,
        TalentBand.Promising => 0.75,
        _ => 1.0,
    };

    private static Color RowColor(MarketRow row)
    {
        if (row.Bought)
        {
            return GoodColor;
        }

        return row.Affordable ? InkColor : MutedColor;
    }

    private static string BandName(TalentBand band) => MarketModel.NameOf(band);
}

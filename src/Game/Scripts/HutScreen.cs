using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The hut at dusk: who is lying inside it, and who has been called to stand in front of it.
/// </summary>
/// <remarks>
/// <para>
/// When a man is called the whole yard is standing in it, so the screen takes the stage rather than
/// opening as a sheet: there is no going about the yard's business while a man waits on the mat
/// (design canvas → 6f).
/// </para>
/// <para>
/// The ends are printed, not pressed. GDD §6 gives the verdict to the crowd — with the artificial
/// crowd standing in when nobody is watching — so what this screen owes the player is what each end
/// would cost him, and the one act on it is to send the yard to bed.
/// </para>
/// </remarks>
public sealed partial class HutScreen : DojoScreen
{
    /// <inheritdoc/>
    /// <remarks>
    /// With nobody called the hut is only the infirmary, and that is a slip of paper over the yard like any
    /// other thing that is read and put away.
    /// </remarks>
    protected override bool TakesTheStage => _called;

    /// <inheritdoc/>
    protected override bool Snug => true;

    /// <summary>New straw, pale enough to print a name on.</summary>
    private static readonly Color Mat = new(0.898f, 0.867f, 0.733f);

    private DojoState _dojo = null!;
    private VBoxContainer _page = null!;
    private bool _called;

    /// <summary>What the crowd has said, reprinted as it speaks.</summary>
    private Label? _tally;

    /// <summary>
    /// How far the chat has got with the man, and how long its vote has been open. While it is open its viewers
    /// are told how to speak, and the player how to end it.
    /// </summary>
    public Func<(ChatVoteStage Stage, TimeSpan Ran)>? Vote { get; init; }

    /// <summary>Ends the chat's vote.</summary>
    public Action? EndsVote { get; init; }

    private (ChatVoteStage Stage, TimeSpan Ran) Asked => Vote?.Invoke() ?? default;

    /// <summary>What ending the vote would do; it changes with the first voice.</summary>
    private Label? _ending;

    /// <summary>What the page was built with; everything after it is reprinted.</summary>
    private int _kept;

    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;
        Lay(TribunalModel.Describe(dojo));
        Refresh();
    }

    private void Lay(HutSheet sheet)
    {
        _called = sheet.Called is not null;
        _page = BuildPage(
            "the hut",
            "The lit window and the man on the mat. Nothing is named out here — the hut is what it is.");
        _kept = _page.GetChildCount();
    }

    public override void Refresh()
    {
        (ChatVoteStage stage, TimeSpan ran) = Asked;
        HutSheet sheet = TribunalModel.Describe(_dojo, stage, ran);

        // A day can turn while the hut is open. A man called on that dawn takes the whole stage, and once
        // he has been answered the hut is a slip of paper again.
        if (_called != sheet.Called is not null)
        {
            Control old = Page;
            RemoveChild(old);
            old.QueueFree();
            Lay(sheet);
        }

        while (_page.GetChildCount() > _kept)
        {
            Node last = _page.GetChild(_page.GetChildCount() - 1);
            _page.RemoveChild(last);
            last.QueueFree();
        }

        if (sheet.Called is string called)
        {
            Called(called, sheet);
        }
        else
        {
            // The hut itself on the left, seen from the yard, and what is said of it beside it.
            HBoxContainer sides = new();
            sides.AddThemeConstantOverride("separation", 22);
            _page.AddChild(sides);

            PanelContainer plate = new();
            plate.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Fresh, line: UiKit.Ink, shadow: 6).Room(8, 8));
            sides.AddChild(plate);
            plate.AddChild(Seen(sheet.Abed.Count));

            VBoxContainer told = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            told.AddThemeConstantOverride("separation", 16);
            sides.AddChild(told);

            VBoxContainer quiet = UiKit.Section(told, "Nobody is called tonight");
            quiet.AddChild(UiKit.Body(
                "A man stands here when his honour has fallen far enough that the yard will not let it "
                + "pass. Until then the hut is the infirmary and nothing else."));
            Abed(told, sheet, fill: true);
            return;
        }

        Abed(_page, sheet);
    }

    /// <summary>Prints what the crowd has said again, and leaves the rest of the page and the hand alone.</summary>
    public void Recount()
    {
        if (_tally is Label tally && IsInstanceValid(tally))
        {
            (ChatVoteStage stage, TimeSpan ran) = Asked;
            tally.Text = TribunalModel.Describe(_dojo, stage, ran).Tally;
        }

        if (_ending is Label ending && IsInstanceValid(ending) && _dojo.Tribunal.Standing is Summons called)
        {
            ending.Text = TribunalModel.Ending(called.Tally);
        }
    }

    /// <summary>The man standing, his record, what the crowd has said, and the two ends.</summary>
    private void Called(string name, HutSheet sheet)
    {
        // He stands at the left of the stage under the hut's own lantern, and everything said of him is
        // read from his side.
        HBoxContainer ground = new();
        ground.AddThemeConstantOverride("separation", 28);
        _page.AddChild(ground);
        ground.AddChild(Standing(sheet.Face ?? name, _dojo.Tribunal.Standing is Summons summoned ? _dojo.Roster.Find(summoned.Warrior)?.Warrior : null));

        VBoxContainer beside = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        beside.AddThemeConstantOverride("separation", 9);
        ground.AddChild(beside);

        VBoxContainer called = new();
        called.AddThemeConstantOverride("separation", 2);
        beside.AddChild(called);

        called.AddChild(UiKit.SectionLabel("Called at dusk, in front of everyone", onNight: true));

        // His record beside his name and not under it: with the vote open and every other man abed the page is full.
        HBoxContainer line = new();
        line.AddThemeConstantOverride("separation", 20);
        called.AddChild(line);
        line.AddChild(UiKit.OnNight(name, UiKit.PaperInk, UiKit.DisplaySize, display: true));
        Label record = UiKit.Body(sheet.Record, UiKit.NightMuted, UiKit.NoteSize + 2);
        record.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        record.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        line.AddChild(record);

        PanelContainer said = new();
        said.AddThemeStyleboxOverride("panel", UiKit.NightSlip());
        beside.AddChild(said);
        VBoxContainer heard = UiKit.Padded(said, 18, 10);

        // Room for the band round the button, which otherwise lies on the line above it.
        heard.AddThemeConstantOverride("separation", 11);
        ChatVoteStage stage = Asked.Stage;
        _tally = UiKit.Body(
            sheet.Tally, UiKit.PaperInk, stage == ChatVoteStage.NotAsked ? UiKit.NoteSize + 2 : UiKit.HeadSize);
        heard.AddChild(_tally);

        if (stage == ChatVoteStage.Open)
        {
            heard.AddChild(UiKit.Body(
                "Viewers say it with !bushi or !ronin, once each. There is no time limit: the day waits until you end the vote.",
                UiKit.NightMuted,
                UiKit.NoteSize + 2));

            HBoxContainer act = new();
            act.AddThemeConstantOverride("separation", 18);
            heard.AddChild(act);
            Button end = new() { Text = TribunalModel.EndVote };
            end.Pressed += () => EndsVote?.Invoke();
            act.AddChild(UiKit.Act(end));
            _ending = UiKit.Body(
                TribunalModel.Ending(_dojo.Tribunal.Standing!.Tally), UiKit.NightMuted, UiKit.NoteSize + 2);
            _ending.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _ending.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            act.AddChild(_ending);
        }

        // Said before the two ends and not after them: read last, it came to a player who had already tried
        // to press one.
        beside.AddChild(UiKit.Body(
            TribunalModel.WhoDecides,
            UiKit.NightMuted,
            UiKit.NoteSize));

        HBoxContainer ends = new();
        ends.AddThemeConstantOverride("separation", 12);
        MarginContainer clear = new();
        clear.AddThemeConstantOverride("margin_top", 8);
        clear.AddChild(ends);
        beside.AddChild(clear);

        foreach (TribunalEnd end in sheet.Ends)
        {
            ends.AddChild(End(end, sheet.Face ?? name));
        }
    }

    /// <summary>The hut as it stands in the yard, cut out of the same scenery, with the men abed against its window.</summary>
    private static Control Seen(int abed) => YardScreen.Print(
        new Vector2(480, 330),
        new Rect2(-20, 352, 428, 306),
        (SceneryBlock.Once(("Hut", Math.Min(abed, 2)), () => YardArt.Hut(abed)), new Vector2(44, 352)));

    /// <summary>The man himself, whole, under the lantern on the threshold.</summary>
    private static PanelContainer Standing(string man, Warrior? himself)
    {
        PanelContainer plate = new() { CustomMinimumSize = new Vector2(380, 500) };
        plate.AddThemeStyleboxOverride("panel", UiKit.NightSlip(new Color(UiKit.OchreLit, 0.55f)).Room(7, 7));
        plate.AddChild(new PaperPicture(Vector2.Zero, (pen, room) =>
        {
            float w = room.X;
            float h = room.Y;
            pen.Bokashi(UiKit.Night, new Color(0.30f, 0.21f, 0.13f), 0, 0, w, h * 0.86f, 8);
            for (int i = 0; i <= 6; i++)
            {
                float x = w * i / 6;
                pen.Line(new Color(UiKit.Night, 0.8f), i % 3 == 0 ? 5 : 2, x, h * 0.12f, x, h * 0.86f, 0.2f);
            }

            pen.Block(PaperPictures.Timber, UiKit.Ink, 2.4f, new(0, h * 0.07f), new(w, h * 0.07f), new(w, h * 0.13f), new(0, h * 0.13f));
            pen.Bokashi(new Color(0.45f, 0.36f, 0.22f), new Color(0.29f, 0.23f, 0.14f), 0, h * 0.86f, w, h * 0.14f, 3);
            pen.Disc(new Color(PaperPictures.Lamp, 0.30f), new Vector2(w * 0.5f, h * 0.935f), w * 0.34f, 0.12f);
            pen.Line(UiKit.Ink, 2, w * 0.80f, h * 0.13f, w * 0.80f, h * 0.18f, 0.1f);
            PaperPictures.Lantern(pen, new Vector2(w * 0.80f, h * 0.18f), h * 0.17f, lit: true);
        }));

        MarginContainer foot = new();
        foot.AddThemeConstantOverride("margin_top", 70);
        plate.AddChild(foot);
        WarriorPortrait whole = new(PortraitCrop.Full, new Vector2(340, 400), framed: false, ground: false)
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        whole.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        if (himself is null)
        {
            whole.Print(default, man);
        }
        else
        {
            whole.Print(default, man, FightArt.LostBy(himself), kit: WarriorKit.Of(himself), weapon: himself.UsableWeapon.Name);
        }

        foot.AddChild(whole);
        return plate;
    }

    /// <summary>One end: paper when the man lives, cut out of the night when he does not.</summary>
    private static Control End(TribunalEnd end, string man)
    {
        PanelContainer card = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride(
            "panel",
            end.Irreversible
                ? new PaperBox { Paper = UiKit.Night, Line = UiKit.Brick, Width = 3, Cut = 14 }
                : UiKit.Leaf(line: UiKit.Ink));

        VBoxContainer said = UiKit.Padded(card, 20, 10);
        said.AddThemeConstantOverride("separation", 6);

        HBoxContainer named = new();
        named.AddThemeConstantOverride("separation", 10);
        said.AddChild(named);

        // The man the verdict is about, drawn on the card itself: in his colours where he lives, in ash where not.
        WarriorPortrait face = new(
            PortraitCrop.Head,
            new Vector2(48, 48));
        face.Print(default, man, alive: !end.Irreversible);
        face.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        named.AddChild(face);

        named.AddChild(end.Irreversible
            ? UiKit.OnNight(end.Name, UiKit.BrickLit, UiKit.HeadSize + 6, display: true)
            : UiKit.OnPaper(end.Name, UiKit.Ink, UiKit.HeadSize + 6, display: true));

        said.AddChild(UiKit.Body(
            end.What,
            end.Irreversible ? UiKit.PaperInk : UiKit.Ink,
            UiKit.BodySize));

        said.AddChild(UiKit.Body(
            end.Cost,
            end.Irreversible ? UiKit.NightMuted : UiKit.Muted,
            UiKit.NoteSize));

        return card;
    }

    /// <summary>Who is lying in the hut, and when each of them is up.</summary>
    private static void Abed(Control parent, HutSheet sheet, bool fill = false)
    {
        VBoxContainer inside = UiKit.Section(parent, "On the mats inside", fill);

        if (sheet.Abed.Count == 0)
        {
            inside.AddChild(UiKit.Body("Nobody. Every man in the yard is on his feet."));
            return;
        }

        // Two to a line, so that a bad month still stands on one page. Under a man who has been called there is less
        // of the page left, least of all while the chat is voting: they lie closer there.
        int abreast = sheet.Called is null ? 2 : sheet.Abed.Count > 6 ? 4 : 3;
        GridContainer mats = new() { Columns = abreast, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        mats.AddThemeConstantOverride("h_separation", 14);
        mats.AddThemeConstantOverride("v_separation", 10);
        inside.AddChild(mats);

        foreach (AbedLine line in sheet.Abed)
        {
            HBoxContainer row = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 12);

            // The head beside the name: who is on the mat is a face the player knows from the yard,
            // and a list of three names says nothing about which of his men he is short of tonight.
            float size = sheet.Called is null ? 52 : 40;
            WarriorPortrait head = new(PortraitCrop.Head, new Vector2(size, size));
            head.Print(default, line.Face ?? line.Name);
            head.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(head);

            Label named = UiKit.OnPaper(line.Name, UiKit.Ink, UiKit.BodySize + 1, display: true);
            named.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(named);
            row.AddChild(UiKit.Note(line.Line, wrap: false));

            // Each of them on his own mat: straw-coloured, bound in dark cloth at its two ends.
            PanelContainer mat = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            mat.AddThemeStyleboxOverride("panel", new PaperBox
            {
                Paper = Mat,
                Line = new Color(UiKit.Ink, 0.55f),
                Width = 1.4f,
                Carved = new Color(UiKit.Edge, 0.35f),
                Strip = PaperPictures.Pine,
                StripWidth = 9,
                Shadow = 3,
            }.Room(18, sheet.Called is null ? 7 : 4));
            mat.AddChild(row);
            mats.AddChild(mat);
        }
    }
}

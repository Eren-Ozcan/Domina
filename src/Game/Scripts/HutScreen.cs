using Domina.Chat;
using Domina.Core.Dojo;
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
            VBoxContainer quiet = UiKit.Section(_page, "Nobody is called tonight");
            quiet.AddChild(UiKit.Body(
                "A man stands here when his honour has fallen far enough that the yard will not let it "
                + "pass. Until then the hut is the infirmary and nothing else."));
        }

        Abed(sheet);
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
        VBoxContainer called = new();
        called.AddThemeConstantOverride("separation", 6);
        _page.AddChild(called);

        called.AddChild(UiKit.SectionLabel("Called at dusk, in front of everyone", onNight: true));
        called.AddChild(UiKit.OnNight(name, UiKit.PaperInk, UiKit.DisplaySize, display: true));
        called.AddChild(UiKit.Body(sheet.Record, UiKit.NightMuted, UiKit.NoteSize + 2));

        PanelContainer said = new();
        said.AddThemeStyleboxOverride("panel", UiKit.FlatStyle(new Color(UiKit.Night, 0.86f)));
        _page.AddChild(said);
        VBoxContainer heard = UiKit.Padded(said, 18, 16);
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
        _page.AddChild(UiKit.Body(
            TribunalModel.WhoDecides,
            UiKit.NightMuted,
            UiKit.NoteSize));

        HBoxContainer ends = new();
        ends.AddThemeConstantOverride("separation", 12);
        _page.AddChild(ends);

        foreach (TribunalEnd end in sheet.Ends)
        {
            ends.AddChild(End(end, sheet.Face ?? name));
        }
    }

    /// <summary>One end: paper when the man lives, cut out of the night when he does not.</summary>
    private static Control End(TribunalEnd end, string man)
    {
        PanelContainer card = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride(
            "panel",
            end.Irreversible
                ? UiKit.FlatStyle(UiKit.Night, UiKit.Brick, 3)
                : UiKit.FlatStyle(UiKit.Surface, UiKit.Edge));

        VBoxContainer said = UiKit.Padded(card, 20, 18);
        said.AddThemeConstantOverride("separation", 6);

        HBoxContainer named = new();
        named.AddThemeConstantOverride("separation", 10);
        said.AddChild(named);

        // The man the verdict is about, drawn on the card itself. On the night card he is pale, or the
        // figure disappears into the paper it is cut out of.
        WarriorPortrait face = new(
            PortraitCrop.Head,
            new Vector2(40, 40),
            framed: false,
            ink: end.Irreversible ? new Color(0.70f, 0.55f, 0.50f) : null);
        face.Print(default, man);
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
    private void Abed(HutSheet sheet)
    {
        VBoxContainer inside = UiKit.Section(_page, "On the mats inside");

        if (sheet.Abed.Count == 0)
        {
            inside.AddChild(UiKit.Body("Nobody. Every man in the yard is on his feet."));
            return;
        }

        // Two to a line, so that a bad month still stands on one page.
        GridContainer mats = new() { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        mats.AddThemeConstantOverride("h_separation", 48);
        mats.AddThemeConstantOverride("v_separation", 9);
        inside.AddChild(mats);

        foreach (AbedLine line in sheet.Abed)
        {
            HBoxContainer row = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 12);

            // The head beside the name: who is on the mat is a face the player knows from the yard,
            // and a list of three names says nothing about which of his men he is short of tonight.
            WarriorPortrait head = new(PortraitCrop.Head, new Vector2(30, 30), framed: false);
            head.Print(default, line.Face ?? line.Name);
            head.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(head);

            Label named = UiKit.OnPaper(line.Name, UiKit.Ink, UiKit.BodySize + 1, display: true);
            named.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(named);
            row.AddChild(UiKit.Note(line.Line, wrap: false));
            mats.AddChild(row);
        }
    }
}

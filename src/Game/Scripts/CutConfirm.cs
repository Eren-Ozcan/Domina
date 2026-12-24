using Godot;

namespace Domina.Game;

/// <summary>
/// The second act an order that cannot be taken back asks for: what is lost, in the terms of the thing lost,
/// and never "are you sure".
/// </summary>
/// <remarks>
/// <para>
/// The second press used to land on the button the first one did, so a double click gave a term away. The
/// question is a sheet of its own now, the hand starts on keeping things as they are, and the act itself lies
/// flat until a double click has run out, wherever the first press happened to be.
/// </para>
/// <para>
/// The pull-out has its own form of this in <see cref="BattleHud"/>: the fight stands still for it, and the
/// sheet must not cover the men it is about.
/// </para>
/// </remarks>
public static class CutConfirm
{
    /// <summary>How long the act lies flat, in seconds. The slowest double click Windows allows is 0.9.</summary>
    public const double Settles = 0.9;

    /// <summary>Asks, over the page the order was given on.</summary>
    /// <param name="page">The page; the question is laid over all of it.</param>
    /// <param name="heading">What is about to be done, and to whom.</param>
    /// <param name="lost">What is lost by it.</param>
    /// <param name="act">The act's own word.</param>
    /// <param name="keep">The word for leaving things as they are.</param>
    /// <param name="done">Called when the act is given; the question is gone by then.</param>
    public static void Ask(Control page, string heading, string lost, string act, string keep, Action done)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(done);

        Control veil = new() { AnchorRight = 1, AnchorBottom = 1, ZIndex = 20 };
        veil.AddChild(UiKit.Dim(0.6f));
        page.AddChild(veil);

        CenterContainer centre = new() { AnchorRight = 1, AnchorBottom = 1 };
        veil.AddChild(centre);

        PanelContainer sheet = new() { CustomMinimumSize = new Vector2(980, 0) };
        sheet.AddThemeStyleboxOverride("panel", new PaperBox
        {
            Paper = UiKit.Night, Line = UiKit.Brick, Width = 3.5f, Inner = new Color(UiKit.Brick, 0.7f), Inset = 7, Cut = 26, Fibre = 0.08f, Shadow = 12,
        });
        centre.AddChild(sheet);

        VBoxContainer column = UiKit.Padded(sheet, 38, 30);
        column.AddThemeConstantOverride("separation", 18);

        Label named = UiKit.OnNight(heading, UiKit.PaperInk, UiKit.SheetTitleSize, display: true);
        named.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(named);
        column.AddChild(UiKit.Body(lost, UiKit.NightMuted, UiKit.BodySize + 1));

        column.AddChild(new PaperRule(thin: true, onNight: true));

        HBoxContainer acts = new() { Alignment = BoxContainer.AlignmentMode.End };
        acts.AddThemeConstantOverride("separation", 14);
        column.AddChild(acts);

        void Close()
        {
            // Out of the tree at once, not at the end of the frame: the sheet below has the hand again
            // before the act runs, and the act may open another.
            veil.GetParent()?.RemoveChild(veil);
            veil.QueueFree();
        }

        Button give = new() { Text = act, Disabled = true };
        give.Pressed += () =>
        {
            Close();
            done();
        };
        acts.AddChild(UiKit.Cut(give));

        Button stay = new() { Text = keep };
        stay.Pressed += Close;
        acts.AddChild(UiKit.WayOut(stay));

        SheetHold.On(veil, cancel: Close, first: () => stay);

        page.GetTree().CreateTimer(Settles).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(give))
            {
                give.Disabled = false;
            }
        };
    }
}

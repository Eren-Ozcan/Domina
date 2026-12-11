using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// Gives a sheet the hand: the keys and the pad walk this sheet and no other, Esc and the pad's back button
/// close it, and the hand goes back to where it was when the sheet is gone.
/// </summary>
/// <remarks>
/// <para>
/// It is added to a sheet's own page, so it lives exactly as long as the page does. Everything under the top
/// sheet is taken out of the focus order as a whole; without that an arrow key at the edge of a sheet walks
/// onto the buttons of the board behind it.
/// </para>
/// <para>
/// <b>The mouse never meets any of this.</b> While the player points and clicks, nothing is given the focus
/// for him and no frame is drawn; the first arrow, Tab or D-pad press puts the hand down, and from then on
/// each sheet that opens takes it.
/// </para>
/// <para>
/// Most screens print themselves again after every order, so the control the hand was on is often gone a
/// frame later. The hand then takes whatever stands in the same place on the sheet.
/// </para>
/// </remarks>
public sealed partial class SheetHold : Node
{
    /// <summary>The key that stops the clock and lets it run again; the pad's start button is the same act.</summary>
    public const string StopTheClock = "stop_the_clock";

    /// <summary>Marks the button in a sheet's corner, which is the last thing the hand should land on.</summary>
    private static readonly StringName Corner = "corner";

    private static readonly SheetPile<SheetHold> Sheets = new();

    private static readonly StringName[] Asks =
        ["ui_up", "ui_down", "ui_left", "ui_right", "ui_focus_next", "ui_focus_prev", "ui_accept"];

    /// <summary>Was the game last asked with the keys or a pad, rather than the mouse?</summary>
    private static bool _byHand = true;

    private Control _page = null!;
    private Control? _last;
    private Vector2? _place;
    private ScrollContainer? _turned;
    private bool _settling;

    /// <summary>What Esc and the pad's back button do; <c>null</c> when there is no way out to take.</summary>
    public Action? Cancel { get; init; }

    /// <summary>Where the hand goes first; the first thing on the sheet's body when it is not said.</summary>
    public Func<Control?>? First { get; init; }

    /// <summary>Is this what lies under every sheet: the yard, the title, the field?</summary>
    public bool Ground { get; init; }

    /// <summary>A second piece of interface that is walked together with this one: the strip over the yard.</summary>
    public Func<Control?>? Beside { get; init; }

    /// <summary>Holds a page. Called once, where the page is built.</summary>
    public static SheetHold On(
        Control page,
        Action? cancel = null,
        Func<Control?>? first = null,
        bool ground = false,
        Func<Control?>? beside = null)
    {
        ArgumentNullException.ThrowIfNull(page);

        SheetHold hold = new() { Cancel = cancel, First = first, Ground = ground, Beside = beside };
        page.AddChild(hold);
        return hold;
    }

    /// <summary>Says that a button is a sheet's way out, so the hand starts on what the sheet is for.</summary>
    public static void MarkCorner(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.SetMeta(Corner, true);
    }

    /// <summary>Forgets where the hand was: the sheet has become another one and begins where it begins.</summary>
    public void StartOver()
    {
        _last = null;
        _place = null;
    }

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        _page = GetParent<Control>();
        Sheets.Lay(this, Ground);
        Share();
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        Sheets.Lift(this);
        Share();
    }

    /// <summary>Only the top sheet can be walked.</summary>
    private static void Share()
    {
        foreach (SheetHold sheet in Sheets.All)
        {
            Control.FocusBehaviorRecursiveEnum may = sheet == Sheets.Top
                ? Control.FocusBehaviorRecursiveEnum.Enabled
                : Control.FocusBehaviorRecursiveEnum.Disabled;

            foreach (Control page in sheet.Pages())
            {
                page.FocusBehaviorRecursive = may;
            }
        }
    }

    private IEnumerable<Control> Pages()
    {
        if (IsInstanceValid(_page))
        {
            yield return _page;
        }

        if (Beside?.Invoke() is Control beside && IsInstanceValid(beside))
        {
            yield return beside;
        }
    }

    /// <inheritdoc/>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true })
        {
            _byHand = false;
            return;
        }

        if (Sheets.Top != this || !Asks.Any(ask => @event.IsActionPressed(ask)))
        {
            return;
        }

        _byHand = true;

        // The first press only puts the hand down. Were it to act as well, Enter would press a button
        // nobody has been shown.
        if (Owner() is not Control owner)
        {
            if (Settle())
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        int down = @event.IsActionPressed("ui_down", allowEcho: true) ? 1
            : @event.IsActionPressed("ui_up", allowEcho: true) ? -1
            : 0;

        if (down != 0 && Hidden(owner, down) is Control next)
        {
            next.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// The next thing up or down a scroll when the engine would step over it because it is out of sight.
    /// </summary>
    /// <remarks>
    /// The engine only walks to what a scroll is showing a part of, so a row of words between two buttons
    /// was the end of the page: everything under it could be reached with a mouse and with nothing else.
    /// </remarks>
    private static Control? Hidden(Control owner, int down)
    {
        if (Around(owner) is not ScrollContainer scroll)
        {
            return null;
        }

        Control? engine = owner.FindValidFocusNeighbor(down > 0 ? Side.Bottom : Side.Top);
        if (engine is not null && scroll.IsAncestorOf(engine))
        {
            return null;
        }

        Rect2 from = owner.GetGlobalRect();
        return Reachable(scroll)
            .Where(one => one != owner && (one.GetGlobalRect().GetCenter().Y - from.GetCenter().Y) * down > from.Size.Y / 2)
            .OrderBy(one =>
            {
                Vector2 away = one.GetGlobalRect().GetCenter() - from.GetCenter();
                return Math.Abs(away.Y) + (Math.Abs(away.X) * 0.5f);
            })
            .FirstOrDefault();
    }

    /// <summary>The nearest scroll a control lies in that has anywhere to go.</summary>
    private static ScrollContainer? Around(Control? control)
    {
        for (Node? above = control; above is not null; above = above.GetParent())
        {
            if (above is ScrollContainer near && Moves(near))
            {
                return near;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (Sheets.Top != this)
        {
            return;
        }

        if (@event.IsActionPressed("ui_cancel") && Cancel is Action close)
        {
            // Said before it is done: closing takes this node out of the tree, and the same press must
            // not go on to close the sheet underneath.
            GetViewport().SetInputAsHandled();
            close();
            return;
        }

        int pages = @event.IsActionPressed("ui_page_down", allowEcho: true) ? 1
            : @event.IsActionPressed("ui_page_up", allowEcho: true) ? -1
            : 0;

        if (pages != 0 && Scroll() is ScrollContainer scroll)
        {
            scroll.ScrollVertical += (int)(scroll.Size.Y * 0.7f) * pages;
            _turned = scroll;
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        if (Sheets.Top != this)
        {
            _settling = false;
            return;
        }

        if (GetViewport().GuiGetFocusOwner() is Control held && !Holds(held))
        {
            // The hand was left on the sheet underneath when this one opened.
            held.ReleaseFocus();
        }

        if (Owner() is Control owner)
        {
            if (_turned is ScrollContainer turned)
            {
                _turned = null;
                Follow(turned, owner);
                return;
            }

            if (owner != _last && _byHand)
            {
                Reveal(owner);
            }

            _last = owner;
            _place = owner.GetGlobalRect().GetCenter();
            _settling = false;
            return;
        }

        if (!_byHand)
        {
            return;
        }

        // One frame is let go by first: what was just built has no size yet, and the place the hand was in
        // can only be found among things that have been laid out.
        if (_settling)
        {
            Settle();
        }

        _settling = !_settling;
    }

    /// <summary>What the hand is on, if it is on this sheet.</summary>
    private new Control? Owner() =>
        GetViewport().GuiGetFocusOwner() is Control held && Holds(held) ? held : null;

    private bool Holds(Control control) =>
        Pages().Any(page => page == control || page.IsAncestorOf(control));

    /// <summary>Puts the hand down: where it was, or in the same place, or where the sheet begins.</summary>
    private bool Settle()
    {
        Control? to = _last is Control last && IsInstanceValid(last) && Walkable(last) ? last : null;

        if (to is null && _place is Vector2 place)
        {
            to = Pages().SelectMany(Reachable)
                .OrderBy(one => one.GetGlobalRect().GetCenter().DistanceSquaredTo(place))
                .FirstOrDefault();
        }

        if (to is null && First?.Invoke() is Control first && Walkable(first))
        {
            to = first;
        }

        if (to is null)
        {
            List<Control> all = [.. Pages().SelectMany(Reachable)];
            to = all.Find(one => !one.HasMeta(Corner) && one is not BaseButton { Disabled: true })
                ?? all.Find(one => !one.HasMeta(Corner))
                ?? all.FirstOrDefault();
        }

        if (to is null)
        {
            return false;
        }

        to.GrabFocus();
        return true;
    }

    private static bool Walkable(Control control) =>
        control.IsInsideTree() && control.IsVisibleInTree()
        && control.GetFocusModeWithOverride() == Control.FocusModeEnum.All;

    private static IEnumerable<Control> Reachable(Node from)
    {
        foreach (Node child in from.GetChildren())
        {
            if (child is Control control && control is not ScrollBar && Walkable(control))
            {
                yield return control;
            }

            foreach (Control deeper in Reachable(child))
            {
                yield return deeper;
            }
        }
    }

    /// <summary>
    /// Brings what the hand is on inside every scroll it lies in, with room round it for the focus band.
    /// </summary>
    private void Reveal(Control control)
    {
        for (Node? above = control.GetParent(); above is not null && above != _page; above = above.GetParent())
        {
            if (above is not ScrollContainer scroll)
            {
                continue;
            }

            Rect2 seen = scroll.GetGlobalRect();
            Rect2 wanted = control.GetGlobalRect().Grow(12);

            if (wanted.Position.Y < seen.Position.Y)
            {
                scroll.ScrollVertical -= Mathf.CeilToInt(seen.Position.Y - wanted.Position.Y);
            }
            else if (wanted.End.Y > seen.End.Y)
            {
                scroll.ScrollVertical += Mathf.CeilToInt(wanted.End.Y - seen.End.Y);
            }
        }
    }

    /// <summary>Takes the hand along when the page is turned from under it.</summary>
    private static void Follow(ScrollContainer turned, Control owner)
    {
        Rect2 seen = turned.GetGlobalRect();

        if (!turned.IsAncestorOf(owner) || seen.Encloses(owner.GetGlobalRect()))
        {
            return;
        }

        Vector2 at = owner.GetGlobalRect().GetCenter();
        Reachable(turned)
            .Where(one => seen.Encloses(one.GetGlobalRect()))
            .OrderBy(one => one.GetGlobalRect().GetCenter().DistanceSquaredTo(at))
            .FirstOrDefault()
            ?.GrabFocus();
    }

    /// <summary>The scroll the hand is in, or the first one on the sheet that has anywhere to go.</summary>
    private ScrollContainer? Scroll()
    {
        if (Around(Owner()) is ScrollContainer near)
        {
            return near;
        }

        return _page.FindChildren("*", nameof(ScrollContainer), owned: false)
            .OfType<ScrollContainer>()
            .FirstOrDefault(Moves);
    }

    private static bool Moves(ScrollContainer scroll) =>
        scroll.IsVisibleInTree() && scroll.GetVScrollBar() is { } bar && bar.MaxValue > bar.Page;
}

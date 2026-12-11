using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The key book, put to work: it tells the engine which key does what, and reads a key off the hand.
/// </summary>
/// <remarks>
/// What may be changed and what is traded for what is decided in <see cref="KeyBook"/>. Every screen asks
/// after the engine's <b>actions</b>, so changing the action is the whole of changing the key; the words a
/// screen prints about a key are read here too, or a changed key would leave the old one on the page.
/// </remarks>
public static class Hands
{
    /// <summary>The set in use.</summary>
    public static KeyBook Book { get; } = new();

    /// <summary>Tells the engine about the set.</summary>
    public static void Apply()
    {
        foreach (HandAct act in KeyBook.Acts)
        {
            StringName action = Action(act);
            InputMap.ActionEraseEvents(action);
            InputMap.ActionAddEvent(action, new InputEventKey { Device = -1, Keycode = (Key)Book.KeyOf(act) });

            if (Book.KeyOf(act) == KeyBook.MainEnter)
            {
                InputMap.ActionAddEvent(action, new InputEventKey { Device = -1, Keycode = Key.KpEnter });
            }

            InputMap.ActionAddEvent(
                action,
                new InputEventJoypadButton { Device = -1, ButtonIndex = (JoyButton)Book.ButtonOf(act) });
        }
    }

    /// <summary>The engine's name for an act.</summary>
    public static StringName Action(HandAct act) => act switch
    {
        HandAct.Take => "ui_accept",
        HandAct.Close => "ui_cancel",
        HandAct.StopTheWorld => SheetHold.StopTheClock,
        HandAct.PageUp => "ui_page_up",
        _ => "ui_page_down",
    };

    /// <summary>The key's name, as it is printed.</summary>
    public static string KeyName(HandAct act) =>
        KeyBook.KeyName(Book.KeyOf(act), OS.GetKeycodeString((Key)Book.KeyOf(act)));

    /// <summary>The pad button's name, as it is printed.</summary>
    public static string ButtonName(HandAct act) => KeyBook.ButtonName(Book.ButtonOf(act));
}

/// <summary>
/// Waits for one key, or one pad button, and hands it over before anything else on the screen sees it.
/// </summary>
/// <remarks>
/// It has to stand after the sheet's <see cref="SheetHold"/> in the tree: the engine asks the last node
/// first, and a key being given to an act must not also press the thing the hand is on.
/// </remarks>
public sealed partial class KeyCatch : Node
{
    private bool _button;
    private Action<long>? _caught;
    private Action? _calledOff;
    private bool _keepsClose;

    /// <summary>Is a key being waited for?</summary>
    public bool Waiting => _caught is not null;

    /// <summary>Starts waiting.</summary>
    /// <param name="button">For a pad button rather than a key.</param>
    /// <param name="keepsClose">
    /// Whether the close key is one of the keys that can be given, which it is only to the act of closing.
    /// Everywhere else it calls the waiting off, as it does everything else.
    /// </param>
    public void For(bool button, bool keepsClose, Action<long> caught, Action calledOff)
    {
        _button = button;
        _keepsClose = keepsClose;
        _caught = caught;
        _calledOff = calledOff;
    }

    /// <inheritdoc/>
    public override void _Input(InputEvent @event)
    {
        if (!Waiting)
        {
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true })
        {
            // The click goes on to whatever it was aimed at; the question is only dropped.
            Finish(null);
            return;
        }

        if (@event is not (InputEventKey or InputEventJoypadButton or InputEventJoypadMotion))
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        if (!@event.IsPressed() || @event.IsEcho() || @event is InputEventJoypadMotion)
        {
            return;
        }

        bool ofThisKind = @event is InputEventJoypadButton == _button;

        if (@event.IsActionPressed(Hands.Action(HandAct.Close)) && !(ofThisKind && _keepsClose))
        {
            Finish(null);
        }
        else if (ofThisKind)
        {
            Finish(@event is InputEventJoypadButton pad ? (long)pad.ButtonIndex : (long)((InputEventKey)@event).Keycode);
        }
    }

    private void Finish(long? what)
    {
        Action<long>? caught = _caught;
        Action? calledOff = _calledOff;
        _caught = null;
        _calledOff = null;

        if (what is long key)
        {
            caught?.Invoke(key);
        }
        else
        {
            calledOff?.Invoke();
        }
    }
}

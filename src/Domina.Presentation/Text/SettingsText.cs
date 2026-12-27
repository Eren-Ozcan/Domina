namespace Domina.Presentation.Text;

/// <summary>What the settings sheet says. Its name is <see cref="TitleText.Settings"/>.</summary>
internal static class SettingsText
{
    public static readonly Phrase Purpose =
        Phrase.Todo("They are written down as they are changed; there is nothing to confirm.");

    // It opens over the title as well as over the yard, so it does not say where it goes back to.
    public static readonly Phrase CloseCorner = Phrase.Todo("close ×");

    // What a switch is set to.
    public static readonly Phrase On = Phrase.Todo("on");
    public static readonly Phrase Off = Phrase.Todo("off");

    // The picture.
    public static readonly Phrase Picture = Phrase.Todo("Picture");
    public static readonly Phrase Window = Phrase.Todo("The window");
    public static readonly Phrase WholeScreen = Phrase.Todo("the whole screen");
    public static readonly Phrase AWindow = Phrase.Todo("a window");
    public static readonly Phrase WindowClause =
        Phrase.Todo("Borderless over the whole screen, or a window that can be dragged and resized.");
    public static readonly Phrase Size = Phrase.Todo("Its size");
    public static readonly Phrase NoSize =
        Phrase.Todo("The whole screen is in use. Change it to a window first.");
    public static readonly Phrase NextSize =
        Phrase.Todo("The next size that fits this screen; after the largest it starts again.");
    public static readonly Phrase Frames = Phrase.Todo("Frames");
    public static readonly Phrase InStep = Phrase.Todo("in step with the screen");
    public static readonly Phrase AsTheyCome = Phrase.Todo("as fast as they come");
    public static readonly Phrase FramesClause = Phrase.Todo(
        "In step, the picture never tears. Out of step, it answers a little sooner and works the machine harder.");
    public static readonly Phrase Paper = Phrase.Todo("The paper");
    public static readonly Phrase Grained = Phrase.Todo("grained");
    public static readonly Phrase Flat = Phrase.Todo("flat");
    public static readonly Phrase PaperClause =
        Phrase.Todo("The grain and the colour the hour puts over the yard. Looks only.");
    public static readonly Phrase Gore = Phrase.Todo("Gore");
    public static readonly Phrase GoreClause = Phrase.Todo(
        "From the next fight on: first the blood and the open wounds are left out, then the limbs that fall. The log still says what a man loses. Looks only.");

    // Reading it. The languages themselves are named by SettingsLines.NameOf.
    public static readonly Phrase Reading = Phrase.Todo("Reading it");
    public static readonly Phrase Language = Phrase.Todo("Language");
    public static readonly Phrase LanguageClause =
        Phrase.Todo("What the game speaks. A slip already lying in the yard stays as it was written.");
    public static readonly Phrase TextSize = Phrase.Todo("Text size");
    public static readonly Phrase OneStepUp = Phrase.Todo("one step up");
    public static readonly Phrase AsDrawn = Phrase.Todo("as drawn");
    public static readonly Phrase TextSizeClause =
        Phrase.Todo("The whole stage is scaled, so every sheet still holds at the larger size.");
    public static readonly Phrase Guide = Phrase.Todo("The guide to the yard");
    public static readonly Phrase GuideClause = Phrase.Todo(
        "On, every place keeps its name up, and your first days are explained on slips, each once. Off, a place says its name when you reach it. It goes off by itself when your first term ends.");
    public static readonly Phrase ReducedMotion = Phrase.Todo("Reduced motion");
    public static readonly Phrase ReducedMotionClause = Phrase.Todo(
        "On, the men in the yard hold still at their drill and the fires in a fight stop flickering; the fighting is drawn as before.");

    // The hands. "{key}" and "{button}" are what is printed on them, "{act}" and "{other}" are KeyText's.
    public static readonly Phrase Hands = Phrase.Todo("Hands");
    public static readonly Phrase FromThingToThing = Phrase.Todo("Go from thing to thing");
    public static readonly Phrase ArrowsOrDPad = Phrase.Todo("the arrows, or the D-pad");
    public static readonly Phrase Key = Phrase.Todo("key");
    public static readonly Phrase Pad = Phrase.Todo("pad");
    public static readonly Phrase ClockSpeed = Phrase.Todo("Set the clock's speed");
    public static readonly Phrase OnTheStrip = Phrase.Todo("the strip, on the right");
    public static readonly Phrase LeftClick = Phrase.Todo("A left click always takes what it is on.");
    public static readonly Phrase KeyClause = Phrase.Todo(
        "Press, then press the key that should do this. The one it takes over gets the old one.");
    public static readonly Phrase ButtonClause = Phrase.Todo(
        "Press, then press the pad button that should do this. The one it takes over gets the old one.");
    public static readonly Phrase PressAKey = Phrase.Todo("press a key…");
    public static readonly Phrase PressAButton = Phrase.Todo("press…");
    public static readonly Phrase WaitingForKey =
        Phrase.Todo("Waiting for a key. {key}, pad {button} or a click leaves it as it is.");
    public static readonly Phrase WaitingForButton =
        Phrase.Todo("Waiting for a pad button. {key}, pad {button} or a click leaves it as it is.");

    // A "{name}" and an "{old}" are each the name of a key or of a pad button.
    public static readonly Phrase Given = Phrase.Todo("{act}: {name}.");
    public static readonly Phrase GivenInTrade = Phrase.Todo("{act}: {name}. {other} has the old one: {old}.");

    // The chat. How it stands is ChatStandingText's.
    public static readonly Phrase Chat = Phrase.Todo("The chat");
    public static readonly Phrase Twitch = Phrase.Todo("Twitch chat");
    public static readonly Phrase TwitchClause = Phrase.Todo(
        "The game listens to the channel's chat. It needs no account, and it says nothing there. Where no viewer speaks, the game's own onlookers judge the fight.");
    public static readonly Phrase Channel = Phrase.Todo("Channel");
    public static readonly Phrase ChannelName = Phrase.Todo("channel name");
    public static readonly Phrase ChannelClause = Phrase.Todo(
        "The last part of the channel's address on Twitch. Enter to write, and Enter again to take it.");
    public static readonly Phrase Paste = Phrase.Todo("paste");
    public static readonly Phrase PasteClause = Phrase.Todo("Writes what was last copied into the channel's name.");
    public static readonly Phrase WordsClause = Phrase.Todo(
        "The words the game answers to and what each of them does. Any of them but !no can be switched off.");

    // The slip of what viewers can type. Its name and its lines are ChatStandingText's.
    public static readonly Phrase InTheChat = Phrase.Todo("in the channel's chat");
    public static readonly Phrase AlwaysOn = Phrase.Todo("always on");
    public static readonly Phrase WordsNote = Phrase.Todo(
        "The voices in a fight count once for each viewer. Kenji stands for the man's own name. !no is a viewer's own way out, so it has no switch.");

    // The blocked names.
    public static readonly Phrase Blocked = Phrase.Todo("Blocked names");
    public static readonly Phrase BlockedCount = Phrase.Todo("Blocked names · {n}");
    public static readonly Phrase BlockedClause =
        Phrase.Todo("Words no man is named after, whichever viewer has them in his name.");
    public static readonly Phrase FromTheChat = Phrase.Todo("names drawn from the chat");
    public static readonly Phrase HowToBlock = Phrase.Todo(
        "kenji blocks a name that is that word, or has it set apart, as in the_kenji_7; *kenji* blocks it anywhere in a name.");
    public static readonly Phrase AWord = Phrase.Todo("a word, or *a word*");
    public static readonly Phrase BlockIt = Phrase.Todo("Block it");
    public static readonly Phrase NoneYet = Phrase.Todo("None of your own yet.");
    public static readonly Phrase Remove = Phrase.Todo("remove");
    public static readonly Phrase OnTheListAlready = Phrase.Todo("It is on the list already.");
    public static readonly Phrase ListIsFull = Phrase.Todo("The list is full. Take a word off first.");
    public static readonly Phrase BlockedNote = Phrase.Todo(
        "The game has a short list of its own as well, and does not print it here. A man who already goes by a viewer's name you block gets another at once; a name you wrote yourself is left alone.");

    // The sound.
    public static readonly Phrase Sound = Phrase.Todo("Sound");
    public static readonly Phrase NoSound = Phrase.Todo("none in this build");
    public static readonly Phrase Fight = Phrase.Todo("The fight");
    public static readonly Phrase FightClause =
        Phrase.Todo("The blows, the wind, the fires and the people watching.");
    public static readonly Phrase Music = Phrase.Todo("Music");
    public static readonly Phrase MusicClause =
        Phrase.Todo("On its own, so a stream can keep the blows and leave the music out.");
    public static readonly Phrase Volume = Phrase.Todo("{steps} of {loudest}");

    // What the build has nothing behind.
    public static readonly Phrase NotWired = Phrase.Todo("Not yet wired");
    public static readonly Phrase Kick = Phrase.Todo("Kick chat");
    public static readonly Phrase NotYet = Phrase.Todo("not yet");

    // Putting everything back, and the question before it.
    public static readonly Phrase PutBack = Phrase.Todo("Put everything back");
    public static readonly Phrase PutBackClause =
        Phrase.Todo("The picture, the sound, the letters, the guide, the keys and the chat, as the game came. It asks first.");
    public static readonly Phrase PutBackTitle = Phrase.Todo("Every setting as the game came");
    public static readonly Phrase PutBackCost = Phrase.Todo(
        "The picture, the sound, the letters, the guide and the keys all go back, and the chat is off with no channel and every command on. The names you block stay blocked. The terms you keep are not touched.");
    public static readonly Phrase PutThemBack = Phrase.Todo("Put them back");
    public static readonly Phrase LeaveThem = Phrase.Todo("Leave them");
}

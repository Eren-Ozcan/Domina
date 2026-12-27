namespace Domina.Presentation.Text;

/// <summary>What <see cref="ChatTidings"/> says, on the slips in the yard.</summary>
internal static class ChatTidingsText
{
    public static readonly Phrase GoalTitle = Phrase.Todo("The chat gave towards its goal");
    public static readonly Phrase GoalLine = Phrase.Todo("{n:Bit|Bits} more. The bar holds {bar} of {needed}.");

    public static readonly Phrase GaveTitle = Phrase.Todo("The chat gave");
    public static readonly Phrase Gave = Phrase.Todo("{n:Bit|Bits}. It changes nothing in the yard.");
    public static readonly Phrase GaveInGifts =
        Phrase.Todo("{n:Bit|Bits}, in {gifts:gift|gifts}. It changes nothing in the yard.");

    public static readonly Phrase SpokeOfMan = Phrase.Todo("The chat spoke of {name}");
    public static readonly Phrase SpokeOfMen = Phrase.Todo("The chat spoke of {n:man|men}");

    // "{honour}" is CrowdText.HonourFirst or HonourUnchangedFirst.
    public static readonly Phrase OneMan = Phrase.Todo("{honour}, from {n:voice|voices}.");
    public static readonly Phrase Honours = Phrase.Todo("Honour: {men}.");
    public static readonly Phrase HonoursAndOthers = Phrase.Todo("Honour: {men}  ·  and {n:other|others}.");
    public static readonly Phrase ManAndChange = Phrase.Todo("{name} {change}");

    // What else came, after the line about the men.
    public static readonly Phrase MoreToGoal = Phrase.Todo("{n:Bit|Bits} more went onto the chat's goal.");
    public static readonly Phrase AlsoGave =
        Phrase.Todo("{n:Bit|Bits} came as well, and changes nothing in the yard.");
    public static readonly Phrase AlsoGaveInGifts =
        Phrase.Todo("{n:Bit|Bits}, in {gifts:gift|gifts} came as well, and changes nothing in the yard.");
}

/// <summary>What <see cref="ChatStanding"/> and <see cref="ChatWords"/> say.</summary>
internal static class ChatStandingText
{
    // The strip.
    public static readonly Phrase Live = Phrase.Todo("chat is live");
    public static readonly Phrase Off = Phrase.Todo("chat is off");
    public static readonly Phrase Lost = Phrase.Todo("chat is lost");
    public static readonly Phrase NotYet = Phrase.Todo("no chat yet");
    public static readonly Phrase Connecting = Phrase.Todo("chat is connecting");

    // The settings sheet.
    public static readonly Phrase NoChannel = Phrase.Todo("No channel yet. Write its name above.");
    public static readonly Phrase NothingRead = Phrase.Todo("Off. Nothing is read.");
    public static readonly Phrase NotAChannel = Phrase.Todo(
        "That is not a channel name. It is the last part of the channel's address, in letters, figures and _.");

    // "{problem}" is one of the troubles below.
    public static readonly Phrase StoppedFor = Phrase.Todo("{problem} Turn it off and on to try again.");
    public static readonly Phrase Stopped = Phrase.Todo("The connection has ended. Turn it off and on to try again.");
    public static readonly Phrase Reading = Phrase.Todo("Live. Reading {channel}.");
    public static readonly Phrase ConnectingTo = Phrase.Todo("Connecting to {channel}.");
    public static readonly Phrase Earlier = Phrase.Todo("Earlier: {problem}");
    public static readonly Phrase Dropped =
        Phrase.Todo("{n?1 line came|# lines came} too fast to be read.");

    // The troubles.
    public static readonly Phrase BadChannel =
        Phrase.Todo("That is not a channel name. It is the last part of the channel's address.");
    public static readonly Phrase NotStarted = Phrase.Todo("Chat could not be started.");
    public static readonly Phrase ConnectionLost = Phrase.Todo("The connection to chat was lost. Trying again.");
    public static readonly Phrase JoinTimedOut =
        Phrase.Todo("The channel did not answer. Check its name; trying again.");
    public static readonly Phrase LoginRefused = Phrase.Todo("Twitch refused the connection. Chat is off.");
    public static readonly Phrase ChannelUnavailable =
        Phrase.Todo("The channel is suspended or closed. Chat is off.");
    public static readonly Phrase TagsRefused = Phrase.Todo("Chat is connected, but Bits cannot be seen.");
    public static readonly Phrase Unknown = Phrase.Todo("Something is wrong with the chat connection.");

    // Why a word for the streamer's list is refused.
    public static readonly Phrase EmptyWord = Phrase.Todo("Write a word first.");
    public static readonly Phrase WordTooLong =
        Phrase.Todo("That is longer than any name. {n} letters at most.");
    public static readonly Phrase NoLetter =
        Phrase.Todo("There is no letter in it, and a word is matched by its letters alone.");

    // What viewers can type. The words typed are commands and are not said here.
    public static readonly Phrase Voices = Phrase.Todo(
        "For your men in the fight, or against them. When a man is called to the hut, for or against him: one voice each, until the streamer ends the vote.");
    public static readonly Phrase VoicesOff = Phrase.Todo(
        "The game's own onlookers judge the fights, and the yard judges a man who is called to the hut.");
    public static readonly Phrase NamedVoices = Phrase.Todo(
        "For or against one man who is not fighting. It moves his honour a little, and counts once a minute from each viewer.");
    public static readonly Phrase NamedVoicesOff =
        Phrase.Todo("No viewer moves the honour of a man who is not fighting.");
    public static readonly Phrase Join = Phrase.Todo("First in line when a man is named after a viewer.");
    public static readonly Phrase JoinOff =
        Phrase.Todo("The name is drawn from everybody who speaks, with nobody first in line.");
    public static readonly Phrase No = Phrase.Todo("No man gets this viewer's name until the game is closed.");

    public static readonly Phrase SwitchedOff = Phrase.Todo("Switched off, and nobody is told so. {instead}");
    public static readonly Phrase Title = Phrase.Todo("What viewers can type");
    public static readonly Phrase TitleWithOff = Phrase.Todo("What viewers can type · {n} off");
}

using Domina.Chat;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the settings sheet that follow a rule: what a switch is set to, what became of a key, and why a
/// word is not taken.
/// </summary>
public static class SettingsLines
{
    /// <summary>
    /// Is the language offered on the sheet? Not while a <see cref="Phrase.Todo"/> is left: a player who chose Turkish
    /// would be given an English game.
    /// </summary>
    public static bool OffersLanguages => false;

    /// <summary>A language by its own name, which a player who cannot read the other one can still find.</summary>
    public static string NameOf(Language language) => language == Language.Turkish ? "Türkçe" : "English";

    /// <summary>The next language; after the last it starts again.</summary>
    public static Language After(Language language) =>
        language == Language.English ? Language.Turkish : Language.English;

    /// <summary>What a plain switch is set to.</summary>
    public static string Switch(bool on) => (on ? SettingsText.On : SettingsText.Off).ToString();

    /// <summary>What the game is shown in.</summary>
    public static string Window(bool borderless) =>
        (borderless ? SettingsText.WholeScreen : SettingsText.AWindow).ToString();

    /// <summary>What a press on the window's size does. Over the whole screen there is no size to choose.</summary>
    public static string SizeClause(bool borderless) =>
        (borderless ? SettingsText.NoSize : SettingsText.NextSize).ToString();

    /// <summary>Whether a frame waits for the screen.</summary>
    public static string Frames(bool inStep) => (inStep ? SettingsText.InStep : SettingsText.AsTheyCome).ToString();

    /// <summary>How the paper looks.</summary>
    public static string Paper(bool grained) => (grained ? SettingsText.Grained : SettingsText.Flat).ToString();

    /// <summary>How large the letters are.</summary>
    public static string TextSize(bool large) => (large ? SettingsText.OneStepUp : SettingsText.AsDrawn).ToString();

    /// <summary>How loud something is.</summary>
    public static string Volume(int steps, int loudest) => steps == 0
        ? SettingsText.Off.ToString()
        : SettingsText.Volume.With(("steps", steps), ("loudest", loudest));

    /// <summary>What the button that opens the blocked names says: with words of the streamer's own, how many.</summary>
    public static string Blocked(int count) => count == 0
        ? SettingsText.Blocked.ToString()
        : SettingsText.BlockedCount.With(("n", count));

    /// <summary>Why a word cannot go onto the streamer's list; <c>null</c> when it can.</summary>
    /// <param name="typed">What was typed.</param>
    /// <param name="kept">The words on the list.</param>
    /// <param name="word">The word as it would be kept.</param>
    public static string? Refusal(string typed, IReadOnlyCollection<string> kept, out string word)
    {
        ArgumentNullException.ThrowIfNull(kept);

        if (ChatStanding.Say(UsernameFilter.Refuses(typed, out word)) is string because)
        {
            return because;
        }

        return kept.Contains(word) ? SettingsText.OnTheListAlready.ToString()
            : kept.Count >= UsernameFilter.MostEntries ? SettingsText.ListIsFull.ToString()
            : null;
    }

    /// <summary>How a key, or a pad button, is given to an act.</summary>
    public static string KeyClause(bool button) =>
        (button ? SettingsText.ButtonClause : SettingsText.KeyClause).ToString();

    /// <summary>What stands in the place of the key while another is waited for.</summary>
    public static string Press(bool button) =>
        (button ? SettingsText.PressAButton : SettingsText.PressAKey).ToString();

    /// <summary>What is waited for, and what calls it off.</summary>
    /// <param name="button">Is it a pad button?</param>
    /// <param name="closeKey">The key that closes a sheet.</param>
    /// <param name="closeButton">The pad button that does.</param>
    public static string Waiting(bool button, string closeKey, string closeButton) =>
        (button ? SettingsText.WaitingForButton : SettingsText.WaitingForKey)
            .With(("key", closeKey), ("button", closeButton));

    /// <summary>What an act was given, and what became of the act that had it.</summary>
    /// <param name="act">The act.</param>
    /// <param name="traded">The act that was given the old one for it, if one was.</param>
    /// <param name="nameOf">What does an act now.</param>
    public static string Given(HandAct act, HandAct? traded, Func<HandAct, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(nameOf);

        return traded is HandAct other
            ? SettingsText.GivenInTrade.With(
                ("act", KeyBook.NameOf(act)),
                ("name", nameOf(act)),
                ("other", KeyBook.NameOf(other)),
                ("old", nameOf(other)))
            : SettingsText.Given.With(("act", KeyBook.NameOf(act)), ("name", nameOf(act)));
    }
}

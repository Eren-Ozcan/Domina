using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Text;

/// <summary>
/// The tests that set the language, or whose text would change if another one did.
/// </summary>
/// <remarks>
/// The language is one for the whole process, so these run one at a time and beside nothing else: a Turkish
/// moment in one of them must not reach an English sentence in another.
/// </remarks>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class OneLanguageAtATime
{
    public const string Name = "speech";

    /// <summary>Speaks a language until it is disposed of.</summary>
    internal static IDisposable Speak(Language language) => new Turn(language);

    private sealed class Turn : IDisposable
    {
        private readonly Language _before = Speech.Now;

        public Turn(Language language) => Speech.Now = language;

        public void Dispose() => Speech.Now = _before;
    }
}

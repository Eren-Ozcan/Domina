namespace Domina.Presentation.Tests.Golden;

/// <summary>
/// One page of the baseline: what the player would read, a line at a time.
/// </summary>
/// <remarks>
/// A line that a section has already said is not said again. A term says the same things on most of its days,
/// and a file nobody can read through is a file nobody checks when it changes.
/// </remarks>
internal sealed class GoldenPage
{
    private readonly List<string> _lines = [];
    private readonly HashSet<string> _said = [];

    public IReadOnlyList<string> Lines => _lines;

    public void Section(string heading)
    {
        if (_lines.Count > 0)
        {
            _lines.Add(string.Empty);
        }

        _lines.Add($"## {heading}");
        _said.Clear();
    }

    /// <summary>Writes a text down under a label.</summary>
    /// <param name="label">
    /// Where the text stands, in this page's own words and not in the names of the code: a later step may
    /// rename or reshape a model, and the baseline must not move with it.
    /// </param>
    /// <param name="text">The text; <c>null</c> where the model says nothing at all.</param>
    public void Say(string label, string? text)
    {
        foreach (string line in (text ?? "(nothing)").Split('\n'))
        {
            // The edges are marked where they are blank: an editor trims them out of a file without a word.
            string shown = line.Length == 0 || line != line.Trim() ? $"[{line}]" : line;
            string whole = $"{label} | {shown}";
            if (_said.Add(whole))
            {
                _lines.Add(whole);
            }
        }
    }

    public void Say(string label, IEnumerable<string> texts)
    {
        foreach (string text in texts)
        {
            Say(label, text);
        }
    }
}

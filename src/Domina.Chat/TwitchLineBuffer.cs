using System.Text;

namespace Domina.Chat;

/// <summary>
/// Puts the server's lines back together from the pieces they arrive in.
/// </summary>
/// <remarks>
/// A read may end in the middle of a line, or in the middle of a letter; both wait here for the rest.
/// A line longer than <see cref="MaxLineLength"/> is thrown away whole, so a server that never ends a line
/// cannot grow memory without limit.
/// </remarks>
public sealed class TwitchLineBuffer
{
    /// <summary>The longest line kept, in characters — several times what a chat line with all its tags takes.</summary>
    public const int MaxLineLength = 32 * 1024;

    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();
    private readonly StringBuilder _partial = new();
    private bool _discarding;

    /// <summary>Takes the bytes just read and gives back the lines they completed, without their endings.</summary>
    public IReadOnlyList<string> Append(ReadOnlySpan<byte> bytes)
    {
        char[] chars = new char[_decoder.GetCharCount(bytes, flush: false)];
        _decoder.GetChars(bytes, chars, flush: false);

        List<string> lines = [];
        foreach (char c in chars)
        {
            if (c == '\n')
            {
                Complete(lines);
            }
            else if (!_discarding)
            {
                _partial.Append(c);
                if (_partial.Length > MaxLineLength)
                {
                    _partial.Clear();
                    _discarding = true;
                }
            }
        }

        return lines;
    }

    private void Complete(List<string> lines)
    {
        string line = _partial.ToString().TrimEnd('\r');
        _partial.Clear();

        if (!_discarding && line.Length > 0)
        {
            lines.Add(line);
        }

        _discarding = false;
    }
}

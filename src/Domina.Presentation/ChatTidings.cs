using System.Globalization;
using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>One slip about the chat, set down in the yard.</summary>
/// <param name="Title">What happened.</param>
/// <param name="Line">What it came to.</param>
public readonly record struct ChatSlip(string Title, string Line);

/// <summary>
/// Gathers what the chat did between fights and tells it a slip at a time.
/// </summary>
/// <remarks>
/// A raid can shout twenty names a second. However much comes in, one slip stands at a time and for a while;
/// what arrives meanwhile is added up and told on the next one. What arrives while the yard cannot be seen
/// waits for the player to come back to it.
/// </remarks>
public sealed class ChatTidings
{
    /// <summary>How long the first voices are gathered before they are told, in seconds.</summary>
    public const double Gathers = 1.5;

    /// <summary>How long a slip lies in the yard, in seconds.</summary>
    public const double Stands = 8;

    /// <summary>How many men one slip names.</summary>
    public const int Names = 3;

    private readonly Dictionary<WarriorId, (string Name, double Honor, int Voices)> _men = [];
    private double? _since;
    private double _until = double.NegativeInfinity;
    private int _gifts;
    private long _bits;
    private long _raised;
    private int _bar;

    /// <summary>Takes in what the chat layer said happened; what is not told in the yard passes by.</summary>
    /// <param name="said">What <see cref="ChatSession.Process"/> gave back.</param>
    /// <param name="nameOf">A man's name; <c>null</c> if he is not in the dojo.</param>
    /// <param name="now">The time, in seconds.</param>
    public void Hear(IEnumerable<ChatOutcome> said, Func<WarriorId, string?> nameOf, double now)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(nameOf);

        foreach (ChatOutcome outcome in said)
        {
            switch (outcome)
            {
                case GoalRaised goal:
                    _raised += goal.Bits;
                    _bar = goal.Bar;
                    _since ??= now;
                    break;

                case NamedHonorSettled heard when nameOf(heard.Warrior) is string name:
                    (_, double honor, int voices) = _men.GetValueOrDefault(heard.Warrior);
                    _men[heard.Warrior] = (name, honor + heard.Change, voices + heard.Voices);
                    _since ??= now;
                    break;

                // Who gave is not said: he may have typed !no, and the chat shows it anyway.
                case HeroRefused gift:
                    _gifts++;
                    _bits += gift.Donation.Amount;
                    _since ??= now;
                    break;
            }
        }
    }

    /// <summary>The next slip, if there is one to set down now.</summary>
    /// <param name="now">The time, in seconds.</param>
    /// <param name="seen">Is the yard in sight?</param>
    public ChatSlip? Next(double now, bool seen)
    {
        if (!seen || now < _until || _since is not double since || now - since < Gathers)
        {
            return null;
        }

        ChatSlip slip = Tell();
        Clear();
        _until = now + Stands;
        return slip;
    }

    /// <summary>Drops everything: another term, or none.</summary>
    public void Forget()
    {
        Clear();
        _until = double.NegativeInfinity;
    }

    private void Clear()
    {
        _men.Clear();
        _since = null;
        _gifts = 0;
        _bits = 0;
        _raised = 0;
        _bar = 0;
    }

    private ChatSlip Tell()
    {
        string bits = $"{_bits.ToString(CultureInfo.InvariantCulture)} {(_bits == 1 ? "Bit" : "Bits")}";
        string gift = _gifts > 1 ? $"{bits}, in {Words.Count(_gifts, "gift")}" : bits;

        if (_men.Count == 0 && _raised > 0)
        {
            return new ChatSlip(
                "The chat gave towards its goal",
                $"{GoalModel.Bits(_raised)} more. The bar holds {_bar.ToString(CultureInfo.InvariantCulture)} of "
                + $"{CommunityGoal.Needed.ToString(CultureInfo.InvariantCulture)}.");
        }

        if (_men.Count == 0)
        {
            return new ChatSlip("The chat gave", $"{gift}. It changes nothing in the yard.");
        }

        List<(string Name, double Honor, int Voices)> men =
            [.. _men.Values.OrderByDescending(man => man.Voices).ThenBy(man => man.Name, StringComparer.Ordinal)];
        string also = _raised > 0 ? $" {GoalModel.Bits(_raised)} more went onto the chat's goal."
            : _gifts > 0 ? $" {gift} came as well, and changes nothing in the yard."
            : string.Empty;

        if (men.Count == 1)
        {
            (string name, double honor, int voices) = men[0];
            string change = CrowdModel.Honour(honor);
            return new ChatSlip(
                $"The chat spoke of {name}",
                $"{change[..1].ToUpperInvariant()}{change[1..]}, from {Words.Count(voices, "voice")}.{also}");
        }

        string told = string.Join("  ·  ", men.Take(Names).Select(man => $"{man.Name} {CrowdModel.WithSign(man.Honor)}"));
        int rest = men.Count - Names;
        return new ChatSlip(
            $"The chat spoke of {Words.Men(men.Count)}",
            $"Honour: {told}{(rest > 0 ? $"  ·  and {Words.Count(rest, "other")}" : string.Empty)}.{also}");
    }
}

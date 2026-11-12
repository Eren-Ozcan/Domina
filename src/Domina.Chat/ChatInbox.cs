using System.Collections.Concurrent;

namespace Domina.Chat;

/// <summary>
/// The queue between chat and the game loop (docs/ROADMAP.md 5.1, "thread safety").
/// </summary>
/// <remarks>
/// <para>
/// Sources post from their own threads; the game drains on its own, once a frame. Nothing else crosses
/// between the two, so the game never sees an event arrive in the middle of a day it is closing.
/// </para>
/// <para>
/// <b>It is bounded.</b> A raid of messages while the game is paused or loading must not grow memory
/// without limit, and a line read a minute late is worth less than the line after it. Past
/// <see cref="Capacity"/> the <b>oldest</b> events are dropped and counted in <see cref="Dropped"/>;
/// donations are never dropped, because a viewer paid for one.
/// </para>
/// </remarks>
public sealed class ChatInbox
{
    private readonly ConcurrentQueue<ChatEvent> _queue = new();
    private readonly object _trim = new();
    private long _dropped;

    /// <summary>Creates an inbox that holds at most <paramref name="capacity"/> undrained events.</summary>
    public ChatInbox(int capacity = 1000)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
    }

    /// <summary>How many undrained events the inbox holds before it drops the oldest messages.</summary>
    public int Capacity { get; }

    /// <summary>How many messages were dropped because the game did not drain them in time.</summary>
    public long Dropped => Interlocked.Read(ref _dropped);

    /// <summary>How many events are waiting.</summary>
    public int Count => _queue.Count;

    /// <summary>Connects a source: its events are posted here from now on.</summary>
    public void Attach(IChatSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Received += Post;
    }

    /// <summary>Disconnects a source.</summary>
    public void Detach(IChatSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Received -= Post;
    }

    /// <summary>Posts an event. Safe from any thread. An event with no user name is ignored.</summary>
    public void Post(ChatEvent chatEvent)
    {
        ArgumentNullException.ThrowIfNull(chatEvent);

        if (string.IsNullOrWhiteSpace(chatEvent.User))
        {
            return;
        }

        _queue.Enqueue(chatEvent);

        if (_queue.Count > Capacity)
        {
            Trim();
        }
    }

    /// <summary>
    /// Takes the waiting events, oldest first. Called by the game loop on its own thread.
    /// </summary>
    /// <param name="max">At most this many; the rest wait for the next frame.</param>
    public IReadOnlyList<ChatEvent> Drain(int max = int.MaxValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(max, 1);

        List<ChatEvent> taken = [];
        while (taken.Count < max && _queue.TryDequeue(out ChatEvent? next))
        {
            taken.Add(next);
        }

        return taken;
    }

    private void Trim()
    {
        // One trimmer at a time; producers that lose the race simply leave the work to the winner.
        if (!Monitor.TryEnter(_trim))
        {
            return;
        }

        try
        {
            List<ChatDonation> kept = [];
            // The donations set aside still count against the capacity, or the queue would end the trim
            // above it as soon as one was moved to the back.
            while (_queue.Count + kept.Count > Capacity && _queue.TryDequeue(out ChatEvent? oldest))
            {
                if (oldest is ChatDonation donation)
                {
                    kept.Add(donation);
                }
                else
                {
                    Interlocked.Increment(ref _dropped);
                }
            }

            // A donation taken off the front goes to the back rather than being lost: its order
            // against the messages around it matters less than the viewer's money.
            foreach (ChatDonation donation in kept)
            {
                _queue.Enqueue(donation);
            }
        }
        finally
        {
            Monitor.Exit(_trim);
        }
    }
}

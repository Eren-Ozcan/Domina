using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>How a throw ended.</summary>
public enum MissileFate
{
    /// <summary>In the air, and the fight has not said yet.</summary>
    Flying,

    /// <summary>It found its man.</summary>
    Hit,

    /// <summary>It went past him.</summary>
    Missed,
}

/// <summary>
/// A projectile in the air as it appears on screen.
/// </summary>
/// <remarks>
/// <para>
/// A projectile is not a warrior: it has no rig, no pose, no reactions. All it needs is two endpoints
/// and a progress ratio. That is why it is carried as a separate scene object rather than through
/// <see cref="RigAnimator"/>.
/// </para>
/// <para>
/// The core <b>does not hold</b> where the projectile is — it only knows when it will arrive (see
/// <c>Projectile</c>). The position in between is pure visualisation; it does not feed back into the
/// fight.
/// </para>
/// </remarks>
public sealed class ProjectileView(ProjectileLaunched launched)
{
    private readonly double _flightSeconds = Math.Max(0.0001, launched.FlightSeconds);

    public string Weapon { get; } = launched.Weapon;

    /// <summary>Who let it go, and at whom: the drawing goes from the one figure to the other.</summary>
    public WarriorId Attacker { get; } = launched.Attacker;

    /// <inheritdoc cref="Attacker"/>
    public WarriorId Defender { get; } = launched.Defender;

    public ArenaPoint From { get; } = launched.From;

    public ArenaPoint To { get; } = launched.To;

    /// <summary>What the fight has said of it.</summary>
    public MissileFate Fate { get; internal set; }

    /// <summary>The seconds since it passed the man it was sent at; 0 for one that has not.</summary>
    public double Beyond => Fate == MissileFate.Missed ? Math.Max(0, Elapsed - _flightSeconds) : 0;

    /// <summary>How long the whole way to him takes.</summary>
    public double FlightSeconds => _flightSeconds;

    /// <summary>The time since it took off.</summary>
    public double Elapsed { get; private set; }

    /// <summary>How far the flight has progressed (0-1).</summary>
    public double Progress => Math.Clamp(Elapsed / _flightSeconds, 0, 1);

    /// <summary>Has it arrived? An arrived projectile is removed from the scene.</summary>
    public bool HasLanded => Progress >= 1;

    /// <summary>The projectile's current place on the arena plane.</summary>
    public ArenaPoint Position
    {
        get
        {
            double t = Progress;
            return new ArenaPoint(
                From.X + ((To.X - From.X) * t),
                From.Y + ((To.Y - From.Y) * t));
        }
    }

    public void Advance(double delta) => Elapsed += delta;
}

/// <summary>
/// Drives the projectiles in the scene from the event stream.
/// </summary>
/// <remarks>
/// The same pattern as <see cref="ReactionReader"/>: events are one-off and the read position is
/// tracked with a counter. The reason they are kept apart is that their lifetimes differ — a reaction
/// lasts a frame, a projectile lives for the whole flight.
/// </remarks>
public sealed class ProjectileTracker
{
    /// <summary>How long one that has arrived waits for the fight's word: the word can come a step later.</summary>
    private const double Grace = 0.2;

    private readonly List<ProjectileView> _inFlight = [];
    private readonly List<ProjectileView> _spent = [];

    /// <summary>The number of events read so far.</summary>
    public int Consumed { get; private set; }

    /// <summary>The projectiles still on their way to a man.</summary>
    public IReadOnlyList<ProjectileView> InFlight => _inFlight;

    /// <summary>Those that went past him: they fly on to the ground behind and stay in it.</summary>
    public IReadOnlyList<ProjectileView> Spent => _spent;

    /// <summary>Takes the new throws and the word on the old ones, and advances them all.</summary>
    public void Advance(IReadOnlyList<BattleEvent> events, double delta)
    {
        ArgumentNullException.ThrowIfNull(events);

        for (; Consumed < events.Count; Consumed++)
        {
            switch (events[Consumed])
            {
                case ProjectileLaunched launched:
                    _inFlight.Add(new ProjectileView(launched));
                    break;
                case ProjectileHit hit:
                    Settle(hit.Attacker, hit.Defender, MissileFate.Hit);
                    break;
                case ProjectileMissed missed:
                    Settle(missed.Attacker, missed.Defender, MissileFate.Missed);
                    break;
            }
        }

        foreach (ProjectileView lying in _spent)
        {
            lying.Advance(delta);
        }

        for (int i = 0; i < _inFlight.Count; i++)
        {
            ProjectileView one = _inFlight[i];
            one.Advance(delta);

            if (!one.HasLanded || (one.Fate == MissileFate.Flying && one.Elapsed < one.FlightSeconds + Grace))
            {
                continue;
            }

            _inFlight.RemoveAt(i--);
            if (one.Fate == MissileFate.Missed)
            {
                _spent.Add(one);
            }
        }
    }

    /// <summary>The word names two men and no missile, so it is the oldest one between them it speaks of.</summary>
    private void Settle(WarriorId attacker, WarriorId defender, MissileFate fate)
    {
        ProjectileView? told = _inFlight.Find(
            one => one.Fate == MissileFate.Flying && one.Attacker == attacker && one.Defender == defender);
        if (told is not null)
        {
            told.Fate = fate;
        }
    }
}

using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>Plays what is heard in a fight: the blows, the place, and the music under them.</summary>
/// <remarks>
/// <para>
/// The recordings are not in the repository (docs/AUDIO.md): they stand in <c>res://Audio</c> on the machine that builds
/// the game. A cue with no file is silent, and a build with none at all plays as it always did.
/// </para>
/// <para>It only listens. Nothing in the fight waits for a sound.</para>
/// </remarks>
public sealed partial class FightSound : Node
{
    private const string Folder = "res://Audio";
    private const string EffectsBus = "Effects";
    private const string MusicBus = "Music";

    /// <summary>How many recordings of one cue are looked for.</summary>
    private const int MostTakes = 6;

    /// <summary>How many sounds are heard at once; one more than this is not played.</summary>
    private const int Voices = 24;

    /// <summary>The same cue twice inside this is one sound: two of them at once are only louder.</summary>
    private const double TooSoon = 0.04;

    private static readonly string[] Endings = ["ogg", "wav", "mp3"];

    private readonly Dictionary<SoundCue, List<AudioStream>> _takes = [];
    private readonly Dictionary<SoundCue, int> _last = [];
    private readonly Dictionary<SoundCue, double> _since = [];
    private readonly List<(double Left, FightCue Cue)> _waiting = [];

    private AudioStreamPlayer _effects = null!;
    private AudioStreamPlayer? _music;

    /// <summary>Is the field lit by fire?</summary>
    public bool Lit { get; init; }

    /// <summary>Does anybody watch?</summary>
    public bool Watched { get; init; }

    /// <summary>Has this build any recording? The settings offer no volume of nothing.</summary>
    public static bool HasRecordings =>
        Enum.GetValues<SoundCue>().Any(cue => cue != SoundCue.None && Take(NameOf(cue, 1)) is not null)
        || Take("music") is not null;

    /// <summary>The name a cue's recordings go by, without the ending.</summary>
    public static string NameOf(SoundCue cue, int take) =>
        $"{cue.ToString().ToLowerInvariant()}_{take.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>Puts the two volumes of the settings into effect, making the buses the first time.</summary>
    public static void SetVolumes(int sound, int music)
    {
        SetVolume(EffectsBus, sound);
        SetVolume(MusicBus, music);
    }

    private static void SetVolume(string name, int steps)
    {
        int bus = AudioServer.GetBusIndex(name);
        if (bus < 0)
        {
            AudioServer.AddBus();
            bus = AudioServer.BusCount - 1;
            AudioServer.SetBusName(bus, name);
        }

        // The ear hears a ratio, so the steps are squared or the lower half of them would do nothing.
        float share = (float)steps / GameSettings.LoudestVolume;
        AudioServer.SetBusMute(bus, steps <= 0);
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(0.0001f, share * share)));
    }

    public override void _Ready()
    {
        SetVolumes(GameSettings.SoundVolume, GameSettings.MusicVolume);

        foreach (SoundCue cue in Enum.GetValues<SoundCue>())
        {
            List<AudioStream> takes = [];
            for (int take = 1; cue != SoundCue.None && take <= MostTakes; take++)
            {
                if (Take(NameOf(cue, take)) is { } found)
                {
                    takes.Add(found);
                }
            }

            _takes[cue] = takes;
        }

        _effects = new AudioStreamPlayer { Bus = EffectsBus, Stream = new AudioStreamPolyphonic { Polyphony = Voices } };
        AddChild(_effects);
        _effects.Play();

        Under("wind", EffectsBus, -14);
        if (Lit)
        {
            Under("fire", EffectsBus, -20);
        }

        if (Watched)
        {
            Under("crowd", EffectsBus, -16);
        }

        _music = Under("music", MusicBus, -10);
    }

    /// <summary>Hears a cue now, or when its moment comes.</summary>
    public void Hear(in FightCue cue)
    {
        if (cue.Delay > 0)
        {
            _waiting.Add((cue.Delay, cue));
        }
        else
        {
            Play(cue);
        }
    }

    /// <summary>The fight is over: the music goes, and the place stays.</summary>
    public void Close()
    {
        if (_music is not null)
        {
            CreateTween().TweenProperty(_music, "volume_db", -60f, 2.5);
        }
    }

    /// <summary>Counts down what is waiting. Called only while the fight runs.</summary>
    public void Advance(double delta)
    {
        foreach (SoundCue cue in _since.Keys)
        {
            _since[cue] += delta;
        }

        for (int i = _waiting.Count - 1; i >= 0; i--)
        {
            (double left, FightCue cue) = _waiting[i];
            if (left - delta > 0)
            {
                _waiting[i] = (left - delta, cue);
                continue;
            }

            _waiting.RemoveAt(i);
            Play(cue);
        }
    }

    private void Play(in FightCue cue)
    {
        List<AudioStream> takes = _takes[cue.Sound];
        if (takes.Count == 0
            || _since.GetValueOrDefault(cue.Sound, double.MaxValue) < TooSoon
            || _effects.GetStreamPlayback() is not AudioStreamPlaybackPolyphonic playing)
        {
            return;
        }

        // Never the same recording twice running, and never at quite the same pitch.
        int take = (int)(GD.Randi() % takes.Count);
        if (takes.Count > 1 && _last.TryGetValue(cue.Sound, out int last) && last == take)
        {
            take = (take + 1) % takes.Count;
        }

        _last[cue.Sound] = take;
        _since[cue.Sound] = 0;
        playing.PlayStream(
            takes[take],
            volumeDb: Mathf.LinearToDb(0.35f + (0.65f * (float)cue.Strength)),
            pitchScale: (float)GD.RandRange(0.94, 1.06));
    }

    /// <summary>Something that goes on for the whole fight; <c>null</c> when it has no recording.</summary>
    private AudioStreamPlayer? Under(string name, string bus, float volume)
    {
        if (Take(name) is not { } stream)
        {
            return null;
        }

        switch (stream)
        {
            case AudioStreamOggVorbis ogg:
                ogg.Loop = true;
                break;
            case AudioStreamMP3 mp3:
                mp3.Loop = true;
                break;
            case AudioStreamWav wav:
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
                break;
        }

        AudioStreamPlayer player = new() { Stream = stream, Bus = bus, VolumeDb = -60 };
        AddChild(player);
        player.Play();
        CreateTween().TweenProperty(player, "volume_db", volume, 1.2);
        return player;
    }

    private static AudioStream? Take(string name)
    {
        foreach (string ending in Endings)
        {
            string path = $"{Folder}/{name}.{ending}";
            if (ResourceLoader.Exists(path))
            {
                return ResourceLoader.Load<AudioStream>(path);
            }
        }

        return null;
    }
}

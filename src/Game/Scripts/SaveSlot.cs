using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Godot;
using FileAccess = Godot.FileAccess;

namespace Domina.Game;

/// <summary>The terms kept on disk, one file each.</summary>
/// <remarks>
/// <para>
/// The core produces and reads the save's <b>text</b> (<see cref="DojoSaveFile"/>) and puts it on the
/// disk (<see cref="TermFile"/>); this class says where that is. The separation is deliberate: the
/// folder is Godot's to name, and how a save survives an interrupted write is tested without the engine.
/// </para>
/// </remarks>
public static class SaveSlot
{
    /// <summary>How many terms may be kept at once (design canvas -> 6c).</summary>
    public const int Slots = 3;

    /// <summary>
    /// The slot being played, and the one every write lands in.
    /// </summary>
    /// <remarks>
    /// It is set when a term is loaded or opened and stays put for the term. Nothing asks the player
    /// which slot to save into: a term writes itself into its own slot at every dawn, and the only
    /// place a slot is chosen is when a term is opened or written over.
    /// </remarks>
    public static int Current { get; set; } = 1;

    /// <summary>The save's path for a slot — in the user's data folder.</summary>
    public static string PathOf(int slot) => $"user://dojo{Clamp(slot)}.json";

    /// <summary>The slot being played.</summary>
    public static string Path => PathOf(Current);

    private static TermFile FileOf(int slot) => new(ProjectSettings.GlobalizePath(PathOf(slot)));

    /// <summary>
    /// The run's move journal — every decision the player made, in order.
    /// </summary>
    /// <remarks>
    /// It sits beside the save rather than inside it, because the two answer different questions. The
    /// save is <b>where the run stands</b>; the journal is <b>how it got there</b>, and a seed plus the
    /// journal is enough to walk the whole run again in a test without opening the engine
    /// (<see cref="Domina.Core.Dojo.Journal.MoveReplay"/>).
    /// </remarks>
    public static string JournalPath => $"user://moves{Current}.jsonl";

    /// <summary>
    /// How many of the live journal's moves are already in the file.
    /// </summary>
    /// <remarks>
    /// The file is <b>appended to</b>, never rewritten. A loaded save comes back with an empty journal
    /// in memory while the file still holds every earlier day, so rewriting it from memory would throw
    /// the run's history away on the first autosave after a load.
    /// </remarks>
    private static int _writtenMoves;

    /// <summary>The journal <see cref="_writtenMoves"/> counts in.</summary>
    /// <remarks>
    /// A loaded term brings a journal of its own that starts empty. Counted on from the last one's, its first
    /// moves were taken for written ones and never reached the file.
    /// </remarks>
    private static MoveJournal? _written;

    /// <summary>Is there a term kept in the slot being played?</summary>
    public static bool Exists() => Exists(Current);

    /// <summary>Is there a term kept in this slot?</summary>
    public static bool Exists(int slot) => FileOf(slot).Exists;

    /// <summary>The kept slot written to last, or <c>null</c> when none is kept.</summary>
    /// <remarks>
    /// Continue goes back to the term the player was in, and that is the one whose file is newest — not
    /// the lowest-numbered one.
    /// </remarks>
    public static int? LastWritten()
    {
        int? newest = null;
        DateTime newestTime = default;

        for (int slot = 1; slot <= Slots; slot++)
        {
            if (!Exists(slot))
            {
                continue;
            }

            DateTime time = FileOf(slot).WrittenAt;
            if (newest is null || time > newestTime)
            {
                newest = slot;
                newestTime = time;
            }
        }

        return newest;
    }

    /// <summary>The first slot with nothing in it, or <c>null</c> when all three are kept.</summary>
    /// <remarks>
    /// A new term writes itself into an empty slot without asking. It is only when every slot holds a
    /// term that the player is made to choose one to write over, and that choice is a cut act.
    /// </remarks>
    public static int? FirstEmpty()
    {
        for (int slot = 1; slot <= Slots; slot++)
        {
            if (!Exists(slot))
            {
                return slot;
            }
        }

        return null;
    }

    /// <summary>Reads a slot without making it the one being played, for a list of kept terms.</summary>
    public static LoadResult Peek(int slot) => FileOf(slot).Load();

    /// <summary>Takes a term out of its slot for good.</summary>
    public static void Delete(int slot)
    {
        int was = Current;
        MoveJournal? written = _written;
        Current = Clamp(slot);
        Delete();

        // Another slot's end leaves the count of the term being played where it was.
        _written = Current == was ? null : written;
        Current = was;
    }

    private static int Clamp(int slot) => Math.Clamp(slot, 1, Slots);

    /// <summary>Writes the dojo to disk; returns <c>false</c> if it cannot.</summary>
    public static bool Write(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        if (FileOf(Current).Write(DojoSaveFile.Write(dojo)) is string problem)
        {
            GD.PushWarning($"The save could not be written: {problem}");
            return false;
        }

        AppendMoves(dojo);
        return true;
    }

    /// <summary>Reads the save. If the file is missing or unreadable, it returns a failed result.</summary>
    public static LoadResult Load() => Exists() ? Peek(Current) : LoadResult.Failed(new LoadWarning(LoadTrouble.NoSave));

    /// <summary>Deletes the term in the slot being played, with its backup and its journal.</summary>
    public static void Delete()
    {
        // The backup goes with it: a new season must not be able to fall back into a dead one.
        if (FileOf(Current).Delete() is string problem)
        {
            GD.PushWarning($"The term could not be deleted: {problem}");
        }

        using DirAccess? dir = DirAccess.Open("user://");
        if (dir is null)
        {
            return;
        }

        // And so does the journal: a new run opens its own, and moves from a dead season above a new
        // Start line would make the file unreplayable.
        if (dir.FileExists(JournalPath))
        {
            dir.Remove(JournalPath);
        }

        _written = null;
    }

    /// <summary>
    /// Adds the moves made since the last write to the journal file.
    /// </summary>
    /// <remarks>
    /// A journal that cannot be written does <b>not</b> fail the save: the save is the player's run and
    /// the journal is our test data, and losing the second must never cost him the first.
    /// </remarks>
    private static void AppendMoves(DojoState dojo)
    {
        if (!ReferenceEquals(_written, dojo.Journal))
        {
            _written = dojo.Journal;
            _writtenMoves = 0;
        }

        if (dojo.Journal.Count <= _writtenMoves)
        {
            return;
        }

        string lines = string.Concat(
            dojo.Journal.Moves.Skip(_writtenMoves).Select(m => m.ToJson() + "\n"));

        bool existing = FileAccess.FileExists(JournalPath);
        using FileAccess? file = FileAccess.Open(
            JournalPath,
            existing ? FileAccess.ModeFlags.ReadWrite : FileAccess.ModeFlags.Write);

        if (file is null)
        {
            GD.PushWarning($"The move journal could not be written: {FileAccess.GetOpenError()}");
            return;
        }

        if (existing)
        {
            file.SeekEnd();
        }

        file.StoreString(lines);
        _writtenMoves = dojo.Journal.Count;
    }
}

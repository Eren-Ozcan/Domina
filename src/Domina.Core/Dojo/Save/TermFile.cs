using System.Text;

namespace Domina.Core.Dojo.Save;

/// <summary>One term on the disk: the save, the copy before it, and the file a write goes through.</summary>
/// <remarks>
/// <para>
/// At every moment of a write a whole term is on the disk: the new text is finished beside the save and then
/// takes its place in one step. Removed first and renamed after, a game that closed between the two left a slot
/// that read as empty.
/// </para>
/// <para>
/// The copy is <b>not</b> an undo door (Open Decision #15). It is read only when the save itself cannot be.
/// </para>
/// </remarks>
/// <param name="path">The save's path on the disk.</param>
public sealed class TermFile(string path)
{
    /// <summary>The save.</summary>
    public string Path { get; } = path;

    /// <summary>Where a write is finished before it takes the save's place.</summary>
    public string TempPath => $"{Path}.new";

    /// <summary>The save before the last write.</summary>
    public string BackupPath => $"{Path}.bak";

    /// <summary>Is a term kept here? One whose save was lost and whose copy is left is still a term.</summary>
    public bool Exists => File.Exists(Path) || File.Exists(BackupPath);

    /// <summary>When the term was last written, in UTC.</summary>
    public DateTime WrittenAt => File.GetLastWriteTimeUtc(File.Exists(Path) ? Path : BackupPath);

    /// <summary>
    /// Writes the term. If it fails, what was kept is as it was.
    /// </summary>
    /// <returns>Why it could not be written; <c>null</c> if it was.</returns>
    public string? Write(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        try
        {
            // Through to the disk before the swap: a power cut could otherwise leave the new name on an
            // empty file. A disk with no room throws here, with the save still in its place.
            using (FileStream file = new(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(Encoding.UTF8.GetBytes(text));
                file.Flush(flushToDisk: true);
            }

            KeepCopy();
            File.Move(TempPath, Path, overwrite: true);
            return null;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return problem.Message;
        }
    }

    /// <summary>Reads the term, from the copy if the save is gone or cannot be read. It does not throw.</summary>
    public LoadResult Load()
    {
        if (!Exists)
        {
            return LoadResult.Failed(new LoadWarning(LoadTrouble.EmptySlot));
        }

        // A game closed between the two halves of the old swap left the save under the name it was written to.
        string newest = File.Exists(Path) ? Path : TempPath;
        string? text = null;
        string? backup = null;

        try
        {
            text = File.Exists(newest) ? File.ReadAllText(newest) : null;
            backup = File.Exists(BackupPath) ? File.ReadAllText(BackupPath) : null;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // Held by another program, and not broken: opening the copy instead would cost the player a day.
            return LoadResult.Failed(new LoadWarning(LoadTrouble.CannotOpen) { Problem = problem.Message });
        }

        return DojoSaveFile.LoadWithBackup(text, backup);
    }

    /// <summary>Puts the standing save in the copy's place before it is written over.</summary>
    private void KeepCopy()
    {
        try
        {
            // Only one that can be read: a broken save would take the place of the copy kept for it.
            if (File.Exists(Path) && DojoSaveFile.Load(File.ReadAllText(Path)).Succeeded)
            {
                File.Copy(Path, BackupPath, overwrite: true);
            }
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // Not worth failing the save over: the save itself is the thing being protected.
        }
    }

    /// <summary>Takes the term out for good, with its copy.</summary>
    /// <returns>Why it could not be; <c>null</c> if it was.</returns>
    public string? Delete()
    {
        try
        {
            // The save goes last. Left alone, the copy would be read for it, and a term that is over would
            // open again a day younger.
            File.Delete(TempPath);
            File.Delete(BackupPath);
            File.Delete(Path);
            return null;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return problem.Message;
        }
    }
}

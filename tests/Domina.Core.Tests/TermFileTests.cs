using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;

namespace Domina.Core.Tests;

/// <summary>A term on the disk through a write that was cut short, a full disk and a broken file.</summary>
public sealed class TermFileTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("domina-term-");
    private readonly TermFile _term;

    public TermFileTests() => _term = new TermFile(Path.Combine(_folder.FullName, "dojo1.json"));

    public void Dispose() => _folder.Delete(recursive: true);

    private static string Day(int day)
    {
        DojoState dojo = NewGame.Create(7);
        while (dojo.Day < day)
        {
            dojo.AdvanceDay();
        }

        return DojoSaveFile.Write(dojo);
    }

    private int? KeptDay => _term.Load().State?.Day;

    [Fact]
    public void AWrittenTermIsReadBackAndTheOneBeforeItIsKept()
    {
        Assert.False(_term.Exists);
        Assert.False(_term.Load().Succeeded);

        Assert.Null(_term.Write(Day(1)));
        Assert.Null(_term.Write(Day(2)));

        Assert.True(_term.Exists);
        Assert.Equal(2, KeptDay);
        Assert.Empty(_term.Load().Warnings);
        Assert.Equal(1, DojoSaveFile.Load(File.ReadAllText(_term.BackupPath)).State!.Day);
        Assert.False(File.Exists(_term.TempPath));
    }

    /// <summary>
    /// The game closed after the save was taken away and before the new one was renamed into its place. The slot
    /// read as empty, and a new term opened in it threw the copy away.
    /// </summary>
    [Fact]
    public void ATermWhoseSwapWasCutShortIsStillThere()
    {
        _term.Write(Day(1));
        _term.Write(Day(2));
        File.WriteAllText(_term.TempPath, Day(3));
        File.Delete(_term.Path);

        Assert.True(_term.Exists);
        Assert.Equal(3, KeptDay);

        File.WriteAllText(_term.TempPath, Day(3)[..200]);
        Assert.Equal(1, KeptDay);
        Assert.NotEmpty(_term.Load().Warnings);
        Assert.NotEqual(default, _term.WrittenAt);
    }

    /// <summary>The list of kept terms read the save alone, and offered only to write over a term that loads.</summary>
    [Fact]
    public void ABrokenSaveIsReadFromTheCopyAndDoesNotReplaceIt()
    {
        _term.Write(Day(1));
        _term.Write(Day(2));
        File.WriteAllText(_term.Path, Day(2)[..200]);
        Assert.Equal(1, KeptDay);

        // The next dawn: the broken file is written over, and the good copy is still behind it.
        _term.Write(Day(3));
        Assert.Equal(3, KeptDay);
        Assert.Equal(1, DojoSaveFile.Load(File.ReadAllText(_term.BackupPath)).State!.Day);
    }

    /// <summary>The names the game has always kept a term under: one written by an older build goes on.</summary>
    [Fact]
    public void ATermAnOlderBuildWroteLoads()
    {
        File.WriteAllText(Path.Combine(_folder.FullName, "dojo1.json"), Day(5));
        File.WriteAllText(Path.Combine(_folder.FullName, "dojo1.json.bak"), Day(4));

        Assert.True(_term.Exists);
        Assert.Equal(5, KeptDay);
        Assert.Empty(_term.Load().Warnings);

        File.WriteAllText(Path.Combine(_folder.FullName, "dojo1.json"), "{");
        Assert.Equal(4, KeptDay);
    }

    /// <summary>A write that cannot finish says so and leaves the term as it was.</summary>
    [Fact]
    public void AFailedWriteLeavesTheTermAlone()
    {
        _term.Write(Day(1));
        using (new FileStream(_term.TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Assert.NotNull(_term.Write(Day(2)));
        }

        Assert.Equal(1, KeptDay);
        Assert.Empty(_term.Load().Warnings);
    }

    /// <summary>A save another program holds is not a broken one: a day is not given up for it.</summary>
    [Fact]
    public void ASaveThatIsHeldIsNotReadFromTheCopy()
    {
        _term.Write(Day(1));
        _term.Write(Day(2));
        using (new FileStream(_term.Path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(_term.Load().Succeeded);
        }

        Assert.Equal(2, KeptDay);
    }

    [Fact]
    public void ADeletedTermLeavesNothingToFallBackInto()
    {
        _term.Write(Day(1));
        _term.Write(Day(2));
        File.WriteAllText(_term.TempPath, Day(3));

        Assert.Null(_term.Delete());

        Assert.False(_term.Exists);
        Assert.Empty(_folder.GetFiles());
    }
}

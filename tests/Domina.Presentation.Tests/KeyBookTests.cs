namespace Domina.Presentation.Tests;

/// <summary>
/// The keys and the window: no act is ever left without a key, no key does two things, and a broken file
/// gives back the set the game came with.
/// </summary>
public class KeyBookTests
{
    private const long Escape = 4194305;
    private const long Enter = 4194309;
    private const long Space = 32;
    private const long LetterK = 75;

    [Fact]
    public void TheBuiltSetIsTheProjectsOwn()
    {
        KeyBook book = new();

        Assert.True(book.IsAsBuilt);
        Assert.Equal(
            [Enter, Escape, Space, 4194323, 4194324],
            KeyBook.Acts.Select(book.KeyOf));
        Assert.Equal([0, 1, 6, 9, 10], KeyBook.Acts.Select(book.ButtonOf));
    }

    [Fact]
    public void AFreeKeyIsSimplyTaken()
    {
        KeyBook book = new();

        KeyAnswer answer = book.AskKey(HandAct.StopTheWorld, LetterK);

        Assert.Null(answer.Refused);
        Assert.Null(answer.Traded);
        Assert.Equal(LetterK, book.KeyOf(HandAct.StopTheWorld));
        Assert.False(book.IsAsBuilt);
    }

    [Fact]
    public void AKeyInUseIsTraded()
    {
        KeyBook book = new();

        KeyAnswer answer = book.AskKey(HandAct.Take, Space);

        Assert.Equal(HandAct.StopTheWorld, answer.Traded);
        Assert.Equal(Space, book.KeyOf(HandAct.Take));
        Assert.Equal(Enter, book.KeyOf(HandAct.StopTheWorld));
    }

    [Fact]
    public void AButtonInUseIsTraded()
    {
        KeyBook book = new();

        Assert.Equal(HandAct.Close, book.AskButton(HandAct.Take, 1).Traded);
        Assert.Equal(0, book.ButtonOf(HandAct.Close));
    }

    [Theory]
    [InlineData(4194319)] // left
    [InlineData(4194322)] // down
    [InlineData(4194306)] // Tab
    [InlineData(4194325)] // Shift
    [InlineData(4194329)] // Caps Lock
    [InlineData(350)] // S with a cedilla, which the bundled face does not carry
    [InlineData(0)]
    [InlineData(8388607)] // the engine's "unknown"
    public void AKeyThatCannotBeGivenIsRefusedInWords(long key)
    {
        KeyBook book = new();

        Assert.False(string.IsNullOrEmpty(book.AskKey(HandAct.Take, key).Refused));
        Assert.True(book.IsAsBuilt);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(11)]
    [InlineData(14)]
    [InlineData(-1)]
    [InlineData(20)]
    public void AButtonThatCannotBeGivenIsRefusedInWords(int button)
    {
        KeyBook book = new();

        Assert.False(string.IsNullOrEmpty(book.AskButton(HandAct.Take, button).Refused));
        Assert.True(book.IsAsBuilt);
    }

    [Fact]
    public void TheTwoEntersAreOneKey()
    {
        KeyBook book = new();

        Assert.Equal(HandAct.Take, book.AskKey(HandAct.StopTheWorld, KeyBook.KeypadEnter).Traded);
        Assert.Equal(KeyBook.MainEnter, book.KeyOf(HandAct.StopTheWorld));
    }

    [Fact]
    public void AWrittenSetComesBack()
    {
        KeyBook made = new();
        made.AskKey(HandAct.Close, LetterK);
        made.AskButton(HandAct.PageUp, 7);

        KeyBook read = new();

        Assert.True(read.Read(made.KeyOf, act => made.ButtonOf(act)));
        Assert.Equal(KeyBook.Acts.Select(made.KeyOf), KeyBook.Acts.Select(read.KeyOf));
        Assert.Equal(KeyBook.Acts.Select(made.ButtonOf), KeyBook.Acts.Select(read.ButtonOf));
    }

    [Fact]
    public void ABrokenSetIsNotTakenInHalves()
    {
        KeyBook built = new();
        KeyBook read = new();

        Assert.False(read.Read(_ => Space, act => built.ButtonOf(act)));
        Assert.True(read.IsAsBuilt);
        Assert.False(read.Read(built.KeyOf, _ => long.MaxValue));
        Assert.True(read.IsAsBuilt);
        Assert.False(read.Read(act => act == HandAct.Take ? 0 : built.KeyOf(act), act => built.ButtonOf(act)));
        Assert.True(read.IsAsBuilt);
    }

    [Fact]
    public void EverythingGoesBack()
    {
        KeyBook book = new();
        book.AskKey(HandAct.Close, LetterK);
        book.AskButton(HandAct.Close, 3);

        book.PutBack();

        Assert.True(book.IsAsBuilt);
    }

    [Fact]
    public void OnlySizesThatFitAreOffered()
    {
        IReadOnlyList<(int Width, int Height)> offered = WindowSizes.On(1920, 1040);

        Assert.Contains((1600, 900), offered);
        Assert.DoesNotContain((1920, 1080), offered);
        Assert.Equal([(1280, 720)], WindowSizes.On(800, 600));
    }

    [Fact]
    public void TheSizesGoRoundAndStartFromADraggedWindowToo()
    {
        IReadOnlyList<(int Width, int Height)> offered = WindowSizes.On(1920, 1040);

        Assert.Equal((1280, 800), WindowSizes.After((1280, 720), offered));
        Assert.Equal((1280, 720), WindowSizes.After((1600, 900), offered));
        Assert.Equal((1600, 900), WindowSizes.After((1500, 850), offered));
        Assert.Equal((1280, 720), WindowSizes.After((1910, 1030), offered));
    }

    [Theory]
    [InlineData(1600, 900, true)]
    [InlineData(3840, 2160, false)]
    [InlineData(-5, 0, false)]
    public void AWrittenSizeMustStillFitTheScreen(int width, int height, bool sound) =>
        Assert.Equal(sound, WindowSizes.Sound(width, height, 1920, 1040));
}

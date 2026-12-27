using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Text;

[Collection(OneLanguageAtATime.Name)]
public class PhraseTests
{
    [Fact]
    public void EnglishIsSpokenUntilToldOtherwise() => Assert.Equal(Language.English, Speech.Now);

    [Fact]
    public void APhraseIsSaidInTheLanguageSpokenNow()
    {
        Phrase day = new("day", "gün");
        Assert.Equal("day", day.ToString());
        Assert.Equal("day", day.With());

        using (OneLanguageAtATime.Speak(Language.Turkish))
        {
            Assert.Equal("gün", day.ToString());
            Assert.Equal("gün", day.With());
            Assert.Equal("day", day.In(Language.English));
        }

        Assert.Equal("day", day.ToString());
    }

    [Fact]
    public void ATodoSaysItsEnglishInEveryLanguage()
    {
        Phrase todo = Phrase.Todo("{n:day|days} left");
        Assert.True(todo.IsTodo);
        Assert.False(new Phrase("day", "gün").IsTodo);
        Assert.Equal("2 days left", todo.In(Language.Turkish, ("n", 2)));
        Assert.Equal(todo.Written(Language.English), todo.Written(Language.Turkish));
    }

    [Theory]
    [InlineData(0, "0 days", "0 gün")]
    [InlineData(1, "1 day", "1 gün")]
    [InlineData(5, "5 days", "5 gün")]
    [InlineData(1000, "1000 days", "1000 gün")]
    public void AFigureBringsItsWord(int days, string english, string turkish)
    {
        Phrase phrase = new("{n:day|days}", "{n} gün");
        Assert.Equal(english, phrase.In(Language.English, ("n", days)));
        Assert.Equal(turkish, phrase.In(Language.Turkish, ("n", days)));
        Assert.Equal(english, phrase.In(Language.English, ("n", (long)days)));
    }

    [Theory]
    [InlineData(1, "one man is asked for, after his strike")]
    [InlineData(3, "3 men are asked for, after their strike")]
    public void AWordCanBeChosenWithoutPrintingTheFigure(int men, string said) => Assert.Equal(
        said,
        Phrase.Todo("{n?one man|# men} {n?is|are} asked for, after {n?his|their} strike").With(("n", men)));

    [Fact]
    public void ANumberIsWrittenAsItsLanguageWritesIt()
    {
        Phrase fee = new("fee ×{x:0.00}, {y}", "ücret ×{x:0.00}, {y}");
        Assert.Equal("fee ×1.13, 0.5", fee.In(Language.English, ("x", 1.125), ("y", 0.5)));
        Assert.Equal("ücret ×1,13, 0,5", fee.In(Language.Turkish, ("x", 1.125), ("y", 0.5)));

        Phrase signed = Phrase.Todo("{x:+0.#;-0.#;0}");
        Assert.Equal("-0,4", signed.In(Language.Turkish, ("x", -0.4)));
        Assert.Equal("+6", signed.In(Language.English, ("x", 6.0)));
    }

    [Fact]
    public void ATurkishEndingIsPutOnWhateverFillsTheHole()
    {
        Phrase struck = new(
            "{taker} strikes the {weapon} out of {name}'s hands",
            "{taker}, {name~gen} elindeki {weapon~acc.noun} düşürdü");
        (string, object?)[] holes = [("taker", "Goro"), ("name", "Ayame"), ("weapon", "katana")];
        Assert.Equal("Goro strikes the katana out of Ayame's hands", struck.In(Language.English, holes));
        Assert.Equal("Goro, Ayame'nin elindeki katanayı düşürdü", struck.In(Language.Turkish, holes));

        Assert.Equal("1,5'e 40'tan", new Phrase("{x:0.0} {n}", "{x:0.0~dat} {n~abl}")
            .In(Language.Turkish, ("x", 1.5), ("n", 40)));
    }

    [Fact]
    public void APhraseInsideAnotherIsSaidInTheSameLanguage()
    {
        Phrase outer = new("a {what} job", "{what} iş");
        Phrase inner = new("hard", "zor");
        Assert.Equal("zor iş", outer.In(Language.Turkish, ("what", inner)));
        Assert.Equal("a hard job", outer.In(Language.English, ("what", inner)));
    }

    [Fact]
    public void ABraceCanBePrinted() => Assert.Equal("{a} {b", Phrase.Todo("{{a}} {{{x}").With(("x", "b")));

    [Fact]
    public void WhatFillsAHoleIsNotReadForHolesItself() =>
        Assert.Equal("{n} is here", Phrase.Todo("{name} is here").With(("name", "{n}")));

    [Fact]
    public void AMissingAndAStrayHoleAreBothRefusedInEitherLanguage()
    {
        // The Turkish has no use for the figure, and the caller is held to the English all the same.
        Phrase phrase = new("{name} and {n:other|others}", "{name} ve başkaları");
        foreach (Language language in Enum.GetValues<Language>())
        {
            Assert.Throws<ArgumentException>(() => phrase.In(language, ("name", "Ren")));
            Assert.Throws<ArgumentException>(() => phrase.In(language, ("name", "Ren"), ("n", 1), ("m", 1)));
        }

        Assert.Equal("Ren ve başkaları", phrase.In(Language.Turkish, ("name", "Ren"), ("n", 2)));
    }

    [Fact]
    public void OnlyAWholeNumberIsCounted() =>
        Assert.Throws<ArgumentException>(() => Phrase.Todo("{n:day|days}").With(("n", 1.5)));

    [Fact]
    public void WithItsHolesUnfilledItShowsThemAndDoesNotThrow() =>
        Assert.Equal("{n:day|days}", Phrase.Todo("{n:day|days}").ToString());

    [Theory]
    [InlineData("{")]
    [InlineData("}")]
    [InlineData("{}")]
    [InlineData("{n")]
    [InlineData("n}")]
    [InlineData("{a b}")]
    [InlineData("{n:}")]
    [InlineData("{n?one}")]
    [InlineData("{n:a|b|c}")]
    [InlineData("{n~gen}")]
    public void ASentenceThatCannotBeReadIsRefusedWhenItIsMade(string english) =>
        Assert.Throws<ArgumentException>(() => Phrase.Todo(english));

    [Theory]
    [InlineData("{name~ins}")]
    [InlineData("{name~}")]
    [InlineData("{name~acc.verb}")]
    [InlineData("{name~acc|dat}")]
    [InlineData("{other}")]
    public void ATurkishThatCannotBeReadOrFilledIsRefusedToo(string turkish) =>
        Assert.Throws<ArgumentException>(() => new Phrase("{name}", turkish));

    [Fact]
    public void ItsHolesCanBeAskedForByLanguage()
    {
        Phrase phrase = new("{b} {a} {b?x|y}", "{a~dat}");
        Assert.Equal(["b", "a"], phrase.Holes(Language.English));
        Assert.Equal(["a"], phrase.Holes(Language.Turkish));
    }

    [Fact]
    public void ACapitalIsTheLanguagesOwn()
    {
        Assert.Equal("Iron", Speech.Capital("iron"));
        Assert.Equal("İnce", Speech.Capital("ince", Language.Turkish));
        Assert.Equal("Ilık", Speech.Capital("ılık", Language.Turkish));
        Assert.Equal(string.Empty, Speech.Capital(string.Empty));
    }

    [Fact]
    public void AHeadingInCapitalsIsTheLanguagesOwn()
    {
        Assert.Equal("THE THROWING SLOT — ONE THING ONLY", Speech.Upper("The throwing slot — one thing only"));
        Assert.Equal("Ō-YOROI", Speech.Upper("Ō-yoroi"));
        Assert.Equal("İKİ KILIÇ", Speech.Upper("iki kılıç", Language.Turkish));

        using (OneLanguageAtATime.Speak(Language.Turkish))
        {
            Assert.Equal("İŞ", Speech.Upper("iş"));
        }
    }
}

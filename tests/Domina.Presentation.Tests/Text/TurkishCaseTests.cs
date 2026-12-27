using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Text;

/// <summary>
/// The endings, checked against words written out by hand.
/// </summary>
/// <remarks>Turkish words stand here as test data; none of them is a text of the game.</remarks>
public class TurkishCaseTests
{
    [Theory]
    // The eight vowels, before a consonant and at the end.
    [InlineData("Kaan", "Kaan'ın", "Kaan'ı", "Kaan'a", "Kaan'da", "Kaan'dan")]
    [InlineData("Ren", "Ren'in", "Ren'i", "Ren'e", "Ren'de", "Ren'den")]
    [InlineData("Işıl", "Işıl'ın", "Işıl'ı", "Işıl'a", "Işıl'da", "Işıl'dan")]
    [InlineData("Shin", "Shin'in", "Shin'i", "Shin'e", "Shin'de", "Shin'den")]
    [InlineData("Ton", "Ton'un", "Ton'u", "Ton'a", "Ton'da", "Ton'dan")]
    [InlineData("Gör", "Gör'ün", "Gör'ü", "Gör'e", "Gör'de", "Gör'den")]
    [InlineData("Jun", "Jun'un", "Jun'u", "Jun'a", "Jun'da", "Jun'dan")]
    [InlineData("Gün", "Gün'ün", "Gün'ü", "Gün'e", "Gün'de", "Gün'den")]
    [InlineData("Hana", "Hana'nın", "Hana'yı", "Hana'ya", "Hana'da", "Hana'dan")]
    [InlineData("Ayame", "Ayame'nin", "Ayame'yi", "Ayame'ye", "Ayame'de", "Ayame'den")]
    [InlineData("Kapı", "Kapı'nın", "Kapı'yı", "Kapı'ya", "Kapı'da", "Kapı'dan")]
    [InlineData("Kenji", "Kenji'nin", "Kenji'yi", "Kenji'ye", "Kenji'de", "Kenji'den")]
    [InlineData("Goro", "Goro'nun", "Goro'yu", "Goro'ya", "Goro'da", "Goro'dan")]
    [InlineData("Banliyö", "Banliyö'nün", "Banliyö'yü", "Banliyö'ye", "Banliyö'de", "Banliyö'den")]
    [InlineData("Haru", "Haru'nun", "Haru'yu", "Haru'ya", "Haru'da", "Haru'dan")]
    [InlineData("Ütü", "Ütü'nün", "Ütü'yü", "Ütü'ye", "Ütü'de", "Ütü'den")]
    // The last vowel decides, whatever came before it.
    [InlineData("Kurogane", "Kurogane'nin", "Kurogane'yi", "Kurogane'ye", "Kurogane'de", "Kurogane'den")]
    [InlineData("Ayabe", "Ayabe'nin", "Ayabe'yi", "Ayabe'ye", "Ayabe'de", "Ayabe'den")]
    public void AProperNameTakesItsEndingAfterAnApostrophe(
        string name, string genitive, string accusative, string dative, string locative, string ablative) =>
        Assert.Equal(
            [genitive, accusative, dative, locative, ablative],
            Enum.GetValues<TurkishSuffix>().Select(suffix => TurkishCase.Name(name, suffix)));

    [Theory]
    [InlineData("Yusuf", "Yusuf'ta", "Yusuf'tan")]
    [InlineData("Ganymedes", "Ganymedes'te", "Ganymedes'ten")]
    [InlineData("Ahmet", "Ahmet'te", "Ahmet'ten")]
    [InlineData("Burak", "Burak'ta", "Burak'tan")]
    [InlineData("Koç", "Koç'ta", "Koç'tan")]
    [InlineData("Barış", "Barış'ta", "Barış'tan")]
    [InlineData("Salih", "Salih'te", "Salih'ten")]
    [InlineData("Recep", "Recep'te", "Recep'ten")]
    [InlineData("Eric", "Eric'te", "Eric'ten")]
    [InlineData("Max", "Max'ta", "Max'tan")]
    [InlineData("Murad", "Murad'da", "Murad'dan")]
    [InlineData("Kenzaburō", "Kenzaburō'da", "Kenzaburō'dan")]
    public void AVoicelessLastConsonantHardensTheD(string name, string locative, string ablative)
    {
        Assert.Equal(locative, TurkishCase.Name(name, TurkishSuffix.Locative));
        Assert.Equal(ablative, TurkishCase.Name(name, TurkishSuffix.Ablative));
    }

    [Theory]
    [InlineData("Shichirō", "Shichirō'nun", "Shichirō'ya")]
    [InlineData("Ryū", "Ryū'nun", "Ryū'ya")]
    [InlineData("KYŌ", "KYŌ'nun", "KYŌ'ya")]
    [InlineData("Ryūn", "Ryūn'un", "Ryūn'a")]
    [InlineData("Kâmil", "Kâmil'in", "Kâmil'e")]
    [InlineData("Zoë", "Zoë'nin", "Zoë'ye")]
    public void ALongOrMarkedVowelHarmonisesAsThePlainOne(string name, string genitive, string dative)
    {
        Assert.Equal(genitive, TurkishCase.Name(name, TurkishSuffix.Genitive));
        Assert.Equal(dative, TurkishCase.Name(name, TurkishSuffix.Dative));
    }

    [Theory]
    [InlineData("KENJI", "KENJI'nin")]
    [InlineData("ALİ", "ALİ'nin")]
    [InlineData("IŞIK", "IŞIK'ın")]
    [InlineData("KIRŞ", "KIRŞ'ın")]
    [InlineData("Işık", "Işık'ın")]
    [InlineData("KIZIL", "KIZIL'in")] // Known to be wrong: nothing in the spelling says it is Turkish.
    public void ACapitalIIsReadByTheLettersAroundIt(string name, string genitive) =>
        Assert.Equal(genitive, TurkishCase.Name(name, TurkishSuffix.Genitive));

    [Theory]
    [InlineData("Kenny", "Kenny'nin")]
    [InlineData("Lynn", "Lynn'in")]
    [InlineData("Tolgay", "Tolgay'ın")]
    [InlineData("Kyoto", "Kyoto'nun")]
    public void AYIsAVowelOnlyWhereNoneIsBesideIt(string name, string genitive) =>
        Assert.Equal(genitive, TurkishCase.Name(name, TurkishSuffix.Genitive));

    [Theory]
    [InlineData("0", "0'a", "0'dan")]
    [InlineData("1", "1'e", "1'den")]
    [InlineData("2", "2'ye", "2'den")]
    [InlineData("3", "3'e", "3'ten")]
    [InlineData("4", "4'e", "4'ten")]
    [InlineData("5", "5'e", "5'ten")]
    [InlineData("6", "6'ya", "6'dan")]
    [InlineData("7", "7'ye", "7'den")]
    [InlineData("8", "8'e", "8'den")]
    [InlineData("9", "9'a", "9'dan")]
    [InlineData("10", "10'a", "10'dan")]
    [InlineData("20", "20'ye", "20'den")]
    [InlineData("30", "30'a", "30'dan")]
    [InlineData("40", "40'a", "40'tan")]
    [InlineData("50", "50'ye", "50'den")]
    [InlineData("60", "60'a", "60'tan")]
    [InlineData("70", "70'e", "70'ten")]
    [InlineData("80", "80'e", "80'den")]
    [InlineData("90", "90'a", "90'dan")]
    [InlineData("13", "13'e", "13'ten")]
    [InlineData("100", "100'e", "100'den")]
    [InlineData("1000", "1000'e", "1000'den")]
    [InlineData("50000", "50000'e", "50000'den")]
    [InlineData("1000000", "1000000'a", "1000000'dan")]
    [InlineData("1000000000", "1000000000'a", "1000000000'dan")]
    [InlineData("1,13", "1,13'e", "1,13'ten")]
    [InlineData("%50", "%50'ye", "%50'den")]
    [InlineData("Kenji 2", "Kenji 2'ye", "Kenji 2'den")]
    [InlineData("Kaan99", "Kaan99'a", "Kaan99'dan")]
    [InlineData("Kaan_00", "Kaan_00'a", "Kaan_00'dan")]
    public void AFigureIsReadAloudAndItsLastWordDecides(string figure, string dative, string ablative)
    {
        Assert.Equal(dative, TurkishCase.Name(figure, TurkishSuffix.Dative));
        Assert.Equal(ablative, TurkishCase.Name(figure, TurkishSuffix.Ablative));
    }

    [Theory]
    [InlineData("TBMM", "TBMM'nin", "TBMM'ye", "TBMM'de")]
    [InlineData("xqzk", "xqzk'nin", "xqzk'ye", "xqzk'de")]
    [InlineData("Brx", "Brx'in", "Brx'e", "Brx'te")]
    [InlineData("侍", "侍'nin", "侍'ye", "侍'de")]
    [InlineData("___", "___'nin", "___'ye", "___'de")]
    [InlineData("Kaan__", "Kaan__'ın", "Kaan__'a", "Kaan__'da")]
    public void ANameWithNothingToHarmoniseWithIsReadByItsLetters(
        string name, string genitive, string dative, string locative)
    {
        Assert.Equal(genitive, TurkishCase.Name(name, TurkishSuffix.Genitive));
        Assert.Equal(dative, TurkishCase.Name(name, TurkishSuffix.Dative));
        Assert.Equal(locative, TurkishCase.Name(name, TurkishSuffix.Locative));
    }

    [Theory]
    [InlineData("katana", "katanayı", "katananın", "katanadan")]
    [InlineData("nodachi", "nodachiyi", "nodachinin", "nodachiden")]
    [InlineData("mızrak", "mızrağı", "mızrağın", "mızraktan")]
    [InlineData("kılıç", "kılıcı", "kılıcın", "kılıçtan")]
    [InlineData("kitap", "kitabı", "kitabın", "kitaptan")]
    [InlineData("kepenk", "kepengi", "kepengin", "kepenkten")]
    [InlineData("ok", "oku", "okun", "oktan")]
    [InlineData("top", "topu", "topun", "toptan")]
    [InlineData("sepet", "sepeti", "sepetin", "sepetten")]
    public void ACommonNounIsJoinedToItsEndingAndSoftens(
        string noun, string accusative, string genitive, string ablative)
    {
        Assert.Equal(accusative, TurkishCase.Noun(noun, TurkishSuffix.Accusative));
        Assert.Equal(genitive, TurkishCase.Noun(noun, TurkishSuffix.Genitive));
        Assert.Equal(ablative, TurkishCase.Noun(noun, TurkishSuffix.Ablative));
    }

    [Fact]
    public void AProperNameIsNeverRespelled() =>
        Assert.Equal("Burak'ın", TurkishCase.Name("Burak", TurkishSuffix.Genitive));

    [Fact]
    public void NothingTakesNoEnding()
    {
        Assert.Equal(string.Empty, TurkishCase.Name(string.Empty, TurkishSuffix.Dative));
        Assert.Equal(string.Empty, TurkishCase.Noun(string.Empty, TurkishSuffix.Dative));
    }

    [Fact]
    public void TheTwoIsKeepTheirDots()
    {
        Assert.Equal("İIŞĞÜÖÇ", TurkishCase.Upper("iışğüöç"));
        Assert.Equal("iışğüöç", TurkishCase.Lower("İIŞĞÜÖÇ"));
        Assert.Equal("SHICHIRŌ".Replace('I', 'İ'), TurkishCase.Upper("shichirō"));
    }
}

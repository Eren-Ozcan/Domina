using System.Text;

namespace Domina.Chat.Tests;

/// <summary>Reading Twitch's lines. The long ones are the examples of dev.twitch.tv/docs/chat/irc.</summary>
public class TwitchIrcLineTests
{
    private static TwitchIrcLine Parse(string text)
    {
        Assert.True(TwitchIrcLine.TryParse(text, out TwitchIrcLine? line));
        return line;
    }

    [Fact]
    public void ALineIsTakenApart()
    {
        TwitchIrcLine line = Parse(
            "@badge-info=;badges=staff/1,bits/1000;bits=100;color=;display-name=ronni;emotes=;"
            + "id=b34ccfc7-4977-403a-8a94-33c6bac34fb8;mod=0;room-id=12345678 "
            + ":ronni!ronni@ronni.tmi.twitch.tv PRIVMSG #ronni :cheer100 : for you");

        Assert.Equal("PRIVMSG", line.Command);
        Assert.Equal("ronni", line.Login);
        Assert.Equal(["#ronni", "cheer100 : for you"], line.Parameters);
        Assert.Equal("100", line.Tag("bits"));
        Assert.Equal("staff/1,bits/1000", line.Tag("badges"));
        Assert.Equal(string.Empty, line.Tag("color"));
        Assert.Equal(string.Empty, line.Tag("no-such-tag"));
        Assert.Contains("color", line.TagNames);
    }

    [Fact]
    public void AServerLineHasNoLogin()
    {
        TwitchIrcLine line = Parse(":tmi.twitch.tv 366 foo #bar :End of /NAMES list");

        Assert.Equal(string.Empty, line.Login);
        Assert.Equal("#bar", line.Parameter(1));
        Assert.Equal(string.Empty, line.Parameter(9));
    }

    [Theory]
    [InlineData(@"a\sb", "a b")]
    [InlineData(@"a\:b", "a;b")]
    [InlineData(@"a\\sb", @"a\sb")]
    [InlineData(@"a\r\nb", "a\r\nb")]
    [InlineData(@"a\b", "ab")]
    [InlineData(@"end\", "end")]
    [InlineData("a=b", "a=b")]
    public void TagEscapesAreUndone(string sent, string meant) =>
        Assert.Equal(meant, Parse($"@k={sent} PING").Tag("k"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("@")]
    [InlineData("@a=b")]
    [InlineData("@a=b ")]
    [InlineData(":")]
    [InlineData(":only.a.prefix")]
    [InlineData("@;=;==; :x")]
    [InlineData("::: :::")]
    [InlineData("\u0000\u0001")]
    public void ALineWithoutACommandIsRefused(string? text) =>
        Assert.False(TwitchIrcLine.TryParse(text, out _));

    [Fact]
    public void NoLineMadeOfTheProtocolsOwnCharactersThrows()
    {
        const string Alphabet = "@:;=\\ !#sP1\r\u0001\ud83d";
        Random random = new(5);
        for (int i = 0; i < 20_000; i++)
        {
            char[] text = new char[random.Next(0, 24)];
            for (int c = 0; c < text.Length; c++)
            {
                text[c] = Alphabet[random.Next(Alphabet.Length)];
            }

            if (TwitchIrcLine.TryParse(new string(text), out TwitchIrcLine? line))
            {
                Assert.NotEmpty(line.Command);
                Assert.NotNull(line.Login);
            }
        }
    }

    [Fact]
    public void LinesAreWholeWhereverTheReadsAreCut()
    {
        const string Sent = "PING :one\r\n\r\n:a!a@a PRIVMSG #b :侍 🗡 é\r\nLAST\n";
        byte[] bytes = Encoding.UTF8.GetBytes(Sent);

        for (int size = 1; size <= bytes.Length; size++)
        {
            TwitchLineBuffer buffer = new();
            List<string> lines = [];
            foreach (byte[] piece in bytes.Chunk(size))
            {
                lines.AddRange(buffer.Append(piece));
            }

            Assert.Equal(["PING :one", ":a!a@a PRIVMSG #b :侍 🗡 é", "LAST"], lines);
        }
    }

    [Fact]
    public void AnEndlessLineIsThrownAwayAndTheNextOneIsRead()
    {
        TwitchLineBuffer buffer = new();
        byte[] flood = Encoding.UTF8.GetBytes(new string('x', TwitchLineBuffer.MaxLineLength));

        Assert.Empty(buffer.Append(flood));
        Assert.Empty(buffer.Append(flood));
        Assert.Equal(["PING"], buffer.Append("tail\r\nPING\r\n"u8));
    }

    [Fact]
    public void BytesThatAreNotTextDoNotThrow()
    {
        TwitchLineBuffer buffer = new();

        Assert.Single(buffer.Append([0xFF, 0xC0, 0x80, (byte)'\n']));
    }
}

using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class HomecomingLinesTests
{
    [Theory]
    [InlineData(WarriorPath.Blade, "blade")]
    [InlineData(WarriorPath.Stone, "stone")]
    [InlineData(WarriorPath.Shadow, "shadow")]
    [InlineData(WarriorPath.None, "")]
    public void TheWordBesideHisNameIsHisPathUntilHeFalls(WarriorPath path, string said)
    {
        Assert.Equal(said, HomecomingLines.Trade(alive: true, path));
        Assert.Equal("fallen", HomecomingLines.Trade(alive: false, path));
    }
}

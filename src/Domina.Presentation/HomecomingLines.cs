using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>What the sheet of a fight that is over says by a rule of its own.</summary>
public static class HomecomingLines
{
    /// <summary>The word beside his name: his path, or what he is now instead.</summary>
    public static string Trade(bool alive, WarriorPath path) =>
        !alive ? RosterText.FallenCaption.ToString() : path switch
        {
            WarriorPath.Blade => HomecomingText.Blade.ToString(),
            WarriorPath.Stone => HomecomingText.Stone.ToString(),
            WarriorPath.Shadow => HomecomingText.Shadow.ToString(),
            _ => string.Empty,
        };
}

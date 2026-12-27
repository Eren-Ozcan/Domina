using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>What the screen says of a save that did not load, or did not load whole.</summary>
public static class LoadLines
{
    /// <summary>Everything a load has to tell, a line each.</summary>
    public static string Say(IEnumerable<LoadWarning> warnings) => string.Join('\n', warnings.Select(Say));

    /// <summary>One thing a load could not carry.</summary>
    public static string Say(LoadWarning warning)
    {
        ArgumentNullException.ThrowIfNull(warning);

        (string, object?) id = ("id", warning.Number);
        (string, object?) name = ("name", warning.Name);
        (string, object?) given = ("given", warning.Given);
        (string, object?) problem = ("problem", warning.Problem);

        return warning.Trouble switch
        {
            LoadTrouble.NoSave => LoadText.NoSave.ToString(),
            LoadTrouble.EmptySlot => LoadText.EmptySlot.ToString(),
            LoadTrouble.CannotOpen => LoadText.CannotOpen.With(problem),
            LoadTrouble.EmptySave => LoadText.EmptySave.ToString(),
            LoadTrouble.Unreadable => LoadText.Unreadable.With(problem),
            LoadTrouble.EmptyObject => LoadText.EmptyObject.ToString(),
            LoadTrouble.CannotRestore => LoadText.CannotRestore.With(problem),
            LoadTrouble.OlderLoaded => LoadText.OlderLoaded.ToString(),
            LoadTrouble.NewerVersion => LoadText.NewerVersion.With(
                ("version", warning.Number), ("known", DojoSnapshot.CurrentVersion)),
            LoadTrouble.InvalidDay => LoadText.InvalidDay.With(("day", warning.Number)),
            LoadTrouble.UnknownTrial => LoadText.UnknownTrial.With(("rules", warning.Name)),
            LoadTrouble.EmptyRecord => LoadText.EmptyRecord.ToString(),
            LoadTrouble.ManSkipped => LoadText.ManSkipped.With(id, problem),
            LoadTrouble.ArmourMissing => LoadText.ArmourMissing.With(id),
            LoadTrouble.IdTaken => LoadText.IdTaken.With(id),
            LoadTrouble.Unnamed => LoadText.Unnamed.With(id, given),
            LoadTrouble.NameTaken => LoadText.NameTaken.With(name, given),
            LoadTrouble.SummonsDropped => LoadText.SummonsDropped.With(name),
            LoadTrouble.PostEmptied => LoadText.PostEmptied.With(name, ("post", Post(warning.Post))),

            // A trouble added since still says something.
            _ => warning.ToString(),
        };
    }

    private static string Post(StaffRole role) => role switch
    {
        StaffRole.DrillMaster => LoadText.DrillMaster.ToString(),
        StaffRole.KataMaster => LoadText.KataMaster.ToString(),
        StaffRole.WeaponMaster => LoadText.WeaponMaster.ToString(),
        _ => SchoolModel.RoleName(role),
    };
}

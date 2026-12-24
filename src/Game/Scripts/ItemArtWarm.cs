using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>A print that is not made yet: how to make it, on any thread, and how to keep it, on the main one.</summary>
/// <param name="Key">What print it is. Two jobs with one key are one print.</param>
internal sealed record ItemArtJob(object Key, Func<Image> Make, Action<Image> Keep)
{
    /// <summary>Makes what is still missing of these at once, each on a thread of its own, and waits for them.</summary>
    /// <remarks>For a fight about to be shown: most of it was printed in the yard, and the rest is worth one breath.</remarks>
    public static void MakeAll(IEnumerable<ItemArtJob?> jobs)
    {
        (ItemArtJob Job, Task<Image> Made)[] all =
            [.. jobs.OfType<ItemArtJob>().DistinctBy(job => job.Key).Select(job => (job, Task.Run(job.Make)))];
        foreach ((ItemArtJob job, Task<Image> made) in all)
        {
            job.Keep(made.Result);
        }
    }
}

/// <summary>
/// Prints the art the sheets show before a sheet asks for it, beside the game while the yard is walked.
/// </summary>
/// <remarks>
/// A print is made once and kept, so the first opening of a sheet used to pay for all of them together. The
/// printing is plain arithmetic and is done on a thread of its own, one print at a time; the frame only takes in
/// the finished one. Nothing depends on this having run: a sheet opened before its prints are ready makes the
/// missing ones itself.
/// </remarks>
public sealed partial class ItemArtWarm : Node
{
    /// <summary>The head of a man on a card.</summary>
    private const int CardHead = 54;

    private IEnumerator<ItemArtJob?>? _work;
    private ItemArtJob? _job;
    private Task<Image>? _making;

    /// <summary>Starts over with the men of this dojo. What is printed already is passed over.</summary>
    public void Begin(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _work = Work(dojo).GetEnumerator();
        SetProcess(true);
    }

    /// <inheritdoc/>
    public override void _Ready() => SetProcess(_work is not null);

    /// <inheritdoc/>
    public override void _ExitTree() => _making?.Wait();

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        if (_making is { IsCompleted: false })
        {
            return;
        }

        if (_making is not null)
        {
            _job!.Keep(_making.Result);
            _making = null;
        }

        while (_work is not null && _work.MoveNext())
        {
            if (_work.Current is ItemArtJob job)
            {
                _job = job;
                _making = Task.Run(job.Make);
                return;
            }
        }

        _work = null;
        SetProcess(false);
    }

    private IEnumerable<ItemArtJob?> Work(DojoState dojo)
    {
        // The names are read off now: the roster may change while this is going on.
        (WarriorLook Look, WarriorKit Kit, bool Eye, ItemArtKind Weapon)[] men =
        [
            .. dojo.Roster.Living.Select(man => (
                WarriorLook.Of(man.Warrior),
                WarriorKit.Of(man.Warrior),
                man.Warrior.HasDisability(BodyPart.Eye),
                ItemArtKinds.Of(man.Warrior.Weapon))),
        ];
        WarriorLook[] cart = [.. dojo.Recruits.Select(man => WarriorLook.Of(man.Name))];
        Vector2I chip = Pixels(CardHead, CardHead);

        // The men on the ground come first: the yard is the first thing seen.
        foreach ((WarriorLook look, WarriorKit kit, bool eye, ItemArtKind weapon) in men)
        {
            yield return FaceArt.WornAhead(look, kit.Head, eye);
            yield return FaceArt.InHandAhead(weapon);
        }

        foreach ((WarriorLook look, WarriorKit kit, bool eye, ItemArtKind weapon) in men)
        {
            yield return FaceArt.ChipAhead(look, chip.X, chip.Y, eye, kit.Head);
        }

        foreach (WarriorLook look in cart)
        {
            yield return FaceArt.ChipAhead(look, chip.X, chip.Y, eyeLost: false, PlateWeight.Bare);
            yield return FaceArt.WornAhead(look, PlateWeight.Bare, eyeLost: false);
        }

        // Both sides of a fight he may walk into today, as the field and the cards over it show them.
        foreach (ItemArtJob? job in FightArt.Needed([.. dojo.Roster.Living.Select(man => man.Warrior)], enemy: false, Pixels))
        {
            yield return job;
        }

        foreach (ItemArtJob? job in dojo.Board.SelectMany(offer => FightArt.Needed(offer.Enemies, enemy: true, Pixels)))
        {
            yield return job;
        }

        foreach ((ItemArtKind kind, Vector2 size, bool plate, bool greyToo) in Things())
        {
            Vector2I pixels = Pixels(size.X - (plate ? 6 : 0), size.Y - (plate ? 6 : 0));
            yield return ItemArt.Ahead(kind, pixels.X, pixels.Y);
            if (greyToo)
            {
                yield return ItemArt.Ahead(kind, pixels.X, pixels.Y, grey: true);
            }
        }
    }

    /// <summary>Everything a sheet can lay out, at the size it lays it out at.</summary>
    private static IEnumerable<(ItemArtKind Kind, Vector2 Size, bool Plate, bool GreyToo)> Things()
    {
        ItemArtKind[] weapons =
        [
            ItemArtKind.Katana, ItemArtKind.Nodachi, ItemArtKind.Yari, ItemArtKind.Tetsubo, ItemArtKind.Jitte, ItemArtKind.Sai,
            ItemArtKind.Tanto, ItemArtKind.PoisonedTanto,
        ];
        foreach (ItemArtKind weapon in weapons)
        {
            yield return (weapon, ItemArtIcon.RackPlate, true, true);
            yield return (weapon, ItemArtIcon.HeldPlate, true, false);
            yield return (weapon, ItemArtIcon.CarriedPlate, true, false);
        }

        foreach (OmamoriCharm charm in Omamori.All)
        {
            yield return (ItemArtKinds.Of(charm.Kind), ItemArtIcon.CharmPlate, true, true);
        }

        foreach (ItemArtKind piece in Enum.GetValues<HitLocation>()
            .SelectMany(ArmorPiece.For).Select(piece => ItemArtKinds.OfArmour(piece.Name)).Distinct())
        {
            yield return (piece, ItemArtIcon.OfferSize, false, true);
            yield return (piece, ItemArtIcon.WornPlate, true, false);
        }

        // What the roster draws for a whole suit is its body piece.
        foreach (ItemArtKind coat in ArmorPiece.For(HitLocation.Torso).Select(piece => ItemArtKinds.OfArmour(piece.Name)))
        {
            yield return (coat, ItemArtIcon.CoatPlate, true, false);
        }

        foreach (ThrownWeapon thrown in new[] { ThrownWeapon.Shuriken(), ThrownWeapon.PoisonedShuriken(), ThrownWeapon.ThrowingSpear(), ThrownWeapon.Yumi() })
        {
            yield return (ItemArtKinds.Of(thrown), ItemArtIcon.ThrownPlate, true, true);
        }

        yield return (ItemArtKind.Sake, ItemArtIcon.FlaskPlate, true, false);
        yield return (ItemArtKind.Gold, ItemArtIcon.PurseSize, false, false);
    }

    private Vector2I Pixels(float width, float height) => ItemArtIcon.PixelsOf(GetViewport().GetScreenTransform().Scale, new Vector2(width, height));
}

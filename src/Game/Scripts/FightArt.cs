using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>What a side of a fight needs printed before it can be shown.</summary>
internal static class FightArt
{
    /// <summary>How large a man's head is printed on his card over the field.</summary>
    public const float CardHead = 64;

    /// <summary>The heads on the cards, the heads on the shoulders and the weapons in the hands.</summary>
    /// <param name="side">The men.</param>
    /// <param name="enemy">Ochre at the neck instead of indigo.</param>
    /// <param name="pixels">What a size on the page comes to in the screen's pixels.</param>
    public static IEnumerable<ItemArtJob?> Needed(IReadOnlyList<Warrior> side, bool enemy, Func<float, float, Vector2I> pixels)
    {
        Vector2I chip = pixels(CardHead, CardHead);
        IReadOnlyDictionary<WarriorId, string> faces = Faces(side, enemy);
        foreach (Warrior man in side)
        {
            WarriorLook look = WarriorLook.Of(man.Id, faces[man.Id]);
            PlateWeight helmet = WarriorKit.Of(man).Head;
            bool eye = man.HasDisability(BodyPart.Eye);
            yield return FaceArt.WornAhead(look, helmet, eye);
            if (helmet != PlateWeight.Bare)
            {
                // A helmet may break in the fight, and then he has hair.
                yield return FaceArt.WornAhead(look, PlateWeight.Bare, eye);
            }

            yield return FaceArt.InHandAhead(ItemArtKinds.Of(man.UsableWeapon));
            yield return FaceArt.ChipAhead(look, chip.X, chip.Y, eye, helmet, enemy);
        }
    }

    /// <summary>The name each man's face is drawn from. Ours are who they are; theirs are told apart.</summary>
    public static IReadOnlyDictionary<WarriorId, string> Faces(IReadOnlyList<Warrior> side, bool enemy)
    {
        string[] names = [.. side.Select(WarriorLook.FaceOf)];
        IReadOnlyList<string> faces = enemy ? WarriorLook.Apart(names) : names;
        return side.Select((man, i) => (man.Id, Face: faces[i])).ToDictionary(one => one.Id, one => one.Face);
    }

    /// <summary>What a man had lost before today.</summary>
    public static BodyPartSet LostBy(Warrior man)
    {
        BodyPartSet lost = BodyPartSet.None;
        foreach (Disability gone in man.Disabilities)
        {
            lost |= gone.Part.AsFlag();
        }

        return lost;
    }
}

using System.Text.Json.Nodes;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;

namespace Domina.Core.Tests;

/// <summary>
/// A file somebody's disk has eaten a piece of: it loads or it fails, it never throws, and what loads can be
/// played on. An exception out of the load would also keep the backup from being tried.
/// </summary>
public class DamagedSaveTests
{
    private static DojoState Rich()
    {
        DojoState dojo = NewGame.Create(7);
        RosterEntry kenji = dojo.Roster.Recruit("Kenji", WarriorStats.Recruit(), Weapon.PoisonedTanto(), Armor.Medium());
        kenji.Warrior.Thrown = ThrownWeapon.PoisonedShuriken();
        kenji.Warrior.AddDisability(BodyPart.LeftLeg);
        kenji.Injure(4);
        RosterEntry first = dojo.Roster.Living.First();
        RosterEntry second = dojo.Roster.Living.Skip(1).First();
        dojo.HearNamed(first.Id, 10 - first.Warrior.Honor);
        dojo.HearNamed(second.Id, 5 - second.Warrior.Honor);
        dojo.AdvanceDay();
        dojo.OpenVote();
        dojo.CastVote("viewer-a", bushi: true);
        return dojo;
    }

    private static IEnumerable<string> Damaged(string json)
    {
        JsonNode whole = JsonNode.Parse(json)!;
        foreach (string path in Paths(whole, string.Empty).ToList())
        {
            foreach (string instead in new[] { "null", "-1", "99", "[]", "[null]", "{}", "\"\"" })
            {
                JsonNode copy = JsonNode.Parse(json)!;
                Replace(copy, path, JsonNode.Parse(instead));
                yield return path + " = " + instead + "\n" + copy.ToJsonString();
            }
        }
    }

    private static IEnumerable<string> Paths(JsonNode? node, string path)
    {
        if (node is JsonObject named)
        {
            foreach ((string key, JsonNode? value) in named)
            {
                yield return $"{path}/{key}";
                foreach (string deeper in Paths(value, $"{path}/{key}"))
                {
                    yield return deeper;
                }
            }
        }
        else if (node is JsonArray list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                yield return $"{path}/{i}";
                foreach (string deeper in Paths(list[i], $"{path}/{i}"))
                {
                    yield return deeper;
                }
            }
        }
    }

    private static void Replace(JsonNode root, string path, JsonNode? with)
    {
        string[] steps = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        JsonNode at = root;
        foreach (string step in steps[..^1])
        {
            at = at is JsonArray list ? list[int.Parse(step)]! : at[step]!;
        }

        if (at is JsonArray inside)
        {
            inside[int.Parse(steps[^1])] = with;
        }
        else
        {
            at[steps[^1]] = with;
        }
    }

    [Fact]
    public void NoDamagedValueThrowsOutOfTheLoad()
    {
        List<string> thrown = [];
        foreach (string damaged in Damaged(DojoSaveFile.Write(Rich())))
        {
            string[] parts = damaged.Split('\n', 2);
            string at = "load";
            try
            {
                if (DojoSaveFile.Load(parts[1]).State is DojoState dojo)
                {
                    at = "write";
                    DojoSaveFile.Write(dojo);
                    at = "days";
                    for (int day = 0; day < 8; day++)
                    {
                        dojo.AdvanceDay();
                    }
                }
            }
            catch (Exception e)
            {
                thrown.Add($"{at}: {parts[0]}: {e.GetType().Name} {e.Message}");
            }
        }

        Assert.True(thrown.Count == 0, string.Join('\n', thrown));
    }

    /// <summary>Whole as JSON and impossible in what it says: the backup is read, and the player is told why.</summary>
    [Fact]
    public void AnImpossibleSaveIsReadFromTheBackup()
    {
        DojoState dojo = Rich();
        string yesterday = DojoSaveFile.Write(dojo);
        JsonNode today = JsonNode.Parse(yesterday)!;
        today["Province"]!["Settlements"] = JsonNode.Parse("[null]");

        LoadResult alone = DojoSaveFile.Load(today.ToJsonString());
        LoadResult loaded = DojoSaveFile.LoadWithBackup(today.ToJsonString(), yesterday);

        Assert.False(alone.Succeeded);
        LoadWarning why = Assert.Single(alone.Warnings);
        Assert.Equal(LoadTrouble.CannotRestore, why.Trouble);
        Assert.NotEmpty(why.Problem);
        Assert.Equal(dojo.Day, loaded.State!.Day);
        Assert.Equal(new LoadWarning(LoadTrouble.OlderLoaded), loaded.Warnings[0]);
        Assert.Equal(why, loaded.Warnings[1]);
    }

    /// <summary>A verdict on a man who did not load threw every time the day was closed, so it never closed.</summary>
    [Fact]
    public void ASummonsForAManWhoDidNotLoadIsDropped()
    {
        DojoState dojo = Rich();
        int called = dojo.Tribunal.Standing!.Warrior.Value;
        JsonNode file = JsonNode.Parse(DojoSaveFile.Write(dojo))!;
        JsonArray men = file["Warriors"]!.AsArray();
        men.Remove(men.Single(man => (int)man!["Id"]! == called));

        LoadResult loaded = DojoSaveFile.Load(file.ToJsonString());

        Assert.Null(loaded.State!.Tribunal.Standing);
        Assert.Contains(loaded.Warnings, warning => warning.Trouble == LoadTrouble.SummonsDropped);
        loaded.State.AdvanceDay();
        Assert.Equal(dojo.Day + 1, loaded.State.Day);
    }

    /// <summary>A building this version does not know is dropped, as one in the list of standing ones is.</summary>
    [Fact]
    public void ASiteOfAnUnknownBuildingIsDropped()
    {
        JsonNode file = JsonNode.Parse(DojoSaveFile.Write(Rich()))!;
        file["Sites"] = new JsonArray(new JsonObject { ["Id"] = 99, ["DaysLeft"] = 3 });

        LoadResult loaded = DojoSaveFile.Load(file.ToJsonString());

        Assert.True(loaded.Succeeded, string.Join('\n', loaded.Warnings));
        Assert.Empty(loaded.State!.School.UnderConstruction);
    }
}

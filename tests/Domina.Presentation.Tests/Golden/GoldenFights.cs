using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests.Golden;

/// <summary>Seeded fights, read the way the battle screen reads them.</summary>
/// <remarks>
/// They are fought by the core's resolver on open ground; the grounds are the engine's alone, and their words are
/// on the page of the sheets.
/// </remarks>
internal static class GoldenFights
{
    public static void Write(GoldenPage page)
    {
        // The three of the demo, left alone and then called off once the first of them is badly hurt.
        for (ulong seed = 1; seed <= 6; seed++)
        {
            Watch(page, $"three against three, seed {seed}", DemoRoster.Setup(), seed, pullBelow: 0);
            Watch(page, $"three against three, called off, seed {seed}", DemoRoster.Setup(), seed, pullBelow: 0.45);
        }

        for (ulong seed = 1; seed <= 3; seed++)
        {
            Watch(page, $"one against many, seed {seed}", OneAgainstMany(), seed, pullBelow: 0);
            Watch(page, $"poison and throws, seed {seed}", PoisonAndThrows(), seed, pullBelow: 0);
            Watch(page, $"a catcher against swords, seed {seed}", Catcher(), seed, pullBelow: 0);
            Watch(page, $"a bout nobody has the will for, seed {seed}", LastBout(), seed, pullBelow: 0);
        }
    }

    private static void Watch(GoldenPage page, string heading, BattleSetup setup, ulong seed, double pullBelow)
    {
        page.Section(heading);
        Dictionary<WarriorId, string> names = [];
        foreach (Warrior man in setup.PlayerSide.Concat(setup.EnemySide))
        {
            names[man.Id] = man.Name;
        }

        HashSet<WarriorId> ours = [.. setup.PlayerSide.Select(man => man.Id)];
        Battle battle = new(setup, new SeededRandom(seed));
        Audience onlookers = new(setup);
        FightTelling telling = new(room: 200);
        bool pressed = false;
        bool running = true;
        int told = 0;

        page.Say("order", HudModel.DescribeRetreat(battle.Snapshots(), battle.ContactMade).Text);
        while (running)
        {
            running = battle.Step();
            for (; told < battle.Events.Count; told++)
            {
                if (FightLog.Tell(battle.Events[told], names, ours, battle.Result?.PlayerYielded == true) is FightLine line)
                {
                    telling.Tell(line);
                }
            }

            IReadOnlyList<CombatantSnapshot> men = battle.Snapshots();
            foreach (CombatantSnapshot man in men)
            {
                page.Say("state", HudModel.DescribeState(man));
            }

            page.Say("order", HudModel.DescribeRetreat(men, battle.ContactMade).Text);
            page.Say("pull", HudModel.DescribePull(men));
            page.Say("ours", HudModel.DescribeSide(men, ours: true));
            page.Say("theirs", HudModel.DescribeSide(men, ours: false));

            onlookers.Watch(battle.Events);
            page.Say("onlookers", CrowdModel.Live(onlookers.Reading, paysFee: false, canSpeak: false).Mood);

            if (!pressed && men.Any(man => ours.Contains(man.Id) && man.HealthFraction > 0 && man.HealthFraction < pullBelow))
            {
                pressed = battle.CommandRetreat();
            }
        }

        // Read whole at the end: a line that folds is rewritten for as long as its blows go on.
        page.Say("told", telling.Lines.Select(line => line.Text));
        page.Say("status", HudModel.DescribeStatus((long)seed, battle.ElapsedSeconds, battle.Result, setup.Field));
    }

    private static BattleSetup OneAgainstMany() => new(
        [new Warrior(new WarriorId(1), "Ayame", WarriorStats.Recruit() with { Strength = 60 }, Weapon.Nodachi(), Armor.Medium())],
        [
            Adversaries.Collector.Spawn(new WarriorId(101), 1),
            Adversaries.Cutthroat.Spawn(new WarriorId(102), 1),
            Adversaries.Kabukimono.Spawn(new WarriorId(103), 1),
        ]);

    /// <summary>In a match a man whose nerve goes yields instead of running, and these have none to lose.</summary>
    private static BattleSetup LastBout()
    {
        BattleSetup setup = new(
            [
                new Warrior(new WarriorId(1), "Ayame", WarriorStats.Recruit() with { Willpower = 0 }, Weapon.Katana(), Armor.Light()),
                new Warrior(new WarriorId(2), "Goro", WarriorStats.Recruit() with { Willpower = 0 }, Weapon.Yari(), Armor.Light()),
            ],
            FinalNight.Opponents(new SeasonTuning(), 1))
        {
            Match = true,
        };
        foreach (Warrior man in setup.PlayerSide)
        {
            man.Morale = MoraleScale.Min;
        }

        return setup;
    }

    private static BattleSetup PoisonAndThrows() => new(
        [
            new Warrior(new WarriorId(1), "Hana", WarriorStats.Recruit(), Weapon.PoisonedTanto(), Armor.Light())
            {
                Class = WarriorClass.Dokushi,
            },
            new Warrior(new WarriorId(2), "Ren", WarriorStats.Recruit(), Weapon.Katana(), Armor.Light())
            {
                Class = WarriorClass.Kyudo,
                Thrown = ThrownWeapon.Yumi(),
            },
        ],
        [
            new Warrior(new WarriorId(101), "Cutthroat", WarriorStats.Recruit(), Weapon.PoisonedTanto(), Armor.Light()),
            new Warrior(new WarriorId(102), "Collector", WarriorStats.Recruit(), Weapon.Katana(), Armor.Light())
            {
                Thrown = ThrownWeapon.Shuriken(),
            },
        ]);

    private static BattleSetup Catcher() => new(
        [
            new Warrior(new WarriorId(1), "Kenji", WarriorStats.Recruit() with { Defense = 70 }, Weapon.Jitte(), Armor.Medium())
            {
                Class = WarriorClass.Torite,
            },
            new Warrior(new WarriorId(2), "Goro", WarriorStats.Recruit() with { Strength = 70 }, Weapon.Tetsubo(), Armor.Light()),
        ],
        [
            Adversaries.Duelist.Spawn(new WarriorId(101), 1),
            Adversaries.Duelist.Spawn(new WarriorId(102), 1),
        ]);
}

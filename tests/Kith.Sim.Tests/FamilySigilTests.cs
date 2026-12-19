using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// The families' sigils — <c>specs/family-sigils.md</c> (D1318): a row a surname, no two shields alike; newcomers named as nobody here
/// has been while a name is left; and whom a person was born to, read from their parents.
/// </summary>
public sealed class FamilySigilTests
{
    private static SimConfig Village => VillageFixtures.Village;

    // ---------------------------------------------------------------
    //  The rows (§5)
    // ---------------------------------------------------------------

    /// <summary>Every surname the shipped game can deal has its sigil, each with a picture of its own that is there to draw.</summary>
    [Fact]
    public void EverySurnameHasItsSigilAndItsPicture()
    {
        SimConfig config = ShippedConfig.Load();
        Assert.Equal(config.HouseholdNames.OrderBy(n => n, StringComparer.Ordinal), config.FamilySigils.Select(s => s.Name).OrderBy(n => n, StringComparer.Ordinal));
        Assert.Equal(config.FamilySigils.Count, config.FamilySigils.Select(s => s.Picture).Distinct(StringComparer.Ordinal).Count());

        string at = Path.Combine(ShippedConfig.RepoRoot(), "src", "Kith.Game", "textures", "sigils");
        string[] missing = config.FamilySigils.Where(s => !File.Exists(Path.Combine(at, s.Picture + ".png"))).Select(s => s.Picture).ToArray();
        Assert.True(missing.Length == 0, $"no picture in textures/sigils for {string.Join(", ", missing)}");
    }

    private static readonly FamilySigilRow Ash = new() { Name = "Ash", Picture = "leaf", Field = "green", Second = "gold", Parting = SigilParting.Halved };

    /// <summary>A row that could not be drawn, or that would be taken for another's, is refused by its name.</summary>
    [Theory]
    [InlineData("the same shield", "Birch")]
    [InlineData("the same shield with its colours the other way round", "Birch")]
    [InlineData("a colour there is not", "Birch")]
    [InlineData("no picture", "Birch")]
    [InlineData("parted with one colour", "Birch")]
    [InlineData("plain with two", "Birch")]
    [InlineData("one colour twice", "Birch")]
    [InlineData("a name twice", "Ash")]
    public void ASigilThatCannotBeToldIsRefused(string what, string named)
    {
        FamilySigilRow birch = Ash with { Name = "Birch", Second = "teal" };
        (Village with { FamilySigils = new[] { Ash, birch } }).Validate();
        FamilySigilRow wrong = what switch
        {
            "the same shield" => birch with { Second = "gold" },
            "the same shield with its colours the other way round" => birch with { Field = "gold", Second = "green" },
            "a colour there is not" => birch with { Second = "puce" },
            "no picture" => birch with { Picture = " " },
            "parted with one colour" => birch with { Second = null },
            "plain with two" => birch with { Parting = SigilParting.Plain },
            "one colour twice" => birch with { Second = "green" },
            _ => birch with { Name = "Ash" },
        };
        SimConfigException refused = Assert.Throws<SimConfigException>(() => (Village with { FamilySigils = new[] { Ash, wrong } }).Validate());
        Assert.Contains("family_sigils", refused.Message);
        Assert.Contains(named, refused.Message);
    }

    /// <summary>A colour is named once and is one.</summary>
    [Fact]
    public void ASigilColourIsAColour()
    {
        var red = new SigilColourRow { Id = "red", Paint = "#a33b2b" };
        SimConfig one = Village with { FamilySigils = Array.Empty<FamilySigilRow>(), SigilColours = new[] { red } };
        one.Validate();
        foreach (SigilColourRow wrong in new[] { red, red with { Id = "blue", Paint = "blue" }, red with { Id = "blue", Paint = "#12345" } })
        {
            SimConfigException refused = Assert.Throws<SimConfigException>(() => (one with { SigilColours = new[] { red, wrong } }).Validate());
            Assert.Contains("sigil_colours", refused.Message);
        }
    }

    // ---------------------------------------------------------------
    //  Newcomers' names (§4.4)
    // ---------------------------------------------------------------

    /// <summary>Founded, and the first family dead before the first band knocks; returns the surname that died with them.</summary>
    private static (SimLoop Loop, string Dead) AFamilyDiesBeforeTheKnock(SimConfig config)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ulong knock = (ulong)(world.FirstKnockYear() - 1) * (ulong)config.TicksPerYear;
        loop.Step((int)knock - 10);
        string dead = world.Households[0].Surname;
        foreach (Villager v in world.Villagers.Where(v => v.Alive && v.Surname == dead))
        {
            v.Alive = false;
            v.State = VillagerState.Dead;
            v.DiedAtTick = world.Tick;
        }

        loop.Step(11);
        return (loop, dead);
    }

    /// <summary>
    /// ⭐ A band does not walk in under a dead family's name while the valley has one it has never heard (Joe's call 4). Four names, three
    /// families, one of them dead: the fourth is the band's, whatever the seed.
    /// </summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    [InlineData(5UL)]
    [InlineData(6UL)]
    public void ABandIsNotGivenADeadFamilysName(ulong seed)
    {
        string[] names = { "Ash", "Birch", "Cedar", "Dale" };
        (SimLoop loop, string dead) = AFamilyDiesBeforeTheKnock(Village with { Seed = seed, StartingHouseholds = 3, HouseholdNames = names });
        SimWorld world = loop.World;
        string founded = string.Join(",", world.Households.Take(3).Select(h => h.Surname));
        Villager[] came = world.Villagers.Where(v => v.ArrivedAtTick != 0).ToArray();
        Assert.NotEmpty(came);
        string fresh = names.Single(n => !world.Households.Take(3).Any(h => h.Surname == n));
        Assert.True(came[0].Surname == fresh, $"{founded}, {dead} dead: the band is {came[0].Surname}, not {fresh}");
    }

    /// <summary>With no fresh name left, the dead family's is given before a living one's.</summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void WithNoFreshNameLeftADeadFamilysIsGivenNotALivingOnes(ulong seed)
    {
        (SimLoop loop, string dead) = AFamilyDiesBeforeTheKnock(
            Village with { Seed = seed, StartingHouseholds = 3, HouseholdNames = new[] { "Ash", "Birch", "Cedar" } });
        Villager[] came = loop.World.Villagers.Where(v => v.ArrivedAtTick != 0).ToArray();
        Assert.NotEmpty(came);
        Assert.Equal(dead, came[0].Surname);
    }

    /// <summary>
    /// A name borne only by somebody living under another family's roof — kin come at a letter — is a living name. The rule before it asked
    /// the houses alone and missed them.
    /// </summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    public void ANameBorneByALodgerIsALivingName(ulong seed)
    {
        SimConfig config = Village with { Seed = seed, StartingHouseholds = 2, HouseholdNames = new[] { "Ash", "Birch", "Cedar", "Dale" } };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ulong knock = (ulong)(world.FirstKnockYear() - 1) * (ulong)config.TicksPerYear;
        loop.Step((int)knock - 1);
        string[] free = config.HouseholdNames.Where(n => world.Households.All(h => h.Surname != n)).ToArray();
        Assert.Equal(2, free.Length);
        foreach (string lodgers in free)
        {
            Villager lodger = world.Villagers.First(v => v.Alive);
            string was = lodger.Surname;
            lodger.Surname = lodgers;
            Assert.Equal(free.Single(n => n != lodgers), world.SurnameNobodyCarries(17, new HashSet<string>(StringComparer.Ordinal)));
            lodger.Surname = was;
        }
    }

    /// <summary>
    /// Every place a name can be kept is asked: a house whose people have all taken other names, a person gone whose house is another
    /// family's now, and a family of the band still on the road.
    /// </summary>
    [Theory]
    [InlineData("a house")]
    [InlineData("somebody gone")]
    [InlineData("the band on the road")]
    public void ANameKeptAnywhereIsNotFresh(string where)
    {
        SimConfig config = Village with { StartingHouseholds = 2, HouseholdNames = new[] { "Ash", "Birch", "Cedar", "Dale" } };
        for (int which = 0; which < 2; which++)
        {
            SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
            string[] free = config.HouseholdNames.Where(n => world.Households.All(h => h.Surname != n)).ToArray();
            Assert.Equal(2, free.Length);
            string kept = free[which];
            Villager last = world.Villagers[^1];
            switch (where)
            {
                case "a house":
                    world.Households[0].BecomeTheFamilyOf(kept);
                    break;
                case "somebody gone":
                    (last.Alive, last.DiedAtTick, last.Surname) = (false, 1UL, kept);
                    break;
                default:
                    world.BandComing = new BandOnTheRoad
                    {
                        Band = new NomadBand { Families = { new NomadFamily { Surname = kept } } }, KnockedAt = 0, InAt = 9, Edge = default, Camp = default,
                    };
                    break;
            }

            for (int key = 1; key <= 20; key++)
            {
                Assert.Equal(free[1 - which], world.SurnameNobodyCarries(key, new HashSet<string>(StringComparer.Ordinal)));
            }
        }
    }

    /// <summary>The last name left is always found, though the hashed tries can miss it: sixty names, one free, four hundred keys.</summary>
    [Fact]
    public void TheLastFreeNameIsAlwaysFound()
    {
        SimWorld world = SimFactory.CreatePhase0(Village, new InMemoryLogSink()).World;
        string[] fresh = world.Config.HouseholdNames.Where(n => world.Households.All(h => h.Surname != n)).ToArray();
        for (int key = 0; key < 400; key++)
        {
            string free = fresh[key % fresh.Length];
            Assert.Equal(free, world.SurnameNobodyCarries(key, fresh.Where(n => n != free).ToHashSet(StringComparer.Ordinal)));
        }
    }

    // ---------------------------------------------------------------
    //  Whom they were born to (§3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Through sixty years of pairings, everybody's birth name is the one they were first given: kept at each birth here, and read back
    /// from their parents by the sim, however the parents' own names changed after.
    /// </summary>
    [Fact]
    public void ABirthNameIsReadFromTheParents()
    {
        SimConfig config = Village with { StartingHouseholds = 3 };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        var born = new Dictionary<int, string>();
        for (int t = 0; t < 60 * config.TicksPerYear; t++)
        {
            int before = world.Villagers.Count;
            loop.StepOnce();
            for (int i = before; i < world.Villagers.Count; i++)
            {
                born[world.Villagers[i].Id] = world.Villagers[i].ParentIds.First == 0 ? string.Empty : world.Villagers[i].Surname;
            }
        }

        int changed = 0;
        foreach (Villager v in world.Villagers)
        {
            string? was = born.TryGetValue(v.Id, out string? name) && name.Length > 0 && name != v.Surname ? name : null;
            Assert.Equal(was, world.BornTo(v));
            changed += was is null ? 0 : 1;
        }

        Assert.True(changed >= 3, $"only {changed} took another name — the pose asks nothing");
    }

    /// <summary>A widowed parent who pairs again into another name does not change what their first children were born as.</summary>
    [Fact]
    public void AWidowedParentsNewNameIsNotTheChildsOld()
    {
        SimWorld world = SimFactory.CreatePhase0(Village with { StartingHouseholds = 3 }, new InMemoryLogSink()).World;
        Villager a = world.Villagers[0], b = world.Villagers[1], child = world.Villagers[4];
        string born = a.Surname;
        child.ParentIds = (a.Id, b.Id);
        Assert.Equal(born, world.BornTo(child));
        foreach ((Villager dead, Villager widowed) in new[] { (a, b), (b, a) })
        {
            (dead.DiedAtTick, dead.Surname) = (10UL, born);
            (widowed.DiedAtTick, widowed.Surname) = (null, "Elsewhere");
            Assert.Equal(born, world.BornTo(child));
            widowed.DiedAtTick = 20UL;
            Assert.Equal(born, world.BornTo(child));
        }

        child.Surname = born;
        Assert.Null(world.BornTo(child));
    }
}

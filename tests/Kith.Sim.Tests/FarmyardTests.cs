using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7F, THE FARMYARD (`specs/farmyard.md`; every call decided under Joe's overnight word, his to overrule): pigs on the woods
/// (pannage) and killed but a quarter in autumn, hens that lay and are thinned, goats on the steep ground, selective breeding —
/// each a column on the animal row the herd already reads, never a second herd system (W10's promise).
/// </summary>
public sealed class FarmyardTests
{
    private const int Pigs = 2;
    private const int Hens = 3;
    private const int Goats = 4;

    private readonly ITestOutputHelper _output;

    public FarmyardTests(ITestOutputHelper output) => _output = output;

    /// <summary>An established village where nobody keeps the herd — the herd's own rules (<c>HerdKindTests</c>' pose).</summary>
    private static SimLoop AVillage(InMemoryLogSink? sink = null, bool woodPigs = false)
    {
        SimLoop loop = SimFactory.CreatePhase0(woodPigs ? WithPigsInTheWoods(ShippedConfig.Established()) : ShippedConfig.Established(),
            sink ?? new InMemoryLogSink());
        Assert.True(loop.World.SetJobLimit(JobKind.Herdsman, 0).Allowed);
        return loop;
    }

    /// <summary>
    /// The pig row as 7F shipped it, on the woods alone (`grazes: Wood`) — a mod's to say since D1339 put the shipped pigs on any
    /// pasture (Joe: <i>"pigs can graze in open pastures or woods"</i>). The rule is still the sim's, so it is still tested.
    /// </summary>
    private static SimConfig WithPigsInTheWoods(SimConfig config)
    {
        AnimalRow[] rows = config.Animals.ToArray();
        rows[Pigs] = rows[Pigs] with { Grazes = Grazing.Wood };
        return config with { Animals = rows };
    }

    private static (SimLoop Loop, Workplace Barn) ABarn(int pasture, int? kind, InMemoryLogSink? sink = null, bool woodPigs = false)
    {
        SimLoop loop = AVillage(sink, woodPigs);
        Workplace barn = HerdTests.RaiseABarn(loop.World);
        HerdTests.GivePasture(loop.World, barn, pasture);
        Assert.True(loop.World.SetHerdKind(barn, kind).Allowed);
        return (loop, barn);
    }

    /// <summary>Make the first <paramref name="count"/> tiles of a barn's pasture wooded — the pig's ground.</summary>
    private static void Wood(SimWorld world, Workplace barn, int count, Terrain to = Terrain.Forest)
    {
        IReadOnlyList<int> owned = world.Zones.WorkGroundOf(barn.Id);
        for (int i = 0; i < count; i++)
        {
            world.SetTerrain(world.Zones.PositionOf(owned[i]), to);
        }
    }

    private static void StepToTheStartOf(SimLoop loop, Season season)
    {
        do
        {
            loop.StepOnce();
        }
        while (!(loop.World.Clock.Season == season && loop.World.Clock.DayOfSeason == 1
            && loop.World.Tick % (ulong)loop.World.Config.TicksPerDay == 0UL));
    }

    // ---------------------------------------------------------------
    //  § The rows (§5.1)
    // ---------------------------------------------------------------

    /// <summary>The shipped rows: cattle and sheep as they were, then pigs, hens and goats at the spec's numbers.</summary>
    [Fact]
    public void TheFarmyardsRowsLoadAtTheirNumbers()
    {
        SimConfig config = ShippedConfig.Load();
        config.Validate();
        Assert.Equal(new[] { "cattle", "sheep", "pig", "hen", "goat" }, config.Animals.Select(a => a.Name).ToArray());

        AnimalRow pig = config.Animals[Pigs], hen = config.Animals[Hens], goat = config.Animals[Goats];
        Assert.Equal((3, 30, 250, 5, Goods.Pork, Grazing.Any, 25), (pig.PastureTilesPerHead, pig.HeadDaysPerBirth, pig.MeatPerHead,
            pig.LeatherPerHead, pig.MeatGood, pig.Grazes, pig.KeptOverWinterPercent));
        Assert.Equal((1, 60, 40, Goods.Chicken, 50, (Goods?)Goods.Eggs, 2), (hen.PastureTilesPerHead, hen.HeadDaysPerBirth, hen.MeatPerHead,
            hen.MeatGood, hen.KeptOverWinterPercent, hen.Lays, hen.DaysPerLay));
        Assert.Equal((2, 120, 300, Goods.Meat, true, 100), (goat.PastureTilesPerHead, goat.HeadDaysPerBirth, goat.MeatPerHead, goat.MeatGood,
            goat.GrazesSteep, goat.KeptOverWinterPercent));

        // Cattle and sheep keep every default: nothing of theirs moves — but the cattle's milk, 7G's (D1253, `kitchen.md §0` call 1).
        foreach (AnimalRow before in config.Animals.Take(2))
        {
            Assert.Equal((Goods.Meat, Grazing.Any, false, 100), (before.MeatGood, before.Grazes, before.GrazesSteep, before.KeptOverWinterPercent));
        }

        Assert.Equal(((Goods?)Goods.Milk, (Goods?)null), (config.Animals[0].Lays, config.Animals[1].Lays));

        // Every new kind eats a sheep's winter, so the barn's room is the same building it was.
        Assert.All(config.Animals.Skip(2), a => Assert.Equal(1, a.HayPerHeadPerWinterDay));

        Assert.Equal((FoodGroup.Meat, (Goods?)Goods.Meat), (config.GoodsCatalog[(int)Goods.Pork].FoodGroup, config.GoodsCatalog[(int)Goods.Pork].CountedAs));
        Assert.Equal((FoodGroup.Poultry, (Goods?)Goods.Meat), (config.GoodsCatalog[(int)Goods.Chicken].FoodGroup, config.GoodsCatalog[(int)Goods.Chicken].CountedAs));
        Assert.Equal((FoodGroup.Poultry, (Goods?)null), (config.GoodsCatalog[(int)Goods.Eggs].FoodGroup, config.GoodsCatalog[(int)Goods.Eggs].CountedAs));

        TechniqueRow breeding = Assert.Single(config.Techniques, t => t.BirthsSoonerPercent > 0);
        Assert.Equal(("selective breeding", 17, 25), (breeding.Name, breeding.Skill, breeding.BirthsSoonerPercent));

        // The neighbours who sell them (call 7): goats up the river, pigs and hens down it.
        Assert.Equal(8, config.Neighbours[0].HeadMadeOf(Goats));
        Assert.Equal((6, 12), (config.Neighbours[1].HeadMadeOf(Pigs), config.Neighbours[1].HeadMadeOf(Hens)));
    }

    public static TheoryData<string> Refusals => new()
    {
        "a cull's meat nobody eats",
        "a lay with no days",
        "days with no lay",
        "a laid good nobody eats",
        "nothing kept over winter",
        "more than all kept over winter",
        "breeding at every day",
    };

    /// <summary>⭐ Each new column refuses a row that could never mean anything, and says which.</summary>
    [Theory]
    [MemberData(nameof(Refusals))]
    public void TheLoadRefusesAFarmyardRowThatCannotMeanAnything(string what)
    {
        SimConfig config = ShippedConfig.Load();
        AnimalRow[] animals = config.Animals.ToArray();
        SimConfig With(int kind, AnimalRow row)
        {
            var copy = (AnimalRow[])animals.Clone();
            copy[kind] = row;
            return config with { Animals = copy };
        }

        SimConfig broken = what switch
        {
            "a cull's meat nobody eats" => With(Pigs, animals[Pigs] with { MeatGood = Goods.Logs }),
            "a lay with no days" => With(Hens, animals[Hens] with { DaysPerLay = 0 }),
            "days with no lay" => With(Pigs, animals[Pigs] with { DaysPerLay = 3 }), // the goats lay milk since 7G (D1253)
            "a laid good nobody eats" => With(Hens, animals[Hens] with { Lays = Goods.Iron }), // stone until the mason took it in (7H, D1255)
            "nothing kept over winter" => With(Pigs, animals[Pigs] with { KeptOverWinterPercent = 0 }),
            "more than all kept over winter" => With(Pigs, animals[Pigs] with { KeptOverWinterPercent = 101 }),
            "breeding at every day" => config with
            {
                Techniques = config.Techniques.Select(t => t.BirthsSoonerPercent > 0 ? t with { BirthsSoonerPercent = 100 } : t).ToArray(),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(what)),
        };

        SimConfigException blew = Assert.Throws<SimConfigException>(broken.Validate);
        _output.WriteLine($"{what}: {blew.Message}");
    }

    // ---------------------------------------------------------------
    //  § Pannage (§5.2)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A pig barn holds pigs on its wooded tiles alone — open grass holds none, a wood planted counts the day it is forest, a tree
    /// felled is a pig's ground lost — and the card counts the wood. A cattle barn on the same ground counts every tile, as always.
    /// </summary>
    [Fact]
    public void APigBarnHoldsPigsOnItsWoodedTilesOnly()
    {
        (SimLoop loop, Workplace barn) = ABarn(30, Pigs, woodPigs: true);
        SimWorld world = loop.World;
        Assert.Equal(0, world.PastureFor(barn));
        Assert.Contains("(0 wooded)", world.SayTheHerd(barn), StringComparison.Ordinal);

        Wood(world, barn, 15);
        Assert.Equal(15, world.WoodedPastureOf(barn));
        Assert.Equal(5, world.PastureFor(barn));

        Wood(world, barn, 6, Terrain.Grass); // six felled
        Assert.Equal(3, world.PastureFor(barn));

        Assert.True(world.SetHerdKind(barn, null).Allowed); // the same ground, kept for cattle: every tile
        Assert.Equal(6, world.PastureFor(barn));
        _output.WriteLine(world.SayTheHerd(barn));
    }

    /// <summary>
    /// ⭐ Joe, after his Stonebridge barn refused pigs (D1339): <i>"pigs can graze in open pastures or woods."</i> The shipped pig counts
    /// every tile of its pasture, grass or wood, three a head — his 102 tiles with 2 wooded hold 34 — and the card and the post
    /// speak of tiles of pasture as they do for cattle, never of woodland.
    /// </summary>
    [Fact]
    public void PigsGrazeOpenPastureAndWoodAlike()
    {
        (SimLoop loop, Workplace barn) = ABarn(30, Pigs);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Assert.Equal(10, world.PastureFor(barn)); // open grass: 30 tiles, 3 a head

        Wood(world, barn, 2);
        Assert.Equal(10, world.PastureFor(barn)); // and wood counts the same
        Assert.DoesNotContain("wooded", world.SayTheHerd(barn), StringComparison.Ordinal);
        Assert.DoesNotContain("woodland", world.SayTheHerd(barn), StringComparison.Ordinal);
        Assert.True(world.SetTradeBuyHead(4, Pigs).Allowed);

        (SimLoop small, Workplace few) = ABarn(2, Pigs);
        TradeTests.RaiseAPost(small.World);
        Assert.EndsWith("for 0; pigs want 3 tiles of pasture a head, and this pasture has 2 — paint more.", small.World.SayTheHerd(few),
            StringComparison.Ordinal);
        _output.WriteLine(world.SayTheHerd(barn));
    }

    /// <summary>
    /// ⛔ Joe's Stonebridge, 2026-12-20 (D1335): <i>"i set my barn to pigs, it wouldnt let me accept them."</i> Barn 1's pasture was 102
    /// tiles and 2 of them wooded — room for no pigs — and the card still sent him to the post, where the order was refused with
    /// <i>"No barn keeps pigs"</i>. Both now say what is wrong and what to do, and the order is taken once the wood is there.
    /// </summary>
    [Fact]
    public void APigBarnWithoutWoodSaysSoAndThePostNamesIt()
    {
        (SimLoop loop, Workplace barn) = ABarn(30, Pigs, woodPigs: true);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Wood(world, barn, 2);
        Assert.Equal(0, world.PastureFor(barn));
        Assert.Equal(
            "No pigs yet — 30 tiles of pasture (2 wooded) for 0; pigs root in woodland, 3 wooded tiles a head, and this pasture has 2 — paint it over trees.",
            world.SayTheHerd(barn));

        PlacementVerdict refused = world.SetTradeBuyHead(4, Pigs);
        Assert.False(refused.Allowed);
        Assert.Equal(
            $"{Named(barn)}'s pasture has no room for pigs — pigs root in woodland, 3 wooded tiles a head, and it has 2: paint it over trees — or build a pen to hold them.", // the pen (D1344)
            refused.Reason);

        Wood(world, barn, 3);
        Assert.True(world.SetTradeBuyHead(4, Pigs).Allowed);
        Assert.Contains("the post's order asks for up to 4", world.SayTheHerd(barn), StringComparison.Ordinal);
    }

    /// <summary>A fenced pasture cannot be repainted (D598), so the words say to take the fence down first — and a barn too small for
    /// cattle says the tiles it wants, not the woods.</summary>
    [Fact]
    public void ABarnWithoutRoomSaysWhatItWantsAndAFenceComesDownFirst()
    {
        SimWorld world = AVillage(woodPigs: true).World;
        Workplace barn = PastureFenceTests.RaiseABarnOnOpenGround(world);
        HerdTests.GivePasture(world, barn, 30);
        Assert.True(world.SetHerdKind(barn, Pigs).Allowed);
        TradeTests.RaiseAPost(world);
        Wood(world, barn, 2);
        PlacementVerdict fenced = world.FenceThePasture(barn);
        Assert.True(fenced.Allowed, fenced.Reason);
        PastureFenceTests.FinishTheFence(world, barn);
        Assert.EndsWith("and this pasture has 2 — take the fence down, then paint it over trees.", world.SayTheHerd(barn), StringComparison.Ordinal);
        Assert.EndsWith("and it has 2: take the fence down, then paint it over trees — or build a pen to hold them.", world.SetTradeBuyHead(4, Pigs).Reason, StringComparison.Ordinal);

        (SimLoop small, Workplace few) = ABarn(4, 0);
        TradeTests.RaiseAPost(small.World);
        Assert.Equal(0, small.World.PastureFor(few));
        Assert.EndsWith("for 0; cattle want 5 tiles of pasture a head, and this pasture has 4 — paint more.", small.World.SayTheHerd(few), StringComparison.Ordinal);
        Assert.Equal(
            $"{Named(few)}'s pasture has no room for cattle — cattle want 5 tiles of pasture a head, and it has 4: paint more — or build a pen to hold them.",
            small.World.SetTradeBuyHead(4).Reason);
    }

    /// <summary>A barn that has fallen in takes no beasts until it is mended (D555), and the post says that, not that nobody keeps them; nor of a
    /// barn set to the kind with no pasture yet.</summary>
    [Fact]
    public void ThePostSaysABarnHasFallenInNotThatNobodyKeepsTheKind()
    {
        (SimLoop loop, Workplace barn) = ABarn(30, Pigs);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Wood(world, barn, 30);
        barn.Closed = true;
        Assert.Equal(
            $"{Named(barn)} keeps pigs but has fallen in — once the builders mend it, a boat can bring them — or build a pen to hold them.",
            world.SetTradeBuyHead(4, Pigs).Reason);
        barn.Closed = false;
        Assert.True(world.SetTradeBuyHead(4, Pigs).Allowed);

        (SimLoop bare, Workplace unpainted) = ABarn(0, Pigs); // set to pigs and no pasture yet
        TradeTests.RaiseAPost(bare.World);
        Assert.Equal(
            $"{Named(unpainted)} has no pasture — paint one round it, and a boat can bring pigs — or build a pen to hold them.",
            bare.World.SetTradeBuyHead(4, Pigs).Reason);
    }

    private static string Named(Workplace barn) => char.ToUpperInvariant(barn.Name[0]) + barn.Name[1..];

    /// <summary>
    /// ⛔ The wooded count is kept, never walked per ask (CLAUDE.md): a hundred asks are one count; a felling or a stroke of paint is
    /// one more, and nothing else is.
    /// </summary>
    [Fact]
    public void TheWoodedCountIsTakenOncePerChangeNotPerAsk()
    {
        (SimLoop loop, Workplace barn) = ABarn(30, Pigs, woodPigs: true);
        SimWorld world = loop.World;
        Wood(world, barn, 9);
        int before = world.WoodedPasturesCounted;
        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(3, world.PastureFor(barn));
        }

        Assert.Equal(before + 1, world.WoodedPasturesCounted);

        Wood(world, barn, 3, Terrain.Grass);
        Assert.Equal(2, world.PastureFor(barn));
        Assert.Equal(2, world.PastureFor(barn));
        Assert.Equal(before + 2, world.WoodedPasturesCounted);
    }

    // ---------------------------------------------------------------
    //  § The slaughter (§5.3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ In autumn a pig barn is owed the slaughter down to its winter stock — a quarter of the pasture, at least a pair — none farrow,
    /// each killing gives pork and a hide, the log says it once, and the winter's hay is the stock's alone.
    /// </summary>
    [Fact]
    public void PigsAreKilledButAQuarterInAutumn()
    {
        var sink = new InMemoryLogSink();
        (SimLoop loop, Workplace barn) = ABarn(60, Pigs, sink);
        SimWorld world = loop.World;
        Wood(world, barn, 60);
        Assert.Equal(20, world.PastureFor(barn));
        Assert.Equal(5, world.WinterStock(barn));
        barn.HerdHead = 18;
        int haySpare = world.HayHeldFor(barn);
        Assert.Contains($"hay for {haySpare / 5} winter days of 30 for the 5 kept", world.SayTheHerd(barn), StringComparison.Ordinal);
        Assert.Equal(5 * VillageEconomy.HayOneHeadEatsAWinter(world.Config, world.Config.Animals[Pigs]), world.WinterHayWanted(barn));

        StepToTheStartOf(loop, Season.Fall);
        barn.HerdHead = 18;
        barn.HerdGrowth = 0;
        Assert.True(world.SlaughterIsOwed(barn));
        Assert.True(world.CullIsOwed(barn));

        // No farrowing in autumn: a day's grazing adds nothing however much growth is banked.
        barn.HerdGrowth = 10_000;
        world.TendTheHerds();
        Assert.Equal(18, barn.HerdHead);
        barn.HerdGrowth = 0;

        int killed = 0, pork = 0, hides = 0;
        while (world.CullIsOwed(barn))
        {
            Assert.True(world.CullABeast(barn));
            killed++;
            Assert.Equal(0, barn.Store[Goods.Meat]);
            pork += barn.Store.TakeAll(Goods.Pork); // the carrier, between kills: the barn's buffer holds a few
            hides += barn.Store.TakeAll(Goods.Leather);
        }

        Assert.Equal((13, 5), (killed, barn.HerdHead));
        Assert.Equal((13 * 250, 13 * 5), (pork, hides));
        string said = string.Join("\n", sink.Entries.Select(e => e.Message).Where(m => m.Contains("killed for the winter", StringComparison.Ordinal)));
        Assert.Single(said.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("5 kept to breed from in spring", said, StringComparison.Ordinal);
        _output.WriteLine(said);
    }

    /// <summary>
    /// ⭐ A slaughter not finished in autumn goes on into winter (D1249: on Joe's Hollowmere, posed with pigs, nine pigs' pork filled
    /// the barn and autumn ended at 9 of 16, the hay laid in for 4) — and is never owed in spring, when the pigs farrow again.
    /// </summary>
    [Fact]
    public void ASlaughterNotFinishedInAutumnGoesOnInWinter()
    {
        (SimLoop loop, Workplace barn) = ABarn(60, Pigs);
        SimWorld world = loop.World;
        Wood(world, barn, 60);
        StepToTheStartOf(loop, Season.Winter);
        barn.HerdHead = 9;
        Assert.True(world.SlaughterIsOwed(barn));
        Assert.Contains("still being killed down to the 5 kept", world.SayTheHerd(barn), StringComparison.Ordinal);
        while (world.CullIsOwed(barn))
        {
            Assert.True(world.CullABeast(barn));
            barn.Store.TakeAll(Goods.Pork);
            barn.Store.TakeAll(Goods.Leather);
        }

        Assert.Equal(5, barn.HerdHead);

        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 9;
        Assert.False(world.SlaughterIsOwed(barn));
    }

    /// <summary>⭐ The stock is at least a pair (§9): a small pig wood is never slaughtered empty — 6 wooded tiles hold 2, and 2 are kept.</summary>
    [Fact]
    public void ASmallPigWoodKeepsAPairToBreedFrom()
    {
        (SimLoop loop, Workplace barn) = ABarn(6, Pigs);
        SimWorld world = loop.World;
        Wood(world, barn, 6);
        Assert.Equal(2, world.PastureFor(barn));
        Assert.Equal(2, world.WinterStock(barn)); // a quarter of 2 is none; a pair is kept
        StepToTheStartOf(loop, Season.Fall);
        barn.HerdHead = 2;
        Assert.False(world.SlaughterIsOwed(barn));
    }

    /// <summary>⭐ A kind nobody slaughters is never owed it: a cattle barn in autumn below its pasture keeps every head, and grows.</summary>
    [Fact]
    public void CattleAreNeverSlaughteredInAutumn()
    {
        (SimLoop loop, Workplace barn) = ABarn(40, null);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Fall);
        barn.HerdHead = 6;
        Assert.Equal(world.PastureFor(barn), world.WinterStock(barn));
        Assert.False(world.SlaughterIsOwed(barn));
        Assert.False(world.CullIsOwed(barn));

        barn.HerdGrowth = world.Config.Animals[0].HeadDaysPerBirth;
        world.TendTheHerds();
        Assert.Equal(7, barn.HerdHead);
    }

    /// <summary>⭐ Pigs farrow fast in spring — a head for every 30 head-days, eight times a cow's rate.</summary>
    [Fact]
    public void PigsFarrowInSpringFasterThanCattleCalve()
    {
        int Grown(int? kind)
        {
            (SimLoop loop, Workplace barn) = ABarn(120, kind);
            Wood(loop.World, barn, 120);
            StepToTheStartOf(loop, Season.Spring);
            barn.HerdHead = 4;
            barn.HerdGrowth = 0;
            loop.Step(10 * loop.World.Config.TicksPerDay); // ten days, the herd tended on each day's first tick

            return barn.HerdHead - 4;
        }

        int pigs = Grown(Pigs), cattle = Grown(null);
        _output.WriteLine($"ten spring days from four head: pigs +{pigs}, cattle +{cattle}");
        Assert.True(pigs > 0 && cattle == 0, $"pigs +{pigs}, cattle +{cattle}");
    }

    // ---------------------------------------------------------------
    //  § Laying (§5.4)
    // ---------------------------------------------------------------

    /// <summary>⭐ A flock lays an even share each day — head <c>h</c> on the days where <c>(day + h) % every == 0</c>: 7 hens every 2 days lay 4 and 3.</summary>
    [Theory]
    [InlineData(0L, 7, 2, 4)]
    [InlineData(1L, 7, 2, 3)]
    [InlineData(5L, 10, 2, 5)]
    [InlineData(3L, 1, 3, 1)]
    [InlineData(4L, 1, 3, 0)]
    [InlineData(9L, 0, 2, 0)]
    public void AFlockLaysAnEvenShareEachDay(long day, int head, int every, int laid) =>
        Assert.Equal(laid, SimWorld.LayingToday(day, head, every));

    /// <summary>⭐ Over any run of days each hen lays once in her every — the sum is exact, no counter kept.</summary>
    [Fact]
    public void OverItsDaysEveryHenLaysOnceInHerEvery()
    {
        for (int head = 0; head < 13; head++)
        {
            for (int every = 1; every < 5; every++)
            {
                int sum = 0;
                for (long day = 17; day < 17 + every; day++)
                {
                    sum += SimWorld.LayingToday(day, head, every);
                }

                Assert.Equal(head, sum);
            }
        }
    }

    /// <summary>
    /// ⭐ Hens lay into the barn in spring and summer while a herdsman is seated: nobody seated, nobody gathers; autumn, none. The eggs
    /// are food made — and known once had, as the chicken from the cull is.
    /// </summary>
    [Fact]
    public void HensLayInSpringAndSummerForAHerdsman()
    {
        (SimLoop loop, Workplace barn) = ABarn(20, Hens);
        SimWorld world = loop.World;
        AnimalRow hens = world.Config.Animals[Hens];
        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 10;
        Assert.False(world.KnowsOf(Goods.Eggs));
        Assert.Null(world.StockLimits.For(Goods.Eggs)); // held back from the founding: a limit is hashed (§5.7)

        world.LayTheDay(barn, hens);
        Assert.Equal(0, barn.Store[Goods.Eggs]); // nobody seated

        barn.WorkerIds.Add(world.Villagers.First(v => v.CanWork).Id);
        world.LayTheDay(barn, hens);
        Assert.Equal(5, barn.Store[Goods.Eggs]);
        Assert.True(world.KnowsOf(Goods.Eggs));
        Assert.Equal(1_000, world.StockLimits.For(Goods.Eggs)); // set the day the first is laid
        Assert.Contains("gathering the eggs", world.SayTheHerd(barn), StringComparison.Ordinal);

        StepToTheStartOf(loop, Season.Fall);
        int laidBy = barn.Store.TakeAll(Goods.Eggs); // the spring and summer between, laid each day by TendTheHerds
        _output.WriteLine($"eggs laid through spring and summer: {laidBy}");
        world.LayTheDay(barn, hens);
        Assert.Equal(0, barn.Store[Goods.Eggs]);

        // Autumn's thinning: half kept — the cull's meat is chicken, poultry, and known once had.
        Assert.False(world.KnowsOf(Goods.Chicken));
        Assert.Equal(10, world.WinterStock(barn));
        barn.HerdHead = 20;
        Assert.True(world.CullABeast(barn));
        Assert.Equal(40, barn.Store[Goods.Chicken]);
        Assert.True(world.KnowsOf(Goods.Chicken));
    }

    /// <summary>⭐ Pork, chicken and eggs are known once had (call 8) — Meat, which cattle give, as it always was.</summary>
    [Fact]
    public void TheFarmyardsGoodsAreKnownOnceHad()
    {
        SimWorld world = AVillage().World;
        Assert.True(world.IsAFarmyardGood(Goods.Pork) && world.IsAFarmyardGood(Goods.Chicken) && world.IsAFarmyardGood(Goods.Eggs));
        Assert.False(world.IsAFarmyardGood(Goods.Meat));
        Assert.False(world.KnowsOf(Goods.Pork));
        world.RecordFoodProduced(Goods.Pork, 250);
        Assert.True(world.KnowsOf(Goods.Pork));
        Assert.False(world.KnowsOf(Goods.Eggs));
    }

    // ---------------------------------------------------------------
    //  § Goats (§5.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A barn that keeps goats has its pasture painted on steep ground; one keeping cattle is refused there, and told who may.
    /// </summary>
    [Fact]
    public void GoatsGrazeTheSteepGroundAndNoOtherKindDoes()
    {
        SimConfig hilly = ShippedConfig.Load() with { HillScalePercent = 200 };
        SimWorld on = SimFactory.CreatePhase0(hilly, new InMemoryLogSink()).World;
        SimWorld off = SimFactory.CreatePhase0(hilly with { SteepRefusesBuilding = false }, new InMemoryLogSink()).World;
        Workplace cattle = Posed(on, 9201, null);
        Workplace goats = Posed(on, 9202, Goats);
        Workplace cattleOff = Posed(off, 9201, null);

        GridPos steep = Steep(on).First(t => off.CanPaintWorkGround(cattleOff, t).Allowed);
        PlacementVerdict refused = on.CanPaintWorkGround(cattle, steep);
        Assert.False(refused.Allowed);
        Assert.Equal("Too steep to build on — only goats graze steep ground.", refused.Reason);
        Assert.True(on.CanPaintWorkGround(goats, steep).Allowed, on.CanPaintWorkGround(goats, steep).Reason);
    }

    private static Workplace Posed(SimWorld world, int id, int? kind) => new()
    {
        Store = new Stockpile(world.GoodsCatalog.Count),
        Id = id,
        Kind = JobKind.Herdsman,
        Name = $"posed barn {id}",
        Position = Point.CentreOf(world.Map.FoundingSite),
        Capacity = 1,
        HerdKind = kind,
    };

    private static IEnumerable<GridPos> Steep(SimWorld world)
    {
        GeneratedMap map = world.Map;
        for (int y = map.MinY; y < map.MinY + map.Height; y++)
        {
            for (int x = map.MinX; x < map.MinX + map.Width; x++)
            {
                var tile = new GridPos(x, y);
                Terrain ground = map.TerrainAt(tile);
                if (ground != Terrain.Water && !TerrainRules.IsSeam(ground) && world.IsWalkable(tile) && !world.StandsOn(tile)
                    && world.SlopeAt(tile) == Slope.Steep)
                {
                    yield return tile;
                }
            }
        }
    }

    // ---------------------------------------------------------------
    //  § Selective breeding (§5.6)
    // ---------------------------------------------------------------

    /// <summary>⭐ A master herdsman works out selective breeding with good hay; while known, every herd's births come a quarter sooner.</summary>
    [Fact]
    public void AMasterHerdsmanWorksOutSelectiveBreeding()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink());
        SimWorld world = loop.World;
        int breeding = Array.FindIndex(world.Config.Techniques.ToArray(), t => t.BirthsSoonerPercent > 0);
        Assert.Equal(KnowledgeState.Unknown, world.KnowledgeStates[breeding]);
        Assert.Equal(240, world.HeadDaysToABirth(world.Config.Animals[0]));

        Villager master = world.Villagers.First(v => v.Alive);
        SkillProgress progress = master.ProgressIn(world.TechniquesCatalog[breeding].Skill);
        progress.Work = int.MaxValue / 2;
        progress.Mastered = true;
        progress.MasteredHere = true;
        loop.Step(1);

        Assert.Equal(KnowledgeState.Known, world.KnowledgeStates[breeding]);
        Assert.Equal(25, world.BirthsSoonerPercent);
        Assert.Equal(180, world.HeadDaysToABirth(world.Config.Animals[0]));
        Assert.Equal(22, world.HeadDaysToABirth(world.Config.Animals[Pigs]));
    }

    // ---------------------------------------------------------------
    //  § The limits and the person (§5.7, §4)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The meat row says the game once and the farmyard's by name — each only once the village has had one, so a village that
    /// never kept a pig reads <i>"meat and game"</i> as before 7F. Eggs are a row of their own.
    /// </summary>
    [Fact]
    public void TheMeatRowNamesTheGameAndTheFarmyardOnceHad()
    {
        SimWorld world = AVillage().World;
        GoodsCatalog goods = world.GoodsCatalog;
        Assert.Equal("meat, game, pork and chicken", goods.LimitRowName(Goods.Meat));
        Assert.Equal("meat and game", world.LimitRowNameOf(Goods.Meat));
        world.RecordFoodProduced(Goods.Pork, 250);
        Assert.Equal("meat, game and pork", world.LimitRowNameOf(Goods.Meat));
        world.RecordFoodProduced(Goods.Chicken, 40);
        Assert.Equal("meat, game, pork and chicken", world.LimitRowNameOf(Goods.Meat));
        Assert.Equal("eggs", goods.LimitRowName(Goods.Eggs));
        Assert.Equal(Goods.Meat, goods.LimitRowOf(Goods.Pork));
        Assert.Equal(Goods.Eggs, goods.LimitRowOf(Goods.Eggs));
    }
}

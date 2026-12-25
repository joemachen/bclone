using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7D, the kitchen garden (`specs/fields-garden.md §5.2`; Joe's calls 3–6, D1241: <i>all as recommended</i>). A cottage's or a
/// manor's household digs the back of its fenced yard into up to two beds (four until D1386), grows one vegetable a year in turn, sows it in spring and
/// lifts it in autumn — a member with nothing else to do — and carries the lift to a store. Unlifted at the frost, it is lost.
/// </summary>
public sealed class GardenTests
{
    private readonly ITestOutputHelper _output;

    public GardenTests(ITestOutputHelper output) => _output = output;

    private static SimLoop AVillage(SimConfig? config = null, InMemoryLogSink? sink = null) =>
        SimFactory.CreatePhase0(config ?? VillageFixtures.Village, sink ?? new InMemoryLogSink());

    private static List<Household> Housed(SimWorld world) =>
        world.Households.Where(h => h.HasHome && world.LivingMembersOf(h) > 0).ToList();

    /// <summary>The fixture village with its first housed family made a cottage — the founders' houses stand, fenced, from Year 1.</summary>
    private static (SimLoop Loop, Household Family) ACottage(SimConfig? config = null, InMemoryLogSink? sink = null)
    {
        SimLoop loop = AVillage(config, sink);
        Household family = Housed(loop.World).First(h => loop.World.TheBedsOf(h).Count > 0);
        loop.World.SetHomeKind(family, BuildingKind.Cottage);
        return (loop, family);
    }

    private static void ToTheNext(SimLoop loop, Season season) => FarmFixtures.StepToTheStartOf(loop, season);

    /// <summary>A village of cabins learns no garden, holds no vegetable's limit and knows no vegetable — spring after spring.</summary>
    [Fact]
    public void ACabinVillageHasNoGarden()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        Assert.False(world.GardenLearned);
        Assert.All(world.Households, h => Assert.Null(h.Garden));
        Assert.All(world.GardenVegetables, v => Assert.False(world.KnowsOf(v)));
        Assert.All(world.GardenVegetables, v => Assert.Null(world.StockLimits.For(v)));
        Assert.Equal(5, world.GardenVegetables.Count);
    }

    /// <summary>
    /// ⭐ Call 3: the first spring a household lives in a cottage the garden is learned — said once — its beds laid out off the house,
    /// furthest first, up to two (D1386), and the vegetables known, their limits set.
    /// </summary>
    [Fact]
    public void ACottagesFirstSpringDigsItsBeds()
    {
        (SimLoop loop, Household family) = ACottage(VillageFixtures.Village with
        {
            StartingStockLimits = new Dictionary<string, int> { ["onions"] = 1000 },
        });
        SimWorld world = loop.World;
        Assert.Null(world.StockLimits.For(Goods.Onions)); // held back until the garden is learned: a limit is hashed state
        int moments = world.Moments.Count;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);

        Assert.True(world.GardenLearned);
        Moment told = Assert.Single(world.Moments.Skip(moments), m => m.Title == "A kitchen garden");
        _output.WriteLine(told.Body);
        Garden garden = Assert.IsType<Garden>(family.Garden);
        PlotShape plot = world.PlotFor(family.HomeTile!.Value, family.HomeFacing, family.Id);
        var yard = family.FencedTiles.Where(t => !plot.House.Contains(t)).ToList();
        _output.WriteLine($"yard {yard.Count}, beds {string.Join(" ", garden.Beds)}; {world.GoodsCatalog.NameOf(garden.Vegetable)}");
        Assert.Equal(Math.Min(2, yard.Count), garden.Beds.Count);
        Assert.All(garden.Beds, b => Assert.Contains(b, yard));
        GridPos home = family.HomeTile!.Value;
        int Far(GridPos t) => ((t.X - home.X) * (t.X - home.X)) + ((t.Y - home.Y) * (t.Y - home.Y));
        Assert.True(yard.Except(garden.Beds).All(t => Far(t) <= garden.Beds.Min(Far)), "a nearer tile was dug before a further one");
        Assert.True(world.KnowsOf(Goods.Onions));
        Assert.Equal(1000, world.StockLimits.For(Goods.Onions));
        Assert.All(Housed(world).Where(h => h.HomeKind == BuildingKind.Home), h => Assert.Null(h.Garden));
    }

    /// <summary>
    /// ⭐ Joe's two beds (D1386, *"Yes, two beds"*): the shipped numbers, and the code's own defaults beside them. Two of twenty-four
    /// are what four of twelve were, and one armful still takes them.
    /// </summary>
    [Fact]
    public void JoesTwoBedsShip()
    {
        SimConfig shipped = ShippedConfig.Load();
        Assert.Equal((2, 24), (shipped.GardenBeds, shipped.GardenYieldPerBed));
        Assert.Equal((2, 24), (new SimConfig().GardenBeds, new SimConfig().GardenYieldPerBed));
        Assert.True(shipped.GardenBeds * shipped.GardenYieldPerBed <= shipped.CarryCapacity, "a garden's lift is more than an armful");
    }

    /// <summary>
    /// ⭐ A village saved with four beds sown, opened with two the most (D1386): every bed it has dug is lifted that autumn and none of
    /// the crop is lost, its card counts the four until then, and the next spring lays out two — the same two furthest from the house.
    /// </summary>
    [Fact]
    public void AnOldSavesFourBedsAreLiftedAndTheNextSpringDigsTwo()
    {
        SimConfig four = VillageFixtures.Village with { GardenBeds = 4, GardenYieldPerBed = 12 };
        SimLoop old = AVillage(four);
        Household dug = Housed(old.World).First(h => old.World.TheBedsOf(h).Count == 4);
        old.World.SetHomeKind(dug, BuildingKind.Cottage);
        ToTheNext(old, Season.Summer);
        ToTheNext(old, Season.Spring);
        ToTheNext(old, Season.Summer);
        List<GridPos> was = dug.Garden!.Beds.ToList();
        Assert.Equal((4, 4), (was.Count, dug.Garden.Sown));

        JsonObject document = SaveGame.Capture(old, "test", "2026-12-25 12:00", "test");
        SimLoop loop = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), four with { GardenBeds = 2, GardenYieldPerBed = 24 }, null);
        SimWorld world = loop.World;
        Household family = world.Households.Single(h => h.Id == dug.Id);
        Garden garden = family.Garden!;
        Goods veg = garden.Vegetable;
        Assert.Equal(was, garden.Beds);
        Assert.Contains("4 of 4 beds", world.GardenLineFor(family));

        int before = world.FoodEverProducedOf(veg);
        ToTheNext(loop, Season.Fall);
        Assert.Equal(4, garden.Ready);
        ToTheNext(loop, Season.Winter);
        int lifted = world.FoodEverProducedOf(veg) - before;
        _output.WriteLine($"four beds dug, {lifted} {world.GoodsCatalog.NameOf(veg)} lifted; the next spring's beds {string.Join(" ", world.TheBedsOf(family))}");
        Assert.Equal(4 * 24, lifted);

        ToTheNext(loop, Season.Spring);
        Assert.Equal(was.Take(2), family.Garden!.Beds);
        Assert.NotEqual(veg, family.Garden.Vegetable);
    }

    /// <summary>⭐ Call 6: one vegetable a year, the five in turn, each household starting at its own.</summary>
    [Fact]
    public void TheVegetablesComeInTurn()
    {
        (SimLoop loop, Household family) = ACottage();
        SimWorld world = loop.World;
        Household other = Housed(world).First(h => h.Id != family.Id && world.TheBedsOf(h).Count > 0);
        world.SetHomeKind(other, BuildingKind.Manor);
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        Goods first = family.Garden!.Vegetable;
        Assert.NotEqual(first, other.Garden!.Vegetable);
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        IReadOnlyList<Goods> five = world.GardenVegetables;
        Assert.Equal(five[(five.ToList().IndexOf(first) + 1) % five.Count], family.Garden!.Vegetable);
    }

    /// <summary>
    /// ⭐ Calls 4 and 5: a member with nothing else to do sows every bed in spring and lifts every one in autumn, and the lift goes to a
    /// store — none of it into the household's own larder (D399).
    /// </summary>
    [Fact]
    public void ItIsSownInSpringAndLiftedToAStoreInAutumn()
    {
        (SimLoop loop, Household family) = ACottage();
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        Garden garden = family.Garden!;
        Goods veg = garden.Vegetable;
        var gardeners = new HashSet<int>();
        while (world.Clock.Season == Season.Spring)
        {
            loop.StepOnce();
            var out_ = world.Villagers.Where(v => v.State is VillagerState.WalkingToTheGarden or VillagerState.InTheGarden).ToList();
            foreach (Villager v in out_)
            {
                gardeners.Add(v.Id);
                Assert.Equal(family.Id, v.HouseholdId);
                Assert.True(v.CanWork, $"{v.FullName} cannot work and went to the garden");
            }

            Assert.True(out_.Count <= 1, $"{out_.Count} of the house in the garden at once — one holds it (`TendedBy`)");
        }

        _output.WriteLine($"{garden.Sown} of {garden.Beds.Count} sown by {gardeners.Count} hands");
        Assert.Equal(garden.Beds.Count, garden.Sown);
        Assert.NotEmpty(gardeners);

        ToTheNext(loop, Season.Fall);
        Assert.Equal(garden.Sown, garden.Ready);
        int larder = family.Stockpile[veg];
        int most = 0;
        while (world.Clock.Season == Season.Fall && (garden.Lifted < garden.Ready || world.Villagers.Any(v => v.Carried[veg] > 0)))
        {
            loop.StepOnce();
            Assert.All(world.Villagers, v => Assert.True(v.Carried[veg] <= world.Config.CarryCapacity, $"{v.FullName} carries {v.Carried[veg]} {veg}")); // an armful, then the store
            most = Math.Max(most, world.Villagers.Max(v => v.Carried[veg]));
        }

        _output.WriteLine($"the most anyone carried at once: {most}");
        _output.WriteLine($"{garden.Lifted} lifted, {garden.Gathered} {world.GoodsCatalog.NameOf(veg)}; stores hold {world.InStores(veg)}");
        Assert.Equal(garden.Ready, garden.Lifted);
        Assert.True(garden.Gathered > 0);
        Assert.Equal(garden.Gathered, world.FoodEverProducedOf(veg));

        Assert.True(world.InStores(veg) > 0, "the lift never reached a store");
        Assert.Equal(larder, family.Stockpile[veg]);
    }

    /// <summary>⭐ A seat-holder busy at their own work never goes out to the garden: it is fallback work (call 4, D357).</summary>
    [Fact]
    public void NobodyLeavesTheirWorkForIt()
    {
        (SimLoop loop, Household family) = ACottage();
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        while (world.Clock.Season == Season.Spring)
        {
            var before = world.Villagers.ToDictionary(v => v.Id, v => v.State);
            loop.StepOnce();
            foreach (Villager v in world.Villagers.Where(v => v.State == VillagerState.WalkingToTheGarden))
            {
                VillagerState was = before.GetValueOrDefault(v.Id, VillagerState.Idle);
                Assert.False(was is VillagerState.Sowing or VillagerState.Reaping or VillagerState.Gathering or VillagerState.Cutting,
                    $"{v.FullName} left {was} for the garden");
            }
        }
    }

    /// <summary>⭐ §5.2: what is not lifted by the frost is lost, said once, and the beds lie bare until spring.</summary>
    [Fact]
    public void UnliftedItIsLostAtTheFrost()
    {
        var sink = new InMemoryLogSink();
        (SimLoop loop, Household family) = ACottage(sink: sink);
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Fall);
        Garden garden = family.Garden!;
        garden.Sown = garden.Beds.Count;
        garden.Ready = garden.Beds.Count;
        garden.Lifted = 0;
        world.StockLimits.Set(garden.Vegetable, 0); // a met limit: nobody lifts it, the pose of a garden nobody was free to lift
        int lines = sink.Entries.Count;
        ToTheNext(loop, Season.Winter);
        Assert.Contains(sink.Entries.Skip(lines), e => e.Message.Contains("The frost took") && e.Message.Contains(family.Surname));
        Assert.Equal((0, 0, 0), (garden.Sown, garden.Ready, garden.Lifted));
        Assert.Equal("The garden: " + (garden.Beds.Count == 1 ? "1 bed" : $"{garden.Beds.Count} beds") + ", bare for the winter.",
            world.GardenLineFor(family));
    }

    /// <summary>⭐ A met limit leaves the lift in the ground, as a farm's (D348): a limit that stopped nothing would lie.</summary>
    [Fact]
    public void AMetLimitLeavesItInTheGround()
    {
        (SimLoop loop, Household family) = ACottage();
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        ToTheNext(loop, Season.Fall);
        Garden garden = family.Garden!;
        world.StockLimits.Set(garden.Vegetable, 0);
        // ⚠️ THE MEMBER WHO HOLDS THE GARDEN, IF ONE DOES (D1355): a housemate walking to it holds its claim and the next bed is
        // nobody else's to be asked — when the houses moved off other buildings' ground (D1355) one was on the way at autumn's start.
        Villager anyone = world.Villagers.FirstOrDefault(v => v.Id == garden.TendedBy && v.Alive)
            ?? world.Villagers.First(v => v.HouseholdId == family.Id && v.CanWork);
        Assert.Null(world.TheNextBed(family, anyone));
        world.StockLimits.Set(garden.Vegetable, null);
        Assert.Equal(garden.Beds[garden.Lifted], world.TheNextBed(family, anyone));
    }

    /// <summary>⭐ Its card line says a spring gone by unsown, plainly (§4.5).</summary>
    [Fact]
    public void ASpringUnsownIsSaid()
    {
        (SimLoop loop, Household family) = ACottage();
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        ToTheNext(loop, Season.Summer);
        family.Garden!.Sown = 0; // posed: nobody in the house was free this spring
        string? line = world.GardenLineFor(family);
        _output.WriteLine(line);
        Assert.Contains("lies unsown this year", line);
    }

    /// <summary>⭐ §5.2: hand-watered — a dry year's ripening withers fields, never a garden.</summary>
    [Fact]
    public void ADryYearNeverTouchesIt()
    {
        (SimLoop loop, Household family) = ACottage(VillageFixtures.Village with { DroughtAfterHarvests = 3, DroughtWellReachTiles = 0, DroughtRiverReachTiles = 0 });
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        ToTheNext(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;
        int sown = family.Garden!.Sown;
        Assert.True(sown > 0, "the pose needs a sown garden");
        ToTheNext(loop, Season.Fall);
        Assert.Equal(sown, family.Garden!.Ready);
        Assert.DoesNotContain(family.Garden.Beds, world.WitheredTiles.Contains);
    }

    /// <summary>⭐ §7: the latch and each garden hashed — sparsely — and saved; a save without them reads none.</summary>
    [Fact]
    public void ItIsSavedAndHashedSparsely()
    {
        (SimLoop loop, Household family) = ACottage();
        SimWorld world = loop.World;
        ulong cabin = StateHash.Compute(world);
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        loop.StepOnce();
        Garden garden = family.Garden!;
        ulong posed = StateHash.Compute(world);
        Assert.NotEqual(cabin, posed);

        void Moves(Action change, Action back)
        {
            change();
            Assert.NotEqual(posed, StateHash.Compute(world));
            back();
            Assert.Equal(posed, StateHash.Compute(world));
        }

        Moves(() => world.GardenLearned = false, () => world.GardenLearned = true);
        Moves(() => garden.Sown++, () => garden.Sown--);
        Moves(() => garden.Ready++, () => garden.Ready--);
        Moves(() => garden.Lifted++, () => garden.Lifted--);
        Moves(() => garden.Gathered++, () => garden.Gathered--);
        Moves(() => garden.Year++, () => garden.Year--);
        Moves(() => garden.TendedBy += 7, () => garden.TendedBy -= 7);
        Goods veg = garden.Vegetable;
        Moves(() => garden.Vegetable = veg == Goods.Beans ? Goods.Cabbage : Goods.Beans, () => garden.Vegetable = veg);
        GridPos bed = garden.Beds[0];
        Moves(() => garden.Beds[0] = new GridPos(bed.X + 1, bed.Y), () => garden.Beds[0] = bed);

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-16 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.True(loaded.World.GardenLearned);
        Garden back = loaded.World.Households.Single(h => h.Id == family.Id).Garden!;
        Assert.Equal(garden.Beds, back.Beds);
        Assert.Equal((garden.Vegetable, garden.Year, garden.Sown, garden.TendedBy), (back.Vegetable, back.Year, back.Sown, back.TendedBy));
        Assert.Equal(posed, StateHash.Compute(loaded.World));
    }

    /// <summary>⭐ A garden's vegetable is food: a row marked <c>garden</c> that is not food is refused at load, by name.</summary>
    [Fact]
    public void AGardenGoodThatIsNotFoodIsRefused()
    {
        SimConfig config = VillageFixtures.Village;
        var goods = config.GoodsCatalog.Select(g => g.Id == (int)Goods.Beans ? g with { Nutrition = 0, FoodGroup = FoodGroup.None } : g).ToArray();
        SimConfigException refused = Assert.Throws<SimConfigException>(() => (config with { GoodsList = goods }).Validate());
        _output.WriteLine(refused.Message);
        Assert.Contains("\"garden\"", refused.Message);
        Assert.Contains("beans", refused.Message);
    }

    /// <summary>⭐ The house's own tiles are never dug: with room for every tile, the beds are exactly the yard beyond the walls.</summary>
    [Fact]
    public void TheHouseIsNeverDug()
    {
        (SimLoop loop, Household family) = ACottage(VillageFixtures.Village with { GardenBeds = 99 });
        SimWorld world = loop.World;
        PlotShape plot = world.PlotFor(family.HomeTile!.Value, family.HomeFacing, family.Id);
        var yard = family.FencedTiles.Where(t => !plot.House.Contains(t)).ToHashSet();
        Assert.True(plot.House.Any(family.FencedTiles.Contains), "the pose needs a fence that holds the house");
        Assert.True(yard.SetEquals(world.TheBedsOf(family)));
    }

    /// <summary>
    /// ⭐ An armful, then the store (D1243): with beds of 50 against an armful of 80, the lifter carries one bed's worth to a store and
    /// comes back for the next (beds of 30, two to an armful, while a garden was four: D1386) — never more than an armful at once, and every bed lifted.
    /// </summary>
    [Fact]
    public void AFullArmfulGoesToTheStoreBeforeTheNextBed()
    {
        (SimLoop loop, Household family) = ACottage(VillageFixtures.Village with { GardenYieldPerBed = 50 });
        SimWorld world = loop.World;
        ToTheNext(loop, Season.Summer);
        ToTheNext(loop, Season.Spring);
        ToTheNext(loop, Season.Fall);
        Garden garden = family.Garden!;
        Goods veg = garden.Vegetable;
        Assert.True(garden.Ready * 50 > world.Config.CarryCapacity, "the pose needs more than an armful");
        int most = 0;
        while (world.Clock.Season == Season.Fall && (garden.Lifted < garden.Ready || world.Villagers.Any(v => v.Carried[veg] > 0)))
        {
            loop.StepOnce();
            most = Math.Max(most, world.Villagers.Max(v => v.Carried[veg]));
        }

        _output.WriteLine($"{garden.Lifted} of {garden.Ready} lifted, {garden.Gathered}; the most carried at once {most}");
        Assert.Equal(garden.Ready, garden.Lifted);
        Assert.True(most <= world.Config.CarryCapacity, $"{most} carried at once");
    }
}


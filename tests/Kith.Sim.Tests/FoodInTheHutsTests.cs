using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// Food in the huts — <c>specs/food-in-the-huts.md</c> (D964–D965). Joe's Ravenscar: the Fullers starved beside 1,914 meat in
/// the lodge, the shelves at 318. Piece A: the marketers go to a swollen food hut first while the shelves are thin (§3), and the
/// hut's card and the season's log say where the food is (§4).
/// </summary>
public sealed class FoodInTheHutsTests
{
    private readonly ITestOutputHelper _output;

    public FoodInTheHutsTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village with { StartingHouseholds = 4 };

    /// <summary>
    /// A settled village with a lodge holding <paramref name="meat"/>, a marketer seated at the market, every store's food taken
    /// out and <paramref name="shelves"/> produce put back in a granary (a storehouse holding food, so the counter has a restock
    /// to offer), and the counter empty.
    /// </summary>
    private static (SimLoop Loop, Workplace Lodge, Villager Marketer, StoreBuilding Granary) APose(SimConfig config, int meat, Func<SimWorld, int> shelves)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        loop.Step(config.TicksPerYear + 1);
        return Pose(world, lodge, meat, shelves, loop);
    }

    private static (SimLoop Loop, Workplace Lodge, Villager Marketer, StoreBuilding Granary) Pose(
        SimWorld world, Workplace lodge, int meat, Func<SimWorld, int> shelves, SimLoop loop)
    {
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(goods);
            }
        }

        StoreBuilding granary = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);
        int put = shelves(world);
        Assert.Equal(put, granary.Put(Goods.Produce, put));
        Assert.Equal(put, world.FoodInGranaries());

        lodge.Store.TakeAll(Goods.Meat);
        lodge.Store.Add(Goods.Meat, meat);

        Workplace market = world.Workplaces.First(w => w.Kind == JobKind.Marketer && !w.IsSite);
        Villager marketer = world.Villagers.First(v => v.Alive && v.CanWork && v.WorkplaceId != lodge.Id);
        marketer.WorkplaceId = market.Id;
        if (!market.WorkerIds.Contains(marketer.Id))
        {
            market.WorkerIds.Add(marketer.Id);
        }

        // Nobody walking to the lodge already: the marketer's claim is one a hut (D370).
        foreach (Villager villager in world.Villagers)
        {
            if (villager.State == VillagerState.ClearingABuffer)
            {
                villager.State = VillagerState.Idle;
                villager.ErrandX = 0;
                villager.ErrandY = 0;
            }
        }

        return (loop, lodge, marketer, granary);
    }

    private static int JustUnder(SimWorld world, int perHead) => world.Population * perHead - 1;

    private static int AtTheLine(SimWorld world, int perHead) => world.Population * perHead;

    private const int Swollen = 2_000; // the lodge holds 2,700 (`hunting_lodge_buffer`): half or more is swollen

    // ---------------------------------------------------------------
    //  §3 — the marketers first
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ §3: the shelves a unit under 15 a head and the lodge swollen — the marketer's errand is the lodge's meat, ahead of
    /// a counter that wants stocking from a granary that holds food.
    /// </summary>
    [Fact]
    public void WhileTheShelvesAreThinAMarketerGoesToASwollenHutFirst()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, Swollen, w => JustUnder(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;
        Assert.True(world.BufferIsSwollen(lodge), "the premise: the lodge is swollen");
        Assert.True(granary.Store[Goods.Produce] > 0, "the premise: a storehouse holds food for the counter");

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);
        _output.WriteLine($"{marketer.Name} plans {next?.Goods} from ({next?.Source.X},{next?.Source.Y}); lodge at {lodge.Tile}");

        Assert.Equal(lodge.Tile, next?.Source);
        Assert.Equal(Goods.Meat, next?.Goods);
    }

    /// <summary>§3: at the line the old order stands — the counter first, from the granary.</summary>
    [Fact]
    public void WithTheShelvesAtTheLineTheCounterComesFirst()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, Swollen, w => AtTheLine(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);
        _output.WriteLine($"{marketer.Name} plans {next?.Goods} from ({next?.Source.X},{next?.Source.Y})");

        Assert.NotNull(next);
        Assert.NotEqual(lodge.Tile, next!.Value.Source);
        Assert.Equal(granary.Tile, next.Value.Source);
    }

    /// <summary>§3: at nought the rule is off — the thin shelves and the swollen lodge, and the counter still comes first.</summary>
    [Fact]
    public void AtNoughtTheMarketersKeepTheOldOrder()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config with { MarketHutsFirstPerHead = 0 }, Swollen, _ => 10);
        SimWorld world = loop.World;

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.NotNull(next);
        Assert.Equal(granary.Tile, next!.Value.Source);
        Assert.NotEqual(lodge.Tile, next.Value.Source);
    }

    /// <summary>§3: a hut below half is not swollen, and waits its turn as before.</summary>
    [Fact]
    public void AHutBelowHalfIsNotFirst()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, 1_000, w => JustUnder(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;
        Assert.False(world.BufferIsSwollen(lodge), "the premise: below half");

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.Equal(granary.Tile, next?.Source);
    }

    /// <summary>§3: a hut somebody is already walking to is never the marketer's (D370's one claim).</summary>
    [Fact]
    public void NeverAHutSomebodyIsClearing()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, Swollen, w => JustUnder(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;
        Villager other = world.Villagers.First(v => v.Alive && v.CanWork && v.Id != marketer.Id);
        other.State = VillagerState.ClearingABuffer;
        other.ErrandX = lodge.Tile.X;
        other.ErrandY = lodge.Tile.Y;
        Assert.True(world.SomebodyIsClearing(lodge.Tile));

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.Equal(granary.Tile, next?.Source);
    }

    // ---------------------------------------------------------------
    //  §4 — the warning
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §4: the warning holds with the shelves a unit under 10 a head and the lodge swollen, and names the lodge; at the line,
    /// with the lodge below half, or at nought, it does not.
    /// </summary>
    [Fact]
    public void TheWarningHoldsOnlyWhileTheShelvesAreThinBesideASwollenHut()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, w => JustUnder(w, w.Config.HutWarningPerHead));
        SimWorld world = loop.World;
        Assert.Same(lodge, world.FoodWaitingInAHut());

        (SimLoop atLine, _, _, _) = APose(Config, Swollen, w => AtTheLine(w, w.Config.HutWarningPerHead));
        Assert.Null(atLine.World.FoodWaitingInAHut());

        (SimLoop belowHalf, _, _, _) = APose(Config, 1_000, w => JustUnder(w, w.Config.HutWarningPerHead));
        Assert.Null(belowHalf.World.FoodWaitingInAHut());

        (SimLoop off, _, _, _) = APose(Config with { HutWarningPerHead = 0 }, Swollen, _ => 0);
        Assert.Null(off.World.FoodWaitingInAHut());
    }

    /// <summary>
    /// ⭐ §4: the lodge's card leads with the warning — the shelves, the people, what waits here, who carries it, and what
    /// would bring it in — and says what it said before once the shelves are filled.
    /// </summary>
    [Fact]
    public void TheHutsCardSaysWhereTheFoodIs()
    {
        (SimLoop loop, Workplace lodge, _, StoreBuilding granary) = APose(Config, Swollen, w => JustUnder(w, w.Config.HutWarningPerHead));
        SimWorld world = loop.World;

        string note = world.SwollenBufferNote(lodge);
        _output.WriteLine(note);
        Assert.StartsWith($"Only {world.FoodInGranaries().Grouped()} food on the shelves for {world.Population} people", note);
        Assert.Contains("2,000 waiting here", note);
        Assert.Contains("More hands here, or a granary beside it, would bring it in.", note);
        string who = lodge.WorkerIds.Count switch
        {
            0 => "nobody is carrying it in",
            1 => $"{world.FindVillager(lodge.WorkerIds[0])!.Name} carries it in alone",
            _ => "carry it in",
        };
        Assert.Contains(who, note);

        granary.Put(Goods.Produce, world.Population * world.Config.HutWarningPerHead);
        Assert.StartsWith("Working — 2,000 waiting to be carried in", world.SwollenBufferNote(lodge));
    }

    /// <summary>§4: who carries it in, by the seats filled — one by name and alone, two by name, nobody said so.</summary>
    [Fact]
    public void TheCardNamesWhoCarriesItIn()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, _ => 0);
        SimWorld world = loop.World;
        var hands = world.Villagers.Where(v => v.Alive && v.CanWork).Take(2).ToList();
        Assert.Equal(2, hands.Count);

        lodge.WorkerIds.Clear();
        Assert.Contains("— nobody is carrying it in.", world.SwollenBufferNote(lodge));

        lodge.WorkerIds.Add(hands[0].Id);
        Assert.Contains($"— {hands[0].Name} carries it in alone.", world.SwollenBufferNote(lodge));

        lodge.WorkerIds.Add(hands[1].Id);
        Assert.Contains($"— {hands[0].Name} and {hands[1].Name} carry it in.", world.SwollenBufferNote(lodge));
    }

    /// <summary>
    /// ⭐ §4: at a season's turn with the warning holding, one Warning line in the log naming the hut and the shelves — and none
    /// at nought.
    /// </summary>
    [Theory]
    [InlineData(10, 1)]
    [InlineData(0, 0)]
    public void TheSeasonsTurnSaysWhereTheFoodIs(int perHead, int lines)
    {
        var sink = new InMemoryLogSink(LogLevel.Info);
        SimConfig config = Config with { HutWarningPerHead = perHead };
        SimLoop loop = SimFactory.CreatePhase0(config, sink);
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        loop.Step(config.TicksPerYear + 1);
        ulong season = (ulong)config.TicksPerDay * (ulong)config.DaysPerSeason;
        while (world.Tick % season != 0UL) // the systems see the tick before it advances (`SimLoop`)
        {
            loop.Step(1);
        }

        Pose(world, lodge, 2_600, _ => 0, loop);
        sink.Clear();
        loop.Step(1);

        var said = sink.Entries.Where(e => e.Message.StartsWith("The food is waiting in the huts", StringComparison.Ordinal)).ToList();
        foreach (LogEntry e in said)
        {
            _output.WriteLine(e.ToString());
        }

        Assert.Equal(lines, said.Count);
        if (lines > 0)
        {
            Assert.Equal(LogCategory.Warning, said[0].Category);
            Assert.Contains($"in the {lodge.Name}", said[0].Message);
        }

        // And not again the next day: once a season.
        sink.Clear();
        loop.Step(config.TicksPerDay);
        Assert.DoesNotContain(sink.Entries, e => e.Message.StartsWith("The food is waiting in the huts", StringComparison.Ordinal));
    }

    /// <summary>The two numbers ship as measured, and neither may be negative (§3, §4).</summary>
    [Fact]
    public void TheNumbersShipAsMeasured()
    {
        SimConfig c = ShippedConfig.Load();
        Assert.Equal(15, c.MarketHutsFirstPerHead);
        Assert.Equal(10, c.HutWarningPerHead);
        Assert.Throws<SimConfigException>(() => (c with { MarketHutsFirstPerHead = -1 }).Validate());
        Assert.Throws<SimConfigException>(() => (c with { HutWarningPerHead = -1 }).Validate());
    }
}

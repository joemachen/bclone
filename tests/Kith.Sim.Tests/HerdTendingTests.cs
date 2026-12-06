using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ THE HERDSMAN TENDS HIS HERD (D1060; Joe, 2026-12-05: <i>"the herdsmen should 'tend' their livestock ... i havent seen any
/// workers in the sheep field"</i>; <c>warm-clothing.md §12.4</c> call 14, <i>"Call 14 agree"</i>): with the herd's work done
/// and no ground to tidy or harvest to help with, out to a beast where it grazes for a day, spring to autumn, cattle and sheep
/// alike — where until now he went home to wait. The look only: nothing made, grown or learned (the farmer's tending, D511).
/// </summary>
public sealed class HerdTendingTests
{
    private const int Sheep = 1;

    /// <summary>
    /// A flock with its pasture, a year on (the founding's food first, ShearingTests' shape), stepped to <paramref name="season"/>.
    /// Two grown villagers are pinned to the herd, so its seats stay filled when it asks for nothing — as his Ashbourne's two
    /// hands stayed seated all summer and autumn — and the test is of what a seated herdsman does, not of the quota.
    /// </summary>
    private static (SimLoop Loop, Workplace Barn) AKeptFlock(Season season, SimConfig? config = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(config ?? ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 60);
        Assert.True(world.SetHerdKind(barn, Sheep).Allowed);
        barn.HerdHead = 10;
        foreach (Villager hand in world.Villagers.Where(v => v.Alive && v.CanWork).OrderBy(v => v.Id).Take(2))
        {
            world.SetPinnedTrade(hand, JobKind.Herdsman);
        }

        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 10;
        StepToTheStartOf(loop, season);
        return (loop, barn);
    }

    private static void HayIn(SimWorld world, Workplace barn)
    {
        StoreBuilding store = world.BarnStoreOf(barn)!;
        int wanted = world.WinterHayWanted(barn) - store.Store[Goods.Hay];
        if (wanted > 0)
        {
            store.Store.Receive(Goods.Hay, wanted);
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

    /// <summary>Ticks the barn's hands spent tending, each checked standing at a beast of the herd, where it grazes.</summary>
    private static int TendingTicks(SimLoop loop, Workplace barn, int days, HashSet<GridPos>? at = null)
    {
        SimWorld world = loop.World;
        int ticks = 0;
        for (int t = 0; t < days * world.Config.TicksPerDay; t++)
        {
            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                Villager v = world.FindVillager(id)!;
                if (v.State != VillagerState.TendingTheHerd || v.ActionTicksRemaining <= 0)
                {
                    continue;
                }

                Assert.Contains(v.Tile, Enumerable.Range(0, barn.HerdHead).Select(head => world.WhereToTend(barn, head)).OfType<GridPos>());
                Assert.Equal("tending the herd", BehaviorSystem.Describe(v.State));
                if (!v.JustAte)
                {
                    Assert.Equal($"tending the herd at {barn.Name}", v.DescribeState(barn.Name));
                }
                at?.Add(v.Tile);
                ticks++;
            }
        }

        return ticks;
    }

    /// <summary>
    /// ⭐ Out among the herd: a summer with the flock shorn and the hay in, the herdsmen spend days at the beasts — several of them,
    /// not one — and go home between (the farmer's shape, D511): nobody tends from anywhere but a rest at home. D1060's shape, so
    /// with <c>herd_stays_out</c> off; staying out is <see cref="AHerdsmanStaysOutWithTheFlock"/>.
    /// </summary>
    [Fact]
    public void AHerdsmanWithTheHerdsWorkDoneTendsIt()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Summer, HomeBetween());
        SimWorld world = loop.World;
        for (int t = 0; t < world.Config.TicksPerSeason / 2 && world.ShearIsOwed(barn); t++)
        {
            loop.StepOnce();
        }

        Assert.False(world.ShearIsOwed(barn), "the flock was not shorn by the summer's half");
        var at = new HashSet<GridPos>();
        int ticks = TendingTicks(loop, barn, 10, at);

        Assert.True(barn.WorkerIds.Count > 0, "nobody keeps the herd");
        Assert.True(ticks >= 8, $"only {ticks} ticks tending in ten summer days with the work done");
        Assert.True(at.Count >= 2, $"the herd was tended at only {at.Count} beasts");

        // The look only, as the farmer's (D511): no trade grows from it.
        Assert.False(SkillSystem.OutOnTheWork(VillagerState.TendingTheHerd));
    }

    /// <summary>
    /// ⭐ A tend is set out on from a rest at home, never straight from the herd's branch (D1060): a herdsman who tended beast after
    /// beast was the one free in his household every few ticks, took its fetches — which come before any job — and on his
    /// Ashbourne sheared 19 of 32. Every tend here begins with its herdsman last seen resting at home — with <c>herd_stays_out</c>
    /// off, D1060's shape; on (D1065), his household's errands are kept off him instead (<see cref="HisHouseholdsErrandsAreNotHisWhileHeIsOut"/>).
    /// </summary>
    [Fact]
    public void AHerdsmanSetsOutToTendFromARestAtHome()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall, HomeBetween());
        SimWorld world = loop.World;
        var before = new Dictionary<int, VillagerState>();
        int setOut = 0;
        for (int t = 0; t < 20 * world.Config.TicksPerDay; t++)
        {
            foreach (int id in barn.WorkerIds)
            {
                before[id] = world.FindVillager(id)!.State;
            }

            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                if (world.FindVillager(id)!.State == VillagerState.TendingTheHerd && before.GetValueOrDefault(id) != VillagerState.TendingTheHerd)
                {
                    Assert.Equal(VillagerState.Resting, before.GetValueOrDefault(id));
                    setOut++;
                }
            }
        }

        Assert.True(setOut >= 2, $"only {setOut} tends set out on in twenty autumn days");
    }

    /// <summary>
    /// Winter is the hay's — put out, not tended: tended through an autumn, then at winter's turn no tend is set out on, and one
    /// under way when it turns is given up on arriving. One already standing at a beast when it turns finishes its day — out with
    /// the flock (D1065) that is often — and no more: past winter's first <c>herd_tend_ticks</c>, nobody is tending.
    /// </summary>
    [Fact]
    public void NobodyTendsTheHerdInWinter()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        SimWorld world = loop.World;
        int autumn = 0, winter = 0, wintry = 0;
        for (int t = 0; t < world.Config.TicksPerSeason + 10 * world.Config.TicksPerDay; t++)
        {
            int set = SetOut(loop, barn, out int working);
            if (world.Clock.IsWinter)
            {
                winter += set + (wintry++ >= world.Config.HerdTendTicks ? working : 0);
            }
            else
            {
                autumn += set;
            }
        }

        Assert.True(autumn > 0, "nobody tended in the autumn to try it");
        Assert.Equal(0, winter);
    }

    /// <summary>One tick: how many of the barn's hands set out to tend on it, and how many stand tending.</summary>
    private static int SetOut(SimLoop loop, Workplace barn, out int working)
    {
        SimWorld world = loop.World;
        var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
        loop.StepOnce();
        HayIn(world, barn);
        int set = 0;
        working = 0;
        foreach (int id in barn.WorkerIds)
        {
            Villager v = world.FindVillager(id)!;
            set += v.State == VillagerState.TendingTheHerd && before.GetValueOrDefault(id) != VillagerState.TendingTheHerd ? 1 : 0;
            working += v.State == VillagerState.TendingTheHerd && v.ActionTicksRemaining > 0 ? 1 : 0;
        }

        return set;
    }

    /// <summary>
    /// ⭐ The herd's work comes first: with its winter's hay still to cut, the herdsmen cut it — the tending is only where they went
    /// home to wait.
    /// </summary>
    [Fact]
    public void TheHerdsWorkComesBeforeTheTending()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        SimWorld world = loop.World;
        BarnEmpty(world, barn);
        barn.HayCutThisYear = 0;
        Assert.NotNull(world.NextPastureToCut(barn));
        int setOut = 0, cutting = 0;
        for (int t = 0; t < 8 * world.Config.TicksPerDay; t++)
        {
            var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
            loop.StepOnce();
            foreach (int id in barn.WorkerIds)
            {
                VillagerState s = world.FindVillager(id)!.State;
                setOut += s == VillagerState.TendingTheHerd && before.GetValueOrDefault(id) != s && world.NextPastureToCut(barn) is not null ? 1 : 0;
                cutting += s == VillagerState.CuttingHay ? 1 : 0;
            }
        }

        Assert.True(cutting > 0, "nobody cut the hay");
        Assert.Equal(0, setOut);
    }

    private static SimConfig HomeBetween() => ShippedConfig.Established() with { HerdStaysOut = false };

    /// <summary>
    /// ⭐ STAYING OUT WITH THE FLOCK (D1065, Joe: *"stay out with the flock"*; *"Yes, switch it on"*): with the herd's work done, an
    /// autumn's herdsmen spend far more of it among their beasts than going home between tends — on his saves 47 → 85 hand-ticks on
    /// Ashbourne, 25 → 188 on <c>w10-art-shearing</c>, spring to autumn. And it is the shipped data's.
    /// </summary>
    [Fact]
    public void AHerdsmanStaysOutWithTheFlock()
    {
        (SimLoop home, Workplace homeBarn) = AKeptFlock(Season.Fall, HomeBetween());
        int between = TendingTicks(home, homeBarn, 20);
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        var at = new HashSet<GridPos>();
        int stayed = TendingTicks(loop, barn, 20, at);

        Assert.True(ShippedConfig.Load().HerdStaysOut, "the shipped data does not keep the herdsman out with his flock");
        Assert.True(stayed >= 2 * Math.Max(between, 1), $"{stayed} ticks tending staying out, {between} going home between");
        Assert.True(at.Count >= 4, $"the herd was tended at only {at.Count} beasts");
    }

    /// <summary>
    /// ⛔ His household's ordinary errands are not his while he is out (D1065): D1060's first build went beast to beast and took
    /// them — they come before any job — and sheared 19 of 32 on his Ashbourne. A tend here is never followed by a fetch.
    /// </summary>
    [Fact]
    public void HisHouseholdsErrandsAreNotHisWhileHeIsOut()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Spring);
        SimWorld world = loop.World;
        int fetched = 0, tends = 0;
        for (int t = 0; t < 2 * world.Config.TicksPerSeason; t++)
        {
            var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
            var beast = barn.WorkerIds.ToDictionary(id => id, id => (world.FindVillager(id)!.ErrandX, world.FindVillager(id)!.ErrandY));
            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                // A tend ends in something else or in the next beast's (D1066: a beast he cannot reach is passed for the next, so
                // he goes beast to beast more) — each a moment the errand line is asked.
                Villager v = world.FindVillager(id)!;
                if (before.GetValueOrDefault(id) == VillagerState.TendingTheHerd
                    && (v.State != VillagerState.TendingTheHerd || (v.ErrandX, v.ErrandY) != beast.GetValueOrDefault(id)))
                {
                    tends++;
                    fetched += v.State == VillagerState.FetchingFromStore ? 1 : 0;
                }
            }
        }

        Assert.True(tends >= 4, $"only {tends} tends ended to try it");
        Assert.Equal(0, fetched);
    }

    /// <summary>
    /// ⭐ After a haul, back to the flock, not home (D1065): on his Ashbourne the walk home from the far store after each haul was
    /// most of the herdsmen's autumn, and no tend is offered on it. With the barn's fleeces to carry, no haul ends in a walk home.
    /// </summary>
    [Fact]
    public void AfterAHaulTheHerdsmanGoesBackToTheFlock()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        SimWorld world = loop.World;
        int hauls = 0, home = 0;
        for (int t = 0; t < 20 * world.Config.TicksPerDay; t++)
        {
            if (t % world.Config.TicksPerDay == 0)
            {
                barn.Store.Add(Goods.Wool, world.Config.CarryCapacity);
            }

            var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                Villager v = world.FindVillager(id)!;
                if (before.GetValueOrDefault(id) == VillagerState.HaulingToStore && v.State != VillagerState.HaulingToStore)
                {
                    hauls++;
                    home += v.State == VillagerState.TravelingHome && !v.IsCarrying ? 1 : 0;
                }
            }
        }

        Assert.True(hauls >= 3, $"only {hauls} hauls ended to try it");
        Assert.Equal(0, home);
    }

    /// <summary>
    /// ⛔ The shearing keeps him from his household's errands (D1066, Joe: <i>"Build both"</i>; <c>shear_errand_hold_days</c>): on his
    /// Ashbourne's second summer both herdsmen set off in spring's last days for a store across the valley, and the flock waited for
    /// them until summer's day 22 — 21 of 33 shorn. From that many days before summer until the flock is shorn, no hand of a
    /// fleeced flock starts a household fetch; with the hold off, the same days in the same village start some.
    /// </summary>
    [Fact]
    public void TheShearingKeepsHimFromHisHouseholdsErrands()
    {
        int free = ErrandsNearTheShearing(ShippedConfig.Established() with { ShearErrandHoldDays = 0 }, out _);
        int held = ErrandsNearTheShearing(ShippedConfig.Established(), out int shornBy);
        Assert.True(free > 0, $"with the hold off nobody started an errand in the days it covers ({free}): the test proves nothing");
        Assert.Equal(0, held);
        Assert.True(shornBy > 0, "the flock was not shorn by summer's end");
        Assert.Equal(10, ShippedConfig.Load().ShearErrandHoldDays);
        Assert.Throws<SimConfigException>(() => (ShippedConfig.Established() with { ShearErrandHoldDays = -1 }).Validate());
    }

    /// <summary>
    /// The household fetches the barn's hands start from the shipped hold's first day (spring's last ten) until the flock is shorn,
    /// in summer — the house's food cut to nine twentieths each morning, so a fetch is always wanted; <paramref name="shornBy"/> the summer's day
    /// the flock was shorn (0, not by summer's end).
    /// </summary>
    private static int ErrandsNearTheShearing(SimConfig config, out int shornBy)
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Spring, config);
        SimWorld world = loop.World;
        int from = world.Config.DaysPerSeason - ShippedConfig.Load().ShearErrandHoldDays;
        while (world.Clock.DayOfSeason <= from)
        {
            loop.StepOnce();
            HayIn(world, barn);
        }

        int started = 0;
        shornBy = 0;
        while (world.Clock.Season != Season.Fall && shornBy == 0)
        {
            if (world.Tick % (ulong)world.Config.TicksPerDay == 0UL)
            {
                foreach (int id in barn.WorkerIds)
                {
                    // Nine twentieths of the house's food kept: under the ordinary fetch's half (`fetch_below_share_percent`), over the
                    // emergency's floor, which still reaches him (`TryEmergencyRestock`).
                    Household house = world.HouseKeptBy(world.FindVillager(id)!);
                    int keep = world.TargetFoodFor(house) * 9 / 20;
                    foreach (Goods food in Enum.GetValues<Goods>().Where(g => world.GoodsCatalog.Edible(g)))
                    {
                        house.Stockpile.TryTake(food, Math.Min(house.Stockpile[food], Math.Max(0, world.FoodIn(house.Stockpile) - keep)));
                    }
                }
            }

            var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                // Not the tick the last head was shorn: an errand then is his again.
                started += before.GetValueOrDefault(id) != VillagerState.FetchingFromStore
                    && world.FindVillager(id)!.State == VillagerState.FetchingFromStore
                    && (world.Clock.Season == Season.Spring || world.ShearIsOwed(barn)) ? 1 : 0;
            }

            shornBy = world.Clock.Season == Season.Summer && !world.ShearIsOwed(barn) ? world.Clock.DayOfSeason : 0;
        }

        return started;
    }

    private static void BarnEmpty(SimWorld world, Workplace barn)
    {
        StoreBuilding store = world.BarnStoreOf(barn)!;
        store.Store.TryTake(Goods.Hay, store.Store[Goods.Hay]);
    }

    /// <summary><c>herd_tend_ticks</c> 0 switches it off — he goes home to wait, as before; a negative is refused.</summary>
    [Fact]
    public void HerdTendTicksZeroSwitchesItOff()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Summer, ShippedConfig.Established() with { HerdTendTicks = 0 });
        Assert.True(barn.WorkerIds.Count > 0, "nobody keeps the herd");
        Assert.Equal(0, TendingTicks(loop, barn, 30));
        Assert.Equal(4, ShippedConfig.Load().HerdTendTicks);
        Assert.Throws<SimConfigException>(() => (ShippedConfig.Established() with { HerdTendTicks = -1 }).Validate());
    }
}

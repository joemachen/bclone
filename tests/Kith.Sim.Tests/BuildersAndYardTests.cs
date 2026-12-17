using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Ravenscar's builders, the goods on the ground, and the mason's yard (D1264–D1267) — Joe's <i>"All five, as recommended"</i> on
/// the write-up of his Year-36 Ravenscar: a builder carrying a site's goods is never sent on a family errand (A); a second builder
/// fetches what the site still owes, never a duplicate (B); the ground says why its goods lie there and never counts a market (C); the
/// mason's yard is learned at 1,000 stone laid in buildings (D); and the yard's goods start at low limits (E, in the data).
/// </summary>
public sealed class BuildersAndYardTests
{
    private readonly ITestOutputHelper _output;

    public BuildersAndYardTests(ITestOutputHelper output) => _output = output;

    /// <summary>A village with one granary marked, logs and stone in store, and two villagers kept on building — their arms emptied.</summary>
    private static (SimLoop Loop, Workplace Site, Villager A, Villager B) OneSiteTwoBuilders()
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;

        Assert.True(world.Mark(BuildingKind.Granary, ClearGroundNear(world, BuildingKind.Granary)).Allowed);
        Workplace site = Assert.Single(world.BuildQueue());

        StoreBuilding store = world.StoreBuildings.First(s => s.Gives(Goods.Logs) && s.Gives(Goods.Stone));
        store.Store.Receive(Goods.Logs, 400);
        store.Store.Receive(Goods.Stone, 400);

        Villager[] builders = world.Villagers.Where(v => v.Alive && v.CanWork).Take(2).ToArray();
        foreach (Villager builder in builders)
        {
            world.SetPinnedTrade(builder, JobKind.Builder);
        }

        loop.Step(world.Config.TicksPerDay);
        Assert.All(builders, b => Assert.Equal(JobKind.Builder, world.FindWorkplace(b.WorkplaceId)?.Kind));
        foreach (Villager builder in builders)
        {
            EmptyTheArms(builder);
        }

        // ⚠️ The premise: the site still owes everything, so what is in somebody's arms decides what is owed.
        Assert.Equal((40, 30), (site.Construction!.StillNeeded(Goods.Logs), site.Construction.StillNeeded(Goods.Stone)));
        return (loop, site, builders[0], builders[1]);
    }

    private static void EmptyTheArms(Villager villager)
    {
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            villager.Carried.TakeAll((Goods)g);
        }
    }

    // ---------------------------------------------------------------
    //  A — a builder carrying a site's goods takes them there first
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The one Ravenscar showed (A): Evley loaded 9 logs for the market at T16842, and the next decision sent her on her family's food
    /// fetch with the logs in her arms — home, then back to the store, and the market's logs took 31 days. A builder carrying what the
    /// site they serve still wants takes it there before any errand of the house. Red with the branch out of <c>Decide</c>.
    /// </summary>
    [Fact]
    public void ABuilderCarryingASitesGoodsTakesThemThereBeforeAFamilyErrand()
    {
        (SimLoop loop, Workplace site, Villager builder, _) = OneSiteTwoBuilders();
        SimWorld world = loop.World;
        Household home = world.HouseKeptBy(builder);
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            home.Stockpile.TakeAll(goods);
        }

        foreach (Villager other in world.Villagers.Where(v => v.Alive && v.Id != builder.Id && home.MemberIds.Contains(v.Id)))
        {
            other.LifeStage = LifeStage.Child; // nobody spare in the house to go instead (D385)
        }

        builder.State = VillagerState.Idle;
        Assert.NotNull(BehaviorSystem.PlanFetchForTest(world, builder)); // ⚠️ the premise: empty-handed, the family's fetch is theirs

        builder.Carried.Receive(Goods.Logs, 9);
        builder.ServingSiteId = site.Id;
        BehaviorSystem.DecideForTest(world, builder);

        _output.WriteLine($"{builder.Name}: {builder.State} to ({builder.ErrandX}, {builder.ErrandY}); the site is at {site.Tile}");
        Assert.Equal(VillagerState.Building, builder.State);
        Assert.Equal(site.Tile, new GridPos(builder.ErrandX, builder.ErrandY));
    }

    /// <summary>⭐ And only what the site wants: an armful it has no use for is no reason to skip the family's errand.</summary>
    [Fact]
    public void AnArmfulTheSiteDoesNotWantIsNoReasonToSkipTheFamily()
    {
        (SimLoop loop, Workplace site, Villager builder, _) = OneSiteTwoBuilders();
        SimWorld world = loop.World;
        Household home = world.HouseKeptBy(builder);
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            home.Stockpile.TakeAll(goods);
        }

        foreach (Villager other in world.Villagers.Where(v => v.Alive && v.Id != builder.Id && home.MemberIds.Contains(v.Id)))
        {
            other.LifeStage = LifeStage.Child;
        }

        builder.State = VillagerState.Idle;
        builder.Carried.Receive(Goods.Firewood, 9);
        builder.ServingSiteId = site.Id;
        BehaviorSystem.DecideForTest(world, builder);
        Assert.NotEqual(VillagerState.Building, builder.State);
    }

    // ---------------------------------------------------------------
    //  B — a second builder fetches what the site still owes
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The other Ravenscar showed (B): both builders fetched cottage #173's 22 logs, and the second 22 were walked back over 11 days.
    /// With one builder carrying every log the granary still wants and 25 of its 30 stone, the second, at a store holding logs and stone,
    /// loads the 5 stone owed. Red with <c>LoadMaterials</c> asking <c>NextMaterialWanted</c> again, and with its armful sized by the need.
    /// </summary>
    [Fact]
    public void ASecondBuilderFetchesWhatTheSiteStillOwesNotADuplicate()
    {
        (SimLoop loop, Workplace site, Villager a, Villager b) = OneSiteTwoBuilders();
        SimWorld world = loop.World;
        a.ServingSiteId = site.Id;
        a.Carried.Receive(Goods.Logs, 40);
        a.Carried.Receive(Goods.Stone, 25);
        Assert.Equal(Goods.Stone, world.NextMaterialOwed(site));
        Assert.Equal((0, 5), (world.StillOwed(site, Goods.Logs), world.StillOwed(site, Goods.Stone)));

        StoreBuilding store = world.StoreBuildings.First(s => s.Store[Goods.Logs] > 0 && s.Store[Goods.Stone] > 0);
        b.ServingSiteId = site.Id;
        b.Position = Point.CentreOf(store.Tile);
        BehaviorSystem.LoadMaterialsForTest(world, b);

        _output.WriteLine($"{b.Name} carries {b.Carried[Goods.Logs]} logs and {b.Carried[Goods.Stone]} stone");
        Assert.Equal(0, b.Carried[Goods.Logs]);
        Assert.Equal(5, b.Carried[Goods.Stone]); // the 5 the site owes past the 25 on their way — never an armful more
    }

    /// <summary>
    /// ⭐ And with everything owed already on its way, a builder does not fetch for the site at all — it is the work the arms coming are
    /// for. Red with <c>WorkTheSite</c> fetching <c>NextMaterialWanted</c>.
    /// </summary>
    [Fact]
    public void NothingIsFetchedForASiteWhoseEveryGoodIsOnItsWay()
    {
        (SimLoop loop, Workplace site, Villager a, Villager b) = OneSiteTwoBuilders();
        SimWorld world = loop.World;
        a.ServingSiteId = site.Id;
        a.Carried.Receive(Goods.Logs, 40);
        a.Carried.Receive(Goods.Stone, 30);
        Assert.Null(world.NextMaterialOwed(site));

        b.ServingSiteId = site.Id;
        b.State = VillagerState.Idle;
        BehaviorSystem.WorkTheSiteForTest(world, b);
        _output.WriteLine($"{b.Name}: {b.State} — {b.WorkNote}");
        Assert.NotEqual(VillagerState.FetchingMaterials, b.State);
    }

    // ---------------------------------------------------------------
    //  C — the ground says why its goods lie there
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Ravenscar's ground said "still to be carried in" over 741 roots while its one granary set to take them was full — the market's
    /// room was counted, and nobody may carry a heap to a market (D199). The reason reads storage only, as the carrying does, and says
    /// which: full, or set not to take it. Red with the market counted.
    /// </summary>
    [Fact]
    public void TheGroundSaysWhyItLiesThereAndNeverCountsAMarket()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        StoreBuilding taker = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, world.Map.FoundingSite);
        StoreBuilding refuser = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, world.Map.FoundingSite);
        StoreBuilding market = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Market, world.Map.FoundingSite);
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s != taker && s != market))
        {
            store.AllowedGoods = 1L << (int)Goods.Logs; // set not to take fish
        }

        taker.Store.Receive(Goods.Fish, taker.RoomFor(Goods.Fish));
        Assert.True(market.HasRoomFor(Goods.Fish)); // ⚠️ the premise: the market would have it
        Assert.False(world.SomewhereToPut(Goods.Fish));

        string full = world.WhyItLiesOnTheGround(Goods.Fish);
        _output.WriteLine(full);
        Assert.DoesNotContain("carried in", full, StringComparison.Ordinal);
        Assert.Contains("no room: the one store set to take it is full", full, StringComparison.Ordinal);
        Assert.Contains("could take it but", full, StringComparison.Ordinal);

        refuser.AllowedGoods = 0;
        Assert.Equal("still to be carried in", world.WhyItLiesOnTheGround(Goods.Fish));

        refuser.AllowedGoods = 1L << (int)Goods.Logs;
        taker.AllowedGoods = 1L << (int)Goods.Logs;
        string refused = world.WhyItLiesOnTheGround(Goods.Fish);
        _output.WriteLine(refused);
        Assert.StartsWith("no store is set to take it", refused, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  D — the mason's yard at 1,000 stone laid in buildings
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The stone laid in a building is counted the day it stands, and the yard is learned where the count crosses
    /// <c>masons_yard_unlock_stone</c> — that day, not the next spring. Red with the count out of <c>Complete</c>.
    /// </summary>
    [Fact]
    public void StoneLaidInBuildingsTeachesTheMasonsYard()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        Assert.Equal(1_000, world.Config.MasonsYardUnlockStone);
        int before = world.StoneEverLaid;
        WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, world.Map.FoundingSite);
        Assert.Equal(before + 30, world.StoneEverLaid); // a granary's 30 stone

        world.StoneEverLaid = world.Config.MasonsYardUnlockStone - 31;
        WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, world.Map.FoundingSite);
        Assert.Equal(999, world.StoneEverLaid);
        Assert.False(world.MasonsYardLearned);
        Assert.Contains("built with 999 of the 1,000 stone", world.WhyNotYet(BuildingKind.MasonsYard), StringComparison.Ordinal);

        WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, world.Map.FoundingSite);
        Assert.True(world.MasonsYardLearned);
        Assert.Null(world.WhyNotYet(BuildingKind.MasonsYard));
        Assert.Contains(world.Moments, m => m.Title == "Stone dressed true");
    }

    /// <summary>
    /// ⭐ An older save carries no count, so it is back-filled from the buildings standing — each one's stone, cut stone, slate, bricks
    /// and roof tiles by its row (what stood in for them was stone). A save with the count keeps it exactly. Red with the back-fill out.
    /// </summary>
    [Fact]
    public void AnOlderSaveIsBackFilledFromTheBuildingsStanding()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        int founding = world.StoneInTheBuildingsStanding();
        WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, world.Map.FoundingSite);
        Assert.Equal(founding + 30, world.StoneInTheBuildingsStanding());

        world.StoneEverLaid = 777;
        Assert.Equal(777, Reloaded(world, dropTheCount: false).StoneEverLaid);
        Assert.Equal(founding + 30, Reloaded(world, dropTheCount: true).StoneEverLaid);
    }

    private static SimWorld Reloaded(SimWorld world, bool dropTheCount)
    {
        var loop = new SimLoop(world, Array.Empty<ISimSystem>());
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(loop, "test", "2026-12-16 12:00", "test");
        System.Text.Json.Nodes.JsonObject parsed = System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject();
        if (dropTheCount)
        {
            Assert.True(RemoveKey(parsed, "stone_ever_laid"), "The save holds no stone_ever_laid to drop.");
        }

        return Kith.Sim.Persistence.SaveGame.Load(parsed, world.Config).World;
    }

    /// <summary>Takes a key out wherever in the document it is — the save's own nesting is not this test's business.</summary>
    private static bool RemoveKey(System.Text.Json.Nodes.JsonNode? node, string key)
    {
        if (node is System.Text.Json.Nodes.JsonObject obj)
        {
            if (obj.Remove(key))
            {
                return true;
            }

            foreach (KeyValuePair<string, System.Text.Json.Nodes.JsonNode?> child in obj.ToList())
            {
                if (RemoveKey(child.Value, key))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>A buildable tile near the village with nothing standing on it.</summary>
    private static GridPos ClearGroundNear(SimWorld world, BuildingKind kind)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 1; radius < 12; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (!world.FootprintOf(kind, at).CoveredTiles().Any(world.HasSomethingToHarvest) && world.CanBuildAt(kind, at).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("No clear ground near the founding site.");
    }
}

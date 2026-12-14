using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The laborers' day (`specs/laborers-day.md`, D1216; Joe: <i>"a, b, c and S1"</i>): <b>nobody sets out for something already
/// spoken for</b> — a painted tile somebody is walking to or felling (§3), the loads on their way counted toward the limit (§3.2), a
/// coat somebody is walking to (§4) — and the barn's card says when one herdsman is not getting the winter's hay in (§5).
/// </summary>
public sealed class LaborersDayTests
{
    private readonly ITestOutputHelper _output;

    public LaborersDayTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village with { ExtraStoneSeams = 0, ExtraIronSeams = 0 };

    private static SimWorld World() => SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;

    /// <summary>Every painted tile unpainted — the posed tiles are the only ones.</summary>
    private static void NothingPainted(SimWorld world)
    {
        foreach (int index in world.Zones.PaintedHarvest.ToList())
        {
            world.Zones.SetHarvest(world.Zones.PositionOf(index), false);
        }
    }

    /// <summary>Two trees on bare ground, painted, the founding's side of a bare square.</summary>
    private static (GridPos Near, GridPos Far) TwoPaintedTrees(SimWorld world)
    {
        NothingPainted(world);
        GridPos bare = OrganicHousingTests.ABareSquareAtLeast(world, world.Map.FoundingSite, 6, 3);
        var near = new GridPos(bare.X, bare.Y);
        var far = new GridPos(bare.X + 2, bare.Y);
        foreach (GridPos tile in new[] { near, far })
        {
            world.SetTerrain(tile, Terrain.Forest);
            world.Zones.SetHarvest(tile, true);
        }

        return (near, far);
    }

    /// <summary>Somebody walking to — or felling — this tile: the state and the errand, which is all a claim is (§2).</summary>
    private static void Clearing(Villager who, GridPos tile)
    {
        who.State = VillagerState.Clearing;
        who.ErrandX = tile.X;
        who.ErrandY = tile.Y;
    }

    private static (Villager First, Villager Second) TwoAdults(SimWorld world)
    {
        List<Villager> adults = world.Villagers.Where(v => v.Alive && v.CanWork).Take(2).ToList();
        Assert.Equal(2, adults.Count);
        return (adults[0], adults[1]);
    }

    // ---------------------------------------------------------------
    //  §3.1 — one hand a painted tile
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A tile somebody is walking to is passed over: the second laborer takes the other tree, and with nothing else painted takes
    /// none. ⭐ And the asker's own errand is still theirs.
    /// </summary>
    [Fact]
    public void ATileSomebodyIsWalkingToIsNobodyElsesErrand()
    {
        SimWorld world = World();
        (GridPos near, GridPos far) = TwoPaintedTrees(world);
        (Villager first, Villager second) = TwoAdults(world);

        GridPos? alone = world.NearestHarvest(second.Tile, out _, second);
        Assert.NotNull(alone);
        GridPos taken = alone.Value;
        GridPos other = taken == near ? far : near;

        Clearing(first, taken);
        Assert.Equal(other, world.NearestHarvest(second.Tile, out _, second));
        Assert.Equal(taken, world.NearestHarvest(first.Tile, out _, first));

        world.Zones.SetHarvest(other, false);
        Assert.Null(world.NearestHarvest(second.Tile, out _, second));
        Assert.Equal(taken, world.NearestHarvest(first.Tile, out _, first));
    }

    /// <summary>
    /// ⭐ A building's pull is one hand's at a time (§3.1): a site's ground comes before nearer painted trees (D157) — but while
    /// one hand clears it, the next goes to the tree at their feet, not to the site's second tile; the asker's own errand stays
    /// theirs, and once they are done the site pulls the next hand again.
    /// </summary>
    [Fact]
    public void AFootprintIsOneHandsErrandAtATime()
    {
        SimWorld world = World();
        NothingPainted(world);
        GridPos front = OrganicHousingTests.ABareSquareAtLeast(world, world.Map.FoundingSite, 6, 3);
        List<GridPos> tiles = world.HomeFootprintAt(front, Angle.Zero).CoveredTiles();
        foreach (GridPos tile in tiles)
        {
            world.SetTerrain(tile, Terrain.Forest);
        }

        var family = new Household { Stockpile = world.NewStockpile(), Id = 900 + world.Households.Count, Surname = "Ashford" };
        world.Households.Add(family);
        world.MarkHome(family.Id, new HomeSite(front, Angle.Zero, "posed"));
        Assert.Equal(2, tiles.Count);
        Assert.All(tiles, t => Assert.True(world.Zones.IsHarvest(t)));

        (Villager first, Villager second) = TwoAdults(world);
        GridPos atTheirFeet = second.Tile;
        Assert.DoesNotContain(atTheirFeet, tiles);
        world.SetTerrain(atTheirFeet, Terrain.Forest);
        world.Zones.SetHarvest(atTheirFeet, true);
        GridPos? head = world.NearestHarvest(second.Tile, out _, second);
        Assert.Equal(tiles[0], head);

        Clearing(first, tiles[0]);
        Assert.Equal(atTheirFeet, world.NearestHarvest(second.Tile, out _, second));
        Assert.Equal(tiles[0], world.NearestHarvest(first.Tile, out _, first));
        world.Zones.SetHarvest(atTheirFeet, false);

        first.State = VillagerState.Idle;
        world.SetTerrain(tiles[0], Terrain.Grass);
        Assert.Equal(tiles[1], world.NearestHarvest(second.Tile, out _, second));
    }

    // ---------------------------------------------------------------
    //  §3.2–§3.3 — the loads on their way count toward the limit
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Logs an armful under the limit, and one laborer out felling: nobody else sets out — their armful's room is held under the
    /// limit until they are back — and the note says so. Nobody out: the tree is the next errand.
    /// </summary>
    [Fact]
    public void AHandOutFellingHoldsAnArmfulUnderTheLimitAndTheNoteSaysSo()
    {
        SimWorld world = World();
        (GridPos near, _) = TwoPaintedTrees(world);
        (Villager first, Villager second) = TwoAdults(world);
        int armful = world.Config.CarryCapacity;
        int held = world.HeldAgainstItsLimit(Goods.Logs);
        world.StockLimits.Set(Goods.Logs, held + armful);

        Assert.NotNull(world.NearestHarvest(second.Tile, out Goods? free, second));
        Assert.Null(free);

        Clearing(first, near);
        Assert.Null(world.NearestHarvest(second.Tile, out Goods? heldBack, second));
        Assert.Equal(Goods.Logs, heldBack);

        string note = world.NothingLeftToClear(Goods.Logs, second);
        _output.WriteLine(note);
        Assert.Contains(", with a laborer out felling, so the ground", note, StringComparison.Ordinal);
        Assert.DoesNotContain("out felling", world.NothingLeftToClear(Goods.Logs, first), StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  §4 — one walker a coat
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ One coat in the only store and somebody already walking to it: a second coatless adult does not set out. A second coat on
    /// the shelf, and they do. The walker themself is never counted against their own errand.
    /// </summary>
    [Fact]
    public void NobodyWalksForACoatSomebodyIsAlreadyWalkingTo()
    {
        SimWorld world = World();
        StoreBuilding warehouse = world.AnyStoreOf(StoreKind.Warehouse);
        warehouse.Store.Add(Goods.Clothing, 1);
        Assert.Equal(1, world.StoreBuildings.Sum(s => s.Store[Goods.Clothing]));
        (Villager first, Villager second) = TwoAdults(world);

        Assert.Same(warehouse, BehaviorSystem.StoreWithACoatToSpare(world, second));

        first.State = VillagerState.FetchingACoat;
        first.ErrandX = warehouse.Tile.X;
        first.ErrandY = warehouse.Tile.Y;
        Assert.Null(BehaviorSystem.StoreWithACoatToSpare(world, second));
        Assert.Same(warehouse, BehaviorSystem.StoreWithACoatToSpare(world, first));

        warehouse.Store.Add(Goods.Clothing, 1);
        Assert.Same(warehouse, BehaviorSystem.StoreWithACoatToSpare(world, second));
    }

    // ---------------------------------------------------------------
    //  §5 — the barn says when one herdsman is not enough
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ In fall, a herd short of its winter's hay with pasture still to cut, one herdsman seated and a place empty: the card names the
    /// place and where to raise it. Every place taken, the winter's hay in, or a spring: it does not.
    /// </summary>
    [Fact]
    public void TheBarnSaysWhenOneHerdsmanIsNotGettingTheWintersHayIn()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 60);
        Assert.True(world.SetHerdKind(barn, 1).Allowed);
        barn.HerdHead = 30;
        Assert.True(barn.Places >= 2, $"the barn has {barn.Places} places");
        foreach (Villager seated in barn.WorkerIds.Select(id => world.FindVillager(id)!).ToList())
        {
            barn.WorkerIds.Remove(seated.Id);
        }

        List<Villager> hands = world.Villagers.Where(v => v.Alive && v.CanTakeAJob).Take(barn.Places).ToList();
        barn.WorkerIds.Add(hands[0].Id);
        world.Tick = (ulong)world.Config.TicksPerSeason * (ulong)Season.Fall;
        Assert.Equal(Season.Fall, world.Clock.Season);

        string said = $"; one herdsman isn't getting the winter's hay in for 30 head — {barn.Name} has a place for another: raise Herdsmen in Professions.";
        string card = world.SayTheHerd(barn);
        _output.WriteLine(card);
        Assert.EndsWith(said, card, StringComparison.Ordinal);

        for (int i = 1; i < barn.Places; i++)
        {
            barn.WorkerIds.Add(hands[i].Id);
        }

        Assert.DoesNotContain("getting the winter's hay in", world.SayTheHerd(barn), StringComparison.Ordinal);
        barn.WorkerIds.RemoveRange(1, barn.WorkerIds.Count - 1);
        Assert.EndsWith(said, world.SayTheHerd(barn), StringComparison.Ordinal);

        world.BarnStoreOf(barn)!.Store.Add(Goods.Hay, 30 * world.Config.DaysPerSeason);
        Assert.DoesNotContain("getting the winter's hay in", world.SayTheHerd(barn), StringComparison.Ordinal);
        world.BarnStoreOf(barn)!.Store.TakeAll(Goods.Hay);

        world.Tick = (ulong)world.Config.TicksPerSeason * (ulong)Season.Spring + (ulong)world.Config.TicksPerDay;
        Assert.DoesNotContain("getting the winter's hay in", world.SayTheHerd(barn), StringComparison.Ordinal);
    }
}

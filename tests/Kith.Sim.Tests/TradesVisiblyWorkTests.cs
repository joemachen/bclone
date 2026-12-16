using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// Trades visibly work — a forager in the ring, a hunter in the woods (D384,
/// `specs/trades-visibly-work.md`). The woodcutter's stint is guarded in <c>FirewoodTests</c>.
/// </summary>
/// <remarks>
/// Joe, 2026-09-15: *"im not sure that hunters spend any time at the hunting lodge or in the
/// forest actually 'hunting', same with foragers."* The look is where a person stands and for how
/// many ticks (D373); these guards watch the tile under a villager while they work.
/// </remarks>
public sealed class TradesVisiblyWorkTests
{
    private readonly ITestOutputHelper _output;

    public TradesVisiblyWorkTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    /// <summary>
    /// ⛔ A forager gathers in the ring, not on the hut — <b>every gathering tick stands on a
    /// wooded tile within <c>gather_walk_tiles</c> of the hut, and some of them are not the hut</b>.
    /// </summary>
    /// <remarks>
    /// Before D384 a forager stood on the hut's own point for every gather
    /// (`forests-and-gathering.md §3.3` said so). Red with the walk off: every gathering tick is
    /// on the hut tile.
    /// </remarks>
    [Fact]
    public void AForagerGathersInTheRingNotOnTheHut()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;

        int gathering = 0;
        int onTheHut = 0;
        int offTheHut = 0;
        var wrong = new List<string>();
        var seen = new HashSet<GridPos>();

        for (int tick = 0; tick < Config.TicksPerYear * 3; tick++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (villager.State != VillagerState.Gathering
                    || world.FindWorkplace(villager.WorkplaceId) is not { Kind: JobKind.Forager } hut)
                {
                    continue;
                }

                gathering++;
                GridPos at = villager.Tile;
                if (at == hut.Tile)
                {
                    onTheHut++;
                    continue;
                }

                offTheHut++;
                seen.Add(at);
                if (world.Map.TerrainAt(at) != Terrain.Forest
                    || at.ManhattanDistanceTo(hut.Tile) > Config.GatherWalkTiles)
                {
                    wrong.Add($"{villager.Name} gathering at {at}, {world.Map.TerrainAt(at)}, {at.ManhattanDistanceTo(hut.Tile)} from the hut");
                }
            }
        }

        _output.WriteLine(
            $"{gathering} gathering ticks over three years: {offTheHut} in the ring on {seen.Count} tiles, "
            + $"{onTheHut} on the hut; {wrong.Count} off the rule");

        Assert.True(gathering > 0, "Nobody ever gathered, so this guard watched nothing (D7).");
        Assert.True(offTheHut > onTheHut, $"foragers gathered on the hut {onTheHut} ticks and in the ring {offTheHut}");
        Assert.True(seen.Count > 1, "every gather was on one tile — the ring is not being walked");
        Assert.True(wrong.Count == 0, string.Join("; ", wrong.Take(5)));
    }

    /// <summary>
    /// ⛔ A hunter hunts at a forest tile in the woods and brings the meat back to the lodge —
    /// <b>every hunting tick stands on a forest tile within <c>hunt_walk_tiles</c> of the lodge,
    /// never on the lodge, and the lodge's store rises only when the hunter is standing on it</b>.
    /// </summary>
    /// <remarks>
    /// Before D384 a hunter hunted on the lodge tile and re-armed in place until the store was
    /// full. Posed with a lodge raised in the fixture's woods. Red with the walk off: every hunting
    /// tick is on the lodge.
    /// </remarks>
    [Fact]
    public void AHunterHuntsAtAForestTileAndBringsTheMeatToTheLodge()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        world.SetStaffing(lodge, 1);

        // ⚠️ THE DEMAND IS POSED, AND SINCE D398 IT HAS TO BE. A hunt answers the VILLAGE's want,
        // never a household's short larder (Joe's call (a) on D397's audit) — and this fixture is
        // fed, so the hunter hunted once and the guard's *"the woods are being walked"* claim had
        // one tile to look at. The player asks for more food than the granaries can hold, and the
        // meat is carried away from the storehouses as fast as it arrives (the lodge's own buffer
        // is left alone, because the rises counted below are the carry-back into it): a village
        // that wants food for two years, which is the premise this guard has always needed and
        // used to get by accident.
        Assert.True(world.SetStockLimit(Goods.Produce, 1_000_000).Allowed);

        int hunting = 0;
        int onTheLodge = 0;
        var seen = new HashSet<GridPos>();
        var wrong = new List<string>();
        // ⭐ 7E (D1246): a hunt brings its kind — venison, boar, wildfowl — so "the meat" is the meat row's every good.
        IReadOnlyList<Goods> meatRow = world.GoodsCatalog.HeldWith(Goods.Meat);
        int meatBefore = meatRow.Sum(g => lodge.Store[g]);
        int risesSeenFromTheLodge = 0;
        int risesSeenElsewhere = 0;

        for (int tick = 0; tick < Config.TicksPerYear * 2; tick++)
        {
            loop.StepOnce();

            // The storehouses' meat goes, so the village never stops wanting food; the produce
            // stays, so the households go on eating and this stays a guard about hunting.
            for (int i = 0; i < world.StoreBuildings.Count; i++)
            {
                foreach (Goods goods in meatRow)
                {
                    world.StoreBuildings[i].Store.TakeAll(goods);
                }
            }

            int meatNow = meatRow.Sum(g => lodge.Store[g]);
            if (meatNow > meatBefore)
            {
                bool somebodyOnIt = false;
                foreach (Villager villager in world.Villagers)
                {
                    if (villager.WorkplaceId == lodge.Id && lodge.Footprint.CoveredTiles().Contains(villager.Tile))
                    {
                        somebodyOnIt = true;
                    }
                }

                if (somebodyOnIt) { risesSeenFromTheLodge++; } else { risesSeenElsewhere++; }
            }

            meatBefore = meatNow;

            foreach (Villager villager in world.Villagers)
            {
                if (villager.State != VillagerState.Hunting || villager.WorkplaceId != lodge.Id)
                {
                    continue;
                }

                hunting++;
                GridPos at = villager.Tile;
                if (lodge.Footprint.CoveredTiles().Contains(at))
                {
                    onTheLodge++;
                    continue;
                }

                seen.Add(at);
                // ⭐ 7E (D1246): ground some kind is hunted on — the wood's two, the riverbank, the fields once trapping is known —
                // where until 7E it was a forest tile.
                if (world.GameOn(world.WildGroundAt(at)) is null || at.ManhattanDistanceTo(lodge.Tile) > Config.HuntWalkTiles)
                {
                    wrong.Add($"{villager.Name} hunting at {at}, {world.Map.TerrainAt(at)}, {at.ManhattanDistanceTo(lodge.Tile)} from the lodge");
                }
            }
        }

        _output.WriteLine(
            $"{hunting} hunting ticks over two years on {seen.Count} forest tiles, {onTheLodge} on the lodge; "
            + $"the lodge's meat rose {risesSeenFromTheLodge} times with a hunter on it and {risesSeenElsewhere} times with nobody there; "
            + $"{wrong.Count} off the rule");

        Assert.True(hunting > 0, "Nobody ever hunted, so this guard watched nothing (D7).");
        Assert.True(onTheLodge == 0, $"the hunter hunted on the lodge for {onTheLodge} ticks");
        Assert.True(seen.Count > 1, "every hunt was on one tile — the woods are not being walked");
        Assert.True(wrong.Count == 0, string.Join("; ", wrong.Take(5)));
        Assert.True(risesSeenFromTheLodge > 0, "the lodge's store never rose with a hunter standing on it");
        Assert.True(risesSeenElsewhere == 0, $"the lodge's store rose {risesSeenElsewhere} times with nobody on it");
    }

    /// <summary>
    /// ⛔ Every load a forager gathers goes to a store, never home (D385, Joe: <i>"go with (b)"</i>).
    /// </summary>
    /// <remarks>
    /// Until D385 a forager brought the day's food home while their larder was below target —
    /// the inequality D32 said the game must not be made of (*whose larder it is*), and food the
    /// village cannot see. Posed with the founders' larders emptied so home would have wanted
    /// every load; red with the old rule: the first load walks home.
    /// </remarks>
    [Fact]
    public void AForagerTakesEveryLoadToAStore()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        foreach (Household household in world.Households)
        {
            household.Stockpile.TakeAll(Goods.Produce);
        }

        int gathers = 0;
        int wentHome = 0;
        int wentToAStore = 0;
        var was = new Dictionary<int, VillagerState>();
        for (int tick = 0; tick < Config.TicksPerYear && gathers < 12; tick++)
        {
            foreach (Household household in world.Households)
            {
                household.Stockpile.TakeAll(Goods.Produce);
            }

            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                VillagerState before = was.GetValueOrDefault(villager.Id, VillagerState.Idle);
                if (before == VillagerState.Gathering && villager.State != VillagerState.Gathering
                    && villager.Carried[Goods.Produce] > 0)
                {
                    gathers++;
                    if (villager.State == VillagerState.TravelingHome) { wentHome++; }
                    if (villager.State == VillagerState.HaulingToStore) { wentToAStore++; }
                }

                was[villager.Id] = villager.State;
            }
        }

        _output.WriteLine($"{gathers} gathers with empty larders at home: {wentToAStore} set off for a store, {wentHome} for home");
        Assert.True(gathers > 0, "Nobody ever gathered, so this guard watched nothing (D7).");
        Assert.True(wentHome == 0, $"{wentHome} loads walked home");
        Assert.Equal(gathers, wentToAStore);
    }
}

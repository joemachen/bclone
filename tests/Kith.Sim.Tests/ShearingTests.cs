using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W10 step 3 (`specs/warm-clothing.md §5.3`–§5.4, §7): <b>a fleece a head a summer, and mutton is meat</b>. A herdsman at a
/// sheep barn shears the flock first thing in summer, a head a tick, each fleece into the barn's buffer for the laborers; the
/// cursor (<c>Workplace.ShornThisYear</c>) goes back to none at the year's turn; a summer with nobody seated shears nothing,
/// and is said, and no beast dies of it. Cattle give no fleece.
/// </summary>
public sealed class ShearingTests
{
    private const int Sheep = 1;

    private static (SimLoop Loop, Workplace Barn, InMemoryLogSink Log) AFlock(int head, bool herdsman)
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
        SimWorld world = loop.World;
        if (!herdsman)
        {
            Assert.True(world.SetJobLimit(JobKind.Herdsman, 0).Allowed);
        }

        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 60);
        Assert.True(world.SetHerdKind(barn, Sheep).Allowed);
        barn.HerdHead = head;
        return (loop, barn, log);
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

    /// <summary>
    /// ⭐ The herdsman carries the fleeces to a store himself (D1044): Joe's Ashbourne held 98 in its barn and none in any store
    /// for six years — only a spare marketer cleared a barn, and a market village has none spare. Red-checked (D1044): with the
    /// herdsman's carry taken out, nobody else carries them here within the year either.
    /// </summary>
    [Fact]
    public void TheHerdsmanCarriesTheFleecesToAStore()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(head: 10, herdsman: true);
        SimWorld world = loop.World;
        int armful = world.Config.CarryCapacity;
        barn.Store.Add(Goods.Wool, armful + 5);
        int before = world.InStores(Goods.Wool);

        for (int t = 0; t < world.Config.TicksPerYear && world.InStores(Goods.Wool) == before; t++)
        {
            loop.StepOnce();
        }

        Assert.True(world.InStores(Goods.Wool) > before, $"the barn still holds {barn.Store[Goods.Wool]} fleeces and no store has more");
        Assert.True(barn.Store[Goods.Wool] < armful + 5);
    }

    /// <summary>
    /// ⭐ The scatter is the view's, moved into the sim unchanged (D1059): pinned to the numbers the view's own scramble gave for these
    /// barns and heads, so no sheep moved on screen when the sim took it over.
    /// </summary>
    [Theory]
    [InlineData(7, 0, 1180860928u)]
    [InlineData(7, 4, 1834451121u)]
    [InlineData(12, 15, 315208343u)]
    [InlineData(103, 31, 861684168u)]
    public void TheHerdsScatterIsTheViewsUnchanged(int barnId, int head, uint scatter) =>
        Assert.Equal(scatter, SimWorld.HerdScatter(barnId, head));

    /// <summary>
    /// ⭐ THE HERDSMAN SHEARS EACH SHEEP WHERE IT GRAZES (D1059, Joe: *"i havent seen any workers in the sheep field … the sheep in the
    /// field magically become shorn"*; `warm-clothing.md §12.4` call 13): every shearing is done standing on the home tile of the head
    /// the count names next — the one the view draws shorn next — and the flock is shorn across the pasture, not at the barn.
    /// </summary>
    [Fact]
    public void TheHerdsmanShearsEachSheepWhereItGrazes()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(10, herdsman: true);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 10;
        StepToTheStartOf(loop, Season.Summer);

        var tiles = new HashSet<GridPos>();
        var last = new Dictionary<int, GridPos>();
        int shearings = 0, steps = 0;
        int both = 0;
        for (int t = 0; t < world.Config.TicksPerSeason && world.ShearIsOwed(barn); t++)
        {
            loop.StepOnce();

            // Two hands take two sheep, never one (HeadToShear): bound for one spot only where two sheep are shorn from it.
            var bound = barn.WorkerIds.Select(id => world.FindVillager(id)!).Where(v => v.State == VillagerState.Shearing)
                .Select(v => new GridPos(v.ErrandX, v.ErrandY)).ToList();
            both += bound.Count > 1 ? 1 : 0;
            foreach (GridPos spot in bound.GroupBy(g => g).Where(g => g.Count() > 1).Select(g => g.Key))
            {
                Assert.True(spot == barn.Tile || Enumerable.Range(0, barn.HerdHead).Count(head => world.WhereToShear(barn, head) == spot) > 1,
                    $"two hands bound for one sheep at {spot} on tick {t}");
            }

            foreach (Villager v in world.Villagers)
            {
                if (v.Alive && v.State == VillagerState.Shearing && v.ActionTicksRemaining > 0 && barn.WorkerIds.Contains(v.Id))
                {
                    // At a sheep — on its tile or a step from it, where it grazes; where its tile cannot be worked (built over, out of
                    // reach), at the barn, as before.
                    bool atASheep = false;
                    for (int head = 0; head < barn.HerdHead; head++)
                    {
                        if (world.WhereToShear(barn, head) == v.Tile && world.HerdHomeTile(barn, head) is GridPos grazes)
                        {
                            atASheep = true;
                            Assert.True(Math.Max(Math.Abs(grazes.X - v.Tile.X), Math.Abs(grazes.Y - v.Tile.Y)) <= 1,
                                $"shearing head {head} at {v.Tile}, more than a step from {grazes}");
                        }
                    }

                    Assert.True(atASheep || v.Tile == barn.Tile, $"shearing at {v.Tile}, at no sheep's tile");
                    if (atASheep)
                    {
                        tiles.Add(v.Tile);
                        shearings++;
                        if (last.TryGetValue(v.Id, out GridPos was))
                        {
                            steps += Math.Max(Math.Abs(was.X - v.Tile.X), Math.Abs(was.Y - v.Tile.Y));
                        }

                        last[v.Id] = v.Tile;
                    }
                }
            }
        }

        Assert.False(world.ShearIsOwed(barn), $"{barn.ShornThisYear} of {barn.HerdHead} shorn by the summer's end");
        Assert.True(shearings >= 6, $"only {shearings} shearing ticks were seen out at a sheep");
        Assert.True(tiles.Count >= 4, $"the flock was shorn on only {tiles.Count} tiles");
        Assert.True(steps <= 3 * barn.ShornThisYear, $"{steps} steps for {barn.ShornThisYear} sheep");
        Assert.True(both > 0, "the two hands never sheared together");
    }

    /// <summary>
    /// ⭐ THE SHEARING GOES ACROSS THE PASTURE IN STRIPS (D1059): over a full flock, the herdsman's way from each sheep to the next in
    /// the shearing's order is about a step — standing on a strip's middle row, the sheep beside him need none. In the flock's own
    /// numbering the next was anywhere on the pasture: on his Ashbourne (32 head, two hands) 23 were shorn by the summer's end.
    /// </summary>
    [Fact]
    public void TheShearingGoesAcrossThePastureInStrips()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(0, herdsman: false);
        SimWorld world = loop.World;
        barn.HerdHead = world.PastureFor(barn);
        var spots = Enumerable.Range(0, barn.HerdHead).OrderBy(head => world.ShearKey(barn, head))
            .Select(head => world.WhereToShear(barn, head)).OfType<GridPos>().ToList();
        int steps = 0;
        for (int i = 1; i < spots.Count; i++)
        {
            steps += Math.Max(Math.Abs(spots[i].X - spots[i - 1].X), Math.Abs(spots[i].Y - spots[i - 1].Y));
        }

        Assert.True(spots.Count >= barn.HerdHead / 2, $"only {spots.Count} of {barn.HerdHead} head can be shorn where they graze");
        Assert.True(steps <= spots.Count, $"{steps} steps for {spots.Count} sheep — the shearing wanders the pasture");
    }

    /// <summary>
    /// ⭐ NO SHEEP THE VIEW HAS DRAWN SHORN IS DRAWN FLEECED AGAIN THAT SUMMER (D1059) — lambs born and the shearing's order notwithstanding:
    /// the frontier only moves on, and a lamb born behind it is drawn shorn and never sheared. And the count is the fleeces: every
    /// head behind the frontier but those lambs gave one.
    /// </summary>
    [Fact]
    public void NoShornSheepIsDrawnFleecedAgain()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(10, herdsman: true);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 10;
        StepToTheStartOf(loop, Season.Summer);
        int everBefore = world.WoolEverHeld;
        int born = 0, headWas = barn.HerdHead;
        var shorn = new HashSet<int>();
        for (int t = 0; t < world.Config.TicksPerSeason - 1; t++)
        {
            loop.StepOnce();
            born += Math.Max(0, barn.HerdHead - headWas);
            headWas = barn.HerdHead;
            foreach (int head in shorn)
            {
                Assert.True(head >= barn.HerdHead || world.IsShorn(barn, head), $"head {head} was drawn shorn and is fleeced again on tick {t}");
            }

            for (int head = 0; head < barn.HerdHead; head++)
            {
                if (world.IsShorn(barn, head))
                {
                    shorn.Add(head);
                }
            }
        }

        Assert.True(born > 0, "no lamb was born to try it");
        Assert.False(world.ShearIsOwed(barn));
        Assert.All(Enumerable.Range(0, barn.HerdHead), head => Assert.True(world.IsShorn(barn, head), $"head {head} drawn fleeced at the end"));
        Assert.Equal(barn.ShornThisYear, world.WoolEverHeld - everBefore);
        Assert.True(barn.ShornThisYear >= 10, $"{barn.ShornThisYear} shorn of 10 and {born} born");
    }

    /// <summary>The rows: a sheep gives a fleece a summer and one off its cull; cattle give none; the shear is a tick a head.</summary>
    [Fact]
    public void ASheepGivesAFleeceAndCattleNone()
    {
        SimWorld world = AFlock(0, herdsman: false).Loop.World;
        SimConfig config = world.Config;
        Assert.Equal((0, 0), (config.Animals[0].FleecePerHead, config.Animals[0].FleeceOnCull));
        Assert.Equal((1, 1), (config.Animals[Sheep].FleecePerHead, config.Animals[Sheep].FleeceOnCull));
        Assert.Equal(1, config.ShearTicks);
        Assert.Equal("wool", world.GoodsCatalog.NameOf(Goods.Wool));
    }

    /// <summary>
    /// ⭐ Owed only in summer, only for a kind with a fleece, only while fewer are shorn than stand; a head shorn puts a fleece in
    /// the buffer and counts toward the wool ever held.
    /// </summary>
    [Fact]
    public void TheShearingIsOwedInSummerAHeadAtATime()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(3, herdsman: false);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Spring);
        Assert.False(world.ShearIsOwed(barn));
        StepToTheStartOf(loop, Season.Summer);
        barn.HerdHead = 3;
        Assert.True(world.ShearIsOwed(barn));
        for (int i = 0; i < 3; i++)
        {
            Assert.True(world.ShearAHead(barn));
        }

        Assert.False(world.ShearIsOwed(barn));
        Assert.False(world.ShearAHead(barn));
        Assert.Equal(3, barn.Store[Goods.Wool]);
        Assert.Equal(3, world.WoolEverHeld);

        Assert.True(world.SetHerdKind(barn, null).Allowed is false); // holds head: a cattle barn is another barn
        barn.ShornThisYear = 0;
        barn.HerdKind = 0;
        Assert.False(world.ShearIsOwed(barn));                    // cattle give no fleece
    }

    /// <summary>
    /// ⭐ A herdsman shears the whole flock in the summer's first half, before the hay — every fleece reaches a store or the
    /// ground, none conjured: the wool ever held equals the head. (By day 10 at the barn; by day 12 out where each sheep grazes,
    /// D1059 — the walks between them, measured, and the bound is the summer's half.)
    /// </summary>
    [Fact]
    public void AHerdsmanShearsTheFlockEarlyInSummer()
    {
        (SimLoop loop, Workplace barn, InMemoryLogSink log) = AFlock(12, herdsman: true);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 12;
        StepToTheStartOf(loop, Season.Summer);
        int head = barn.HerdHead;
        int everBefore = world.WoolEverHeld;                        // the pose may begin in a summer already shorn
        for (int day = 0; day < world.Config.DaysPerSeason && world.ShearIsOwed(barn); day++)
        {
            for (int t = 0; t < world.Config.TicksPerDay; t++)
            {
                loop.StepOnce();
            }
        }

        Assert.False(world.ShearIsOwed(barn));
        Assert.True(barn.ShornThisYear >= head - 1, $"{barn.ShornThisYear} of {head} shorn"); // a lamb behind the frontier is not
        Assert.Equal(barn.ShornThisYear, world.WoolEverHeld - everBefore);
        Assert.Contains(log.Entries, e => e.Message.Contains("are shorn", StringComparison.Ordinal));
        Assert.True(world.Clock.DayOfSeason <= world.Config.DaysPerSeason / 2, $"the flock was shorn by day {world.Clock.DayOfSeason} of summer");
    }

    /// <summary>
    /// ⭐ A summer with nobody seated shears nothing (call 4): at autumn the log says so, the card says so, no fleece and no death
    /// — and at the year's turn the cursor is back to none.
    /// </summary>
    [Fact]
    public void ASummerWithNobodySeatedShearsNothingAndSaysSo()
    {
        (SimLoop loop, Workplace barn, InMemoryLogSink log) = AFlock(10, herdsman: false);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Summer);
        barn.HerdHead = 10;
        Assert.Contains("nobody is shearing the flock", world.SayTheHerd(barn), StringComparison.Ordinal);
        StepToTheStartOf(loop, Season.Fall);
        loop.StepOnce();
        Assert.Equal(0, barn.ShornThisYear);
        Assert.Equal(0, world.WoolEverHeld);
        Assert.True(barn.HerdHead >= 10);
        Assert.Contains(log.Entries, e => e.Message.StartsWith("Nobody sheared the sheep at", StringComparison.Ordinal));
        Assert.Contains("nobody sheared the flock this summer", world.SayTheHerd(barn), StringComparison.Ordinal);

        barn.ShornThisYear = 4;
        barn.ShearFrontier = world.ShearKey(barn, 2) + 1;
        StepToTheStartOf(loop, Season.Spring);
        loop.StepOnce();
        Assert.Equal((0, 0L), (barn.ShornThisYear, barn.ShearFrontier));
    }

    /// <summary>A flock owed its shearing wants a pair of hands; while food comes first, it wants none for it (only the cull).</summary>
    [Fact]
    public void AFlockOwedItsShearingWantsAHerdsman()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(4, herdsman: false);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Summer);
        barn.HerdHead = 4;
        world.BarnStoreOf(barn)!.Store.Receive(Goods.Hay, world.WinterHayWanted(barn)); // the hay in: only the shearing asks
        Assert.False(world.HayIsShort(barn));
        Assert.Equal(1, LabourQuota.HerdsmenWanted(world, foodComesFirst: false));
        Assert.Equal(0, LabourQuota.HerdsmenWanted(world, foodComesFirst: true));
    }

    /// <summary>Mutton is meat and a fleece (call 4, 7E's rule): a culled sheep's 300 meat, no hide, one fleece.</summary>
    [Fact]
    public void ACulledSheepGivesAFleece()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(0, herdsman: false);
        SimWorld world = loop.World;
        barn.HerdHead = world.PastureFor(barn) + 1;
        Assert.True(world.CullABeast(barn));
        Assert.Equal((300, 0, 1), (barn.Store[Goods.Meat], barn.Store[Goods.Leather], barn.Store[Goods.Wool]));
        Assert.Equal(1, world.WoolEverHeld);
    }

    /// <summary>The cursor and the wool ever held are facts: hashed sparsely, saved; a save from before reads none of either.</summary>
    [Fact]
    public void TheShearingIsHashedAndSaved()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(5, herdsman: false);
        SimWorld world = loop.World;
        ulong before = StateHash.Compute(world);
        barn.ShornThisYear = 2;
        ulong shorn = StateHash.Compute(world);
        Assert.NotEqual(before, shorn);
        world.HeldWool(2);
        ulong held = StateHash.Compute(world);
        Assert.NotEqual(shorn, held);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(2, loaded.World.Workplaces.Single(w => w.Id == barn.Id).ShornThisYear);
        Assert.Equal(2, loaded.World.WoolEverHeld);
        Assert.Equal(held, StateHash.Compute(loaded.World));

        // How far across the pasture the shearing has got (D1059): a fact too, sparse; a save from before reads none.
        barn.ShearFrontier = world.ShearKey(barn, 3) + 1;
        ulong across = StateHash.Compute(world);
        Assert.NotEqual(held, across);
        document = SaveGame.Capture(loop, "test", "now", "test");
        loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(barn.ShearFrontier, loaded.World.Workplaces.Single(w => w.Id == barn.Id).ShearFrontier);
        Assert.Equal(across, StateHash.Compute(loaded.World));

        barn.ShearFrontier = 0;
        barn.ShornThisYear = 0;
        world.WoolEverHeld = 0;
        Assert.Equal(before, StateHash.Compute(world));
    }
}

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
    /// ⭐ THE HERDSMAN SHEARS THE FLOCK AT THE FOLD (D1064, `warm-clothing.md §13`, Joe: *"Yes, the fold"*; his calls F1 A, F2 A): every
    /// tick of shearing, by either hand, is done standing at <see cref="SimWorld.ShearingFold"/> — one place for every head, so he never
    /// walks between sheep and the view never has two answers to where the sheep is. From D1059 to D1064 he walked to a strip's middle
    /// row by each sheep's own tile, and the view drew the sheep up to two tiles from him (A409's dash, A410's magnet).
    /// </summary>
    [Fact]
    public void TheHerdsmanShearsTheFlockAtTheFold()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(10, herdsman: true);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 10;
        StepToTheStartOf(loop, Season.Summer);
        GridPos fold = Assert.IsType<GridPos>(world.ShearingFold(barn));

        int shearings = 0;
        var hands = new HashSet<int>();
        for (int t = 0; t < world.Config.TicksPerSeason && world.ShearIsOwed(barn); t++)
        {
            loop.StepOnce();
            var bound = barn.WorkerIds.Select(id => world.FindVillager(id)!).Where(v => v.State == VillagerState.Shearing).ToList();
            foreach (Villager v in bound)
            {
                Assert.Equal(fold, new GridPos(v.ErrandX, v.ErrandY));
                if (v.ActionTicksRemaining > 0)
                {
                    Assert.True(v.Tile == fold, $"shearing at {v.Tile} on tick {t}, not at the fold {fold}");
                    shearings++;
                    hands.Add(v.Id);
                }
            }
        }

        Assert.False(world.ShearIsOwed(barn), $"{barn.ShornThisYear} of {barn.HerdHead} shorn by the summer's end");
        Assert.True(shearings >= barn.ShornThisYear,
            $"only {shearings} shearing ticks for {barn.ShornThisYear} sheep, by {hands.Count} hands of {barn.WorkerIds.Count}");
    }

    /// <summary>
    /// ⭐ The fold is the barn's own pasture tile nearest the barn (D1064, §13.2) — the hay's winter spot, the one answer the view draws
    /// the hurdles at; and it is not a stale answer: take that tile out of the pasture and the fold is the next nearest.
    /// </summary>
    [Fact]
    public void TheFoldIsThePastureTileNearestTheBarn()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(10, herdsman: false);
        SimWorld world = loop.World;
        GridPos fold = Assert.IsType<GridPos>(world.ShearingFold(barn));
        Assert.Equal(world.WhereTheHayGoesOut(barn), fold);
        int Nearest() => world.Zones.WorkGroundOf(barn.Id).Select(i => world.Zones.PositionOf(i)).Where(at => !world.StandsOn(at))
            .Min(at => barn.Tile.ManhattanDistanceTo(at));
        Assert.Equal(Nearest(), barn.Tile.ManhattanDistanceTo(fold));

        Assert.True(world.EraseWorkGround(barn, fold));
        GridPos moved = Assert.IsType<GridPos>(world.ShearingFold(barn));
        Assert.NotEqual(fold, moved);
        Assert.Equal(world.WhereTheHayGoesOut(barn), moved);
        Assert.Equal(Nearest(), barn.Tile.ManhattanDistanceTo(moved));
    }

    /// <summary>
    /// ⛔ The fold is worked out once per change, not per ask (CLAUDE.md): the view asks it every frame of a summer. A hundred asks
    /// work it out once; the paint, the buildings, the walls or the ground moving works it out again — once.
    /// </summary>
    [Fact]
    public void TheFoldIsWorkedOutOncePerChangeNotPerAsk()
    {
        (SimLoop loop, Workplace barn, _) = AFlock(10, herdsman: false);
        SimWorld world = loop.World;
        int before = world.FoldsWorkedOut;
        for (int i = 0; i < 100; i++)
        {
            world.ShearingFold(barn);
        }

        Assert.Equal(before + 1, world.FoldsWorkedOut);
        world.StandingChanged();
        world.ShearingFold(barn);
        world.ShearingFold(barn);
        Assert.Equal(before + 2, world.FoldsWorkedOut);
        Assert.True(world.EraseWorkGround(barn, world.Zones.PositionOf(world.Zones.WorkGroundOf(barn.Id)[^1])));
        world.ShearingFold(barn);
        world.ShearingFold(barn);
        Assert.Equal(before + 3, world.FoldsWorkedOut);

        // The ground and the walls, far from the pasture: the answer is the same, but it is worked out again — once.
        GridPos away = Enumerable.Range(1, 40).Select(d => new GridPos(barn.Tile.X + d, barn.Tile.Y + 25))
            .First(at => world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Grass && world.Zones.WorkGroundOwner(at) == 0);
        Assert.True(world.SetTerrain(away, Terrain.Forest));
        world.ShearingFold(barn);
        world.ShearingFold(barn);
        Assert.Equal(before + 4, world.FoldsWorkedOut);
        world.Zones.Wall(away, new GridPos(away.X + 1, away.Y), up: true);
        world.ShearingFold(barn);
        world.ShearingFold(barn);
        Assert.Equal(before + 5, world.FoldsWorkedOut);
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
    /// D1059 — the walks between them, measured, and the bound is the summer's half. At the fold since D1064: no walk between heads,
    /// and on his saves the shearing ends 3–11 days sooner than in strips — the bound stays the half, as a floor, not a measure.)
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

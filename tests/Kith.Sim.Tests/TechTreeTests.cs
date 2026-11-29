using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// The tech-tree map — what the village may yet learn, and what it takes (`tech-tree-map.md`, D440).
/// </summary>
public sealed class TechTreeTests
{
    private readonly ITestOutputHelper _output;

    public TechTreeTests(ITestOutputHelper output) => _output = output;

    private static SimWorld AVillage() =>
        SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;

    private static TechNodeRow Node(SimWorld world, string id) =>
        world.Config.TechNodeRows.Single(n => n.Id == id);

    /// <summary>
    /// ⭐ The map and the gate cannot disagree: the quarry's node is known exactly when `Mark` would
    /// take a quarry, and its progress is the gate's own number (§3.3, §5).
    /// </summary>
    [Fact]
    public void TheQuarrysNodeReadsTheQuarrysGate()
    {
        SimWorld world = AVillage();
        TechNodeRow quarry = Node(world, "quarry");

        foreach (int dug in new[] { 0, 1, world.Config.QuarryUnlockStone - 1, world.Config.QuarryUnlockStone, 400 })
        {
            world.StoneEverDug = dug;
            (TechState state, int progress, int of) = TechTree.StateOf(world, quarry);
            _output.WriteLine($"{dug} dug: {state} {progress}/{of}");

            Assert.Equal(world.IsUnlocked(BuildingKind.Quarry), state == TechState.Known);
            Assert.Equal(dug, progress);
            Assert.Equal(world.Config.QuarryUnlockStone, of);
        }
    }

    /// <summary>⭐ Fog, sight, known — the three states (§3.2).</summary>
    [Fact]
    public void FogLiftsANodeAtATime()
    {
        SimWorld world = AVillage();
        TechNodeRow quarry = Node(world, "quarry");
        TechNodeRow mason = Node(world, "mason");

        Assert.Equal(TechState.Fogged, TechTree.StateOf(world, quarry).State);
        Assert.Equal(TechState.Fogged, TechTree.StateOf(world, mason).State);

        world.StoneEverDug = 12;
        Assert.Equal(TechState.InSight, TechTree.StateOf(world, quarry).State);
        Assert.Equal(TechState.Fogged, TechTree.StateOf(world, mason).State);

        world.StoneEverDug = world.Config.QuarryUnlockStone;
        Assert.Equal(TechState.Known, TechTree.StateOf(world, quarry).State);
        Assert.Equal(TechState.InSight, TechTree.StateOf(world, mason).State);

        // The horizon is seen, never reached, however much stone is dug. (The stone cottage hung from it and stayed in the
        // fog until D721 moved it to the family tree — Joe, D717: *"i dont want it to be stone related"*; its own fog is
        // `HouseTierTests.TheMapAndTheGateReadTheFamilyTree`'s.)
        world.StoneEverDug = world.Config.QuarryUnlockStone * 100;
        Assert.Equal(TechState.InSight, TechTree.StateOf(world, mason).State);
    }

    /// <summary>
    /// ⭐ The first building learned by doing introduces the map, once — and the library and the
    /// town hall never do (Joe, D440).
    /// </summary>
    [Fact]
    public void TheFirstThingLearnedByDoingIntroducesTheTree()
    {
        SimWorld world = AVillage();
        world.Moments.Clear();
        Assert.False(world.ShownTheTechTree);

        world.StoneEverDug = world.Config.QuarryUnlockStone - 1;
        GridPos rock = Enumerable.Range(0, world.Map.Tiles.Count)
            .Select(world.Zones.PositionOf).First(p => world.Map.TerrainAt(p) == Terrain.Rock);
        world.Harvest(rock);

        Moment learned = Assert.Single(world.Moments);
        _output.WriteLine(learned.Body);
        Assert.True(world.ShownTheTechTree);
        Assert.Contains("Lore shows", learned.Body, StringComparison.Ordinal);

        Assert.True(TechTree.IntroducesTheMap(TechCondition.StoneDug));
        Assert.True(TechTree.IntroducesTheMap(TechCondition.IronDug));
        Assert.False(TechTree.IntroducesTheMap(TechCondition.KeptGranaryYears));
        Assert.False(TechTree.IntroducesTheMap(TechCondition.FoundersGone));
    }

    /// <summary>
    /// ⭐ A forged good is not offered before anything can forge it — iron tools wait for the smithy;
    /// the founders' own stone tools and every good dug, felled or grown are known from the first day
    /// (`professions.md §3.0`, D502, Joe: <i>"iron tools are unlocked later"</i>).
    /// </summary>
    [Fact]
    public void ForgedGoodsAreUnknownUntilTheSmithy()
    {
        SimWorld world = AVillage();
        Assert.NotEmpty(world.GoodsCatalog[Goods.IronTools].ForgedFrom);
        Assert.NotEmpty(world.GoodsCatalog[Goods.Tools].ForgedFrom);
        Assert.True(world.Config.CartTools > 0, "The pose needs the founders to carry tools.");
        Assert.False(world.IsUnlocked(BuildingKind.Smithy));

        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            var goods = (Goods)g;
            bool forged = world.GoodsCatalog[goods].ForgedFrom.Count > 0;

            // ⭐ And the mill's and the oven's goods wait on their buildings (D522).
            bool milled = goods is Goods.Flour or Goods.Bread;

            // ⭐ And hay waits on the barn, which waits on the town hall (D590).
            bool barned = goods == Goods.Hay;

            // ⭐ And clothing waits on the tailor's shop, learned at fifty leather handled (D661).
            bool sewn = goods == Goods.Clothing;

            // ⭐ And a handcart waits on the workshop, learned by felling wood (D678).
            bool made = goods == Goods.Handcart;

            // ⭐ And barley waits on a forager's find (W7, D824–D825).
            bool found = goods == Goods.Barley;

            // ⭐ And ale waits on the brewery, learned with barley (W3, D834).
            bool brewed = goods == Goods.Ale;

            // ⭐ And herbs and the remedy wait on the herbalist's hut, learned at the first illness (W6 piece 2, D957).
            bool kept = goods is Goods.Herbs or Goods.Remedy;
            _output.WriteLine($"day one: {world.GoodsCatalog.NameOf(goods)} {(world.KnowsOf(goods) ? "known" : "unknown")}");
            Assert.Equal((!forged || goods == Goods.Tools) && !milled && !barned && !sewn && !made && !found && !brewed && !kept, world.KnowsOf(goods));
        }

        world.IronEverDug = world.Config.SmithyUnlockIron;
        Assert.True(world.IsUnlocked(BuildingKind.Smithy));
        Assert.True(world.KnowsOf(Goods.IronTools));
        Assert.False(world.KnowsOf(Goods.Flour), "Flour was known before the mill.");

        Assert.False(world.KnowsOf(Goods.Bread), "Bread was known before the bakery.");

        // The mill and the bakery are learned together (Joe, D523), so flour and bread are known together.
        world.WheatEverReaped = world.Config.MillUnlockWheat;
        Assert.False(world.KnowsOf(Goods.Hay), "Hay was known before the barn.");
        Assert.False(world.KnowsOf(Goods.Clothing), "Clothing was known before the tailor's shop.");
        world.LeatherEverHeld = world.Config.TailorUnlockLeather;
        Assert.True(world.KnowsOf(Goods.Clothing));
        Assert.False(world.KnowsOf(Goods.Handcart), "Handcarts were known before the workshop.");
        world.WorkshopLearned = true;
        Assert.True(world.KnowsOf(Goods.Handcart));
        Assert.False(world.KnowsOf(Goods.Barley), "Barley was known before a forager found it.");
        world.BarleyLearned = true;
        Assert.True(world.KnowsOf(Goods.Barley));
        world.TownHall = new TownHall { Position = Point.CentreOf(world.Map.FoundingSite), Name = "the hall", RaisedAtTick = 1 };
        Assert.False(world.KnowsOf(Goods.Remedy), "Remedies were known before anybody fell ill.");
        world.FirstIllnessTick = 0;
        Assert.All(Enumerable.Range(0, world.GoodsCatalog.Count), g => Assert.True(world.KnowsOf((Goods)g)));
    }

    /// <summary>Having been shown the tree is in the fingerprint, sparsely.</summary>
    [Fact]
    public void BeingShownTheTreeIsInTheFingerprint()
    {
        SimWorld world = AVillage();
        ulong before = StateHash.Compute(world);
        world.ShownTheTechTree = true;
        Assert.NotEqual(before, StateHash.Compute(world));
    }

    /// <summary>A tree that cannot be drawn honestly is refused at load (§4).</summary>
    [Fact]
    public void ABrokenTreeIsRefusedAtLoad()
    {
        TechNodeRow a = new() { Id = "a", Name = "A", Condition = TechCondition.NotYet, Requires = new[] { "b" } };
        TechNodeRow b = new() { Id = "b", Name = "B", Condition = TechCondition.NotYet, Requires = new[] { "a" } };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { a, b }));

        TechNodeRow orphan = new() { Id = "c", Name = "C", Condition = TechCondition.NotYet, Requires = new[] { "nobody" } };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { orphan }));

        TechNodeRow horizonThatBuilds = new() { Id = "d", Name = "D", Unlocks = BuildingKind.Well, Condition = TechCondition.NotYet };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { horizonThatBuilds }));

        TechTree.Validate(TechTree.DefaultNodes());
    }
}

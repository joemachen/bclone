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

            // ⭐ And wool and the wool coat wait on the first sheep (W10, call 8; D1043).
            bool fleeced = SimWorld.WaitsOnTheFirstSheep(goods);

            // ⭐ And the fruit, honey and the three drinks wait on the orchard, a later forager's find (7C, D1236).
            bool planted = goods is Goods.Apples or Goods.Pears or Goods.Cherries or Goods.Honey or Goods.Cider or Goods.Perry or Goods.Mead;

            // ⭐ And rye waits on the first dry year's telling (7D, D1241).
            bool remembered = goods == Goods.Rye;

            // ⭐ And the garden's five wait on the first cottage's spring (7D, D1243).
            bool dug = world.GoodsCatalog[goods].Garden;

            // ⭐ And the wild's kinds wait on the first one had (7E, D1246): the first nuts of an autumn, the first venison home.
            bool wild = world.GoodsCatalog[goods].WildGround != WildGround.None;

            // ⭐ And the farmyard's wait on the first culled or laid (7F, D1249): pork, chicken, eggs.
            bool farmed = world.IsAFarmyardGood(goods);

            // ⭐ And the kitchen's wait on their buildings (7G, D1253): milk and cheese on the creamery, the smoked goods on the smokehouse.
            bool kitchen = goods is Goods.Milk or Goods.Cheese or Goods.SmokedMeat or Goods.SmokedFish;

            // ⭐ And the materials wait on their buildings (7H, D1255): planks on the sawpit, cut stone and slate on the mason's yard, clay,
            // bricks and roof tiles on the clay pit and the kiln.
            bool materials = goods is Goods.Planks or Goods.CutStone or Goods.Clay or Goods.Bricks or Goods.RoofTiles or Goods.Slate;
            _output.WriteLine($"day one: {world.GoodsCatalog.NameOf(goods)} {(world.KnowsOf(goods) ? "known" : "unknown")}");
            Assert.Equal((!forged || goods == Goods.Tools) && !milled && !barned && !sewn && !made && !found && !brewed && !kept && !fleeced && !planted && !remembered && !dug && !wild && !farmed && !kitchen && !materials, world.KnowsOf(goods));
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
        Assert.False(world.KnowsOf(Goods.Wool), "Wool was known before the first sheep.");
        Assert.False(world.KnowsOf(Goods.WoolCoat), "Wool coats were known before the first sheep.");
        world.WoolEverHeld = 1;
        Assert.False(world.KnowsOf(Goods.Apples), "Apples were known before the orchard.");
        Assert.False(world.KnowsOf(Goods.Honey), "Honey was known before the apiary.");
        Assert.False(world.KnowsOf(Goods.Cider), "Cider was known before the orchard.");
        world.OrchardLearned = true; // 7C (D1236): the fruit, honey and the three drinks with it
        Assert.False(world.KnowsOf(Goods.Rye), "Rye was known before a dry year was told.");
        world.RyeLearned = true; // 7D (D1241)
        Assert.False(world.KnowsOf(Goods.Cabbage), "Cabbage was known before a garden was dug.");
        world.GardenLearned = true; // 7D (D1243)
        Assert.False(world.KnowsOf(Goods.Venison), "Venison was known before any came home.");
        foreach (Goods wild in new[] { Goods.Nuts, Goods.Roots, Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Wildfowl, Goods.Pork, Goods.Chicken, Goods.Eggs })
        {
            world.RecordFoodProduced(wild, 1); // 7E (D1246), 7F (D1249): each the first of its kind had
        }

        Assert.False(world.KnowsOf(Goods.Milk), "Milk was known before the creamery.");
        world.CreameryLearned = true; // 7G (D1253): milk and cheese with it
        Assert.False(world.KnowsOf(Goods.SmokedFish), "Smoked fish was known before the smokehouse.");
        world.SmokehouseLearned = true; // 7G (D1253): smoked meat and smoked fish with it

        // 7H (D1255): the materials with their makers — cut stone and slate first, for the kiln is built of cut stone.
        Assert.False(world.KnowsOf(Goods.Planks), "Planks were known before the sawpit.");
        world.SawpitLearned = true;
        world.KilnLearned = true;
        Assert.True(world.KnowsOf(Goods.Clay), "Clay was not known with the clay pit.");
        Assert.False(world.KnowsOf(Goods.Bricks), "Bricks were known before the kiln could be built of cut stone.");
        world.MasonsYardLearned = true;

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
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { a, b }, TechTree.DefaultTrunks()));

        TechNodeRow orphan = new() { Id = "c", Name = "C", Condition = TechCondition.NotYet, Requires = new[] { "nobody" } };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { orphan }, TechTree.DefaultTrunks()));

        TechNodeRow horizonThatBuilds = new() { Id = "d", Name = "D", Unlocks = BuildingKind.Well, Condition = TechCondition.NotYet };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { horizonThatBuilds }, TechTree.DefaultTrunks()));

        TechTree.Validate(TechTree.DefaultNodes(), TechTree.DefaultTrunks());
    }

    /// <summary>
    /// ⭐ Every built-in technique sits in a trunk's lane (`lore-panel.md §3.1`, D978): set on a chain's first node, followed
    /// by the rest — the tavern after barley into Ground (Joe's B), the mason after the quarry into Fire and materials.
    /// </summary>
    [Fact]
    public void EveryTechniqueSitsInATrunk()
    {
        IReadOnlyList<TechNodeRow> nodes = TechTree.DefaultNodes();
        var trunks = TechTree.DefaultTrunks().Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (TechNodeRow node in nodes)
        {
            string? trunk = TechTree.TrunkOf(nodes, node);
            Assert.True(trunk is not null && trunks.Contains(trunk), $"{node.Id} sits in no trunk (\"{trunk}\")");
        }

        string Of(string id) => TechTree.TrunkOf(nodes, nodes.Single(n => n.Id == id))!;
        Assert.Equal(
            new[] { "ground", "ground", "ground", "ground", "ground" },
            new[] { Of("mill"), Of("bakery"), Of("barley"), Of("brewery"), Of("tavern") });
        Assert.Equal("woods", Of("workshop"));
        Assert.Equal(new[] { "fire", "fire", "fire", "fire" }, new[] { Of("quarry"), Of("mason"), Of("smithy"), Of("mine") });
        Assert.Equal(
            new[] { "building", "building", "building", "building" },
            new[] { Of("cottage"), Of("manor"), Of("bridging"), Of("stone-arch") });
        Assert.Equal(new[] { "knowing", "knowing", "knowing" }, new[] { Of("library"), Of("school"), Of("great-library") });
        Assert.Equal("cloth", Of("tailor"));
        Assert.Equal(
            new[] { "gathering", "gathering", "gathering" },
            new[] { Of("town-hall"), Of("market-stall"), Of("cemetery") });
        Assert.Equal(
            new[] { "Ground", "Woods", "Herd", "Fire and materials", "Keeping", "Building and ground works", "Bodies", "Knowing", "Cloth and hide", "Gathering-in", "Gifts" },
            TechTree.DefaultTrunks().Select(t => t.Name));
    }

    /// <summary>A node with no trunk of its own follows its first parent; its own trunk wins (§3.1).</summary>
    [Fact]
    public void ANodeFollowsItsFirstParentsTrunk()
    {
        TechNodeRow root = new() { Id = "root", Name = "Root", Condition = TechCondition.NotYet, Trunk = "woods" };
        TechNodeRow other = new() { Id = "other", Name = "Other", Condition = TechCondition.NotYet, Trunk = "herd" };
        TechNodeRow child = new() { Id = "child", Name = "Child", Condition = TechCondition.NotYet, Requires = new[] { "root", "other" } };
        TechNodeRow grandchild = new() { Id = "grand", Name = "Grand", Condition = TechCondition.NotYet, Requires = new[] { "child" } };
        TechNodeRow own = new() { Id = "own", Name = "Own", Condition = TechCondition.NotYet, Requires = new[] { "root" }, Trunk = "keeping" };
        TechNodeRow[] nodes = { root, other, child, grandchild, own };

        Assert.Equal("woods", TechTree.TrunkOf(nodes, child));
        Assert.Equal("woods", TechTree.TrunkOf(nodes, grandchild));
        Assert.Equal("keeping", TechTree.TrunkOf(nodes, own));
        TechTree.Validate(nodes, TechTree.DefaultTrunks());
    }

    /// <summary>A tree whose lanes cannot be drawn is refused at load, in words (§3.1).</summary>
    [Fact]
    public void ABrokenTrunkIsRefusedAtLoad()
    {
        IReadOnlyList<TechTrunkRow> trunks = TechTree.DefaultTrunks();
        TechNodeRow nowhere = new() { Id = "a", Name = "A", Condition = TechCondition.NotYet, Trunk = "orchards" };
        Assert.Contains("orchards", Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { nowhere }, trunks)).Message);

        TechNodeRow rootless = new() { Id = "b", Name = "B", Condition = TechCondition.NotYet };
        Assert.Contains("\"b\" sits in no trunk", Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { rootless }, trunks)).Message);

        TechNodeRow fine = new() { Id = "c", Name = "C", Condition = TechCondition.NotYet, Trunk = "woods" };
        TechTrunkRow[] twice = { new() { Id = "woods", Name = "Woods" }, new() { Id = "woods", Name = "Trees" } };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { fine }, twice));
        TechTrunkRow[] blank = { new() { Id = "woods", Name = "Woods" }, new() { Id = " ", Name = "Nothing" } };
        Assert.Throws<SimConfigException>(() => TechTree.Validate(new[] { fine }, blank));

        SimConfigException modded = Assert.Throws<SimConfigException>(() => SimConfigLoader.Parse(
            """{ "tech_trunks": [ { "id": "woods", "name": "Woods" } ] }""", "<modded>"));
        Assert.Contains("trunk", modded.Message);
    }

    /// <summary>
    /// ⭐ Learned together is the same condition — the same moment by <c>StateOf</c>'s own rule — derived, never typed
    /// (`lore-panel.md §3.4`): the mill and the bakery; barley, the brewery and the tavern. The horizon is never a moment.
    /// </summary>
    [Fact]
    public void TechniquesWithOneConditionAreLearnedTogether()
    {
        IReadOnlyList<TechNodeRow> nodes = TechTree.DefaultNodes();
        string[] With(string id) => TechTree.LearnedWith(nodes, nodes.Single(n => n.Id == id)).Select(n => n.Id).ToArray();

        Assert.Equal(new[] { "bakery" }, With("mill"));
        Assert.Equal(new[] { "mill" }, With("bakery"));
        Assert.Equal(new[] { "brewery", "tavern" }, With("barley"));
        Assert.Equal(new[] { "barley", "brewery" }, With("tavern"));
        Assert.Empty(With("quarry"));

        TechNodeRow far = new() { Id = "far", Name = "Far", Condition = TechCondition.NotYet, Trunk = "woods" };
        TechNodeRow farther = new() { Id = "farther", Name = "Farther", Condition = TechCondition.NotYet, Trunk = "woods" };
        Assert.Empty(TechTree.LearnedWith(new[] { far, farther }, far));
    }
}

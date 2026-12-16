using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7E, THE WILD SPLIT (`specs/wild-split.md`; decided under Joe's overnight word, his to overrule) — the woods a larder with
/// kinds in it: the deep wood's venison, the edge's boar, the riverbank's wildfowl, the fields' rabbit once the hunters know
/// trapping; and in autumn a forager's nuts and roots beside the berries and greens.
/// </summary>
public sealed class WildSplitTests
{
    private readonly ITestOutputHelper _output;

    public WildSplitTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimLoop Loop() => SimFactory.CreatePhase0(Config, new InMemoryLogSink());

    private static int Trapping(SimWorld world) =>
        Enumerable.Range(0, world.TechniquesCatalog.Count).Single(id => world.TechniquesCatalog[id] is { Traps: true });

    /// <summary>The first tile in reading order, inside the map's border, whose own terrain and all eight neighbours' match.</summary>
    private static GridPos AllRound(SimWorld world, Terrain terrain)
    {
        for (int y = 3; y < world.Map.Height - 3; y++)
        {
            for (int x = 3; x < world.Map.Width - 3; x++)
            {
                bool all = true;
                for (int dy = -1; dy <= 1 && all; dy++)
                {
                    for (int dx = -1; dx <= 1 && all; dx++)
                    {
                        all = world.Map.TerrainAt(new GridPos(x + dx, y + dy)) == terrain;
                    }
                }

                if (all)
                {
                    return new GridPos(x, y);
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"The fixture has no {terrain} tile with {terrain} all round it.");
    }

    // ---------------------------------------------------------------
    //  § The ground of a tile (§5.2)
    // ---------------------------------------------------------------

    /// <summary>⭐ Each of the four grounds, read off the tile and its eight neighbours — and the riverbank first.</summary>
    [Fact]
    public void TheGroundOfATileIsReadOffItsNeighbours()
    {
        SimWorld world = Loop().World;

        GridPos deep = AllRound(world, Terrain.Forest);
        Assert.Equal(WildGround.DeepWood, world.WildGroundAt(deep));

        // One open neighbour makes it the wood's edge.
        Assert.True(world.SetTerrain(new GridPos(deep.X + 1, deep.Y), Terrain.Grass));
        Assert.Equal(WildGround.WoodsEdge, world.WildGroundAt(deep));

        // Water among the eight makes it the riverbank, wooded or not — a diagonal counts.
        Assert.True(world.SetTerrain(new GridPos(deep.X - 1, deep.Y - 1), Terrain.Water));
        Assert.Equal(WildGround.Riverbank, world.WildGroundAt(deep));

        // Open ground with nothing round it is nothing; beside a field it is the fields, and the field itself too.
        GridPos open = AllRound(world, Terrain.Grass);
        Assert.Equal(WildGround.None, world.WildGroundAt(open));
        var field = new GridPos(open.X, open.Y + 1);
        Assert.True(world.SetTerrain(field, Terrain.Field));
        Assert.Equal(WildGround.Fields, world.WildGroundAt(open));
        Assert.Equal(WildGround.Fields, world.WildGroundAt(field));

        // A field beside water is still a field: a bank is never sown.
        Assert.True(world.SetTerrain(new GridPos(field.X + 1, field.Y + 1), Terrain.Water));
        Assert.Equal(WildGround.Fields, world.WildGroundAt(field));

        // …and open ground beside both a field and the water is the bank: the river comes first.
        Assert.Equal(WildGround.Riverbank, world.WildGroundAt(new GridPos(field.X + 1, field.Y)));

        // Water itself is nothing, and the map's own corner and a tile off it are read without a neighbour that is not there.
        Assert.Equal(WildGround.None, world.WildGroundAt(new GridPos(deep.X - 1, deep.Y - 1)));
        _ = world.WildGroundAt(new GridPos(0, 0));
        Assert.Equal(WildGround.None, world.WildGroundAt(new GridPos(-1, -1)));
    }

    // ---------------------------------------------------------------
    //  § The hunt (§5.2)
    // ---------------------------------------------------------------

    /// <summary>⭐ The kind is the ground the hunt ended on; the fields' rabbit only once trapping is known.</summary>
    [Fact]
    public void TheHuntsKindIsTheGroundItEndedOn()
    {
        SimWorld world = Loop().World;
        GridPos deep = AllRound(world, Terrain.Forest);
        var edge = new GridPos(deep.X, deep.Y + 3);
        var bank = new GridPos(deep.X + 3, deep.Y);
        GridPos open = AllRound(world, Terrain.Grass);

        Assert.True(world.SetTerrain(new GridPos(edge.X, edge.Y + 1), Terrain.Grass));
        Assert.True(world.SetTerrain(new GridPos(bank.X + 1, bank.Y), Terrain.Water));
        Assert.True(world.SetTerrain(new GridPos(open.X + 1, open.Y), Terrain.Field));

        Assert.Equal(Goods.Venison, world.GameAt(deep));
        Assert.Equal(Goods.Boar, world.GameAt(edge));
        Assert.Equal(Goods.Wildfowl, world.GameAt(bank));

        // No snares yet: the fields have nothing to hunt, and a hunt that ended there is the edge's boar, today's hunt.
        Assert.False(world.TrapsKnown);
        Assert.Null(world.GameOn(WildGround.Fields));
        Assert.Equal(Goods.Boar, world.GameAt(open));

        world.KnowledgeStates[Trapping(world)] = KnowledgeState.Known;
        Assert.True(world.TrapsKnown);
        Assert.Equal(Goods.Rabbit, world.GameAt(open));
    }

    /// <summary>
    /// ⭐ Venison and boar are today's hunt, thinned by the wood, and bring a hide; the fowl and the rabbit a flat catch and none —
    /// and a hunt for the hides goes only where there are hides (D708).
    /// </summary>
    [Fact]
    public void TheDeerAndBoarAreTodaysHuntAndTheFowlAFlatCatch()
    {
        SimWorld world = Loop().World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        world.KnowledgeStates[Trapping(world)] = KnowledgeState.Known;

        int today = world.HuntYieldAt(lodge);
        _output.WriteLine($"today's hunt at the fixture's lodge: {today}");
        Assert.Equal(today, world.CatchOf(lodge, Goods.Venison));
        Assert.Equal(today, world.CatchOf(lodge, Goods.Boar));
        Assert.Equal(300, world.CatchOf(lodge, Goods.Wildfowl));
        Assert.Equal(300, world.CatchOf(lodge, Goods.Rabbit));

        Assert.True(world.GoodsCatalog[Goods.Venison].Hides);
        Assert.True(world.GoodsCatalog[Goods.Boar].Hides);
        Assert.False(world.GoodsCatalog[Goods.Wildfowl].Hides);
        Assert.False(world.GoodsCatalog[Goods.Rabbit].Hides);

        Assert.Equal(Goods.Venison, world.GameOn(WildGround.DeepWood, forTheHides: true));
        Assert.Equal(Goods.Boar, world.GameOn(WildGround.WoodsEdge, forTheHides: true));
        Assert.Null(world.GameOn(WildGround.Riverbank, forTheHides: true));
        Assert.Null(world.GameOn(WildGround.Fields, forTheHides: true));
    }

    /// <summary>
    /// ⭐⭐ End to end in the fixture's woods: a year's hunting brings venison and boar home with their hides, and no plain meat —
    /// the kinds are what the lodge actually makes, not a label on the old good.
    /// </summary>
    [Fact]
    public void AYearsHuntingInTheWoodsBringsVenisonAndBoarHome()
    {
        SimLoop loop = Loop();
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, kind == JobKind.Hunter ? 2 : kind == JobKind.Forager ? 3 : 0);
        }

        loop.Step(world.Config.TicksPerSeason * 4);

        int venison = world.FoodEverProducedOf(Goods.Venison);
        int boar = world.FoodEverProducedOf(Goods.Boar);
        int fowl = world.FoodEverProducedOf(Goods.Wildfowl);
        int meat = world.FoodEverProducedOf(Goods.Meat);
        _output.WriteLine($"a year at {lodge.Name}: venison {venison}, boar {boar}, wildfowl {fowl}, plain meat {meat}, "
            + $"leather {world.LeatherEverHeld}; {world.SayTheGame(lodge)}");

        Assert.True(venison + boar > 0, "a year at a lodge in the woods brought no game home, so this proves nothing (D7)");
        Assert.Equal(0, meat);
        Assert.True(world.LeatherEverHeld > 0, "the deer and the boar came home without a hide");
    }

    /// <summary>
    /// ⭐⭐ End to end on a riverbank: every wooded tile round the lodge made a bank by a lattice of pools, the hunters come home
    /// with wildfowl — the poultry group's first source (D935) — and not one hide.
    /// </summary>
    [Fact]
    public void AHuntOnTheRiverbankBringsWildfowlAndNoHide()
    {
        SimLoop loop = Loop();
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        int reach = world.Config.HuntWalkTiles + 2;
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                var at = new GridPos(lodge.Tile.X + dx, lodge.Tile.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Forest && (at.X % 2 == 0) && (at.Y % 2 == 0))
                {
                    world.SetTerrain(at, Terrain.Water);
                }
            }
        }

        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, kind == JobKind.Hunter ? 2 : kind == JobKind.Forager ? 3 : 0);
        }

        loop.Step(world.Config.TicksPerSeason * 4);

        int fowl = world.FoodEverProducedOf(Goods.Wildfowl);
        int deer = world.FoodEverProducedOf(Goods.Venison) + world.FoodEverProducedOf(Goods.Boar);
        _output.WriteLine($"a year on the bank: wildfowl {fowl}, venison and boar {deer}, leather {world.LeatherEverHeld}; {world.SayTheGame(lodge)}");

        Assert.True(fowl > 0, "nobody went fowling on a lodge's riverbank");
        Assert.Equal(FoodGroup.Poultry, world.GoodsCatalog[Goods.Wildfowl].FoodGroup);
        Assert.Equal(0, deer);
        Assert.Equal(0, world.LeatherEverHeld);
    }

    /// <summary>⭐ Trapping is the hunter's, worked out by a master of the village's own, as tracking is — the two at once.</summary>
    [Fact]
    public void AMasterHunterWorksOutTrapping()
    {
        SimLoop loop = Loop();
        SimWorld world = loop.World;
        int trapping = Trapping(world);
        Assert.Equal(KnowledgeState.Unknown, world.KnowledgeStates[trapping]);

        int hunter = world.TechniquesCatalog[trapping].Skill;
        Villager master = world.Villagers.First(v => v.Alive);
        SkillProgress progress = master.ProgressIn(hunter);
        progress.Work = int.MaxValue / 2;
        progress.Mastered = true;
        progress.MasteredHere = true;
        loop.Step(1);

        Assert.Equal(KnowledgeState.Known, world.KnowledgeStates[trapping]);
        Assert.True(world.TrapsKnown);

        // ⚠️ Tracking stays the skill's bonus (`FromSkill` is the first by id): trapping adds the rabbit, not a second +15 %.
        Assert.Equal(115, world.YieldWithTechnique(JobKind.Hunter, 100));
    }

    // ---------------------------------------------------------------
    //  § The forage (§5.3)
    // ---------------------------------------------------------------

    /// <summary>⭐ Autumn on the deep wood brings nuts, on its edge roots; the rest of the year and the bank, berries and greens.</summary>
    [Fact]
    public void AForagersAutumnBringsNutsAndRoots()
    {
        SimWorld world = Loop().World;
        GridPos deep = AllRound(world, Terrain.Forest);
        var edge = new GridPos(deep.X, deep.Y + 3);
        var bank = new GridPos(deep.X + 3, deep.Y);
        Assert.True(world.SetTerrain(new GridPos(edge.X, edge.Y + 1), Terrain.Grass));
        Assert.True(world.SetTerrain(new GridPos(bank.X + 1, bank.Y), Terrain.Water));

        Assert.Equal(Goods.Nuts, world.ForageAt(deep, Season.Fall));
        Assert.Equal(Goods.Roots, world.ForageAt(edge, Season.Fall));
        Assert.Equal(Goods.Produce, world.ForageAt(bank, Season.Fall));
        foreach (Season season in new[] { Season.Spring, Season.Summer, Season.Winter })
        {
            Assert.Equal(Goods.Produce, world.ForageAt(deep, season));
            Assert.Equal(Goods.Produce, world.ForageAt(edge, season));
        }
    }

    /// <summary>⭐ Everything gathered from the wild counts the autumn too — barley's and the orchard's finds read the whole row.</summary>
    [Fact]
    public void ForagedEverCountsNutsAndRoots()
    {
        SimWorld world = Loop().World;
        int before = world.ForagedEver;
        world.Foraged(10, null, Goods.Produce);
        world.Foraged(20, null, Goods.Nuts);
        world.Foraged(30, null, Goods.Roots);

        Assert.Equal(before + 60, world.ForagedEver);
        Assert.Equal(20, world.FoodEverProducedOf(Goods.Nuts));
        Assert.Equal(30, world.FoodEverProducedOf(Goods.Roots));
    }

    // ---------------------------------------------------------------
    //  § One limit row (§5.4)
    // ---------------------------------------------------------------

    /// <summary>⭐ The meat row counts the game with the herd's meat, and a counted good asks that row; the forage row its kinds.</summary>
    [Fact]
    public void TheMeatRowCountsTheGameAndTheForageRowItsKinds()
    {
        SimWorld world = Loop().World;
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);

        int meat = world.HeldAgainstItsLimit(Goods.Meat);
        int forage = world.HeldAgainstItsLimit(Goods.Produce);
        Assert.Equal(40, granary.Store.Receive(Goods.Venison, 40));
        Assert.Equal(30, granary.Store.Receive(Goods.Wildfowl, 30));
        Assert.Equal(20, granary.Store.Receive(Goods.Nuts, 20));

        Assert.Equal(meat + 70, world.HeldAgainstItsLimit(Goods.Meat));
        Assert.Equal(forage + 20, world.HeldAgainstItsLimit(Goods.Produce));
        Assert.Equal(world.HeldAgainstItsLimit(Goods.Meat), world.HeldAgainstItsLimit(Goods.Rabbit));
        Assert.Equal(Goods.Meat, world.GoodsCatalog.LimitRowOf(Goods.Wildfowl));
        Assert.Equal(Goods.Produce, world.GoodsCatalog.LimitRowOf(Goods.Roots));

        Assert.True(world.MayTake(Goods.Venison));
        world.SetStockLimit(Goods.Meat, world.HeldAgainstItsLimit(Goods.Meat));
        Assert.False(world.MayTake(Goods.Meat));
        Assert.False(world.MayTake(Goods.Venison));
        Assert.False(world.MayTake(Goods.Wildfowl));
        Assert.True(world.MayTake(Goods.Nuts));
        _output.WriteLine(world.WhyTheLimitIsMet(Goods.Venison) ?? "(no sentence)");
    }

    // ---------------------------------------------------------------
    //  § What the village knows of (§5.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A wild kind is known once the village has had one — so a market sets no room aside for nuts before the first autumn, nor
    /// for a rabbit before anyone traps (D1246).
    /// </summary>
    [Fact]
    public void AWildKindIsKnownOnceTheVillageHasHadOne()
    {
        SimWorld world = Loop().World;
        static bool everything(BuildingKind _) => true;
        foreach (Goods kind in new[] { Goods.Nuts, Goods.Roots, Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Wildfowl })
        {
            Assert.False(world.KnowsOf(kind, everything), $"{kind} was known before anybody had one");
        }

        world.Foraged(10, null, Goods.Nuts);
        world.RecordFoodProduced(Goods.Wildfowl, 300);
        Assert.True(world.KnowsOf(Goods.Nuts));
        Assert.True(world.KnowsOf(Goods.Wildfowl));
        Assert.False(world.KnowsOf(Goods.Roots));
        Assert.False(world.KnowsOf(Goods.Venison));
    }

    // ---------------------------------------------------------------
    //  § The load refuses (§5.1)
    // ---------------------------------------------------------------

    public static TheoryData<string> Refusals => new()
    {
        "counted as itself",
        "counted as a counted good",
        "wild ground on a material",
        "a catch on a forage kind",
        "a catch of nothing",
        "hides on a forage kind",
        "a starting limit on a counted good",
    };

    /// <summary>⭐ Each new column refuses a row that could never mean anything, and says which.</summary>
    [Theory]
    [MemberData(nameof(Refusals))]
    public void TheLoadRefusesAWildRowThatCannotMeanAnything(string what)
    {
        SimConfig config = Config;
        var rows = config.GoodsCatalog.ToArray();
        int At(Goods goods) => Array.FindIndex(rows, row => row.Id == (int)goods);

        SimConfig broken = what switch
        {
            "counted as itself" => With(rows, At(Goods.Venison), rows[At(Goods.Venison)] with { CountedAs = Goods.Venison }),
            "counted as a counted good" => With(rows, At(Goods.Boar), rows[At(Goods.Boar)] with { CountedAs = Goods.Venison }),
            "wild ground on a material" => With(rows, At(Goods.Logs), rows[At(Goods.Logs)] with { WildGround = WildGround.DeepWood }),
            "a catch on a forage kind" => With(rows, At(Goods.Nuts), rows[At(Goods.Nuts)] with { Catch = 100 }),
            "a catch of nothing" => With(rows, At(Goods.Wildfowl), rows[At(Goods.Wildfowl)] with { Catch = 0 }),
            "hides on a forage kind" => With(rows, At(Goods.Roots), rows[At(Goods.Roots)] with { Hides = true }),
            "a starting limit on a counted good" => config with
            {
                StartingStockLimits = new Dictionary<string, int> { ["venison"] = 100 },
            },
            _ => throw new ArgumentOutOfRangeException(nameof(what)),
        };

        SimConfigException blew = Assert.Throws<SimConfigException>(broken.Validate);
        _output.WriteLine($"{what}: {blew.Message}");

        SimConfig With(GoodRow[] all, int index, GoodRow row)
        {
            var copy = (GoodRow[])all.Clone();
            copy[index] = row;
            return config with { GoodsList = copy };
        }
    }

    /// <summary>
    /// ⭐ With no technique that traps — a modder's catalogue, or the tests' empty list — the rabbit is simply never hunted nor known:
    /// the load does not refuse it (D1246).
    /// </summary>
    [Fact]
    public void WithNothingThatTrapsTheRabbitNeverComes()
    {
        SimConfig config = Config with { Techniques = Config.Techniques.Where(t => !t.Traps).ToArray() };
        config.Validate();
        SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;

        Assert.False(world.TrapsKnown);
        Assert.Null(world.GameOn(WildGround.Fields));
        Assert.False(world.KnowsOf(Goods.Rabbit));
    }

    /// <summary>The shipped config loads: the six rows and trapping as they stand.</summary>
    [Fact]
    public void TheShippedWildRowsLoad()
    {
        Config.Validate();
        SimWorld world = Loop().World;
        Assert.Equal(new[] { Goods.Nuts, Goods.Roots }, world.GoodsCatalog.ForagedKinds);
        Assert.Equal(new[] { Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Wildfowl }, world.GoodsCatalog.Game);
    }
}

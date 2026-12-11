using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Joe's Thornfield (2026-12-10, D1133–D1134): <i>"the builders build the homes before they build the woodcutters hut and
/// villagers die from the cold because there isnt firewood in time ... despite the woodcutters hut being #1 in the build
/// queue."</i> His calls, <i>"1&amp;2, and make starter homes cost 5-10 stone each"</i>, <i>"All cabins 6 stone"</i>, then — shown
/// that a granary marked in spring took the founders' stone and froze them — <i>"Founders' two homes free, every later cabin
/// 6."</i>: the woodcutter's hut costs logs only, a building that stands is worked the same day, and every cabin but the
/// founders' own costs 6 stone (`multi-material-construction.md §3.4`, `labour-allocation.md §4d`).
/// </summary>
public sealed class BuildersAndFirewoodTests
{
    private readonly ITestOutputHelper _output;

    public BuildersAndFirewoodTests(ITestOutputHelper output) => _output = output;

    /// <summary>The prices are Joe's, in the data and in the C# defaults alike (D1134).</summary>
    [Fact]
    public void TheWoodcuttersHutAndTheCabinArePricedAsJoeSaid()
    {
        SimConfig shipped = ShippedConfig.Load();
        var fallback = new SimConfig();
        (string Key, int Shipped, int Default, int Joes)[] prices =
        {
            ("woodcutter_hut_stone", shipped.WoodcutterHutStone, fallback.WoodcutterHutStone, 0),
            ("home_stone", shipped.HomeStone, fallback.HomeStone, 6),
        };

        foreach ((string key, int inData, int inCode, int joes) in prices)
        {
            Assert.True(inData == joes && inCode == joes, $"{key} is {inData} shipped and {inCode} by default; Joe's is {joes}.");
        }

        Assert.Equal(new[] { Goods.Logs }, BuildingRecipe.For(BuildingKind.WoodcutterHut, shipped).Materials.Select(m => m.Goods));
        Assert.Equal(6, BuildingRecipe.For(BuildingKind.Home, shipped).Materials.Single(m => m.Goods == Goods.Stone).Amount);
        Assert.True(shipped.FoundersHomesFree && fallback.FoundersHomesFree, "the founders' homes are meant to be free of stone");
    }

    /// <summary>
    /// ⭐ The founders' two homes pay no stone, and the next couple's cabin pays 6 (Joe: <i>"Founders' two homes free, every
    /// later cabin 6."</i>).
    /// </summary>
    [Fact]
    public void TheFoundersHomesAreFreeAndTheNextCabinIsNot()
    {
        SimLoop loop = Opening(seed: 1, paintASeam: true);
        SimWorld world = loop.World;
        int founders = world.Config.StartingHouseholds;
        var stoneFor = new Dictionary<int, int>();
        while (world.Tick < (ulong)(world.Config.TicksPerYear * 10) && !stoneFor.Keys.Any(id => id > founders))
        {
            loop.StepOnce();
            foreach (Workplace site in world.Workplaces.Where(w => w.IsSite && w.Construction!.Kind == BuildingKind.Home && w.Construction.ForHouseholdId > 0))
            {
                stoneFor.TryAdd(site.Construction!.ForHouseholdId, site.Construction.Recipe.Of(Goods.Stone));
            }
        }

        _output.WriteLine(string.Join("; ", stoneFor.Select(p => $"household {p.Key}: {p.Value} stone")));
        Assert.Equal(founders, stoneFor.Keys.Count(id => id <= founders));
        Assert.All(stoneFor.Where(p => p.Key <= founders), p => Assert.Equal(0, p.Value));
        Assert.Contains(stoneFor, p => p.Key > founders);
        Assert.All(stoneFor.Where(p => p.Key > founders), p => Assert.Equal(world.Config.HomeStone, p.Value));
    }

    /// <summary>
    /// ⭐ A valley that has dug no stone still raises its woodcutter's hut, and splits firewood before its first winter.
    /// </summary>
    /// <remarks>
    /// The founders carry no stone (D215, Joe's), and a hut that asked for 9 waited on rock the player had to know to paint:
    /// measured on the shipped opening with no seam painted, the hut stood in 3 valleys of 17 and 13 lost everyone in Year 1
    /// (`ZzBuildersFirewood`, D1133). Every other hut still costs its stone — this one is the village's only fire.
    /// </remarks>
    [Fact]
    public void TheWoodcuttersHutStandsInAValleyThatHasDugNoStone()
    {
        SimLoop loop = Opening(seed: 1, paintASeam: false);
        SimWorld world = loop.World;
        int winter = world.Config.TicksPerYear - world.Config.TicksPerSeason;
        StepTo(loop, winter);

        Assert.Equal(0, world.StoneEverDug);
        Assert.Contains(world.Workplaces, w => w.Kind == JobKind.Woodcutter && !w.IsSite);
        Assert.True(world.LogsEverSplit > 0, "no firewood was split before the first winter");
    }

    /// <summary>
    /// ⭐ Joe's Thornfield, posed: the woodcutter's hut marked first and the rock painted late (Day 20 of summer) — the hut
    /// stands before either house, and firewood is split before winter.
    /// </summary>
    /// <remarks>
    /// Before D1134 the hut waited on 9 stone while the builders raised the houses (D213 lets them pass a site waiting on
    /// what no store holds), and on this seed it stood on tick 292 against the first house's 145 — his story to the tick:
    /// his hut stood on Day 23 of fall, after both houses.
    /// </remarks>
    [Fact]
    public void AWoodcuttersHutMarkedFirstIsRaisedBeforeTheHouses()
    {
        SimLoop loop = Opening(seed: 1, paintASeam: false);
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        int late = config.TicksPerSeason + 20 * config.TicksPerDay;
        int winter = config.TicksPerYear - config.TicksPerSeason;
        int hutStood = -1, firstHouse = -1;
        while (world.Tick < (ulong)winter)
        {
            if (world.Tick == (ulong)late)
            {
                ColdStartTests.PaintTheNearestSeam(world);
            }

            loop.StepOnce();
            if (hutStood < 0 && world.Workplaces.Any(w => w.Kind == JobKind.Woodcutter && !w.IsSite))
            {
                hutStood = (int)world.Tick;
            }

            if (firstHouse < 0 && world.Households.Any(h => h.HasHome))
            {
                firstHouse = (int)world.Tick;
            }
        }

        _output.WriteLine($"the hut stood at tick {hutStood}, the first house at {firstHouse}, {world.LogsEverSplit} logs split by winter");
        Assert.True(hutStood > 0, "the woodcutter's hut never stood");
        Assert.True(firstHouse < 0 || hutStood < firstHouse, $"a house stood at {firstHouse}, before the hut at {hutStood}");
        Assert.True(world.LogsEverSplit > 0, "no firewood was split before the first winter");
    }

    /// <summary>
    /// ⭐ A building that stands is worked the same day — not at the next slack pass, up to fifteen days off (D1134).
    /// </summary>
    /// <remarks>
    /// Thornfield's builder's hut stood on Day 23 of spring and was first worked on Day 1 of summer; its woodcutter's hut
    /// stood on Day 23 of fall and was first worked on Day 1 of winter. A death's seat (D47) and the player's numbers (D396)
    /// already ran the pass at once.
    /// </remarks>
    [Fact]
    public void ABuildingThatStandsIsWorkedTheSameDay()
    {
        SimLoop loop = Opening(seed: 1, paintASeam: true);
        SimWorld world = loop.World;
        Workplace? hut = null;
        while (hut is null && world.Tick < (ulong)world.Config.TicksPerYear)
        {
            loop.StepOnce();
            hut = world.Workplaces.FirstOrDefault(w => w.Kind == JobKind.Woodcutter && !w.IsSite);
        }

        Assert.NotNull(hut);
        ulong stood = hut!.RaisedAtTick;
        ulong slack = (ulong)world.Config.LabourSlackTicks;
        ulong nextPass = (stood / slack + 1) * slack;
        _output.WriteLine($"the hut stood at tick {stood}; the next slack pass is at {nextPass}");

        // The pose has teeth only if the slack pass is not about to fill it anyway.
        Assert.True(nextPass > stood + 2, $"the hut stood at {stood}, too near the slack pass at {nextPass} to tell them apart");
        Assert.True(LabourQuota.For(world).Woodcutters > 0, "the village wants no woodcutter, so nobody would come");

        loop.StepOnce();
        Assert.True(hut.WorkerIds.Count > 0, $"the hut stood at tick {stood} and nobody works it at tick {world.Tick}");
    }

    /// <summary>
    /// ⭐ A village saved on the tick its hut stood, and loaded, goes on exactly as the one that was never saved — the
    /// same-day pass reads the hut's own saved tick, never a note the load would lose (D1134, D47's shape).
    /// </summary>
    [Fact]
    public void AVillageSavedAsItsHutStoodLoadsToTheSameVillage()
    {
        SimLoop kept = Opening(seed: 1, paintASeam: true);
        SimLoop saved = Opening(seed: 1, paintASeam: true);
        while (!kept.World.Workplaces.Any(w => w.Kind == JobKind.Woodcutter && !w.IsSite)
            && kept.World.Tick < (ulong)kept.World.Config.TicksPerYear)
        {
            kept.StepOnce();
            saved.StepOnce();
        }

        Assert.Contains(saved.World.Workplaces, w => w.Kind == JobKind.Woodcutter && !w.IsSite && w.WorkerIds.Count == 0);
        JsonObject document = SaveGame.Capture(saved, "test", "2026-12-10 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), saved.World.Config, null);
        for (int i = 0; i < 8; i++)
        {
            kept.StepOnce();
            loaded.StepOnce();
        }

        Assert.Contains(kept.World.Workplaces, w => w.Kind == JobKind.Woodcutter && !w.IsSite && w.WorkerIds.Count > 0);
        Assert.Equal(StateHash.Compute(kept.World), StateHash.Compute(loaded.World));
    }

    /// <summary>The shipped opening on the shipped config, with the stock limits a new game starts with.</summary>
    private static SimLoop Opening(ulong seed, bool paintASeam)
    {
        SimConfig shipped = ShippedConfig.Load();
        SimLoop loop = SimFactory.CreatePhase0(shipped with { Seed = seed }, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            if (shipped.StartingStockLimits.TryGetValue(world.GoodsCatalog[id].Name, out int limit))
            {
                world.SetStockLimit((Goods)id, limit);
            }
        }

        ColdStartTests.PlayTheOpening(world, paintASeam);
        return loop;
    }

    private static void StepTo(SimLoop loop, int tick)
    {
        while (loop.World.Tick < (ulong)tick)
        {
            loop.StepOnce();
        }
    }
}

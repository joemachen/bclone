using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A building's history, piece 1 (`specs/building-history.md §2.1–§2.2, §6`, D1172): what a workplace has made, counted where
/// the village counts it, and its roll — everyone who has held a job there, and for how long.
/// </summary>
public sealed class BuildingHistoryTests
{
    private readonly ITestOutputHelper _output;

    public BuildingHistoryTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    // ---------------------------------------------------------------
    //  §2.1 — what it made
    // ---------------------------------------------------------------

    /// <summary>The spec's first test: a bakery's bread is the village's bread, to the loaf. Red with the bakery's count out.</summary>
    [Fact]
    public void ABakerysBreadIsTheVillagesBread()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerSeason);

        _output.WriteLine($"{world.BreadEverBaked} bread baked; the bakery's history: {world.TheHistoryOf(bakery).Made}");
        Assert.True(world.BreadEverBaked > 0, "The premise: a staffed bakery with flour baked nothing.");
        Assert.Equal(world.BreadEverBaked, bakery.MadeEverOf(Goods.Bread));
        Assert.Equal(world.BreadEverBaked, world.Workplaces.Sum(w => w.MadeEverOf(Goods.Bread)));
        Assert.Equal(new[] { Goods.Bread }, bakery.MadeEver.Keys.ToArray());
    }

    /// <summary>Two bakeries, a baker each: the village's bread is the sum of theirs, and each has its own. Red with the count out.</summary>
    [Fact]
    public void TwoBakeriesShareTheVillagesBreadBetweenThem()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace first = FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        Workplace second = FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.Baker);
        world.SetJobLimit(JobKind.Baker, 2);
        world.SetStaffing(first, 1);
        world.SetStaffing(second, 1);
        world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse).Store.Add(Goods.Flour, 800);

        loop.Step(Config.TicksPerSeason);

        _output.WriteLine($"{world.BreadEverBaked} bread: {first.Name} {first.MadeEverOf(Goods.Bread)}, {second.Name} {second.MadeEverOf(Goods.Bread)}");
        Assert.True(first.MadeEverOf(Goods.Bread) > 0 && second.MadeEverOf(Goods.Bread) > 0, "The premise: both bakeries baked.");
        Assert.Equal(world.BreadEverBaked, first.MadeEverOf(Goods.Bread) + second.MadeEverOf(Goods.Bread));
    }

    /// <summary>The smith's tools are the village's tools — the second door the count comes through (`Forged`).</summary>
    [Fact]
    public void ASmithysToolsAreTheVillagesTools()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace smithy = ToolsTests.RaiseASmithy(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        ToolsTests.OnlyASmithWorks(world);
        Assert.True(world.SetForgeGood(smithy, Goods.IronTools).Allowed);
        world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse).Store.Add(Goods.Iron, 40);

        loop.Step(Config.TicksPerSeason * 2);

        _output.WriteLine($"{world.ToolsEverForged} tools forged; {world.TheHistoryOf(smithy).Made}");
        Assert.True(world.ToolsEverForged > 0, "The premise: a staffed smithy forged nothing.");
        Assert.Equal(world.ToolsEverForged, smithy.MadeEverOf(Goods.IronTools));
        Assert.Equal(world.IronToolsEverForged, smithy.MadeEverOf(Goods.IronTools));
    }

    // ---------------------------------------------------------------
    //  §2.2 — who worked it
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Every tick a hand holds a job is one tick on their row — the rows' sum grows each tick by exactly the hands at the
    /// bakery. Red with the roll's tick out.
    /// </summary>
    [Fact]
    public void EachTickAHandHoldsTheJobIsATickOnTheirRow()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        ulong before = TicksOn(bakery);
        int handTicks = 0;
        for (int tick = 0; tick < Config.TicksPerDay * 5; tick++)
        {
            loop.StepOnce();
            handTicks += bakery.WorkerIds.Count;
        }

        Assert.True(handTicks > 0, "The premise: nobody held the bakery.");
        Assert.Equal((ulong)handTicks, TicksOn(bakery) - before);
        foreach (int worker in bakery.WorkerIds)
        {
            Assert.NotNull(bakery.RowOf(worker));
        }
    }

    /// <summary>The spec's: a hand taken off the job keeps her row and her years — they stop growing, and nothing is lost.</summary>
    [Fact]
    public void AHandTakenOffKeepsTheirRowAndTheirYears()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerDay * 3);
        int baker = Assert.Single(bakery.WorkerIds);
        RollRow row = bakery.RowOf(baker)!;
        ulong served = row.TicksWorked;
        ulong first = row.FirstTick;

        world.SetJobLimit(JobKind.Baker, 0);
        loop.Step(Config.TicksPerDay * 3);

        Assert.DoesNotContain(baker, bakery.WorkerIds);
        Assert.Same(row, bakery.RowOf(baker));
        Assert.Equal(served, row.TicksWorked);
        Assert.Equal(first, row.FirstTick);

        // Back at it — whoever the village sends, nobody's row is lost, and a returning hand's row goes on growing.
        int rowsBefore = bakery.Roll.Count;
        world.SetJobLimit(JobKind.Baker, 1);
        loop.Step(Config.TicksPerDay);
        Assert.True(bakery.Roll.Count >= rowsBefore);
        Assert.Same(row, bakery.RowOf(baker));
        int back = Assert.Single(bakery.WorkerIds);
        _output.WriteLine($"{world.FindVillager(baker)!.Name} served {served} ticks; back at it: {world.FindVillager(back)!.Name}");
        if (back == baker)
        {
            Assert.True(row.TicksWorked > served, "A hand back at the bakery added nothing to their row.");
        }
    }

    /// <summary>The spec's: the dead stay on the roll — and add no tick after the one they died in.</summary>
    [Fact]
    public void TheDeadStayOnTheRollAndAddNoTicks()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerDay * 3);
        Villager baker = world.FindVillager(Assert.Single(bakery.WorkerIds))!;
        RollRow row = bakery.RowOf(baker.Id)!;
        ulong served = row.TicksWorked;

        MortalitySystem.Kill(world, baker, CauseOfDeath.Cold, "test");
        loop.Step(Config.TicksPerDay * 2);

        Assert.Same(row, bakery.RowOf(baker.Id));
        Assert.Equal(served, row.TicksWorked);
        Assert.Contains(world.TheHistoryOf(bakery).Roll, line => line.VillagerId == baker.Id && !line.Alive && !line.HereNow);
    }

    /// <summary>
    /// A building site keeps no history: its builders are not the building's, and the building raised is a new workplace. Red
    /// with the site's guard out of <c>KeepTheRolls</c>.
    /// </summary>
    [Fact]
    public void ASiteKeepsNoHistory()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.WheatEverReaped = Math.Max(world.WheatEverReaped, Config.MillUnlockWheat);
        Assert.True(world.Mark(BuildingKind.Bakery, FreeTileNear(world, BuildingKind.Bakery)).Allowed);
        Workplace site = world.Workplaces.Last(w => w.Construction?.Kind == BuildingKind.Bakery);

        // A builder at it, as the allocator seats one — and the roll's tick, as the labour step runs it.
        site.WorkerIds.Add(world.Villagers.First(v => v.Alive).Id);
        world.KeepTheRolls();
        world.MadeAt(site, Goods.Bread, 5);

        Assert.Empty(site.Roll);
        Assert.Empty(site.MadeEver);
    }

    // ---------------------------------------------------------------
    //  The save, the hash, the old save
    // ---------------------------------------------------------------

    /// <summary>The spec's: the roll and the counts survive a save and a load, and the village hashes the same.</summary>
    [Fact]
    public void TheHistoryComesBackFromASave()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        loop.Step(Config.TicksPerSeason);
        Assert.NotEmpty(bakery.MadeEver);
        Assert.NotEmpty(bakery.Roll);

        SimLoop loaded = Reload(loop);
        Workplace again = loaded.World.FindWorkplace(bakery.Id)!;

        Assert.Equal(bakery.MadeEver.ToArray(), again.MadeEver.ToArray());
        Assert.Equal(
            bakery.Roll.Select(r => (r.VillagerId, r.FirstTick, r.TicksWorked)),
            again.Roll.Select(r => (r.VillagerId, r.FirstTick, r.TicksWorked)));
        Assert.Null(again.KeptSince);
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(loaded.World));
    }

    /// <summary>
    /// ⭐ The spec's: a save from before the history opens with it begun at the load — nothing made, a row for each hand at work,
    /// from the load — and the window says the year it began to be kept. Red with the seeding out.
    /// </summary>
    [Fact]
    public void AnOlderSaveKeepsItsHistoryFromTheLoad()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        loop.Step(Config.TicksPerSeason);
        int baker = Assert.Single(bakery.WorkerIds);

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-12 12:00", "test");
        foreach (JsonNode? workplace in document["world"]!["workplaces"]!.AsArray())
        {
            JsonObject json = workplace!.AsObject();
            Assert.True(json.Remove("made_ever") && json.Remove("roll") && json.Remove("kept_since"));
        }

        SimLoop older = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), Config);
        SimWorld world = older.World;
        Workplace again = world.FindWorkplace(bakery.Id)!;

        Assert.Empty(again.MadeEver);
        Assert.Equal(world.Tick, again.KeptSince);
        RollRow row = Assert.Single(again.Roll);
        Assert.Equal((baker, world.Tick, 0UL), (row.VillagerId, row.FirstTick, row.TicksWorked));

        int year = SimClock.FromTick(world.Tick, Config).Year;
        string made = world.TheHistoryOf(again).Made;
        _output.WriteLine(made);
        Assert.Equal($"Nothing made here since Year {year}, when its history began to be kept.", made);

        // And from there it is kept as any other: the bakery's bread from the load is the village's bread from the load.
        int baked = world.BreadEverBaked;
        older.Step(Config.TicksPerSeason);
        Assert.Equal(world.BreadEverBaked - baked, again.MadeEverOf(Goods.Bread));
        Assert.StartsWith($"Made since Year {year}, when its history began to be kept: ", world.TheHistoryOf(again).Made, StringComparison.Ordinal);
    }

    /// <summary>The counts, the roll and the year it was kept from are in the fingerprint, each. Red with each one's mix out.</summary>
    [Fact]
    public void TheHistoryIsInTheFingerprint()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerDay * 3);

        ulong before = StateHash.Compute(world);
        world.MadeAt(bakery, Goods.Bread, 1);
        ulong made = StateHash.Compute(world);
        Assert.NotEqual(before, made);

        bakery.WorkedATick(bakery.WorkerIds[0], world.Tick);
        ulong worked = StateHash.Compute(world);
        Assert.NotEqual(made, worked);

        bakery.KeptSince = world.Tick;
        Assert.NotEqual(worked, StateHash.Compute(world));
    }

    // ---------------------------------------------------------------
    //  §4 — the window's words
    // ---------------------------------------------------------------

    /// <summary>What the window says: the counts in a sentence, and the roll with the longest-serving first.</summary>
    [Fact]
    public void TheWindowSaysWhatItMadeAndWhoWorkedItLongestFirst()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerSeason);
        int baker = Assert.Single(bakery.WorkerIds);

        // A second hand, briefly — a stranger's row, shorter than the baker's.
        int other = world.Villagers.First(v => v.Alive && v.Id != baker).Id;
        bakery.WorkedATick(other, world.Tick);

        BuildingHistory history = world.TheHistoryOf(bakery);
        _output.WriteLine($"{history.Summary} | {history.Made} | {string.Join("; ", history.Roll.Select(r => $"{r.Name} {r.Served} ({r.Since})"))}");
        Assert.Equal($"Made since it was raised: {bakery.MadeEverOf(Goods.Bread):N0} bread.", history.Made);
        Assert.Equal(new[] { baker, other }, history.Roll.Select(r => r.VillagerId).ToArray());
        Assert.Equal(baker, bakery.LongestServing!.VillagerId);
        Assert.True(history.Roll[0].HereNow);
        Assert.Equal("a day", history.Roll[1].Served);
        Assert.Equal($"{bakery.MadeEverOf(Goods.Bread):N0} bread · 2 have worked here", history.Summary);
        Assert.Equal(world.FindVillager(baker)!.FullName, history.Roll[0].Name);
    }

    /// <summary>
    /// ⛔ A burnt workplace is not the building it was (§2.2, D1178): `BurnDown` closes it and `Mend` reopens the same object, so
    /// its history would have outlived the fire — the counts, the roll and when it was kept go with what burned.
    /// </summary>
    [Fact]
    public void ABurntWorkplaceLosesItsHistoryWithIt()
    {
        (SimLoop loop, Workplace bakery) = ABakeryAtWork();
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerSeason);
        Assert.NotEmpty(bakery.Roll);
        Assert.True(bakery.MadeEverOf(Goods.Bread) > 0);
        bakery.KeptSince = 5UL;
        int baker = bakery.Roll[0].VillagerId;
        Assert.NotNull(bakery.RowOf(baker)); // the roll's index built, so its clearing is tested too

        BurnIt(world, bakery);

        Assert.True(bakery.Closed, "the bakery did not burn down — a well was near it");
        Assert.Empty(bakery.MadeEver);
        Assert.Empty(bakery.Roll);
        Assert.Null(bakery.KeptSince);
        Assert.Null(bakery.RowOf(baker));
        Assert.Equal("Nothing made here since it was raised.", world.TheHistoryOf(bakery).Made);
    }

    // ---------------------------------------------------------------
    //  helpers
    // ---------------------------------------------------------------

    /// <summary>A fixture village with one bakery, one baker and flour enough for a season.</summary>
    private static (SimLoop Loop, Workplace Bakery) ABakeryAtWork()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace bakery = FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.Baker);
        world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse).Store.Add(Goods.Flour, 400);
        return (loop, bakery);
    }

    /// <summary>A fire at a workplace with nothing to put it out: what stands on its tile, burnt to the ground.</summary>
    internal static void BurnIt(SimWorld world, Workplace place)
    {
        world.Wells.Clear(); // no well near — a scorch is mended, not burnt (`fire-and-blight.md`)
        world.StandingChanged();
        place.Store.Receive(Goods.Logs, 5);
        world.StartAFire(place.Tile);
    }

    private static ulong TicksOn(Workplace place)
    {
        ulong total = 0;
        foreach (RollRow row in place.Roll)
        {
            total += row.TicksWorked;
        }

        return total;
    }

    private static SimLoop Reload(SimLoop loop)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-12 12:00", "test");
        return SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config);
    }

    internal static GridPos FreeTileNear(SimWorld world, BuildingKind kind)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 3; radius < 30; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var tile = new GridPos(site.X + dx, site.Y + dy);
                    if (world.CanBuildAt(kind, tile).Allowed)
                    {
                        return tile;
                    }
                }
            }
        }

        throw new InvalidOperationException("No free tile for the bakery.");
    }
}

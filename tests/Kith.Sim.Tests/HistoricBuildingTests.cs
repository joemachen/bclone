using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A building's history, piece 2 (`specs/building-history.md §2.3, §3, §8`, D1177): the building a technique was first worked out
/// at — noted with the technique, refused to Remove, carried by a move, taken by a fire, saved, hashed, and said on its card.
/// </summary>
public sealed class HistoricBuildingTests
{
    private readonly ITestOutputHelper _output;

    public HistoricBuildingTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    // ---------------------------------------------------------------
    //  §8.1 — where a technique was first worked out
    // ---------------------------------------------------------------

    /// <summary>A technique first known with its finder holding a job at the bakery names the bakery.</summary>
    [Fact]
    public void ATechniqueWorkedOutByTheBakerNamesTheBakery()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        int technique = WorkOut(world, baker);

        Assert.Equal(bakery.Id, world.FirstKnownOf(technique)?.WorkplaceId);
        Assert.Equal(baker, world.FirstKnownOf(technique)?.FinderId);
        Assert.Equal(new[] { technique }, world.TechniquesFirstWorkedOutAt(bakery));
    }

    /// <summary>A finder with no job names no building — the record keeps who and when, and no place.</summary>
    [Fact]
    public void AJoblessFinderNamesNoBuilding()
    {
        (SimWorld world, Workplace bakery, _) = AnIdleBakery();
        Villager idle = world.Villagers.First(v => v.Alive && v.WorkplaceId == 0);
        int technique = WorkOut(world, idle.Id);

        Assert.Equal(idle.Id, world.FirstKnownOf(technique)?.FinderId);
        Assert.Equal(0, world.FirstKnownOf(technique)?.WorkplaceId);
        Assert.Empty(world.TechniquesFirstWorkedOutAt(bakery));
    }

    /// <summary>⛔ A technique the carter taught was not worked out here (§8.1): his pupil's bakery is not marked.</summary>
    [Fact]
    public void ATechniqueTheCarterTaughtNamesNoBuilding()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        int technique = AnUnknownTechnique(world);
        world.CarterTaught.Add((technique, baker));
        WorkOut(world, baker, technique);

        Assert.Equal(0, world.FirstKnownOf(technique)?.WorkplaceId);
        Assert.Empty(world.TechniquesFirstWorkedOutAt(bakery));
    }

    // ---------------------------------------------------------------
    //  §8.2 — the rules
    // ---------------------------------------------------------------

    /// <summary>Remove refuses a building where a technique was first worked out, and says who, what and when.</summary>
    [Fact]
    public void RemoveRefusesItAndSaysWhy()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        Assert.Null(world.WhyItIsKept(bakery));
        int technique = WorkOut(world, baker);

        PlacementVerdict refused = world.MarkDemolition(bakery.Tile);
        string expected = $"{char.ToUpperInvariant(bakery.Name[0])}{bakery.Name[1..]} is where {world.FindVillager(baker)!.FullName} first worked out "
            + $"{world.TechniquesCatalog[technique]!.Name.ToLowerInvariant()}, in Year {world.Clock.Year} — the village keeps it.";
        _output.WriteLine(refused.Reason);
        Assert.False(refused.Allowed);
        Assert.Equal(expected, refused.Reason);
        Assert.Null(world.DemolitionSiteAt(bakery.Tile));
    }

    /// <summary>A move keeps the building's id, and with it the mark (§8.2).</summary>
    [Fact]
    public void AMoveKeepsTheMark()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        int technique = WorkOut(world, baker);
        GridPos to = BuildingHistoryTests.FreeTileNear(world, BuildingKind.Bakery);

        PlacementVerdict moving = world.MarkRelocation(bakery.Tile, to);
        Assert.True(moving.Allowed, moving.Reason);
        Finish(world, world.MoveUnderWay(bakery.Tile) ?? world.Workplaces.Single(w => w.IsSite && w.Tile == to));

        Assert.Equal(to, bakery.Tile);
        Assert.Equal(new[] { technique }, world.TechniquesFirstWorkedOutAt(bakery));
        Assert.NotNull(world.WhyItIsKept(bakery));
    }

    /// <summary>A fire takes the mark with the building; the record keeps who worked it out and when (§8.2).</summary>
    [Fact]
    public void AFireTakesTheMarkAndTheRecordKeepsWhoAndWhen()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        int technique = WorkOut(world, baker);
        FirstKnown noted = world.FirstKnownOf(technique)!.Value;

        BuildingHistoryTests.BurnIt(world, bakery);

        Assert.True(bakery.Closed, "the bakery did not burn down");
        Assert.Empty(world.TechniquesFirstWorkedOutAt(bakery));
        Assert.Null(world.WhyItIsKept(bakery));
        Assert.Equal(noted with { WorkplaceId = 0 }, world.FirstKnownOf(technique));
    }

    // ---------------------------------------------------------------
    //  §8.3 — the save and the hash
    // ---------------------------------------------------------------

    /// <summary>The mark comes back from a save, and so does the index the refusal reads.</summary>
    [Fact]
    public void TheMarkComesBackFromASave()
    {
        (SimLoop loop, Workplace bakery, int baker) = AnIdleBakeryLoop();
        int technique = WorkOut(loop.World, baker);

        SimLoop back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(Captured(loop)))!.AsObject(), Config);
        Workplace again = back.World.FindWorkplace(bakery.Id)!;
        Assert.Equal(loop.World.FirstKnownOf(technique), back.World.FirstKnownOf(technique));
        Assert.Equal(new[] { technique }, back.World.TechniquesFirstWorkedOutAt(again));
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(back.World));
    }

    /// <summary>An older save's three-number rows load as no building: the place was not kept (§8.3).</summary>
    [Fact]
    public void AnOlderSavesRowNamesNoBuilding()
    {
        (SimLoop loop, Workplace bakery, int baker) = AnIdleBakeryLoop();
        int technique = WorkOut(loop.World, baker);
        JsonObject document = Captured(loop);
        foreach (JsonNode? row in document["world"]!["records"]!["known"]!.AsArray())
        {
            JsonArray numbers = row!.AsArray();
            Assert.Equal(4, numbers.Count);
            numbers.RemoveAt(3);
        }

        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), Config).World;
        Assert.Equal(baker, back.FirstKnownOf(technique)?.FinderId);
        Assert.Equal(0, back.FirstKnownOf(technique)?.WorkplaceId);
        Assert.Empty(back.TechniquesFirstWorkedOutAt(back.FindWorkplace(bakery.Id)!));
    }

    /// <summary>
    /// ⭐ The first of the hall's records the sim reads (§8.3), so the place is hashed — and only the place: the records stay
    /// unhashed, so a row naming no building leaves the fingerprint as it was before the row.
    /// </summary>
    [Fact]
    public void TheMarkIsInTheFingerprintAndNothingElseOfTheRecordIs()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        int technique = AnUnknownTechnique(world);
        world.KnowledgeStates[technique] = KnowledgeState.Known; // these two were always hashed: set before the fingerprint
        world.LastKnowerIds[technique] = baker;
        ulong before = StateHash.Compute(world);
        WorkOut(world, baker, technique);
        ulong marked = StateHash.Compute(world);
        Assert.NotEqual(before, marked);

        world.ForgetTheMarksAt(bakery);
        Assert.Equal(0, world.FirstKnownOf(technique)?.WorkplaceId);
        Assert.Equal(before, StateHash.Compute(world));
    }

    // ---------------------------------------------------------------
    //  §8.4 — the card's words
    // ---------------------------------------------------------------

    /// <summary>The card's line: who worked what out here, and when; none on a building with no mark.</summary>
    [Fact]
    public void TheCardSaysWhoFirstWorkedWhatOutHere()
    {
        (SimWorld world, Workplace bakery, int baker) = AnIdleBakery();
        Assert.Empty(world.FirstWorkedOutHere(bakery));
        int technique = WorkOut(world, baker);

        string line = Assert.Single(world.FirstWorkedOutHere(bakery));
        _output.WriteLine(line);
        Assert.Equal($"Here {world.FindVillager(baker)!.FullName} first worked out {world.TechniquesCatalog[technique]!.Name.ToLowerInvariant()}, "
            + $"in Year {world.Clock.Year}.", line);
    }

    // ---------------------------------------------------------------
    //  helpers
    // ---------------------------------------------------------------

    /// <summary>A fixture village a day in, with one bakery, its baker at it, and no flour — so its store is empty and it can move.</summary>
    private static (SimLoop Loop, Workplace Bakery, int Baker) AnIdleBakeryLoop()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace bakery = FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.Baker);
        loop.Step(Config.TicksPerDay);
        int baker = Assert.Single(bakery.WorkerIds);
        Assert.Equal(bakery.Id, world.FindVillager(baker)!.WorkplaceId);
        return (loop, bakery, baker);
    }

    private static (SimWorld World, Workplace Bakery, int Baker) AnIdleBakery()
    {
        (SimLoop loop, Workplace bakery, int baker) = AnIdleBakeryLoop();
        return (loop.World, bakery, baker);
    }

    private static int AnUnknownTechnique(SimWorld world) =>
        Enumerable.Range(0, world.KnowledgeStates.Length).First(i => world.KnowledgeStates[i] == KnowledgeState.Unknown && world.FirstKnownOf(i) is null);

    /// <summary>
    /// A technique known with <paramref name="finder"/> its knower, noted by the records' day — asked directly, as the hall's
    /// tests ask it, since nobody masters it and the knowledge system would take it back first.
    /// </summary>
    private static int WorkOut(SimWorld world, int finder, int? technique = null)
    {
        int id = technique ?? AnUnknownTechnique(world);
        Assert.Equal(0UL, world.Tick % (ulong)world.Config.TicksPerDay);
        world.KnowledgeStates[id] = KnowledgeState.Known;
        world.LastKnowerIds[id] = finder;
        world.KeepTheRecords();
        Assert.NotNull(world.FirstKnownOf(id));
        return id;
    }

    private static void Finish(SimWorld world, Workplace site)
    {
        ConstructionSite plan = site.Construction!;
        foreach (MaterialCost owed in plan.Recipe.Materials)
        {
            plan.Deliver(owed.Goods, owed.Amount);
        }

        while (!plan.IsFinished)
        {
            plan.Work();
        }

        world.Complete(site);
    }

    private static JsonObject Captured(SimLoop loop) => SaveGame.Capture(loop, "test", "2026-12-12 12:00", "test");
}

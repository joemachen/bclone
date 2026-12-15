using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using System.Text.Json.Nodes;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The band walks in and waits to be greeted (`specs/nomads.md §4.3b`, D1101; Joe, 2026-12-06: <i>"i want them to walk to the
/// center and wave at the camera or something until the player acknowledges their arrival"</i>; his calls N1–N3 as recommended).
/// </summary>
/// <remarks>
/// Posed on the fixture village with <c>nomads_walk_in</c> on — the shipped data's — by <b>stepping to the knock</b>, never by
/// building a band by hand (D157). D572's knock, with the switch off, is <see cref="NomadTests"/>' and unchanged.
/// </remarks>
public sealed class NomadWalkInTests
{
    private static SimConfig Walking => VillageFixtures.Village with { NomadsWalkIn = true };

    /// <summary>The spring tick the fixture's first band knocks on.</summary>
    private static ulong KnockTick(SimWorld world) => (ulong)(world.FirstKnockYear() - 1) * (ulong)world.Config.TicksPerYear;

    private static (SimLoop Loop, InMemoryLogSink Log) OnTheRoad(SimConfig config)
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(config, log);
        loop.Step((int)KnockTick(loop.World) + 1);
        Assert.NotNull(loop.World.BandComing);
        return (loop, log);
    }

    /// <summary>Step until the systems have computed <paramref name="tick"/> (`SimLoop.StepOnce` computes, then moves the clock).</summary>
    private static void StepThrough(SimLoop loop, ulong tick) => loop.Step((int)(tick + 1 - loop.World.Tick));

    private static List<Villager> WalkedIn(SimWorld world) => world.Villagers.Where(v => v.WalkedIn).ToList();

    private static string Said(InMemoryLogSink sink) => string.Join(" | ", sink.Entries.Select(e => e.Message));

    [Fact]
    public void ItIsOnInTheShippedDataAndOffInTheCode()
    {
        Assert.True(ShippedConfig.Load().NomadsWalkIn);
        Assert.False(new SimConfig().NomadsWalkIn);
        Assert.False(VillageFixtures.Village.NomadsWalkIn);
    }

    [Fact]
    public void AtTheKnockTheyAreOnTheRoadNotInTheRoster()
    {
        (SimLoop loop, InMemoryLogSink log) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        BandOnTheRoad band = world.BandComing!;
        int population = world.Population;

        Assert.Equal(KnockTick(world), band.KnockedAt);
        Assert.Empty(WalkedIn(world));
        Assert.DoesNotContain(world.Villagers, v => v.ArrivedAtTick == band.KnockedAt && band.KnockedAt != 0UL);
        Assert.True(band.InAt > band.KnockedAt, "the band was in at the knock: no walk to pose");
        Assert.False(world.BandWaiting);
        Assert.Equal(1, world.BandsEverKnocked);
        Assert.True(world.NextKnockYear > world.Clock.Year, "the next knock's year was not set at the knock");

        // ⭐ Call N3: nothing stops at the knock — the log says they are coming.
        Assert.DoesNotContain(world.Moments, m => m.Title.StartsWith("Nomads", StringComparison.Ordinal));
        Assert.Contains("are coming up the valley to make a home here", Said(log), StringComparison.Ordinal);

        loop.Step(1);
        Assert.Equal(population, world.Population);
    }

    [Fact]
    public void TheWalkIsTheRoutesCostAtAVillagersPaceFromTheCheapestEdge()
    {
        (SimLoop loop, _) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        BandOnTheRoad band = world.BandComing!;

        Assert.Equal(world.BandCamp.ToTile(), band.Camp);
        Assert.Equal(world.EdgeNearest(band.Camp), band.Edge);
        int cost = world.TravelCost.RouteFrom(band.Edge, band.Camp).Sum(world.TravelCost.CostToEnter);
        ulong ticks = (ulong)((cost + TravelCostField.BaseTileCost - 1) / TravelCostField.BaseTileCost);
        Assert.Equal(band.KnockedAt + ticks, band.InAt);
    }

    [Fact]
    public void InAtTheCampTheyWaitToBeGreetedAndAGreetingSettlesThem()
    {
        (SimLoop loop, InMemoryLogSink log) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        BandOnTheRoad band = world.BandComing!;
        int people = band.Band.People;
        StepThrough(loop, band.InAt);

        Assert.True(world.BandWaiting);
        Assert.Same(band, world.BandComing);
        Assert.Empty(WalkedIn(world));
        Assert.Contains("stand waiting to be greeted", Said(log), StringComparison.Ordinal);

        // A day on, still waiting — the season has not turned.
        loop.Step(world.Config.TicksPerDay);
        Assert.Same(band, world.BandComing);

        // ⭐ Greeted at the camp, they settle at the click — no tick between, so a paused village shows it at once (D1223).
        ulong greeted = world.Tick;
        Assert.True(world.WelcomeTheBand());
        Assert.False(world.WelcomeTheBand());
        Assert.Equal(greeted, world.Tick);

        Assert.Null(world.BandComing);
        List<Villager> came = WalkedIn(world);
        Assert.Equal(people, came.Count);
        Assert.All(came, v => Assert.Equal(greeted, v.ArrivedAtTick));
        Assert.Contains(world.Moments, m => m.Title.StartsWith("Nomads have settled", StringComparison.Ordinal));
        Assert.DoesNotContain("Nobody came to greet", Said(log), StringComparison.Ordinal);
    }

    [Fact]
    public void ABandGreetedOnTheRoadSettlesAsItComesIn()
    {
        (SimLoop loop, _) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        BandOnTheRoad band = world.BandComing!;
        Assert.True(world.WelcomeTheBand());
        StepThrough(loop, band.InAt - 1);
        Assert.Same(band, world.BandComing);

        loop.StepOnce();
        Assert.Null(world.BandComing);
        Assert.All(WalkedIn(world), v => Assert.Equal(band.InAt, v.ArrivedAtTick));
        Assert.Equal(band.Band.People, WalkedIn(world).Count);
    }

    [Fact]
    public void UngreetedTheySettleOnTheirOwnAtTheSeasonsTurn()
    {
        (SimLoop loop, InMemoryLogSink log) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        BandOnTheRoad band = world.BandComing!;
        ulong season = (ulong)world.Config.TicksPerSeason;
        ulong turn = ((band.InAt / season) + 1) * season;
        StepThrough(loop, turn - 1);
        Assert.Same(band, world.BandComing);

        loop.StepOnce();
        Assert.Null(world.BandComing);
        Assert.Equal(band.Band.People, WalkedIn(world).Count);
        Assert.All(WalkedIn(world), v => Assert.Equal(turn, v.ArrivedAtTick));
        Assert.Contains($"Nobody came to greet {band.Band.FamilyNames}", Said(log), StringComparison.Ordinal);
        Assert.Contains(world.Moments, m => m.Title.StartsWith("Nomads have settled", StringComparison.Ordinal));
    }

    /// <remarks>
    /// A band settles within a season of its knock and the next knock is years on, so the guard is posed: the real band held on the
    /// road past the next knock's year — the one place a band is made by hand here, and only its timing (D1101's red-check found
    /// the first version, stepping one season, could not fail).
    /// </remarks>
    [Fact]
    public void NoSecondBandKnocksWhileOneIsComing()
    {
        (SimLoop loop, _) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        BandOnTheRoad band = world.BandComing!;
        world.BandComing = new BandOnTheRoad
        {
            Band = band.Band, KnockedAt = band.KnockedAt, Edge = band.Edge, Camp = band.Camp,
            InAt = band.KnockedAt + ((ulong)world.Config.TicksPerYear * 40UL),
        };
        ulong nextKnock = (ulong)(world.NextKnockYear - 1) * (ulong)world.Config.TicksPerYear;
        StepThrough(loop, nextKnock + 1);
        Assert.Equal(1, world.BandsEverKnocked);
        Assert.NotNull(world.BandComing);
    }

    [Fact]
    public void ABandOnTheRoadSurvivesASaveAndGoesOnAsIfNeverSaved()
    {
        (SimLoop loop, _) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        Assert.True(world.WelcomeTheBand());
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-07 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, new InMemoryLogSink());

        BandOnTheRoad before = world.BandComing!, after = loaded.World.BandComing!;
        Assert.Equal((before.KnockedAt, before.InAt, before.Edge, before.Camp, before.Welcomed), (after.KnockedAt, after.InAt, after.Edge, after.Camp, after.Welcomed));
        Assert.Equal(before.Band.FamilyNames, after.Band.FamilyNames);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));

        int on = (int)(before.InAt - world.Tick) + 2;
        loop.Step(on);
        loaded.Step(on);
        Assert.Null(loaded.World.BandComing);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }

    [Fact]
    public void TheBandIsHashedWhileItIsKept()
    {
        (SimLoop loop, _) = OnTheRoad(Walking);
        SimWorld world = loop.World;
        ulong walking = StateHash.Compute(world);
        world.WelcomeTheBand();
        Assert.NotEqual(walking, StateHash.Compute(world));
    }
}

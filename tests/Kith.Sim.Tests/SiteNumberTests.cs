using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A finished building keeps its site's number (D1387, `larkspur-art.md`; Joe: <i>"Systems carries it"</i>): the view picks the end
/// of a plot a building stands at by a number, and the sim gives the finished building a new id — so the site's own goes with it.
/// </summary>
public sealed class SiteNumberTests
{
    private readonly ITestOutputHelper _output;

    public SiteNumberTests(ITestOutputHelper output) => _output = output;

    private static SimLoop AVillage() => SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());

    /// <summary>What a site became: its own id, and the workplace and the store that stand where it was, either or both.</summary>
    private sealed record Raised(int Site, Workplace? Work, StoreBuilding? Store);

    /// <summary>A site of <paramref name="kind"/> with a number nothing else has, finished by the sim.</summary>
    private static Raised Raise(SimWorld world, BuildingKind kind, int id)
    {
        var site = new Workplace
        {
            Store = new Stockpile(world.GoodsCatalog.Count),
            Id = id,
            Kind = JobKind.Builder,
            Name = $"the test's {kind} (building)",
            Position = Point.CentreOf(world.Map.FoundingSite),
            Capacity = 0,
            Construction = new ConstructionSite(new BuildingRecipe(1)) { Kind = kind, Name = $"the test's {kind}" },
        };
        world.Workplaces.Add(site);
        HashSet<Workplace> works = world.Workplaces.ToHashSet();
        HashSet<StoreBuilding> stores = world.StoreBuildings.ToHashSet();
        Finish(world, site);
        return new Raised(id, world.Workplaces.SingleOrDefault(w => !works.Contains(w)), world.StoreBuildings.SingleOrDefault(s => !stores.Contains(s)));
    }

    private static void Finish(SimWorld world, Workplace site)
    {
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i < site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
    }

    /// <summary>The nearest ground the building on <paramref name="from"/> may be moved to.</summary>
    private static GridPos ASpotFor(SimWorld world, GridPos from, BuildingKind kind, Angle facing)
    {
        GridPos centre = world.Map.FoundingSite;
        for (int ring = 3; ring < 30; ring++)
        {
            for (int dy = -ring; dy <= ring; dy++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    var at = new GridPos(centre.X + dx, centre.Y + dy);
                    if (at != from && world.Map.Contains(at) && world.CanMoveTo(from, world.AnchorOn(kind, at), facing).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new InvalidOperationException($"No ground to move the {kind} to.");
    }

    /// <summary>
    /// ⭐ Every kind that stands as a store, a workplace or both keeps the number of the site it was raised from — a barn and a
    /// trading post are one of each on one ground, and both halves have it.
    /// </summary>
    [Fact]
    public void AFinishedBuildingKeepsItsSitesNumber()
    {
        SimWorld world = AVillage().World;
        int next = 90_000, both = 0, kinds = 0;
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            bool home = kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor;
            if (home || world.BuildingsCatalog[kind] is not BuildingRow row || row.SpansWater
                || (row.Stores is null && world.BuildingsCatalog.EmployedBy(kind) is null))
            {
                continue;
            }

            Raised up = Raise(world, kind, next += 1_000);
            Assert.True(up.Work is not null || up.Store is not null, $"a {kind} became neither a store nor a workplace");
            Assert.True(up.Work is null || up.Work.RaisedFromSiteId == up.Site, $"a {kind}'s workplace has {up.Work?.RaisedFromSiteId}, its site was {up.Site}");
            Assert.True(up.Store is null || up.Store.RaisedFromSiteId == up.Site, $"a {kind}'s store has {up.Store?.RaisedFromSiteId}, its site was {up.Site}");
            Assert.True(up.Work is null || up.Work.Id != up.Site, $"a {kind} has its site's own id: the premise is gone");
            both += up.Work is not null && up.Store is not null ? 1 : 0;
            kinds++;
        }

        _output.WriteLine($"{kinds} kinds, {both} of them a store and a workplace");
        Assert.True(kinds > 20 && both >= 2, $"only {kinds} kinds were asked, {both} of them both");
        Raised barn = Raise(world, BuildingKind.Barn, 200_000), post = Raise(world, BuildingKind.TradingPost, 201_000);
        Assert.All(new[] { barn, post }, r => Assert.True(r.Work is not null && r.Store is not null));
    }

    /// <summary>⭐ With no site there is no number: the founders' buildings, and one that costs nothing and is laid out where it is marked.</summary>
    [Fact]
    public void ABuildingWithNoSiteHasNone()
    {
        SimWorld world = AVillage().World;
        Assert.NotEmpty(world.StoreBuildings);
        Assert.All(world.StoreBuildings, s => Assert.Equal(0, s.RaisedFromSiteId));
        Assert.All(world.Workplaces, w => Assert.Equal(0, w.RaisedFromSiteId));

        GridPos centre = world.Map.FoundingSite;
        int before = world.Workplaces.Count;
        for (int i = 0; i < 400 && world.Workplaces.Count == before; i++)
        {
            var at = new GridPos(centre.X + (i % 20) - 10, centre.Y + (i / 20) - 10);
            if (world.CanBuildAt(BuildingKind.BuilderHut, at).Allowed)
            {
                world.Mark(BuildingKind.BuilderHut, at);
            }
        }

        Assert.Equal(before + 1, world.Workplaces.Count);
        Assert.False(world.Workplaces[^1].IsSite, "the premise: a builder's hut is laid out where it is marked");
        Assert.Equal(0, world.Workplaces[^1].RaisedFromSiteId);
    }

    /// <summary>⭐ A moved building takes the number of the site it was moved by, for its frame went up by that one: a workplace and a store.</summary>
    [Fact]
    public void AMovedBuildingTakesTheMovesNumber()
    {
        SimWorld world = AVillage().World;
        Workplace bakery = FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        int first = bakery.RaisedFromSiteId, id = bakery.Id;
        Workplace moving = Move(world, bakery.Tile, BuildingKind.Bakery, bakery.Facing);
        Assert.NotEqual(first, moving.Id);
        Assert.Equal((id, moving.Id), (bakery.Id, bakery.RaisedFromSiteId));

        Raised granary = Raise(world, BuildingKind.Granary, 90_000);
        StoreBuilding store = granary.Store!;
        moving = Move(world, store.Tile, BuildingKind.Granary, store.Facing);
        Assert.Equal(moving.Id, store.RaisedFromSiteId);

        static Workplace Move(SimWorld world, GridPos from, BuildingKind kind, Angle facing)
        {
            GridPos to = ASpotFor(world, from, kind, facing);
            PlacementVerdict verdict = world.MarkRelocation(from, world.AnchorOn(kind, to), facing);
            Assert.True(verdict.Allowed, verdict.Reason);
            Workplace site = Assert.Single(world.Workplaces, w => w.Construction?.MovingFrom is not null);
            Finish(world, site);
            return site;
        }
    }

    /// <summary>
    /// ⭐ The number is saved, on both kinds; a save from before it reads 0, so nothing already standing moves. ⛔ And it is not in the
    /// fingerprint: only the view reads it, and an old save opened today is the village it was.
    /// </summary>
    [Fact]
    public void ItIsSavedAndNotHashedAndAnOldSaveReadsNone()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Raised barn = Raise(world, BuildingKind.Barn, 90_000);
        int work = barn.Work!.Id, store = barn.Store!.Id;
        ulong hash = StateHash.Compute(world);
        JsonObject document = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "2026-12-25 12:00", "test")))!.AsObject();

        SimWorld back = SaveGame.Load(document.DeepClone().AsObject(), world.Config, null).World;
        Assert.Equal(90_000, back.Workplaces.Single(w => w.Id == work).RaisedFromSiteId);
        Assert.Equal(90_000, back.StoreBuildings.Single(s => s.Id == store).RaisedFromSiteId);
        Assert.All(back.StoreBuildings.Where(s => s.Id != store), s => Assert.Equal(0, s.RaisedFromSiteId));
        Assert.Equal(hash, StateHash.Compute(back));

        int taken = TakeOut(document);
        Assert.Equal(2, taken); // written only where there is one
        SimWorld old = SaveGame.Load(document, world.Config, null).World;
        Assert.All(old.Workplaces, w => Assert.Equal(0, w.RaisedFromSiteId));
        Assert.All(old.StoreBuildings, s => Assert.Equal(0, s.RaisedFromSiteId));
        Assert.Equal(hash, StateHash.Compute(old));

        static int TakeOut(JsonNode? node)
        {
            if (node is JsonArray list)
            {
                return list.Sum(TakeOut);
            }

            if (node is not JsonObject read)
            {
                return 0;
            }

            int found = read["raised_from_site"] is null ? 0 : 1;
            read.Remove("raised_from_site");
            return found + read.Sum(p => TakeOut(p.Value));
        }
    }
}

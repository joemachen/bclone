using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ What a good on the top board says under the pointer (<c>hud.md §6.3</c>, D1383) — Joe: <i>"mousing over the food, logs, stone,
/// tools, etc should show a tooltip with more info on that resource."</i> Its name, what is held and where, its limit, who makes it,
/// what it is for, and a warning when there is one: each line only when it applies, every number the sim's own.
/// </summary>
public sealed class GoodsWordsTests
{
    private readonly ITestOutputHelper _output;

    public GoodsWordsTests(ITestOutputHelper output) => _output = output;

    private static SimWorld AVillage() => SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink()).World;

    private IReadOnlyList<string> Said(SimWorld world, Goods goods)
    {
        IReadOnlyList<string> lines = world.SayTheGood(goods);
        _output.WriteLine(string.Join("\n", lines) + "\n");
        return lines;
    }

    private static void EmptyTheStores(SimWorld world, Goods goods)
    {
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.TakeAll(goods);
        }

        foreach (Workplace place in world.Workplaces)
        {
            place.Store.TakeAll(goods);
        }
    }

    /// <summary>The name first, as the game shows it, then what the stores hold; what is held in all only when it is more.</summary>
    [Fact]
    public void TheNameThenWhatIsHeld()
    {
        SimWorld world = AVillage();
        EmptyTheStores(world, Goods.Logs);
        StoreBuilding store = world.StoreBuildings.First(s => s.Accepts(Goods.Logs));
        Assert.Equal(30, store.Put(Goods.Logs, 30));
        Assert.Equal(new[] { "Logs", "30 in the stores" }, Said(world, Goods.Logs).Take(2));

        world.Workplaces[0].Store.Add(Goods.Logs, 1_200);
        Assert.Equal(1_230, world.HeldAgainstItsLimit(Goods.Logs));
        Assert.Equal(
            new[] { "30 in the stores", "1,230 held in all, with what lies on the ground, waits at the workplaces and is being carried" },
            Said(world, Goods.Logs).Skip(1).Take(2));

        EmptyTheStores(world, Goods.Logs);
        Assert.Equal("None in the stores", Said(world, Goods.Logs)[1]);
        Assert.Equal("Stone tools", Said(world, Goods.Tools)[0]);
    }

    /// <summary>What lies on the ground, with the ground's own reason — and no such line with nothing there.</summary>
    [Fact]
    public void WhatLiesOnTheGroundAndWhy()
    {
        SimWorld world = AVillage();
        Assert.Equal(0, world.OnTheGround(Goods.Stone));
        Assert.DoesNotContain(Said(world, Goods.Stone), l => l.Contains("on the ground —", StringComparison.Ordinal));
        world.SetDown(world.Map.FoundingSite, Goods.Stone, 12);
        Assert.Contains($"12 on the ground — {world.WhyItLiesOnTheGround(Goods.Stone)}", Said(world, Goods.Stone));
    }

    /// <summary>The limit while unmet, the met limit's own sentence instead of it once met, and neither with none set.</summary>
    [Fact]
    public void TheLimitOrWhyItIsMet()
    {
        SimWorld world = AVillage();
        world.SetStockLimit(Goods.Stone, null);
        Assert.DoesNotContain(Said(world, Goods.Stone), l => l.Contains("limit", StringComparison.OrdinalIgnoreCase));
        world.SetStockLimit(Goods.Stone, 5_000);
        Assert.Contains("Your limit: 5,000", Said(world, Goods.Stone));
        world.SetStockLimit(Goods.Stone, 0);
        IReadOnlyList<string> met = Said(world, Goods.Stone);
        Assert.Equal(world.WhyTheLimitIsMet(Goods.Stone), met[^1]);
        Assert.DoesNotContain(met, l => l.StartsWith("Your limit", StringComparison.Ordinal));
    }

    /// <summary>
    /// Who makes it, with the seats filled now — a smithy set to another tool is not counted — the building named when none stands, and
    /// nothing at all of a building the village cannot build (D1381's rule).
    /// </summary>
    [Fact]
    public void WhoMakesItAndHowManyAreAtIt()
    {
        SimWorld world = AVillage();
        Workplace hut = world.Workplaces.First(w => w is { Kind: JobKind.Woodcutter, IsSite: false });
        int seats = world.Workplaces.Where(w => w is { Kind: JobKind.Woodcutter, IsSite: false }).Sum(w => w.Places);
        foreach (Workplace w in world.Workplaces.Where(w => w.Kind == JobKind.Woodcutter))
        {
            w.WorkerIds.Clear();
        }

        Assert.Contains($"Woodcutters: nobody working of {seats} {(seats == 1 ? "seat" : "seats")}", Said(world, Goods.Firewood));
        hut.WorkerIds.Add(world.Villagers.First(v => v.Alive && v.CanWork).Id);
        Assert.Contains($"Woodcutters: 1 working of {seats} {(seats == 1 ? "seat" : "seats")}", Said(world, Goods.Firewood));

        // No mine: unknown, it is not named; known, the line says none stands.
        Assert.DoesNotContain(world.Workplaces, w => w.Kind == JobKind.Miner);
        string? unknown = world.WhyNotYet(BuildingKind.Mine);
        Assert.Equal(unknown is null, Said(world, Goods.Iron).Any(l => l.StartsWith("Miners", StringComparison.Ordinal)));
    }

    /// <summary>A smithy counts for the tool it is set to forge, and for no other.</summary>
    [Fact]
    public void ASmithyCountsForTheToolItIsSetTo()
    {
        SimWorld world = AVillage();
        world.IronEverDug = world.Config.SmithyUnlockIron;
        Workplace smithy = FoodChainTests.RaiseA(world, BuildingKind.Smithy);
        smithy.ForgeGood = Goods.Tools;
        smithy.WorkerIds.Clear();
        smithy.WorkerIds.Add(world.Villagers.First(v => v.Alive && v.CanWork).Id);
        Assert.Contains(Said(world, Goods.Tools), l => l.StartsWith("Smiths: 1 working of ", StringComparison.Ordinal));
        smithy.ForgeGood = Goods.IronTools;
        Assert.Contains("Smiths: none making this now", Said(world, Goods.Tools));
        Assert.Contains(Said(world, Goods.IronTools), l => l.StartsWith("Smiths: 1 working of ", StringComparison.Ordinal));
        Assert.Contains(Said(world, Goods.Stone), l => l.StartsWith("Used for building, and to make stone tools", StringComparison.Ordinal));
        Assert.Contains("Burnt in the homes through the winter, and to make iron tools and bread", Said(world, Goods.Firewood)); // RaiseA lends the wheat, so the bakery is known: its oven is fired
    }

    /// <summary>
    /// ⭐ Every good has its words, known or not — a line for the name, one for what is held, none of them empty or half-filled
    /// (<c>more ▾</c> asks this of every good, a modder's too).
    /// </summary>
    [Fact]
    public void EveryGoodHasItsWords()
    {
        SimWorld world = AVillage();
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            IReadOnlyList<string> lines = Said(world, (Goods)id);
            Assert.True(lines.Count >= 2, $"good {id} says {lines.Count} lines");
            Assert.All(lines, l => Assert.True(l.Trim().Length > 0 && !l.Contains('{') && !l.Contains("  ", StringComparison.Ordinal), $"\"{l}\""));
            Assert.Equal(lines.Count, lines.Distinct().Count());
        }
    }

    /// <summary>What painted ground gives, for a good taken from it; a good made by hands says no such thing.</summary>
    [Fact]
    public void PaintedGroundGivesIt()
    {
        SimWorld world = AVillage();
        Assert.Contains("Laborers take it from woodland painted for harvest", Said(world, Goods.Logs));
        Assert.Contains("Laborers take it from a stone seam painted for harvest", Said(world, Goods.Stone));
        Assert.DoesNotContain(Said(world, Goods.Firewood), l => l.StartsWith("Laborers", StringComparison.Ordinal));
    }

    /// <summary>What it is for, off the rows: builds, makes, burns, is carried — and only what the village knows of yet.</summary>
    [Fact]
    public void WhatItIsFor()
    {
        SimWorld world = AVillage();
        world.WorkshopLearned = false;
        string before = Assert.Single(Said(world, Goods.Logs), l => l.StartsWith("Used for ", StringComparison.Ordinal));
        Assert.StartsWith("Used for building and mending, and to make firewood", before, StringComparison.Ordinal);
        Assert.DoesNotContain("handcarts", before, StringComparison.Ordinal);
        world.WorkshopLearned = true;
        Assert.Contains("handcarts", Assert.Single(Said(world, Goods.Logs), l => l.StartsWith("Used for ", StringComparison.Ordinal)), StringComparison.Ordinal);

        Assert.Contains(Said(world, Goods.Firewood), l => l.StartsWith("Burnt in the homes through the winter", StringComparison.Ordinal));
        Assert.Contains("Carried by people at their work until they wear out", Said(world, Goods.Tools));
    }

    /// <summary>The shortage in the trade's own reckoning, last of all — and none while the village is not short.</summary>
    [Fact]
    public void AShortageIsSaidLast()
    {
        SimWorld world = AVillage();
        EmptyTheStores(world, Goods.Firewood);
        int wanted = LabourQuota.WoodcuttersWanted(world);
        Assert.True(wanted > 0, "the pose is not short of firewood");
        string why = $"the village is short of firewood — {wanted} on splitting it would cover the winter";
        Assert.Equal(why, world.WhyTheVillageIsShortOf(Goods.Firewood));
        Assert.Equal($"The{why[3..]}", Said(world, Goods.Firewood)[^1]);
        Assert.Null(world.WhyTheVillageIsShortOf(Goods.Stone)); // stone has no quota (D378)
    }

    /// <summary>
    /// ⭐ No good's words name a building or a good the village cannot have yet, on the village's first day (D1381's rule, asked of
    /// every good on the board).
    /// </summary>
    [Fact]
    public void NothingUnknownIsNamedAtTheFounding()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        foreach (Goods goods in new[] { Goods.Logs, Goods.Firewood, Goods.Stone, Goods.Iron, Goods.Tools })
        {
            string all = string.Join("\n", Said(world, goods).Skip(1));
            for (int id = 0; id < world.GoodsCatalog.Count; id++)
            {
                string name = world.GoodsCatalog.ShownNameOf((Goods)id);
                Assert.False(!world.KnowsOf((Goods)id) && all.Contains(" " + name, StringComparison.Ordinal), $"{goods} names {name}, unknown: {all}");
            }

            for (int id = 0; id < world.BuildingsCatalog.Count; id++)
            {
                if (world.BuildingsCatalog.Has(id) && !world.IsUnlocked((BuildingKind)id))
                {
                    Assert.DoesNotContain($"no {world.BuildingsCatalog[(BuildingKind)id]!.Name} stands", all, StringComparison.Ordinal);
                }
            }
        }
    }
}

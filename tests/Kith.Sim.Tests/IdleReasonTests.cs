using System.Text.RegularExpressions;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Why a building stopped, as data (D1396, `the-cards.md §2b`): the kind of reason and the good it is short of, from the same
/// line of code as the sentence — what the painted badges are chosen by, so the view never reads a reason out of its words.
/// </summary>
public sealed class IdleReasonTests
{
    private readonly ITestOutputHelper _output;

    public IdleReasonTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    /// <summary>
    /// One reason posed: the kind and good it must have, and words of its sentence as they stand in the source —
    /// <see cref="EveryReasonInTheSourceIsPosedHere"/> finds the branch by them. Where the source writes a value into them,
    /// <paramref name="Says"/> is how they read on the card, so the pose is held to that branch and not a neighbour's.
    /// </summary>
    private sealed record Case(string Name, IdleKind Kind, Goods? Good, string Words, Func<(SimWorld World, Workplace At)> Pose, string? Says = null);

    private static readonly Case[] Cases =
    {
        new("a ruin", IdleKind.FallenIn, null, "has fallen in", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forester);
            hut.Closed = true;
            return (world, hut);
        }),
        new("nobody there", IdleKind.NobodyWorksHere, null, "Nobody is working", () =>
        {
            SimWorld world = Village();
            Workplace hut = world.Workplaces.First(w => w.Kind == JobKind.Forester && !w.IsSite);
            hut.WorkerIds.Clear();
            return (world, hut);
        }),

        // The forester's hut.
        new("a forester with no ground", IdleKind.NoGround, null, "has no ground to work", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forester);
            EraseItsGround(world, hut);
            return (world, hut);
        }),
        new("a forester in the frost", IdleKind.WaitingOutTheWinter, null, "is waiting out the winter", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forester, Season.Winter);
            SetItsGround(world, hut, Terrain.Grass);
            return (world, hut);
        }),
        new("a forester at the log limit", IdleKind.EnoughAlready, null, "logs and it has", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forester);
            SetItsGround(world, hut, Terrain.Forest);
            Assert.True(world.SetStockLimit(Goods.Logs, 0).Allowed);
            return (world, hut);
        }),
        new("a forester resting its wood", IdleKind.EnoughAlready, null, "is resting its wood", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forester);
            SetItsGround(world, hut, Terrain.Forest);
            hut.Mode = WorkMode.PlantOnly;
            return (world, hut);
        }),
        new("a forester with nothing left", IdleKind.NoGround, null, "has nothing left to fell", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forester);
            SetItsGround(world, hut, Terrain.Sapling);
            Assert.True(world.SetStockLimit(Goods.Logs, null).Allowed);
            return (world, hut);
        }),

        // The woodcutter's hut.
        new("a woodcutter at the firewood limit", IdleKind.EnoughAlready, null, "firewood and it has", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Woodcutter);
            Assert.True(world.SetStockLimit(Goods.Firewood, 0).Allowed);
            return (world, hut);
        }),
        new("a woodcutter whose homes are stocked", IdleKind.EnoughAlready, null, "the homes have the firewood they want", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Woodcutter);
            Assert.True(world.SetStockLimit(Goods.Firewood, null).Allowed);
            ToolsTests.KeepTheVillageWarmAndFed(world);
            return (world, hut);
        }),
        new("a woodcutter with no logs", IdleKind.GoodMissing, Goods.Logs, "has no logs to split", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Woodcutter);
            Assert.True(world.SetStockLimit(Goods.Firewood, null).Allowed);
            TakeAll(world, Goods.Firewood);
            TakeAll(world, Goods.Logs);
            return (world, hut);
        }),

        // The gatherer's hut.
        new("a gatherer with no trees", IdleKind.NoGround, null, "has no trees left in its ring", () =>
        {
            (SimWorld world, Workplace hut) = Founding(JobKind.Forager, Season.Summer);
            for (int i = 0; i < world.Map.Tiles.Count; i++)
            {
                if (world.Map.Tiles[i] == Terrain.Forest)
                {
                    world.SetTerrain(world.Zones.PositionOf(i), Terrain.Grass);
                }
            }

            return (world, hut);
        }),

        // The quarry and the mine: one face, one method.
        new("a quarry at the stone limit", IdleKind.EnoughAlready, null, "Nothing to dig", () =>
        {
            (SimWorld world, Workplace quarry) = AQuarry();
            Assert.True(world.SetStockLimit(Goods.Stone, 0).Allowed);
            return (world, quarry);
        }),
        new("a quarry with no rock painted", IdleKind.NoGround, null, "painted for it", () =>
        {
            (SimWorld world, Workplace quarry) = AQuarry();
            EraseItsGround(world, quarry);
            Assert.True(world.SetStockLimit(Goods.Stone, null).Allowed);
            return (world, quarry);
        }),

        // The farm and the orchard.
        new("a farm with no ground", IdleKind.NoGround, null, "has no ground to work", () =>
        {
            SimWorld world = Village();
            return (world, Seated(world, FarmFixtures.RaiseAFarm(world)));
        }),
        new("a farm at the wheat limit", IdleKind.EnoughAlready, null, "has stopped reaping", () =>
        {
            (SimWorld world, Workplace farm) = ARipeFarm();
            Assert.True(world.SetStockLimit(Goods.Wheat, 0).Allowed);
            return (world, farm);
        }),
        new("a crop nobody reaps", IdleKind.HarvestStanding, null, "has a crop standing and nobody reaping it", () =>
        {
            // Ripe, and nobody can walk to it: what a staffed farm's hands cannot take.
            (SimWorld world, Workplace farm) = ARipeFarm();
            CutOffOneTile(world, farm, Terrain.Ripe);
            return (world, farm);
        }),
        new("fruit nobody picks", IdleKind.HarvestStanding, null, "has fruit on its trees and nobody picking it", () =>
        {
            SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
            SimWorld world = loop.World;
            Workplace orchard = OrchardTests.RaiseAnOrchard(world);
            FarmFixtures.GiveItGround(world, orchard, reach: 3);
            FarmFixtures.StepToTheStartOf(loop, Season.Fall);
            CutOffOneTile(world, orchard, Terrain.Fruiting);
            return (world, Seated(world, orchard));
        }),

        // The batch trades.
        new("a bakery at the bread limit", IdleKind.EnoughAlready, null, "stored.", () =>
        {
            (SimWorld world, Workplace bakery) = AHut(BuildingKind.Bakery);
            Assert.True(world.SetStockLimit(Goods.Bread, 0).Allowed);
            return (world, bakery);
        }),
        new("a shop on wool nobody wants", IdleKind.EnoughAlready, null, "every grown villager has", () =>
        {
            SimWorld world = Village();
            Workplace shop = Seated(world, TailorTests.RaiseAShop(world));
            world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
            world.SetSewsCoat(shop, Goods.WoolCoat);
            Warehouse(world).Store.Add(Goods.WoolCoat, world.Villagers.Count * 2);
            return (world, shop);
        }),
        new("a herbalist kept from gathering by the herbs limit", IdleKind.GoodMissing, Goods.Herbs, "holds {at.Store[batch.Input]}", () =>
        {
            SimWorld world = Village();
            Workplace hut = HerbalistTests.RaiseAHut(world);
            Assert.True(world.SetStockLimit(Goods.Herbs, 1).Allowed);
            hut.Store.Receive(Goods.Herbs, 1);
            return (world, hut);
        }, Says: "holds 1 herbs"),
        new("a herbalist with no woods in reach", IdleKind.NoGround, null, "NoWoodsForTheHerbs", () =>
        {
            SimWorld world = Village();
            Workplace hut = HerbalistTests.RaiseAHut(world);
            HerbalistTests.FellTheRing(world, hut, leaving: 0);
            return (world, hut);
        }, Says: "No woods grow within reach of the hut"),
        new("a mill in a hungry village", IdleKind.KeptForTheVillage, Goods.Wheat, "needs its grain to eat", () =>
        {
            (SimWorld world, Workplace mill) = AHut(BuildingKind.Mill, fed: false);
            foreach (Goods food in world.GoodsCatalog.EdibleGoods)
            {
                TakeAll(world, food);
            }

            return (world, mill);
        }),
        new("a mill with flour enough", IdleKind.EnoughAlready, null, "the ovens have flour enough", () =>
        {
            (SimWorld world, Workplace mill) = AHut(BuildingKind.Mill);
            StoreTaking(world, Goods.Flour).Store.Add(Goods.Flour, LabourQuota.FlourWantedForTheOvens(world));
            return (world, mill);
        }),
        new("a tailor with everybody clothed", IdleKind.EnoughAlready, null, "every adult has a coat", () =>
        {
            SimWorld world = Village();
            Workplace shop = Seated(world, TailorTests.RaiseAShop(world));
            Warehouse(world).Store.Add(Goods.Clothing, LabourQuota.ClothingWanted(world));
            return (world, shop);
        }),
        new("a workshop with every household carted", IdleKind.EnoughAlready, null, "every household has a handcart", () =>
        {
            SimWorld world = Village();
            Workplace shop = Seated(world, WorkshopTests.RaiseAWorkshop(world));
            Warehouse(world).Store.Add(Goods.Handcart, LabourQuota.HandcartsWanted(world) + LabourQuota.HandcartSpare);
            return (world, shop);
        }),
        new("an oven while the homes want firewood", IdleKind.KeptForTheVillage, Goods.Firewood, "the village needs its firewood for the winter", () =>
        {
            (SimWorld world, Workplace bakery) = AHut(BuildingKind.Bakery, fed: false);
            TakeAll(world, Goods.Firewood);
            return (world, bakery);
        }),
        new("an oven with no flour anywhere", IdleKind.GoodMissing, Goods.Flour, "NoneOfItYet(batch.Input)", () => AHut(BuildingKind.Bakery),
            Says: "the village holds no flour anywhere"),
        new("an oven with flour and no woodpile", IdleKind.GoodMissing, Goods.Firewood, "to light the oven {batch.OneOf} takes", () =>
        {
            // An oven lit from the nearest woodpile, as the shipped one is (D1282).
            return AnOvenWithFlourAndNothingToBurn(fromTheWoodpile: true);
        }, Says: "firewood to light the oven a bake takes"),
        new("a workshop with logs out of reach", IdleKind.GoodMissing, Goods.Logs, "{firing} {batch.OneOf} takes", () =>
        {
            SimWorld world = Village();
            Workplace shop = Seated(world, WorkshopTests.RaiseAWorkshop(world));
            ToolsTests.KeepTheVillageWarmAndFed(world);
            TakeAll(world, Goods.Logs);
            world.SetDown(world.Map.FoundingSite, Goods.Logs, 100);
            return (world, shop);
        }, Says: "logs a handcart takes"),
        new("an oven whose flour lies apart from firewood", IdleKind.GoodMissing, Goods.Firewood, "{firing} {batch.OneOf} takes", () =>
        {
            // An oven that wants both in one store: the flour is there and the firewood is not, so firewood is what it waits for.
            return AnOvenWithFlourAndNothingToBurn(fromTheWoodpile: false);
        }, Says: "flour and the"),

        // The smithy.
        new("a smithy at its limit", IdleKind.EnoughAlready, null, "Nothing to forge — you asked", () =>
        {
            (SimWorld world, Workplace smithy) = ASmithy(Goods.Tools);
            Assert.True(world.SetStockLimit(Goods.Tools, 0).Allowed);
            return (world, smithy);
        }),
        new("a smithy set to a good no forge makes", IdleKind.GoodMissing, Goods.Stone, "are not made at a forge", () => ASmithy(Goods.Stone)),
        new("a smithy while the homes want firewood", IdleKind.KeptForTheVillage, Goods.Firewood, "the village needs its firewood for the winter", () =>
        {
            (SimWorld world, Workplace smithy) = ASmithy(Goods.IronTools, warm: false);
            Assert.True(world.SetStockLimit(Goods.Firewood, null).Allowed);
            TakeAll(world, Goods.Firewood);
            return (world, smithy);
        }),
        new("a smithy under too low a firewood limit", IdleKind.KeptForTheVillage, Goods.Firewood, "the firewood limit is too low", () =>
        {
            (SimWorld world, Workplace smithy) = ASmithy(Goods.IronTools, warm: false);
            Assert.True(world.SetStockLimit(Goods.Firewood, 0).Allowed);
            return (world, smithy);
        }),
        new("a smithy with no iron", IdleKind.GoodMissing, Goods.Iron, "a forge of {row.Name} takes", () => ASmithy(Goods.IronTools),
            Says: "a forge of iron tools takes"),
        new("a smithy with stone and no logs", IdleKind.GoodMissing, Goods.Logs, "a forge of {row.Name} takes", () =>
        {
            (SimWorld world, Workplace smithy) = ASmithy(Goods.Tools);
            TakeAll(world, Goods.Logs);
            Warehouse(world).Store.Add(Goods.Stone, 40);
            return (world, smithy);
        }, Says: "a forge of stone tools takes"),
        new("a smithy with its stone and its logs apart", IdleKind.GoodMissing, Goods.Logs, "a forge of {row.Name} takes", () =>
        {
            // Each is in a store and no store has both: the logs are what the store with the stone is short of.
            (SimWorld world, Workplace smithy) = ASmithy(Goods.Tools);
            StoreBuilding other = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Warehouse, smithy.Tile);
            TakeAll(world, Goods.Logs);
            TakeAll(world, Goods.Stone);
            other.Store.Add(Goods.Logs, 40);
            Warehouse(world).Store.Add(Goods.Stone, 40);
            Assert.NotSame(other, Warehouse(world));
            return (world, smithy);
        }, Says: "a forge of stone tools takes"),
    };

    public static TheoryData<string> Names()
    {
        var names = new TheoryData<string>();
        foreach (Case posed in Cases)
        {
            names.Add(posed.Name);
        }

        return names;
    }

    /// <summary>⭐ Every reason has its kind, and the good it turns on, beside the sentence the card says.</summary>
    [Theory]
    [MemberData(nameof(Names))]
    public void EachReasonHasItsKindAndItsGood(string name)
    {
        Case posed = Cases.Single(c => c.Name == name);
        (SimWorld world, Workplace at) = posed.Pose();

        IdleReason? reason = world.IdleReasonOf(at);
        _output.WriteLine($"{reason?.Kind} · {reason?.Good?.ToString() ?? "no good"} · {reason?.Note ?? "(working)"}");
        Assert.NotNull(reason);
        Assert.Equal((posed.Kind, posed.Good), (reason.Value.Kind, reason.Value.Good));
        Assert.Equal(world.IdleNote(at), reason.Value.Note);
        Assert.Contains(at.Name, reason.Value.Note, StringComparison.OrdinalIgnoreCase);

        // The branch meant, not a neighbour of the same kind.
        Assert.Contains(posed.Says ?? posed.Words, reason.Value.Note, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐⭐ <b>A new reason cannot be added without a kind and a pose here.</b> Every <c>new IdleReason(</c> in the sim's source names
    /// its <see cref="IdleKind"/> on the spot, and some case above has that kind and words of that very sentence.
    /// </summary>
    [Fact]
    public void EveryReasonInTheSourceIsPosedHere()
    {
        string root = Path.Combine(ShippedConfig.RepoRoot(), "src", "Kith.Sim");
        var made = new Regex(@"new IdleReason\((?<rest>[^;]*);", RegexOptions.Singleline);
        var kind = new Regex(@"^\s*IdleKind\.(?<kind>\w+),");
        var unposed = new List<string>();
        int reasons = 0;
        foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
        {
            string source = File.ReadAllText(file);

            // The other ways to make one, which this could not read the kind of.
            Assert.DoesNotContain("default(IdleReason)", source, StringComparison.Ordinal);
            Assert.DoesNotMatch(@"new\s*\(\s*IdleKind", source);

            // One reason a statement, or the second of a pair would hide behind the first.
            Assert.Equal(Regex.Matches(source, @"new IdleReason\(").Count, made.Matches(source).Count);
            foreach (Match match in made.Matches(source))
            {
                reasons++;
                string rest = match.Groups["rest"].Value;
                Match named = kind.Match(rest);
                string where = $"{Path.GetFileName(file)}:{source[..match.Index].Count(c => c == '\n') + 1}";
                if (!named.Success || !Cases.Any(c => c.Kind.ToString() == named.Groups["kind"].Value && rest.Contains(c.Words, StringComparison.Ordinal)))
                {
                    unposed.Add(where);
                }
            }
        }

        _output.WriteLine($"{reasons} reasons in the source, {Cases.Length} posed");
        Assert.True(reasons >= 30, $"the premise: the source was read ({reasons} reasons)");
        Assert.True(unposed.Count == 0, $"a reason with no kind, or no case above: {string.Join(", ", unposed)}");
    }

    /// <summary>
    /// ⭐ Over three years of a village, at every building: a reason exactly when there is a sentence, always with a kind, a good
    /// exactly when one is short or kept back — and asking changes nothing in the village.
    /// </summary>
    [Fact]
    public void AReasonStandsExactlyWhereASentenceDoes()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        FarmFixtures.RaiseAFarm(world);
        WorkshopTests.RaiseAWorkshop(world);
        ToolsTests.RaiseASmithy(world);
        var seen = new SortedDictionary<IdleKind, int>();
        int working = 0;
        for (int tick = 0; tick < Config.TicksPerYear * 3; tick++)
        {
            loop.StepOnce();
            if (tick % 5 != 0)
            {
                continue;
            }

            ulong before = StateHash.Compute(world);
            foreach (Workplace at in world.Workplaces)
            {
                IdleReason? reason = world.IdleReasonOf(at);
                Assert.Equal(world.IdleNote(at), reason?.Note);
                if (reason is not IdleReason stopped)
                {
                    working++;
                    continue;
                }

                Assert.True(Enum.IsDefined(stopped.Kind), $"{at.Name} has a reason of no kind: {stopped.Note}");
                Assert.False(string.IsNullOrWhiteSpace(stopped.Note));
                Assert.Equal(stopped.Kind is IdleKind.GoodMissing or IdleKind.KeptForTheVillage, stopped.Good is not null);
                seen[stopped.Kind] = seen.GetValueOrDefault(stopped.Kind) + 1;
            }

            Assert.Equal(before, StateHash.Compute(world));
        }

        _output.WriteLine($"working {working}; " + string.Join(", ", seen.Select(s => $"{s.Key} {s.Value}")));
        Assert.True(working > 0 && seen.Count >= 2, "The village was never both working and stopped, so this proves nothing.");
    }

    // ---------------------------------------------------------------
    //  The poses
    // ---------------------------------------------------------------

    private static SimWorld Village(SimConfig? config = null) =>
        SimFactory.CreatePhase0(config ?? Config, new InMemoryLogSink()).World;

    /// <summary>A villager's name on the building's list: the reasons after "nobody works here" are a staffed building's.</summary>
    private static Workplace Seated(SimWorld world, Workplace at)
    {
        at.WorkerIds.Add(world.Villagers.First(v => v.Alive && v.CanWork).Id);
        return at;
    }

    /// <summary>One of the huts the village is founded with, staffed, in the season asked.</summary>
    private static (SimWorld World, Workplace At) Founding(JobKind kind, Season? season = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        if (season is Season wanted)
        {
            FarmFixtures.StepToTheStartOf(loop, wanted);
        }

        Workplace hut = loop.World.Workplaces.First(w => w.Kind == kind && !w.IsSite);
        return (loop.World, Seated(loop.World, hut));
    }

    private static (SimWorld World, Workplace At) AHut(BuildingKind kind, SimConfig? config = null, bool fed = true)
    {
        SimWorld world = Village(config);
        Workplace hut = Seated(world, FoodChainTests.RaiseA(world, kind));
        if (fed)
        {
            ToolsTests.KeepTheVillageWarmAndFed(world);
        }

        return (world, hut);
    }

    private static (SimWorld World, Workplace At) AnOvenWithFlourAndNothingToBurn(bool fromTheWoodpile)
    {
        (SimWorld world, Workplace bakery) = AHut(BuildingKind.Bakery, Config with
        {
            BatchTrades = Config.BatchRows
                .Select(r => r.Trade == JobKind.Baker ? r with { FiringFromTheWoodpile = fromTheWoodpile } : r).ToArray(),
        });
        StoreTaking(world, Goods.Flour).Store.Add(Goods.Flour, 200);
        EmptyTheWoodpiles(world);
        return (world, bakery);
    }

    private static (SimWorld World, Workplace At) AQuarry()
    {
        SimWorld world = Village();
        Workplace quarry = QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        QuarryTests.GiveItRock(world, quarry, 4);
        return (world, Seated(world, quarry));
    }

    private static (SimWorld World, Workplace At) ASmithy(Goods tool, bool warm = true)
    {
        SimWorld world = Village();
        Workplace smithy = Seated(world, ToolsTests.RaiseASmithy(world));
        smithy.ForgeGood = tool;
        if (warm)
        {
            ToolsTests.KeepTheVillageWarmAndFed(world);
        }

        return (world, smithy);
    }

    /// <summary>A staffed farm in autumn with every tile of its ground ripe.</summary>
    private static (SimWorld World, Workplace At) ARipeFarm()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, reach: 3);
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        SetItsGround(world, farm, Terrain.Ripe);
        return (world, Seated(world, farm));
    }

    private static void SetItsGround(SimWorld world, Workplace at, Terrain terrain)
    {
        foreach (int index in world.Zones.WorkGroundOf(at.Id).ToArray())
        {
            SetTile(world, at, world.Zones.PositionOf(index), terrain);
        }
    }

    /// <summary>One tile's terrain, and on ripe ground or a tree in fruit the crop that building grows.</summary>
    private static void SetTile(SimWorld world, Workplace at, GridPos tile, Terrain terrain)
    {
        world.SetTerrain(tile, terrain);
        if (SimWorld.IsReapable(terrain))
        {
            world.Map.SetCrop(tile, (byte)at.Grows);
        }
    }

    private static void EraseItsGround(SimWorld world, Workplace at)
    {
        foreach (int index in world.Zones.WorkGroundOf(at.Id).ToArray())
        {
            world.EraseWorkGround(at, world.Zones.PositionOf(index));
        }

        Assert.Equal(0, world.Zones.WorkGroundTiles(at.Id));
    }

    private static void TakeAll(SimWorld world, Goods goods)
    {
        foreach (Household household in world.Households)
        {
            household.Stockpile.TakeAll(goods);
        }

        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.TakeAll(goods);
        }
    }

    /// <summary>One tile of its ground ripe or in fruit with water all round it, and the rest bare: a harvest no hand can walk to.</summary>
    private static void CutOffOneTile(SimWorld world, Workplace at, Terrain standing)
    {
        SetItsGround(world, at, Terrain.Field);
        GridPos far = world.Zones.WorkGroundOf(at.Id).Select(world.Zones.PositionOf)
            .MaxBy(p => Math.Max(Math.Abs(p.X - at.Tile.X), Math.Abs(p.Y - at.Tile.Y)));
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                SetTile(world, at, new GridPos(far.X + dx, far.Y + dy), dx == 0 && dy == 0 ? standing : Terrain.Water);
            }
        }

        Assert.False(world.TravelCost.CanReach(at.Tile, far));
    }

    /// <summary>
    /// No firewood in any store and a heap of it on the ground, on its way in: the winter is covered, and the oven has nothing to
    /// light with.
    /// </summary>
    private static void EmptyTheWoodpiles(SimWorld world)
    {
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.TakeAll(Goods.Firewood);
        }

        world.SetDown(world.Map.FoundingSite, Goods.Firewood, 2_000);
        Assert.Equal(0, LabourQuota.FirewoodShortfall(world));
    }

    private static StoreBuilding Warehouse(SimWorld world) => world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse);

    private static StoreBuilding StoreTaking(SimWorld world, Goods goods) =>
        world.StoreBuildings.First(s => s.Kind != StoreKind.Market && s.Accepts(goods));
}

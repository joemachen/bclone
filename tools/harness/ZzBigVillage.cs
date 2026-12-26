using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1399's MEASUREMENT — a village of 50 to 300 people, posed, run on for years, saved and timed (`specs/big-village.md`).
// Kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit;
// `tools/harness/big_village.sh` does both.
//
//   Pose: ZZ_OUT=<folder> ZZ_PEOPLE=100 [ZZ_YEAR=20] [ZZ_SEED=big village]   writes big-<people>-y<year>-{summer,winter}.save
//         ZZ_START=<percent it is founded at>, ZZ_WITHOUT=food|land|both (the steward held back), ZZ_LOG=<a file written as it runs>
//   Time: ZZ_SAVES=<folder or ;-list of .save> [ZZ_TICKS=960]              one ZZT line a save, one ZZS line a system
//
// Only ever writes where ZZ_OUT says. Nothing here reads a clock but the timings, so the same pose gives the same hash.
public sealed class ZzBigVillage
{
    private readonly ITestOutputHelper _o;

    public ZzBigVillage(ITestOutputHelper o) => _o = o;

    /// <summary>To the test's output, and as it happens to ZZ_LOG: xUnit shows nothing until a run ends, and a long one is minutes.</summary>
    private void Say(string line)
    {
        _o.WriteLine(line);
        if (Env("ZZ_LOG", string.Empty) is { Length: > 0 } log)
        {
            File.AppendAllText(log, line + Environment.NewLine);
        }
    }

    private static string Env(string name, string otherwise) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } said ? said : otherwise;

    private static int EnvInt(string name, int otherwise) => int.Parse(Env(name, otherwise.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

    // ---------------------------------------------------------------
    //  The pose
    // ---------------------------------------------------------------

    [Fact]
    public void Pose()
    {
        string folder = Env("ZZ_OUT", string.Empty);
        Assert.True(folder.Length > 0, "ZZ_OUT is the folder the saves go to.");
        Directory.CreateDirectory(folder);
        int people = EnvInt("ZZ_PEOPLE", 100);
        int lastYear = EnvInt("ZZ_YEAR", 20);

        SimConfig shipped = ShippedConfig.Load();
        NewGameSettings settings = NewGame.Defaults(shipped, Env("ZZ_SEED", "big village")) with { VillageName = $"Big village {people}" };
        SimConfig config = NewGame.Apply(shipped, settings);
        string code = NewGame.ShareCode(shipped, settings);
        SimWorld world = SimWorld.Create(config, NullLogger());
        List<Timed> timed = SimFactory.CreatePhase0Systems().Select(s => new Timed(s)).ToList();
        var loop = new SimLoop(world, timed);
        var watch = Stopwatch.StartNew();

        Teach(world);
        SetTheLimits(world, people);
        List<GridPos> wards = Wards(world, people);
        ClearTheWoodRound(world, wards);
        RaiseTheBuildings(world, wards, people);
        GiveTheGround(world);
        PaintTheWards(world, wards);
        int band = 0;
        SettleUpTo(world, people * EnvInt("ZZ_START", people <= 50 ? 28 : 55) / 100, ref band);
        FillTheStores(world);
        SetTheTrades(world, people);
        Say($"ZZB posed people {world.Population} homes {Homes(world)} in {watch.ElapsedMilliseconds} ms hash {StateHash.Compute(world)}");
        Describe(world, "posed");

        int perYear = config.TicksPerYear;
        int perSeason = config.TicksPerSeason;
        ulong summer = ((ulong)(lastYear - 1) * (ulong)perYear) + (ulong)perSeason + (ulong)(perSeason / 3);
        ulong winter = ((ulong)(lastYear - 1) * (ulong)perYear) + (3UL * (ulong)perSeason) + (ulong)(perSeason / 3);
        while (world.Tick <= winter)
        {
            if (world.Tick % (ulong)perSeason == 0UL)
            {
                // ZZ_WITHOUT=food, land or both: the steward's hand held back, to see what stops a village growing.
                string without = Env("ZZ_WITHOUT", string.Empty);
                if (without is not ("food" or "both"))
                {
                    FillTheStores(world);
                }

                PaintWhatIsNew(world, land: without is not ("land" or "both"));
                RaiseWhatIsLearnedLater(world, wards);
                SetTheTrades(world, people);
                if (world.Tick % (ulong)perYear == 0UL)
                {
                    // It starts at ZZ_START percent and grows on its own; families come in for what is short in the last two years.
                    int year = (int)(world.Tick / (ulong)perYear) + 1;
                    if (year >= lastYear - 1 && without.Length == 0)
                    {
                        SettleUpTo(world, people, ref band);
                    }

                    if (year % 5 == 0 || year == lastYear)
                    {
                        Describe(world, $"year {year}");
                        Say($"ZZB {watch.ElapsedMilliseconds / 1000} s so far; since the last line: "
                            + string.Join(", ", timed.OrderByDescending(s => s.Total).Take(4).Select(s => $"{s.Name} {s.Total / 1000:F1} s, worst {s.Worst:F0} ms")));
                        timed.ForEach(s => s.Forget());
                    }
                }
            }

            if (world.Tick == summer)
            {
                Save(loop, code, Path.Combine(folder, $"big-{people}-y{lastYear}-summer.save"));
            }

            if (world.Tick == winter)
            {
                Save(loop, code, Path.Combine(folder, $"big-{people}-y{lastYear}-winter.save"));
            }

            loop.StepOnce();
        }

        Describe(world, "end");
        Say($"ZZB done people {world.Population} of {people} in {watch.ElapsedMilliseconds} ms hash {StateHash.Compute(world)}");
    }

    private static ISimLogger NullLogger() => new InMemoryLogSink();

    private void Save(SimLoop loop, string code, string path)
    {
        SaveFile.Write(path, SaveGame.Capture(loop, "0.0.1", "2026-12-26 00:00", code));
        Say($"ZZB saved {Path.GetFileName(path)} {loop.World.Clock.SeasonAndYear()} people {loop.World.Population} "
            + $"kb {new FileInfo(path).Length / 1024} hash {StateHash.Compute(loop.World)}");
    }

    /// <summary>What a village this size has learned, so every building may be marked through its own door.</summary>
    private static void Teach(SimWorld world)
    {
        SimConfig config = world.Config;
        world.StoneEverDug = Math.Max(world.StoneEverDug, config.QuarryUnlockStone);
        world.IronEverDug = Math.Max(world.IronEverDug, config.SmithyUnlockIron);
        world.IronToolsEverForged = Math.Max(world.IronToolsEverForged, config.MineUnlockIronTools);
        world.WheatEverReaped = Math.Max(world.WheatEverReaped, config.MillUnlockWheat);
        world.LeatherEverHeld = Math.Max(world.LeatherEverHeld, config.TailorUnlockLeather);
        world.OrchardLearned = world.CreameryLearned = world.SmokehouseLearned = world.HotMealLearned = true;
        world.SawpitLearned = world.MasonsYardLearned = world.KilnLearned = true;
        world.BarleyLearned = world.RyeLearned = world.GardenLearned = true;
        world.WorkshopLearned = world.SchoolLearned = world.MarketStallLearned = true;
        world.CottageLearned = world.ManorLearned = world.FountainLearned = true;
        world.SaidTheFoundersAreGone = true;
        world.FirstIllnessTick ??= 0UL;
        world.FirstOutbreakTick ??= 0UL;
        world.FoundersHealerId = 0;
    }

    /// <summary>The limits scale with the people past Joe's hundred, as a player raises them.</summary>
    private static void SetTheLimits(SimWorld world, int people)
    {
        IReadOnlyDictionary<string, int> limits = world.Config.StartingStockLimits;
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            if (limits.TryGetValue(world.GoodsCatalog[id].Name, out int limit))
            {
                world.SetStockLimit((Goods)id, Math.Max(limit, limit * people / 100));
            }
        }
    }

    /// <summary>
    /// How many each trade is given: Joe's Larkspur, 111 people, scaled by the people, and never more than the seats there are.
    /// A village left to choose for itself staffs hardly any of the later trades, and nobody plays one that way.
    /// </summary>
    private static readonly (JobKind Trade, int Asked)[] Larkspur =
    {
        (JobKind.Forager, 3), (JobKind.Forester, 2), (JobKind.Woodcutter, 2), (JobKind.Marketer, 3), (JobKind.Builder, 7), (JobKind.Farmer, 9),
        (JobKind.Fisher, 4), (JobKind.Hunter, 2), (JobKind.Smith, 1), (JobKind.Quarrier, 1), (JobKind.Miner, 2), (JobKind.Miller, 1),
        (JobKind.Baker, 1), (JobKind.Herdsman, 2), (JobKind.Merchant, 1), (JobKind.Tailor, 1), (JobKind.Carpenter, 1), (JobKind.Teacher, 2),
        (JobKind.Brewer, 1), (JobKind.TavernKeeper, 1), (JobKind.Groundskeeper, 1), (JobKind.Herbalist, 2), (JobKind.Beekeeper, 1),
        (JobKind.DairyHand, 1), (JobKind.Smoker, 2), (JobKind.Sawyer, 1), (JobKind.Mason, 1), (JobKind.ClayDigger, 1), (JobKind.Potter, 1),
    };

    private static void SetTheTrades(SimWorld world, int people)
    {
        foreach ((JobKind trade, int asked) in Larkspur)
        {
            int seats = world.Workplaces.Where(w => !w.IsSite && w.Kind == trade).Sum(w => w.Capacity);
            int wanted = Math.Max(1, (int)Math.Round(asked * people / 111d, MidpointRounding.AwayFromZero));
            world.SetJobLimit(trade, trade == JobKind.Builder ? wanted : Math.Min(seats, wanted));
        }
    }

    /// <summary>One neighbourhood for about twenty-five people, wound out from the founding ground.</summary>
    private static List<GridPos> Wards(SimWorld world, int people)
    {
        int wanted = Math.Max(2, (people + 24) / 25);
        var wards = new List<GridPos>();
        GridPos middle = world.Map.FoundingSite;
        for (int radius = 0; radius < world.Map.Width && wards.Count < wanted; radius++)
        {
            foreach (GridPos tile in Ring(middle, radius))
            {
                if (wards.Count < wanted && OpenGroundRound(world, tile, 4) >= 60
                    && wards.All(w => Math.Abs(w.X - tile.X) >= 11 || Math.Abs(w.Y - tile.Y) >= 11))
                {
                    wards.Add(tile);
                }
            }
        }

        return wards;
    }

    private static int OpenGroundRound(SimWorld world, GridPos middle, int reach)
    {
        int open = 0;
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                var tile = new GridPos(middle.X + dx, middle.Y + dy);
                if (world.Map.Contains(tile) && !world.TooSteepToBuild(tile) && !TerrainRules.IsSeam(world.Map.TerrainAt(tile))
                    && world.Map.TerrainAt(tile) != Terrain.Water && world.TravelCost.CanReach(world.Map.FoundingSite, tile))
                {
                    open++;
                }
            }
        }

        return open;
    }

    private static IEnumerable<GridPos> Ring(GridPos middle, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == radius)
                {
                    yield return new GridPos(middle.X + dx, middle.Y + dy);
                }
            }
        }
    }

    private static void ClearTheWoodRound(SimWorld world, List<GridPos> wards)
    {
        foreach (GridPos ward in wards)
        {
            for (int radius = 0; radius <= 6; radius++)
            {
                foreach (GridPos tile in Ring(ward, radius))
                {
                    if (world.Map.Contains(tile) && world.Map.TerrainAt(tile) is Terrain.Forest or Terrain.Sapling)
                    {
                        world.SetTerrain(tile, Terrain.Grass);
                    }
                }
            }
        }
    }

    // ---------------------------------------------------------------
    //  The buildings: counts from Joe's saves, for each hundred and ten people
    // ---------------------------------------------------------------

    private readonly List<string> _refused = new();

    private void RaiseTheBuildings(SimWorld world, List<GridPos> wards, int people)
    {
        int Of(double inAHundredAndTen, int atLeast = 1) =>
            Math.Max(atLeast, (int)Math.Round(inAHundredAndTen * people / 110d, MidpointRounding.AwayFromZero));

        // The hall first: the barn and the trading post wait for it. Then what stands by water or a seam, then the rest.
        Raise(world, BuildingKind.TownHall, 1, wards);
        Raise(world, BuildingKind.BuilderHut, Of(2), wards);
        Raise(world, BuildingKind.FishingHut, Of(1.5), wards);
        Raise(world, BuildingKind.TradingPost, 1, wards);
        Raise(world, BuildingKind.ClayPit, 1, wards);
        Raise(world, BuildingKind.Quarry, 1, wards);
        Raise(world, BuildingKind.Mine, 1, wards);
        Raise(world, BuildingKind.Granary, Of(6, 2), wards);
        Raise(world, BuildingKind.Warehouse, Of(2), wards);
        Raise(world, BuildingKind.Pile, Of(3, 2), wards);
        Raise(world, BuildingKind.Market, Of(1), wards);
        Raise(world, BuildingKind.MarketStall, Of(2), wards);
        Raise(world, BuildingKind.Well, Of(6, 2), wards);
        Raise(world, BuildingKind.WoodcutterHut, Of(1.5), wards);
        Raise(world, BuildingKind.ForesterHut, Of(1.5), wards, outskirts: true);
        Raise(world, BuildingKind.GathererHut, Of(1.5), wards, outskirts: true);
        Raise(world, BuildingKind.HunterLodge, Of(1), wards, outskirts: true);
        Raise(world, BuildingKind.Farmhouse, Of(2.5), wards, outskirts: true);
        Raise(world, BuildingKind.Barn, Of(2), wards, outskirts: true);
        Raise(world, BuildingKind.Orchard, Of(1), wards, outskirts: true);
        Raise(world, BuildingKind.Apiary, Of(1), wards, outskirts: true);
        foreach (BuildingKind one in new[]
        {
            BuildingKind.Smithy, BuildingKind.Mill, BuildingKind.Bakery, BuildingKind.TailorShop, BuildingKind.Workshop, BuildingKind.Brewery,
            BuildingKind.Tavern, BuildingKind.School, BuildingKind.HerbalistsHut, BuildingKind.Infirmary,
            BuildingKind.Creamery, BuildingKind.Smokehouse, BuildingKind.Sawpit, BuildingKind.MasonsYard, BuildingKind.Kiln,
        })
        {
            // A second of each trade past two hundred people, as a player builds when the first cannot keep up.
            Raise(world, one, people >= 200 ? 2 : 1, wards);
        }

        Raise(world, BuildingKind.Fountain, 1, wards);
    }

    /// <summary>Marks <paramref name="count"/> of a kind on open ground, turn about round the wards, and completes each.</summary>
    private void Raise(SimWorld world, BuildingKind kind, int count, List<GridPos> wards, bool outskirts = false)
    {
        BuildingRow row = world.BuildingsCatalog[kind]!;
        bool byWater = row.MustTouch is not null || row.MustBeNear is not null;
        for (int i = 0; i < count; i++)
        {
            GridPos? at = null;
            var whys = new Dictionary<string, int>();
            for (int spacing = byWater ? 0 : 1; spacing >= 0 && at is null; spacing--)
            {
                GridPos middle = byWater ? world.Map.FoundingSite : wards[(((int)kind * 7) + i) % wards.Count];
                for (int radius = outskirts ? 7 : 1; radius < (byWater ? 70 : 34) && at is null; radius++)
                {
                    foreach (GridPos tile in Ring(middle, radius))
                    {
                        if (!IsOpen(world, tile, row, spacing))
                        {
                            continue;
                        }

                        PlacementVerdict may = world.CanBuildAt(kind, tile);
                        if (may.Allowed)
                        {
                            at = tile;
                            break;
                        }

                        whys[may.Reason] = whys.GetValueOrDefault(may.Reason) + 1;
                    }
                }
            }

            if (at is not GridPos where || !world.Mark(kind, where).Allowed)
            {
                _refused.Add($"{kind}: {(whys.Count == 0 ? "no open ground" : whys.MaxBy(w => w.Value).Key)}");
                return;
            }

            // A stockpile costs nothing and stands the moment it is marked: there is no site to finish.
            if (world.Workplaces.LastOrDefault(w => w.Construction?.Kind == kind && !w.Construction.Demolishing) is Workplace site)
            {
                Finish(world, site);
            }
        }
    }

    private static void Finish(SimWorld world, Workplace site)
    {
        BuildFixtures.StockTheSite(site);
        for (int t = 0; t <= site.Construction!.Recipe.WorkTicks; t++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
    }

    /// <summary>Clear ground for the building's own tiles, and nothing standing within <paramref name="spacing"/> of them.</summary>
    private static bool IsOpen(SimWorld world, GridPos tile, BuildingRow row, int spacing)
    {
        int reach = Math.Max(row.ExtentWidth, row.ExtentHeight);
        for (int dy = -spacing; dy < reach + spacing; dy++)
        {
            for (int dx = -spacing; dx < reach + spacing; dx++)
            {
                var near = new GridPos(tile.X + dx, tile.Y + dy);
                if (!world.Map.Contains(near) || world.SomethingStandsAt(near))
                {
                    return false;
                }

                if (dx >= 0 && dy >= 0 && dx < reach && dy < reach && row.MustTouch is null && world.HasSomethingToHarvest(near))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // ---------------------------------------------------------------
    //  The ground: fields, pasture, woods, faces, and the homes' own paint
    // ---------------------------------------------------------------

    private void GiveTheGround(SimWorld world)
    {
        foreach (Workplace place in world.Workplaces.Where(w => !w.IsSite).ToList())
        {
            int tiles = place.Kind switch
            {
                JobKind.Farmer => 36,
                JobKind.Forester => 90,
                JobKind.Herdsman => 48,
                JobKind.Quarrier or JobKind.Miner => 14,
                _ => 0,
            };
            for (int radius = 1; radius < 14 && tiles > 0; radius++)
            {
                foreach (GridPos tile in Ring(place.Tile, radius))
                {
                    if (tiles > 0 && world.Map.Contains(tile) && Suits(world, place.Kind, tile) && world.PaintWorkGround(place, tile).Allowed)
                    {
                        tiles--;
                    }
                }
            }

            if (place.Kind == JobKind.Herdsman)
            {
                place.HerdHead = 8;
            }
        }
    }

    private static bool Suits(SimWorld world, JobKind kind, GridPos tile) => kind switch
    {
        JobKind.Forester => world.Map.TerrainAt(tile) is Terrain.Forest or Terrain.Sapling,
        JobKind.Quarrier or JobKind.Miner => true,
        _ => world.Map.TerrainAt(tile) is Terrain.Grass && !world.SomethingStandsAt(tile),
    };

    private static void PaintTheWards(SimWorld world, List<GridPos> wards)
    {
        foreach (GridPos ward in wards)
        {
            PaintHomesRound(world, ward, 6);
        }
    }

    private static void PaintHomesRound(SimWorld world, GridPos middle, int reach)
    {
        for (int radius = 0; radius <= reach; radius++)
        {
            foreach (GridPos tile in Ring(middle, radius))
            {
                if (world.Map.Contains(tile) && world.CanPaintResidential(tile).Allowed && world.Zones.WorkGroundOwner(tile) == 0
                    && !TerrainRules.IsSeam(world.Map.TerrainAt(tile)))
                {
                    world.PaintResidential(tile);
                }
            }
        }
    }

    /// <summary>A cemetery is learned at the first death, so it is raised in the years and not at the pose; a chapel and a large one at the burials.</summary>
    private void RaiseWhatIsLearnedLater(SimWorld world, List<GridPos> wards)
    {
        foreach (BuildingKind later in new[] { BuildingKind.Library, BuildingKind.CemeterySmall, BuildingKind.Chapel, BuildingKind.CemeteryLarge })
        {
            // The library waits on somebody who can write, which is not among its locks.
            if (_raisedLater.Contains(later) || !world.IsUnlocked(later) || (later == BuildingKind.Library && !world.HasLiteracy))
            {
                continue;
            }

            _raisedLater.Add(later);
            Raise(world, later, 1, wards, outskirts: later is BuildingKind.CemeterySmall or BuildingKind.CemeteryLarge);
        }
    }

    private readonly HashSet<BuildingKind> _raisedLater = new();

    /// <summary>The next <paramref name="tiles"/> tiles outward from the middle that can be lived on and walked to.</summary>
    private static void PaintMore(SimWorld world, int tiles)
    {
        for (int radius = 0; radius < 60 && tiles > 0; radius++)
        {
            foreach (GridPos tile in Ring(world.Map.FoundingSite, radius))
            {
                if (tiles > 0 && world.Map.Contains(tile) && !world.Zones.IsResidential(tile) && world.CanPaintResidential(tile).Allowed
                    && world.Zones.WorkGroundOwner(tile) == 0 && !world.SomethingStandsAt(tile)
                    && !TerrainRules.IsSeam(world.Map.TerrainAt(tile)) && world.TravelCost.CanReach(world.Map.FoundingSite, tile))
                {
                    world.PaintResidential(tile);
                    tiles--;
                }
            }
        }
    }

    /// <summary>What a player does each season: paint more land when the families ask for it, and lay gravel on the busiest paths.</summary>
    private static void PaintWhatIsNew(SimWorld world, bool land)
    {
        if (land && world.NeedsMoreResidentialLand)
        {
            PaintMore(world, 120);
        }

        int laid = 0;
        for (int y = 0; y < world.Map.Height && laid < 12; y++)
        {
            for (int x = 0; x < world.Map.Width && laid < 12; x++)
            {
                var tile = new GridPos(x, y);
                if (world.Paths.PavedAt(tile) == 0 && world.Paths.ClassAt(tile) >= 2 && world.WhyNotPaved(tile, PathWear.Gravel) is null)
                {
                    world.Paths.Pave(tile, PathWear.Gravel);
                    laid++;
                }
            }
        }
    }

    // ---------------------------------------------------------------
    //  The people
    // ---------------------------------------------------------------

    /// <summary>
    /// Families of four at most, through the door the nomads settle by (`SimWorld.Settle`, private, called by name so a
    /// new field on a villager reaches this too), each given a finished house where the game's own chooser puts it.
    /// </summary>
    private void SettleUpTo(SimWorld world, int people, ref int band)
    {
        MethodInfo settle = Private("Settle");
        MethodInfo firstName = Private("NomadNameFor");
        MethodInfo surname = Private("NomadSurnameFor");
        int stopAt = 200;
        while (world.Population < people && stopAt-- > 0)
        {
            var taken = new HashSet<string>();
            var family = new NomadFamily { Surname = (string)surname.Invoke(world, new object[] { 500_000 + band, 0, new HashSet<string>() })! };
            int key = 5_000_000 + (band * 16);

            // One family in four is an old couple, so the ages come out near Joe's: a fifth old, a quarter to a third children.
            bool old = band % 4 == 3;
            int size = Math.Min(people - world.Population, old ? 2 : 3 + (band % 2));
            for (int m = 0; m < size; m++)
            {
                bool adult = m < 2;
                int age = !adult ? NameHash.NomadAge(world.Seed, key + m, 1, 11)
                    : old ? NameHash.NomadAge(world.Seed, key + m, 52, 60)
                    : NameHash.NomadAge(world.Seed, key + m, 18, 44);
                family.People.Add(new NomadPerson
                {
                    Name = (string)firstName.Invoke(world, new object[] { key + m, taken })!,
                    AgeYears = age,
                    Adult = adult,
                    LifespanYears = Math.Max(age + 2, NameHash.NomadLifespan(world.Seed, key + m, world.Config.LifespanYearsBase, world.Config.LifespanYearsVariance)),
                    Rhythm = world.Config.SeededRhythm ? NameHash.NomadRhythm(world.Seed, key + m, world.Config.TicksPerDay) : 0,
                    TradeSkillId = 0,
                });
            }

            var arriving = new NomadBand();
            arriving.Families.Add(family);
            settle.Invoke(world, new object[] { arriving, false });
            band++;
            House(world, world.Households[^1]);
        }
    }

    private static MethodInfo Private(string name) =>
        typeof(SimWorld).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException($"SimWorld.{name} has gone.");

    private void House(SimWorld world, Household family)
    {
        HomeSite site;
        try
        {
            site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
        }
        catch (Household.NoRoomToBuildException)
        {
            PaintMore(world, 240);
            try
            {
                site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
            }
            catch (Household.NoRoomToBuildException nowhere)
            {
                _refused.Add($"a home: {nowhere.Message}");
                return;
            }
        }

        world.HomesBuiltAs = family.Id % 4 == 0 ? BuildingKind.Manor : family.Id % 4 == 1 ? BuildingKind.Home : BuildingKind.Cottage;
        world.MarkHome(family.Id, site);
        world.HomesBuiltAs = BuildingKind.Home;
        if (world.Workplaces.LastOrDefault(w => w.Construction?.ForHouseholdId == family.Id) is Workplace marked)
        {
            Finish(world, marked);
        }
    }

    /// <summary>The steward: every store topped up towards the village's limits, so nobody starves for want of a player.</summary>
    private static void FillTheStores(SimWorld world)
    {
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            int missing = (world.StockLimits.For(goods) ?? 0) - world.InStores(goods);
            for (int s = 0; s < world.StoreBuildings.Count && missing > 0; s++)
            {
                StoreBuilding store = world.StoreBuildings[s];
                if (store.IsStorage && store.Accepts(goods))
                {
                    int put = Math.Min(missing, store.RoomFor(goods));
                    store.Store.Receive(goods, put);
                    missing -= put;
                }
            }
        }
    }

    private static int Homes(SimWorld world) => world.Households.Count(h => h.HasHome && h.MemberIds.Count > 0);

    private void Describe(SimWorld world, string when)
    {
        List<Villager> living = world.Villagers.Where(v => v.Alive).ToList();
        int trodden = 0;
        for (int y = 0; y < world.Map.Height; y++)
        {
            for (int x = 0; x < world.Map.Width; x++)
            {
                trodden += world.Paths.ClassAt(new GridPos(x, y)) > 0 ? 1 : 0;
            }
        }

        Say($"ZZB {when}: people {living.Count} (ever {world.Villagers.Count}) child {living.Count(v => v.LifeStage == LifeStage.Child)} "
            + $"adult {living.Count(v => v.LifeStage == LifeStage.Adult)} elder {living.Count(v => v.LifeStage == LifeStage.Elder)} "
            + $"homes {Homes(world)} roofless {world.Households.Count(h => !h.HasHome && living.Any(v => v.HouseholdId == h.Id))} empty {world.Households.Count(h => h.HasHome && !living.Any(v => v.HouseholdId == h.Id))} "
            + $"workplaces {world.Workplaces.Count(w => !w.IsSite)} sites {world.Workplaces.Count(w => w.IsSite)} stores {world.StoreBuildings.Count} "
            + $"working {living.Count(v => v.WorkplaceId != 0)} paths {trodden} paved {world.Paths.PavedTiles} "
            + $"home_paint {world.Zones.WholeResidentialTiles.Count} harvest_paint {world.Zones.HarvestTiles} food {world.FoodInGranaries()} logs {world.InStores(Goods.Logs)} firewood {world.InStores(Goods.Firewood)}");
        if (_refused.Count > 0)
        {
            Say($"ZZB refused: {string.Join(" | ", _refused.Distinct())}");
            _refused.Clear();
        }
    }

    // ---------------------------------------------------------------
    //  The timings, without a window
    // ---------------------------------------------------------------

    [Fact]
    public void Time()
    {
        string asked = Env("ZZ_SAVES", string.Empty);
        Assert.True(asked.Length > 0, "ZZ_SAVES is a folder of saves, or a list of them.");
        string[] saves = Directory.Exists(asked)
            ? Directory.GetFiles(asked, "*.save").OrderBy(p => p, StringComparer.Ordinal).ToArray()
            : asked.Split(';', StringSplitOptions.RemoveEmptyEntries);
        int ticks = EnvInt("ZZ_TICKS", 960);
        SimConfig shipped = ShippedConfig.Load();
        // Four villages are run and thrown away first: a process that has just started is still compiling the sim, and after one the
        // same save still read half as slow again timed first as timed last.
        for (int i = 0; i < 4; i++)
        {
            TimeOne(saves[i % saves.Length], shipped, Math.Max(ticks, 480), counted: false);
        }

        foreach (string save in saves)
        {
            TimeOne(save, shipped, ticks, counted: true);
        }
    }

    private void TimeOne(string path, SimConfig shipped, int ticks, bool counted)
    {
        // Twice, and the second counted: the first pays for compiling the readers.
        SaveFile.Open(path, shipped);
        var open = Stopwatch.StartNew();
        SaveOpened opened = SaveFile.Open(path, shipped);
        open.Stop();
        Assert.True(opened.Loop is not null, $"{path}: {opened.Refusal} {opened.Detail}");
        SimWorld world = opened.Loop!.World;

        // The very systems the game runs, in their order, each behind a stopwatch: nothing in the sim knows.
        List<Timed> timed = SimFactory.CreatePhase0Systems().Select(s => new Timed(s)).ToList();
        var loop = new SimLoop(world, timed);
        int warmUp = world.Config.TicksPerSeason;
        for (int t = 0; t < warmUp; t++)
        {
            loop.StepOnce();
        }

        timed.ForEach(s => s.Forget());
        int people = world.Population;
        if (counted)
        {
            Describe(world, Path.GetFileNameWithoutExtension(path));
        }

        var ms = new double[ticks];
        var bytes = new long[ticks];
        int slowest = 0;
        string slowestWhen = string.Empty;
        string slowestWhy = string.Empty;
        int gen0 = GC.CollectionCount(0);
        int gen2 = GC.CollectionCount(2);
        for (int t = 0; t < ticks; t++)
        {
            timed.ForEach(s => s.Mark());
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            loop.StepOnce();
            ms[t] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            bytes[t] = GC.GetAllocatedBytesForCurrentThread() - before;
            if (ms[t] >= ms[slowest])
            {
                slowest = t;
                slowestWhen = $"tick {world.Tick - 1} ({world.Clock.SeasonAndYear()}, day {world.Clock.DayOfSeason})";
                Timed worst = timed.OrderByDescending(s => s.SinceMark).First();
                slowestWhy = $"{worst.Name} {worst.SinceMark:F1} ms";
            }
        }

        var save = Stopwatch.StartNew();
        string scratch = Path.Combine(Path.GetTempPath(), $"zzbig-{Environment.ProcessId}.save");
        SaveFile.Write(scratch, SaveGame.Capture(loop, "0.0.1", "now", opened.Header!.ShareCode));
        save.Stop();
        long kb = new FileInfo(scratch).Length / 1024;
        File.Delete(scratch);

        if (!counted)
        {
            return;
        }

        string name = Path.GetFileNameWithoutExtension(path);
        double[] sorted = ms.OrderBy(m => m).ToArray();
        Say($"ZZT {name} people {people} ever {world.Villagers.Count} year {world.Clock.Year} ticks {ticks} "
            + $"median {At(sorted, 0.5):F2} p95 {At(sorted, 0.95):F2} p99 {At(sorted, 0.99):F2} worst {sorted[^1]:F1} mean {ms.Average():F2} "
            + $"kb_a_tick {bytes.Average() / 1024:F0} gc0 {GC.CollectionCount(0) - gen0} gc2 {GC.CollectionCount(2) - gen2} "
            + $"open_ms {open.ElapsedMilliseconds} save_ms {save.ElapsedMilliseconds} save_kb {kb} heap_mb {GC.GetTotalMemory(true) / 1048576} "
            + $"bytes {bytes.Sum()} hash {StateHash.Compute(world)}");
        Say($"ZZT {name} slowest {slowestWhen}: {slowestWhy}");
        foreach (Timed s in timed.OrderByDescending(s => s.Total).Take(6))
        {
            Say($"ZZS {name} {s.Name} mean {s.Total / ticks:F3} worst {s.Worst:F1} kb_a_tick {s.Bytes / 1024d / ticks:F1} share {100 * s.Total / ms.Sum():F0}%");
        }
    }

    private static double At(double[] sorted, double part) => sorted[Math.Min(sorted.Length - 1, (int)(part * sorted.Length))];

    /// <summary>A system behind a stopwatch and an allocation counter.</summary>
    private sealed class Timed : ISimSystem
    {
        private readonly ISimSystem _inner;

        public Timed(ISimSystem inner) => _inner = inner;

        public string Name => _inner.Name;

        public double Total { get; private set; }

        public double Worst { get; private set; }

        public double SinceMark { get; private set; }

        public long Bytes { get; private set; }

        public void Mark() => SinceMark = 0d;

        public void Forget() => (Total, Worst, Bytes) = (0d, 0d, 0L);

        public void Execute(SimWorld world)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            _inner.Execute(world);
            double ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            Bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            Total += ms;
            SinceMark += ms;
            Worst = Math.Max(Worst, ms);
        }
    }
}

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
/// W12 (`specs/gifts.md`, D1114–D1115): the second tier of unlocks — the fountain (the village finds its middle) and the Shining
/// Rock (the master's eye), each a checklist whose boxes tick once and never untick; the fountain a well and a midsummer gathering;
/// the Rock a monument whose word brings the carter and the bands.
/// </summary>
public sealed class GiftsTests
{
    private readonly ITestOutputHelper _output;

    public GiftsTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    // -----------------------------------------------------------------
    //  The rows (§5.1, §5.2)
    // -----------------------------------------------------------------

    /// <summary>⭐ Two rows of their own: the fountain a well that holds midsummer, the Rock a monument — neither civic, one each.</summary>
    [Fact]
    public void TheGiftsAreRowsOfTheirOwn()
    {
        SimConfig config = ShippedConfig.Load();
        BuildingRow fountain = config.BuildingRows.Single(b => b.Midsummer);
        BuildingRow rock = config.BuildingRows.Single(b => b.Monument);
        Assert.Equal((int)BuildingKind.Fountain, fountain.Id);
        Assert.Equal((int)BuildingKind.ShiningRock, rock.Id);
        Assert.True(fountain.DrawsWater, "draws water");
        Assert.True(fountain.Singleton, "fountain singleton");
        Assert.False(fountain.Civic, "fountain civic");
        Assert.True(rock.Singleton, "rock singleton");
        Assert.False(rock.Civic || rock.DrawsWater, "rock civic or water");
        Assert.True(rock.Seats is null or 0, "rock seats");

        var dry = config.BuildingRows.Select(b => b.Midsummer ? b with { DrawsWater = false, WalkableBorder = 0 } : b).ToList();
        SimConfigException blew = Assert.Throws<SimConfigException>(() => (config with { Buildings = dry }).Validate());
        Assert.Contains("well first", blew.Message, StringComparison.Ordinal);
    }

    /// <summary>The midsummer days are the middle third of summer — 11 to 20 of thirty — whatever the season's length.</summary>
    [Fact]
    public void MidsummerIsTheMiddleThirdOfSummer()
    {
        SimConfig thirty = Config with { DaysPerSeason = 30 };
        Assert.Equal(Enumerable.Range(11, 10), Enumerable.Range(1, 30).Where(thirty.IsMidsummerDay));
        SimConfig fifteen = Config with { DaysPerSeason = 15 };
        Assert.Equal(Enumerable.Range(6, 5), Enumerable.Range(1, 15).Where(fifteen.IsMidsummerDay));
    }

    // -----------------------------------------------------------------
    //  The fountain's boxes (§5.1)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐ The square: the hall, a market and a tavern within <c>fountain_square_tiles</c> of each other tick it; one tile short of
    /// their widest walk does not. The same village three times — measured, then a tile short, then exact.
    /// </summary>
    [Fact]
    public void TheSquareTicksWithinItsReachAndNotBeyond()
    {
        int widest = ASquare(Config).TheSquaresWidestWalk()!.Value;
        _output.WriteLine($"the square's widest walk: {widest} tiles");

        SimWorld short_ = ASquare(Config with { FountainSquareTiles = widest - 1 });
        AtTheTurn(short_);
        Assert.Equal(0, short_.FountainTicks & SimWorld.TheSquareBox);

        SimWorld exact = ASquare(Config with { FountainSquareTiles = widest });
        AtTheTurn(exact);
        Assert.Equal(SimWorld.TheSquareBox, exact.FountainTicks & SimWorld.TheSquareBox);
    }

    /// <summary>⭐⛔ A box never unticks: the hall pulled down after the square ticked, and it stays ticked.</summary>
    [Fact]
    public void ABoxNeverUnticks()
    {
        SimWorld world = ASquare(Config with { FountainSquareTiles = 100 });
        AtTheTurn(world);
        Assert.Equal(SimWorld.TheSquareBox, world.FountainTicks & SimWorld.TheSquareBox);

        PullDown(world, world.TownHall!.Tile);
        Assert.Null(world.TownHall);
        Assert.Null(world.TheSquaresWidestWalk());
        AtTheTurn(world, seasons: 2);
        Assert.Equal(SimWorld.TheSquareBox, world.FountainTicks & SimWorld.TheSquareBox);
    }

    /// <summary>
    /// ⭐ A town with water: everyone housed and the town big enough, but a home with no well in reach, does not tick; the well
    /// raised, it does. One more person than live here, and the well does not tick it.
    /// </summary>
    [Fact]
    public void ATownWithWaterNeedsEveryHomeInAWellsReach()
    {
        SimWorld world = SimWorld.Create(Config);
        House(world);
        int people = world.Population;
        SimWorld bigger = SimWorld.Create(Config with { FountainTownPeople = people + 1 });
        House(bigger);
        SimWorld town = SimWorld.Create(Config with { FountainTownPeople = people });
        House(town);

        AtTheTurn(town);
        Assert.True(town.HomesWithoutWater() > 0, "The premise: no well, so the homes have none in reach.");
        Assert.Equal(0, town.FountainTicks & SimWorld.ATownWithWaterBox);
        Assert.Contains("no well in reach", TechTree.BoxOf(town, TechCondition.TownWithWater).Says, StringComparison.Ordinal);

        Raise(town, BuildingKind.Well);
        Raise(bigger, BuildingKind.Well);
        Assert.Equal(0, town.HomesWithoutWater());
        AtTheTurn(town, seasons: 2);
        AtTheTurn(bigger, seasons: 2);
        Assert.Equal(SimWorld.ATownWithWaterBox, town.FountainTicks & SimWorld.ATownWithWaterBox);
        Assert.Equal(0, bigger.FountainTicks & SimWorld.ATownWithWaterBox);
    }

    /// <summary>
    /// ⭐⭐ The fountain is given the turn its last box ticks, said once; marked, its materials are free and its work owed; raised, it
    /// is a well and the village's middle. Before, it is refused and says why.
    /// </summary>
    [Fact]
    public void TheFountainIsGivenAtTheLastBoxAndIsAWell()
    {
        SimWorld world = SimWorld.Create(Config);
        Assert.False(world.IsUnlocked(BuildingKind.Fountain));
        Assert.Contains("finds its middle", world.WhyNotYet(BuildingKind.Fountain)!, StringComparison.Ordinal);

        world.FountainTicks = SimWorld.TheSquareBox;
        AtTheTurn(world);
        Assert.False(world.FountainLearned, "One box of two gave the fountain.");

        world.FountainTicks = SimWorld.EveryBox;
        AtTheTurn(world, seasons: 2);
        Assert.True(world.FountainLearned);
        Assert.True(world.AFreeFountainIsOwed);
        Assert.True(world.IsUnlocked(BuildingKind.Fountain));
        AtTheTurn(world, seasons: 3);
        Assert.Single(world.Moments, m => m.Title == "The village has found its middle");

        GridPos at = Buildable(world, BuildingKind.Fountain);
        Assert.True(world.Mark(BuildingKind.Fountain, at).Allowed);
        Assert.False(world.AFreeFountainIsOwed);
        Workplace site = world.Workplaces.Last(w => w.IsSite && w.Construction!.Kind == BuildingKind.Fountain);
        Assert.Equal(0, site.Construction!.Recipe.TotalMaterials);
        Assert.True(site.Construction.Recipe.WorkTicks > 0, "The gift covered the work as well as the stone.");
        Finish(world, site);

        Well fountain = Assert.Single(world.Wells);
        Assert.Same(fountain, world.TheFountain);
        Assert.Equal(BuildingKind.Fountain, world.WhatStandsAt(fountain.Tile));
        Assert.Same(fountain, world.NearestWell(fountain.Tile, out _));
    }

    // -----------------------------------------------------------------
    //  The Shining Rock (§5.2)
    // -----------------------------------------------------------------

    /// <summary>⭐ Iron out of the ground is counted by hand and at the mine; the smithy's hand count moves only by hand.</summary>
    [Fact]
    public void IronIsCountedByHandAndAtTheMine()
    {
        SimWorld world = SimWorld.Create(Config);
        world.NoteIronDug(5, world.Villagers[0]);
        Assert.Equal(5, world.IronEverMined);
        Assert.Equal(0, world.IronEverDug);

        GridPos seam = MineTests.TheNearestReachable(world, Terrain.IronDeposit);
        int dugBefore = world.IronEverDug;
        (Goods got, int amount) = world.Harvest(seam);
        Assert.Equal(Goods.Iron, got);
        Assert.Equal(dugBefore + amount, world.IronEverDug);
        Assert.Equal(5 + amount, world.IronEverMined);
    }

    /// <summary>
    /// ⭐⭐ With the iron and the hall ticked, a journeyman's dig strikes nothing and a master's dig strikes the Rock, named; without
    /// the hall's box a master strikes nothing.
    /// </summary>
    [Fact]
    public void OnlyAMastersDigStrikesTheRock()
    {
        SimWorld world = SimWorld.Create(Config);
        SkillRow mining = world.SkillGrownBy(JobKind.Miner)!;
        Villager journeyman = world.Villagers[0];
        Villager master = world.Villagers.First(v => v != journeyman && v.CanWork);
        journeyman.ProgressIn(mining.Id).Work = world.Config.MasteryWorkFor(mining) - 1;
        SkillProgress mastered = master.ProgressIn(mining.Id);
        mastered.Work = world.Config.MasteryWorkFor(mining);
        mastered.Mastered = true;

        world.ShiningRockTicks = SimWorld.TheIronBox;
        world.NoteIronDug(5, master);
        Assert.False(world.ShiningRockFound, "A master struck the Rock without the hall's box.");

        world.ShiningRockTicks = SimWorld.EveryBox;
        world.NoteIronDug(5, journeyman);
        Assert.False(world.ShiningRockFound, "A journeyman struck the Rock.");
        world.NoteIronDug(5, null);
        Assert.False(world.ShiningRockFound, "Iron dug by hand struck the Rock.");

        world.Tick = 777UL;
        world.NoteIronDug(5, master);
        Assert.True(world.ShiningRockFound);
        Assert.True(world.AFreeShiningRockIsOwed);
        Assert.Equal(master.Id, world.ShiningRockFinderId);
        Assert.Equal(777UL, world.ShiningRockFoundAtTick);
        Assert.Single(world.Moments, m => m.Title.Contains(master.Name, StringComparison.Ordinal));
        Assert.Contains(master.Name, world.WhereTheMastersEyeStands(), StringComparison.Ordinal);

        world.NoteIronDug(5, master);
        Assert.Single(world.Moments, m => m.Title.Contains(master.Name, StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ The strike is at a real mine's dig — the miner's own state machine — and only a master's: the same mine, its miner a
    /// journeyman, digs a season and strikes nothing.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMasterMinerAtTheFaceStrikesTheRock(bool master)
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace mine = MineTests.RaiseAMine(world, MineTests.TheNearestReachable(world, Terrain.IronDeposit));
        MineTests.GiveItIron(world, mine, world.Config.MineTilesPerWorker);
        OnlyAMinerWorks(world);
        SkillRow mining = world.SkillGrownBy(JobKind.Miner)!;
        foreach (Villager v in world.Villagers.Where(v => v.CanWork))
        {
            SkillProgress progress = v.ProgressIn(mining.Id);
            progress.Work = master ? world.Config.MasteryWorkFor(mining) : world.Config.MasteryWorkFor(mining) / 2;
            progress.Mastered = master;
        }

        world.ShiningRockTicks = SimWorld.EveryBox;
        int minedBefore = world.IronEverMined;
        for (int tick = 0; tick < world.Config.TicksPerSeason * 2 && !world.ShiningRockFound; tick++)
        {
            loop.StepOnce();
        }

        _output.WriteLine($"mined {world.IronEverMined - minedBefore}; found {world.ShiningRockFound}");
        Assert.True(world.IronEverMined > minedBefore, "The mine dug nothing — the premise.");
        Assert.Equal(master, world.ShiningRockFound);
        if (master)
        {
            Assert.Equal(mine.Id, world.FindVillager(world.ShiningRockFinderId!.Value)!.WorkplaceId);
        }
    }

    /// <summary>
    /// ⭐ The Rock's own boxes tick at the turn: the iron out of the ground and the hall standing — each once.
    /// </summary>
    [Fact]
    public void TheRocksBoxesTickAtTheTurn()
    {
        SimWorld world = SimWorld.Create(Config);
        world.IronEverMined = world.Config.ShiningRockIron - 1;
        AtTheTurn(world);
        Assert.Equal(0, world.ShiningRockTicks);
        world.IronEverMined = world.Config.ShiningRockIron;
        AtTheTurn(world, seasons: 2);
        Assert.Equal(SimWorld.TheIronBox, world.ShiningRockTicks);

        Raise(world, BuildingKind.TownHall);
        AtTheTurn(world, seasons: 3);
        Assert.Equal(SimWorld.EveryBox, world.ShiningRockTicks);
        Assert.False(world.ShiningRockFound, "The Rock was found without a master's dig.");
    }

    /// <summary>
    /// ⭐⭐ Word on the roads: raised, the Rock is a monument; the carter hears of it at the turn; bands come at the Rock's floor while
    /// it stands and at the old floor once it is pulled down — and it is not given again.
    /// </summary>
    [Fact]
    public void TheRockIsAMonumentAndWordOfItTravels()
    {
        SimWorld world = SimWorld.Create(Config with { CarterComes = true });
        int before = world.NextKnockYearAfter(10, 0);
        world.ShiningRockFound = true;
        world.AFreeShiningRockIsOwed = true;
        world.ShiningRockFinderId = world.Villagers[0].Id;
        GridPos at = Raise(world, BuildingKind.ShiningRock);

        Monument rock = Assert.Single(world.Monuments);
        Assert.Equal(BuildingKind.ShiningRock, world.WhatStandsAt(rock.Tile));
        Assert.False(world.AFreeShiningRockIsOwed);
        Assert.Equal(before - (world.Config.NomadsYearsBetweenFloor - world.Config.NomadsRockYearsBetweenFloor), world.NextKnockYearAfter(10, 0));

        world.Tick = (ulong)world.Config.TicksPerSeason;
        world.TendTheCarter();
        Assert.NotEqual(0, (world.CarterCallsHeard | world.CarterCallsSpent) & (1 << (int)CarterCall.ShiningRock));

        PullDown(world, at);
        Assert.Empty(world.Monuments);
        Assert.Equal(before, world.NextKnockYearAfter(10, 0));
        Assert.False(world.AFreeShiningRockIsOwed, "Pulling it down gave it again.");
    }

    // -----------------------------------------------------------------
    //  Midsummer (§5.3)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ In the midsummer days adults whose homes are within reach walk to the fountain, stand there and go home — each once;
    /// children never go; outside the days nobody goes.
    /// </summary>
    [Fact]
    public void AdultsWithinReachGatherAtMidsummerOnce()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        House(world);
        // ⚠️ The founding has no child (D326's zero, as the library's): one posed, or "never a child" refuses nobody.
        Villager child = LibraryBorrowingTests.AChildIn(world, world.Households[0]);
        world.FountainLearned = true;
        Raise(world, BuildingKind.Fountain);
        Assert.NotNull(world.FountainWithinMidsummerReachOf(world.Households[0]));

        var went = new Dictionary<int, int>();
        var was = new Dictionary<int, VillagerState>();
        var stoodAt = new HashSet<Point>();
        bool aChildWent = false, outOfDays = false, stood = false, onTheBasin = false, drewOnTheBasin = false;
        int drew = 0;
        for (int tick = 0; tick < 3 * world.Config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            foreach (Villager v in world.Villagers)
            {
                if (v.State is VillagerState.WalkingToTheFountain or VillagerState.AtTheGathering)
                {
                    aChildWent |= !v.CanWork;
                }

                // Set out only in the midsummer days — they may arrive the day after the last.
                if (v.State == VillagerState.WalkingToTheFountain && was.GetValueOrDefault(v.Id) != VillagerState.WalkingToTheFountain)
                {
                    outOfDays |= world.Clock.Season != Season.Summer || !world.Config.IsMidsummerDay(world.Clock.DayOfSeason);
                }

                was[v.Id] = v.State;

                stood |= v.State == VillagerState.AtTheGathering;
                if (v.State == VillagerState.AtTheGathering)
                {
                    // ⭐ Round it, not on it (D1116): on the paved ring, each where their own turn puts them.
                    stoodAt.Add(v.Position);
                    onTheBasin |= !world.OnAWellsRing(v.Tile);
                }

                // ⭐ And water is drawn from the rim, not the middle of the basin (the fountain is the only well here).
                if (v.State == VillagerState.DrawingWater)
                {
                    drew++;
                    drewOnTheBasin |= !world.OnAWellsRing(v.Tile);
                }

                if (v.LastMidsummerDay > 0 && went.GetValueOrDefault(v.Id) != v.LastMidsummerDay)
                {
                    Assert.False(went.ContainsKey(v.Id), $"{v.Name} went to midsummer twice.");
                    went[v.Id] = v.LastMidsummerDay;
                    Assert.NotNull(world.FountainWithinMidsummerReachOf(world.HouseholdOf(v)));
                }
            }
        }

        _output.WriteLine($"{went.Count} at midsummer of {world.Villagers.Count(v => v.Alive && v.CanWork)} adults");
        Assert.True(went.Count > 0, "Nobody gathered at a fountain beside their homes.");
        Assert.True(stood, "Nobody was seen standing at the gathering.");
        Assert.False(aChildWent, "A child went to midsummer.");
        Assert.Equal(0, child.LastMidsummerDay);
        Assert.False(outOfDays, "Somebody gathered outside the midsummer days.");
        Assert.False(onTheBasin, "Somebody stood at midsummer off the fountain's paved ring.");
        Assert.True(went.Count < 2 || stoodAt.Count > 1, $"{went.Count} gathered and all stood on one spot.");
        Assert.True(drew > 0, "Nobody drew water at the fountain.");
        Assert.False(drewOnTheBasin, "Somebody drew water standing off the fountain's paved ring.");
    }

    /// <summary>
    /// ⭐ A child goes to midsummer behind a parent (`family.md §5.2`, Joe's pick 7A, D1373) — once, and only behind them; a child
    /// with no parent here never goes.
    /// </summary>
    [Fact]
    public void AChildGoesToMidsummerBehindAParent()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        House(world);
        Villager child = ChildhoodTests.AChildOf(world, world.Villagers.First(v => v.HouseholdId == world.Households[0].Id));
        Villager alone = LibraryBorrowingTests.AChildIn(world, world.Households[0]);
        world.FountainLearned = true;
        Raise(world, BuildingKind.Fountain);

        int setOut = ChildhoodTests.SetsOutOnlyBehindAParent(loop, child, VillagerState.WalkingToTheFountain, VillagerState.AtTheGathering,
            () => world.Tick < (ulong)(3 * world.Config.TicksPerSeason));
        Assert.Equal(1, setOut);
        Assert.True(child.LastMidsummerDay > 0, "The child set out and never stood at the gathering.");
        Assert.Equal(0, alone.LastMidsummerDay);
    }

    /// <summary>
    /// ⭐⭐ The fountain's square (D1116; Joe, from play: <i>"they should gather around it … a walkable border"</i>): a 2×2 basin
    /// nobody walks through, on a ring a tile wide that is open ground to a walker and taken ground to a builder — and the whole
    /// of it is the fountain to a click.
    /// </summary>
    [Fact]
    public void TheFountainsRingIsWalkedAndBuiltOnByNothing()
    {
        SimWorld world = SimWorld.Create(Config);
        world.FountainLearned = true;
        Raise(world, BuildingKind.Fountain);
        Well fountain = Assert.IsType<Well>(world.TheFountain);
        List<GridPos> basin = fountain.Basin.CoveredTiles();
        List<GridPos> ring = fountain.Footprint.CoveredTiles().Where(t => !basin.Contains(t)).ToList();
        Assert.Equal(4, basin.Count);
        Assert.Equal(12, ring.Count);

        Assert.All(basin, t => Assert.True(world.StandsOn(t), $"The basin at {t} can be walked through."));
        Assert.All(basin, t => Assert.False(world.OnAWellsRing(t)));
        Assert.All(ring, t => Assert.False(world.StandsOn(t), $"The ring at {t} is an obstacle."));
        Assert.All(ring, t => Assert.True(world.OnAWellsRing(t)));
        Assert.All(ring, t => Assert.True(world.SomethingStandsAt(t), $"The ring at {t} is free to build, site or pave on."));
        Assert.All(ring, t => Assert.Same(fountain, world.WellCovering(t)));
        Assert.All(ring, t => Assert.False(world.CanBuildAt(BuildingKind.Well, t).Allowed, $"A well could be built on the ring at {t}."));
        Assert.Equal(basin.OrderBy(t => t.Y).ThenBy(t => t.X), world.FootprintCovering(fountain.Tile).OrderBy(t => t.Y).ThenBy(t => t.X));

        // Everybody's place at it is on the ring; a plain well's is its middle, as it always was.
        Assert.All(world.Villagers, v => Assert.True(world.OnAWellsRing(world.PlaceAt(fountain, v).ToTile())));
        Assert.True(world.Villagers.Select(v => world.PlaceAt(fountain, v)).Distinct().Count() > 1);
        Raise(world, BuildingKind.Well);
        Well well = world.Wells.Single(w => w.Kind == BuildingKind.Well);
        Assert.Equal(well.Position, world.PlaceAt(well, world.Villagers[0]));
        Assert.Equal(well.Footprint.CoveredTiles(), well.Basin.CoveredTiles());
    }

    /// <summary>
    /// ⛔ The fountain's square keeps a tile of open ground from every yard (D1117) — Joe, of the square set down flush with the
    /// Bakers' yard, its fence run under the kerb: <i>"it shouldn't be able to overlap with the home's fence"</i>. Every spot
    /// round the founders' yards is tried: one with a yard on the eight round its square is refused, saying so; one with a tile
    /// of ground between them can be allowed; a plain well beside a yard still can, as before.
    /// </summary>
    [Fact]
    public void TheFountainsSquareKeepsOffEveryYard()
    {
        SimWorld world = SimWorld.Create(Config);
        world.FountainLearned = true;
        var yards = new HashSet<GridPos>(world.Households.SelectMany(h => h.FencedTiles));
        Assert.NotEmpty(yards);
        int refused = 0, aTileApart = 0, wellsBeside = 0;
        foreach (GridPos at in yards.SelectMany(y => Enumerable.Range(-7, 15).SelectMany(dy => Enumerable.Range(-7, 15).Select(dx => new GridPos(y.X + dx, y.Y + dy)))).Distinct())
        {
            if (!world.Map.Contains(at))
            {
                continue;
            }

            List<GridPos> square = world.FootprintOf(BuildingKind.Fountain, at).CoveredTiles();
            int apart = yards.Min(y => square.Min(t => Math.Max(Math.Abs(t.X - y.X), Math.Abs(t.Y - y.Y))));
            PlacementVerdict verdict = world.CanBuildAt(BuildingKind.Fountain, at);
            if (apart == 1)
            {
                Assert.False(verdict.Allowed, $"The fountain at {at} was allowed against a yard.");
                if (verdict.Reason.StartsWith("That is against", StringComparison.Ordinal))
                {
                    refused++;
                }

                if (world.CanBuildAt(BuildingKind.Well, at).Allowed)
                {
                    wellsBeside++;
                }
            }
            else if (apart == 2 && verdict.Allowed)
            {
                aTileApart++;
            }
        }

        _output.WriteLine($"refused against a yard {refused}, allowed a tile apart {aTileApart}, plain wells beside a yard {wellsBeside}");
        Assert.True(refused > 0, "Nothing was refused for the yard beside it.");
        Assert.True(aTileApart > 0, "A square a tile from a yard was refused too.");
        Assert.True(wellsBeside > 0, "A plain well beside a yard is refused now.");
    }

    /// <summary>⛔ A border is a well's, and must leave a basin — refused at load otherwise.</summary>
    [Theory]
    [InlineData(BuildingKind.Fountain, 2)]
    [InlineData(BuildingKind.Fountain, -1)]
    [InlineData(BuildingKind.Market, 1)]
    public void ABorderIsAWellsAndLeavesABasin(BuildingKind kind, int border)
    {
        var rows = Config.BuildingRows.Select(b => b.Id == (int)kind ? b with { WalkableBorder = border } : b).ToList();
        Assert.Throws<SimConfigException>(() => (Config with { Buildings = rows }).Validate());
    }

    /// <summary>⛔ A home beyond the reach does not go, and nobody gathers at all with the reach at nought.</summary>
    [Fact]
    public void AHomeBeyondReachDoesNotGo()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config with { MidsummerReachTiles = 1 }, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        House(world);
        world.FountainLearned = true;
        Raise(world, BuildingKind.Fountain, from: 8);
        Assert.All(world.Households, h => Assert.Null(world.FountainWithinMidsummerReachOf(h)));

        for (int tick = 0; tick < 3 * world.Config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
        }

        Assert.All(world.Villagers, v => Assert.Equal(0, v.LastMidsummerDay));
    }

    /// <summary>⭐ Two causes and a midsummer within the year: content, and the card says so; a year on, it no longer holds.</summary>
    [Fact]
    public void MidsummerEasesOneCauseForAYear()
    {
        SimWorld world = SimWorld.Create(Config);
        world.Tick = (ulong)world.Config.TicksPerSeason * 4UL;
        Villager adult = world.Villagers.First(v => v.CanWork);
        House(world);
        world.FindHousehold(adult.HouseholdId)!.HomePosition = null;
        adult.CommuteTiles = 30;
        adult.LastMidsummerDay = world.Today - 10;
        new ContentmentSystem().Execute(world);
        Assert.False(adult.IsUnsettled);
        Assert.NotEqual(0, adult.ContentmentComforts & (1 << (int)ContentmentComfort.MidsummerAtTheFountain));
        Assert.Contains("midsummer at the fountain", world.ContentmentNoteFor(adult), StringComparison.Ordinal);

        adult.LastMidsummerDay = world.Today - (4 * world.Config.DaysPerSeason);
        new ContentmentSystem().Execute(world);
        Assert.True(adult.IsUnsettled, "A midsummer more than a year gone still eased a cause.");
    }

    // -----------------------------------------------------------------
    //  Saves, the fingerprint and Lore (§5.4, §5.5)
    // -----------------------------------------------------------------

    /// <summary>⭐ Every field round-trips; the boxes, latches and record are in the fingerprint; the tally is not.</summary>
    [Fact]
    public void TheGiftsAreSavedAndInTheFingerprint()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ulong bare = StateHash.Compute(world);
        world.IronEverMined = 321;
        Assert.Equal(bare, StateHash.Compute(world));

        world.FountainTicks = SimWorld.TheSquareBox;
        Assert.NotEqual(bare, StateHash.Compute(world));
        world.FountainLearned = true;
        world.AFreeFountainIsOwed = true;
        world.ShiningRockTicks = SimWorld.EveryBox;
        world.ShiningRockFound = true;
        world.ShiningRockFinderId = world.Villagers[1].Id;
        world.ShiningRockFoundAtTick = 99UL;
        world.Villagers[0].LastMidsummerDay = 7;
        ulong posed = StateHash.Compute(world);
        world.ShiningRockFinderId = world.Villagers[0].Id;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.ShiningRockFinderId = world.Villagers[1].Id;
        world.AFreeShiningRockIsOwed = true;
        Raise(world, BuildingKind.ShiningRock);
        ulong raised = StateHash.Compute(world);

        SimWorld back = RoundTrip(loop).World;
        Assert.Equal(raised, StateHash.Compute(back));
        Assert.Equal(SimWorld.TheSquareBox, back.FountainTicks);
        Assert.True(back.FountainLearned && back.AFreeFountainIsOwed && back.ShiningRockFound);
        Assert.Equal(world.Villagers[1].Id, back.ShiningRockFinderId);
        Assert.Equal(99UL, back.ShiningRockFoundAtTick);
        Assert.Equal(321, back.IronEverMined);
        Assert.Equal(7, back.Villagers[0].LastMidsummerDay);
        Monument rock = Assert.Single(back.Monuments);
        Assert.Equal(world.Monuments[0].Position, rock.Position);
        Assert.Equal(BuildingKind.ShiningRock, rock.Kind);
    }

    /// <summary>
    /// ⭐⛔ A new building kind moves no golden (D1115): the carter's record counts what stands by kind, in arrays as long as
    /// <c>BuildingKind</c>; two appended kinds made them two longer and moved every golden he had visited. Mixed by kind, the record
    /// with two empty kinds more is the same fingerprint — and a kind he did count still moves it.
    /// </summary>
    [Fact]
    public void AKindAppendedDoesNotMoveTheCartersRecord()
    {
        SimWorld world = SimWorld.Create(Config);
        CarterMemory Memory(int length, int at, int standing) => new()
        {
            Year = 3, Call = CarterCall.BlueMoon, InSide = 1, Souls = 9, Elder = null,
            Standing = Enumerable.Range(0, length).Select(k => k == at ? standing : 0).ToArray(),
            GoingUp = new int[length],
        };

        world.CarterRecord.Add(Memory(42, 7, 2));
        ulong before = StateHash.Compute(world);
        world.CarterRecord[0] = Memory(44, 7, 2);
        Assert.Equal(before, StateHash.Compute(world));
        world.CarterRecord[0] = Memory(44, 8, 2);
        Assert.NotEqual(before, StateHash.Compute(world));
    }

    /// <summary>⭐ A save from before the Rock's count is seeded from what it shows: the hand's count, or the iron in store and in tools.</summary>
    [Fact]
    public void AnOlderSaveIsSeededWithTheIronItShows()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.IronEverDug = 60;
        world.IronToolsEverForged = 30;
        world.StoreBuildings[0].Store.Add(Goods.Iron, 7);
        int held = world.InStores(Goods.Iron);

        SimWorld back = RoundTrip(loop, save => Assert.True(Strip(save, "iron_ever_mined") > 0)).World;
        Assert.Equal(Math.Max(60, held + (world.Config.IronPerTool * 30)), back.IronEverMined);
    }

    /// <summary>⭐ Lore's *Gifts* band: both nodes in it, each a checklist, each box saying how far.</summary>
    [Fact]
    public void LoreHasAGiftsBandOfChecklists()
    {
        SimWorld world = SimWorld.Create(Config);
        Assert.Contains(TechTree.DefaultTrunks(), t => t.Id == "gifts" && t.Name == "Gifts");
        TechNodeRow fountain = world.Config.TechNodeRows.Single(n => n.Unlocks == BuildingKind.Fountain);
        TechNodeRow rock = world.Config.TechNodeRows.Single(n => n.Unlocks == BuildingKind.ShiningRock);
        Assert.Equal("gifts", TechTree.TrunkOf(world.Config.TechNodeRows, fountain));
        Assert.Equal(new[] { TechCondition.TownSquare, TechCondition.TownWithWater }, fountain.All);
        Assert.Equal(3, rock.All.Count);
        Assert.Equal(TechState.Fogged, TechTree.StateOf(world, fountain).State);

        world.FountainTicks = SimWorld.TheSquareBox;
        Assert.Equal((TechState.InSight, 1, 2), TechTree.StateOf(world, fountain));
        Assert.True(TechTree.BoxOf(world, TechCondition.TownSquare).Ticked);
        Assert.Contains($"{world.Population} people now", TechTree.BoxOf(world, TechCondition.TownWithWater).Says, StringComparison.Ordinal);
        Assert.Contains($"0 so far", TechTree.BoxOf(world, TechCondition.IronMined).Says, StringComparison.Ordinal);
        Assert.Contains("Nobody works an iron mine", TechTree.BoxOf(world, TechCondition.MasterMinerDig).Says, StringComparison.Ordinal);

        world.FountainLearned = true;
        Assert.Equal(TechState.Known, TechTree.StateOf(world, fountain).State);
    }

    // -----------------------------------------------------------------
    //  helpers
    // -----------------------------------------------------------------

    /// <summary>A hall, a market and a tavern raised as near the founding as each stands — a square, as close as the ground allows.</summary>
    private static SimWorld ASquare(SimConfig config)
    {
        SimWorld world = SimWorld.Create(config);
        world.BarleyLearned = true;
        Raise(world, BuildingKind.TownHall);
        Raise(world, BuildingKind.Market);
        Raise(world, BuildingKind.Tavern);
        Assert.NotNull(world.TheSquaresWidestWalk());
        return world;
    }

    /// <summary>The season's turn, the n-th: the boxes asked as <c>CivicSystem</c> asks them.</summary>
    private static void AtTheTurn(SimWorld world, int seasons = 1)
    {
        world.Tick = (ulong)world.Config.TicksPerSeason * (ulong)seasons;
        world.NoticeTheGiftsAtTheTurn();
    }

    /// <summary>Every household housed where its first member stands (a pose: the founders arrive with a cart).</summary>
    private static void House(SimWorld world)
    {
        foreach (Household household in world.Households)
        {
            household.HomePosition ??= world.Villagers.First(v => v.HouseholdId == household.Id).Position;
        }
    }

    /// <summary>Mark and finish one of a kind on the first ground it stands on, walking out from the founding.</summary>
    private static GridPos Raise(SimWorld world, BuildingKind kind, int from = 3)
    {
        GridPos at = Buildable(world, kind, from);

        // A pose: the hall is raised for the founders once they are gone, and since W13 the sim's `WhyNotYet` says so too.
        world.SaidTheFoundersAreGone |= kind == BuildingKind.TownHall;
        Assert.True(world.Mark(kind, at).Allowed, $"{kind} refused at {at}: {world.Mark(kind, at).Reason}");
        Finish(world, world.Workplaces.Last(w => w.IsSite && w.Construction!.Kind == kind));
        return at;
    }

    private static GridPos Buildable(SimWorld world, BuildingKind kind, int from = 3)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = from; radius < 30; radius++)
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

        throw new InvalidOperationException($"Nowhere for a {kind} within thirty tiles of the founding.");
    }

    /// <summary>Mark it for demolition and finish the crew's work — the player's own path.</summary>
    private static void PullDown(SimWorld world, GridPos tile)
    {
        Assert.True(world.MarkDemolition(tile).Allowed);
        if (world.DemolitionSiteAt(tile) is Workplace site)
        {
            Finish(world, site);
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

    /// <summary>One miner and nobody else, fed and warm — <c>MineTests</c>' pose.</summary>
    private static void OnlyAMinerWorks(SimWorld world)
    {
        foreach (Household household in world.Households)
        {
            household.Stockpile.Add(Goods.Produce, world.TargetFoodFor(household));
            household.Stockpile.Add(Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(world.Config));
        }

        Assert.True(world.SetStockLimit(Goods.Produce, 1).Allowed);
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, kind == JobKind.Miner ? 1 : 0);
        }
    }

    private static SimLoop RoundTrip(SimLoop loop, Action<JsonObject>? edit = null)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        JsonObject parsed = JsonNode.Parse(SaveFile.TextOf(document))!.AsObject();
        edit?.Invoke(parsed);
        return SaveGame.Load(parsed, loop.World.Config, null);
    }

    private static int Strip(JsonNode? node, string key)
    {
        int removed = 0;
        if (node is JsonObject o)
        {
            if (o.Remove(key))
            {
                removed++;
            }

            foreach (KeyValuePair<string, JsonNode?> child in o.ToList())
            {
                removed += Strip(child.Value, key);
            }
        }
        else if (node is JsonArray a)
        {
            foreach (JsonNode? child in a)
            {
                removed += Strip(child, key);
            }
        }

        return removed;
    }
}

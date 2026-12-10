using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using System.Text.Json.Nodes;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1115's LABELLED SAVES FOR JOE — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Opens ZZ_FROM (a COPY of one of his saves) on today's data and writes three, each with his save's own view section, into ZZ_DIR:
//  w12-fountain-coming — a well raised (free, at once — the pose) beside each lived-in home with none in reach, then stepped to two
//                        days before the season's turn, where the fountain's two boxes tick and its moment stops the game.
//  w12-midsummer       — that, stepped past the turn; the free fountain marked and raised at the square's middle; then stepped to
//                        two days before midsummer.
//  w12-the-rock        — from ZZ_FROM again: the best miner posed a master (the pose), the iron row in Stores raised so the face is
//                        worked, stepped to two days before the turn; the iron and the hall boxes tick there, and his next dig strikes.
//                        A copy is stepped on (not written) to say when.
// One ZZS line a save, and a ZZF line for what ZZ_FROM holds.
//   cp tools/harness/ZzGiftSaves.cs tests/Kith.Sim.Tests/
//   ZZ_FROM=<save> ZZ_DIR=<saves folder> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzGiftSaves --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzGiftSaves.cs
public sealed class ZzGiftSaves
{
    private readonly ITestOutputHelper _o;

    public ZzGiftSaves(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Write()
    {
        if (Environment.GetEnvironmentVariable("ZZ_FROM") is not string from)
        {
            return;
        }

        string? dir = Environment.GetEnvironmentVariable("ZZ_DIR");
        (SimLoop loop, SaveOpened opened) = Open(from);
        SimWorld w = loop.World;
        _o.WriteLine($"ZZF {Path.GetFileName(Path.GetDirectoryName(from))} {w.Clock}: {w.Population} alive, hall {(w.TownHall is null ? "no" : "yes")}, "
            + $"square {w.TheSquaresWidestWalk()?.ToString() ?? "-"} tiles, {w.HomesWithoutWater()} homes dry, iron mined {w.IronEverMined}, "
            + $"best miner {(w.TheBestMiner() is { } b ? $"{b.Miner.Name} {b.Percent}%{(b.Idle is null ? string.Empty : " idle")}" : "-")}");
        if (dir is null)
        {
            return;
        }

        // --- the fountain, coming ---
        int wells = 0;
        foreach (Household household in w.Households.ToList())
        {
            if (household.HomeTile is GridPos home && w.LivingMembersOf(household) > 0 && w.NearestWell(home, out _) is null)
            {
                Raise(w, BuildingKind.Well, home, 2);
                wells++;
            }
        }

        Assert.Equal(0, w.HomesWithoutWater());
        StepToTwoDaysBeforeTheTurn(loop);
        Assert.True(w.TheSquaresWidestWalk() <= w.Config.FountainSquareTiles, "the square would not tick");
        Assert.True(w.Population >= w.Config.FountainTownPeople, "the town is too small");
        SaveTo(loop, opened, Path.Combine(dir, "w12-fountain-coming", "w12-fountain-coming.save"));
        _o.WriteLine($"ZZS w12-fountain-coming {w.Clock}: {wells} wells posed; {w.Population} alive, square {w.TheSquaresWidestWalk()} tiles");

        // --- midsummer, coming ---
        for (int t = 0; t < 12 && !w.FountainLearned; t++)
        {
            loop.StepOnce();
        }

        Assert.True(w.FountainLearned && w.AFreeFountainIsOwed);
        GridPos middle = TheSquaresMiddle(w);
        GridPos at = Raise(w, BuildingKind.Fountain, middle, 0);
        Assert.NotNull(w.TheFountain);
        while (!(w.Clock.Season == Season.Summer && w.Clock.DayOfSeason == FirstMidsummerDay(w) - 2))
        {
            loop.StepOnce();
        }

        // The fountain's moment was shown at the turn, two seasons back: answered here, or it stops the game at midsummer (the view
        // takes a moment off the list when it shows it).
        w.Moments.Clear();
        int inReach = w.Households.Count(h => w.LivingMembersOf(h) > 0 && w.FountainWithinMidsummerReachOf(h) is not null);
        SaveTo(loop, opened, Path.Combine(dir, "w12-midsummer", "w12-midsummer.save"));
        _o.WriteLine($"ZZS w12-midsummer {w.Clock}: the fountain at {at}; {inReach} households within {w.Config.MidsummerReachTiles} tiles");

        // --- the Rock ---
        (SimLoop rockLoop, _) = Open(from);
        SimWorld r = rockLoop.World;
        Assert.NotNull(r.TownHall);
        Assert.True(r.TheBestMiner() is not null, "nobody works a mine");
        Villager miner = r.TheBestMiner()!.Value.Miner;
        SkillRow mining = r.SkillGrownBy(JobKind.Miner)!;
        SkillProgress progress = miner.ProgressIn(mining.Id);
        progress.Work = Math.Max(progress.Work, r.Config.MasteryWorkFor(mining));
        progress.Mastered = true;
        Assert.True(r.SetStockLimit(Goods.Iron, Math.Max(r.InStores(Goods.Iron) + 200, 400)).Allowed);
        StepToTwoDaysBeforeTheTurn(rockLoop);
        string poised = $"{r.Clock}: {miner.Name} posed a master, iron mined {r.IronEverMined}";
        SaveTo(rockLoop, opened, Path.Combine(dir, "w12-the-rock", "w12-the-rock.save"));

        ulong was = r.Tick;
        for (int t = 0; t < r.Config.TicksPerSeason * 8 && !r.ShiningRockFound; t++)
        {
            rockLoop.StepOnce();
        }

        _o.WriteLine($"ZZS w12-the-rock {poised}; struck {(r.ShiningRockFound ? $"{(r.Tick - was) / (ulong)r.Config.TicksPerDay} days on, {r.Clock}, by {r.FindVillager(r.ShiningRockFinderId!.Value)!.Name}" : "not within two years")}");
    }

    private static (SimLoop, SaveOpened) Open(string from)
    {
        SaveOpened opened = SaveFile.Open(from, ShippedConfig.Load());
        Assert.True(opened.Loop is not null, opened.Refusal);
        return (opened.Loop!, opened);
    }

    private static void StepToTwoDaysBeforeTheTurn(SimLoop loop)
    {
        ulong season = (ulong)loop.World.Config.TicksPerSeason;
        ulong target = ((loop.World.Tick / season) + 1) * season - (ulong)(2 * loop.World.Config.TicksPerDay);
        if (target <= loop.World.Tick)
        {
            target += season;
        }

        while (loop.World.Tick < target)
        {
            loop.StepOnce();
        }
    }

    private static int FirstMidsummerDay(SimWorld w) => Enumerable.Range(1, w.Config.DaysPerSeason).First(w.Config.IsMidsummerDay);

    /// <summary>The middle of the hall, the nearest market and the nearest tavern, as the crow flies — where Joe would likely put it.</summary>
    private static GridPos TheSquaresMiddle(SimWorld w)
    {
        GridPos hall = w.TownHall!.Tile;
        GridPos market = w.StoreBuildings.Where(s => s.Kind == StoreKind.Market).Select(s => s.Tile).OrderBy(t => Math.Abs(t.X - hall.X) + Math.Abs(t.Y - hall.Y)).First();
        GridPos tavern = w.Workplaces.Where(p => !p.IsSite && p.Kind == JobKind.TavernKeeper).Select(p => p.Tile).OrderBy(t => Math.Abs(t.X - hall.X) + Math.Abs(t.Y - hall.Y)).First();
        return new GridPos((hall.X + market.X + tavern.X) / 3, (hall.Y + market.Y + tavern.Y) / 3);
    }

    /// <summary>Mark one on the nearest ground it stands on, walking out from <paramref name="near"/>, and finish it at once (the pose).</summary>
    private static GridPos Raise(SimWorld w, BuildingKind kind, GridPos near, int from)
    {
        for (int radius = from; radius < 30; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    var tile = new GridPos(near.X + dx, near.Y + dy);
                    if (!w.CanBuildAt(kind, tile).Allowed)
                    {
                        continue;
                    }

                    // ⚠️ The pose skips the builders' clearing, so it is done here (D1116): left wooded, the fountain's square kept its
                    // trees on the paving and their canopy hid half the crowd.
                    foreach (GridPos ground in w.FootprintOf(kind, tile).CoveredTiles())
                    {
                        if (w.Map.TerrainAt(ground) is Terrain.Forest or Terrain.Sapling)
                        {
                            w.SetTerrain(ground, Terrain.Grass);
                        }
                    }

                    if (!w.Mark(kind, tile).Allowed)
                    {
                        continue;
                    }

                    Workplace site = w.Workplaces.Last(p => p.IsSite && p.Construction!.Kind == kind);
                    BuildFixtures.StockTheSite(site);
                    for (int t = 0; t <= site.Construction!.Recipe.WorkTicks; t++)
                    {
                        site.Construction.Work();
                    }

                    w.Complete(site);
                    return tile;
                }
            }
        }

        throw new InvalidOperationException($"nowhere for a {kind} within thirty tiles of {near}");
    }

    private static void SaveTo(SimLoop loop, SaveOpened opened, string to)
    {
        JsonObject document = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), opened.Header.ShareCode);
        if (opened.View is JsonObject view)
        {
            document["view"] = view.DeepClone();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        SaveFile.Write(to, document);
        Assert.NotNull(SaveFile.Open(to, ShippedConfig.Load()).Loop);
    }
}

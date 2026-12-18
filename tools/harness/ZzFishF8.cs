using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE ECONOMY REVIEW'S F8, THE FISH HEAP (D1304) — read from a COPY of Joe's save. Kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVE=<a .save file, a COPY made with cp -p>  ZZ_YEARS=2  ZZ_NAME=ravenscar  dotnet test ... --filter FullyQualifiedName~ZzFishF8
//   ZZ_TICKFISH=1 — every storage building set to take fish at load (Joe's in-game remedy, D1279's (C)).
//
// F8S  — at load: fish on the ground, in the stores, in the fishing huts; the fish limit; WhyItLiesOnTheGround(fish).
// F8Y  — a year: fish caught, on the ground (start → end, most), in the stores (start → end, mean of days), in the huts, days the
//        fish limit was met, fishers' seats filled (mean), fisher-ticks with "The hut is full…" on the card, meat on the ground, food eaten,
//        deaths, people.
// F8I  — a year, each smokehouse: days its batch waited, and the two commonest reasons.
public sealed class ZzFishF8
{
    private readonly ITestOutputHelper _o;

    public ZzFishF8(ITestOutputHelper o) => _o = o;

    [Fact]
    public void MeasureTheHeap()
    {
        string path = Environment.GetEnvironmentVariable("ZZ_SAVE") ?? throw new InvalidOperationException("ZZ_SAVE is a .save file.");
        string name = Environment.GetEnvironmentVariable("ZZ_NAME") ?? "village";
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "2", System.Globalization.CultureInfo.InvariantCulture);
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"F8S {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        if (Environment.GetEnvironmentVariable("ZZ_TICKFISH") == "1")
        {
            foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.IsStorage && s.CanEverHold(Goods.Fish)))
            {
                world.SetStoreAccepts(store, Goods.Fish, true);
            }
        }

        int tpd = world.Config.TicksPerDay;
        int tpy = tpd * world.Config.DaysPerSeason * 4;
        _o.WriteLine($"F8S {name} Y{world.Clock.Year} {world.Clock.Season} ground {world.OnTheGround(Goods.Fish)} stores {world.InStores(Goods.Fish)} huts {InHuts(world)} "
            + $"limit {world.StockLimits.For(Goods.Fish)} held {world.HeldAgainstItsLimit(Goods.Fish)} why '{world.WhyItLiesOnTheGround(Goods.Fish)}' "
            + $"people {world.Villagers.Count(v => v.Alive)}");
        foreach (Workplace hut in world.Workplaces.Where(w => w.Kind == JobKind.Fisher && !w.IsSite))
        {
            _o.WriteLine($"F8H {name} '{hut.Name}' at {hut.Tile} fish {hut.Store[Goods.Fish]}/{hut.Store.Capacity} seats {hut.WorkerIds.Count}/{hut.Places}");
        }

        for (int y = 0; y < years; y++)
        {
            int year = world.Clock.Year;
            int caught0 = world.FoodEverProducedOf(Goods.Fish);
            int eaten0 = world.FoodEverEaten;
            int ground0 = world.OnTheGround(Goods.Fish), stores0 = world.InStores(Goods.Fish), huts0 = InHuts(world), meat0 = world.OnTheGround(Goods.Meat);
            int groundMost = ground0, daysAtLimit = 0, days = 0, storesSum = 0, seatsFilled = 0, seatsAll = 0, stoodDown = 0;
            var living = world.Villagers.Where(v => v.Alive).Select(v => v.Id).ToHashSet();
            var idle = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            var fisherStates = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int t = 0; t < tpy; t++)
            {
                loop.StepOnce();
                foreach (Workplace hut in world.Workplaces.Where(w => w.Kind == JobKind.Fisher && !w.IsSite))
                {
                    foreach (int id in hut.WorkerIds)
                    {
                        if (world.FindVillager(id) is not Villager f)
                        {
                            continue;
                        }

                        if (f.WorkNote.StartsWith("The hut is full", StringComparison.Ordinal))
                        {
                            stoodDown++;
                        }

                        string sk = f.State.ToString() + (world.TheNextCatchWillNotFit(hut, f) ? "/full" : string.Empty);
                        fisherStates[sk] = fisherStates.GetValueOrDefault(sk) + 1;
                    }
                }

                if (t % tpd != 0)
                {
                    continue;
                }

                days++;
                groundMost = Math.Max(groundMost, world.OnTheGround(Goods.Fish));
                storesSum += world.InStores(Goods.Fish);
                if (world.StockLimits.For(Goods.Fish) is int lim && world.HeldAgainstItsLimit(Goods.Fish) >= lim)
                {
                    daysAtLimit++;
                }

                foreach (Workplace w in world.Workplaces.Where(w => !w.IsSite))
                {
                    if (w.Kind == JobKind.Fisher)
                    {
                        seatsFilled += w.WorkerIds.Count;
                        seatsAll += w.Places;
                    }
                    else if (w.Kind == JobKind.Smoker && world.WhyTheBatchWaits(w) is string why)
                    {
                        string key = $"{w.Name}";
                        if (!idle.TryGetValue(key, out Dictionary<string, int>? reasons))
                        {
                            idle[key] = reasons = new Dictionary<string, int>(StringComparer.Ordinal);
                        }

                        string r = why.Length > 100 ? why[..100] : why;
                        reasons[r] = reasons.GetValueOrDefault(r) + 1;
                    }
                }
            }

            int dead = world.Villagers.Count(v => !v.Alive && living.Contains(v.Id));
            _o.WriteLine($"F8Y {name} Y{year} caught {world.FoodEverProducedOf(Goods.Fish) - caught0} ground {ground0}->{world.OnTheGround(Goods.Fish)} most {groundMost} "
                + $"stores {stores0}->{world.InStores(Goods.Fish)} mean {storesSum / Math.Max(1, days)} huts {huts0}->{InHuts(world)} daysAtLimit {daysAtLimit}/{days} "
                + $"seats {(double)seatsFilled / Math.Max(1, days):F1}/{(double)seatsAll / Math.Max(1, days):F1} stoodDown {stoodDown} meatGround {meat0}->{world.OnTheGround(Goods.Meat)} "
                + $"eaten {world.FoodEverEaten - eaten0} dead {dead} people {world.Villagers.Count(v => v.Alive)}");
            _o.WriteLine($"F8F {name} Y{year} fisher-ticks {string.Join(" ", fisherStates.OrderByDescending(k => k.Value).Select(k => $"{k.Key}={k.Value}"))}");
            foreach ((string key, Dictionary<string, int> reasons) in idle.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                string top = string.Join(" || ", reasons.OrderByDescending(r => r.Value).Take(2).Select(r => $"{r.Value}: {r.Key}"));
                _o.WriteLine($"F8I {name} Y{year} {key} idleDays {reasons.Values.Sum()}/{days} {top}");
            }
        }
    }

    private static int InHuts(SimWorld world) => world.Workplaces.Where(w => w.Kind == JobKind.Fisher).Sum(w => w.Store[Goods.Fish]);
}

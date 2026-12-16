using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ 7G's MEASUREMENT (`specs/kitchen.md §6`) — Joe's own villages read from his saves. Kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY made with cp -rp>  ZZ_YEARS=2  dotnet test ... -c Release --filter FullyQualifiedName~ZzKitchen
//
// Per village (its newest save, by file time — copy with `cp -rp`, D1251): one ZZK0 line — year, alive, households; the food it has
// ever made of each meat, fish, milk and kitchen good (the counters an unlock would read); the firewood held and the winter's
// shortfall. Per barn a ZZKB line (kind, head, seated); per tavern, mill, bakery, creamery and smokehouse a ZZKW line (seated, store).
// ZZ_YEARS > 0 steps on and prints a ZZK line a year: food made by good that year, firewood held at each season's end.
// ZZ_POSE=1 (D1253, the built code): the creamery, the smokehouse and the pot learned, a creamery and a smokehouse raised (the test
// fixture's `RaiseA`), and each year a ZZKP line: cheese and smoked food made, milk laid, the dairy hands and smokers seated, the
// tavern pot's most and what was eaten out of it (a fall between ticks — only a supper takes from it), firewood short.
public sealed class ZzKitchen
{
    private static readonly Goods[] Watched =
    {
        Goods.Meat, Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Pork, Goods.Chicken, Goods.Wildfowl, Goods.Eggs, Goods.Fish,
        Goods.Wheat, Goods.Bread, Goods.Produce, Goods.Cheese,
    };

    private readonly ITestOutputHelper _o;

    public ZzKitchen(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadHisKitchens()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is not null)
            {
                Run(Path.GetFileName(dir), newest, years);
            }
        }
    }

    private string Made(SimWorld world) =>
        string.Join(' ', Watched.Select(g => $"{g}={world.FoodEverProducedOf(g)}"));

    private void Run(string name, string path, int years)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZK0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        int tpy = world.Config.TicksPerYear;
        _o.WriteLine($"ZZK0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} households {world.Households.Count(h => h.HasHome)} " +
            $"firewood {world.InStores(Goods.Firewood)} shortfall {LabourQuota.FirewoodShortfall(world)} ever: {Made(world)}");
        foreach (Workplace barn in world.Workplaces.Where(p => p.Kind == JobKind.Herdsman))
        {
            _o.WriteLine($"ZZKB {name} {barn.Name} site {barn.IsSite} kind {barn.HerdKind?.ToString() ?? "-"} head {barn.HerdHead} holds {world.PastureFor(barn)} seated {barn.WorkerIds.Count} store {barn.Store.Held}/{barn.Store.Capacity}");
        }

        foreach (Workplace w in world.Workplaces.Where(p => p.Kind is JobKind.TavernKeeper or JobKind.Miller or JobKind.Baker or JobKind.Brewer))
        {
            _o.WriteLine($"ZZKW {name} {w.Kind} {w.Name} site {w.IsSite} seated {w.WorkerIds.Count}/{w.Capacity}");
        }

        bool pose = Environment.GetEnvironmentVariable("ZZ_POSE") == "1";
        if (pose)
        {
            world.CreameryLearned = true;
            world.SmokehouseLearned = true;
            world.HotMealLearned = true;
            FoodChainTests.RaiseA(world, BuildingKind.Creamery);
            FoodChainTests.RaiseA(world, BuildingKind.Smokehouse);
            _o.WriteLine($"ZZKP0 {name} posed: creamery and smokehouse raised; taverns {world.Workplaces.Count(w => w.Kind == JobKind.TavernKeeper && !w.IsSite)}");
        }

        for (int y = 0; y < years; y++)
        {
            var before = Watched.ToDictionary(g => g, g => world.FoodEverProducedOf(g));
            int year = world.Clock.Year;
            var wood = new List<string>();
            int Made(JobKind k, Goods g) => world.Workplaces.Where(w => w.Kind == k).Sum(w => w.MadeEverOf(g));
            int cheese0 = Made(JobKind.DairyHand, Goods.Cheese), smokedFish0 = Made(JobKind.Smoker, Goods.SmokedFish), smokedMeat0 = Made(JobKind.Smoker, Goods.SmokedMeat);
            int potMost = 0, potEaten = 0, short0 = 0;
            var potWas = new Dictionary<int, int>();
            var keeperStates = new SortedDictionary<string, int>();
            for (int t = 0; t < tpy; t++)
            {
                loop.StepOnce();
                if (pose)
                {
                    foreach (Workplace tavern in world.Workplaces.Where(w => w.Kind == JobKind.TavernKeeper && !w.IsSite))
                    {
                        int now = world.FoodIn(tavern.Store);
                        potEaten += Math.Max(0, potWas.GetValueOrDefault(tavern.Id, now) - now);
                        potWas[tavern.Id] = now;
                        potMost = Math.Max(potMost, now);
                    }

                    short0 = Math.Max(short0, LabourQuota.FirewoodShortfall(world));
                    if (Environment.GetEnvironmentVariable("ZZ_WHY") == "1")
                    {
                        foreach (Workplace tavern in world.Workplaces.Where(w => w.Kind == JobKind.TavernKeeper && !w.IsSite))
                        {
                            foreach (int id in tavern.WorkerIds)
                            {
                                string key = world.Villagers.First(v => v.Id == id).State.ToString();
                                keeperStates[key] = keeperStates.GetValueOrDefault(key) + 1;
                            }

                            keeperStates["wants-drink"] = keeperStates.GetValueOrDefault("wants-drink") + (world.TavernWantsDrink(tavern) ? 1 : 0);
                            keeperStates["drink-in-a-store"] = keeperStates.GetValueOrDefault("drink-in-a-store") + (world.StoreHoldingDrink(tavern.Tile) is not null ? 1 : 0);
                            keeperStates["pot-wants"] = keeperStates.GetValueOrDefault("pot-wants") + (world.PotWantsFood(tavern) ? 1 : 0);
                            keeperStates["larder"] = keeperStates.GetValueOrDefault("larder") + (world.StoreHoldingFoodForThePot(tavern.Tile) is not null ? 1 : 0);
                        }
                    }

                    if (Environment.GetEnvironmentVariable("ZZ_WHY") == "1" && (t + 1) % world.Config.TicksPerSeason == 0)
                    {
                        LabourQuota q = LabourQuota.For(world);
                        foreach (Workplace hut in world.Workplaces.Where(w => w.Kind is JobKind.Smoker or JobKind.DairyHand or JobKind.TavernKeeper && !w.IsSite))
                        {
                            _o.WriteLine($"ZZKD {name} {world.Clock.Season} Y{world.Clock.Year} {hut.Kind} seated {hut.WorkerIds.Count} wanted {q.Needed(hut.Kind)} limit {world.JobLimits.For(hut.Kind)?.ToString() ?? "-"} "
                                + $"waits \"{(hut.Kind == JobKind.TavernKeeper ? "-" : world.WhyTheBatchWaits(hut))}\" none \"{LabourQuota.WhyTheVillageWantsNone(world, hut.Kind)}\" "
                                + $"short-of-food {LabourQuota.VillageIsShortOfFood(world)} pot-wants {(hut.Kind == JobKind.TavernKeeper && world.PotWantsFood(hut))} fish {world.InStores(Goods.Fish)} milk {world.InStores(Goods.Milk)} "
                                + $"milk-in-barns {world.Workplaces.Where(w => w.Kind == JobKind.Herdsman).Sum(w => w.Store[Goods.Milk])} milk-at-creameries {world.Workplaces.Where(w => w.Kind == JobKind.DairyHand).Sum(w => w.Store[Goods.Milk])} milk-on-ground {world.OnTheGround(Goods.Milk)} smoked-fish limit {world.StockLimits.For(Goods.SmokedFish)} cheese limit {world.StockLimits.For(Goods.Cheese)} hands {q.Hands} mouths {q.Mouths}");
                        }
                    }
                }
                if ((t + 1) % world.Config.TicksPerSeason == 0)
                {
                    wood.Add($"{world.Clock.Season}:{world.InStores(Goods.Firewood)}/{LabourQuota.FirewoodShortfall(world)}");
                }
            }

            if (pose)
            {
                _o.WriteLine($"ZZKP {name} Y{year} cheese {Made(JobKind.DairyHand, Goods.Cheese) - cheese0} smoked fish {Made(JobKind.Smoker, Goods.SmokedFish) - smokedFish0} smoked meat {Made(JobKind.Smoker, Goods.SmokedMeat) - smokedMeat0} "
                    + $"dairy hands {world.Workplaces.Where(w => w.Kind == JobKind.DairyHand).Sum(w => w.WorkerIds.Count)} smokers {world.Workplaces.Where(w => w.Kind == JobKind.Smoker).Sum(w => w.WorkerIds.Count)} "
                    + $"milk held {world.InStores(Goods.Milk) + world.Workplaces.Sum(w => w.Store[Goods.Milk])} pot most {potMost} eaten {potEaten} firewood short (worst) {short0} | {string.Join(" / ", world.Workplaces.Where(w => w.Kind == JobKind.TavernKeeper && !w.IsSite).Select(w => world.SayThePot(w)))}");
            }

            if (keeperStates.Count > 0)
            {
                _o.WriteLine($"ZZKT {name} Y{year} keeper ticks: {string.Join(' ', keeperStates.Select(kv => $"{kv.Key}={kv.Value}"))}");
            }

            _o.WriteLine($"ZZK {name} Y{year} alive {world.Villagers.Count(v => v.Alive)} made {string.Join(' ', Watched.Select(g => $"{g}={world.FoodEverProducedOf(g) - before[g]}"))} " +
                $"| firewood held/short {string.Join(' ', wood)} | herds {string.Join(' ', world.Workplaces.Where(p => p.Kind == JobKind.Herdsman && !p.IsSite).Select(b => $"{b.HerdKind}:{b.HerdHead}"))}");
        }
    }
}

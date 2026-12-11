using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE CHRONICLE'S MEASUREMENT (`specs/chronicle.md §2`) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run
// and DELETED from there (D420). The sim keeps no parents (D865), so this notes them FROM OUTSIDE: every child born while it
// steps is given the two of its household's couple (the pair `HouseholdSystem.FertileCoupleOf` finds), and every new couple is
// read against those notes. Nothing in the sim changes.
//  ZZK  — a run's end: the year, the living, people ever, the deepest generation, births noted, couples formed, and of the
//         couples whose four parents are all known: siblings (a parent shared), first cousins (a grandparent shared, no parent),
//         across a generation (one's parent is the other's grandparent), and unrelated.
//  ZZKP — each kin couple as it forms, with how many unrelated seekers were free that day (what a bar would have left them).
// Two arms:
//   ZZ_SAVES=<a COPY of saves> — each save loaded and stepped ZZ_YEARS (60) unattended; only children born after the load are known.
//   ZZ_SEEDS=1,2,… — a fresh valley, the opening played as ColdStartTests does, a granary and warehouse at Year 3, ZZ_YEARS (150).
//   cp tools/harness/ZzKin.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzKin --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzKin.cs
public sealed class ZzKin
{
    private readonly ITestOutputHelper _o;

    public ZzKin(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Saves()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "60");
        foreach (string save in Directory.GetFiles(folder, "*.save", SearchOption.AllDirectories).OrderBy(s => s, StringComparer.Ordinal))
        {
            SaveOpened opened = SaveFile.Open(save, ShippedConfig.Load());
            if (opened.Loop is not SimLoop loop)
            {
                _o.WriteLine($"ZZX {Path.GetFileName(save)} refused");
                continue;
            }

            Run(Path.GetFileNameWithoutExtension(save), loop, years, playTheOpening: false);
        }
    }

    [Fact]
    public void Seeds()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SEEDS") is not string listed)
        {
            return;
        }

        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "150");
        foreach (ulong seed in listed.Split(',').Select(ulong.Parse))
        {
            SimConfig config = ShippedConfig.Load() with { Seed = seed };
            SimLoop loop = SimFactory.CreatePhase0(config, new Kith.Sim.Logging.InMemoryLogSink());
            ColdStartTests.PlayTheOpening(loop.World);
            Run($"seed-{seed}", loop, years, playTheOpening: true);
        }
    }

    private void Run(string name, SimLoop loop, int years, bool playTheOpening)
    {
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        var parents = new Dictionary<int, (int, int)>();
        var partnerWas = world.Villagers.ToDictionary(v => v.Id, v => v.PartnerId);
        int seen = world.Villagers.Count;
        int births = 0, couples = 0, known = 0, siblings = 0, cousins = 0, across = 0, unrelated = 0;
        int startYear = world.Clock.Year;
        if (!playTheOpening)
        {
            // What the fill-in would give this save on its load: the born-here who are unpaired, how many it names parents for,
            // and the sibling pairs among today's seekers it could see.
            Villager[] bornHere = world.Villagers.Where(v => !v.Founder && v.ArrivedAtTick == 0 && v.CameByLetterOf == 0 && v.BirthTick > 0).ToArray();
            Villager[] unpairedHere = bornHere.Where(v => v.PartnerId == 0).ToArray();
            var filled = unpairedHere.Select(v => (v, p: Infer(world, v))).Where(t => t.p is not null).ToArray();
            Villager[] seekers = world.Villagers.Where(v => HouseholdSystem.IsSeekingAHome(v, config)).ToArray();
            int seekerPairsSiblings = 0;
            for (int i = 0; i < seekers.Length; i++)
            {
                for (int j = i + 1; j < seekers.Length; j++)
                {
                    if (Infer(world, seekers[i]) is (int, int) pi && pi == Infer(world, seekers[j]))
                    {
                        seekerPairsSiblings++;
                    }
                }
            }

            _o.WriteLine($"ZZKL {name} y{startYear} ever {world.Villagers.Count} born-here {bornHere.Length} unpaired {unpairedHere.Length} "
                + $"(alive {unpairedHere.Count(v => v.Alive)}) filled {filled.Length} (alive {filled.Count(t => t.v.Alive)}); "
                + $"seekers {seekers.Length}, sibling pairs among them {seekerPairsSiblings}");
        }

        long ticks = (long)config.TicksPerYear * years;

        for (long t = 0; t < ticks; t++)
        {
            if (playTheOpening && t == config.TicksPerYear * 3)
            {
                MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            ulong before = world.Tick;
            loop.StepOnce();

            for (int i = seen; i < world.Villagers.Count; i++)
            {
                Villager v = world.Villagers[i];
                partnerWas[v.Id] = v.PartnerId;
                if (v.Founder || v.ArrivedAtTick != 0 || v.CameByLetterOf != 0 || v.BirthTick < (long)before)
                {
                    continue;
                }

                births++;
                Villager[] couple = world.Villagers
                    .Where(p => p.Alive && p.HouseholdId == v.HouseholdId && p.Id != v.Id && p.PartnerId != 0 && p.LifeStage != LifeStage.Child)
                    .Where(p => world.FindVillager(p.PartnerId) is Villager q && q.HouseholdId == p.HouseholdId)
                    .OrderBy(p => p.Id)
                    .ToArray();
                if (couple.Length >= 2)
                {
                    parents[v.Id] = (couple[0].Id, couple[0].PartnerId);
                }
            }

            seen = world.Villagers.Count;

            foreach (Villager a in world.Villagers)
            {
                if (a.PartnerId == 0 || partnerWas[a.Id] == a.PartnerId)
                {
                    continue;
                }

                partnerWas[a.Id] = a.PartnerId;
                if (a.PartnerId < a.Id)
                {
                    continue;
                }

                couples++;
                Villager b = world.FindVillager(a.PartnerId)!;
                partnerWas[b.Id] = b.PartnerId;
                string kin = Kin(parents, a.Id, b.Id);
                switch (kin)
                {
                    case "?": continue;
                    case "siblings": siblings++; break;
                    case "cousins": cousins++; break;
                    case "across": across++; break;
                    default: unrelated++; break;
                }

                known++;
                if (kin != "unrelated")
                {
                    int free = world.Villagers.Count(c => c.Id != a.Id && c.Id != b.Id && HouseholdSystem.IsSeekingAHome(c, config)
                        && Kin(parents, a.Id, c.Id) is "unrelated" or "?");
                    _o.WriteLine($"ZZKP {name} y{world.Clock.Year} {kin} {a.FullName} ({a.AgeYears}) & {b.FullName} ({b.AgeYears}) "
                        + $"alive {world.Population} other-seekers-not-kin {free}");
                }
            }
        }

        // ⭐ The fill-in an older save would get (`chronicle.md §5.2`): checked against the parents noted above.
        int right = 0, wrong = 0, unsure = 0, unpairedRight = 0, unpairedWrong = 0, unpairedUnsure = 0;
        foreach ((int id, (int A, int B) truth) in parents)
        {
            Villager v = world.FindVillager(id)!;
            (int, int)? guessed = Infer(world, v);
            bool unpaired = v.PartnerId == 0;
            if (guessed is null)
            {
                unsure++;
                unpairedUnsure += unpaired ? 1 : 0;
            }
            else if (guessed == (Math.Min(truth.A, truth.B), Math.Max(truth.A, truth.B)))
            {
                right++;
                unpairedRight += unpaired ? 1 : 0;
            }
            else
            {
                wrong++;
                unpairedWrong += unpaired ? 1 : 0;
                _o.WriteLine($"ZZKW {name} {v.FullName} truth {truth.A},{truth.B} guessed {guessed}");
            }
        }

        _o.WriteLine($"ZZKI {name} fill-in against the noted parents: right {right} wrong {wrong} unsure {unsure}; "
            + $"of the unpaired: right {unpairedRight} wrong {unpairedWrong} unsure {unpairedUnsure}");

        int deepest = world.Villagers.Max(v => v.Generation);
        _o.WriteLine($"ZZK {name} y{startYear}->y{world.Clock.Year} alive {world.Population} ever {world.Villagers.Count} "
            + $"deepest-generation {deepest} births-noted {births} couples {couples} known-both {known} "
            + $"siblings {siblings} cousins {cousins} across {across} unrelated {unrelated}");
    }

    /// <summary>
    /// The fill-in: an unpaired villager born here still stands on their birth household's list (only pairing moves anybody,
    /// and the dead are never taken off), so their parents are the one couple on that list who were alive and of an age to
    /// have a child on their birth tick and carry their surname. Null unless exactly one couple fits.
    /// </summary>
    private static (int, int)? Infer(SimWorld world, Villager v)
    {
        if (v.Founder || v.ArrivedAtTick != 0 || v.CameByLetterOf != 0 || v.BirthTick <= 0 || v.PartnerId != 0)
        {
            return null;
        }

        SimConfig c = world.Config;
        Household home = world.HouseholdOf(v);
        (int, int)? found = null;
        foreach (int xId in home.MemberIds)
        {
            Villager x = world.FindVillager(xId)!;
            if (x.Id == v.Id || x.PartnerId == 0 || x.PartnerId < x.Id || world.FindVillager(x.PartnerId) is not Villager y
                || !home.MemberIds.Contains(y.Id) || !CouldHaveHad(x, v, c) || !CouldHaveHad(y, v, c))
            {
                continue;
            }

            if (found is not null)
            {
                return null;
            }

            found = (x.Id, y.Id);
        }

        return found;
    }

    private static bool CouldHaveHad(Villager parent, Villager child, SimConfig c)
    {
        long age = (child.BirthTick - parent.BirthTick) / c.TicksPerYear;
        ulong gone = parent.DiedAtTick ?? parent.LeftAtTick ?? ulong.MaxValue;
        return parent.Surname == child.Surname && age >= c.FertilityMinAge && age <= c.FertilityMaxAge && gone >= (ulong)child.BirthTick;
    }

    private static string Kin(Dictionary<int, (int A, int B)> parents, int a, int b)
    {
        if (!parents.TryGetValue(a, out (int A, int B) pa) || !parents.TryGetValue(b, out (int A, int B) pb))
        {
            return "?";
        }

        int[] ap = { pa.A, pa.B };
        int[] bp = { pb.A, pb.B };
        if (ap.Intersect(bp).Any())
        {
            return "siblings";
        }

        int[] ag = Grand(parents, ap);
        int[] bg = Grand(parents, bp);
        if (ag.Intersect(bg).Any())
        {
            return "cousins";
        }

        return ag.Intersect(bp).Any() || bg.Intersect(ap).Any() ? "across" : "unrelated";
    }

    private static int[] Grand(Dictionary<int, (int A, int B)> parents, int[] of) =>
        of.SelectMany(p => parents.TryGetValue(p, out (int A, int B) g) ? new[] { g.A, g.B } : Array.Empty<int>()).ToArray();

    private static void MarkSomewhereNear(SimWorld world, BuildingKind kind, GridPos site, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (world.Mark(kind, new GridPos(site.X + dx, site.Y + dy)).Allowed)
                {
                    return;
                }
            }
        }
    }
}

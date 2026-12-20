using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ MINSTRELS AND THE BONFIRE'S MEASUREMENT (`specs/minstrels-and-bonfire.md §3`, D1323) — how often each candidate trigger would have
// happened in Joe's villages, and when. Kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Over ZZ_SAVES (a COPY of his saves, newest of each folder; one line a distinct valley, the latest year of it):
//   Read  — never stepped: ZZE lines, a candidate each.
//   Quiet — the valleys of ZZ_PICK stepped ZZ_YEARS on: ZZQ, the winter nights nobody at all was out; ZZW, the worries held each season.
//   cp tools/harness/ZzEggs.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzEggs --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzEggs.cs
public sealed class ZzEggs
{
    private readonly ITestOutputHelper _o;

    public ZzEggs(ITestOutputHelper o) => _o = o;

    // Surname → the trades it names. The first list is the word itself; the second the trades the old word meant.
    private static readonly Dictionary<string, string> Exact = new()
    {
        ["Baker"] = "baker", ["Miller"] = "miller", ["Smith"] = "smith", ["Brewer"] = "brewer", ["Carpenter"] = "carpenter",
        ["Mason"] = "mason", ["Potter"] = "potter", ["Sawyer"] = "sawyer", ["Forester"] = "forester",
    };

    private static readonly Dictionary<string, string> Loose = new()
    {
        ["Wright"] = "carpenter", ["Wainwright"] = "carpenter", ["Weaver"] = "tailor", ["Draper"] = "tailor", ["Hayward"] = "herder",
        ["Thatcher"] = "builder", ["Fletcher"] = "hunter", ["Clark"] = "teacher", ["Carter"] = "merchant", ["Mason"] = "quarrier",
        ["Field"] = "farmer", ["Rivers"] = "fisher", ["Skinner"] = "hunter", ["Wood"] = "woodcutter",
    };

    private IEnumerable<(string Name, SimLoop Loop)> Valleys()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            yield break;
        }

        string? pick = Environment.GetEnvironmentVariable("ZZ_PICK");
        var best = new Dictionary<ulong, (string Name, SimLoop Loop)>();
        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string name = Path.GetFileName(dir);
            if (pick is not null && !pick.Split(',').Contains(name))
            {
                continue;
            }

            foreach (string save in Directory.GetFiles(dir, "*.save"))
            {
                try
                {
                    SaveOpened opened = SaveFile.Open(save, ShippedConfig.Load());
                    SimLoop loop = opened.Loop ?? throw new InvalidOperationException(opened.Refusal);
                    if (!best.TryGetValue(loop.World.Seed, out (string Name, SimLoop Loop) had) || loop.World.Tick > had.Loop.World.Tick)
                    {
                        best[loop.World.Seed] = (name, loop);
                    }
                }
                catch (Exception e)
                {
                    _o.WriteLine($"ZZX {name} {e.Message}");
                }
            }
        }

        foreach ((string n, SimLoop l) in best.Values.OrderByDescending(b => b.Loop.World.Tick))
        {
            yield return (n, l);
        }
    }

    private static int Year(SimWorld w, ulong tick) => SimClock.FromTick(tick, w.Config).Year;

    private static int DayOfYear(SimWorld w, long tick)
    {
        long per = w.Config.TicksPerYear;
        return (int)((((tick % per) + per) % per) / w.Config.TicksPerDay);
    }

    [Fact]
    public void Read()
    {
        foreach ((string name, SimLoop loop) in Valleys())
        {
            SimWorld w = loop.World;
            if (w.Clock.Year < 10)
            {
                continue;
            }

            string at = $"{name} y{w.Clock.Year}";
            int homes = w.Households.Count(h => h.HasHome && w.LivingMembersOf(h) > 0);
            _o.WriteLine($"ZZE {at} HEAD pop {w.Population} ever {w.Villagers.Count} homes {homes} records {Year(w, w.RecordsKeptSinceTick)} "
                + $"chron {Year(w, w.ChronicleKeptSinceTick)} tavern {w.Workplaces.Count(p => p is { Kind: JobKind.TavernKeeper, IsSite: false })} "
                + $"fw {w.InStores(Goods.Firewood)} short {LabourQuota.FirewoodShortfall(w)} "
                + $"unsettled {w.Villagers.Count(v => v.CanWork && v.IsUnsettled)} adults {w.Villagers.Count(v => v.CanWork)}");
            _o.WriteLine($"ZZE {at} KNOWS {string.Join(" ", w.KnowledgeStates.GroupBy(k => k).Select(g => $"{g.Key}:{g.Count()}"))} "
                + $"left {w.Villagers.Count(v => v.LeftAtTick is not null)} masters {w.Villagers.Count(v => v.Alive && v.Skills.Any(k => k.Mastered))} "
                + $"young {w.Villagers.Count(v => v.Alive && v.AgeYears is >= 12 and < 25)} pinned {w.Villagers.Count(v => v.Alive && v.IsPinned)}");
            Names(w, at);
            Couples(w, at);
            FourFounders(w, at);
            Renamed(w, at);
            ThreeOfATrade(w, at);
            Birthdays(w, at);
            Houses(w, at);
            Cold(w, at);
            Green(w, at);
        }
    }

    private void Names(SimWorld w, string at)
    {
        foreach ((string what, Dictionary<string, string> map) in new[] { ("NAME", Exact), ("LOOSE", Loose) })
        {
            foreach (Villager v in w.Villagers)
            {
                foreach (string surname in new[] { v.Surname, w.BornTo(v) ?? string.Empty }.Distinct())
                {
                    if (!map.TryGetValue(surname, out string? trade))
                    {
                        continue;
                    }

                    ulong worked = 0;
                    ulong first = ulong.MaxValue;
                    foreach (Workplace p in w.Workplaces)
                    {
                        if (!p.IsSite && w.JobsCatalog.NameOf(p.Kind) == trade)
                        {
                            foreach (RollRow r in p.Roll.Where(r => r.VillagerId == v.Id))
                            {
                                worked += r.TicksWorked;
                                first = Math.Min(first, r.FirstTick);
                            }
                        }
                    }

                    int skilled = 0;
                    bool master = false;
                    foreach (JobKind kind in Enum.GetValues<JobKind>())
                    {
                        if (w.JobsCatalog.NameOf(kind) == trade && w.SkillGrownBy(kind) is SkillRow skill && v.FindProgressIn(skill.Id) is { } p)
                        {
                            skilled = p.Ticks;
                            master = p.Mastered;
                        }
                    }

                    if (worked > 0 || skilled > 0)
                    {
                        _o.WriteLine($"ZZE {at} {what} {v.FullName} ({(v.Surname == surname ? "now" : "born " + surname)}) {trade} "
                            + $"roll {worked / (double)w.Config.TicksPerYear:0.0}y skill {skilled / (double)w.Config.TicksPerYear:0.0}y {(master ? "MASTER " : string.Empty)}"
                            + $"from {(first == ulong.MaxValue ? "?" : Year(w, first).ToString())} {(v.Alive ? "alive" : "gone")} age {v.AgeYears}");
                    }
                }
            }
        }
    }

    private void Couples(SimWorld w, string at)
    {
        int couples = 0;
        var close = new List<string>();
        int longest = 0;
        string who = "";
        foreach (Villager a in w.Villagers)
        {
            if (a.PartnerId <= a.Id || w.FindVillager(a.PartnerId) is not Villager b)
            {
                continue;
            }

            couples++;
            if (a.DiedAtTick is ulong x && b.DiedAtTick is ulong y)
            {
                int days = (int)((x > y ? x - y : y - x) / (ulong)w.Config.TicksPerDay);
                int together = a.PairedAtTick != 0 ? (int)((Math.Min(x, y) - Math.Min(a.PairedAtTick, Math.Min(x, y))) / (ulong)w.Config.TicksPerYear) : -1;
                if (days <= 60)
                {
                    close.Add($"[{a.FullName} {a.AgeYears} {a.CauseOfDeath} & {b.FullName} {b.AgeYears} {b.CauseOfDeath} {days}d apart y{Year(w, Math.Max(x, y))} together {together}]");
                }
            }

            Villager? left = a.Alive && b.DiedAtTick is not null ? a : b.Alive && a.DiedAtTick is not null ? b : null;
            Villager gone = left == a ? b : a;
            if (left is not null)
            {
                int alone = (int)((w.Tick - gone.DiedAtTick!.Value) / (ulong)w.Config.TicksPerYear);
                if (alone > longest)
                {
                    (longest, who) = (alone, left.FullName);
                }
            }
        }

        _o.WriteLine($"ZZE {at} COUPLES {couples} bothgone within60d {close.Count} {string.Join(" ", close)}");
        _o.WriteLine($"ZZE {at} ALONE longest {longest} {who}");
    }

    private void FourFounders(SimWorld w, string at)
    {
        foreach (Villager v in w.Villagers.Where(v => v.ParentIds.First != 0).OrderBy(v => v.BirthTick).ThenBy(v => v.Id))
        {
            if (w.FamilyOf(v).Founders.Count(f => f.ArrivedAtTick == 0) >= 4)
            {
                _o.WriteLine($"ZZE {at} FOUR {v.FullName} born y{Year(w, (ulong)v.BirthTick)} gen {v.Generation} {(v.Alive ? "alive" : "gone")}");
                return;
            }
        }

        _o.WriteLine($"ZZE {at} FOUR none");
    }

    private void Renamed(SimWorld w, string at)
    {
        foreach (Workplace p in w.Workplaces.Where(p => p.GivenName is not null))
        {
            _o.WriteLine($"ZZE {at} RENAMED {p.Kind} '{p.BornAs}' -> '{p.Name}'");
        }

        foreach (StoreBuilding s in w.StoreBuildings.Where(p => p.GivenName is not null))
        {
            _o.WriteLine($"ZZE {at} RENAMED store {s.Kind} '{s.BornAs}' -> '{s.Name}'");
        }

        foreach (Household h in w.Households.Where(p => p.GivenName is not null))
        {
            _o.WriteLine($"ZZE {at} RENAMED house '{h.BornAs}' -> '{h.Name}'");
        }
    }

    private void ThreeOfATrade(SimWorld w, string at)
    {
        int need = 5 * w.Config.TicksPerYear;
        var hits = new List<string>();
        bool Has(Villager? v, int skill) => v?.FindProgressIn(skill) is { } p && p.Ticks >= need;
        foreach (Villager v in w.Villagers)
        {
            foreach (SkillProgress s in v.Skills.Where(s => s.Ticks >= need))
            {
                foreach (int p in new[] { v.ParentIds.First, v.ParentIds.Second })
                {
                    if (w.FindVillager(p) is Villager parent && Has(parent, s.SkillId))
                    {
                        foreach (int g in new[] { parent.ParentIds.First, parent.ParentIds.Second })
                        {
                            if (w.FindVillager(g) is Villager grand && Has(grand, s.SkillId))
                            {
                                hits.Add($"[{w.Config.SkillWithId(s.SkillId)?.YearsPhrase}: {grand.FullName} > {parent.FullName} > {v.FullName}, born y{Year(w, (ulong)Math.Max(0, v.BirthTick))}]");
                            }
                        }
                    }
                }
            }
        }

        _o.WriteLine($"ZZE {at} THREE {hits.Count} {string.Join(" ", hits.Take(4))}");
    }

    private void Birthdays(SimWorld w, string at)
    {
        int perSeason = w.Config.DaysPerSeason;
        var longest = new List<string>();
        int near = 0, born = 0;
        foreach (Villager v in w.Villagers.Where(v => v.BirthTick > 0 && v.ArrivedAtTick == 0).OrderBy(v => v.BirthTick))
        {
            born++;
            int day = DayOfYear(w, v.BirthTick) - (3 * perSeason) + 1;
            if (day == perSeason / 2)
            {
                longest.Add($"{v.FullName} y{Year(w, (ulong)v.BirthTick)}");
            }

            if (Math.Abs(day - (perSeason / 2)) <= 1)
            {
                near++;
            }
        }

        _o.WriteLine($"ZZE {at} LONGESTNIGHT births {born} on {longest.Count} within1 {near} {string.Join(", ", longest.Take(5))}");
        var onTheDay = w.Villagers.Where(v => v.DiedAtTick is ulong d && DayOfYear(w, (long)d) == DayOfYear(w, v.BirthTick)).Select(v => $"{v.FullName} {v.AgeYears} {v.CauseOfDeath} y{Year(w, v.DiedAtTick!.Value)}").ToList();
        _o.WriteLine($"ZZE {at} BIRTHDAY deaths {w.Villagers.Count(v => v.DiedAtTick is not null)} on {onTheDay.Count} {string.Join(", ", onTheDay.Take(4))}");
        var kids = w.Villagers.Select(v => (v, n: w.ChildrenOf(v.Id).Count)).OrderByDescending(k => k.n).FirstOrDefault();
        _o.WriteLine($"ZZE {at} CHILDREN most {kids.n} {kids.v?.FullName}");
    }

    private void Houses(SimWorld w, string at)
    {
        foreach (Household h in w.Households.Where(h => h.HasHome && w.LivingMembersOf(h) == 0))
        {
            ulong last = 0;
            foreach (int id in h.MemberIds)
            {
                if (w.FindVillager(id) is Villager m && m.HouseholdId == h.Id && m.GoneAtTick is ulong g)
                {
                    last = Math.Max(last, g);
                }
            }

            _o.WriteLine($"ZZE {at} EMPTY {h.Name} since y{Year(w, last)} firewood {h.Stockpile.Firewood}");
        }

        StoreBuilding? cart = w.StoreBuildings.FirstOrDefault(s => s.Kind == StoreKind.Cart);
        var founders = w.Villagers.Where(v => v.Founder && v.ArrivedAtTick == 0).ToList();
        bool gone = founders.All(f => !f.Alive);
        _o.WriteLine($"ZZE {at} CART {(cart is null ? "pulled down" : "stands")} founders {(gone ? "gone y" + Year(w, founders.Max(f => f.GoneAtTick ?? 0)) : "living")}");
    }

    private void Cold(SimWorld w, string at)
    {
        var froze = w.Villagers.Where(v => v.CauseOfDeath == CauseOfDeath.Cold && v.DiedAtTick is not null).OrderBy(v => v.DiedAtTick).ToList();
        _o.WriteLine($"ZZE {at} FROZE {froze.Count} {string.Join(" | ", froze.Take(4).Select(v => $"y{Year(w, v.DiedAtTick!.Value)} {v.Epitaph}"))}");
        int held(ContentmentCause c) => w.Villagers.Count(v => v.CanWork && (v.ContentmentCauses & (1 << (int)c)) != 0);
        _o.WriteLine($"ZZE {at} HELD " + string.Join(" ", Enum.GetValues<ContentmentCause>().Select(c => $"{c} {held(c)}")));
    }

    private void Green(SimWorld w, string at)
    {
        int width = w.Map.Width, height = w.Map.Height;
        int mx = w.Map.MinX, my = w.Map.MinY;
        var taken = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var t = new GridPos(x + mx, y + my);
                taken[x, y] = w.Map.TerrainAt(t) != Terrain.Grass || w.SomethingStandsAt(t) || w.Zones.WorkGroundOwner(t) != 0;
            }
        }

        foreach (Household h in w.Households)
        {
            foreach (GridPos t in h.FencedTiles)
            {
                if (w.Map.Contains(t))
                {
                    taken[t.X - mx, t.Y - my] = true;
                }
            }
        }

        var lived = w.Households.Where(h => h.HomeTile is not null && w.LivingMembersOf(h) > 0).Select(h => (T: new GridPos(h.HomeTile!.Value.X - mx, h.HomeTile!.Value.Y - my), At: h.HomeRaisedAtTick)).ToList();
        // Where a fire could stand: the open three-by-three with the most homes inside twelve steps of its middle, as the crow flies.
        (int Homes, GridPos At) best = (-1, default);
        for (int x = 0; x + 3 <= width; x++)
        {
            for (int y = 0; y + 3 <= height; y++)
            {
                bool clear = true;
                for (int i = 0; i < 9 && clear; i++)
                {
                    clear = !taken[x + (i % 3), y + (i / 3)];
                }

                if (clear)
                {
                    int count = lived.Count(h => Math.Abs(h.T.X - x - 1) + Math.Abs(h.T.Y - y - 1) <= 12);
                    if (count > best.Homes)
                    {
                        best = (count, new GridPos(x + 1, y + 1));
                    }
                }
            }
        }

        int Within(int reach) => lived.Count(h => Math.Abs(h.T.X - best.At.X) + Math.Abs(h.T.Y - best.At.Y) <= reach);
        _o.WriteLine($"ZZE {at} STANDS ({best.At.X + mx},{best.At.Y + my}) homes {lived.Count} within12 {Within(12)} within20 {Within(20)} within30 {Within(30)}");
        foreach ((int size, int need, int near) in new[] { (3, 4, 5), (4, 4, 5), (4, 6, 5), (5, 4, 5), (5, 6, 5), (5, 6, 7), (6, 6, 7) })
        {
            int spots = 0, most = 0;
            string where = "";
            for (int x = 0; x + size <= width; x++)
            {
                for (int y = 0; y + size <= height; y++)
                {
                    bool open = true;
                    for (int i = 0; i < size && open; i++)
                    {
                        for (int j = 0; j < size && open; j++)
                        {
                            open = !taken[x + i, y + j];
                        }
                    }

                    if (!open)
                    {
                        continue;
                    }

                    var round = lived.Where(h => h.T.X >= x - near && h.T.X < x + size + near && h.T.Y >= y - near && h.T.Y < y + size + near).ToList();
                    bool sides = round.Any(h => h.T.X < x) && round.Any(h => h.T.X >= x + size) && round.Any(h => h.T.Y < y) && round.Any(h => h.T.Y >= y + size);
                    if (sides && round.Count >= need)
                    {
                        spots++;
                        if (round.Count > most)
                        {
                            most = round.Count;
                            ulong[] raised = round.Select(h => h.At).OrderBy(t => t).ToArray();
                            where = $"({x + mx},{y + my}) homes {round.Count} by y{Year(w, raised[need - 1])}";
                        }
                    }
                }
            }

            _o.WriteLine($"ZZE {at} GREEN {size}x{size} need {need} within {near}: spots {spots} {where}");
        }
    }

    // What the village's own chronicle holds, for writing a song from.
    [Fact]
    public void Tell()
    {
        if (Environment.GetEnvironmentVariable("ZZ_PICK") is null)
        {
            return;
        }

        foreach ((string name, SimLoop loop) in Valleys())
        {
            SimWorld w = loop.World;
            foreach (var line in w.TheValleysHistory())
            {
                _o.WriteLine($"ZZH {name} {line}");
            }

            foreach (Villager v in w.Villagers)
            {
                _o.WriteLine($"ZZL {v.Id} {v.FullName} born y{(v.BirthTick >= 0 ? Year(w, (ulong)v.BirthTick) : 0)} gen {v.Generation} {(v.Alive ? "alive" : "gone")} age {v.AgeYears} {v.Epitaph} || " + string.Join(" / ", w.LifeOf(v).Select(l => l.ToString())));
            }
        }
    }

    // The village drawn in letters, for looking at: h a lived-in home, H an empty one, b any other building, = paving, w given ground, . open grass, t trees, ~ water.
    [Fact]
    public void Draw()
    {
        if (Environment.GetEnvironmentVariable("ZZ_PICK") is null)
        {
            return;
        }

        foreach ((string name, SimLoop loop) in Valleys())
        {
            SimWorld w = loop.World;
            var homes = w.Households.Where(h => h.HomeTile is not null).ToList();
            int x0 = homes.Min(h => h.HomeTile!.Value.X) - 8, x1 = homes.Max(h => h.HomeTile!.Value.X) + 8;
            int y0 = homes.Min(h => h.HomeTile!.Value.Y) - 8, y1 = homes.Max(h => h.HomeTile!.Value.Y) + 8;
            _o.WriteLine($"ZZD {name} from ({x0},{y0})");
            for (int y = Math.Max(w.Map.MinY, y0); y <= Math.Min(w.Map.MinY + w.Map.Height - 1, y1); y++)
            {
                var row = new System.Text.StringBuilder();
                for (int x = Math.Max(w.Map.MinX, x0); x <= Math.Min(w.Map.MinX + w.Map.Width - 1, x1); x++)
                {
                    var t = new GridPos(x, y);
                    Household? home = homes.FirstOrDefault(h => h.HomeTile == t);
                    row.Append(home is not null ? (w.LivingMembersOf(home) > 0 ? 'h' : 'H')
                        : w.Paths.PavedAt(t) != 0 ? '=' : w.SomethingStandsAt(t) ? 'b' : w.Zones.WorkGroundOwner(t) != 0 ? 'w'
                        : w.Map.TerrainAt(t) switch { Terrain.Grass => '.', Terrain.Water => '~', Terrain.Forest => 't', _ => ',' });
                }

                _o.WriteLine($"ZZD {row}");
            }
        }
    }

    [Fact]
    public void Quiet()
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable("ZZ_YEARS"), out int years))
        {
            return;
        }

        foreach ((string name, SimLoop loop) in Valleys())
        {
            SimWorld w = loop.World;
            int perDay = w.Config.TicksPerDay;
            var quiet = new SortedDictionary<int, int>();
            var leastOut = new SortedDictionary<int, int>();
            ulong end = w.Tick + ((ulong)years * (ulong)w.Config.TicksPerYear);
            while (w.Tick < end && loop.Fault is null)
            {
                loop.Step(1);
                if (w.Tick % (ulong)w.Config.TicksPerSeason == 0)
                {
                    int held(ContentmentCause c) => w.Villagers.Count(v => v.CanWork && (v.ContentmentCauses & (1 << (int)c)) != 0);
                    _o.WriteLine($"ZZW {name} y{w.Clock.Year} {w.Clock.Season} adults {w.Villagers.Count(v => v.CanWork)} unsettled {w.Villagers.Count(v => v.CanWork && v.IsUnsettled)} "
                        + $"any {w.Villagers.Count(v => v.CanWork && v.ContentmentCauses != 0)} cold {held(ContentmentCause.ColdWinter)} fire {held(ContentmentCause.FireOut)} walk {held(ContentmentCause.FarWalk)} "
                        + $"death {held(ContentmentCause.DeathInTheFamily)} jar {held(ContentmentCause.DryJar)} roof {held(ContentmentCause.NoRoof)} fw {w.InStores(Goods.Firewood)} short {LabourQuota.FirewoodShortfall(w)} pop {w.Population}");
                }

                if (w.Clock.Season != Season.Winter || w.Tick % (ulong)perDay != 0)
                {
                    continue;
                }

                if (w.Clock.DayOfSeason == w.Config.DaysPerSeason / 2)
                {
                    var dark = w.Households.Where(h => h.HasHome && w.LivingMembersOf(h) == 0 && h.Stockpile.Firewood > 0).Select(h => $"{h.Name}:{h.Stockpile.Firewood}");
                    _o.WriteLine($"ZZM {name} y{w.Clock.Year} midwinter fw {w.InStores(Goods.Firewood)} short {LabourQuota.FirewoodShortfall(w)} dark {string.Join(" ", dark)}");
                }

                int outside = 0;
                foreach (Villager v in w.Villagers)
                {
                    if (v.Alive && v.Tile != w.HomePlaceOf(v))
                    {
                        outside++;
                    }
                }

                leastOut[w.Clock.Year] = Math.Min(leastOut.GetValueOrDefault(w.Clock.Year, 999), outside);
                if (outside == 0)
                {
                    quiet[w.Clock.Year] = quiet.GetValueOrDefault(w.Clock.Year) + 1;
                }
            }

            _o.WriteLine($"ZZQ {name} to y{w.Clock.Year} pop {w.Population} quiet {string.Join(" ", quiet.Select(q => $"y{q.Key}:{q.Value}"))} least {string.Join(" ", leastOut.Select(q => $"y{q.Key}:{q.Value}"))}");
        }
    }
}

using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>One founder's block on the Records window's Founders tab (W13, `town-hall.md §12.3`).</summary>
/// <param name="Name">Their full name.</param>
/// <param name="Trade">The trade they gave most years to — <i>"41 years a farmer"</i>.</param>
/// <param name="Lived">How long they lived here — <i>"46 years here"</i>.</param>
/// <param name="Ended">How it ended and when — <i>"died of old age in Year 46, at 67"</i>, or <i>"still living, at 58"</i>.</param>
/// <param name="LiesAt">Where they lie — <i>"lies in the old cemetery"</i> — or empty.</param>
public sealed record FounderRecord(string Name, string Trade, string Lived, string Ended, string LiesAt);

/// <summary>One entry on a Collections shelf (§12.4): met or not, the year it was first met, and who.</summary>
/// <param name="Name">What it is — <i>"Granary"</i>, <i>"Crop rotation"</i>, <i>"Master forager"</i>.</param>
/// <param name="Met">Whether the village has met it — a faded blank when not (Joe's call 2, D1122).</param>
/// <param name="When">The year first met — <i>"Year 31"</i>, <i>"before the records"</i> — or empty while not met.</param>
/// <param name="Note">Who, or what it takes while not met — <i>"Hattie Green"</i>, <i>"needs a master farmer"</i>; or the lost line.</param>
/// <param name="Lost">A technique the village knew once and lost — <i>"we knew this once — it went with Mabel"</i>.</param>
public sealed record ShelfEntry(string Name, bool Met, string When, string Note, bool Lost = false);

/// <summary>One of the five Collections shelves (§12.4).</summary>
public sealed record RecordShelf(string Title, IReadOnlyList<ShelfEntry> Entries)
{
    /// <summary>How many of the shelf's entries the village has met.</summary>
    public int Met => Entries.Count(e => e.Met);
}

/// <summary>One technique's row on the Knowledge tab (§12.5, `tech-tree.md §8`'s columns).</summary>
/// <param name="Name">The technique's name.</param>
/// <param name="Trade">The trade it belongs to — <i>"Farming"</i>.</param>
/// <param name="State"><i>worked out</i>, <i>written down</i>, <i>lost</i> or <i>not worked out</i>.</param>
/// <param name="Carriers">Who carries it, names and ages — <i>"Mabel (68), Tom (40)"</i> — or <i>"nobody"</i>.</param>
/// <param name="Best">The carrier with the most years in the trade; empty when nobody carries it.</param>
/// <param name="Written">The library that holds it, <i>"not yet"</i>, or <i>"cannot be written down"</i>.</param>
/// <param name="AtRisk">The warning when one living soul carries it unwritten, or only the old do; null otherwise.</param>
/// <param name="Lost">For a technique the village knew and lost, <i>"We knew this once — it went with Mabel."</i>; null otherwise.</param>
public sealed record KnowledgeRow(string Name, string Trade, string State, string Carriers, string Best, string Written, string? AtRisk, string? Lost = null);

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The hall's records, in words (W13, `town-hall.md §12.3–12.5`)
    // ---------------------------------------------------------------
    //
    // ⭐ The view's Records window writes these and decides nothing — so a guard can read every sentence, and the probe can
    // pose a full window without a hall standing. Read when the window is opened and when the village changes, never a frame
    // at a time (CLAUDE.md).

    /// <summary>The Founders tab (§12.3): a block each, oldest-numbered first.</summary>
    public List<FounderRecord> FoundersRecord()
    {
        var list = new List<FounderRecord>();
        foreach (Villager v in Villagers.Where(v => v.Founder))
        {
            list.Add(new FounderRecord(v.FullName, TheirTrade(v), YearsHere(v), HowItEnded(v), WhereTheyLie(v)));
        }

        return list;
    }

    /// <summary>The line under the founders (§12.3) — the village they left: <i>"Since them: 121 born or come here; 90 alive."</i></summary>
    public string SinceTheFounders()
    {
        int since = Villagers.Count(v => !v.Founder);
        int alive = Villagers.Count(v => !v.Founder && v.Alive);
        return $"Since them: {since} born or come here; {alive} alive.";
    }

    /// <summary>The trade a villager gave most years to — the skill with the most ticks held.</summary>
    private string TheirTrade(Villager v)
    {
        SkillProgress? most = null;
        foreach (SkillProgress p in v.Skills)
        {
            if (most is null || p.Ticks > most.Ticks)
            {
                most = p;
            }
        }

        if (most is null || most.Ticks <= 0 || Config.SkillWithId(most.SkillId) is not SkillRow skill)
        {
            return "no one trade";
        }

        string who = WithArticle(JobsCatalog.NameOf(skill.GrownBy));
        int years = most.Ticks / Math.Max(1, Config.TicksPerYear);
        return years switch
        {
            0 => $"less than a year {who}",
            1 => $"a year {who}",
            _ => $"{years} years {who}",
        };
    }

    private string YearsHere(Villager v)
    {
        ulong until = v.GoneAtTick ?? Tick;
        ulong from = JoinedAtTick(v);
        int years = until > from ? (int)((until - from) / (ulong)Math.Max(1, Config.TicksPerYear)) : 0;
        return years == 1 ? "a year here" : $"{years} years here";
    }

    private string HowItEnded(Villager v)
    {
        if (v.Alive)
        {
            return $"still living, at {v.AgeYears}";
        }

        if (v.LeftAtTick is ulong left)
        {
            return $"left the valley in Year {SimClock.FromTick(left, Config).Year}, at {v.AgeYears}";
        }

        string how = v.CauseOfDeath switch
        {
            CauseOfDeath.OldAge => "died of old age",
            CauseOfDeath.Starvation => "starved",
            CauseOfDeath.Cold => "died of the cold",
            CauseOfDeath.Fever => "died of a fever",
            _ => "died",
        };
        return v.DiedAtTick is ulong died ? $"{how} in Year {SimClock.FromTick(died, Config).Year}, at {v.AgeYears}" : $"{how}, at {v.AgeYears}";
    }

    private string WhereTheyLie(Villager v) =>
        v.GraveAt != 0 && FindWorkplace(v.GraveAt) is Workplace cemetery ? $"lies in the {cemetery.Name}"
        : v.DiedAtTick is not null ? "lies in no cemetery"
        : string.Empty;

    /// <summary>The year a first was met in — <i>"Year 31"</i> — or <i>"before the records"</i> on a save older than them.</summary>
    private string YearMet(ulong tick) =>
        tick == BeforeTheRecords ? "before the records" : $"Year {SimClock.FromTick(tick, Config).Year}";

    private string NameOfVillager(int id) => FindVillager(id)?.FullName ?? string.Empty;

    /// <summary>The Collections tab (§12.4): five shelves, every entry met or a blank — memory, never machinery.</summary>
    public List<RecordShelf> Shelves() => new()
    {
        new RecordShelf("Buildings", BuildingsShelf()),
        new RecordShelf("Fields and beasts", FieldsAndBeastsShelf()),
        new RecordShelf("Techniques", TechniquesShelf()),
        new RecordShelf("Masters", MastersShelf()),
        new RecordShelf("Gifts", GiftsShelf()),
    };

    /// <summary>
    /// Every kind of building in the data but the ground's own marks (a pile, a fence, the roads) and the gifts, which
    /// have their own shelf.
    /// </summary>
    private List<ShelfEntry> BuildingsShelf()
    {
        var list = new List<ShelfEntry>();
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            if (!BuildingsCatalog.Has((int)kind) || IsAGift(kind) || kind is BuildingKind.Pile or BuildingKind.PastureFence
                or BuildingKind.GravelRoad or BuildingKind.CobbledRoad)
            {
                continue;
            }

            string name = Capitalised(BuildingsCatalog.NameOf(kind));
            list.Add(FirstRaisedAtTick(kind) is ulong at ? new ShelfEntry(name, true, YearMet(at), string.Empty) : new ShelfEntry(name, false, string.Empty, string.Empty));
        }

        return list;
    }

    private static bool IsAGift(BuildingKind kind) =>
        kind is BuildingKind.Library or BuildingKind.TownHall or BuildingKind.Fountain or BuildingKind.ShiningRock;

    /// <summary>Every food the village can bring in — gathered, sown, caught, hunted, baked — then every beast it can keep.</summary>
    private List<ShelfEntry> FieldsAndBeastsShelf()
    {
        var list = new List<ShelfEntry>();
        foreach (Goods goods in GoodsCatalog.EdibleGoods)
        {
            string name = Capitalised(GoodsCatalog.NameOf(goods));
            list.Add(FirstBroughtInAtTick(goods) is ulong at ? new ShelfEntry(name, true, YearMet(at), string.Empty) : new ShelfEntry(name, false, string.Empty, string.Empty));
        }

        foreach (AnimalRow animal in Config.Animals)
        {
            string name = Capitalised(animal.Plural);
            list.Add(FirstKeptAtTick(animal.Id) is ulong at ? new ShelfEntry(name, true, YearMet(at), "kept") : new ShelfEntry(name, false, string.Empty, string.Empty));
        }

        return list;
    }

    /// <summary>
    /// Every technique: worked out (when, by whom — the library's record first, it is the one written down), lost (<i>"we
    /// knew this once — it went with Mabel"</i>), or not yet — its name faded, with what it takes (Joe's call 2, D1122).
    /// </summary>
    private List<ShelfEntry> TechniquesShelf()
    {
        var list = new List<ShelfEntry>();
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            TechniqueRow row = TechniquesCatalog[id];
            string name = Capitalised(row.Name);
            if (FirstKnownOf(id) is not FirstKnown known)
            {
                list.Add(new ShelfEntry(name, false, string.Empty, $"needs a master {TradeOf(row.Skill)}"));
                continue;
            }

            LibraryRecord? written = WrittenRecordOf(id);
            string when = written is LibraryRecord r ? $"Year {r.FoundInYear}" : YearMet(known.Tick);
            string who = written is LibraryRecord w ? w.FoundBy : NameOfVillager(known.FinderId);
            if (KnowledgeStates[id] == KnowledgeState.Unknown)
            {
                string wentWith = NameOfVillager(LastKnowerIds[id]);
                list.Add(new ShelfEntry(name, true, when,
                    wentWith.Length > 0 ? $"we knew this once — it went with {wentWith}" : "we knew this once", Lost: true));
            }
            else
            {
                list.Add(new ShelfEntry(name, true, when, who));
            }
        }

        return list;
    }

    /// <summary>The trade a skill makes a master of — <i>"farmer"</i> — by the job that grows it.</summary>
    private string TradeOf(int skillId) =>
        Config.SkillWithId(skillId) is SkillRow skill ? JobsCatalog.NameOf(skill.GrownBy) : "hand";

    /// <summary>The library record of a technique, the first library's that holds it; null when none does.</summary>
    private LibraryRecord? WrittenRecordOf(int techniqueId)
    {
        foreach (Library library in Libraries)
        {
            foreach (LibraryRecord record in library.Records)
            {
                if (record.TechniqueId == techniqueId)
                {
                    return record;
                }
            }
        }

        return null;
    }

    private List<ShelfEntry> MastersShelf()
    {
        var list = new List<ShelfEntry>();
        foreach (SkillRow skill in Config.Skills)
        {
            string name = $"Master {JobsCatalog.NameOf(skill.GrownBy)}";
            list.Add(FirstMasterOf(skill.Id) is FirstMaster m
                ? new ShelfEntry(name, true, YearMet(m.Tick), NameOfVillager(m.VillagerId))
                : new ShelfEntry(name, false, string.Empty, string.Empty));
        }

        return list;
    }

    private List<ShelfEntry> GiftsShelf()
    {
        var list = new List<ShelfEntry>();
        foreach (BuildingKind kind in new[] { BuildingKind.Library, BuildingKind.TownHall, BuildingKind.Fountain, BuildingKind.ShiningRock })
        {
            if (!BuildingsCatalog.Has((int)kind))
            {
                continue;
            }

            string name = Capitalised(BuildingsCatalog.NameOf(kind));
            string note = kind == BuildingKind.ShiningRock && ShiningRockFinderId is int finder ? $"found by {NameOfVillager(finder)}" : string.Empty;
            list.Add(FirstRaisedAtTick(kind) is ulong at ? new ShelfEntry(name, true, YearMet(at), note) : new ShelfEntry(name, false, string.Empty, string.Empty));
        }

        return list;
    }

    /// <summary>
    /// The Knowledge tab (§12.5, `tech-tree.md §8`): a row a technique — its trade, its state, who carries it and the best
    /// of them, where it is written, and the at-risk line when one living soul carries an unwritten one, or only the old do.
    /// </summary>
    public List<KnowledgeRow> KnowledgeRoster()
    {
        var rows = new List<KnowledgeRow>();
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            TechniqueRow row = TechniquesCatalog[id];
            string name = Capitalised(row.Name);
            string trade = Config.SkillWithId(row.Skill)?.Name ?? string.Empty;
            List<Villager> carriers = KnowledgeStates[id] == KnowledgeState.Unknown
                ? new List<Villager>()
                : Villagers.Where(v => v.Alive && Carries(v, row)).ToList();
            bool written = IsWrittenDown(id);
            string state = KnowledgeStates[id] != KnowledgeState.Unknown ? (written ? "written down" : "worked out")
                : FirstKnownOf(id) is not null ? "lost"
                : "not worked out";

            const int named = 4;
            string carried = carriers.Count == 0 ? "nobody"
                : string.Join(", ", carriers.Take(named).Select(v => $"{v.Name} ({v.AgeYears})"))
                  + (carriers.Count > named ? $" and {carriers.Count - named} more" : string.Empty);
            Villager? best = carriers.OrderByDescending(v => v.FindProgressIn(row.Skill)?.Ticks ?? 0).ThenBy(v => v.Id).FirstOrDefault();
            string where = !row.Recordable ? "cannot be written down"
                : written ? Libraries.First(l => l.Holds(id)).Name
                : "not yet";

            string? atRisk = null;
            if (carriers.Count == 1 && !written)
            {
                Villager only = carriers[0];
                atRisk = $"{only.Name}, {only.AgeYears}, is the only one who knows {row.Name.ToLowerInvariant()}, and it is not written down.";
            }
            else if (carriers.Count > 1 && !written && carriers.All(v => v.LifeStage == LifeStage.Elder))
            {
                atRisk = $"Only the old know {row.Name.ToLowerInvariant()}, and it is not written down.";
            }

            string? lost = null;
            if (state == "lost")
            {
                string wentWith = NameOfVillager(LastKnowerIds[id]);
                lost = wentWith.Length > 0 ? $"We knew this once — it went with {wentWith}." : "We knew this once.";
            }

            rows.Add(new KnowledgeRow(name, trade, state, carried, best?.Name ?? string.Empty, where, atRisk, lost));
        }

        return rows;
    }
}

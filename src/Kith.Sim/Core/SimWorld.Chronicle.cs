using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>What made a year hard (`chronicle.md §5.3`): kept as it happens, for the valley's history.</summary>
public enum HardYearKind
{
    /// <summary>A dry year — drought's withered fields (W8).</summary>
    Dry,

    /// <summary>A blight on the crop (W8 piece 2).</summary>
    Blight,

    /// <summary>A fire that burnt something down (W8 piece 2, build B) — one put out at a well is not a hard year.</summary>
    Fire,
}

/// <summary>One hard year: which year, and what made it so.</summary>
public readonly record struct HardYear(int Year, HardYearKind Kind);

/// <summary>One line of the valley's history (`chronicle.md §3.4`): a year, and what happened in it.</summary>
public sealed record HistoryLine(int Year, string Text);

/// <summary>
/// One family on the Chronicle's People page (`chronicle.md §3.5`, piece 4, D1150): everyone who has borne a surname in the valley, the
/// living and the gone, each eldest first.
/// </summary>
public sealed record FamilyLine(string Surname, IReadOnlyList<Villager> Living, IReadOnlyList<Villager> Gone);

/// <summary>How a line of the village tree began (`chronicle.md §3.6`, call 6): the cart, a re-founding, a band, a letter — or a piece
/// whose parents were not recorded (call 9).</summary>
public enum TreeLineKind
{
    /// <summary>A founding couple, with the cart in Year 1.</summary>
    Cart,

    /// <summary>A couple of the re-founders, come to the empty valley (D567).</summary>
    Refounders,

    /// <summary>A band that walked in — everyone who came the same day.</summary>
    Band,

    /// <summary>One relative who came up the valley at a letter (D863).</summary>
    Letter,

    /// <summary>Born here before the valley kept its families (an older save, §2.5): a piece of its own, never guessed into place.</summary>
    NotRecorded,
}

/// <summary>
/// One place on the village tree (§3.6): a person alone, or a couple drawn once (call 7) with the children who hang from their knot,
/// eldest first. A <i>stub</i> (<see cref="StubWith"/> set) is the other partner of a couple drawn elsewhere, named small under their
/// own parents: <i>"→ with the Coopers"</i>.
/// </summary>
public sealed record TreePlace(Villager Person, Villager? Partner, Villager? StubWith, IReadOnlyList<TreePlace> Children);

/// <summary>
/// One line of the village tree (§3.6, call 6): its banner, the generation row its heads stand in, the heads (each a place, and the
/// tree below it), how many people it draws in full, and whether anyone in it lives — a line with nobody is folded to a bud at the foot.
/// </summary>
public sealed record TreeLine(TreeLineKind Kind, string Banner, int Row, IReadOnlyList<TreePlace> Heads, int People, bool AnyoneAlive);

/// <summary>A child on a person's page (§3.2): who, and how many children of their own the valley knows of.</summary>
public readonly record struct ChildOnThePage(Villager Child, int Grandchildren);

/// <summary>
/// One person's family as their page draws it (`chronicle.md §3.2`, D1146): their parents and their partner's — empty where not
/// recorded — the couple, their children eldest first, the person's grandparents named above, their siblings, and the founders they
/// are descended from. Every one a villager, living or dead; the view lays it out.
/// </summary>
public sealed record FamilyOnThePage(
    Villager Person,
    Villager? Partner,
    IReadOnlyList<Villager> Parents,
    IReadOnlyList<Villager> PartnersParents,
    IReadOnlyList<Villager> Grandparents,
    IReadOnlyList<ChildOnThePage> Children,
    IReadOnlyList<Villager> Siblings,
    IReadOnlyList<Villager> Founders);

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The chronicle (`specs/chronicle.md`, D1130–D1137)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ STATISTICS, NOT STATE — W13's records' footing (`SimWorld.Records.cs`). Each child's parents, when a couple paired,
    // when a trade was mastered, the death's sentence and the hard years are kept so the game can tell a life and the valley
    // back; nothing in the sim reads them yet. **So they are saved and NOT hashed, and no golden moves** (§5.4). ⛔ The day the
    // sim reads one — the kin bar (call 2) will read the parents — what it decides is hashed (`PartnerId` is), and a guard
    // asserts the gap (`ChronicleTests`).
    //
    // ⭐ THE CHILDREN-OF INDEX IS DERIVED: rebuilt on load from the parents, kept where a birth happens (CLAUDE.md, D335) —
    // never hashed, never saved.

    private readonly List<HardYear> _hardYears = new();
    private readonly Dictionary<int, List<int>> _childrenOf = new();

    /// <summary>The valley's hard years, in the order they came (§5.3).</summary>
    public IReadOnlyList<HardYear> HardYears => _hardYears;

    /// <summary>
    /// When the chronicle began keeping: 0 in a game begun on this build; the load's tick on a save older than it (§5.2) —
    /// before it, a couple's pairing year, a mastery's age and the hard years were not written down.
    /// </summary>
    public ulong ChronicleKeptSinceTick { get; private set; }

    /// <summary>Each child of a villager, by id, eldest first — from the parents kept (§5.1). Empty when none are known.</summary>
    public IReadOnlyList<int> ChildrenOf(int villagerId) =>
        _childrenOf.TryGetValue(villagerId, out List<int>? children) ? children : Array.Empty<int>();

    /// <summary>
    /// Whether two villagers are too near kin to pair (§6, call 2, D1141): a parent shared (siblings — which the household rule already
    /// keeps apart), a grandparent shared (first cousins, half or whole), or one's parent the other's grandparent (an aunt or uncle and a
    /// niece or nephew). ⚠️ It sees only what is recorded: a villager whose parents were not kept is nobody's kin here, and kin by letter
    /// — a relative of a degree the sim does not know — are left as they are (§1.1: never a guessed degree).
    /// </summary>
    public bool AreKin(Villager a, Villager b)
    {
        if (a.ParentIds.First == 0 || b.ParentIds.First == 0)
        {
            return false;
        }

        (int, int) ap = a.ParentIds;
        (int, int) bp = b.ParentIds;
        if (Shares(ap, bp))
        {
            return true;
        }

        (int, int, int, int) ag = GrandparentsOf(ap);
        (int, int, int, int) bg = GrandparentsOf(bp);
        return Shares(ag, bg) || Shares(ap, bg) || Shares(bp, ag);
    }

    /// <summary>
    /// The card's family line (§6, §1.1): while a grown villager waits because everyone free is kin; else the widowed's mourning, a
    /// child left with nobody, or whom an orphan went to live with (`family.md §3`, D1372) — null otherwise.
    /// </summary>
    public string? PartnerNoteFor(Villager v) =>
        HouseholdSystem.IsSeekingAHome(v, Config)
        && HouseholdSystem.FindPartner(this, v, Config, Villagers.Count, out bool kin) is null && kin
            ? "Waiting for a partner — everyone free to pair is kin."
            : WidowedNote(v) ?? AloneAtHome(v) ?? TakenInNote(v);

    private (int, int, int, int) GrandparentsOf((int First, int Second) parents)
    {
        (int a, int b) = FindVillager(parents.First)?.ParentIds ?? (0, 0);
        (int c, int d) = FindVillager(parents.Second)?.ParentIds ?? (0, 0);
        return (a, b, c, d);
    }

    private static bool Shares((int, int) x, (int, int) y) =>
        Shares((x.Item1, x.Item2, 0, 0), (y.Item1, y.Item2, 0, 0));

    private static bool Shares((int, int) x, (int, int, int, int) y) =>
        Shares((x.Item1, x.Item2, 0, 0), y);

    private static bool Shares((int, int, int, int) x, (int, int, int, int) y)
    {
        ReadOnlySpan<int> xs = [x.Item1, x.Item2, x.Item3, x.Item4];
        ReadOnlySpan<int> ys = [y.Item1, y.Item2, y.Item3, y.Item4];
        foreach (int i in xs)
        {
            if (i != 0 && ys.Contains(i))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A child is born: kept in the children-of index, where the birth happens (§5.1).</summary>
    internal void NoteTheChild(Villager child)
    {
        AddToTheChildren(child.ParentIds.First, child.Id);
        AddToTheChildren(child.ParentIds.Second, child.Id);
    }

    private void AddToTheChildren(int parentId, int childId)
    {
        if (parentId == 0)
        {
            return;
        }

        if (!_childrenOf.TryGetValue(parentId, out List<int>? children))
        {
            children = new List<int>();
            _childrenOf[parentId] = children;
        }

        children.Add(childId);
    }

    /// <summary>A hard year, noted where it is decided (§5.3) — once a year a kind.</summary>
    internal void NoteAHardYear(HardYearKind kind)
    {
        var year = new HardYear(Clock.Year, kind);
        if (!_hardYears.Contains(year))
        {
            _hardYears.Add(year);
        }
    }

    // ---------------------------------------------------------------
    //  Save and load
    // ---------------------------------------------------------------

    private JsonObject ChronicleToSave()
    {
        var hard = new List<int>(_hardYears.Count * 2);
        foreach (HardYear h in _hardYears)
        {
            hard.Add(h.Year);
            hard.Add((int)h.Kind);
        }

        return new JsonObject
        {
            ["since"] = SaveWriter.Hex(ChronicleKeptSinceTick),
            ["hard_count"] = _hardYears.Count,
            ["hard"] = SaveWriter.PackedInts(hard),
        };
    }

    /// <summary>
    /// The chronicle back from a save; from a save older than it, the parents filled in where they are certain (§5.2) and the
    /// keeping begun at the load. Then the children-of index, from the parents either way.
    /// </summary>
    private void ReadTheChronicle(SaveReader? chronicle)
    {
        if (chronicle is null)
        {
            ChronicleKeptSinceTick = Tick;
            FillInTheParents();
        }
        else
        {
            ChronicleKeptSinceTick = chronicle.ULong("since");
            var hard = new int[chronicle.Int("hard_count") * 2];
            chronicle.IntsInto("hard", hard);
            for (int i = 0; i < hard.Length; i += 2)
            {
                _hardYears.Add(new HardYear(hard[i], (HardYearKind)hard[i + 1]));
            }
        }

        RebuildTheChildren();
    }

    private void RebuildTheChildren()
    {
        _childrenOf.Clear();
        for (int i = 0; i < Villagers.Count; i++)
        {
            NoteTheChild(Villagers[i]);
        }
    }

    /// <summary>
    /// ⭐ THE FILL-IN, ON A SAVE OLDER THAN THE CHRONICLE (§2.5, §5.2) — certain, or nothing. Nobody leaves home but by pairing
    /// (D1131), so a villager born here and never paired still stands on the list of the household they were born to; their
    /// parents are <b>the one couple</b> on that list who were of their surname, of an age to have them (the fertile years)
    /// and not gone when they were born. Where none or more than one fits, nothing is guessed. Measured on his two long saves
    /// against the truth: 315 right, none wrong.
    /// <para>⚠️ <b>Since D1372 an orphan is taken in by kin and a widow weds again</b>, so "the couple at home" is no longer
    /// certain for one who went to live elsewhere or under a remarried roof: nothing is guessed for them. No save older than
    /// the chronicle holds either (both are D1372's, after it), so on a real older save this changes nothing — it keeps the
    /// fill-in honest about its own premise (D1373).</para>
    /// </summary>
    private void FillInTheParents()
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (ParentsCertainOf(v) is (int a, int b))
            {
                v.ParentIds = (a, b);
            }
        }
    }

    /// <summary>The fill-in for one villager (§5.2): the one couple that fits, or null.</summary>
    internal (int, int)? ParentsCertainOf(Villager v)
    {
        if (v.ParentIds.First != 0 || v.Founder || v.ArrivedAtTick != 0 || v.CameByLetterOf != 0 || v.BirthTick <= 0
            || v.PartnerId != 0 || v.WentToLiveWith != 0 || FindHousehold(v.HouseholdId) is not Household home)
        {
            return null;
        }

        (int, int)? found = null;
        foreach (int xId in home.MemberIds)
        {
            if (xId == v.Id || FindVillager(xId) is not Villager x || x.PartnerId == 0 || x.PartnerId < x.Id
                || FindVillager(x.PartnerId) is not Villager y || !home.MemberIds.Contains(y.Id)
                || !CouldHaveHad(x, v) || !CouldHaveHad(y, v))
            {
                continue;
            }

            if (found is not null || x.FormerPartners.Count > 0 || y.FormerPartners.Count > 0)
            {
                return null;
            }

            found = (x.Id, y.Id);
        }

        return found;
    }

    private bool CouldHaveHad(Villager parent, Villager child)
    {
        long age = (child.BirthTick - parent.BirthTick) / Config.TicksPerYear;
        ulong gone = parent.GoneAtTick ?? ulong.MaxValue;
        return parent.Surname == child.Surname && age >= Config.FertilityMinAge && age <= Config.FertilityMaxAge
            && gone >= (ulong)child.BirthTick;
    }

    // ---------------------------------------------------------------
    //  The readers (`chronicle.md §3.1`, §3.4) — worked out each time from what is kept, never kept as text
    // ---------------------------------------------------------------

    /// <summary>The head of a person's page — <i>"Anna Cooper · 58 · second generation in the valley"</i>.</summary>
    public string LifeHeading(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        return $"{v.FullName} · {v.AgeYears} · {GenerationWords(v.Generation)} generation in the valley";
    }

    /// <summary>
    /// ⭐ A life in a few lines (§3.1): born (when, to whom — or how they came), paired (with whom, when; children, living),
    /// their trades (longest first; a master, by what age), and how it ended — each clause from a kept fact, and never what
    /// the sim does not know.
    /// </summary>
    public List<string> LifeOf(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        var lines = new List<string> { HowTheyCame(v) };

        // ⭐ An orphan's new home, or a child left with nobody (`family.md §3.2`, D1372).
        if ((TakenInNote(v) ?? AloneAtHome(v)) is string home)
        {
            lines.Add(home);
        }

        if (Paired(v) is string paired)
        {
            lines.Add(paired);
        }

        // ⭐ The head start at a parent's side (`family.md §5.1`, D1373), before the trades it went toward.
        if (HeadStartNote(v) is string headStart)
        {
            lines.Add(headStart);
        }

        if (Trades(v) is string trades)
        {
            lines.Add(trades);
        }

        // ⭐ What they heard at the midwinter fire, while it helps them (D1324).
        if (v.Alive && WhatTheyHeardAtTheFire(v) is string heard)
        {
            lines.Add(heard);
        }

        lines.Add(HowItEnds(v));
        return lines;
    }

    private string HowTheyCame(Villager v)
    {
        int ageAt(ulong tick) => (int)(((long)tick - v.BirthTick) / Config.TicksPerYear);
        if (v.Founder && v.ArrivedAtTick == 0)
        {
            return $"Came with the cart in Year 1, at {ageAt(0)}.";
        }

        if (v.CameByLetterOf != 0)
        {
            string whose = FindHousehold(v.CameByLetterOf) is Household h ? $"the {h.Name} household" : "home";
            return $"Came up the valley in {SeasonAndYearOf(v.ArrivedAtTick)}, at {ageAt(v.ArrivedAtTick)}, at a letter from {whose}.";
        }

        if (v.Founder)
        {
            return $"Came to the empty valley in {SeasonAndYearOf(v.ArrivedAtTick)}, at {ageAt(v.ArrivedAtTick)}.";
        }

        if (v.ArrivedAtTick != 0 && (long)v.ArrivedAtTick > v.BirthTick)
        {
            return $"Walked in with a band in {SeasonAndYearOf(v.ArrivedAtTick)}, at {ageAt(v.ArrivedAtTick)}.";
        }

        string born = $"Born in {SeasonAndYearOf((ulong)Math.Max(0L, v.BirthTick))}";
        if (FindVillager(v.ParentIds.First) is not Villager a || FindVillager(v.ParentIds.Second) is not Villager b)
        {
            return $"{born} — before the valley kept its families.";
        }

        string to = a.Surname == b.Surname ? $"{a.Name} and {b.Name} {a.Surname}" : $"{a.FullName} and {b.FullName}";
        return $"{born}, to {to}.";
    }

    /// <summary>
    /// ⭐ The surname they were born to, when it is not the one they carry now (<c>family-sigils.md §3</c>) — null when it is, and for
    /// anybody whose parents the valley never knew. Read from their parents, so nothing is kept for it.
    /// </summary>
    /// <remarks>
    /// Both parents carried one surname at the birth. They part only when one dies and the other pairs again, so when they differ the
    /// one who died first still carries it.
    /// </remarks>
    public string? BornTo(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (FindVillager(v.ParentIds.First) is not Villager a || FindVillager(v.ParentIds.Second) is not Villager b)
        {
            return null;
        }

        string born = a.Surname == b.Surname || (a.DiedAtTick is ulong first && (b.DiedAtTick is not ulong second || first <= second)) ? a.Surname : b.Surname;
        return born.Length == 0 || born == v.Surname ? null : born;
    }

    private string? Paired(Villager v)
    {
        if (FindVillager(v.PartnerId) is not Villager partner)
        {
            return null;
        }

        string when = v.PairedAtTick != 0 ? $" in Year {SimClock.FromTick(v.PairedAtTick, Config).Year}" : string.Empty;

        // ⭐ Every partner in order (`family.md §3.1`, D1372); a widow's mourning said after the last (the card says it too).
        string before = FormerPairings(v);
        string last = before.Length == 0 ? $"Paired with {partner.FullName}{when}" : $"{before}; paired with {partner.FullName}{when}";
        if (WidowedNote(v) is string widowed)
        {
            last = $"{last}. {widowed[..^1]}";
        }

        IReadOnlyList<int> children = ChildrenOf(v.Id);
        if (children.Count == 0)
        {
            return $"{last}.";
        }

        int living = children.Count(id => FindVillager(id)?.Alive == true);
        string count = children.Count == 1 ? "one child" : $"{NumberWord(children.Count)} children";
        string alive = living == children.Count ? (children.Count == 1 ? "living" : "all living") : $"{NumberWord(living)} living";
        return $"{last}; {count}, {alive}.";
    }

    private string? Trades(Villager v)
    {
        var held = v.Skills.Where(s => s.Ticks >= Config.TicksPerYear || s.Mastered).OrderByDescending(s => s.Ticks).ThenBy(s => s.SkillId).Take(3).ToList();
        var parts = new List<string>();
        foreach (SkillProgress s in held)
        {
            if (Config.SkillWithId(s.SkillId) is not SkillRow skill)
            {
                continue;
            }

            int years = s.Ticks / Config.TicksPerYear;
            string span = years switch
            {
                0 => "Under a year",
                1 => "A year",
                _ => $"{Capitalised(NumberWord(years))} years",
            };
            string master = !s.Mastered
                ? string.Empty
                : s.MasteredAtTick != 0
                    ? $", a master by {(int)(((long)s.MasteredAtTick - v.BirthTick) / Config.TicksPerYear)}"
                    : ", a master";
            parts.Add($"{(parts.Count == 0 ? span : span.ToLowerInvariant())} {skill.YearsPhrase}{master}");
        }

        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (FirstKnownOf(id) is FirstKnown k && k.FinderId == v.Id && k.Tick != BeforeTheRecords)
            {
                parts.Add($"{(parts.Count == 0 ? "Worked" : "worked")} out {TechniquesCatalog[id].Name} in Year {SimClock.FromTick(k.Tick, Config).Year}");
            }
        }

        return parts.Count == 0 ? null : string.Join("; ", parts) + ".";
    }

    private string HowItEnds(Villager v)
    {
        string winters = v.WintersSurvived == 1 ? "Survived one winter." : $"Survived {NumberWord(v.WintersSurvived)} winters.";
        if (v.DiedAtTick is ulong died)
        {
            string how = v.CauseOfDeath switch
            {
                CauseOfDeath.OldAge => "of old age",
                CauseOfDeath.Starvation => "in a hungry year",
                CauseOfDeath.Cold => "in the cold",
                CauseOfDeath.Fever => "of a fever",
                _ => string.Empty,
            };
            string death = v.Epitaph.Length > 0 ? v.Epitaph : $"Died {how} in {SeasonAndYearOf(died)}, at {v.AgeYears}.";
            string lies = FindWorkplace(v.GraveAt) is Workplace cemetery
                ? (BesideWhom(cemetery, v, v.GravePlace) is Villager kin ? $" Lies beside {kin.Name} in the cemetery." : " Lies in the cemetery.")
                : v.BuriedAtTick is null && died < BurialsFromTick ? " Lies where they fell, before there was a cemetery."
                : TheWaitSays(v) is string waits ? $" {waits}" // D1270: the page a click on their cloth opens
                : string.Empty;
            return $"{(v.WintersSurvived > 0 ? winters + " " : string.Empty)}{death}{lies}";
        }

        if (v.LeftAtTick is ulong left)
        {
            return $"{winters} Left the valley in {SeasonAndYearOf(left)}.";
        }

        return winters;
    }

    /// <summary>
    /// ⭐ A person's family around them (§3.2, D1146) — three generations and the grandparents named, walked by clicking from one
    /// page to the next, so worked out for one person when their page opens and never for the valley (a thousand people drawn open
    /// is a spreadsheet; that is the village tree's, §3.6). It reads only what is kept: parents not recorded are simply absent,
    /// never guessed (§1.1).
    /// </summary>
    public FamilyOnThePage FamilyOf(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        Villager? partner = v.PartnerId != 0 ? FindVillager(v.PartnerId) : null;
        List<Villager> parents = ParentsOf(v);
        var grandparents = new List<Villager>();
        var siblings = new List<Villager>();
        foreach (Villager parent in parents)
        {
            grandparents.AddRange(ParentsOf(parent));
            foreach (int id in ChildrenOf(parent.Id))
            {
                if (id != v.Id && FindVillager(id) is Villager sibling && !siblings.Contains(sibling))
                {
                    siblings.Add(sibling);
                }
            }
        }

        siblings.Sort(static (a, b) => a.BirthTick != b.BirthTick ? a.BirthTick.CompareTo(b.BirthTick) : a.Id.CompareTo(b.Id));
        var children = new List<ChildOnThePage>();
        foreach (int id in ChildrenOf(v.Id))
        {
            if (FindVillager(id) is Villager child)
            {
                children.Add(new ChildOnThePage(child, ChildrenOf(child.Id).Count));
            }
        }

        children.Sort(static (a, b) => a.Child.BirthTick != b.Child.BirthTick ? a.Child.BirthTick.CompareTo(b.Child.BirthTick) : a.Child.Id.CompareTo(b.Child.Id));

        return new FamilyOnThePage(
            v, partner, parents, partner is null ? Array.Empty<Villager>() : ParentsOf(partner), grandparents, children, siblings, FoundersBehind(v));
    }

    /// <summary>
    /// ⭐ The valley's families (§3.5, piece 4, D1150): every villager who has lived here, living or gone, grouped by surname — the
    /// families with anyone living first, then those with nobody left, each run by surname; inside a family the living, then the gone,
    /// each eldest first. Grouped by family because <i>"the Coopers"</i> is a story and a sorted list of a thousand names is a spreadsheet.
    /// Worked out when asked; nothing kept for it.
    /// </summary>
    public List<FamilyLine> TheFamilies()
    {
        static int Eldest(Villager a, Villager b) => a.BirthTick != b.BirthTick ? a.BirthTick.CompareTo(b.BirthTick) : a.Id.CompareTo(b.Id);
        var bySurname = new Dictionary<string, (List<Villager> Living, List<Villager> Gone)>(StringComparer.Ordinal);
        foreach (Villager v in Villagers)
        {
            if (!bySurname.TryGetValue(v.Surname, out (List<Villager> Living, List<Villager> Gone) family))
            {
                family = (new List<Villager>(), new List<Villager>());
                bySurname[v.Surname] = family;
            }

            (v.Alive ? family.Living : family.Gone).Add(v);
        }

        var families = new List<FamilyLine>(bySurname.Count);
        foreach ((string surname, (List<Villager> living, List<Villager> gone)) in bySurname)
        {
            living.Sort(Eldest);
            gone.Sort(Eldest);
            families.Add(new FamilyLine(surname, living, gone));
        }

        families.Sort(static (a, b) => (a.Living.Count > 0) != (b.Living.Count > 0)
            ? (a.Living.Count > 0 ? -1 : 1)
            : string.CompareOrdinal(a.Surname, b.Surname));
        return families;
    }

    /// <summary>
    /// ⭐ THE VILLAGE TREE (§3.6, calls 6–9, D1137) — the whole village as one house chart, for the Records window's fifth tab. Every
    /// villager who has lived here is drawn once in full: <b>a couple once, under the older partner's parents</b> (the surname rule,
    /// D467), or under the other's where the older's were not recorded; the other partner, where they have a place of their own, is a
    /// stub there (call 7). A place is under its parents where they were kept; otherwise at the head of the line its person came with
    /// — each founding couple, each band (everyone who came the same day), each relative by letter; otherwise — born here before the
    /// valley kept its families (§2.5) — a piece of its own, <i>"parents not recorded"</i>, never guessed into place (call 9). Lines
    /// with anyone living come first, each by the row it starts in and when it began; lines with nobody left follow, for the foot.
    /// </summary>
    /// <remarks>Worked out when asked — when the tab is written, once a game day while it shows — never kept or hashed (D335).</remarks>
    public List<TreeLine> TheVillageTree()
    {
        // ── The lines the outsiders came in: each founding (or re-founding) couple, each band by its day, each relative by letter.
        var arrivalOf = new Dictionary<int, LineBuild>();
        var bands = new Dictionary<ulong, LineBuild>();
        var builds = new List<LineBuild>();
        foreach (Villager v in Villagers.OrderBy(v => v.ArrivedAtTick).ThenBy(v => v.Id))
        {
            if (!CameFromOutside(v) || arrivalOf.ContainsKey(v.Id))
            {
                continue;
            }

            LineBuild line;
            if (v.CameByLetterOf != 0)
            {
                line = new LineBuild(TreeLineKind.Letter, v.ArrivedAtTick);
            }
            else if (v.Founder)
            {
                line = new LineBuild(v.ArrivedAtTick == 0 ? TreeLineKind.Cart : TreeLineKind.Refounders, v.ArrivedAtTick);
                if (PartnerOf(v) is Villager p && p.Founder && p.ArrivedAtTick == v.ArrivedAtTick)
                {
                    arrivalOf[p.Id] = line;
                }
            }
            else if (!bands.TryGetValue(v.ArrivedAtTick, out line!))
            {
                line = new LineBuild(TreeLineKind.Band, v.ArrivedAtTick);
                bands[v.ArrivedAtTick] = line;
            }

            if (!builds.Contains(line))
            {
                builds.Add(line);
            }

            arrivalOf[v.Id] = line;
        }

        // ── A place for everyone: a couple once, its host the older partner where their place is known (call 7).
        bool Kept(Villager v) => v.ParentIds.First != 0 && FindVillager(v.ParentIds.First) is not null;
        var placeOf = new Dictionary<int, TreePlace>();
        var places = new List<TreePlace>();
        foreach (Villager v in Villagers.OrderBy(v => v.Id))
        {
            if (placeOf.ContainsKey(v.Id))
            {
                continue;
            }

            TreePlace place;
            if (PartnerOf(v) is Villager p && !placeOf.ContainsKey(p.Id))
            {
                bool vOlder = v.BirthTick != p.BirthTick ? v.BirthTick < p.BirthTick : v.Id < p.Id;
                (Villager older, Villager younger) = vOlder ? (v, p) : (p, v);
                // Under the older's parents; under the other's where the older's were not recorded; where neither's were, at the head of
                // the line the older came with, else the younger's, else a piece of its own.
                Villager host = Kept(older) ? older
                    : Kept(younger) ? younger
                    : arrivalOf.ContainsKey(older.Id) || !arrivalOf.ContainsKey(younger.Id) ? older : younger;
                place = new TreePlace(host, host == v ? p : v, null, new List<TreePlace>());
                placeOf[p.Id] = place;
            }
            else
            {
                place = new TreePlace(v, null, null, new List<TreePlace>());
            }

            placeOf[v.Id] = place;
            places.Add(place);
        }

        // ── Each place hung where it belongs; the other partner a stub where they have a place of their own, elsewhere.
        object? SlotOf(Villager v) =>
            Kept(v) ? placeOf[v.ParentIds.First]
            : arrivalOf.TryGetValue(v.Id, out LineBuild? line) ? line
            : null;

        void HangIn(object slot, TreePlace place)
        {
            if (slot is TreePlace parents)
            {
                ((List<TreePlace>)parents.Children).Add(place);
            }
            else
            {
                ((LineBuild)slot).Heads.Add(place);
            }
        }

        foreach (TreePlace place in places)
        {
            object? slot = SlotOf(place.Person);
            if (slot is null)
            {
                var piece = new LineBuild(TreeLineKind.NotRecorded, (ulong)Math.Max(0L, place.Person.BirthTick));
                builds.Add(piece);
                slot = piece;
            }

            HangIn(slot, place);
            if (place.Partner is Villager other && SlotOf(other) is object theirs && !ReferenceEquals(theirs, slot))
            {
                HangIn(theirs, new TreePlace(other, null, place.Person, Array.Empty<TreePlace>()));
            }
        }

        // ── Each one eldest first; each line named; the living lines first, the rest for the foot.
        static int Eldest(TreePlace a, TreePlace b) =>
            a.Person.BirthTick != b.Person.BirthTick ? a.Person.BirthTick.CompareTo(b.Person.BirthTick) : a.Person.Id.CompareTo(b.Person.Id);
        foreach (TreePlace place in places)
        {
            ((List<TreePlace>)place.Children).Sort(Eldest);
        }

        var lines = new List<(TreeLine Line, ulong Began, int First)>(builds.Count);
        foreach (LineBuild b in builds)
        {
            if (b.Heads.Count == 0)
            {
                continue;
            }

            b.Heads.Sort(Eldest);
            (int people, bool alive) = Counted(b.Heads);
            int row = b.Heads.Min(h => h.Person.Generation);
            lines.Add((new TreeLine(b.Kind, BannerOf(b), row, b.Heads, people, alive), b.Began, b.Heads[0].Person.Id));
        }

        lines.Sort(static (x, y) =>
            x.Line.AnyoneAlive != y.Line.AnyoneAlive ? (x.Line.AnyoneAlive ? -1 : 1)
            : x.Line.Row != y.Line.Row ? x.Line.Row.CompareTo(y.Line.Row)
            : x.Began != y.Began ? x.Began.CompareTo(y.Began)
            : x.First.CompareTo(y.First));
        return lines.Select(l => l.Line).ToList();
    }

    /// <summary>A line as it is gathered: how it began, when, and its heads.</summary>
    private sealed class LineBuild(TreeLineKind kind, ulong began)
    {
        public TreeLineKind Kind { get; } = kind;

        public ulong Began { get; } = began;

        public List<TreePlace> Heads { get; } = new();
    }

    /// <summary>Whether a villager came from outside the valley — the cart, a re-founding, a band, a letter (`HowTheyCame`'s rule).</summary>
    private static bool CameFromOutside(Villager v) =>
        v.Founder || v.CameByLetterOf != 0 || (v.ArrivedAtTick != 0 && (long)v.ArrivedAtTick > v.BirthTick);

    private Villager? PartnerOf(Villager v) => v.PartnerId != 0 && FindVillager(v.PartnerId) is Villager p && p.Id != v.Id ? p : null;

    /// <summary>Everyone a line draws in full (a couple two, a stub none) and whether any of them — or any stub — still lives.</summary>
    private static (int People, bool Alive) Counted(IEnumerable<TreePlace> places)
    {
        int people = 0;
        bool alive = false;
        foreach (TreePlace p in places)
        {
            alive |= p.Person.Alive || p.Partner?.Alive == true;
            if (p.StubWith is null)
            {
                people += p.Partner is null ? 1 : 2;
            }

            (int below, bool lives) = Counted(p.Children);
            people += below;
            alive |= lives;
        }

        return (people, alive);
    }

    /// <summary>A line's banner (§3.6): <i>"The Cooper line · with the cart, Year 1"</i>, <i>"The Weaver line · walked in, Year 9"</i>.</summary>
    private string BannerOf(LineBuild b)
    {
        int year = SimClock.FromTick(b.Began, Config).Year;
        Villager first = b.Heads[0].Person;
        string LineOf()
        {
            string[] surnames = b.Heads.Where(h => h.StubWith is null).SelectMany(h => h.Partner is null ? new[] { h.Person } : new[] { h.Person, h.Partner })
                .Where(v => CameFromOutside(v)).Select(v => v.Surname).Distinct(StringComparer.Ordinal).ToArray();
            return surnames.Length <= 1 ? $"The {(surnames.Length == 0 ? first.Surname : surnames[0])} line" : $"The {ListOf(surnames)} lines";
        }

        return b.Kind switch
        {
            TreeLineKind.Cart => $"{LineOf()} · with the cart, Year 1",
            TreeLineKind.Refounders => $"{LineOf()} · came to the empty valley, Year {year}",
            TreeLineKind.Band => $"{LineOf()} · walked in, Year {year}",
            TreeLineKind.Letter => $"{first.FullName} · came at a letter, Year {year}",
            _ => $"{first.Surname} · parents not recorded",
        };
    }

    /// <summary>A stub's words (call 7): <i>"→ with the Coopers"</i> — the household's name, as the history names a band.</summary>
    public static string WithTheFamily(Villager host) => $"→ with {FamilyWords.TheFamily(host.Surname)}";

    /// <summary>A villager's two parents, as kept — none where they were not recorded (§5.1).</summary>
    private List<Villager> ParentsOf(Villager v)
    {
        var parents = new List<Villager>(2);
        if (v.ParentIds.First != 0 && FindVillager(v.ParentIds.First) is Villager first)
        {
            parents.Add(first);
        }

        if (v.ParentIds.Second != 0 && FindVillager(v.ParentIds.Second) is Villager second)
        {
            parents.Add(second);
        }

        return parents;
    }

    /// <summary>The founders a villager is descended from, as far up as parents were kept — never the villager themself (§3.2).</summary>
    private List<Villager> FoundersBehind(Villager v)
    {
        var founders = new List<Villager>();
        var seen = new HashSet<int>();
        var next = new Queue<Villager>(ParentsOf(v));
        while (next.TryDequeue(out Villager? ancestor))
        {
            if (!seen.Add(ancestor.Id))
            {
                continue;
            }

            if (ancestor.Founder)
            {
                founders.Add(ancestor);
            }

            foreach (Villager parent in ParentsOf(ancestor))
            {
                next.Enqueue(parent);
            }
        }

        founders.Sort(static (a, b) => a.Id.CompareTo(b.Id));
        return founders;
    }

    /// <summary>
    /// ⭐ The valley's history (§3.4): a year at a time, only the years something happened, each line a sentence from what is
    /// kept — the villagers, W13's records and the hard years. Worked out each time it is asked, so it reads the same on every
    /// load.
    /// </summary>
    public List<HistoryLine> TheValleysHistory()
    {
        var lines = new List<(int Year, int Order, string Text)>();
        void Add(ulong tick, int order, string text) => lines.Add((SimClock.FromTick(tick, Config).Year, order, text));

        // Who came: the cart, the bands (by the tick they came in), kin by letter, re-founders.
        string[] founders = Villagers.Where(v => v.Founder && v.ArrivedAtTick == 0).Select(v => v.Name).ToArray();
        if (founders.Length > 0)
        {
            lines.Add((1, 0, $"{ListOf(founders)} came with the cart."));
        }

        foreach (IGrouping<ulong, Villager> band in Villagers.Where(v => v.ArrivedAtTick != 0 && !v.Founder && v.CameByLetterOf == 0 && (long)v.ArrivedAtTick > v.BirthTick)
                     .GroupBy(v => v.ArrivedAtTick).OrderBy(g => g.Key))
        {
            string[] names = band.Select(v => v.Surname).Distinct().Select(FamilyWords.TheFamily).ToArray();
            Add(band.Key, 1, $"{Capitalised(ListOf(names))} walked in, a band of {NumberWord(band.Count())}.");
        }

        foreach (Villager kin in Villagers.Where(v => v.CameByLetterOf != 0).OrderBy(v => v.ArrivedAtTick).ThenBy(v => v.Id))
        {
            Add(kin.ArrivedAtTick, 2, $"{kin.FullName} came up the valley at a letter.");
        }

        foreach (IGrouping<ulong, Villager> refounders in Villagers.Where(v => v.Founder && v.ArrivedAtTick != 0).GroupBy(v => v.ArrivedAtTick).OrderBy(g => g.Key))
        {
            Add(refounders.Key, 0, $"{ListOf(refounders.Select(v => v.Name).ToArray())} came to the empty valley.");
        }

        // The first of each generation born here.
        foreach (IGrouping<int, Villager> generation in Villagers.Where(v => v.Generation >= 2 && v.BirthTick >= 0).GroupBy(v => v.Generation).OrderBy(g => g.Key))
        {
            Villager first = generation.OrderBy(v => v.BirthTick).ThenBy(v => v.Id).First();
            Add((ulong)first.BirthTick, 3, $"{first.FullName} was born, the first of the {GenerationWords(generation.Key)} generation.");
        }

        // The hard years — the weather and the fire, and the deaths a year brought (two or more of one cause).
        foreach (HardYear h in _hardYears)
        {
            lines.Add((h.Year, 4, h.Kind switch
            {
                HardYearKind.Dry => "A dry year.",
                HardYearKind.Blight => "A blight on the crop.",
                _ => "A fire in the village.",
            }));
        }

        foreach (IGrouping<(int Year, CauseOfDeath Cause), Villager> deaths in Villagers
                     .Where(v => v.DiedAtTick is not null && v.CauseOfDeath is CauseOfDeath.Cold or CauseOfDeath.Starvation or CauseOfDeath.Fever)
                     .GroupBy(v => (SimClock.FromTick(v.DiedAtTick!.Value, Config).Year, v.CauseOfDeath)).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.CauseOfDeath))
        {
            int n = deaths.Count();
            if (n < 2)
            {
                continue;
            }

            string first = deaths.OrderBy(v => v.DiedAtTick).ThenBy(v => v.Id).First().FullName;
            lines.Add((deaths.Key.Year, 5, deaths.Key.Cause switch
            {
                CauseOfDeath.Cold => $"A hard winter: {NumberWord(n)} froze, among them {first}.",
                CauseOfDeath.Starvation => $"A hungry year: {NumberWord(n)} starved, among them {first}.",
                _ => $"A fever: {NumberWord(n)} died of it, among them {first}.",
            }));
        }

        // W13's records: the first masters, the techniques worked out, the buildings first raised — not what came with the
        // founding (tick 0: the founders' masters and the cart's buildings, which the Founders tab already tells).
        foreach (SkillRow skill in Config.Skills)
        {
            if (FirstMasterOf(skill.Id) is FirstMaster m && m.Tick != BeforeTheRecords && m.Tick != 0 && FindVillager(m.VillagerId) is Villager master)
            {
                Add(m.Tick, 6, $"{master.FullName} became the first master {TradeOf(skill.Id)}.");
            }
        }

        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (FirstKnownOf(id) is FirstKnown k && k.Tick != BeforeTheRecords)
            {
                string who = FindVillager(k.FinderId) is Villager finder ? finder.FullName : "The village";
                Add(k.Tick, 7, $"{who} worked out {TechniquesCatalog[id].Name}.");
            }
        }

        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            if (BuildingsCatalog.Has((int)kind) && kind is not (BuildingKind.Pile or BuildingKind.PastureFence or BuildingKind.GravelRoad or BuildingKind.CobbledRoad)
                && FirstRaisedAtTick(kind) is ulong at && at != BeforeTheRecords && at != 0)
            {
                Add(at, 8, $"The village raised its first {BuildingsCatalog.NameOf(kind)}.");
            }
        }

        // ⭐ The midwinter fire found, and each of the minstrel's visits by what was sung (D1324, `minstrels-and-bonfire.md`).
        if (MidwinterFire is MidwinterFire fire)
        {
            lines.Add((fire.FoundYear, 7, $"The first midwinter fire, of the wood {FamilyWords.TheFamily(fire.Family)} left behind."));
        }

        foreach (IGrouping<int, SungSong> visit in Songs.GroupBy(s => s.Year).OrderBy(g => g.Key))
        {
            string hummed = visit.FirstOrDefault(s => s.Hummed) is SungSong song ? $" The village went on humming “{song.Title}”." : string.Empty;
            lines.Add((visit.Key, 8, $"{Config.MinstrelName} the minstrel sang {ListOf(visit.Select(s => $"“{s.Title}”").ToArray())}.{hummed}"));
        }

        // The last of the founders, and the empty valley.
        Villager[] cart = Villagers.Where(v => v.Founder && v.ArrivedAtTick == 0).ToArray();
        if (cart.Length > 0 && cart.All(v => v.DiedAtTick is not null))
        {
            Villager last = cart.OrderBy(v => v.DiedAtTick).ThenBy(v => v.Id).Last();
            Add(last.DiedAtTick!.Value, 9, $"The last of the founders, {last.FullName}, died at {last.AgeYears}.");
        }

        if (EmptiedAtTick is ulong emptied)
        {
            Add(emptied, 10, "The valley stood empty.");
        }

        return lines.OrderBy(l => l.Year).ThenBy(l => l.Order).Select(l => new HistoryLine(l.Year, l.Text)).ToList();
    }

    private string SeasonAndYearOf(ulong tick) => SimClock.FromTick(tick, Config).SeasonAndYear();

    private static string GenerationWords(int generation)
    {
        string[] words = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth" };
        return generation >= 1 && generation <= words.Length ? words[generation - 1] : $"{generation}th";
    }

    private static string NumberWord(int n) => n switch
    {
        0 => "none",
        1 => "one",
        2 => "two",
        3 => "three",
        4 => "four",
        5 => "five",
        6 => "six",
        7 => "seven",
        8 => "eight",
        9 => "nine",
        10 => "ten",
        11 => "eleven",
        12 => "twelve",
        _ => n.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    private static string ListOf(IReadOnlyList<string> names) => names.Count switch
    {
        0 => string.Empty,
        1 => names[0],
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}",
    };
}

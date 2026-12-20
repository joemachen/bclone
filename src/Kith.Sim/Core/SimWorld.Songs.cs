using System.Globalization;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ What the minstrel sings (D1324, `specs/minstrels-and-bonfire.md §7`): the village's own chronicle, set into verses written by hand.
/// </summary>
/// <remarks>
/// <para>
/// <b>⛔ Only what the chronicle holds, and never what would hurt.</b> The dead are sung a year on, if it was old age or a fever took them and
/// they lie buried; nobody who starved, froze or burned is, nor a child's death, nor anybody who left — <see cref="MayBeSung"/> is the one
/// door every name goes through. No song says why anybody died.
/// </para>
/// <para>
/// Asked once a visit, when they reach the tavern. Each fact has a key and no key is sung twice; each carries a trade a tune can quicken, its
/// own or that of whoever it is about, so every song offered is a choice.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The years at one trade worth a song.</summary>
    private const int LongYears = 20;

    /// <summary>The age the eldest is sung at.</summary>
    private const int OldAgeInSong = 70;

    /// <summary>The living children that make a full house.</summary>
    private const int AFullHouse = 5;

    /// <summary>The years each of three generations has put in.</summary>
    private const int YearsEachOfThree = 5;

    /// <summary>The seasons between two deaths for a couple to have gone together.</summary>
    private const int SeasonsApart = 2;

    /// <summary>Something that could be sung: its key, who it is about, the trade in it, when it happened, and the words for its slots.</summary>
    private sealed record Singable(SongKind Kind, string Key, int About, int Skill, long At, IReadOnlyDictionary<string, string> Words);

    /// <summary>
    /// This visit's songs (§7): on the first, whoever drew them; then the newest things never sung, no two of a kind, a trade or a person
    /// while there are others to be had.
    /// </summary>
    private void ChooseWhatToSing(Minstrel minstrel, MinstrelVisit visit)
    {
        var sung = new HashSet<string>(Songs.Select(s => s.Key), StringComparer.Ordinal);
        List<Singable> left = EverythingToSingAbout(minstrel)
            .Where(s => !sung.Contains(s.Key))
            .OrderByDescending(s => s.Kind == SongKind.NameFits)
            .ThenByDescending(s => s.At)
            .ThenBy(s => s.Key, StringComparer.Ordinal)
            .DistinctBy(s => s.Key) // two grandchildren at one craft are one song
            .ToList();
        var chosen = new List<Singable>();
        for (int pass = 0; pass < 3; pass++)
        {
            foreach (Singable song in left)
            {
                if (chosen.Count < Config.MinstrelSongsAVisit && !chosen.Contains(song)
                    && (pass == 2 || !chosen.Any(c => c.Skill == song.Skill || (pass == 0 && (c.Kind == song.Kind || c.About == song.About)))))
                {
                    chosen.Add(song);
                }
            }
        }

        foreach (Singable song in chosen)
        {
            if (TheVerseFor(song.Kind) is not SongVerseRow verse)
            {
                continue;
            }

            visit.Songs.Add(Songs.Count);
            Songs.Add(new SungSong
            {
                Key = song.Key,
                Kind = song.Kind,
                Year = Clock.Year,
                Skill = song.Skill,
                Title = verse.Title,
                Lines = verse.Lines.Select(line => Filled(line, song.Words)).ToArray(),
            });
        }
    }

    /// <summary>The verse for the next song of a kind: the seed's choice first, then the others in turn.</summary>
    private SongVerseRow? TheVerseFor(SongKind kind)
    {
        SongVerseRow[] verses = Config.SongVerses.Where(v => v.Kind == kind).ToArray();
        if (verses.Length == 0)
        {
            return null;
        }

        ulong first = NameHash.Mix(Seed, (int)kind, NameHash.MinstrelSalt, 5000) % (ulong)verses.Length;
        return verses[((int)first + Songs.Count(s => s.Kind == kind)) % verses.Length];
    }

    private static string Filled(string line, IReadOnlyDictionary<string, string> words)
    {
        foreach ((string slot, string word) in words)
        {
            line = line.Replace("{" + slot + "}", word, StringComparison.Ordinal);
        }

        return Capitalised(line);
    }

    /// <summary>
    /// ⛔ Whether somebody may be named in a song (§7, rules 3 and 4): living and grown; or a year gone, grown, of old age or a fever, and
    /// laid to rest. Never anybody who left.
    /// </summary>
    public bool MayBeSung(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (v.LeftAtTick is not null || v.AgeYears < Config.AdultAge)
        {
            return false;
        }

        return v.Alive
            || (v.CauseOfDeath is CauseOfDeath.OldAge or CauseOfDeath.Fever && v.DiedAtTick is ulong died && died + (ulong)Config.TicksPerYear <= Tick
                && !Unburied.Contains(v.Id));
    }

    /// <summary>The trade somebody is sung with: the one they have put most into, of those a tune quickens — 0 when there is none.</summary>
    private int TheirSungTrade(Villager v)
    {
        int skill = 0;
        int most = 0;
        foreach (SkillProgress s in v.Skills)
        {
            if (s.Ticks > most && Quickens(s.SkillId))
            {
                (skill, most) = (s.SkillId, s.Ticks);
            }
        }

        return skill;
    }

    private bool Quickens(int skill) => Config.SkillWithId(skill) is SkillRow row && ATuneQuickens(row.GrownBy);

    private int YearsAt(Villager v, int skill) => (v.FindProgressIn(skill)?.Ticks ?? 0) / Config.TicksPerYear;

    private int YearOf(ulong tick) => SimClock.FromTick(tick, Config).Year;

    /// <summary>One more thing to sing about, if its subject may be sung and its trade is one a tune quickens.</summary>
    private void AddASong(List<Singable> all, SongKind kind, string key, Villager about, int skill, long at, params (string Slot, string Word)[] words)
    {
        if (!MayBeSung(about) || !Quickens(skill))
        {
            return;
        }

        var filled = new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = about.FullName, ["first"] = about.Name, ["village"] = Name };
        foreach ((string slot, string word) in words)
        {
            filled[slot] = word;
        }

        all.Add(new Singable(kind, $"{kind}:{key}", about.Id, skill, at, filled));
    }

    private List<Singable> EverythingToSingAbout(Minstrel minstrel)
    {
        var all = new List<Singable>();

        // Whoever drew them, and only them: the joke is told once.
        if (FindVillager(minstrel.DrawnById) is Villager drew && Config.TradeNames.FirstOrDefault(n => n.Name == minstrel.DrawnByName) is TradeNameRow named)
        {
            AddASong(all, SongKind.NameFits, $"{drew.Id}", drew, minstrel.DrawnBySkill, (long)Tick, ("work", named.Work));
        }

        Villager[] cart = Villagers.Where(v => v.Founder && v.ArrivedAtTick == 0).ToArray();
        if (cart.Length > 1 && cart.All(v => !v.Alive && MayBeSung(v)))
        {
            Villager last = cart.OrderBy(v => v.DiedAtTick).ThenBy(v => v.Id).Last();
            AddASong(all, SongKind.Founders, "cart", last, TheirSungTrade(last), (long)last.DiedAtTick!.Value,
                ("count", InWords(cart.Length)), ("names", ListOf(cart.Select(v => v.Name).ToList())), ("last", last.Name),
                ("years", InWords(YearOf(last.DiedAtTick!.Value) - 1)), ("now", InWords(Population)));
        }

        foreach (SkillRow skill in Config.Skills)
        {
            if (FirstMasterOf(skill.Id) is FirstMaster m && m.Tick != BeforeTheRecords && m.Tick != 0 && FindVillager(m.VillagerId) is Villager master)
            {
                AddASong(all, SongKind.FirstMaster, $"{skill.Id}", master, skill.Id, (long)m.Tick, ("craft", skill.Name), ("year", $"{YearOf(m.Tick)}"));
            }
        }

        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            // Worked out here, so not what came with the cart nor what the carter taught.
            if (FirstKnownOf(id) is FirstKnown k && k.Tick != BeforeTheRecords && k.Tick != 0 && !CarterTaught.Any(c => c.Technique == id)
                && FindVillager(k.FinderId) is Villager finder)
            {
                AddASong(all, SongKind.WorkedOut, $"{id}", finder, TheirSungTrade(finder), (long)k.Tick,
                    ("thing", TechniquesCatalog[id].Name.ToLowerInvariant()), ("year", $"{YearOf(k.Tick)}"));
            }
        }

        Villager? eldest = null;
        foreach (Villager v in Villagers)
        {
            eldest = v.Alive && (eldest is null || v.BirthTick < eldest.BirthTick) ? v : eldest;
            if (MayBeSung(v))
            {
                AddTheirOwn(all, v);

                // A couple is sung once, from its first member.
                if (PartnerOf(v) is Villager other && other.Id > v.Id && other.PartnerId == v.Id && MayBeSung(other))
                {
                    AddTheCouple(all, v, other);
                }
            }
        }

        if (eldest is not null && eldest.AgeYears >= OldAgeInSong)
        {
            AddASong(all, SongKind.Eldest, $"{eldest.Id}", eldest, TheirSungTrade(eldest), eldest.BirthTick + ((long)OldAgeInSong * Config.TicksPerYear), ("age", InWords(eldest.AgeYears)));
        }

        if (MidwinterFire is { Winters: > 0 } fire && FindVillager(fire.LitById) is Villager lit)
        {
            AddASong(all, SongKind.MidwinterFire, $"{fire.FoundYear}", lit, TheirSungTrade(lit), (long)fire.FoundYear * Config.TicksPerYear,
                ("year", $"{fire.FoundYear}"), ("Nights", Capitalised(InWords(Config.MidwinterFireNights))));
        }

        return all;
    }

    /// <summary>What one person alone gives a song: twenty years at it, a letter answered, three generations.</summary>
    private void AddTheirOwn(List<Singable> all, Villager v)
    {
        int trade = TheirSungTrade(v);
        string craft = Config.SkillWithId(trade)?.Name ?? string.Empty;
        long reached = (long)Tick - (v.FindProgressIn(trade)?.Ticks ?? 0);
        if (v.Alive && YearsAt(v, trade) >= LongYears)
        {
            AddASong(all, SongKind.LongYears, $"{v.Id}", v, trade, reached + ((long)LongYears * Config.TicksPerYear), ("craft", craft), ("years", InWords(YearsAt(v, trade))));
        }

        if (v.CameByLetterOf != 0 && FindHousehold(v.CameByLetterOf) is Household wrote)
        {
            AddASong(all, SongKind.Letter, $"{v.Id}", v, trade, (long)v.ArrivedAtTick,
                ("Family", Capitalised(FamilyWords.TheFamily(wrote.Surname))), ("year", $"{YearOf(v.ArrivedAtTick)}"));
        }

        if (!v.Alive || YearsAt(v, trade) < YearsEachOfThree)
        {
            return;
        }

        foreach (Villager parent in ParentsOf(v))
        {
            if (YearsAt(parent, trade) >= YearsEachOfThree && MayBeSung(parent)
                && ParentsOf(parent).FirstOrDefault(g => YearsAt(g, trade) >= YearsEachOfThree && MayBeSung(g)) is Villager elder)
            {
                AddASong(all, SongKind.ThreeOfThem, $"{elder.Id}-{trade}", v, trade, reached + ((long)YearsEachOfThree * Config.TicksPerYear),
                    ("craft", craft), ("elder", elder.Name), ("parent", parent.Name));
                return;
            }
        }
    }

    /// <summary>What a couple gives a song: two cradles in one season, a full house, or going together.</summary>
    private void AddTheCouple(List<Singable> all, Villager v, Villager other)
    {
        int trade = TheirSungTrade(v) is int own and not 0 ? own : TheirSungTrade(other);
        if (v.PairedAtTick != 0 && !CameFromOutside(v) && !CameFromOutside(other) && v.BirthTick > 0 && other.BirthTick > 0
            && v.BirthTick / Config.TicksPerSeason == other.BirthTick / Config.TicksPerSeason)
        {
            SimClock born = SimClock.FromTick((ulong)v.BirthTick, Config);
            AddASong(all, SongKind.Cradles, $"{v.Id}", v, trade, (long)v.PairedAtTick, ("other", other.Name),
                ("season", born.Season.ToString().ToLowerInvariant()), ("born", $"{born.Year}"), ("year", $"{YearOf(v.PairedAtTick)}"));
        }

        if (v.PairedAtTick != 0 && v.DiedAtTick is ulong one && other.DiedAtTick is ulong two
            && v.CauseOfDeath == CauseOfDeath.OldAge && other.CauseOfDeath == CauseOfDeath.OldAge)
        {
            ulong apart = Math.Max(one, two) - Math.Min(one, two);
            int days = (int)(apart / (ulong)Config.TicksPerDay);
            int together = (int)((Math.Min(one, two) - v.PairedAtTick) / (ulong)Config.TicksPerYear);
            if (apart <= (ulong)(SeasonsApart * Config.TicksPerSeason) && days >= 1 && together >= 2)
            {
                // Told of whoever went first, so "the other" is whoever held the door.
                (Villager went, Villager followed) = one <= two ? (v, other) : (other, v);
                AddASong(all, SongKind.WentTogether, $"{v.Id}", went, trade, (long)Math.Max(one, two), ("other", followed.Name), ("years", InWords(together)),
                    ("days", days == 1 ? "a day" : $"{InWords(days)} days"));
            }
        }

        // ⛔ Never to a couple who have buried a child.
        IReadOnlyList<int> theirs = ChildrenOf(other.Id);
        List<Villager> children = ChildrenOf(v.Id).Where(theirs.Contains).Select(id => FindVillager(id)!).ToList();
        int living = children.Count(c => c.Alive);
        if (living >= AFullHouse && v.Alive && other.Alive && !children.Any(c => c.DiedAtTick is not null))
        {
            AddASong(all, SongKind.FullHouse, $"{v.Id}", v, trade, children.Max(c => c.BirthTick), ("other", other.Name), ("count", InWords(living)));
        }
    }

    /// <summary>A number in words to ninety-nine — a song says <i>"seventy-three"</i>, never 73.</summary>
    private static string InWords(int n)
    {
        string[] ones =
        {
            "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen",
            "sixteen", "seventeen", "eighteen", "nineteen",
        };
        string[] tens = { string.Empty, string.Empty, "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };
        return n switch
        {
            < 0 or > 99 => n.ToString(CultureInfo.InvariantCulture),
            < 20 => ones[n],
            _ => n % 10 == 0 ? tens[n / 10] : $"{tens[n / 10]}-{ones[n % 10]}",
        };
    }
}

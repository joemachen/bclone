using System.Reflection;
using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// One village, stepped sixty years once for every test here: each birth checked as it happens, then saved, so each test loads
/// its own copy and may change it.
/// </summary>
public sealed class ChronicleVillage
{
    public ChronicleVillage()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        int ticks = 60 * world.Config.TicksPerYear;
        for (int t = 0; t < ticks; t++)
        {
            int before = world.Villagers.Count;
            loop.StepOnce();
            for (int i = before; i < world.Villagers.Count; i++)
            {
                Villager child = world.Villagers[i];
                if (child.Founder || child.ArrivedAtTick != 0 || child.CameByLetterOf != 0)
                {
                    Arrivals.Add((child.Id, child.ParentIds));
                    continue;
                }

                Births++;
                Villager? a = world.FindVillager(child.ParentIds.First);
                Villager? b = world.FindVillager(child.ParentIds.Second);
                if (a is null || b is null || a.PartnerId != b.Id || b.PartnerId != a.Id || !a.Alive || !b.Alive
                    || a.HouseholdId != child.HouseholdId || b.HouseholdId != child.HouseholdId
                    || child.Generation != Math.Max(a.Generation, b.Generation) + 1 || a.Id >= b.Id)
                {
                    Wrong.Add($"{child.FullName} (born tick {child.BirthTick}): parents {child.ParentIds}");
                }
            }
        }

        Text = SaveFile.TextOf(SaveGame.Capture(loop, "test", "2026-12-11 12:00", "test"));
    }

    public static SimConfig Config => VillageFixtures.Village with { StartingHouseholds = 3 };

    /// <summary>The village as a save's text, Year 61.</summary>
    public string Text { get; }

    public int Births { get; private set; }

    public List<string> Wrong { get; } = new();

    public List<(int Id, (int, int) Parents)> Arrivals { get; } = new();

    public SimLoop Load() => SaveGame.Load(JsonNode.Parse(Text)!.AsObject(), Config, null);

    /// <summary>The same save as a build from before the chronicle wrote it: no `chronicle`, no `parents`, no new keys.</summary>
    public SimLoop LoadAsAnOlderSave()
    {
        JsonObject document = JsonNode.Parse(Text)!.AsObject();
        JsonObject village = document["world"]!.AsObject();
        village.Remove("chronicle");
        foreach (JsonNode? v in village["villagers"]!.AsArray())
        {
            JsonObject villager = v!.AsObject();
            villager.Remove("parents");
            villager.Remove("paired_at");
            villager.Remove("epitaph");
            foreach (JsonNode? s in villager["skills"]!.AsArray())
            {
                s!.AsObject().Remove("mastered_at");
            }
        }

        return SaveGame.Load(document, Config, null);
    }
}

/// <summary>
/// The chronicle, piece 1 — the sim's facts (`specs/chronicle.md §5`, §7.1, D1138): each child's parents, the fill-in on an
/// older save, the children-of index, the four small facts, the stone's fever, and the readers that write a life and the
/// valley's history. All statistics: saved, never hashed, no golden moves.
/// </summary>
public sealed class ChronicleTests : IClassFixture<ChronicleVillage>
{
    private readonly ChronicleVillage _village;
    private readonly ITestOutputHelper _output;

    public ChronicleTests(ChronicleVillage village, ITestOutputHelper output)
    {
        _village = village;
        _output = output;
    }

    /// <summary>
    /// ⭐ Every child keeps the couple it was born to (call 1): alive, paired with each other, of its household the day it came,
    /// its generation one past the elder's — checked at each birth. Founders, nomads and kin read (0, 0).
    /// </summary>
    [Fact]
    public void EveryChildKeepsTheCoupleItWasBornTo()
    {
        _output.WriteLine($"{_village.Births} births, {_village.Arrivals.Count} arrivals in sixty years");
        Assert.True(_village.Births >= 10, $"the pose needs births ({_village.Births})");
        Assert.Empty(_village.Wrong);
        Assert.All(_village.Arrivals, a => Assert.Equal((0, 0), a.Parents));
        SimWorld world = _village.Load().World;
        Assert.All(world.Villagers.Where(v => v.Founder), v => Assert.Equal((0, 0), v.ParentIds));
    }

    /// <summary>The children-of index rebuilt at a load is the one kept through the births; it lists each child of a couple.</summary>
    [Fact]
    public void TheChildrenIndexAfterALoadIsTheOneKeptThroughTheBirths()
    {
        SimLoop loop = _village.Load();
        SimWorld world = loop.World;
        var kept = world.Villagers.ToDictionary(v => v.Id, v => world.ChildrenOf(v.Id).ToArray());
        foreach (Villager v in world.Villagers)
        {
            int[] expected = world.Villagers.Where(c => c.ParentIds.First == v.Id || c.ParentIds.Second == v.Id).Select(c => c.Id).ToArray();
            Assert.Equal(expected, kept[v.Id]);
        }

        Assert.Contains(kept.Values, children => children.Length >= 2);
        loop.Step(10 * world.Config.TicksPerYear);
        SimWorld again = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "t", "t", "t")))!.AsObject(), ChronicleVillage.Config, null).World;
        Assert.All(world.Villagers, v => Assert.Equal(world.ChildrenOf(v.Id), again.ChildrenOf(v.Id)));
    }

    /// <summary>
    /// ⛔ Saved, and NOT hashed (§5.1, §5.3 — <c>HouseTierTests.TheGenerationIsSavedAndNotHashed</c>'s shape): every fact comes
    /// back from a save, and a village that differs only in them hashes alike. The gap is asserted so nobody "fixes" it unread.
    /// </summary>
    [Fact]
    public void TheChronicleIsSavedAndNotHashed()
    {
        SimLoop loop = _village.Load();
        SimWorld world = loop.World;
        Assert.Contains(world.Villagers, v => v.ParentIds.First != 0);
        Assert.Contains(world.Villagers, v => v.PairedAtTick != 0);
        Assert.Contains(world.Villagers, v => v.Epitaph.Length > 0);
        world.NoteAHardYear(HardYearKind.Dry);

        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "t", "t", "t")))!.AsObject(), ChronicleVillage.Config, null).World;
        Assert.Equal(world.Villagers.Select(v => (v.ParentIds, v.PairedAtTick, v.Epitaph)), loaded.Villagers.Select(v => (v.ParentIds, v.PairedAtTick, v.Epitaph)));
        Assert.Equal(world.Villagers.SelectMany(v => v.Skills).Select(s => s.MasteredAtTick), loaded.Villagers.SelectMany(v => v.Skills).Select(s => s.MasteredAtTick));
        Assert.Equal(world.HardYears, loaded.HardYears);
        Assert.Equal(world.ChronicleKeptSinceTick, loaded.ChronicleKeptSinceTick);

        ulong before = StateHash.Compute(world);
        Villager someone = world.Villagers.First(v => v.ParentIds.First != 0);
        someone.ParentIds = (someone.ParentIds.Second, 999);
        someone.PairedAtTick += 7;
        someone.Epitaph = "changed";
        world.Villagers.SelectMany(v => v.Skills).First().MasteredAtTick += 3;
        world.NoteAHardYear(HardYearKind.Fire);
        Assert.Equal(before, StateHash.Compute(world));
    }

    /// <summary>
    /// The four smaller facts (call 5), each where it happens: a pairing on both partners (the founders' couples were never
    /// paired here, so read 0); a mastery here with its tick, an arrived master without; every death's own sentence.
    /// </summary>
    [Fact]
    public void TheSmallFactsAreKeptWhereTheyHappen()
    {
        SimWorld world = _village.Load().World;
        Villager[] paired = world.Villagers.Where(v => v.PairedAtTick != 0).ToArray();
        Assert.NotEmpty(paired);
        // ⚠️ Since D1372 a partner left a widow may wed again: then the pairing is on their former partners, by its year.
        Assert.All(paired, v =>
        {
            Villager partner = world.FindVillager(v.PartnerId)!;
            if (partner.PartnerId == v.Id)
            {
                Assert.Equal(v.PairedAtTick, partner.PairedAtTick);
            }
            else
            {
                Assert.Contains(new FormerPartner(v.Id, SimClock.FromTick(v.PairedAtTick, world.Config).Year), partner.FormerPartners);
            }
        });
        // A founder's first pairing was before the valley (0); one left a widow who wed again (D1372) has the second's, and the
        // first in their former partners with no year.
        Assert.All(world.Villagers.Where(v => v.Founder && v.FormerPartners.Count == 0), v => Assert.Equal(0UL, v.PairedAtTick));
        Assert.All(world.Villagers.Where(v => v.Founder && v.FormerPartners.Count > 0), v => Assert.Equal(0, v.FormerPartners[0].PairedYear));

        SkillProgress[] skills = world.Villagers.SelectMany(v => v.Skills).ToArray();
        Assert.All(skills, s => Assert.Equal(s.MasteredHere, s.MasteredAtTick != 0));
        _output.WriteLine($"{skills.Count(s => s.MasteredHere)} mastered here, {skills.Count(s => s.Mastered && !s.MasteredHere)} arrived masters");

        Assert.All(world.Villagers.Where(v => v.DiedAtTick is not null), v => Assert.NotEmpty(v.Epitaph));
        Assert.All(world.Villagers.Where(v => v.Alive), v => Assert.Empty(v.Epitaph));
    }

    /// <summary>
    /// ⭐ An older save (§5.2): the unpaired young born here get their parents where one couple fits — and every one filled is
    /// the truth; the paired read not recorded; the keeping starts at the load. A save from this build is never re-guessed.
    /// </summary>
    [Fact]
    public void AnOlderSaveFillsInOnlyWhatIsCertain()
    {
        SimWorld truth = _village.Load().World;
        SimWorld old = _village.LoadAsAnOlderSave().World;
        int filled = 0;
        foreach (Villager v in old.Villagers)
        {
            Villager t = truth.FindVillager(v.Id)!;
            if (v.ParentIds.First != 0)
            {
                Assert.Equal(t.ParentIds, v.ParentIds);
                Assert.Equal(0, v.PartnerId);
                filled++;
            }
        }

        int unpairedBornHere = old.Villagers.Count(v => v.PartnerId == 0 && truth.FindVillager(v.Id)!.ParentIds.First != 0);
        _output.WriteLine($"filled {filled} of {unpairedBornHere} unpaired born here");
        Assert.True(filled >= 3, $"the pose needs the young at home ({filled})");
        Assert.All(old.Villagers.Where(v => v.PartnerId != 0), v => Assert.Equal((0, 0), v.ParentIds));
        Assert.Equal(old.Tick, old.ChronicleKeptSinceTick);
        Assert.All(old.Villagers, v => Assert.Equal(old.Villagers.Where(c => c.ParentIds.First == v.Id || c.ParentIds.Second == v.Id).Select(c => c.Id), old.ChildrenOf(v.Id)));

        // A save written by this build carries the chronicle: one villager's parents taken out stay out.
        JsonObject document = JsonNode.Parse(_village.Text)!.AsObject();
        JsonObject one = document["world"]!["villagers"]!.AsArray().Select(n => n!.AsObject())
            .First(v => v["parents"] is not null && (int)v["partner"]! == 0);
        int id = (int)one["id"]!;
        one.Remove("parents");
        SimWorld reloaded = SaveGame.Load(document, ChronicleVillage.Config, null).World;
        Assert.Equal((0, 0), reloaded.FindVillager(id)!.ParentIds);
    }

    /// <summary>
    /// ⚠️ The fill-in guesses nothing under a remarried roof nor for one who went to live elsewhere (D1373, after D1372): the one
    /// couple that fits, then either of them with a former partner — null; and the villager taken in — null.
    /// </summary>
    [Fact]
    public void TheFillInRefusesARemarriedRoofAndAMovedOrphan()
    {
        SimWorld world = _village.LoadAsAnOlderSave().World;
        Villager v = world.Villagers.First(x => x.ParentIds.First != 0);
        (int, int) truth = v.ParentIds;
        v.ParentIds = (0, 0);
        Assert.Equal(truth, world.ParentsCertainOf(v));

        Villager second = world.FindVillager(truth.Item2)!;
        second.FormerPartners.Add(new FormerPartner(999, 0));
        Assert.Null(world.ParentsCertainOf(v));
        second.FormerPartners.Clear();
        Assert.Equal(truth, world.ParentsCertainOf(v));

        v.WentToLiveWith = truth.Item1;
        Assert.Null(world.ParentsCertainOf(v));
    }

    /// <summary>
    /// The fill-in guesses nothing (§2.5): with a second couple that could have had them on the same household list, a filled
    /// villager reads not recorded; with that couple only half there, the one couple fits again.
    /// </summary>
    [Fact]
    public void TheFillInRefusesTwoCouplesThatCouldHaveHadThem()
    {
        SimWorld world = _village.LoadAsAnOlderSave().World;
        Villager v = world.Villagers.First(x => x.ParentIds.First != 0);
        (int, int) truth = v.ParentIds;
        Villager mother = world.FindVillager(truth.Item1)!;
        Household home = world.FindHousehold(v.HouseholdId)!;
        v.ParentIds = (0, 0);
        Assert.Equal(truth, world.ParentsCertainOf(v));

        Villager x = world.Villagers.First(c => c.PartnerId > c.Id && c.Id != truth.Item1 && c.Id != truth.Item2 && c.HouseholdId != v.HouseholdId);
        Villager y = world.FindVillager(x.PartnerId)!;
        PropertyInfo birth = typeof(Villager).GetProperty(nameof(Villager.BirthTick))!;
        foreach (Villager p in new[] { x, y })
        {
            p.Surname = v.Surname;
            birth.SetValue(p, mother.BirthTick);
            p.DiedAtTick = null;
            p.LeftAtTick = null;
        }

        home.AddMember(x.Id);
        Assert.Equal(truth, world.ParentsCertainOf(v));
        home.AddMember(y.Id);
        Assert.Null(world.ParentsCertainOf(v));
    }

    /// <summary>
    /// ⭐ A life in a few lines (§3.1): how they came — the cart, born to whom, before the records — paired with whom and when,
    /// and how it ended in their own death's sentence; never a clause the sim does not know.
    /// </summary>
    [Fact]
    public void ALifeReadsFromWhatIsKept()
    {
        SimWorld world = _village.Load().World;
        Villager founder = world.Villagers.First(v => v.Founder);
        Assert.Matches(@"^Came with the cart in Year 1, at \d+\.$", world.LifeOf(founder)[0]);
        Assert.StartsWith($"{founder.FullName} · {founder.AgeYears} · first generation in the valley", world.LifeHeading(founder));

        Villager child = world.Villagers.First(v => v.ParentIds.First != 0 && world.FindVillager(v.ParentIds.First)!.Surname == world.FindVillager(v.ParentIds.Second)!.Surname);
        Villager a = world.FindVillager(child.ParentIds.First)!;
        Villager b = world.FindVillager(child.ParentIds.Second)!;
        Assert.Equal($"Born in {SimClock.FromTick((ulong)child.BirthTick, world.Config).SeasonAndYear()}, to {a.Name} and {b.Name} {a.Surname}.", world.LifeOf(child)[0]);

        // A first and only pairing, both partners' (D1372's remarried read their former partners first — `FamilyTests`).
        Villager couple = world.Villagers.First(v => v.PairedAtTick != 0 && world.ChildrenOf(v.Id).Count > 0 && v.FormerPartners.Count == 0
            && world.FindVillager(v.PartnerId) is { FormerPartners.Count: 0 } p && p.PartnerId == v.Id && world.WidowedNote(v) is null);
        string line = world.LifeOf(couple)[1];
        Assert.StartsWith($"Paired with {world.FindVillager(couple.PartnerId)!.FullName} in Year {SimClock.FromTick(couple.PairedAtTick, world.Config).Year}; ", line);

        Villager dead = world.Villagers.First(v => v.DiedAtTick is not null && v.Epitaph.Length > 0);
        Assert.Contains(dead.Epitaph, world.LifeOf(dead)[^1]);

        SimWorld old = _village.LoadAsAnOlderSave().World;
        Villager unrecorded = old.Villagers.First(v => !v.Founder && v.ArrivedAtTick == 0 && v.CameByLetterOf == 0 && v.BirthTick > 0 && v.ParentIds.First == 0);
        Assert.EndsWith("— before the valley kept its families.", old.LifeOf(unrecorded)[0]);
        Assert.DoesNotContain(old.LifeOf(unrecorded), l => l.Contains(" in Year ") && l.StartsWith("Paired", StringComparison.Ordinal));
    }

    /// <summary>The stone gains fever (§3.3): it had no words for it and read "Died in …." with nothing after.</summary>
    [Fact]
    public void TheStoneSaysFever()
    {
        SimWorld world = _village.Load().World;
        Villager dead = world.Villagers.First(v => v.DiedAtTick is not null);
        dead.CauseOfDeath = CauseOfDeath.Fever;
        Assert.Contains(", of a fever.", world.TheStoneSays(dead));
    }

    /// <summary>
    /// ⭐ The valley's history (§3.4): a year at a time, in order — the cart in Year 1, the first of the second generation, a
    /// hard year where it was noted — worked out from what is kept, so it reads the same after a load.
    /// </summary>
    [Fact]
    public void TheValleysHistoryIsToldFromWhatIsKept()
    {
        SimLoop loop = _village.Load();
        SimWorld world = loop.World;
        world.NoteAHardYear(HardYearKind.Dry);
        List<HistoryLine> history = world.TheValleysHistory();
        foreach (HistoryLine l in history)
        {
            _output.WriteLine($"Year {l.Year} — {l.Text}");
        }

        Assert.Equal(1, history[0].Year);
        Assert.EndsWith("came with the cart.", history[0].Text);
        Assert.Contains(history, l => l.Text.EndsWith("was born, the first of the second generation.", StringComparison.Ordinal));
        Assert.Contains(new HistoryLine(world.Clock.Year, "A dry year."), history);
        Assert.Equal(history.Select(l => l.Year).OrderBy(y => y), history.Select(l => l.Year));

        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "t", "t", "t")))!.AsObject(), ChronicleVillage.Config, null).World;
        Assert.Equal(history, loaded.TheValleysHistory());
    }
}

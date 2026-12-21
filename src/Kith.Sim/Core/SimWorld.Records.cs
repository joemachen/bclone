using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>When a trade had its first master, and who (W13, `town-hall.md §12.4`).</summary>
/// <param name="VillagerId">The master.</param>
/// <param name="Tick">When the records noticed it; <see cref="SimWorld.BeforeTheRecords"/> on a save older than them.</param>
public readonly record struct FirstMaster(int VillagerId, ulong Tick);

/// <summary>When a technique was first worked out here, and by whom (W13, `town-hall.md §12.4`) — and where (D1179).</summary>
/// <param name="FinderId">Who held it first — <see cref="SimWorld.LastKnowerIds"/> on the day it was noticed.</param>
/// <param name="Tick">When the records noticed it; <see cref="SimWorld.BeforeTheRecords"/> on a save older than them.</param>
/// <param name="WorkplaceId">
/// The building it was worked out at — the finder's job that day (`building-history.md §8.1`); 0 for none: a finder with no job, a
/// lesson the carter taught, a row from before the place was kept, or a building since burnt.
/// </param>
public readonly record struct FirstKnown(int FinderId, ulong Tick, int WorkplaceId = 0);

/// <summary>
/// One of the charts' food samples (W13, `town-hall.md §12.6`): what came into the village and what was eaten since the
/// sample before, and what the stores held on the day.
/// </summary>
public readonly record struct FoodSample(ulong Tick, int BroughtIn, int Eaten, int Held);

/// <summary>
/// A point on the people chart: the living on a day, how many of them were children, and how many were old — <b>−1</b> where
/// nobody counted the old (before <see cref="SimWorld.OldKeptSinceTick"/>; D1126, `town-hall.md §12.12`).
/// </summary>
public readonly record struct PeopleSample(ulong Tick, int Alive, int Children, int Old);

/// <summary>
/// How many of the living were old on a day (D1126, `town-hall.md §12.12`) — taken with the food sample. Old is the game's own
/// answer, the frail: <see cref="LifeStage.Elder"/>, set by <c>AgeingSystem</c> from vigour, not age — so a past year's old
/// cannot be worked out afterwards, only counted as it happens.
/// </summary>
public readonly record struct OldSample(ulong Tick, int Old);

/// <summary>One year of the people chart's marks: who was born, died, came and left in it.</summary>
public readonly record struct PeopleYear(int Year, int Born, int Died, int Came, int Left);

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The hall's records (W13, `specs/town-hall.md §12`)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ STATISTICS, NOT STATE — the shape of `FoodEverProduced` and `LogsEverFelled`. Nothing in the sim reads any of
    // this: it is what the town hall's Records window shows, kept from the founding (Joe's call 4, D1122) so the hall,
    // which comes at Year 49–58 in his play, opens on the whole story. **So it is saved and NOT hashed, and no golden
    // moves** (§12.7) — a village that kept these and one that did not are the same village. ⛔ The day the sim reads
    // one of these, it must be hashed in the same commit.
    //
    // ⭐ NOTICED ONCE A DAY, NOT HOOKED INTO EVERY DOOR. A building can arrive five ways (finished, free, a store, a
    // bridge, a house), mastery is set in three places and a technique in two; a daily look at what stands, who has
    // mastered and what is known catches every one of them without a sixth door to forget. A day is a quarter of what
    // the records ever show (a year), and a building that stood less than a day is not one anybody raised. Food has
    // one door already (`RecordFoodProduced`), so it is noted there, to the tick.

    /// <summary>A first noted on a save older than the records: true, but nobody wrote down when (§12.7).</summary>
    public const ulong BeforeTheRecords = ulong.MaxValue;

    private readonly Dictionary<BuildingKind, ulong> _firstRaised = new();
    private readonly Dictionary<int, FirstMaster> _firstMasters = new();
    private readonly Dictionary<int, FirstKnown> _firstKnown = new();

    /// <summary>
    /// The buildings a technique was first worked out at (D1179, `building-history.md §8.1`): workplace id → its technique ids, in
    /// technique order. ⛔ A derived index — kept where <see cref="_firstKnown"/> changes (the day's note, the load, a fire),
    /// never saved, never hashed (D335): the fact is <see cref="FirstKnown.WorkplaceId"/>.
    /// </summary>
    private readonly Dictionary<int, List<int>> _firstWorkedOutAt = new();
    private readonly Dictionary<Goods, ulong> _firstBroughtIn = new();
    private readonly Dictionary<int, ulong> _firstKept = new();
    private readonly List<FoodSample> _foodSamples = new();
    private readonly List<OldSample> _oldSamples = new();

    /// <summary>The lifetime counters at the last food sample, so the next one is what came since (§12.6).</summary>
    private int _sampledIn;

    private int _sampledEaten;

    /// <summary>When the records began: the founding, or the tick an older save was first loaded (§12.6).</summary>
    public ulong RecordsKeptSinceTick { get; private set; }

    /// <summary>The charts' food samples, oldest first, one every <see cref="Config.SimConfig.RecordsSampleDays"/>.</summary>
    public IReadOnlyList<FoodSample> FoodSamples => _foodSamples;

    /// <summary>
    /// When the old began to be counted (D1126): the founding, or the tick a save from before it was first loaded — which on a
    /// save with W13's records is later than <see cref="RecordsKeptSinceTick"/>, so the two charts each say their own.
    /// </summary>
    public ulong OldKeptSinceTick { get; private set; }

    /// <summary>The count of the living old, oldest first, taken with each food sample (D1126, `town-hall.md §12.12`).</summary>
    public IReadOnlyList<OldSample> OldSamples => _oldSamples;

    /// <summary>When the first building of this kind stood here; null if none ever has.</summary>
    public ulong? FirstRaisedAtTick(BuildingKind kind) => _firstRaised.TryGetValue(kind, out ulong t) ? t : null;

    /// <summary>A trade's first master here (by skill id); null if it has never had one.</summary>
    public FirstMaster? FirstMasterOf(int skillId) => _firstMasters.TryGetValue(skillId, out FirstMaster m) ? m : null;

    /// <summary>When a technique was first worked out here, and by whom; null if never. A lost one keeps its entry.</summary>
    public FirstKnown? FirstKnownOf(int techniqueId) => _firstKnown.TryGetValue(techniqueId, out FirstKnown k) ? k : null;

    /// <summary>When this food first came into the village from its source; null if never.</summary>
    public ulong? FirstBroughtInAtTick(Goods goods) => _firstBroughtIn.TryGetValue(goods, out ulong t) ? t : null;

    /// <summary>When a barn first held a head of this animal (by animal row id); null if never.</summary>
    public ulong? FirstKeptAtTick(int animal) => _firstKept.TryGetValue(animal, out ulong t) ? t : null;

    /// <summary>A food's first unit, noted at the one door food comes into being through (<see cref="RecordFoodProduced"/>).</summary>
    private void NoteFirstBroughtIn(Goods goods) => _firstBroughtIn.TryAdd(goods, Tick);

    /// <summary>
    /// The records' day (CivicSystem, after this tick's deaths): note every first that has happened since yesterday, and
    /// every <see cref="Config.SimConfig.RecordsSampleDays"/> days take the food sample.
    /// </summary>
    internal void KeepTheRecords()
    {
        int day = Math.Max(1, Config.TicksPerDay);
        if (Tick % (ulong)day != 0UL)
        {
            return;
        }

        NoteWhatStands();
        NoteTheMasters(aliveOnly: true, at: Tick);
        NoteWhatIsKnown(Tick);
        NoteTheHerds(Tick);

        ulong every = (ulong)(day * Math.Max(1, Config.RecordsSampleDays));
        if (Tick % every == 0UL)
        {
            TakeTheFoodSample();
            _oldSamples.Add(new OldSample(Tick, TheLivingOld()));
        }
    }

    /// <summary>The living old today — the frail, <see cref="LifeStage.Elder"/> (D1126).</summary>
    private int TheLivingOld()
    {
        int old = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i] is { Alive: true, LifeStage: LifeStage.Elder })
            {
                old++;
            }
        }

        return old;
    }

    private void TakeTheFoodSample()
    {
        int broughtIn = FoodEverProduced + FoodEverBroughtIn;
        _foodSamples.Add(new FoodSample(Tick, broughtIn - _sampledIn, FoodEverEaten - _sampledEaten, FoodTheVillageHolds()));
        _sampledIn = broughtIn;
        _sampledEaten = FoodEverEaten;
    }

    /// <summary>Every kind of building standing, at the tick it was raised — earlier than any noted, it wins.</summary>
    private void NoteWhatStands()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HasHome)
            {
                NoteRaised(Households[i].HomeKind, Households[i].HomeRaisedAtTick);
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (!Workplaces[i].IsSite && BuildingKindOf(Workplaces[i]) is BuildingKind kind)
            {
                NoteRaised(kind, Workplaces[i].RaisedAtTick);
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].RaisedAs is BuildingKind kind)
            {
                NoteRaised(kind, StoreBuildings[i].RaisedAtTick);
            }
        }

        for (int i = 0; i < Libraries.Count; i++) { NoteRaised(Libraries[i].Kind, Libraries[i].RaisedAtTick); }
        for (int i = 0; i < Wells.Count; i++) { NoteRaised(Wells[i].Kind, Wells[i].RaisedAtTick); }
        for (int i = 0; i < Bridges.Count; i++) { NoteRaised(Bridges[i].Kind, Bridges[i].RaisedAtTick); }
        for (int i = 0; i < Monuments.Count; i++) { NoteRaised(Monuments[i].Kind, Monuments[i].RaisedAtTick); }
        for (int i = 0; i < Pens.Count; i++) { NoteRaised(Pens[i].Kind, Pens[i].RaisedAtTick); }
        if (TownHall is TownHall hall)
        {
            NoteRaised(BuildingKind.TownHall, hall.RaisedAtTick);
        }
    }

    /// <remarks>
    /// ⚠️ <see cref="BeforeTheRecords"/> is the earliest of all, though it is the largest number: a standing cabin's own tick
    /// must not overwrite it the next day (D1142 — the proven "before the records" would have lasted until the next dawn).
    /// </remarks>
    private void NoteRaised(BuildingKind kind, ulong at)
    {
        if (!_firstRaised.TryGetValue(kind, out ulong noted) || (noted != BeforeTheRecords && at < noted))
        {
            _firstRaised[kind] = at;
        }
    }

    /// <summary>The first master of every trade not yet noted — in the villagers' order, so the same run names the same one.</summary>
    private void NoteTheMasters(bool aliveOnly, ulong at)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (aliveOnly && !v.Alive)
            {
                continue;
            }

            for (int s = 0; s < v.Skills.Count; s++)
            {
                if (v.Skills[s].Mastered)
                {
                    _firstMasters.TryAdd(v.Skills[s].SkillId, new FirstMaster(v.Id, at));
                }
            }
        }
    }

    private void NoteWhatIsKnown(ulong at)
    {
        for (int id = 0; id < KnowledgeStates.Length; id++)
        {
            if (KnowledgeStates[id] != KnowledgeState.Unknown && !_firstKnown.ContainsKey(id))
            {
                var first = new FirstKnown(LastKnowerIds[id], at, WhereItWasWorkedOut(id, LastKnowerIds[id]));
                _firstKnown.Add(id, first);
                IndexThePlace(id, first);
            }
        }
    }

    /// <summary>
    /// The building a technique was first worked out at (`building-history.md §8.1`): the finder's job on the day it is noted, if
    /// they are alive and hold one at a standing workplace — and none for a lesson the carter taught (W11): that was not worked
    /// out here.
    /// </summary>
    private int WhereItWasWorkedOut(int technique, int finderId)
    {
        for (int i = 0; i < CarterTaught.Count; i++)
        {
            if (CarterTaught[i].Technique == technique)
            {
                return 0;
            }
        }

        return FindVillager(finderId) is { Alive: true, WorkplaceId: > 0 } finder
            && FindWorkplace(finder.WorkplaceId) is { IsSite: false } place
            ? place.Id
            : 0;
    }

    private void IndexThePlace(int technique, FirstKnown first)
    {
        if (first.WorkplaceId == 0)
        {
            return;
        }

        if (!_firstWorkedOutAt.TryGetValue(first.WorkplaceId, out List<int>? techniques))
        {
            techniques = new List<int>();
            _firstWorkedOutAt.Add(first.WorkplaceId, techniques);
        }

        int at = techniques.BinarySearch(technique);
        if (at < 0)
        {
            techniques.Insert(~at, technique);
        }
    }

    /// <summary>The techniques first worked out at this building, in technique order; none if it carries no mark (§8.1).</summary>
    public IReadOnlyList<int> TechniquesFirstWorkedOutAt(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return _firstWorkedOutAt.TryGetValue(workplace.Id, out List<int>? techniques) ? techniques : Array.Empty<int>();
    }

    /// <summary>
    /// A fire took the building (§8.2): its techniques name no building now — the records keep who worked them out and when.
    /// </summary>
    internal void ForgetTheMarksAt(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (!_firstWorkedOutAt.Remove(workplace.Id, out List<int>? techniques))
        {
            return;
        }

        foreach (int technique in techniques)
        {
            _firstKnown[technique] = _firstKnown[technique] with { WorkplaceId = 0 };
        }
    }

    /// <summary>
    /// Why Remove refuses this building (§8.2), or null: a sentence naming who first worked what out here, and when.
    /// </summary>
    public string? WhyItIsKept(Workplace workplace)
    {
        IReadOnlyList<int> techniques = TechniquesFirstWorkedOutAt(workplace);
        if (techniques.Count == 0)
        {
            return null;
        }

        return $"{Capitalised(workplace.Name)} is where "
            + string.Join(", and ", techniques.Select(t => $"{FinderOf(t)} first worked out {TechniqueCalled(t)}, in Year {YearFirstKnown(t)}"))
            + " — the village keeps it.";
    }

    /// <summary>The card's lines (§8.4): <i>"Here Kaelridge Ridge first worked out the windmill's sails, in Year 31."</i> — one a technique.</summary>
    public IReadOnlyList<string> FirstWorkedOutHere(Workplace workplace) =>
        TechniquesFirstWorkedOutAt(workplace)
            .Select(t => $"Here {FinderOf(t)} first worked out {TechniqueCalled(t)}, in Year {YearFirstKnown(t)}.")
            .ToList();

    private string FinderOf(int technique) => FindVillager(_firstKnown[technique].FinderId)?.FullName ?? "somebody";

    private string TechniqueCalled(int technique) => TechniquesCatalog[technique]?.Name.ToLowerInvariant() ?? "something";

    private int YearFirstKnown(int technique) => SimClock.FromTick(_firstKnown[technique].Tick, Config).Year;

    private void NoteTheHerds(ulong at)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herdsman, IsSite: false, HerdHead: > 0 } barn)
            {
                _firstKept.TryAdd(barn.HerdKind ?? 0, at);
            }
        }
    }

    /// <summary>
    /// A save from before the records (§12.7): fill in what the village plainly has — the buildings standing at the
    /// ticks they were raised, and every master, technique, food and herd as met <see cref="BeforeTheRecords"/> — and
    /// start the food chart from here.
    /// </summary>
    private void BeginTheRecordsOnAnOlderSave()
    {
        RecordsKeptSinceTick = Tick;
        OldKeptSinceTick = Tick;
        NoteWhatStands();
        ProveWhatStoodFirst();

        // The masters, the dead too, oldest first: the likeliest first master is the one born earliest.
        var byBirth = new List<Villager>(Villagers);
        byBirth.Sort(static (a, b) => a.BirthTick != b.BirthTick ? a.BirthTick.CompareTo(b.BirthTick) : a.Id.CompareTo(b.Id));
        foreach (Villager v in byBirth)
        {
            for (int s = 0; s < v.Skills.Count; s++)
            {
                if (v.Skills[s].Mastered)
                {
                    _firstMasters.TryAdd(v.Skills[s].SkillId, new FirstMaster(v.Id, BeforeTheRecords));
                }
            }
        }

        // A technique known now, or one lost (unknown, with a last knower on record).
        for (int id = 0; id < KnowledgeStates.Length; id++)
        {
            if (KnowledgeStates[id] != KnowledgeState.Unknown || LastKnowerIds[id] != 0)
            {
                _firstKnown.TryAdd(id, new FirstKnown(LastKnowerIds[id], BeforeTheRecords));
            }
        }

        foreach ((Goods goods, int amount) in _foodEverProducedOf)
        {
            if (amount > 0)
            {
                _firstBroughtIn.TryAdd(goods, BeforeTheRecords);
            }
        }

        NoteTheHerds(BeforeTheRecords);
        _sampledIn = FoodEverProduced + FoodEverBroughtIn;
        _sampledEaten = FoodEverEaten;
    }

    /// <summary>
    /// ⭐ What stands proves what stood (D1123, D1142): every village's first house is a cabin — the cottage is learned in the
    /// third generation and a house is rebuilt up its tiers (D721) — and a stone bridge is a wooden one set in stone (D546),
    /// learned from a thousand crossings of one. So a cabin noted later than the first cottage or manor, or not noted at all,
    /// stood before the records; and so did a wooden bridge against a stone one. Seen twice on saves from before the records:
    /// his Ashbourne, all cottages, showed a blank (D1123); his Hollowmere showed "House", Year 83 — its one cabin still standing
    /// — with manors from 74 (D1142). Run on every load too, so a save already holding the wrong year is put right.
    /// </summary>
    /// <remarks>
    /// A cottage later than a manor is left as it is: a cabin can be rebuilt straight into a manor (`HomesBuiltAs`), so the
    /// oldest cottage standing may truly be the first. Never fires in a village whose records began at its founding: its
    /// first cabin and its first wooden bridge are noted long before anything they are proven by.
    /// </remarks>
    private void ProveWhatStoodFirst()
    {
        ProveFirst(BuildingKind.Home, BuildingKind.Cottage);
        ProveFirst(BuildingKind.Home, BuildingKind.Manor);
        ProveFirst(BuildingKind.Bridge, BuildingKind.StoneBridge);
    }

    private void ProveFirst(BuildingKind first, BuildingKind after)
    {
        if (_firstRaised.TryGetValue(after, out ulong at)
            && (!_firstRaised.TryGetValue(first, out ulong noted) || (noted != BeforeTheRecords && noted > at)))
        {
            _firstRaised[first] = BeforeTheRecords;
        }
    }

    /// <summary>The records as a save holds them (§12.7). A tick that is <see cref="BeforeTheRecords"/> is written as -1.</summary>
    private JsonObject RecordsToSave()
    {
        static int At(ulong tick) => tick == BeforeTheRecords ? -1 : checked((int)tick);
        var samples = new List<int>(_foodSamples.Count * 4);
        foreach (FoodSample f in _foodSamples)
        {
            samples.Add(At(f.Tick));
            samples.Add(f.BroughtIn);
            samples.Add(f.Eaten);
            samples.Add(f.Held);
        }

        var old = new List<int>(_oldSamples.Count * 2);
        foreach (OldSample o in _oldSamples)
        {
            old.Add(At(o.Tick));
            old.Add(o.Old);
        }

        return new JsonObject
        {
            ["since"] = SaveWriter.Hex(RecordsKeptSinceTick),
            ["raised"] = new JsonArray(_firstRaised.OrderBy(p => p.Key).Select(p => (JsonNode)new JsonArray((int)p.Key, At(p.Value))).ToArray()),
            ["masters"] = new JsonArray(_firstMasters.OrderBy(p => p.Key).Select(p => (JsonNode)new JsonArray(p.Key, p.Value.VillagerId, At(p.Value.Tick))).ToArray()),
            ["known"] = new JsonArray(_firstKnown.OrderBy(p => p.Key).Select(p => (JsonNode)new JsonArray(p.Key, p.Value.FinderId, At(p.Value.Tick), p.Value.WorkplaceId)).ToArray()),
            ["brought_in"] = new JsonArray(_firstBroughtIn.OrderBy(p => p.Key).Select(p => (JsonNode)new JsonArray((int)p.Key, At(p.Value))).ToArray()),
            ["kept"] = new JsonArray(_firstKept.OrderBy(p => p.Key).Select(p => (JsonNode)new JsonArray(p.Key, At(p.Value))).ToArray()),
            ["food_count"] = _foodSamples.Count,
            ["food"] = SaveWriter.PackedInts(samples),
            ["sampled_in"] = _sampledIn,
            ["sampled_eaten"] = _sampledEaten,
            ["old_since"] = SaveWriter.Hex(OldKeptSinceTick),
            ["old_count"] = _oldSamples.Count,
            ["old"] = SaveWriter.PackedInts(old),
        };
    }

    /// <summary>The records back from a save — or, from a save older than them, begun from what it holds (§12.7).</summary>
    private void ReadTheRecords(SaveReader? records)
    {
        if (records is null)
        {
            BeginTheRecordsOnAnOlderSave();
            return;
        }

        static ulong At(int tick) => tick < 0 ? BeforeTheRecords : (ulong)tick;
        RecordsKeptSinceTick = records.ULong("since");
        foreach (int[] row in Rows(records, "raised", 2))
        {
            _firstRaised[(BuildingKind)row[0]] = At(row[1]);
        }

        ProveWhatStoodFirst();

        foreach (int[] row in Rows(records, "masters", 3))
        {
            _firstMasters[row[0]] = new FirstMaster(row[1], At(row[2]));
        }

        // ⭐ Four numbers since D1179 — the place; an older save's three load as no building (`building-history.md §8.3`).
        foreach (int[] row in Rows(records, "known", 3, wider: 4))
        {
            var first = new FirstKnown(row[1], At(row[2]), row.Length > 3 ? row[3] : 0);
            _firstKnown[row[0]] = first;
            IndexThePlace(row[0], first);
        }

        foreach (int[] row in Rows(records, "brought_in", 2))
        {
            _firstBroughtIn[(Goods)row[0]] = At(row[1]);
        }

        foreach (int[] row in Rows(records, "kept", 2))
        {
            _firstKept[row[0]] = At(row[1]);
        }

        var samples = new int[records.Int("food_count") * 4];
        records.IntsInto("food", samples);
        for (int i = 0; i < samples.Length; i += 4)
        {
            _foodSamples.Add(new FoodSample(At(samples[i]), samples[i + 1], samples[i + 2], samples[i + 3]));
        }

        _sampledIn = records.Int("sampled_in");
        _sampledEaten = records.Int("sampled_eaten");

        // ⭐ W13's records kept no count of the old (D1126): on such a save it begins at the load, and the chart says so.
        if (!records.HasValue("old_since"))
        {
            OldKeptSinceTick = Tick;
            return;
        }

        OldKeptSinceTick = records.ULong("old_since");
        var old = new int[records.Int("old_count") * 2];
        records.IntsInto("old", old);
        for (int i = 0; i < old.Length; i += 2)
        {
            _oldSamples.Add(new OldSample(At(old[i]), old[i + 1]));
        }
    }

    private static IEnumerable<int[]> Rows(SaveReader save, string key, int width, int? wider = null)
    {
        JsonArray array = save.Array(key);
        for (int i = 0; i < array.Count; i++)
        {
            if (array[i] is not JsonArray row || (row.Count != width && row.Count != wider))
            {
                throw new SaveFormatException($"{save.Path}.{key}[{i}]: not {width}{(wider is int w ? $" or {w}" : string.Empty)} numbers.");
            }

            var values = new int[row.Count];
            for (int c = 0; c < row.Count; c++)
            {
                values[c] = row[c]!.GetValue<int>();
            }

            yield return values;
        }
    }

    // ---------------------------------------------------------------
    //  The people chart — worked out from the villagers, kept nowhere (§12.6)
    // ---------------------------------------------------------------

    /// <summary>The tick a villager joined the village — the founding, the day a nomad settled, or their birth.</summary>
    private static ulong JoinedAtTick(Villager v) =>
        v.ArrivedAtTick != 0UL ? v.ArrivedAtTick : v.Founder || v.BirthTick < 0 ? 0UL : (ulong)v.BirthTick;

    /// <summary>
    /// The living, and the children among them, every <paramref name="stepDays"/> days from the founding to today —
    /// worked out from each villager's joining, birth and going (<see cref="MostEverAlive"/>'s reading), so it reaches
    /// back to the founding on any save and is kept nowhere. ⚠️ Asked when the chart is opened or the village changes,
    /// never a frame at a time (CLAUDE.md).
    /// </summary>
    /// <remarks>
    /// ⭐ The old are the one count that is <b>kept</b>, not worked out (D1126): each point takes the old sample on its tick, today
    /// the living old, and −1 where none was taken — before <see cref="OldKeptSinceTick"/>, or on a tick off the samples' step.
    /// </remarks>
    public List<PeopleSample> PeopleHistory(int stepDays)
    {
        ulong step = (ulong)(Math.Max(1, Config.TicksPerDay) * Math.Max(1, stepDays));
        long childTicks = (long)Config.AdultAge * Config.TicksPerYear;
        var samples = new List<PeopleSample>((int)(Tick / step) + 2);
        for (ulong at = 0UL; ; at += step)
        {
            ulong t = Math.Min(at, Tick);
            int alive = 0, children = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                Villager v = Villagers[i];
                if (JoinedAtTick(v) > t || (v.GoneAtTick is ulong gone && gone <= t))
                {
                    continue;
                }

                alive++;
                if ((long)t - v.BirthTick < childTicks)
                {
                    children++;
                }
            }

            samples.Add(new PeopleSample(t, alive, children, t == Tick ? TheLivingOld() : OldOn(t)));
            if (t == Tick)
            {
                return samples;
            }
        }
    }

    /// <summary>The old sample taken on this tick, or −1 if none was (D1126). The samples are in tick order, so it is a halving search.</summary>
    private int OldOn(ulong tick)
    {
        int lo = 0, hi = _oldSamples.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >>> 1;
            ulong at = _oldSamples[mid].Tick;
            if (at == tick)
            {
                return _oldSamples[mid].Old;
            }

            if (at < tick)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return -1;
    }

    /// <summary>Each year from the founding to this one: who was born here, died, came up the valley and left.</summary>
    public List<PeopleYear> PeopleByYear()
    {
        int tpy = Math.Max(1, Config.TicksPerYear);
        int years = (int)(Tick / (ulong)tpy) + 1;
        var born = new int[years];
        var died = new int[years];
        var came = new int[years];
        var left = new int[years];
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (!v.Founder)
            {
                int joined = (int)(JoinedAtTick(v) / (ulong)tpy);
                if (joined < years)
                {
                    (v.ArrivedAtTick != 0UL ? came : born)[joined]++;
                }
            }

            if (v.DiedAtTick is ulong d && (int)(d / (ulong)tpy) < years)
            {
                died[(int)(d / (ulong)tpy)]++;
            }
            else if (v.LeftAtTick is ulong l && (int)(l / (ulong)tpy) < years)
            {
                left[(int)(l / (ulong)tpy)]++;
            }
        }

        var list = new List<PeopleYear>(years);
        for (int y = 0; y < years; y++)
        {
            list.Add(new PeopleYear(y + 1, born[y], died[y], came[y], left[y]));
        }

        return list;
    }
}

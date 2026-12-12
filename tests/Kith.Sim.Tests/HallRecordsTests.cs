using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W13's records (`specs/town-hall.md §12.7`) — what the hall's Records window reads: the first of every kind of
/// building, every trade's first master, every technique's first knowing, every food's and herd's first coming, and the
/// food chart's samples. <b>Statistics, not state: saved, never hashed, and nothing in the sim reads them.</b>
/// </summary>
public sealed class HallRecordsTests
{
    private static readonly SimConfig Config = ShippedConfig.Load();

    private static SimLoop Played(int ticks, SimConfig? config = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(config ?? Config);
        ColdStartTests.PlayTheOpening(loop.World);
        loop.Step(ticks);
        return loop;
    }

    /// <summary>
    /// ⛔ THE GUARD THAT MATTERS MOST: a village sampling its food every day and one sampling it every ten play the same
    /// ticks to the same hash. The day the sim reads a record, this goes red — and it must then be hashed (§12.7).
    /// </summary>
    [Fact]
    public void HowOftenTheRecordsAreKeptChangesNothingAboutTheVillage()
    {
        const int ticks = 480 * 2;
        SimLoop tens = Played(ticks);
        SimLoop days = Played(ticks, Config with { RecordsSampleDays = 1 });
        Assert.NotEmpty(tens.World.FoodSamples);
        Assert.True(days.World.FoodSamples.Count > tens.World.FoodSamples.Count * 5,
            $"Sampling every day kept {days.World.FoodSamples.Count} samples to every ten days' {tens.World.FoodSamples.Count}.");
        Assert.Equal(days.World.FoodSamples.Count, days.World.OldSamples.Count); // the old ride with the food (D1126), so this covers them
        Assert.Equal(StateHash.Compute(tens.World), StateHash.Compute(days.World));
    }

    /// <summary>A sample every ten days from the founding, and between them every unit of food that came in and was eaten.</summary>
    [Fact]
    public void TheFoodChartAccountsForEveryMeal()
    {
        SimLoop loop = Played((480 * 3) + 1); // to the end of tick 1,440: a sample on the founding's tick and 36 more
        SimWorld world = loop.World;
        int every = world.Config.TicksPerDay * world.Config.RecordsSampleDays;
        Assert.Equal(0UL, world.RecordsKeptSinceTick);
        Assert.Equal((480 * 3 / every) + 1, world.FoodSamples.Count);
        Assert.Equal(0UL, world.FoodSamples[0].Tick);
        Assert.Equal(world.Tick - 1UL, world.FoodSamples[^1].Tick);
        Assert.Equal(world.FoodEverEaten, world.FoodSamples.Sum(s => s.Eaten));
        Assert.Equal(world.FoodEverProduced + world.FoodEverBroughtIn, world.FoodSamples.Sum(s => s.BroughtIn));
        Assert.Equal(world.FoodTheVillageHolds(), world.FoodSamples[^1].Held);
        Assert.True(world.FoodEverEaten > 0, "Three years and nobody ate: the test is blind.");
        Assert.True(world.FirstBroughtInAtTick(Goods.Produce) < world.Tick, "Food came in and its first coming was not noted.");
    }

    /// <summary>Every kind of building standing is on a shelf, at the tick the first of it stood.</summary>
    [Fact]
    public void EveryKindStandingIsShelvedAtItsFirstRaising()
    {
        SimWorld world = Played(480 * 2).World;
        int shelved = 0;
        foreach (Workplace w in world.Workplaces)
        {
            if (!w.IsSite && world.BuildingKindOf(w) is BuildingKind kind)
            {
                ulong? first = world.FirstRaisedAtTick(kind);
                Assert.True(first is not null, $"A {kind} stands and is not on the shelf.");
                Assert.True(first <= w.RaisedAtTick, $"The {kind}'s first raising is after one standing.");
                shelved++;
            }
        }

        foreach (Household h in world.Households.Where(h => h.HasHome))
        {
            Assert.True(world.FirstRaisedAtTick(h.HomeKind) <= h.HomeRaisedAtTick);
            shelved++;
        }

        Assert.True(shelved >= 3, $"Only {shelved} buildings stood after two years: the test is blind.");
        Assert.Null(world.FirstRaisedAtTick(BuildingKind.ShiningRock));
    }

    /// <summary>The first master of a trade is named, on the day they were noticed — and a second master changes nothing.</summary>
    [Fact]
    public void ATradesFirstMasterIsKeptAndTheSecondIsNot()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config);
        SimWorld world = loop.World;
        SkillRow mining = world.SkillGrownBy(JobKind.Miner)!;
        Assert.Null(world.FirstMasterOf(mining.Id));
        Villager first = world.Villagers[0];
        Villager second = world.Villagers[1];
        first.ProgressIn(mining.Id).Mastered = true;
        loop.Step(world.Config.TicksPerDay);
        FirstMaster? noted = world.FirstMasterOf(mining.Id);
        Assert.Equal(first.Id, noted?.VillagerId);
        Assert.True(noted?.Tick < world.Tick && noted?.Tick % (ulong)world.Config.TicksPerDay == 0UL, $"Noted at {noted?.Tick}.");

        second.ProgressIn(mining.Id).Mastered = true;
        loop.Step(world.Config.TicksPerDay * 3);
        Assert.Equal(noted, world.FirstMasterOf(mining.Id));
    }

    /// <summary>A technique known is noted with its knower, and one lost keeps its entry — the shelf's "we knew this once".</summary>
    [Fact]
    public void ATechniqueKnownIsKeptAfterItIsLost()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config);
        SimWorld world = loop.World;
        int id = Enumerable.Range(0, world.KnowledgeStates.Length).First(i => world.KnowledgeStates[i] == KnowledgeState.Unknown);
        Assert.Null(world.FirstKnownOf(id));
        world.KnowledgeStates[id] = KnowledgeState.Known;
        world.LastKnowerIds[id] = world.Villagers[2].Id;
        world.KeepTheRecords(); // directly: nobody alive carries it, so the knowledge system would take it back first
        FirstKnown? known = world.FirstKnownOf(id);
        Assert.Equal(world.Villagers[2].Id, known?.FinderId);

        world.KnowledgeStates[id] = KnowledgeState.Unknown;
        loop.Step(world.Config.TicksPerDay);
        Assert.Equal(known, world.FirstKnownOf(id));
    }

    /// <summary>
    /// A save from before the records opens with what it plainly has (§12.7): its buildings at the ticks they stood, its
    /// masters and foods met before the records, the food chart begun from the load — and the same hash.
    /// </summary>
    [Fact]
    public void ASaveFromBeforeTheRecordsIsFilledInFromWhatItHolds()
    {
        SimLoop loop = Played(480 * 2);
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-10 12:00", "test");
        Assert.True(document["world"]!.AsObject().Remove("records"));
        SimWorld older = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config).World;

        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(older));
        Assert.Equal(older.Tick, older.RecordsKeptSinceTick);
        Assert.Empty(older.FoodSamples);
        foreach (Workplace w in older.Workplaces.Where(w => !w.IsSite))
        {
            Assert.Equal(loop.World.FirstRaisedAtTick(older.BuildingKindOf(w)!.Value), older.FirstRaisedAtTick(older.BuildingKindOf(w)!.Value));
        }

        int masters = 0;
        for (int s = 0; s < older.Config.Skills.Count; s++)
        {
            if (loop.World.FirstMasterOf(older.Config.Skills[s].Id) is not null)
            {
                Assert.Equal(SimWorld.BeforeTheRecords, older.FirstMasterOf(older.Config.Skills[s].Id)?.Tick);
                masters++;
            }
        }

        Assert.True(masters > 0, "No master after two years: the test is blind.");
        Assert.Equal(SimWorld.BeforeTheRecords, older.FirstBroughtInAtTick(Goods.Produce));

        // ⭐ What stands proves what stood (D1123): a village of cottages had Homes first — seen as a false blank on his Ashbourne.
        foreach (Household h in loop.World.Households.Where(h => h.HasHome))
        {
            loop.World.SetHomeKind(h, BuildingKind.Cottage);
        }

        JsonObject cottages = SaveGame.Capture(loop, "test", "2026-12-10 12:00", "test");
        Assert.True(cottages["world"]!.AsObject().Remove("records"));
        SimWorld ofCottages = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(cottages))!.AsObject(), loop.World.Config).World;
        Assert.Equal(SimWorld.BeforeTheRecords, ofCottages.FirstRaisedAtTick(BuildingKind.Home));

        // ⭐ And saved again, a "before the records" survives the round trip as itself.
        SimLoop again = SaveGame.Load(
            JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(new SimLoop(older, SimFactory.CreatePhase0Systems()), "test", "2026-12-10 12:00", "test")))!.AsObject(), older.Config);
        Assert.Equal(SimWorld.BeforeTheRecords, again.World.FirstBroughtInAtTick(Goods.Produce));
        Assert.Equal(older.RecordsKeptSinceTick, again.World.RecordsKeptSinceTick);
    }

    /// <summary>
    /// ⭐ A cabin standing among older cottages is not the first house (D1142, his Hollowmere: "House" read Year 83 with manors
    /// standing from 74). A save from before the records proves a cabin before the oldest cottage — and the next day's look at
    /// what stands, the cabin's own tick in hand, leaves the proof alone. An older cabin is the first, and keeps its year.
    /// </summary>
    [Fact]
    public void AnOlderSavesCabinAmongOlderCottagesIsNotTheFirstHouse()
    {
        SimLoop loop = Played(480 * 2);
        List<Household> houses = loop.World.Households.Where(h => h.HasHome).ToList();
        Assert.True(houses.Count >= 2, $"Only {houses.Count} houses after two years: the test is blind.");
        loop.World.SetHomeKind(houses[0], BuildingKind.Cottage);
        houses[0].HomeRaisedAtTick = 100;
        foreach (Household cabin in houses.Skip(1))
        {
            cabin.HomeRaisedAtTick = 200;
        }

        SimLoop older = LoadedWithoutRecords(loop);
        Assert.Equal(100UL, older.World.FirstRaisedAtTick(BuildingKind.Cottage));
        Assert.Equal(SimWorld.BeforeTheRecords, older.World.FirstRaisedAtTick(BuildingKind.Home));
        older.Step(older.World.Config.TicksPerDay);
        Assert.Equal(SimWorld.BeforeTheRecords, older.World.FirstRaisedAtTick(BuildingKind.Home));

        foreach (Household cabin in houses.Skip(1))
        {
            cabin.HomeRaisedAtTick = 50;
        }

        Assert.Equal(50UL, LoadedWithoutRecords(loop).World.FirstRaisedAtTick(BuildingKind.Home));
    }

    /// <summary>
    /// ⭐ And a save that already holds the wrong year is put right when it loads (D1142): a cabin later than the first cottage
    /// or manor, or a wooden bridge later than a stone one, was before the records. A cottage later than a manor is left — a
    /// cabin can be rebuilt straight into a manor — and so is a first that truly came first.
    /// </summary>
    [Fact]
    public void AWrongFirstYearASaveHoldsIsPutRightOnLoad()
    {
        SimLoop loop = Played(480);
        SimWorld wrong = LoadedWithRaised(loop, (BuildingKind.Home, 900), (BuildingKind.Cottage, 500), (BuildingKind.Bridge, 900), (BuildingKind.StoneBridge, 500));
        Assert.Equal(SimWorld.BeforeTheRecords, wrong.FirstRaisedAtTick(BuildingKind.Home));
        Assert.Equal(500UL, wrong.FirstRaisedAtTick(BuildingKind.Cottage));
        Assert.Equal(SimWorld.BeforeTheRecords, wrong.FirstRaisedAtTick(BuildingKind.Bridge));
        Assert.Equal(500UL, wrong.FirstRaisedAtTick(BuildingKind.StoneBridge));

        SimWorld byManor = LoadedWithRaised(loop, (BuildingKind.Home, 900), (BuildingKind.Cottage, 950), (BuildingKind.Manor, 500));
        Assert.Equal(SimWorld.BeforeTheRecords, byManor.FirstRaisedAtTick(BuildingKind.Home));
        Assert.Equal(950UL, byManor.FirstRaisedAtTick(BuildingKind.Cottage));

        SimWorld blank = LoadedWithRaised(loop, (BuildingKind.Cottage, 500), (BuildingKind.StoneBridge, 500));
        Assert.Equal(SimWorld.BeforeTheRecords, blank.FirstRaisedAtTick(BuildingKind.Home));
        Assert.Equal(SimWorld.BeforeTheRecords, blank.FirstRaisedAtTick(BuildingKind.Bridge));

        SimWorld right = LoadedWithRaised(loop, (BuildingKind.Home, 400), (BuildingKind.Cottage, 500), (BuildingKind.Bridge, 400), (BuildingKind.StoneBridge, 500));
        Assert.Equal(400UL, right.FirstRaisedAtTick(BuildingKind.Home));
        Assert.Equal(400UL, right.FirstRaisedAtTick(BuildingKind.Bridge));

        // A new game's records, saved and loaded, are not touched: its first cabin was noted before anything proves it.
        Assert.Equal(loop.World.FirstRaisedAtTick(BuildingKind.Home), LoadedWithRaised(loop).FirstRaisedAtTick(BuildingKind.Home));
    }

    private static SimLoop LoadedWithoutRecords(SimLoop loop)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-11 12:00", "test");
        Assert.True(document["world"]!.AsObject().Remove("records"));
        return SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config);
    }

    /// <summary>The loop saved and loaded with its records' "raised" rows replaced by these; none given keeps its own.</summary>
    private static SimWorld LoadedWithRaised(SimLoop loop, params (BuildingKind Kind, int Tick)[] raised)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-11 12:00", "test");
        if (raised.Length > 0)
        {
            document["world"]!["records"]!["raised"] = new JsonArray(raised.Select(r => (JsonNode)new JsonArray((int)r.Kind, r.Tick)).ToArray());
        }

        return SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config).World;
    }

    /// <summary>
    /// ⭐ Who was old (D1126, Joe: <i>"yes record who was old"</i>, `town-hall.md §12.12`): counted with every food sample, on its
    /// tick — the frail, the card's <i>Elder</i>, which no past year can be worked out for — and read back by the people chart.
    /// </summary>
    [Fact]
    public void TheOldAreCountedWithEveryFoodSample()
    {
        SimLoop loop = Played(480 + 1);
        SimWorld world = loop.World;
        Assert.Equal(0UL, world.OldKeptSinceTick);
        Assert.Equal(world.FoodSamples.Select(f => f.Tick), world.OldSamples.Select(o => o.Tick));

        // A founding this young has nobody old, so one founder is posed near the end of their years: the ageing marks them frail.
        Villager elder = world.Villagers.First(v => v.Founder && v.Alive);
        elder.AgeYears = elder.LifespanYears - 1;
        int every = world.Config.TicksPerDay * world.Config.RecordsSampleDays;
        loop.Step(every);
        Assert.True(elder.Alive, "The posed elder died before the count: the test is blind.");
        Assert.Equal(LifeStage.Elder, elder.LifeStage);
        int living = world.Villagers.Count(v => v.Alive && v.LifeStage == LifeStage.Elder);
        Assert.True(living >= 1);
        Assert.Equal(living, world.OldSamples[^1].Old);
        Assert.Equal(world.FoodSamples[^1].Tick, world.OldSamples[^1].Tick);

        List<PeopleSample> people = world.PeopleHistory(world.Config.RecordsSampleDays);
        foreach (OldSample o in world.OldSamples)
        {
            Assert.Equal(o.Old, people.Single(p => p.Tick == o.Tick).Old);
        }

        Assert.Equal(world.Tick, people[^1].Tick);
        Assert.Equal(living, people[^1].Old);
        Assert.Contains(people, p => p.Old == 0);
    }

    /// <summary>
    /// A save from W13's build kept the records but not the old (D1126): its food chart runs from the founding, its old line from
    /// the load — <b>−1</b> before it, never a guessed zero. A save from before the records begins both at the load; a save that
    /// kept the count gives it back as it was.
    /// </summary>
    [Fact]
    public void ASaveWithoutTheOldCountBeginsItAtTheLoad()
    {
        SimLoop loop = Played(480 * 2);
        Villager elder = loop.World.Villagers.First(v => v.Founder && v.Alive);
        elder.AgeYears = elder.LifespanYears - 1;
        loop.Step(loop.World.Config.TicksPerDay * loop.World.Config.RecordsSampleDays);
        Assert.Contains(loop.World.OldSamples, o => o.Old > 0);

        static SimWorld Loaded(JsonObject document, SimConfig config) =>
            SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), config).World;

        JsonObject kept = SaveGame.Capture(loop, "test", "2026-12-10 12:00", "test");
        SimWorld again = Loaded(kept, loop.World.Config);
        Assert.Equal(loop.World.OldSamples, again.OldSamples);
        Assert.Equal(0UL, again.OldKeptSinceTick);

        JsonObject w13 = SaveGame.Capture(loop, "test", "2026-12-10 12:00", "test");
        JsonObject records = w13["world"]!["records"]!.AsObject();
        Assert.True(records.Remove("old_since") && records.Remove("old_count") && records.Remove("old"));
        SimWorld fromW13 = Loaded(w13, loop.World.Config);
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(fromW13));
        Assert.Equal(0UL, fromW13.RecordsKeptSinceTick);
        Assert.Equal(fromW13.Tick, fromW13.OldKeptSinceTick);
        Assert.Empty(fromW13.OldSamples);
        Assert.Equal(loop.World.FoodSamples, fromW13.FoodSamples);
        List<PeopleSample> people = fromW13.PeopleHistory(fromW13.Config.RecordsSampleDays);
        Assert.All(people.Take(people.Count - 1), p => Assert.Equal(-1, p.Old));
        Assert.Equal(fromW13.Villagers.Count(v => v.Alive && v.LifeStage == LifeStage.Elder), people[^1].Old);
        Assert.True(people[^1].Old > 0);

        JsonObject older = SaveGame.Capture(loop, "test", "2026-12-10 12:00", "test");
        Assert.True(older["world"]!.AsObject().Remove("records"));
        SimWorld fromBefore = Loaded(older, loop.World.Config);
        Assert.Equal(fromBefore.Tick, fromBefore.OldKeptSinceTick);
        Assert.Empty(fromBefore.OldSamples);
    }

    /// <summary>
    /// The sim refuses a hall while a founder lives, as the bar does (§12.7): one rule, so the button and the placement
    /// cannot disagree — and the line says how many founders are left.
    /// </summary>
    [Fact]
    public void TheHallWaitsOnTheFoundersInTheSimToo()
    {
        SimWorld world = SimWorld.Create(Config);
        int founders = world.Villagers.Count(v => v.Founder && v.Alive);
        Assert.True(founders > 1, "A founding with fewer than two founders: the test is blind to the count.");
        Assert.Equal($"The town hall is raised for the founders, once the last of them is gone — {founders} of them still live.",
            world.WhyNotYet(BuildingKind.TownHall));
        Assert.False(world.IsUnlocked(BuildingKind.TownHall));

        world.SaidTheFoundersAreGone = true;
        Assert.Null(world.WhyNotYet(BuildingKind.TownHall));
    }

    /// <summary>The people chart is worked out from the villagers — it starts with the founders and ends with today's living.</summary>
    [Fact]
    public void ThePeopleChartRunsFromTheFoundersToToday()
    {
        SimWorld world = Played(480 * 3).World;

        // A played valley this young buries nobody, so one founder is posed dead in the spring of Year 2 — the chart is a
        // reading of the villagers, and a reading with no deaths in it cannot say whether it counts them.
        Villager gone = world.Villagers.First(v => v.Founder && v.Alive);
        gone.Alive = false;
        gone.DiedAtTick = 480UL * 2;
        List<PeopleSample> people = world.PeopleHistory(10);
        Assert.Equal(world.Villagers.Count(v => v.Founder), people[0].Alive);
        Assert.Equal(world.Villagers.Count(v => v.Alive), people[^1].Alive);
        Assert.Equal(world.Tick, people[^1].Tick);

        List<PeopleYear> years = world.PeopleByYear();
        Assert.Equal(4, years.Count);
        Assert.Equal(1, years[2].Died);
        Assert.Equal(world.Villagers.Count(v => v.Founder) - 1, people.First(p => p.Tick >= 480UL * 2).Alive
            - world.Villagers.Count(v => !v.Founder && v.ArrivedAtTick == 0UL && (ulong)v.BirthTick <= people.First(p => p.Tick >= 480UL * 2).Tick)
            - world.Villagers.Count(v => v.ArrivedAtTick != 0UL && v.ArrivedAtTick <= people.First(p => p.Tick >= 480UL * 2).Tick));
        Assert.Equal(world.Villagers.Count(v => !v.Founder && v.ArrivedAtTick == 0UL), years.Sum(y => y.Born));
        Assert.Equal(world.Villagers.Count(v => v.DiedAtTick is not null), years.Sum(y => y.Died));
        Assert.Equal(
            world.Villagers.Count(v => v.Founder) + years.Sum(y => y.Born + y.Came - y.Died - y.Left),
            world.Villagers.Count(v => v.Alive));
    }

    /// <summary>
    /// The Founders tab (§12.3): a block a founder — the trade of their most years, how long here, how it ended and where
    /// they lie — and one line for the village they left.
    /// </summary>
    [Fact]
    public void TheFoundersTabSaysEachFoundersLifeAndTheVillageTheyLeft()
    {
        SimWorld world = Played(480 * 3).World;
        Villager gone = world.Villagers.First(v => v.Founder && v.Alive);
        gone.Alive = false;
        gone.DiedAtTick = 480UL * 2;
        gone.CauseOfDeath = CauseOfDeath.OldAge;

        List<FounderRecord> founders = world.FoundersRecord();
        Assert.Equal(world.Villagers.Count(v => v.Founder), founders.Count);
        FounderRecord record = founders.Single(f => f.Name == gone.FullName);
        Assert.Equal($"died of old age in Year 3, at {gone.AgeYears}", record.Ended);
        Assert.Equal("2 years here", record.Lived);
        Assert.Equal("lies in no cemetery", record.LiesAt);
        Assert.Matches(@"^(\d+ years|a year|less than a year) a [a-z ]+$|^no one trade$", record.Trade);
        Assert.Contains(founders, f => f.Ended.StartsWith("still living, at ", StringComparison.Ordinal) && f.LiesAt.Length == 0);
        Assert.Equal(
            $"Since them: {world.Villagers.Count(v => !v.Founder)} born or come here; {world.Villagers.Count(v => !v.Founder && v.Alive)} alive.",
            world.SinceTheFounders());
    }

    /// <summary>
    /// The Collections tab (§12.4): five shelves; what stands is met in the year it first stood, a technique never worked
    /// out is a blank that says what it takes, and one lost stays on the shelf — <i>"we knew this once — it went with …"</i>.
    /// </summary>
    [Fact]
    public void TheShelvesHoldWhatWasMetAndALostTechniqueStays()
    {
        SimLoop loop = Played(480 * 2);
        SimWorld world = loop.World;
        List<RecordShelf> shelves = world.Shelves();
        Assert.Equal(new[] { "Buildings", "Fields and beasts", "Techniques", "Masters", "Gifts" }, shelves.Select(s => s.Title));
        Assert.True(shelves[0].Met >= 2, $"Only {shelves[0].Met} kinds of building met in two years: the test is blind.");
        Assert.Contains(shelves[0].Entries, e => e.Met && e.When == "Year 1");
        Assert.Contains(shelves[0].Entries, e => !e.Met && e.When.Length == 0);
        Assert.Equal(0, shelves[4].Met);

        int id = Enumerable.Range(0, world.KnowledgeStates.Length).First(i => world.KnowledgeStates[i] == KnowledgeState.Unknown && world.FirstKnownOf(i) is null);
        TechniqueRow row = world.TechniquesCatalog[id];
        ShelfEntry blank = world.Shelves()[2].Entries[id];
        Assert.False(blank.Met);
        Assert.StartsWith("needs a master ", blank.Note, StringComparison.Ordinal);

        Villager knower = world.Villagers.First(v => v.Alive);
        world.KnowledgeStates[id] = KnowledgeState.Known;
        world.LastKnowerIds[id] = knower.Id;
        world.KeepTheRecords();
        world.KnowledgeStates[id] = KnowledgeState.Unknown;
        ShelfEntry lost = world.Shelves()[2].Entries[id];
        Assert.True(lost.Met && lost.Lost, $"{row.Name}: met {lost.Met}, lost {lost.Lost}.");
        Assert.Equal($"we knew this once — it went with {knower.FullName}", lost.Note);
        KnowledgeRow roster = world.KnowledgeRoster()[id];
        Assert.Equal("lost", roster.State);
        Assert.Equal($"We knew this once — it went with {knower.FullName}.", roster.Lost);
    }

    /// <summary>
    /// The Knowledge tab (§12.5): a technique one living soul carries and nobody has written down says so, by name and age
    /// — the warning `tech-tree.md §8` asks for — and its row names them as its carrier and its best.
    /// </summary>
    [Fact]
    public void TheRosterWarnsWhenOneSoulCarriesAnUnwrittenTechnique()
    {
        SimWorld world = SimWorld.Create(Config);
        int id = Enumerable.Range(0, world.TechniquesCatalog.Count).First(i => world.KnowledgeStates[i] == KnowledgeState.Unknown && world.TechniquesCatalog[i].Recordable);
        TechniqueRow row = world.TechniquesCatalog[id];
        Assert.Equal("not worked out", world.KnowledgeRoster()[id].State);

        Villager only = world.Villagers.First(v => v.Alive && v.FindProgressIn(row.Skill) is not { Mastered: true });
        Assert.DoesNotContain(world.Villagers, v => v != only && v.FindProgressIn(row.Skill) is { Mastered: true });
        only.ProgressIn(row.Skill).Mastered = true;
        world.KnowledgeStates[id] = KnowledgeState.Known;

        KnowledgeRow said = world.KnowledgeRoster()[id];
        Assert.Equal("worked out", said.State);
        Assert.Equal($"{only.Name} ({only.AgeYears})", said.Carriers);
        Assert.Equal(only.Name, said.Best);
        Assert.Equal("not yet", said.Written);
        Assert.Equal($"{only.Name}, {only.AgeYears}, is the only one who knows {row.Name.ToLowerInvariant()}, and it is not written down.", said.AtRisk);
    }
}

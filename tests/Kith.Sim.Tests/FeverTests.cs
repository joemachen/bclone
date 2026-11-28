using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W6 piece 2, step 1 (`specs/health.md §6.1`, D952–D954): fever. Winter only; the weak — the run down, the old, the under-fives
/// — start one far more readily than the well; it passes under a roof; one a person a winter; ten days in bed; from the fifth day
/// an untended weak patient may die of it; a well adult always gets up; and nobody dies of it before the village has known
/// herbalism a full year.
/// </summary>
public sealed class FeverTests
{
    /// <summary>The fixture village with the shipped fever on (the fixture keeps it off, D955).</summary>
    private static SimConfig Config => VillageFixtures.Village with { FeverDays = 10 };

    private static ulong Day(SimConfig c) => (ulong)c.TicksPerDay;

    private static ulong SeasonTicks(SimConfig c) => (ulong)c.TicksPerDay * (ulong)c.DaysPerSeason;

    /// <summary>A founded world, its clock at the first tick of <paramref name="season"/> of Year 1 (3 is winter).</summary>
    private static SimWorld WorldAt(int season, SimConfig? config = null, InMemoryLogSink? log = null)
    {
        SimWorld world = SimFactory.CreatePhase0(config ?? Config, log ?? new InMemoryLogSink()).World;
        world.Tick = SeasonTicks(world.Config) * (ulong)season;
        return world;
    }

    /// <summary>One day of health: the clock a day on, then the system.</summary>
    private static void ADay(SimWorld world)
    {
        world.Tick += Day(world.Config);
        new HealthSystem().Execute(world);
    }

    private static void RunDown(Villager v)
    {
        v.PlainSeasons = 12;
        v.PlainOn = FoodGroup.Forage;
    }

    /// <summary>Only the passing under a roof: nobody starts a fever of their own.</summary>
    private static SimConfig OnlyPassing(SimConfig c) =>
        c with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, HealthFallIllOneInDays = int.MaxValue };

    /// <summary>A village that has known herbalism a year — posed in a second winter (<c>WorldAt(7)</c>), so there is a year behind it.</summary>
    private static void KnownAYear(SimWorld world) => world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;

    private static Villager[] Living(SimWorld world) => world.Villagers.Where(v => v.Alive).ToArray();

    // ---------------------------------------------------------------
    //  Who catches it, and when
    // ---------------------------------------------------------------

    /// <summary>Fever is winter's: a run-down village draws none in spring, summer or autumn, and some in winter.</summary>
    [Fact]
    public void FeverComesOnlyInWinter()
    {
        SimWorld world = WorldAt(0, Config with { HealthFallIllOneInDays = int.MaxValue, FeverStartRunDownOneIn = 3 });
        Villager[] v = Living(world);
        foreach (Villager x in v)
        {
            RunDown(x);
        }

        for (int d = 0; d < world.Config.DaysPerSeason * 3 - 1; d++)
        {
            ADay(world);
            Assert.All(v, x => Assert.Equal(0, x.FeverDay));
        }

        for (int d = 0; d < world.Config.DaysPerSeason; d++)
        {
            ADay(world);
        }

        Assert.Contains(v, x => x.FeverDay > 0 || x.FeverYear > 0);
    }

    /// <summary>
    /// ⭐ The weak start one far more readily than the well (Joe's call 2): over a winter, about a quarter of the run down
    /// (1 in 90 a day), a few of the old and the under-fives (1 in 480), about one well adult in eighty (1 in 2,400).
    /// </summary>
    [Fact]
    public void TheWeakStartAFeverFarMoreReadilyThanTheWell()
    {
        int[] people = new int[4], caught = new int[4];  // run down, old, young, well
        for (ulong seed = 1; seed <= 60; seed++)
        {
            SimWorld world = WorldAt(3, Config with
            {
                Seed = seed,
                HealthFallIllOneInDays = int.MaxValue,
                FeverPassWeakOneIn = 0,
                FeverPassWellOneIn = 0,
            });
            Villager[] v = Living(world);
            RunDown(v[0]);
            v[1].LifeStage = LifeStage.Elder;
            v[2].AgeYears = 3;
            for (int d = 0; d < world.Config.DaysPerSeason - 1; d++)
            {
                ADay(world);
            }

            for (int k = 0; k < 4; k++)
            {
                people[k]++;
                caught[k] += v[k].FeverYear > 0 ? 1 : 0;
            }
        }

        // 1 - (1 - 1/90)^29 ≈ 28 %; (1/480) ≈ 6 %; (1/2400) ≈ 1 %.
        Assert.InRange(caught[0] * 100 / people[0], 12, 48);
        Assert.InRange(caught[1] + caught[2], 1, 20);
        Assert.True(caught[3] <= 4, $"well adults caught {caught[3]} of {people[3]}");
        Assert.True(caught[0] > caught[3] * 3, $"the run down {caught[0]} against the well {caught[3]}");
    }

    /// <summary>
    /// ⭐ It passes under a roof (§6.1): with nobody starting one, a fevered person's housemate catches it and the house next
    /// door never does.
    /// </summary>
    [Fact]
    public void ItPassesUnderARoofAndNotNextDoor()
    {
        int housemate = 0, nextDoor = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            SimWorld world = WorldAt(3, OnlyPassing(Config with { Seed = seed, FeverPassWeakOneIn = 4 }));
            Villager[] v = Living(world);
            Villager sick = v.First(x => x.HouseholdId == v[0].HouseholdId);
            Villager mate = v.First(x => x.HouseholdId == sick.HouseholdId && x.Id != sick.Id);
            Villager away = v.First(x => x.HouseholdId != sick.HouseholdId);
            RunDown(mate);
            RunDown(away);
            sick.FeverDay = 1;
            sick.FeverYear = world.Clock.Year;
            sick.SickDays = world.Config.FeverDays;
            for (int d = 0; d < 8; d++)
            {
                ADay(world);
            }

            housemate += mate.FeverYear > 0 ? 1 : 0;
            nextDoor += away.FeverYear > 0 ? 1 : 0;
        }

        Assert.True(housemate >= 12, $"a weak housemate caught it {housemate} times in 20 winters at 1 in 4 a day");
        Assert.Equal(0, nextDoor);
    }

    /// <summary>One fever a person a winter: up again, they do not start another until next winter.</summary>
    [Fact]
    public void OneFeverAPersonAWinter()
    {
        SimWorld world = WorldAt(3, Config with { HealthFallIllOneInDays = int.MaxValue, FeverStartRunDownOneIn = 1 });
        Villager a = Living(world)[0];
        RunDown(a);
        ADay(world);
        Assert.Equal(1, a.FeverDay);
        Assert.Equal(world.Clock.Year, a.FeverYear);

        // up again (as getting out of bed does)
        a.FeverDay = 0;
        a.SickDays = 0;
        for (int d = 0; d < 20; d++)
        {
            ADay(world);
        }

        Assert.Equal(0, a.FeverDay);

        // the next winter
        world.Tick = SeasonTicks(world.Config) * 7 - Day(world.Config);
        ADay(world);
        Assert.Equal(1, a.FeverDay);
    }

    // ---------------------------------------------------------------
    //  Ten days in bed, and the crisis
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Fevered, they go home to bed until ten days (`fever_days`) from its first have passed, keep their job, and get up when it
    /// breaks — the log says both. A well adult always gets up.
    /// </summary>
    [Fact]
    public void TheFeveredGoHomeToBedForTenDaysAndTheFeverBreaks()
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(Config with { HealthFallIllOneInDays = int.MaxValue }, log);
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        loop.Step(world.Config.TicksPerDay * 10);
        Villager ada = world.Villagers.First(x => x.Alive && x.CanWork);
        int job = ada.WorkplaceId;
        world.GiveAFever(ada);
        Assert.Equal(HealthState.Fever, world.HealthOf(ada));
        Assert.Contains(log.Entries, e => e.Message.Contains($"{ada.FullName} has a fever", StringComparison.Ordinal));

        int toBed = 0;
        while (ada.State != VillagerState.SickInBed)
        {
            loop.Step(1);
            Assert.True(++toBed < world.Config.TicksPerDay * 10, "never got home to bed");
        }

        int inBed = 0;
        while (ada.State == VillagerState.SickInBed)
        {
            loop.Step(1);
            inBed++;
        }

        // Ten days from its first, the walk home among them (D955), give or take a day's turn and a meal.
        int tpd = world.Config.TicksPerDay;
        Assert.InRange(toBed + inBed, (world.Config.FeverDays - 1) * tpd, (world.Config.FeverDays * tpd) + 8);
        Assert.True(ada.Alive);
        Assert.Equal(0, ada.FeverDay);
        Assert.Equal(job, ada.WorkplaceId);
        Assert.Contains(log.Entries, e => e.Message.Contains($"{ada.FullName}'s fever has broken", StringComparison.Ordinal));
    }

    /// <summary>
    /// A fever breaks after its ten days whether or not they ever reached their bed (D955) — nobody is left fevered, and drawing
    /// at the crisis, for ever — and the log says so.
    /// </summary>
    [Fact]
    public void AFeverBreaksAfterItsDaysInBedOrNot()
    {
        var log = new InMemoryLogSink();
        SimWorld world = WorldAt(3, OnlyPassing(Config with { FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 }), log);
        Villager a = Living(world)[0];
        world.GiveAFever(a);
        for (int d = 1; d < world.Config.FeverDays; d++)
        {
            ADay(world);
            Assert.True(a.FeverDay > 0, $"broke on day {d + 1}");
        }

        ADay(world);
        Assert.Equal((0, 0), (a.FeverDay, a.SickDays));
        Assert.Contains(log.Entries, e => e.Message.StartsWith($"{a.FullName}'s fever has broken", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ The crisis comes on the fifth day (Joe's call 2): with a death certain once it may come, a weak untended patient lives
    /// through days 1–4 and dies on day 5 — of fever; a well adult lives through it all.
    /// </summary>
    [Fact]
    public void OnlyTheWeakDieAndOnlyFromTheCrisis()
    {
        SimWorld world = WorldAt(7, OnlyPassing(Config with { FeverKillOneIn = 1, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 }));
        KnownAYear(world);
        Villager[] v = Living(world);
        Villager weak = v[0], well = v[2];
        RunDown(weak);
        world.GiveAFever(weak);
        world.GiveAFever(well);
        for (int d = 2; d < world.Config.FeverCrisisDay; d++)
        {
            ADay(world);
            Assert.True(weak.Alive, $"died on day {weak.FeverDay}, before the crisis");
        }

        ADay(world);
        Assert.False(weak.Alive);
        Assert.Equal(CauseOfDeath.Fever, weak.CauseOfDeath);
        for (int d = 0; d < 8; d++)
        {
            ADay(world);
        }

        Assert.True(well.Alive);
    }

    /// <summary>The old and the under-fives are weak too; a well child of five or more is not.</summary>
    [Theory]
    [InlineData("old", true)]
    [InlineData("young", true)]
    [InlineData("five", false)]
    public void TheOldAndTheVeryYoungAreWeak(string who, bool dies)
    {
        SimWorld world = WorldAt(7, OnlyPassing(Config with { FeverKillOneIn = 1, FeverCrisisDay = 2 }));
        KnownAYear(world);
        Villager a = Living(world)[0];
        switch (who)
        {
            case "old": a.LifeStage = LifeStage.Elder; break;
            case "young": a.AgeYears = 4; break;
            case "five": a.AgeYears = 5; a.LifeStage = LifeStage.Child; break;
            default: throw new ArgumentOutOfRangeException(nameof(who), who, "no such person");
        }

        Assert.Equal(dies, world.IsWeakAgainstFever(a));
        world.GiveAFever(a);
        ADay(world);
        Assert.Equal(!dies, a.Alive);
    }

    /// <summary>
    /// ⛔ No death before the answer (Joe's call 3): fever kills nobody until the village has known herbalism — its first
    /// illness — a full year. Never ill, or ill this winter, nobody dies; a year on, they may.
    /// </summary>
    [Theory]
    [InlineData("never", false)]
    [InlineData("this winter", false)]
    [InlineData("a day short of a year", false)]
    [InlineData("a year", true)]
    public void NobodyDiesBeforeHerbalismHasBeenKnownAYear(string known, bool dies)
    {
        SimWorld world = WorldAt(7, OnlyPassing(Config with { FeverKillOneIn = 1, FeverCrisisDay = 2 }));
        ulong year = (ulong)world.Config.TicksPerYear;
        world.FirstIllnessTick = known switch
        {
            "never" => null,
            "this winter" => world.Tick,
            "a day short of a year" => world.Tick + Day(world.Config) * 2 - year,
            "a year" => world.Tick - year,
            _ => throw new ArgumentOutOfRangeException(nameof(known), known, "no such case"),
        };
        Villager a = Living(world)[0];
        RunDown(a);
        ulong? before = world.FirstIllnessTick;
        a.FeverDay = 1;
        a.FeverYear = world.Clock.Year;
        a.SickDays = world.Config.FeverDays;
        ADay(world);
        Assert.Equal(!dies, a.Alive);
        Assert.Equal(before, world.FirstIllnessTick);
    }

    /// <summary>The village remembers its first illness — piece 1's or a fever — once, and never moves it.</summary>
    [Fact]
    public void TheFirstIllnessIsRememberedOnce()
    {
        SimWorld world = WorldAt(3, Config with { HealthFallIllOneInDays = int.MaxValue });
        Assert.Null(world.FirstIllnessTick);
        Villager[] v = Living(world);
        world.GiveAFever(v[0]);
        Assert.Equal(world.Tick, world.FirstIllnessTick);
        ulong first = world.Tick;
        ADay(world);
        world.GiveAFever(v[1]);
        Assert.Equal(first, world.FirstIllnessTick);

        SimWorld other = WorldAt(1, Config with { HealthFallIllOneInDays = 1 });
        RunDown(Living(other)[0]);
        ADay(other);
        Assert.Equal(other.Tick, other.FirstIllnessTick);
    }

    // ---------------------------------------------------------------
    //  The words
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The epitaph says who they were and that nobody came (§6.1): <i>"… died of fever at 20, in bed. They had eaten nothing
    /// but forage for three years. Nobody tended them."</i>; the old, <i>"old and frail"</i>.
    /// </summary>
    [Theory]
    [InlineData("run down", "nothing but forage for three years")]
    [InlineData("old", "old and frail")]
    public void AFeverDeathSaysWhy(string who, string why)
    {
        var log = new InMemoryLogSink();
        SimWorld world = WorldAt(7, OnlyPassing(Config with { FeverKillOneIn = 1, FeverCrisisDay = 2 }), log);
        KnownAYear(world);
        Villager a = Living(world)[0];
        if (who == "old")
        {
            a.LifeStage = LifeStage.Elder;
        }
        else
        {
            RunDown(a);
        }

        world.GiveAFever(a);
        ADay(world);
        LogEntry epitaph = Assert.Single(log.Entries, e => e.Message.StartsWith($"{a.FullName} died of fever at", StringComparison.Ordinal));
        Assert.Contains(why, epitaph.Message, StringComparison.Ordinal);
        Assert.Contains("Nobody tended them.", epitaph.Message, StringComparison.Ordinal);
    }

    /// <summary>Once a winter the village is told fever has come — on its first case, not its second.</summary>
    [Fact]
    public void TheVillageIsToldOnceAWinterThatFeverHasCome()
    {
        var log = new InMemoryLogSink();
        SimWorld world = WorldAt(3, Config with { HealthFallIllOneInDays = int.MaxValue, FeverStartRunDownOneIn = 1, FeverStartWellOneIn = 1 }, log);
        ADay(world);
        ADay(world);
        Assert.Single(log.Entries, e => e.Message.StartsWith($"Fever has come to {world.Name}", StringComparison.Ordinal));
        Assert.All(Living(world), v => Assert.Equal(1, v.FeverYear));
    }

    /// <summary>The card: the pill says <i>Fever</i>, and the sentence names the fever's day and that nobody has come.</summary>
    [Fact]
    public void TheCardSaysFeverAndItsDay()
    {
        SimWorld world = WorldAt(3);
        Villager a = Living(world)[0];
        world.GiveAFever(a);
        ADay(world);
        ADay(world);
        ADay(world);
        Assert.Equal(HealthState.Fever, world.HealthOf(a));
        Assert.Equal($"{a.Name} has a fever, four days in. Nobody has tended them yet.", world.HealthNoteFor(a));
    }

    // ---------------------------------------------------------------
    //  Off, the hash and the save
    // ---------------------------------------------------------------

    /// <summary>Fever off (`fever_days` 0) or health off: a winter of the run down draws no fever.</summary>
    [Theory]
    [InlineData("fever off")]
    [InlineData("health off")]
    public void FeverOffDrawsNothing(string off)
    {
        SimConfig c = Config with { FeverStartRunDownOneIn = 1, FeverStartWellOneIn = 1 };
        SimWorld world = WorldAt(3, off == "fever off" ? c with { FeverDays = 0 } : c with { HealthPlainPercent = 0 });
        for (int d = 0; d < world.Config.DaysPerSeason; d++)
        {
            ADay(world);
        }

        Assert.All(Living(world), v => Assert.Equal((0, 0), (v.FeverDay, v.FeverYear)));
        Assert.Null(world.FirstIllnessTick);
    }

    /// <summary>Joe's numbers ship (D954).</summary>
    [Fact]
    public void JoesNumbersShip()
    {
        SimConfig c = ShippedConfig.Load();
        Assert.Equal((90, 480, 2400, 12, 60), (c.FeverStartRunDownOneIn, c.FeverStartWeakOneIn, c.FeverStartWellOneIn, c.FeverPassWeakOneIn, c.FeverPassWellOneIn));
        Assert.Equal((10, 5, 30, 5, 1), (c.FeverDays, c.FeverCrisisDay, c.FeverKillOneIn, c.FeverYoungAge, c.FeverGraceYears));
        Assert.Equal(50, c.FeverWarningVillageSize); // Joe's call 17(a), D962
    }

    /// <summary>A crisis after the fever has ended, or a kill chance of nought, is refused at load.</summary>
    [Theory]
    [InlineData(10, 11, 30)]
    [InlineData(10, 0, 30)]
    [InlineData(10, 5, 0)]
    public void ABadFeverIsRefused(int days, int crisis, int kill) =>
        Assert.Throws<SimConfigException>(() => (Config with { FeverDays = days, FeverCrisisDay = crisis, FeverKillOneIn = kill }).Validate());

    /// <summary>A warning village size below nought is refused at load (D962).</summary>
    [Fact]
    public void ANegativeWarningSizeIsRefused() =>
        Assert.Throws<SimConfigException>(() => (Config with { FeverWarningVillageSize = -1 }).Validate());

    [Theory]
    [InlineData("day")]
    [InlineData("year")]
    [InlineData("first")]
    public void EveryFeverFieldIsHashed(string field)
    {
        SimWorld world = WorldAt(0);
        Villager a = Living(world)[0];
        ulong before = StateHash.Compute(world);
        switch (field)
        {
            case "day": a.FeverDay = 1; break;
            case "year": a.FeverYear = 1; break;
            case "first": world.FirstIllnessTick = 0; break;
            default: throw new ArgumentOutOfRangeException(nameof(field), field, "no such field");
        }

        Assert.NotEqual(before, StateHash.Compute(world));
    }

    /// <summary>Every fever field survives a save and a load; a save from before reads nobody fevered and no illness yet.</summary>
    [Fact]
    public void TheFeverFieldsAreSaved()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        Villager a = loop.World.Villagers.First(x => x.Alive);
        a.FeverDay = 4;
        a.FeverYear = 3;
        loop.World.FirstIllnessTick = 77;

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config).World;
        Villager b = back.Villagers.Single(x => x.Id == a.Id);
        Assert.Equal((4, 3), (b.FeverDay, b.FeverYear));
        Assert.Equal(77UL, back.FirstIllnessTick);

        loop.World.FirstIllnessTick = null;
        JsonObject none = SaveGame.Capture(loop, "test", "now", "test");
        Assert.Null(SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(none))!.AsObject(), loop.World.Config).World.FirstIllnessTick);
    }
}

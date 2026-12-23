using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The midwinter fire (D1324, `specs/minstrels-and-bonfire.md §3.1, §4, §6`): the woodpile nobody came back for lights it, the village
/// chooses the ground, nobody's home is ever short for it, and the old tell the young.
/// </summary>
/// <remarks>
/// Posed on the fixture's village of two households: one family leaves in the autumn with wood in their house, the other stays — and
/// the loop is <b>stepped</b> to midwinter, never lit by hand (D157).
/// </remarks>
public sealed class MidwinterFireTests
{
    private readonly ITestOutputHelper _output;

    public MidwinterFireTests(ITestOutputHelper output) => _output = output;

    /// <summary>The fixture village with the fire on, and one home enough to light it for.</summary>
    private static SimConfig Config => VillageFixtures.Village with
    {
        MidwinterFire = true,
        MidwinterFireLeastHomes = 1,
        ApprenticeLearningBonusPercent = 100, // the shipped one; the fixture teaches nobody
        MidwinterFireNights = 20, // the shipped one (D1333); the built-in default is ten, for its fifteen-day season (D1335)
    };

    private static string Said(InMemoryLogSink sink) => string.Join(" | ", sink.Entries.Select(e => e.Message));

    /// <summary>The village warm and fed, in its first autumn's middle.</summary>
    private static (SimLoop Loop, InMemoryLogSink Log) Autumn(SimConfig config, Action<SimWorld>? before = null)
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(config, log);
        ToolsTests.KeepTheVillageWarmAndFed(loop.World);
        foreach (Household household in loop.World.Households)
        {
            household.HomePosition ??= loop.World.Villagers.First(v => v.HouseholdId == household.Id).Position;
        }

        before?.Invoke(loop.World);
        loop.Step((config.TicksPerSeason * 2) + (config.TicksPerSeason / 2));
        return (loop, log);
    }

    /// <summary>
    /// ⭐ Lore (§3.4): a riddle from the founding that says nothing of how near it is, and never in the fog; once it has burned, whose wood
    /// and who lit it, for good; a winter without one says why. The chronicle has the first.
    /// </summary>
    [Fact]
    public void LoreKeepsItsRiddleAndThenSaysWhatDidIt()
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        TechNodeRow node = world.Config.TechNodeRows.Single(n => n.Condition == TechCondition.WoodpileNobodyCameBackFor);
        Household house = TheyLeave(world);
        Assert.Equal((TechState.InSight, 0, 0), TechTree.StateOf(world, node));
        Assert.Equal("The wood is cut already. Nobody is coming back for it.", TechTree.SaysOf(world, node));
        Assert.Equal(string.Empty, TechTree.HoldingOf(world, node));
        Assert.DoesNotContain(world.TheValleysHistory(), l => l.Text.Contains("midwinter", StringComparison.Ordinal));

        ToWintersDay(loop, world.FirstFireDay);
        Assert.Equal(TechState.Known, TechTree.StateOf(world, node).State);
        Assert.Contains($"{FamilyWords.TheFamily(house.Surname)[1..]} left the valley in Year 1", TechTree.SaysOf(world, node), StringComparison.Ordinal);
        Assert.StartsWith("First lit in Year 1; one winter so far.", TechTree.HoldingOf(world, node), StringComparison.Ordinal);
        Assert.Contains(world.TheValleysHistory(), l => l.Year == 1 && l.Text == $"The first midwinter fire, of the wood {FamilyWords.TheFamily(house.Surname)} left behind.");

        world.MidwinterFire!.NoneInYear = 1;
        world.MidwinterFire.NoneBecause = NoFireBecause.TheHomesNeededTheWood;
        Assert.StartsWith("No fire last winter: the homes needed the wood.", TechTree.HoldingOf(world, node), StringComparison.Ordinal);
        world.MidwinterFire.NoneInYear = 2; // not this winter: nothing to say
        Assert.StartsWith("First lit", TechTree.HoldingOf(world, node), StringComparison.Ordinal);
    }

    /// <summary>The second household gone, all of them, with this much wood left behind.</summary>
    private static Household TheyLeave(SimWorld world, int wood = 60)
    {
        Household house = world.Households[1];
        world.LetThemGo(world.Villagers.Where(v => v.HouseholdId == house.Id && v.Alive).ToList(), Array.Empty<Villager>());
        house.Stockpile.TakeAll(Goods.Firewood);
        if (wood > 0)
        {
            house.Stockpile.Receive(Goods.Firewood, wood);
        }

        return house;
    }

    /// <summary>Nobody at work, and nothing to fetch: a winter in which people are at home to be asked out.</summary>
    private static void AtLeisure(SimWorld world)
    {
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, 0);
        }

        ToolsTests.KeepTheVillageWarmAndFed(world);
    }

    /// <summary>Step through the first tick of this winter's day — the next one, from where the loop stands.</summary>
    private static void ToWintersDay(SimLoop loop, int day)
    {
        SimWorld world = loop.World;
        for (int bound = world.Config.TicksPerYear; bound > 0; bound--)
        {
            loop.StepOnce();
            if (world.Clock.Season == Season.Winter && world.Clock.DayOfSeason == day && world.Tick % (ulong)world.Config.TicksPerDay == 0UL)
            {
                loop.StepOnce();
                return;
            }
        }

        throw new InvalidOperationException($"No winter's day {day}.");
    }

    // -----------------------------------------------------------------
    //  The trigger (§3.1)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The wood left behind lights it on the first of the middle twenty nights (five until D1328, ten until D1333 — Joe: <i>"make it last 2x as long"</i>, then <i>"2x longer"</i> again), and not a day before; the game stops once and says whose
    /// it was, when they went and who lit it; their stack is what burns, and the stores are not asked while it lasts.
    /// </summary>
    [Fact]
    public void TheWoodpileNobodyCameBackForLightsIt()
    {
        (SimLoop loop, InMemoryLogSink log) = Autumn(Config);
        SimWorld world = loop.World;
        Household house = TheyLeave(world);
        ToWintersDay(loop, world.FirstFireDay - 1);
        Assert.Equal(6, world.FirstFireDay);
        Assert.Equal(world.Config.MidwinterFireNights, ShippedConfig.Load().MidwinterFireNights); // the shipped file's twenty
        Assert.Null(world.MidwinterFire);
        int moments = world.Moments.Count;

        ToWintersDay(loop, world.FirstFireDay);
        MidwinterFire fire = Assert.IsType<MidwinterFire>(world.MidwinterFire);
        Assert.True(world.TheMidwinterFireBurns);
        Assert.Equal(house.Surname, fire.Family);
        Assert.Equal((40, 40), (fire.Wood, fire.FromDarkHouses));
        Assert.Equal(20, house.Stockpile.Firewood);

        Moment moment = world.Moments.Skip(moments).Single(m => m.Title == "A fire at midwinter");
        _output.WriteLine(moment.Body);
        Villager oldest = world.Villagers.Where(v => v.Alive).OrderBy(v => v.BirthTick).First();
        Assert.True(moment.WaitsToBeDismissed);
        Assert.Contains("It will burn for 20 nights", moment.Body, StringComparison.Ordinal);
        Assert.Contains($"{FamilyWords.TheFamily(house.Surname)[1..]} left the valley in Year 1", moment.Body, StringComparison.Ordinal);
        Assert.Contains($"{oldest.FullName}, the oldest here at {oldest.AgeYears}", moment.Body, StringComparison.Ordinal);
        Assert.Contains("A fire at midwinter", string.Join("|", world.Moments.Select(m => m.Title)), StringComparison.Ordinal);

        // It burns its twenty nights and no more, and the ring it left shows until the spring.
        int burned = 0;
        while (world.Clock.Season == Season.Winter)
        {
            burned += world.TheMidwinterFireBurns ? 1 : 0;
            Assert.True(world.TheFiresRingShows);
            loop.StepOnce();
        }

        Assert.Equal((20 * world.Config.TicksPerDay) - 1, burned); // the first tick of it is behind the loop already
        Assert.False(world.TheFiresRingShows);
        Assert.NotEmpty(Said(log));
    }

    /// <summary>
    /// ⛔ Not one short of it: no house dark, a dark house with an empty hearth's shelf, one whose family went after the winter began, one
    /// with a body in it still waiting, and the switch off — each gives no fire.
    /// </summary>
    [Theory]
    [InlineData("nobody left")]
    [InlineData("no wood")]
    [InlineData("this winter")]
    [InlineData("unburied")]
    [InlineData("switched off")]
    public void NothingShortOfItLightsIt(string pose)
    {
        (SimLoop loop, _) = Autumn(pose == "switched off" ? Config with { MidwinterFire = false } : Config);
        SimWorld world = loop.World;
        switch (pose)
        {
            case "no wood":
                TheyLeave(world, wood: 0);
                break;
            case "this winter":
                ToWintersDay(loop, 3);
                TheyLeave(world);
                break;
            case "unburied":
                Household house = world.Households[1];
                foreach (Villager v in world.Villagers.Where(v => v.HouseholdId == house.Id && v.Alive).ToList())
                {
                    MortalitySystem.Kill(world, v, CauseOfDeath.OldAge);
                }

                Assert.NotEmpty(world.Unburied);
                house.Stockpile.Receive(Goods.Firewood, 60);
                break;
            case "switched off":
                TheyLeave(world);
                break;
        }

        ToWintersDay(loop, world.FirstFireDay);
        Assert.Null(world.MidwinterFire);
        Assert.DoesNotContain(world.Moments, m => m.Title == "A fire at midwinter");
    }

    /// <summary>⭐ And the last case passes the day they are laid to rest: the same house, buried, lights it.</summary>
    [Fact]
    public void BuriedTheirWoodIsGiven()
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        Household house = world.Households[1];
        foreach (Villager v in world.Villagers.Where(v => v.HouseholdId == house.Id && v.Alive).ToList())
        {
            MortalitySystem.Kill(world, v, CauseOfDeath.OldAge);
            v.BuriedAtTick = world.Tick;
        }

        world.RebuildTheUnburied();
        house.Stockpile.Receive(Goods.Firewood, 60);
        ToWintersDay(loop, world.FirstFireDay);
        Assert.NotNull(world.MidwinterFire);
        Assert.StartsWith($"The last of {FamilyWords.TheFamily(house.Surname)}, ", world.WhatBecameOfThem(world.MidwinterFire!), StringComparison.Ordinal);
    }

    // -----------------------------------------------------------------
    //  The wood (§4)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⛔⛔ It can never cost a warm home. The winter after, no house is dark: the stores give the forty only while every home has its
    /// winter — one unit short and there is none, said to Lore and to nobody else.
    /// </summary>
    [Theory]
    [InlineData(40, 40)]
    [InlineData(39, 39)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public void TheStoresGiveOnlyWhatIsOver(int over, int burns)
    {
        // Nobody splits wood, so every stick over is in the warehouse and none lies in a heap beside a hut.
        (SimLoop loop, _) = Autumn(Config, w => w.SetJobLimit(JobKind.Woodcutter, 0));
        SimWorld world = loop.World;
        Household house = TheyLeave(world);
        ToWintersDay(loop, world.FirstFireDay);
        Assert.NotNull(world.MidwinterFire);

        // A year on, the day before: the stack gone, and the stores set to hold exactly the homes' winter and this much over.
        ToWintersDay(loop, world.FirstFireDay - 1);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        house.Stockpile.TakeAll(Goods.Firewood);
        loop.Step(world.Config.TicksPerDay - 1);
        house.Stockpile.TakeAll(Goods.Firewood);
        int spare = LabourQuota.FirewoodToSpare(world);
        Assert.True(spare > 41, $"The premise: {spare} over.");
        int take = spare - over;
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            int some = Math.Min(take, store.Store.Firewood);
            take -= some > 0 && store.Store.TryTake(Goods.Firewood, some) ? some : 0;
        }

        Assert.Equal(0, take);
        Assert.Equal(Math.Max(0, over), LabourQuota.FirewoodToSpare(world));
        Assert.Equal(Math.Max(0, -over), LabourQuota.FirewoodShortfall(world));
        int moments = world.Moments.Count;

        loop.StepOnce();
        Assert.Equal(world.FirstFireDay, world.Clock.DayOfSeason);
        _output.WriteLine($"over {over}: burned {world.MidwinterFire!.Wood} in Year {world.MidwinterFire.Year}, none in {world.MidwinterFire.NoneInYear}");

        // What the homes took from the stores on the same tick is their own; the fire's wood never opened a shortfall.
        if (burns > 0)
        {
            Assert.True(world.TheMidwinterFireBurns);
            Assert.InRange(world.MidwinterFire.Wood, 1, burns);
            Assert.Equal(0, world.MidwinterFire.FromDarkHouses);
            Assert.Equal(0, LabourQuota.FirewoodShortfall(world));
        }
        else
        {
            Assert.False(world.TheMidwinterFireBurns);
            Assert.Equal((world.Clock.Year, NoFireBecause.TheHomesNeededTheWood), (world.MidwinterFire.NoneInYear, world.MidwinterFire.NoneBecause));
        }

        Assert.Equal(moments, world.Moments.Count);
    }

    /// <summary>⛔ Firewood is moved and burned, never made: what the village holds falls by what the fire was built of, and no more.</summary>
    [Fact]
    public void TheWoodIsTheirsAndNothingIsMadeOfNothing()
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        TheyLeave(world, wood: 9);
        ToWintersDay(loop, world.FirstFireDay);
        MidwinterFire fire = world.MidwinterFire!;
        Assert.Equal(9, fire.FromDarkHouses);
        Assert.Equal(40, fire.Wood);
        Assert.Equal(0, world.Households[1].Stockpile.Firewood);
        Assert.Equal(0, LabourQuota.FirewoodShortfall(world));

        // The same village with the custom off, to the same tick: what it holds more of is the fire's wood, to the stick.
        (SimLoop twin, _) = Autumn(Config with { MidwinterFire = false });
        TheyLeave(twin.World, wood: 9);
        ToWintersDay(twin, world.FirstFireDay);
        Assert.Equal(world.Tick, twin.World.Tick);
        Assert.Equal(fire.Wood, AllTheFirewood(twin.World) - AllTheFirewood(world));
    }

    private static int AllTheFirewood(SimWorld world) =>
        world.Households.Sum(h => h.Stockpile.Firewood) + world.StoreBuildings.Sum(s => s.Store.Firewood);

    // -----------------------------------------------------------------
    //  The ground (§4)
    // -----------------------------------------------------------------

    /// <summary>⭐ Nine tiles of open grass, walked to by a home; a building set down there, and next winter's is somewhere else.</summary>
    [Fact]
    public void ItStandsOnOpenGroundAndMovesWhenThatIsBuiltOn()
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        ToWintersDay(loop, world.FirstFireDay);
        GridPos at = world.MidwinterFire!.At;
        for (int i = 0; i < 9; i++)
        {
            var tile = new GridPos(at.X - 1 + (i % 3), at.Y - 1 + (i / 3));
            Assert.Equal(Terrain.Grass, world.Map.TerrainAt(tile));
            Assert.False(world.SomethingStandsAt(tile));
            Assert.DoesNotContain(world.Households, h => h.FencedTiles.Contains(tile));
        }

        Assert.NotNull(world.TheFireWithinReachOf(world.Households[0]));
        Assert.Equal(at, world.WhereTheFireStands());

        // Somebody's yard is not open ground, grass though it is.
        world.Households[0].FencedTiles.Add(at);
        Assert.NotEqual(at, world.WhereTheFireStands());
        world.Households[0].FencedTiles.Remove(at);

        // Marked for a well while it burns: out the next day, and nobody else is sent.
        Assert.True(world.Mark(BuildingKind.Well, at).Allowed, world.Mark(BuildingKind.Well, at).Reason);
        loop.Step(world.Config.TicksPerDay);
        Assert.True(world.MidwinterFire.PutOut);
        Assert.False(world.TheMidwinterFireBurns);
        Assert.NotEqual(at, world.WhereTheFireStands());

        ToWintersDay(loop, world.FirstFireDay);
        Assert.True(world.TheMidwinterFireBurns);
        Assert.NotEqual(at, world.MidwinterFire.At);
        Assert.Equal(2, world.MidwinterFire.Winters);
    }

    /// <summary>⛔ Fewer homes near than <c>midwinter_fire_least_homes</c>, and there is none.</summary>
    [Fact]
    public void ItNeedsHomesNearIt()
    {
        (SimLoop loop, _) = Autumn(Config with { MidwinterFireLeastHomes = 2 });
        TheyLeave(loop.World);
        ToWintersDay(loop, loop.World.FirstFireDay);
        Assert.Null(loop.World.MidwinterFire);
        Assert.Null(loop.World.WhereTheFireStands());

        // Nor where nobody has a home at all: no ground to look over, and nothing falls over looking.
        loop.World.Households[0].HomePosition = null;
        Assert.Null(loop.World.WhereTheFireStands());
    }

    /// <summary>⛔ A house that went dark after the winter began waits for the next, and the day it began is soon enough.</summary>
    [Fact]
    public void TheHouseHasStoodDarkSinceBeforeTheWinter()
    {
        (SimLoop loop, _) = Autumn(Config);
        Household house = TheyLeave(loop.World);
        ToWintersDay(loop, 5);
        Assert.Same(house, loop.World.TheWoodpileNobodyCameBackFor());
        house.DarkSince++;
        Assert.Null(loop.World.TheWoodpileNobodyCameBackFor());
    }

    // -----------------------------------------------------------------
    //  Who comes (§4)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐ A child comes to the fire behind a parent (`family.md §5.2`, Joe's pick 7A, D1373) — once, and only behind them; a child with
    /// no parent here never comes. (This test's sibling below poses that one alone.)
    /// </summary>
    [Fact]
    public void AChildComesToTheFireBehindAParent()
    {
        Villager? child = null;
        (SimLoop loop, _) = Autumn(Config with { MidwinterFireNights = 15 },
            w => child = ChildhoodTests.AChildOf(w, w.Villagers.First(v => v.HouseholdId == w.Households[0].Id)));
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        AtLeisure(world);
        ToWintersDay(loop, world.FirstFireDay);

        int setOut = ChildhoodTests.SetsOutOnlyBehindAParent(loop, child!, VillagerState.WalkingToTheMidwinterFire,
            VillagerState.AtTheMidwinterFire, () => world.Clock.Season == Season.Winter);
        Assert.Equal(1, setOut);
        Assert.True(child!.LastMidwinterFireDay > 0, "The child set out and never stood at the fire.");
    }

    /// <summary>
    /// ⭐⭐ Every adult near comes once, stands beside it as at their own hearth, and goes home; a child never; and the standing warms them.
    /// </summary>
    [Fact]
    public void TheNeighboursComeOnceAndAreWarmedByIt()
    {
        Villager? child = null;
        (SimLoop loop, _) = Autumn(Config with { MidwinterFireNights = 15 }, w => child = LibraryBorrowingTests.AChildIn(w, w.Households[0]));
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        AtLeisure(world);
        ToWintersDay(loop, world.FirstFireDay);

        var came = new Dictionary<int, int>();
        int stood = 0;
        while (world.Clock.Season == Season.Winter)
        {
            Dictionary<int, (int Cold, VillagerState State, GridPos Tile)> was = world.Villagers.ToDictionary(v => v.Id, v => (v.Cold, v.State, v.Tile));
            bool burned = world.TheMidwinterFireBurns;
            loop.StepOnce();
            foreach (Villager v in world.Villagers.Where(v => v.Alive))
            {
                Assert.False(!v.CanWork && v.State is VillagerState.WalkingToTheMidwinterFire or VillagerState.AtTheMidwinterFire && v.Id == child!.Id, "A child went.");
                if (was.ContainsKey(v.Id) && was[v.Id].State == VillagerState.AtTheMidwinterFire && v.State == VillagerState.AtTheMidwinterFire && burned && world.TheMidwinterFireBurns)
                {
                    stood++;
                    Assert.Equal(Shelter.Fire, world.ShelterAt(v.Tile));
                    Assert.True(v.Cold == 0 || v.Cold < was[v.Id].Cold, $"{v.Name} grew colder beside the fire ({was[v.Id].Cold} to {v.Cold}).");
                }

                if (v.LastMidwinterFireDay != 0 && came.GetValueOrDefault(v.Id) != v.LastMidwinterFireDay)
                {
                    Assert.False(came.ContainsKey(v.Id), $"{v.Name} came twice.");
                    came[v.Id] = v.LastMidwinterFireDay;
                }
            }
        }

        _output.WriteLine($"{came.Count} came, {stood} ticks stood");
        Assert.Equal(2, came.Count); // both of the household that stayed
        Assert.True(stood > 0);
        Assert.Equal(0, child!.LastMidwinterFireDay);
        Assert.Equal(Shelter.Outdoors, world.ShelterAt(world.MidwinterFire!.At));
    }

    /// <summary>⛔ Nobody sets out who would be dangerously cold when they got there; the same people, warm, go.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NobodySetsOutTooCold(bool warm)
    {
        (SimLoop loop, _) = Autumn(Config with { MidwinterFireNights = 15 });
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        AtLeisure(world);
        ToWintersDay(loop, world.FirstFireDay - 1);
        int dangerous = world.Config.ExposureThreshold * world.Config.SeekShelterPercent / 100;
        Assert.True(dangerous > 0);
        bool went = false;
        for (int t = 0; t < 8 * world.Config.TicksPerDay; t++)
        {
            foreach (Villager v in world.Villagers.Where(v => v.Alive))
            {
                v.Cold = warm ? 0 : dangerous - 1;
            }

            loop.StepOnce();
            went |= world.Villagers.Any(v => v.State is VillagerState.WalkingToTheMidwinterFire or VillagerState.AtTheMidwinterFire);
        }

        Assert.True(world.TheMidwinterFireBurns);
        Assert.Equal(warm, went);
    }

    // -----------------------------------------------------------------
    //  The old tell the young (§6)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Somebody of twelve to twenty-four hears a master of the trade they work; for a year they learn it as if beside that master, and
    /// a real one beside them adds nothing on top; past the year it is gone; twenty-five hears nothing.
    /// </summary>
    [Theory]
    [InlineData(20, true)]
    [InlineData(24, true)]
    [InlineData(25, false)]
    public void TheOldTellTheYoung(int age, bool hears)
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        ToWintersDay(loop, world.FirstFireDay);
        Villager[] living = world.Villagers.Where(v => v.Alive && v.CanWork).OrderBy(v => v.Id).ToArray();
        (Villager young, Villager old) = (living[0], living[1]);
        SkillRow trade = world.Config.Skills.First(s => s.GrownBy == JobKind.Forager);
        Workplace hut = world.Workplaces.First(w => !w.IsSite && w.Kind == JobKind.Forager);
        foreach (Villager v in new[] { young, old })
        {
            v.Skills.Clear();
            v.HeardSkill = 0;
            v.HeardFrom = 0;
        }

        old.ProgressIn(trade.Id).Mastered = true;
        old.ProgressIn(world.Config.Skills.First(s => s.GrownBy == JobKind.Farmer).Id).Mastered = true;
        young.AgeYears = age;
        young.WorkplaceId = hut.Id;
        old.WorkplaceId = 0;
        world.StandAtTheFire(young);
        Assert.Equal(hears ? (trade.Id, old.Id) : (0, 0), (young.HeardSkill, young.HeardFrom));

        // A tick of learning, with and without: the bonus is the apprentice's own, once, whoever else is there.
        int Learn()
        {
            int before = young.ProgressIn(trade.Id).Work;
            young.State = VillagerState.Gathering;
            new SkillSystem().Execute(world);
            return young.ProgressIn(trade.Id).Work - before;
        }

        int plain = world.Config.SkillWorkPerActiveTick;
        int helped = plain + (plain * world.Config.ApprenticeLearningBonusPercent / 100);
        Assert.True(helped > plain);
        Assert.Equal(hears ? helped : plain, Learn());
        old.WorkplaceId = hut.Id;
        Assert.Equal(helped, Learn());
        old.WorkplaceId = 0;
        if (!hears)
        {
            Assert.Null(world.WhatTheyHeardAtTheFire(young));
            return;
        }

        string page = Assert.IsType<string>(world.WhatTheyHeardAtTheFire(young));
        _output.WriteLine(page);
        Assert.Contains($"Heard {old.Name}, a master of {trade.Name}", page, StringComparison.Ordinal);
        Assert.Contains(page, world.LifeOf(young)); // and their own page says it
        world.Tick += (ulong)(world.Config.TicksPerYear - world.Config.TicksPerDay);
        Assert.Equal(helped, Learn());
        world.Tick += (ulong)world.Config.TicksPerDay;
        Assert.Equal(plain, Learn());
        Assert.Null(world.WhatTheyHeardAtTheFire(young));
    }

    /// <summary>⭐ With nobody at their own trade to hear, they hear another — never one they have mastered.</summary>
    [Fact]
    public void AnotherTradeIsToldWhereTheirOwnHasNoMaster()
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        ToWintersDay(loop, world.FirstFireDay);
        Villager[] living = world.Villagers.Where(v => v.Alive && v.CanWork).OrderBy(v => v.Id).ToArray();
        SkillRow farming = world.Config.Skills.First(s => s.GrownBy == JobKind.Farmer);
        SkillRow foraging = world.Config.Skills.First(s => s.GrownBy == JobKind.Forager);
        living[0].Skills.Clear();
        living[1].Skills.Clear();
        living[0].AgeYears = 18;
        living[0].ProgressIn(foraging.Id).Mastered = true;
        living[1].ProgressIn(foraging.Id).Mastered = true;
        living[0].HeardSkill = 0;
        world.StandAtTheFire(living[0]);
        Assert.Equal(0, living[0].HeardSkill);
        living[1].ProgressIn(farming.Id).Mastered = true;
        world.StandAtTheFire(living[0]);
        Assert.Equal(farming.Id, living[0].HeardSkill);
    }

    // -----------------------------------------------------------------
    //  Saves, the fingerprint, an empty valley (§9, §10)
    // -----------------------------------------------------------------

    /// <summary>⭐ Saved with the fire burning and somebody on the way, and stepped on: the same village, tick for tick, as the one never saved.</summary>
    [Fact]
    public void ASaveMidFireComesBackWholeAndGoesOnTheSame()
    {
        (SimLoop loop, _) = Autumn(Config with { MidwinterFireNights = 15 });
        SimWorld world = loop.World;
        TheyLeave(world, wood: 200);
        AtLeisure(world);
        ToWintersDay(loop, world.FirstFireDay);
        for (int bound = 58; bound > 0 && !world.Villagers.Any(v => v.State == VillagerState.WalkingToTheMidwinterFire); bound--)
        {
            loop.StepOnce();
        }

        Assert.Contains(world.Villagers, v => v.State == VillagerState.WalkingToTheMidwinterFire);
        JsonObject parsed = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject();
        SimLoop back = SaveGame.Load(parsed, world.Config, null);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back.World));
        Assert.Equal(world.Households[1].DarkSince, back.World.Households[1].DarkSince);
        Assert.NotEqual(0UL, back.World.Households[1].DarkSince);
        loop.Step(world.Config.TicksPerSeason);
        back.Step(world.Config.TicksPerSeason);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back.World));
        Assert.Contains(back.World.Villagers, v => v.LastMidwinterFireDay != 0);
    }

    /// <summary>⛔ Every field the sim decides by is in the fingerprint: each changed alone moves it, and back it is the same.</summary>
    [Fact]
    public void EveryFieldIsInTheFingerprint()
    {
        (SimLoop loop, _) = Autumn(Config);
        SimWorld world = loop.World;
        TheyLeave(world);
        ToWintersDay(loop, world.FirstFireDay);
        MidwinterFire fire = world.MidwinterFire!;
        Villager v = world.Villagers.First(x => x.Alive);
        Household h = world.Households[1];
        ulong was = StateHash.Compute(world);
        void Moves(string what, Action change, Action back)
        {
            change();
            Assert.True(was != StateHash.Compute(world), $"{what} is not in the fingerprint.");
            back();
            Assert.Equal(was, StateHash.Compute(world));
        }

        (int year, GridPos at, int wood, int dark, int winters, int none) = (fire.Year, fire.At, fire.Wood, fire.FromDarkHouses, fire.Winters, fire.NoneInYear);
        Moves("the year", () => fire.Year++, () => fire.Year = year);
        Moves("the spot", () => fire.At = new GridPos(at.X + 1, at.Y), () => fire.At = at);
        Moves("the wood", () => fire.Wood++, () => fire.Wood = wood);
        Moves("the dark houses' wood", () => fire.FromDarkHouses--, () => fire.FromDarkHouses = dark);
        Moves("put out", () => fire.PutOut = true, () => fire.PutOut = false);
        Moves("the winters", () => fire.Winters++, () => fire.Winters = winters);
        Moves("the winter without", () => fire.NoneInYear = 9, () => fire.NoneInYear = none);
        Moves("why", () => fire.NoneBecause = NoFireBecause.NoOpenGround, () => fire.NoneBecause = NoFireBecause.None);
        ulong since = h.DarkSince;
        Moves("dark since", () => h.DarkSince++, () => h.DarkSince = since);
        (int day, int skill, int from) = (v.LastMidwinterFireDay, v.HeardSkill, v.HeardFrom);
        Moves("the day they stood there", () => v.LastMidwinterFireDay = day + 1, () => v.LastMidwinterFireDay = day);
        Moves("what they heard", () => v.HeardSkill = skill + 1, () => v.HeardSkill = skill);
        Moves("whose story", () => v.HeardFrom = from + 1, () => v.HeardFrom = from);
        world.MidwinterFire = null;
        Assert.NotEqual(was, StateHash.Compute(world));
    }

    /// <summary>⛔ Off, as in the code's defaults, nothing is noted and the village is the village it was — hash for hash through a winter.</summary>
    [Fact]
    public void SwitchedOffNothingIsNoted()
    {
        Assert.False(new SimConfig().MidwinterFire);
        Assert.True(ShippedConfig.Load().MidwinterFire);
        (SimLoop loop, _) = Autumn(Config with { MidwinterFire = false });
        TheyLeave(loop.World);
        ToWintersDay(loop, loop.World.FirstFireDay);
        Assert.All(loop.World.Households, h => Assert.Equal(0UL, h.DarkSince));
    }

    /// <summary>⭐ An empty valley found again starts without the custom, and the wood already in its dark houses is no reason for one.</summary>
    [Fact]
    public void AValleyFoundAgainStartsWithoutIt()
    {
        (SimLoop loop, _) = Autumn(Config with { RefoundYearsFloor = 1, RefoundYearsSpread = 0 });
        SimWorld world = loop.World;
        TheyLeave(world, wood: 60);
        ToWintersDay(loop, world.FirstFireDay);
        Assert.NotNull(world.MidwinterFire);
        world.LetThemGo(world.Villagers.Where(v => v.Alive).ToList(), Array.Empty<Villager>());
        while (world.Refoundings == 0)
        {
            loop.StepOnce();
        }

        Assert.Null(world.MidwinterFire);
        Assert.Contains(world.Households, h => h.DarkSince == ulong.MaxValue && h.Stockpile.Firewood > 0);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        ToWintersDay(loop, world.FirstFireDay);
        Assert.Null(world.MidwinterFire);
    }
}

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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
/// ⭐ The minstrel (D1324, `specs/minstrels-and-bonfire.md §3.2, §5–§7`): the name that fits the work draws them, a tavern brings them, the
/// song chosen quickens its trade, and no song says what the chronicle does not know or what would hurt.
/// </summary>
/// <remarks>Posed on the fixture's village: somebody renamed and given years at a trade; the loop then stepped to the visit (D157).</remarks>
public sealed partial class MinstrelTests
{
    private readonly ITestOutputHelper _output;

    public MinstrelTests(ITestOutputHelper output) => _output = output;

    internal static SimConfig Config => VillageFixtures.Village with { MinstrelComes = true };

    private static SkillRow Skill(SimWorld world, JobKind trade) => world.Config.Skills.First(s => s.GrownBy == trade);

    /// <summary>The first adult, called this and with these years at this trade.</summary>
    internal static Villager Named(SimWorld world, string surname, JobKind trade, int ticks)
    {
        Villager v = world.Villagers.First(x => x.Alive && x.CanWork);
        v.Surname = surname;
        v.ProgressIn(Skill(world, trade).Id).Ticks = ticks;
        return v;
    }

    internal static int FiveYears(SimWorld world) => 5 * world.Config.TicksPerYear;

    /// <summary>Stand a tavern, keep it and pour: the village fed, warm and at leisure.</summary>
    internal static Workplace AnOpenTavern(SimWorld world)
    {
        world.BarleyLearned = true;
        Workplace tavern = Assert.IsType<Workplace>(TavernTests.RaiseATavernNearTheFounding(world));
        KeepItOpen(world, tavern);
        return tavern;
    }

    private static void KeepItOpen(SimWorld world, Workplace tavern)
    {
        world.VillageSharesOutWork = false;
        if (tavern.WorkerIds.Count == 0)
        {
            Villager hand = world.Villagers.Last(v => v.Alive && v.CanTakeAJob);
            foreach (Workplace other in world.Workplaces)
            {
                other.WorkerIds.Remove(hand.Id);
            }

            tavern.WorkerIds.Add(hand.Id);
            hand.WorkplaceId = tavern.Id;
        }

        tavern.Store.Add(Goods.Ale, 5);
        Assert.Null(world.WhyTheTavernIsShut(tavern));
    }

    private static void Fed(SimWorld world)
    {
        foreach (Household household in world.Households)
        {
            household.Stockpile.Add(Goods.Produce, world.TargetFoodFor(household));
            household.Stockpile.Add(Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(world.Config));
        }
    }

    /// <summary>Step until this holds, the village kept fed and the tavern pouring, or fail.</summary>
    internal static void Until(SimLoop loop, Func<SimWorld, bool> holds, Workplace? tavern = null, int years = 2)
    {
        SimWorld world = loop.World;
        for (int bound = years * world.Config.TicksPerYear; bound > 0 && !holds(world); bound--)
        {
            if (world.Tick % 20UL == 0UL)
            {
                Fed(world);
                if (tavern is not null && world.FindWorkplace(tavern.Id) is not null)
                {
                    KeepItOpen(world, tavern);
                }
            }

            loop.StepOnce();
        }

        Assert.True(holds(world), $"It never came to pass by {world.Clock}.");
    }

    /// <summary>A Smith five years a smith, a tavern open, and the loop stepped until the minstrel is singing.</summary>
    private static (SimLoop Loop, Workplace Tavern, Villager Smith) Singing(SimConfig? config = null, Action<SimWorld>? before = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(config ?? Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace tavern = AnOpenTavern(world);
        Villager smith = Named(world, "Smith", JobKind.Smith, FiveYears(world));
        before?.Invoke(world);
        Until(loop, w => w.Minstrel?.Visit is { Arrived: true }, tavern);
        return (loop, tavern, smith);
    }

    // -----------------------------------------------------------------
    //  The name that fits (§3.2)
    // -----------------------------------------------------------------

    /// <summary>⛔ Five years and not a tick less; the right trade and no other; the living and not the dead; a name that is a trade and no other.</summary>
    [Fact]
    public void ANameFitsItsWorkAtFiveYears()
    {
        SimWorld world = SimWorld.Create(Config);
        Villager v = Named(world, "Smith", JobKind.Smith, FiveYears(world) - 1);
        Assert.Null(world.TheNameThatFits());
        v.ProgressIn(Skill(world, JobKind.Smith).Id).Ticks++;
        (Villager who, TradeNameRow name, SkillRow skill) = world.TheNameThatFits()!.Value;
        Assert.Equal((v.Id, "Smith", "smithing"), (who.Id, name.Name, skill.Name));

        v.Surname = "Baker";
        Assert.Null(world.TheNameThatFits());
        v.Surname = "Ashford";
        Assert.Null(world.TheNameThatFits());
        v.Surname = "Smith";
        v.Alive = false;
        Assert.Null(world.TheNameThatFits());
    }

    /// <summary>⭐ The old words count for the trade they meant — a Mason at the quarry, a Hayward with the herd — and a name they were born to.</summary>
    [Fact]
    public void TheOldWordsAndABirthNameCount()
    {
        SimWorld world = SimWorld.Create(Config);
        Villager v = Named(world, "Mason", JobKind.Quarrier, FiveYears(world));
        Assert.Equal("quarrying", world.TheNameThatFits()!.Value.Skill.Name);
        v.Surname = "Ashford";
        Assert.Null(world.TheNameThatFits());

        Villager[] parents = world.Villagers.Where(x => x.Id != v.Id).Take(2).ToArray();
        parents[0].Surname = parents[1].Surname = "Mason";
        v.ParentIds = (parents[0].Id, parents[1].Id);
        Assert.Equal("Mason", world.BornTo(v));
        Assert.Equal((v.Id, "Mason"), (world.TheNameThatFits()!.Value.Who.Id, world.TheNameThatFits()!.Value.Name.Name));
    }

    /// <summary>⭐ Every name in the list is one a family here can have, every job in it grows a skill, and each sentence reads.</summary>
    [Fact]
    public void EveryTradeNameIsAFamilysName()
    {
        SimConfig config = ShippedConfig.Load();
        Assert.All(config.TradeNames, n =>
        {
            Assert.Contains(n.Name, config.HouseholdNames);
            Assert.All(n.Jobs, j => Assert.Contains(config.Skills, s => s.GrownBy == j));
            Assert.Matches("^[a-z][a-z ]+[a-z]$", n.Work);
        });
        Assert.Equal(19, config.TradeNames.Count);
    }

    // -----------------------------------------------------------------
    //  The visit (§5)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Noticed at a season's turn, they come the spring after with the game stopped once, walk to the tavern's door, stay ten days, and go;
    /// and come again six to ten years on with no stop.
    /// </summary>
    [Fact]
    public void TheyComeTheSpringAfterStayTenDaysAndComeAgain()
    {
        (SimLoop loop, Workplace tavern, Villager smith) = Singing();
        SimWorld world = loop.World;
        Minstrel m = world.Minstrel!;
        Assert.Equal((smith.Id, "Smith", 1, 2, 1), (m.DrawnById, m.DrawnByName, m.DrawnYear, m.LastYear, m.Visits));
        Assert.InRange(m.NextYear, 2 + 6, 2 + 10);
        Assert.Equal(world.DoorOf(tavern)!.Value.Doorstep, m.Visit!.Stand);
        Assert.Equal(m.Visit.Stand, m.Visit.Route[^1]);
        Moment moment = world.Moments.Single(x => x.Title.StartsWith("A minstrel is on the ", StringComparison.Ordinal));
        _output.WriteLine(moment.Body);
        Assert.True(moment.WaitsToBeDismissed);
        Assert.Equal(new[] { MomentMark.Minstrel }, moment.Marks); // their own face (A543)
        Assert.Contains("Spring, Year 2.", moment.Body, StringComparison.Ordinal); // on the road in the spring; the walk may run into summer
        Assert.Contains($"of a Smith who really does work the forge: {smith.FullName}, five years as a smith.", moment.Body, StringComparison.Ordinal);

        ulong arrived = m.Visit.ArrivedAt;
        Until(loop, w => w.Minstrel!.Visit is { Leaving: true }, tavern);
        Assert.Equal((ulong)(10 * world.Config.TicksPerDay), world.Tick - 1 - arrived);
        Until(loop, w => w.Minstrel!.Visit is null, tavern);
        int moments = world.Moments.Count;
        int next = m.NextYear;
        Until(loop, w => w.Minstrel!.Visit is not null, tavern, years: 12);
        Assert.Equal((next, Season.Spring, 2), (world.Clock.Year, world.Clock.Season, m.Visits));
        Assert.DoesNotContain(world.Moments.Skip(moments), x => x.Title.Contains("minstrel", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ Lore (§3.4): the riddle until they come; drawn and no tavern, the one hint that somebody has heard; after, who drew them, for good.
    /// The chronicle has the visit, its songs and the one hummed.
    /// </summary>
    [Fact]
    public void LoreKeepsItsRiddleAndThenSaysWhoDrewThem()
    {
        SimLoop before = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        TechNodeRow node = Config.TechNodeRows.Single(n => n.Condition == TechCondition.NameThatFitsTheWork);
        Assert.Equal((TechState.InSight, 0, 0), TechTree.StateOf(before.World, node));
        Assert.Equal("A family name, and somebody who bears it doing the work it was first given for.", TechTree.SaysOf(before.World, node));
        Assert.Equal(string.Empty, TechTree.HoldingOf(before.World, node));
        Named(before.World, "Smith", JobKind.Smith, FiveYears(before.World));
        Until(before, w => w.Minstrel is not null);
        Assert.Equal(TechState.InSight, TechTree.StateOf(before.World, node).State);
        Assert.Equal("Somebody on the road has heard, and asks if there is an ale to be had.", TechTree.HoldingOf(before.World, node));

        (SimLoop loop, _, Villager smith) = Singing(before: SomethingToSingAbout);
        SimWorld world = loop.World;
        Assert.Equal(TechState.Known, TechTree.StateOf(world, node).State);
        Assert.Contains(smith.FullName, TechTree.SaysOf(world, node), StringComparison.Ordinal);
        Assert.StartsWith($"Perrin came in Year 2. {world.WhatTheSongsDo} 3 songs of ", TechTree.HoldingOf(world, node), StringComparison.Ordinal);
        Assert.True(world.ChooseTheSong(1));
        string line = world.TheValleysHistory().Single(l => l.Text.Contains("Perrin", StringComparison.Ordinal)).Text;
        _output.WriteLine(line);
        Assert.All(world.Songs, s => Assert.Contains($"“{s.Title}”", line, StringComparison.Ordinal));
        Assert.EndsWith($"humming “{world.Songs[1].Title}”.", line, StringComparison.Ordinal);
    }

    /// <summary>⭐ No tavern open, and nothing is lost: they come the first spring there is one.</summary>
    [Fact]
    public void TheyWaitForATavern()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Named(world, "Smith", JobKind.Smith, FiveYears(world));
        Until(loop, w => w.Clock.Year == 4, years: 4);
        Assert.Equal((0, 1), (world.Minstrel!.Visits, world.Minstrel.DrawnYear));
        Workplace tavern = AnOpenTavern(world);
        Until(loop, w => w.Minstrel!.Visit is not null, tavern);
        Assert.Equal(Season.Spring, world.Clock.Season);
    }

    /// <summary>⛔ The carter and the minstrel are never here together, whichever was first.</summary>
    [Fact]
    public void NeverWhileTheCarterIsHere()
    {
        SimConfig both = Config with { CarterComes = true, CarterFirstYear = 1, CarterBlueMoonFloor = 1, CarterBlueMoonSpread = 0, CarterYearsBetween = 1 };
        SimLoop loop = SimFactory.CreatePhase0(both, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace tavern = AnOpenTavern(world);
        Named(world, "Smith", JobKind.Smith, FiveYears(world));
        int carter = 0, minstrel = 0;
        for (int t = 0; t < 4 * world.Config.TicksPerYear; t++)
        {
            if (t % 20 == 0)
            {
                Fed(world);
                KeepItOpen(world, tavern);
            }

            loop.StepOnce();
            carter += world.Carter is null ? 0 : 1;
            minstrel += world.Minstrel?.Visit is null ? 0 : 1;
            Assert.False(world.Carter is not null && world.Minstrel?.Visit is not null, $"Both on the map, {world.Clock}.");
            if (world.CarterWaiting)
            {
                world.GreetTheCarter();
            }
        }

        _output.WriteLine($"carter {carter} ticks, minstrel {minstrel}");
        Assert.True(carter > 0 && minstrel > 0);
    }

    /// <summary>⛔ And the minstrel's half by itself: a spring with the carter standing here from first to last is let go by, and the next one is theirs.</summary>
    [Fact]
    public void TheyLetASpringGoByForTheCarter()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace tavern = AnOpenTavern(world);
        Named(world, "Smith", JobKind.Smith, FiveYears(world));
        GridPos here = world.Map.FoundingSite;
        world.Carter = new CarterVisit
        {
            Call = CarterCall.BlueMoon, CalledFor = -1, InSide = 0, Stand = here, OnAt = 0UL, Route = new List<GridPos> { here }, ReachedAt = new List<ulong> { 0UL },
        };
        Until(loop, w => w.Clock.Year == 3, tavern, years: 3);
        Assert.NotNull(world.Minstrel);
        Assert.NotNull(world.Carter);
        Assert.Equal(0, world.Minstrel.Visits);

        world.Carter = null;
        Until(loop, w => w.Minstrel!.Visit is not null, tavern);
        Assert.Equal((3, Season.Spring), (world.Clock.Year, world.Clock.Season));
    }

    /// <summary>⭐ The tavern pulled down under them, they go at once; the last of the village gone, so is the visit, and a new band starts with neither.</summary>
    [Fact]
    public void AVisitEndsWithTheTavernOrTheVillage()
    {
        (SimLoop loop, Workplace tavern, _) = Singing();
        SimWorld world = loop.World;
        world.Workplaces.Remove(world.FindWorkplace(tavern.Id)!);
        loop.StepOnce();
        Assert.True(world.Minstrel!.Visit!.Leaving);

        world.LetThemGo(world.Villagers.Where(v => v.Alive).ToList(), Array.Empty<Villager>());
        loop.StepOnce();
        Assert.Null(world.Minstrel.Visit);
        int songs = world.Songs.Count;
        for (int bound = 40 * world.Config.TicksPerYear; world.Refoundings == 0 && bound > 0; bound--)
        {
            loop.StepOnce();
        }

        Assert.Equal(1, world.Refoundings);
        Assert.Null(world.Minstrel);
        Assert.Equal(songs, world.Songs.Count);
    }

    // -----------------------------------------------------------------
    //  The song that sticks (§6)
    // -----------------------------------------------------------------

    /// <summary>⭐ The first song is whoever drew them, in that trade; the player's choice is hummed for a year from then; once chosen it stands.</summary>
    [Fact]
    public void TheSongChosenIsHummedForAYear()
    {
        (SimLoop loop, Workplace tavern, Villager smith) = Singing(before: SomethingToSingAbout);
        SimWorld world = loop.World;
        MinstrelVisit visit = world.Minstrel!.Visit!;
        Assert.Equal(3, visit.Songs.Count);
        Assert.Equal(SongKind.NameFits, world.Songs[visit.Songs[0]].Kind);
        Assert.Equal(3, visit.Songs.Select(s => world.Songs[s].Skill).Distinct().Count());
        Assert.Contains(smith.FullName, string.Join(" ", world.Songs[visit.Songs[0]].Lines), StringComparison.Ordinal);
        foreach (int s in visit.Songs)
        {
            _output.WriteLine($"{world.Songs[s].Title} ({world.Config.SkillWithId(world.Songs[s].Skill)!.Name})\n  {string.Join("\n  ", world.Songs[s].Lines)}");
        }

        Assert.True(world.MinstrelWaitsForAChoice);
        Assert.Null(world.TheSongHummed);
        Assert.False(world.ChooseTheSong(3));
        Assert.True(world.ChooseTheSong(1));
        Assert.False(world.ChooseTheSong(0));
        Assert.False(world.MinstrelWaitsForAChoice);
        SungSong song = world.TheSongHummed!;
        Assert.Same(world.Songs[visit.Songs[1]], song);
        Assert.True(song.Hummed);
        JobKind trade = world.Config.SkillWithId(song.Skill)!.GrownBy;
        Assert.Contains(song.Title, world.WhatIsHummedAt(trade)!, StringComparison.Ordinal);
        Assert.Null(world.WhatIsHummedAt(JobKind.Smith));

        Until(loop, w => w.Minstrel!.Visit is null, tavern);
        Assert.Same(song, world.TheSongHummed);
        world.Tick = world.Minstrel.HummedUntil - 1;
        Assert.Same(song, world.TheSongHummed);
        world.Tick++;
        Assert.Null(world.TheSongHummed);
        Assert.Null(world.WhatIsHummedAt(trade));
    }

    /// <summary>⭐ Nobody chose: their own favourite, the first of the three.</summary>
    [Fact]
    public void NobodyChoosingGetsTheirFavourite()
    {
        (SimLoop loop, Workplace tavern, _) = Singing(before: SomethingToSingAbout);
        SimWorld world = loop.World;
        int favourite = world.Minstrel!.Visit!.Songs[0];
        Until(loop, w => w.Minstrel!.Visit is { Leaving: true }, tavern);
        Assert.Equal(favourite, world.Minstrel.Humming);
        Assert.False(world.ChooseTheSong(1));
    }

    /// <summary>
    /// ⭐⭐ A tenth is a tenth: a thousand of a trade's actions, of one tick more or fewer, take nine tenths of the time to the tick — and the
    /// trades the song is not about take what they took.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(10)]
    [InlineData(1)]
    public void ATradeHummedGoesATenthFaster(int baseTicks)
    {
        (SimLoop loop, _, Villager smith) = Singing();
        SimWorld world = loop.World;
        smith.ToolUses = 0;
        int Takes(JobKind trade)
        {
            int total = 0;
            for (int i = 0; i < 1000; i++)
            {
                int ticks = world.BeginWork(smith, trade, baseTicks);
                Assert.True(ticks >= 1);
                total += ticks;
            }

            return total;
        }

        int plain = Takes(JobKind.Smith);
        int other = Takes(JobKind.Forager);
        Assert.True(world.ChooseTheSong(0));
        Assert.Equal(JobKind.Smith, world.Config.SkillWithId(world.TheSongHummed!.Skill)!.GrownBy);
        Assert.Equal(baseTicks == 1 ? plain : plain - (plain / 10), Takes(JobKind.Smith));
        Assert.Equal(other, Takes(JobKind.Forager));
    }

    /// <summary>⭐ The builder's work is a tick at a time, so the tune lends units of it: ninety ticks raise what a hundred did.</summary>
    [Fact]
    public void ABuildersSongRaisesATenthFaster()
    {
        (SimLoop loop, _, _) = Singing(before: w => Named(w, "Thatcher", JobKind.Builder, 2 * FiveYears(w)));
        SimWorld world = loop.World;
        Assert.Equal(0, world.HumWorkThisTick());
        Assert.True(world.ChooseTheSong(0));
        Assert.Equal(JobKind.Builder, world.Config.SkillWithId(world.TheSongHummed!.Skill)!.GrownBy);
        int extra = 0;
        for (int t = 0; t < 90; t++)
        {
            extra += world.HumWorkThisTick();
            world.Tick++;
        }

        Assert.Equal(10, extra);
    }

    /// <summary>The wiring, at a real site: bare hands raise a granary in its recipe's ticks, and in nine tenths of them to a tune.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASiteGoesUpToATune(bool hummed)
    {
        (SimLoop loop, _, _) = Singing(before: w => Named(w, "Thatcher", JobKind.Builder, 2 * FiveYears(w)));
        SimWorld world = loop.World;
        if (hummed)
        {
            Assert.True(world.ChooseTheSong(0));
        }

        GridPos home = world.Map.FoundingSite;
        GridPos at = Enumerable.Range(0, 61 * 61).Select(i => new GridPos(home.X - 30 + (i % 61), home.Y - 30 + (i / 61)))
            .First(t => world.CanBuildAt(BuildingKind.Granary, t).Allowed);
        Assert.True(world.Mark(BuildingKind.Granary, at).Allowed);
        Workplace plan = world.Workplaces.Last(w => w.Construction?.Kind == BuildingKind.Granary);
        foreach (GridPos covered in plan.CoveredTiles)
        {
            world.SetTerrain(covered, Terrain.Grass);
        }

        BuildFixtures.StockTheSite(plan);
        int work = plan.Construction!.Recipe.WorkTicks;
        Villager builder = world.Villagers.First(v => v.CanWork);
        builder.Position = Point.CentreOf(plan.Tile);
        builder.ToolUses = 0;
        int ticks = 0;
        for (; !plan.Construction.IsFinished && ticks < 10_000; ticks++)
        {
            world.Tick++;
            Systems.BehaviorSystem.RaiseForTest(world, builder);
        }

        _output.WriteLine($"{work} work in {ticks} ticks");
        int wanted = hummed ? work * 9 / 10 : work;
        Assert.InRange(ticks, wanted - (hummed ? 1 : 0), wanted + (hummed ? 1 : 0));
    }

    /// <summary>⛔ Every trade a song is offered in is one whose work begins through the one door a tune quickens — and the rest are not offered.
    /// A grave's digging begins there too, and is left out on purpose: nobody digs one to a tune.</summary>
    [Fact]
    public void NoSongIsOfferedThatDoesNothing()
    {
        string systems = Path.Combine(RepositoryFolder(), "src", "Kith.Sim", "Systems");
        string code = string.Join("\n", Directory.GetFiles(systems, "*.cs").Select(File.ReadAllText));
        JobKind[] batches = ShippedConfig.Load().BatchTrades!.Select(b => b.Trade).ToArray();
        foreach (SkillRow skill in ShippedConfig.Load().Skills)
        {
            JobKind trade = skill.GrownBy;
            bool begins = Regex.IsMatch(code, $@"BeginWork\(\s*\w+(\.\w+)?,\s*JobKind\.{trade}\b") || batches.Contains(trade)
                || trade is JobKind.Quarrier or JobKind.Miner or JobKind.ClayDigger;
            Assert.True((begins && trade != JobKind.Groundskeeper) == SimWorld.ATuneQuickens(trade), $"{trade}: its work {(begins ? "begins" : "never begins")} through BeginWork.");
        }
    }

    private static string RepositoryFolder()
    {
        string folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "Kith.sln")))
        {
            folder = Path.GetDirectoryName(folder)!;
        }

        return folder;
    }

    // -----------------------------------------------------------------
    //  Who may be sung (§7)
    // -----------------------------------------------------------------

    /// <summary>⛔⛔ The one door every name goes through: never a child, nor anybody who left, starved, froze, lies unburied or died this year.</summary>
    [Fact]
    public void OnlyWhomItIsKindToSing()
    {
        SimWorld world = SimWorld.Create(Config);
        Villager v = world.Villagers.First(x => x.CanWork);
        Assert.True(world.MayBeSung(v));
        int age = v.AgeYears;
        v.AgeYears = world.Config.AdultAge - 1;
        Assert.False(world.MayBeSung(v));
        v.AgeYears = age;

        v.Alive = false;
        v.DiedAtTick = 100;
        v.BuriedAtTick = 101;
        world.RebuildTheUnburied();
        world.Tick = 100 + (ulong)world.Config.TicksPerYear;
        foreach (CauseOfDeath cause in Enum.GetValues<CauseOfDeath>().Where(c => c != CauseOfDeath.None))
        {
            v.CauseOfDeath = cause;
            Assert.Equal(cause is CauseOfDeath.OldAge or CauseOfDeath.Fever, world.MayBeSung(v));
        }

        v.CauseOfDeath = CauseOfDeath.OldAge;
        world.Tick--;
        Assert.False(world.MayBeSung(v));
        world.Tick++;
        v.BuriedAtTick = null;
        world.RebuildTheUnburied();
        Assert.False(world.MayBeSung(v));
        v.BuriedAtTick = 101;
        world.RebuildTheUnburied();
        Assert.True(world.MayBeSung(v));
        v.LeftAtTick = 100;
        Assert.False(world.MayBeSung(v));
    }

    /// <summary>⭐ Two verses a kind at least, every slot filled from its facts, no line too long for the window — the shipped ones.</summary>
    [Fact]
    public void EveryKindHasTwoVersesThatFit()
    {
        IReadOnlyList<SongVerseRow> verses = ShippedConfig.Load().SongVerses;
        Assert.Equal(24, verses.Count);
        Assert.Equal(24, verses.Select(v => v.Title).Distinct().Count());
        Assert.All(Enum.GetValues<SongKind>(), k => Assert.Equal(2, verses.Count(v => v.Kind == k)));
        Assert.All(verses, v => Assert.All(v.Lines, line => Assert.InRange(line.Length, 20, 84)));
        Assert.All(verses, v => Assert.DoesNotContain(v.Lines, line => line.Contains('—', StringComparison.Ordinal)));
    }

    /// <summary>⛔ The loader refuses a verse that asks for what its kind cannot know, or is not four lines, and a name twice.</summary>
    [Fact]
    public void TheLoaderRefusesAVerseThatCannotBeFilled()
    {
        SongVerseRow good = Config.SongVerses[0];
        string[] lines = good.Lines.ToArray();
        lines[2] = "And {parent} had it first.";
        Assert.Contains("{parent}", Refused(Config with { SongVerses = new[] { good with { Lines = lines } } }), StringComparison.Ordinal);
        Assert.Contains("four lines", Refused(Config with { SongVerses = new[] { good with { Lines = lines[..3] } } }), StringComparison.Ordinal);
        Assert.Contains("trade_names[1]", Refused(Config with { TradeNames = new[] { Config.TradeNames[0], Config.TradeNames[0] } }), StringComparison.Ordinal);
        Assert.Contains("song_faster_percent", Refused(Config with { SongFasterPercent = 100 }), StringComparison.Ordinal);
        static string Refused(SimConfig config) => Assert.Throws<SimConfigException>(config.Validate).Message;
    }

    /// <summary>⭐ Sung once and never again, over visit after visit, in words with no slot left in them.</summary>
    [Fact]
    public void NoSongIsSungTwice()
    {
        (SimLoop loop, Workplace tavern, _) = Singing(Config with { MinstrelYearsFloor = 1, MinstrelYearsSpread = 0 }, SomethingToSingAbout);
        SimWorld world = loop.World;
        Until(loop, w => w.Minstrel!.Visits == 4 && w.Minstrel.Visit is { Arrived: true }, tavern, years: 5);
        foreach (SungSong s in world.Songs)
        {
            _output.WriteLine($"Year {s.Year} {s.Key} {s.Title}: {string.Join(" / ", s.Lines)}");
        }

        Assert.True(world.Songs.Count >= 4, $"{world.Songs.Count} songs.");
        Assert.Equal(world.Songs.Count, world.Songs.Select(s => s.Key).Distinct().Count());
        Assert.All(world.Songs, s => Assert.DoesNotContain("{", string.Join(" ", s.Lines), StringComparison.Ordinal));
        Assert.All(world.Songs, s => Assert.All(s.Lines, l => Assert.True(char.IsUpper(l[0]), l)));
    }

    /// <summary>⛔ Two grandchildren at their grandparent's craft are one song, though there is nothing else to fill the visit with.</summary>
    [Fact]
    public void TwoGrandchildrenAtOneCraftAreOneSong()
    {
        (SimLoop loop, _, _) = Singing(before: world =>
        {
            Villager[] family = world.Villagers.Where(v => v.Alive && v.CanWork).Take(4).ToArray();
            foreach (Villager v in family)
            {
                v.ProgressIn(Skill(world, JobKind.Farmer).Id).Ticks = 6 * world.Config.TicksPerYear;
            }

            family[1].ParentIds = (family[0].Id, 0);
            family[2].ParentIds = family[3].ParentIds = (family[1].Id, 0);
        });
        Assert.Single(loop.World.Songs, s => s.Kind == SongKind.ThreeOfThem);
        Assert.Equal(2, loop.World.Minstrel!.Visit!.Songs.Count);
    }

    /// <summary>A forager twenty years at it, a farmer of twenty-two and a woodcutter of twenty-four, for more than one thing to sing about.</summary>
    private static void SomethingToSingAbout(SimWorld world)
    {
        Villager[] others = world.Villagers.Where(v => v.Alive && v.CanWork).Skip(1).Take(3).ToArray();
        others[0].ProgressIn(Skill(world, JobKind.Forager).Id).Ticks = 20 * world.Config.TicksPerYear;
        others[1].ProgressIn(Skill(world, JobKind.Farmer).Id).Ticks = 22 * world.Config.TicksPerYear;
        others[2].ProgressIn(Skill(world, JobKind.Woodcutter).Id).Ticks = 24 * world.Config.TicksPerYear;
    }

    // -----------------------------------------------------------------
    //  Nobody hungry for a season (§6.2; Joe: "could the minstrel benefit be that people dont need to eat for X amount of time?")
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ From the tick they start to play nobody grows hungrier for exactly thirty days — a baby born in it and a newcomer too — and then
    /// everybody's hunger goes on from where it was, so the village does not all sit down to eat on one day.
    /// </summary>
    [Fact]
    public void NobodyGrowsHungrierForASeason()
    {
        (SimLoop loop, Workplace tavern, _) = Singing();
        SimWorld world = loop.World;
        Assert.True(world.NobodyNeedsToEat);
        ulong arrived = world.Minstrel!.Visit!.ArrivedAt;
        Dictionary<int, int> at = world.Villagers.Where(v => v.Alive).ToDictionary(v => v.Id, v => v.Hunger);
        Dictionary<int, int> bread = world.Villagers.Where(v => v.Alive).ToDictionary(v => v.Id, v => v.FullFor);
        Assert.True(at.Values.Distinct().Count() > 1, "The premise: they are not all equally hungry.");
        Assert.All(at.Values, h => Assert.InRange(h, 0, world.Config.EatThreshold - 1));

        int ticks = 0;
        while (world.NobodyNeedsToEat)
        {
            if (ticks % 20 == 0)
            {
                Fed(world);
                KeepItOpen(world, tavern);
            }

            loop.StepOnce();
            ticks++;
            Assert.All(world.Villagers.Where(v => v.Alive && at.ContainsKey(v.Id)), v => Assert.Equal((at[v.Id], bread[v.Id]), (v.Hunger, v.FullFor)));
            Assert.DoesNotContain(world.Villagers, v => v.Alive && v.JustAte);
        }

        Assert.Equal(30 * world.Config.TicksPerDay, ticks);
        Assert.Equal(arrived + (ulong)ticks, world.Tick - 1UL);
        loop.StepOnce();
        Assert.Contains(world.Villagers, v => v.Alive && at.ContainsKey(v.Id) && v.Hunger == at[v.Id] + world.Config.HungerPerTick);
    }

    /// <summary>⛔ Whoever is hungry, or starving beside an empty larder, when they start to play is as if they had eaten — never full of song and dying of hunger.</summary>
    [Fact]
    public void TheStarvingAreFedByIt()
    {
        Villager? starving = null, hungry = null, fed = null;
        (SimLoop loop, _, _) = OnTheRoad(out Workplace tavern);
        SimWorld world = loop.World;
        starving = world.Villagers.First(v => v.Alive);
        hungry = world.Villagers.Last(v => v.Alive);
        fed = world.Villagers.First(v => v.Alive && v != starving && v != hungry);
        while (!world.Minstrel!.Visit!.Arrived)
        {
            foreach (Household h in world.Households)
            {
                Empty(h.Stockpile);
            }

            foreach (Villager v in world.Villagers)
            {
                Empty(v.Carried);
                v.FullFor = 0;
            }

            (starving.Hunger, starving.TicksAtMaxHunger) = (world.Config.HungerMax, world.Config.StarvationTicks - 2);
            hungry.Hunger = world.Config.EatThreshold - world.Config.HungerPerTick;
            fed.Hunger = 20;
            KeepItOpen(world, tavern);
            loop.StepOnce();
        }

        Assert.Equal((world.Config.HungerMax - world.Config.EatReducesHunger, 0), (starving.Hunger, starving.TicksAtMaxHunger));
        Assert.Equal(world.Config.EatThreshold - world.Config.EatReducesHunger, hungry.Hunger);
        Assert.Equal(20 + world.Config.HungerPerTick, fed.Hunger);
        loop.Step(world.Config.StarvationTicks * 2);
        Assert.True(starving.Alive && hungry.Alive && fed.Alive);
    }

    /// <summary>⭐ A supper at the tavern is for somebody hungry: while nobody is, nobody takes from the pot — and they still sit the evening.</summary>
    [Fact]
    public void NobodyTakesFromThePotWhileFullOfSong()
    {
        foreach (bool full in new[] { true, false })
        {
            (SimLoop loop, Workplace tavern, _) = Singing(Config with { SongFillsDays = full ? 30 : 0 });
            SimWorld world = loop.World;
            world.HotMealLearned = true;
            Goods pot = Goods.Meat;
            int evenings = 0, eaten = 0;
            for (int t = 0; t < 36; t++)
            {
                tavern.Store.TryTake(pot, tavern.Store[pot]);
                tavern.Store.Add(pot, 60);
                KeepItOpen(world, tavern);
                Fed(world);
                foreach (Villager v in world.Villagers.Where(v => v.Alive))
                {
                    v.Hunger = Math.Clamp(v.Hunger, world.Config.TavernSupperHunger + 1, world.Config.EatThreshold - 6);
                }

                int held = tavern.Store[pot];
                loop.StepOnce();
                eaten += Math.Max(0, held - tavern.Store[pot]);
                evenings = Math.Max(evenings, tavern.EveningsThisSeason);
            }

            _output.WriteLine($"full {full}: {evenings} evenings, {eaten} from the pot");
            Assert.True(evenings > 0, "The premise: somebody spent an evening there.");
            Assert.Equal(!full, eaten > 0);
        }
    }

    /// <summary>⭐ It is said: in the box that stops the game, in the log when it begins and when it ends, and on each person's page, with the days left.</summary>
    [Fact]
    public void ItIsSaidWhileItLasts()
    {
        (SimLoop loop, Workplace tavern, _) = Singing();
        SimWorld world = loop.World;
        string name = world.Config.MinstrelName;
        Assert.Contains("From the first evening nobody here needs to eat for a season: they are too full of song.", world.Moments.Single(m => m.Title.StartsWith("A minstrel", StringComparison.Ordinal)).Body, StringComparison.Ordinal);
        string until = SimClock.FromTick(world.Minstrel!.NotHungryUntil, world.Config).ToString();
        Assert.Equal($"Nobody needs to eat until {until}: they are too full of {name}'s songs.", world.WhyNobodyEats);
        Assert.Contains(Said(loop), n => n.EndsWith(world.WhatTheSongsDo!, StringComparison.Ordinal));

        Villager anybody = world.Villagers.First(v => v.Alive);
        anybody.FullFor = 8;
        Assert.Equal($"Full of {name}'s songs — no need to eat for another 30 days.", world.FullNote(anybody));
        Until(loop, w => w.Minstrel!.NotHungryUntil - w.Tick <= 4UL, tavern);
        Assert.Equal($"Full of {name}'s songs — no need to eat for another 1 day.", world.FullNote(anybody));
        Until(loop, w => !w.NobodyNeedsToEat, tavern);
        loop.StepOnce();
        Assert.Null(world.WhyNobodyEats);
        Assert.Equal(0UL, world.Minstrel!.NotHungryUntil);
        Assert.DoesNotContain("songs", world.FullNote(anybody) ?? string.Empty, StringComparison.Ordinal);
        Assert.Single(Said(loop), n => n.Contains($"{name}'s songs are wearing thin, and the village is hungry again and back to its old pace.", StringComparison.Ordinal));
    }

    /// <summary>⛔ With nothing new to sing they still play and nobody is hungry; at nought days nothing of it happens or is said.</summary>
    [Fact]
    public void NothingNewToSingStillFillsAndNoughtDoesNothing()
    {
        (SimLoop loop, _, _) = Singing(Config with { SongVerses = Array.Empty<SongVerseRow>() });
        Assert.Empty(loop.World.Minstrel!.Visit!.Songs);
        Assert.True(loop.World.NobodyNeedsToEat);

        (SimLoop none, _, _) = Singing(Config with { SongFillsDays = 0 });
        Assert.False(none.World.NobodyNeedsToEat);
        Assert.Equal(0UL, none.World.Minstrel!.NotHungryUntil);
        Assert.DoesNotContain(none.World.Moments, m => m.Body.Contains("needs to eat", StringComparison.Ordinal));
        Assert.DoesNotContain(Said(none), n => n.Contains("eat until", StringComparison.Ordinal));
        Assert.Throws<SimConfigException>(() => (Config with { SongFillsDays = -1 }).Validate());
        Assert.Equal(30, ShippedConfig.Load().SongFillsDays);
    }

    /// <summary>⛔ A save from before there was such a thing opens, with everybody as hungry as they were.</summary>
    [Fact]
    public void ASaveFromBeforeItOpens()
    {
        (SimLoop loop, _, _) = Singing();
        JsonObject parsed = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject();
        JsonObject minstrel = FindObject(parsed, "minstrel")!;
        Assert.True(minstrel.Remove("not_hungry_until"));
        SimWorld back = SaveGame.Load(parsed, loop.World.Config, null).World;
        Assert.False(back.NobodyNeedsToEat);
        Assert.Equal(loop.World.Villagers.Select(v => v.Hunger), back.Villagers.Select(v => v.Hunger));
    }

    private static void Empty(Stockpile held)
    {
        foreach (Goods good in Enum.GetValues<Goods>())
        {
            held.TakeAll(good);
        }
    }

    private static IEnumerable<string> Said(SimLoop loop) => ((InMemoryLogSink)loop.World.Logger).Entries.Where(e => e.Subsystem == "life").Select(e => e.Message);

    private static JsonObject? FindObject(JsonObject from, string key)
    {
        if (from[key] is JsonObject here)
        {
            return here;
        }

        return from.Select(p => p.Value).OfType<JsonObject>().Select(o => FindObject(o, key)).FirstOrDefault(o => o is not null);
    }

    /// <summary>The same, stepped only until they are on the road.</summary>
    private static (SimLoop Loop, Workplace Tavern, Villager Smith) OnTheRoad(out Workplace tavern)
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        Workplace open = tavern = AnOpenTavern(loop.World);
        Villager smith = Named(loop.World, "Smith", JobKind.Smith, FiveYears(loop.World));
        Until(loop, w => w.Minstrel?.Visit is { Arrived: false }, open);
        return (loop, open, smith);
    }

    // -----------------------------------------------------------------
    //  Saves and the fingerprint (§10)
    // -----------------------------------------------------------------

    /// <summary>⭐ Saved on the road, at the tavern with a song chosen, and gone: each comes back whole and goes on the same, tick for tick.</summary>
    [Theory]
    [InlineData("walking")]
    [InlineData("singing")]
    [InlineData("leaving")]
    public void ASaveMidVisitGoesOnTheSame(string when)
    {
        (SimLoop loop, Workplace tavern, _) = Singing(before: SomethingToSingAbout);
        SimWorld world = loop.World;
        switch (when)
        {
            case "walking":
                SimLoop again = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
                tavern = AnOpenTavern(again.World);
                Named(again.World, "Smith", JobKind.Smith, FiveYears(again.World));
                Until(again, w => w.Minstrel?.Visit is { Arrived: false }, tavern);
                (loop, world) = (again, again.World);
                break;
            case "singing":
                Assert.True(world.ChooseTheSong(1));
                Assert.True(world.BeginWork(world.Villagers[0], world.Config.SkillWithId(world.TheSongHummed!.Skill)!.GrownBy, 3) > 0);
                Assert.True(world.Minstrel!.HumCarry > 0);
                break;
            case "leaving":
                Until(loop, w => w.Minstrel!.Visit is { Leaving: true }, tavern);
                break;
        }

        JsonObject parsed = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject();
        SimLoop back = SaveGame.Load(parsed, world.Config, null);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back.World));
        Assert.Equal(world.Songs.SelectMany(s => s.Lines), back.World.Songs.SelectMany(s => s.Lines));
        Assert.Equal(world.Songs.Select(s => (s.Key, s.Kind, s.Year, s.Skill, s.Title, s.Hummed)), back.World.Songs.Select(s => (s.Key, s.Kind, s.Year, s.Skill, s.Title, s.Hummed)));
        loop.Step(world.Config.TicksPerSeason);
        back.Step(world.Config.TicksPerSeason);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back.World));
    }

    /// <summary>⛔ Every field the sim decides by is in the fingerprint: each changed alone moves it, and back it is the same.</summary>
    [Fact]
    public void EveryFieldIsInTheFingerprint()
    {
        (SimLoop loop, _, _) = Singing(before: SomethingToSingAbout);
        SimWorld world = loop.World;
        Minstrel m = world.Minstrel!;
        MinstrelVisit visit = m.Visit!;
        ulong was = StateHash.Compute(world);
        void Moves(string what, Action change, Action back)
        {
            change();
            Assert.True(was != StateHash.Compute(world), $"{what} is not in the fingerprint.");
            back();
            Assert.Equal(was, StateHash.Compute(world));
        }

        (int next, int visits, int last, int hum, ulong until, int carry) = (m.NextYear, m.Visits, m.LastYear, m.Humming, m.HummedUntil, m.HumCarry);
        Moves("the next year", () => m.NextYear++, () => m.NextYear = next);
        Moves("the visits", () => m.Visits++, () => m.Visits = visits);
        Moves("the last year", () => m.LastYear++, () => m.LastYear = last);
        Moves("the song hummed", () => m.Humming = 1, () => m.Humming = hum);
        Moves("until when", () => m.HummedUntil++, () => m.HummedUntil = until);
        Moves("the carry", () => m.HumCarry++, () => m.HumCarry = carry);
        ulong full = m.NotHungryUntil;
        Moves("until when nobody is hungry", () => m.NotHungryUntil++, () => m.NotHungryUntil = full);
        ulong quick = m.SpringyUntil;
        Moves("until when they walk faster", () => m.SpringyUntil++, () => m.SpringyUntil = quick);
        (ulong at, int side) = (visit.ArrivedAt, visit.OutSide);
        Moves("arrived", () => visit.Arrived = false, () => visit.Arrived = true);
        Moves("arrived at", () => visit.ArrivedAt++, () => visit.ArrivedAt = at);
        Moves("leaving", () => visit.Leaving = true, () => visit.Leaving = false);
        Moves("the side out", () => visit.OutSide = 2, () => visit.OutSide = side);
        Moves("chosen", () => visit.Chosen = true, () => visit.Chosen = false);
        Moves("this visit's songs", () => visit.Songs.Add(0), () => visit.Songs.RemoveAt(visit.Songs.Count - 1));
        Moves("a song hummed", () => world.Songs[0].Hummed = true, () => world.Songs[0].Hummed = false);
        world.Minstrel = null;
        Assert.NotEqual(was, StateHash.Compute(world));
    }

    /// <summary>⛔ The names decide, so before anybody is drawn the names are in the fingerprint — and with the switch off nothing is.</summary>
    [Fact]
    public void ANameIsInTheFingerprintOnlyWithTheSwitchOn()
    {
        foreach (bool on in new[] { true, false })
        {
            SimWorld world = SimWorld.Create(Config with { MinstrelComes = on });
            ulong was = StateHash.Compute(world);
            world.Villagers[0].Surname += "x";
            Assert.Equal(on, was != StateHash.Compute(world));
        }

        Assert.False(new SimConfig().MinstrelComes);
        Assert.True(ShippedConfig.Load().MinstrelComes);
    }

    /// <summary>⛔ Off, nobody is drawn and nobody comes.</summary>
    [Fact]
    public void SwitchedOffNobodyComes()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config with { MinstrelComes = false }, new InMemoryLogSink());
        Named(loop.World, "Smith", JobKind.Smith, FiveYears(loop.World));
        Assert.NotNull(loop.World.TheNameThatFits());
        AnOpenTavern(loop.World);
        loop.Step(loop.World.Config.TicksPerYear + loop.World.Config.TicksPerSeason);
        Assert.Null(loop.World.Minstrel);
        Assert.Empty(loop.World.Songs);
    }
}

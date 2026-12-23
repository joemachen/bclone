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
/// ⭐ Childhood (`specs/family.md §5`, Joe's picks 5A–7A, D1373): a child of four to eleven, not a pupil, outside winter, goes out with
/// the parent whose work is nearest home, within reach — walking beside them, standing beside them, home when the work is — and a
/// tick there counts a tenth of a working tick toward that trade; children walk with a parent to midsummer, the fire and the
/// chapel, never the tavern.
/// </summary>
public sealed class ChildhoodTests
{
    private readonly ITestOutputHelper _output;

    public ChildhoodTests(ITestOutputHelper output) => _output = output;

    /// <summary>The founded village, housed where it stands, warm and fed; a child of <paramref name="age"/> to the first founder at work.</summary>
    private static (SimLoop Loop, Villager Child, Villager Parent) AVillageWithAChild(SimConfig? config = null, int age = 6)
    {
        SimLoop loop = SimFactory.CreatePhase0(config ?? VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        foreach (Household household in world.Households)
        {
            household.HomePosition ??= world.Villagers.First(v => v.HouseholdId == household.Id).Position;
        }

        // A day on, so the allocator has given out the work, then the first founder holding a trade at a standing workplace.
        loop.Step(world.Config.TicksPerDay);
        Villager parent = world.Villagers.First(v => v.Alive && v.CanWork && v.HasJob && world.FindWorkplace(v.WorkplaceId) is { IsSite: false });
        return (loop, AChildOf(world, parent, age), parent);
    }

    /// <summary>A child of <paramref name="age"/> to this parent and their partner, at their door — half a year from a birthday.</summary>
    internal static Villager AChildOf(SimWorld world, Villager parent, int age = 8)
    {
        Household home = world.HouseholdOf(parent);
        SimConfig c = world.Config;
        var child = new Villager
        {
            Id = world.NextVillagerId(),
            Name = "Wren",
            Surname = home.Surname,
            LifespanYears = c.LifespanYearsBase,
            Carried = world.NewStockpile(),
            Position = Point.CentreOf(home.HomeTile!.Value),
            HouseholdId = home.Id,
            // Half a year from a birthday, so the pose's age holds for the season a test watches.
            BirthTick = (long)world.Tick - (age * (long)c.TicksPerYear) - (c.TicksPerYear / 2),
            AgeYears = age,
            LifeStage = LifeStage.Child,
            ParentIds = (parent.Id, parent.PartnerId),
        };

        home.AddMember(child.Id);
        world.Villagers.Add(child);
        world.NoteTheChild(child);
        return child;
    }

    /// <summary>
    /// ⭐ §5.2's guard, for midsummer, the fire and the chapel alike: steps while <paramref name="go"/>, and every time the child sets
    /// out on <paramref name="walking"/> a parent of theirs is on that walk or at the place — never alone. How many times they set out.
    /// </summary>
    internal static int SetsOutOnlyBehindAParent(SimLoop loop, Villager child, VillagerState walking, VillagerState at, Func<bool> go) =>
        SetOutOnlyBehindAParent(loop, new[] { child }, walking, at, go);

    /// <summary><see cref="SetsOutOnlyBehindAParent(SimLoop, Villager, VillagerState, VillagerState, Func{bool})"/> for several children: how many times any set out.</summary>
    internal static int SetOutOnlyBehindAParent(SimLoop loop, IReadOnlyList<Villager> children, VillagerState walking, VillagerState at, Func<bool> go)
    {
        SimWorld world = loop.World;
        int setOut = 0;
        VillagerState[] was = children.Select(c => c.State).ToArray();
        while (go())
        {
            loop.StepOnce();
            for (int i = 0; i < children.Count; i++)
            {
                Villager child = children[i];
                if (child.State == walking && was[i] != walking)
                {
                    setOut++;
                    Assert.Contains(new[] { child.ParentIds.First, child.ParentIds.Second }, id =>
                        world.FindVillager(id) is Villager p && (p.State == walking || p.State == at));
                }

                Assert.False(child.State is VillagerState.WalkingToTheTavern or VillagerState.AtTheTavern, "A child went to the tavern.");
                was[i] = child.State;
            }
        }

        return setOut;
    }

    /// <summary>Steps on, a tick at a time, calling <paramref name="each"/> after every one.</summary>
    private static void StepWatching(SimLoop loop, int ticks, Action each)
    {
        for (int t = 0; t < ticks; t++)
        {
            loop.StepOnce();
            each();
        }
    }

    /// <summary>
    /// ⭐⭐ §5.1: the child goes out with the parent — only while the parent is out on their trade's work, walking where they walk,
    /// standing beside them (within half a tile, never on them) once both stand, and home when the work is; the card says so.
    /// </summary>
    [Fact]
    public void AChildGoesOutWithTheParentAndStandsBesideThem()
    {
        (SimLoop loop, Villager child, _) = AVillageWithAChild();
        SimWorld world = loop.World;
        int out_ = 0, standing = 0, home = 0;
        bool offTheWork = false, onThem = false, far = false, saidIt = true;
        StepWatching(loop, 2 * world.Config.TicksPerSeason, () =>
        {
            if (child.State != VillagerState.TaggingAlong)
            {
                home += child.Tile == world.HomePlaceOf(child) ? 1 : 0;
                return;
            }

            out_++;
            Villager with = world.FindVillager(child.TagAlongWith)!;
            Assert.Contains(with.Id, new[] { child.ParentIds.First, child.ParentIds.Second });
            // ⚠️ But for a tick the child spent eating: eating comes before anything (`ActOne`), so the walk home waits a tick.
            offTheWork |= !SkillSystem.OutOnTheWork(with.State) && !child.JustAte;
            saidIt &= world.SayTheTagAlong(child) is string said && said.Contains(with.Name, StringComparison.Ordinal);
            if (with.LegTicks == Fixed.Zero && child.LegTicks == Fixed.Zero && child.Tile == with.Tile)
            {
                standing++;
                Fixed apart = child.Position.DistanceTo(with.Position);
                onThem |= apart == Fixed.Zero;
                far |= apart > Fixed.FromRatio(1, 2);
            }
        });

        _output.WriteLine($"out {out_} ticks, beside a standing parent {standing}, at home {home}");
        Assert.True(out_ > 0, "The child never went out with their parent.");
        Assert.True(standing > 0, "The child never stood beside their parent at the work.");
        Assert.True(home > 0, "The child never came home.");
        Assert.False(offTheWork, "The child was out with a parent who was not at their work.");
        Assert.False(onThem, "The child stood on the parent.");
        Assert.False(far, "The child stood further than half a tile from the parent.");
        Assert.True(saidIt, "The card did not say whom the child is out with.");
        Assert.DoesNotContain(world.Villagers, v => !v.CanWork && v.State is VillagerState.WalkingToTheTavern or VillagerState.AtTheTavern);
    }

    /// <summary>⭐ §5.1's four nevers: in winter, ill, a pupil, the work beyond the reach — and under four.</summary>
    [Theory]
    [InlineData("winter")]
    [InlineData("ill")]
    [InlineData("pupil")]
    [InlineData("beyond the reach")]
    [InlineData("three")]
    public void NeverInWinterNorIllNorAPupilNorBeyondTheReachNorUnderFour(string never)
    {
        SimConfig config = never == "beyond the reach" ? VillageFixtures.Village with { TagAlongTiles = 0 } : VillageFixtures.Village;
        (SimLoop loop, Villager child, _) = AVillageWithAChild(config, never == "three" ? 3 : 6);
        SimWorld world = loop.World;
        if (never == "winter")
        {
            world.Tick = (ulong)(3 * world.Config.TicksPerSeason);
        }

        if (never == "pupil")
        {
            child.SchoolId = 1;
        }

        // Ill: out with the parent first, then a long illness — home the next tick, and never out again while it lasts.
        if (never == "ill")
        {
            for (int t = 0; t < world.Config.TicksPerSeason && child.State != VillagerState.TaggingAlong; t++)
            {
                loop.StepOnce();
            }

            Assert.Equal(VillagerState.TaggingAlong, child.State);
            child.SickDays = 1_000;
            loop.StepOnce();
            Assert.NotEqual(VillagerState.TaggingAlong, child.State);
            Assert.Equal(0, child.TagAlongWith);
        }

        int out_ = 0;
        StepWatching(loop, world.Config.TicksPerSeason - 1, () => out_ += child.State == VillagerState.TaggingAlong ? 1 : 0);

        Assert.Equal(0, out_);
    }

    /// <summary>
    /// ⭐ §5.1, pick 6A: a tick at a parent's side counts a tenth of a working tick toward the parent's trade — the work only, never
    /// the years held, never mastered — and the page says it.
    /// </summary>
    [Fact]
    public void AHeadStartIsTheWorkNotTheYears()
    {
        (SimLoop loop, Villager child, _) = AVillageWithAChild();
        SimWorld world = loop.World;
        var trades = new HashSet<JobKind>();
        StepWatching(loop, 2 * world.Config.TicksPerSeason, () =>
        {
            if (child.State == VillagerState.TaggingAlong && world.FindWorkplace(world.FindVillager(child.TagAlongWith)!.WorkplaceId) is Workplace work)
            {
                trades.Add(work.Kind);
            }
        });

        int tenth = world.Config.SkillWorkPerActiveTick * world.Config.TagAlongLearningPercent / 100;
        Assert.NotEmpty(child.Skills);
        foreach (SkillProgress progress in child.Skills)
        {
            SkillRow skill = world.Config.SkillWithId(progress.SkillId)!;
            Assert.Contains(skill.GrownBy, trades);
            Assert.True(progress.AtAParentsSide > 0);
            Assert.Equal(progress.AtAParentsSide * tenth, progress.Work);
            Assert.Equal(0, progress.Ticks);
            Assert.False(progress.Mastered);
            Assert.Contains(world.LifeOf(child), line => line.Contains($"at {skill.Name}", StringComparison.Ordinal) && line.Contains("a head start", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// ⭐ The reach is the parent's work from the door by the cost field, and the nearer parent's: every time the child sets out it is
    /// with a parent whose work is within <c>tag_along_tiles</c>, and no nearer than the other's when both are out at theirs.
    /// </summary>
    [Theory]
    [InlineData(20)]
    [InlineData(7)]
    public void TheReachIsTheWorkFromTheDoorAndTheNearerParent(int reach)
    {
        (SimLoop loop, Villager child, _) = AVillageWithAChild(VillageFixtures.Village with { TagAlongTiles = reach });
        SimWorld world = loop.World;
        GridPos home = world.HouseholdOf(child).HomeTile!.Value;
        int Cost(Villager p) => world.TravelCost.Cost(home, world.FindWorkplace(p.WorkplaceId)!.Tile) / TravelCostField.BaseTileCost;
        int setOut = 0;
        VillagerState was = child.State;
        StepWatching(loop, 2 * world.Config.TicksPerSeason, () =>
        {
            if (child.State == VillagerState.TaggingAlong && was != VillagerState.TaggingAlong)
            {
                setOut++;
                Villager with = world.FindVillager(child.TagAlongWith)!;
                Assert.True(Cost(with) <= reach, $"Out with {with.Name}, whose work is {Cost(with)} tiles off, beyond {reach}.");
                int other = with.Id == child.ParentIds.First ? child.ParentIds.Second : child.ParentIds.First;
                if (world.FindVillager(other) is Villager o && o.HasJob && world.FindWorkplace(o.WorkplaceId) is { IsSite: false }
                    && SkillSystem.OutOnTheWork(o.State))
                {
                    Assert.True(Cost(with) <= Cost(o), $"Out with {with.Name} ({Cost(with)} tiles) though {o.Name}'s work is {Cost(o)}.");
                }
            }

            was = child.State;
        });

        _output.WriteLine($"reach {reach}: set out {setOut} times");
        Assert.True(setOut > 0, "The child never set out — the reach refuses everything and the guard says nothing.");
    }

    /// <summary>The parent out with, and the head start, are saved and in the fingerprint; an older save reads none.</summary>
    [Fact]
    public void TheParentAndTheHeadStartAreSavedAndHashed()
    {
        (SimLoop loop, Villager child, _) = AVillageWithAChild();
        SimWorld world = loop.World;
        StepWatching(loop, world.Config.TicksPerSeason, () => { });
        while (child.State != VillagerState.TaggingAlong)
        {
            loop.StepOnce();
        }

        Assert.NotEqual(0, child.TagAlongWith);
        SkillProgress progress = child.Skills.First(s => s.AtAParentsSide > 0);

        ulong before = StateHash.Compute(world);
        int was = child.TagAlongWith;
        child.TagAlongWith = 0;
        Assert.NotEqual(before, StateHash.Compute(world));
        child.TagAlongWith = was;
        progress.AtAParentsSide++;
        Assert.NotEqual(before, StateHash.Compute(world));
        progress.AtAParentsSide--;
        Assert.Equal(before, StateHash.Compute(world));

        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "t", "t", "t")))!.AsObject(), world.Config, null).World;
        Villager again = back.FindVillager(child.Id)!;
        Assert.Equal(was, again.TagAlongWith);
        Assert.Equal(progress.AtAParentsSide, again.FindProgressIn(progress.SkillId)!.AtAParentsSide);
        Assert.Equal(before, StateHash.Compute(back));
    }
}

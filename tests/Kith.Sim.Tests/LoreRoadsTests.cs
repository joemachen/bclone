using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Roads in the Lore tree, and cobbles a library keeps (`paving.md §11`, D1210) — Joe's Willowdale note 5: <i>"remind me how
/// cobblestone paths unlock? and should it be in the lore tree?"</i>; his <i>"Go with A"</i> (two Lore nodes) and, to cobble as a
/// builder's technique a library can keep for good, <i>"Yes, library keeps it."</i>
/// </summary>
public sealed class LoreRoadsTests
{
    private readonly ITestOutputHelper _output;

    public LoreRoadsTests(ITestOutputHelper output) => _output = output;

    private static SimLoop ALoop(InMemoryLogSink sink) => SimFactory.CreatePhase0(VillageFixtures.Village, sink);

    private static int Building(SimWorld world) => world.Config.Skills.Single(s => s.GrownBy == JobKind.Builder).Id;

    /// <summary>The technique that lets the village set cobbles — found by what it unlocks, as the gate finds it.</summary>
    private static int SettingCobbles(SimWorld world) =>
        world.Config.Techniques.Single(t => t.Unlocks == BuildingKind.CobbledRoad).Id;

    private static TechNodeRow Node(SimWorld world, string id) => world.Config.TechNodeRows.Single(n => n.Id == id);

    /// <summary>A builder who mastered the trade in this valley — the only kind who works a technique out (D227).</summary>
    private static Villager AHomeGrownMasterBuilder(SimWorld world, params Villager[] skip)
    {
        Villager master = world.Villagers.First(v => v.Alive && v.CanWork && !skip.Contains(v));
        SkillProgress progress = master.ProgressIn(Building(world));
        progress.Work = int.MaxValue / 2;
        progress.Mastered = true;
        progress.MasteredHere = true;
        return master;
    }

    private static Library ALibrary(SimWorld world)
    {
        var library = new Library
        {
            Position = Point.CentreOf(new GridPos(2, 2)),
            Name = $"library {world.Libraries.Count + 1}",
            Shelves = world.Config.LibraryShelves,
        };

        world.Libraries.Add(library);
        return library;
    }

    private static void Think(SimWorld world) => new KnowledgeSystem().Execute(world);

    private static string Said(InMemoryLogSink sink) => string.Join("\n", sink.Entries.Select(e => e.Message));

    // ---------------------------------------------------------------
    //  The technique and the gate (§11.2–§11.3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Cobble waits on <i>setting cobbles</i>: refused in words before a home-grown master builder works it out, the
    /// discovery said naming them, and the road open after.
    /// </summary>
    [Fact]
    public void CobbleWaitsOnTheTechniqueAndItsDiscoveryNamesTheMaster()
    {
        var sink = new InMemoryLogSink();
        SimWorld world = ALoop(sink).World;

        Assert.False(world.CobbleKnown);
        Assert.False(world.IsUnlocked(BuildingKind.CobbledRoad));
        string? why = world.WhyNotYet(BuildingKind.CobbledRoad);
        _output.WriteLine(why);
        Assert.Contains("set cobbles", why, StringComparison.Ordinal);

        Villager master = AHomeGrownMasterBuilder(world);
        Think(world);

        Assert.Equal(KnowledgeState.Known, world.KnowledgeStates[SettingCobbles(world)]);
        Assert.True(world.CobbleKnown);
        Assert.True(world.IsUnlocked(BuildingKind.CobbledRoad));
        Assert.Contains(master.Name, world.Moments.Last().Body, StringComparison.Ordinal);
        Assert.Contains("cobbled roads", world.Moments.Last().Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⚠️ A master builder who came with the founding does not work it out (D227: a founder brings the skill, not the moment) —
    /// the one change to A336's reading, `paving.md §11.2`.
    /// </summary>
    [Fact]
    public void AFoundingMasterBuilderDoesNotOpenCobble()
    {
        SimWorld world = ALoop(new InMemoryLogSink()).World;
        Villager founder = world.Villagers.First(v => v.Alive && v.CanWork);
        SkillProgress progress = founder.ProgressIn(Building(world));
        progress.Work = int.MaxValue / 2;
        progress.Mastered = true;
        progress.MasteredHere = false;

        Think(world);

        Assert.False(world.CobbleKnown);
    }

    /// <summary>
    /// ⭐ Unwritten, it goes with its last carrier: the lost line names them, cobble is refused again, and the cobbles laid
    /// stay (§2.7: <i>"the node re-locks"</i>).
    /// </summary>
    [Fact]
    public void UnwrittenItIsLostWithTheLastCarrierAndTheLaidCobblesStay()
    {
        var sink = new InMemoryLogSink();
        SimWorld world = ALoop(sink).World;
        Villager master = AHomeGrownMasterBuilder(world);
        Think(world);
        GridPos laid = world.Map.FoundingSite;
        world.Paths.Pave(laid, PathWear.Cobble);

        master.Alive = false;
        Think(world);

        Assert.Equal(KnowledgeState.Unknown, world.KnowledgeStates[SettingCobbles(world)]);
        Assert.False(world.CobbleKnown);
        Assert.False(world.IsUnlocked(BuildingKind.CobbledRoad));
        Assert.Contains($"Nobody can set cobbles now. {master.Name} was the last", Said(sink), StringComparison.Ordinal);
        Assert.Equal(PathWear.Cobble, world.Paths.PavedAt(laid));
    }

    /// <summary>
    /// ⭐⭐ Joe's question — <i>"is there a way for a village to know/remember cobblestone permanently?"</i> — answered: once a
    /// library has it written down, no funeral takes it.
    /// </summary>
    [Fact]
    public void OnceALibraryHasItWrittenNoFuneralTakesIt()
    {
        SimWorld world = ALoop(new InMemoryLogSink()).World;
        Library library = ALibrary(world);
        Villager master = AHomeGrownMasterBuilder(world);
        Think(world);
        Assert.Equal(KnowledgeState.Established, world.KnowledgeStates[SettingCobbles(world)]);
        Assert.True(library.Holds(SettingCobbles(world)));

        master.Alive = false;
        Think(world);

        Assert.Equal(KnowledgeState.Established, world.KnowledgeStates[SettingCobbles(world)]);
        Assert.True(world.CobbleKnown);
        Assert.True(world.IsUnlocked(BuildingKind.CobbledRoad));
    }

    /// <summary>A record is a building: pull the last library holding it down with nobody carrying it, and it is gone.</summary>
    [Fact]
    public void PullingDownTheLastLibraryWithNobodyCarryingItLosesIt()
    {
        SimWorld world = ALoop(new InMemoryLogSink()).World;
        Library library = ALibrary(world);
        Villager master = AHomeGrownMasterBuilder(world);
        Think(world);
        master.Alive = false;
        Think(world);
        Assert.True(world.CobbleKnown);

        world.Demolish(library);
        Think(world);

        Assert.False(world.CobbleKnown);
    }

    // ---------------------------------------------------------------
    //  The two Lore nodes (§11.4–§11.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ <i>Gravel roads</i> hangs from the quarry, in the building lane beside the cobbles, and is known while a quarry stands — and goes back when it is pulled down, the
    /// first node whose known can go back.
    /// </summary>
    [Fact]
    public void GravelRoadsIsKnownWhileAQuarryStandsAndGoesBackWithIt()
    {
        SimWorld world = ALoop(new InMemoryLogSink()).World;
        TechNodeRow gravel = Node(world, "gravel-roads");
        Assert.Equal(BuildingKind.GravelRoad, gravel.Unlocks);
        Assert.Contains("quarry", gravel.Requires);
        Assert.Equal("building", TechTree.TrunkOf(world.Config.TechNodeRows, gravel));
        Assert.NotEqual(TechState.Known, TechTree.StateOf(world, gravel).State);

        Workplace quarry = QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        Assert.Equal(TechState.Known, TechTree.StateOf(world, gravel).State);
        Assert.Contains("while a quarry stands", TechTree.HoldingOf(world, gravel), StringComparison.Ordinal);

        world.Demolish(quarry);
        Assert.NotEqual(TechState.Known, TechTree.StateOf(world, gravel).State);
        Assert.Equal("No quarry stands.", TechTree.HoldingOf(world, gravel));
    }

    /// <summary>
    /// ⭐ <i>Cobbled roads</i>, in the building lane, says who holds it: the master by name while it lives only in people (and
    /// that it is held only in people, so the chip is ticked in the warning ink); the library once written; and who it went
    /// with when it is lost.
    /// </summary>
    [Fact]
    public void CobbledRoadsSaysWhoHoldsItWrittenOrLost()
    {
        SimWorld world = ALoop(new InMemoryLogSink()).World;
        TechNodeRow cobble = Node(world, "cobbled-roads");
        Assert.Equal(BuildingKind.CobbledRoad, cobble.Unlocks);
        Assert.Equal("building", TechTree.TrunkOf(world.Config.TechNodeRows, cobble));

        Villager master = AHomeGrownMasterBuilder(world);
        Think(world);
        Assert.Equal(TechState.Known, TechTree.StateOf(world, cobble).State);
        Assert.True(TechTree.HeldOnlyInPeople(world, cobble));
        string held = TechTree.HoldingOf(world, cobble)!;
        _output.WriteLine(held);
        Assert.Equal($"Known to {master.Name} — written down nowhere, so it goes with them.", held);

        master.Alive = false;
        Think(world);
        Assert.NotEqual(TechState.Known, TechTree.StateOf(world, cobble).State);
        Assert.NotEqual(TechState.Fogged, TechTree.StateOf(world, cobble).State);
        string lost = TechTree.HoldingOf(world, cobble)!;
        _output.WriteLine(lost);
        Assert.StartsWith($"Lost with {master.Name}. A master builder can work it out again", lost, StringComparison.Ordinal);

        Library library = ALibrary(world);
        Villager second = AHomeGrownMasterBuilder(world, master);
        Think(world);
        Assert.False(TechTree.HeldOnlyInPeople(world, cobble));
        Assert.Equal($"Known — written down at {library.Name}. The village keeps it.", TechTree.HoldingOf(world, cobble));
        Assert.NotEqual(master.Id, second.Id);
    }

    /// <summary>
    /// Before anybody knows it, the bar is the nearest living builder not yet a master — their work toward mastery — and the
    /// words name them with their years at the trade.
    /// </summary>
    [Fact]
    public void BeforeItIsKnownTheBarIsTheNearestBuilder()
    {
        SimWorld world = ALoop(new InMemoryLogSink()).World;
        TechNodeRow cobble = Node(world, "cobbled-roads");
        SkillRow building = world.Config.Skills.Single(s => s.GrownBy == JobKind.Builder);
        foreach (Villager v in world.Villagers)
        {
            if (v.FindProgressIn(building.Id) is { } founding)
            {
                founding.Ticks = 0;
                founding.Work = 0;
                founding.Mastered = false;
            }
        }

        List<Villager> living = world.Villagers.Where(v => v.Alive).ToList();
        Villager nearer = living[0];
        Villager further = living[1];
        int ticksPerYear = world.Config.TicksPerYear;
        SkillProgress a = nearer.ProgressIn(building.Id);
        a.Ticks = 12 * ticksPerYear;
        a.Work = world.Config.MasteryWorkFor(building) / 2;
        SkillProgress b = further.ProgressIn(building.Id);
        b.Ticks = 15 * ticksPerYear;
        b.Work = world.Config.MasteryWorkFor(building) / 4;

        // A master who learned it before the founding is no one's nearest: he cannot work it out here (D227).
        Villager founder = living[2];
        SkillProgress m = founder.ProgressIn(building.Id);
        m.Ticks = 30 * ticksPerYear;
        m.Work = world.Config.MasteryWorkFor(building);
        m.Mastered = true;
        m.MasteredHere = false;

        (TechState state, int progress, int of) = TechTree.StateOf(world, cobble);
        Assert.Equal(TechState.InSight, state);
        Assert.Equal(world.Config.MasteryWorkFor(building) / 2, progress);
        Assert.Equal(world.Config.MasteryWorkFor(building), of);
        Assert.Equal($"The nearest: {nearer.Name}, 12 years as a builder.", TechTree.HoldingOf(world, cobble));
    }

    // ---------------------------------------------------------------
    //  The data (§11.6)
    // ---------------------------------------------------------------

    /// <summary>
    /// Two techniques may not unlock one building. A catalogue with no technique for the cobbles — the tests that switch every
    /// technique off — loads, and then nobody can set them: the node is never known and the brush is refused.
    /// </summary>
    [Fact]
    public void TheNewColumnIsValidated()
    {
        SimConfig shipped = VillageFixtures.Village;
        var twice = shipped.Techniques.Select(t => t.Id == 0 ? t with { Unlocks = BuildingKind.CobbledRoad } : t).ToList();
        SimConfigException both = Assert.Throws<SimConfigException>(() => (shipped with { Techniques = twice }).Validate());
        _output.WriteLine(both.Message);
        Assert.Contains("unlock", both.Message, StringComparison.Ordinal);

        SimConfig none = shipped with { Techniques = Array.Empty<TechniqueRow>() };
        none.Validate();
        SimWorld world = SimFactory.CreatePhase0(none, new InMemoryLogSink()).World;
        AHomeGrownMasterBuilder(world);
        Think(world);
        Assert.False(world.CobbleKnown);
        Assert.Equal(TechState.Fogged, TechTree.StateOf(world, Node(world, "cobbled-roads")).State);
        Assert.Null(TechTree.HoldingOf(world, Node(world, "cobbled-roads")));
    }
}

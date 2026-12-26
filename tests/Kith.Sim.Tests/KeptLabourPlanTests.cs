using System.Reflection;
using System.Text.RegularExpressions;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The labour plan made once for the screen (D1403, `specs/labour-plan-once.md`): it is the fresh plan after every kind of change,
/// it is not made for each building or each frame, no way of changing the village is forgotten, and the sim never reads it.
/// </summary>
public sealed class KeptLabourPlanTests
{
    private readonly ITestOutputHelper _output;

    public KeptLabourPlanTests(ITestOutputHelper output) => _output = output;

    // ---- the pose ---------------------------------------------------------

    /// <summary>A paused village as the game ships it, with one of most workplaces standing and nobody posted to the new ones.</summary>
    private static SimLoop APausedVillage()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        world.WorkshopLearned = world.SmokehouseLearned = world.BarleyLearned = true;
        world.LeatherEverHeld = Math.Max(world.LeatherEverHeld, world.Config.TailorUnlockLeather);
        foreach (BuildingKind kind in new[] { BuildingKind.Workshop, BuildingKind.Smokehouse, BuildingKind.Brewery, BuildingKind.Bakery, BuildingKind.TailorShop })
        {
            FoodChainTests.RaiseA(world, kind);
        }

        ToolsTests.RaiseASmithy(world);
        HerdTests.RaiseABarn(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, reach: 2);
        return loop;
    }

    private static Workplace The(SimWorld world, JobKind kind) => world.Workplaces.First(w => w.Kind == kind && !w.IsSite);

    private static StoreBuilding Warehouse(SimWorld world) => world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse);

    /// <summary>A tile near the middle where this may be marked.</summary>
    private static GridPos RoomFor(SimWorld world, BuildingKind kind)
    {
        GridPos middle = world.Map.FoundingSite;
        return (from radius in Enumerable.Range(2, 30)
                from dy in Enumerable.Range(-radius, (2 * radius) + 1)
                from dx in Enumerable.Range(-radius, (2 * radius) + 1)
                let at = new GridPos(middle.X + dx, middle.Y + dy)
                where world.CanBuildAt(kind, at).Allowed
                select at).First();
    }

    private static GridPos TileOf(SimWorld world, Func<GridPos, bool> wanted) =>
        Enumerable.Range(0, world.Map.Tiles.Count).Select(world.Zones.PositionOf).First(wanted);

    // ---- what is compared -------------------------------------------------

    /// <summary>Every number of a plan, in words: two arrays of the same numbers are not equal to a record.</summary>
    private static string Written(LabourQuota plan) =>
        $"{plan.Hands} hands, {plan.Mouths} mouths, {plan.ForagersToFeedEveryone} to feed, {plan.StallKeepers} at stalls: "
        + string.Join(' ', Enumerable.Range(0, plan.Slots).Select(k => $"{(JobKind)k}={plan.For((JobKind)k)}/{plan.Needed((JobKind)k)}"));

    /// <summary>All the map and the cards say about why a building stands idle.</summary>
    private static string Said(SimWorld world, KeptLabourPlan? kept) => string.Join('\n', world.Workplaces.Select(w =>
        $"{w.Id} {world.IdleReasonOf(w, kept)} | {world.IdleNote(w, kept)} | {world.NobodyPostedNote(w, kept)}"));

    private static void TheKeptPlanIsTheFreshOne(SimWorld world, string when)
    {
        string kept = Written(world.KeptPlan.Now()), said = Said(world, world.KeptPlan);
        Assert.True(Written(LabourQuota.For(world)) == kept, $"{when}: the kept plan reads\n{kept}\nand a fresh one\n{Written(LabourQuota.For(world))}");
        Assert.True(Said(world, null) == said, $"{when}: the kept plan says\n{said}\nand a fresh one\n{Said(world, null)}");
    }

    // ---- 1. right after every kind of change ------------------------------

    /// <summary>
    /// One thing the player does while the game is paused. <paramref name="Moves"/>: whether it must change the plan or a sentence here, so
    /// the case cannot pass by changing nothing.
    /// </summary>
    private sealed record Hand(string Name, Action<SimWorld> Does, bool Moves = false, Action<SimWorld>? Before = null);

    private static readonly Hand[] Hands =
    {
        // Numbers and people.
        new("a trade's number", w => Assert.True(w.SetJobLimit(JobKind.Builder, 0).Allowed), Before: w => w.SetJobLimit(JobKind.Builder, 2)),
        new("a trade's number, written straight in", w => Assert.True(w.JobLimits.Set(JobKind.Woodcutter, 7)), Moves: true, Before: w => w.JobLimits.Set(JobKind.Woodcutter, 0)),
        new("the trades' numbers copied over from another set", w => new JobLimits().CopyTo(w.JobLimits), Moves: true, Before: w => w.JobLimits.Set(JobKind.Woodcutter, 0)),
        new("the goods' limits copied over from another set", w => new StockLimits(w.GoodsCatalog.Count).CopyTo(w.StockLimits)),
        new("a good's limit", w => w.SetStockLimit(Goods.Firewood, 0), Moves: true, Before: w => { w.SetStockLimit(Goods.Firewood, null); Empty(w, Goods.Firewood); }),
        new("a good's limit, written straight in", w => Assert.True(w.StockLimits.Set(Goods.Logs, 0)), Moves: true, Before: w => { w.StockLimits.Set(Goods.Logs, null); Empty(w, Goods.Logs); Empty(w, Goods.Firewood); }),
        new("a building's own number", w => w.SetStaffing(The(w, JobKind.Smoker), 0), Moves: true, Before: w => w.JobLimits.Set(JobKind.Smoker, 1)),
        new("a person kept on a trade", w => w.SetPinnedTrade(w.Villagers.First(v => v.Alive && v.CanWork), JobKind.Smoker), Moves: true),

        // What a building makes or does.
        new("what the smithy forges", w => w.SetForgeGood(The(w, JobKind.Smith), Goods.IronTools)),
        new("what the workshop makes", w => w.SetMakeGood(The(w, JobKind.Carpenter), Goods.Handcart)),
        new("what the brewery brews", w => w.SetBrews(The(w, JobKind.Brewer), Goods.Ale)),
        new("what the smokehouse smokes", w => w.SetSmokes(The(w, JobKind.Smoker), Goods.Fish)),
        new("which coat the tailor sews", w => w.SetSewsCoat(The(w, JobKind.Tailor), Goods.Clothing)),
        new("what the farm grows", w => w.SetGrows(The(w, JobKind.Farmer), 1)),
        new("which beast the barn keeps", w => w.SetHerdKind(The(w, JobKind.Herdsman), 0)),
        new("a forester told to plant only", w => w.SetWorkMode(The(w, JobKind.Forester), WorkMode.PlantOnly)),

        // Stores.
        new("a store closed", w => w.SetStocking(Warehouse(w), Stocking.Closed)),
        new("a good a store no longer takes", w => w.SetStoreAccepts(Warehouse(w), Goods.Firewood, false)),
        new("a load a store gives away", w => w.Demolish(Warehouse(w)), Moves: true, Before: w => { w.SetStockLimit(Goods.Firewood, null); Fill(w, Goods.Firewood); }),

        // Building, moving and pulling down.
        new("a building marked", w => Assert.True(w.Mark(BuildingKind.Well, RoomFor(w, BuildingKind.Well)).Allowed), Moves: true, Before: ABuildersHut),
        new("a building called off", w => w.CancelConstruction(w.BuildQueue()[0]), Moves: true, Before: w => { ABuildersHut(w); w.Mark(BuildingKind.Well, RoomFor(w, BuildingKind.Well)); }),
        new("the build queue put in another order", w => Assert.True(w.MoveInBuildQueue(w.BuildQueue()[0], 1)), Before: w =>
        {
            w.Mark(BuildingKind.Well, RoomFor(w, BuildingKind.Well));
            w.Mark(BuildingKind.Warehouse, RoomFor(w, BuildingKind.Warehouse));
        }),
        new("a building to come down", w => Assert.True(w.MarkDemolition(The(w, JobKind.Brewer).Tile).Allowed), Moves: true, Before: ABuildersHut),
        new("one let stand after all", w => Assert.True(w.CancelDemolition(The(w, JobKind.Brewer).Tile)), Moves: true, Before: w => { ABuildersHut(w); w.MarkDemolition(The(w, JobKind.Brewer).Tile); }),
        new("a building to be moved", w => Assert.True(w.MarkRelocation(The(w, JobKind.Smoker).Tile, RoomFor(w, BuildingKind.Smokehouse)).Allowed), Moves: true, Before: ABuildersHut),
        new("a building gone at once", w => w.Demolish(The(w, JobKind.Smoker)), Moves: true),

        // Ground.
        new("ground given to a building", w =>
        {
            Workplace farm = The(w, JobKind.Farmer);
            Assert.True(w.PaintWorkGround(farm, TileOf(w, t => w.Zones.WorkGroundOwner(t) == 0 && w.CanPaintWorkGround(farm, t).Allowed)).Allowed);
        }),
        new("ground taken back", w =>
        {
            Workplace farm = The(w, JobKind.Farmer);
            foreach (int index in w.Zones.WorkGroundOf(farm.Id).ToArray())
            {
                w.EraseWorkGround(farm, w.Zones.PositionOf(index));
            }
        }, Moves: true, Before: w => FarmFixtures.GiveItGround(w, The(w, JobKind.Farmer), reach: 4)),
        new("home ground painted", w => Assert.True(w.PaintResidential(TileOf(w, t => !w.Zones.IsResidential(t) && w.CanPaintResidential(t).Allowed)).Allowed)),
        new("a wood marked to be felled", w => Assert.True(w.PaintHarvest(TileOf(w, t => w.CanPaintHarvest(t).Allowed)).Allowed)),
        new("a tile's ground", w => Assert.True(w.SetTerrain(TileOf(w, t => w.Map.TerrainAt(t) == Terrain.Forest), Terrain.Grass))),
    };

    public static IEnumerable<object[]> HandNames() => Hands.Select(h => new object[] { h.Name });

    private static void Empty(SimWorld world, Goods goods)
    {
        foreach (Stockpile pile in world.StoreBuildings.Select(s => s.Store).Concat(world.Households.Select(h => h.Stockpile)))
        {
            pile.TakeAll(goods);
        }
    }

    private static void Fill(SimWorld world, Goods goods)
    {
        Empty(world, goods);
        Assert.True(Warehouse(world).Store.Add(goods, 400) > 0);
    }

    private static void ABuildersHut(SimWorld world)
    {
        if (!world.Workplaces.Any(w => w.Kind == JobKind.Builder && !w.IsSite))
        {
            FoodChainTests.RaiseA(world, BuildingKind.BuilderHut);
        }

        world.JobLimits.Set(JobKind.Builder, null);
    }

    /// <summary>⭐ Paused, one thing done by hand: the map and the cards say at once what a fresh plan would.</summary>
    [Theory]
    [MemberData(nameof(HandNames))]
    public void AChangeMadeWhilePausedIsSeenAtOnce(string name)
    {
        Hand hand = Hands.Single(h => h.Name == name);
        SimWorld world = APausedVillage().World;
        hand.Before?.Invoke(world);
        ulong tick = world.Tick;

        // Asked and kept before the hand moves, as a paused map has been.
        string plan = Written(world.KeptPlan.Now()), said = Said(world, world.KeptPlan);
        int made = world.LabourPlansMade;
        world.KeptPlan.Now();
        Assert.True(made == world.LabourPlansMade, "the premise: the plan is kept while nothing changes");

        hand.Does(world);
        Assert.Equal(tick, world.Tick);

        made = world.LabourPlansMade;
        world.KeptPlan.Now();
        Assert.True(world.LabourPlansMade == made + 1, $"after {name} the kept plan was not made again");
        bool moved = Written(LabourQuota.For(world)) != plan || Said(world, null) != said;
        _output.WriteLine($"{name}: {(moved ? "the plan or a sentence moved" : "nothing moved here")}");
        Assert.True(moved || !hand.Moves, $"the premise: {name} was meant to change the plan here, and changed nothing");
        TheKeptPlanIsTheFreshOne(world, name);
    }

    /// <summary>The village left to itself: the kept plan, asked before every tick, is the fresh one after it, all through a year.</summary>
    [Fact]
    public void AsTheVillageRunsTheKeptPlanIsTheFreshOne()
    {
        SimLoop loop = APausedVillage();
        SimWorld world = loop.World;
        int ticks = 4 * world.Config.TicksPerSeason, moved = 0;
        string before = Written(world.KeptPlan.Now());
        for (int i = 0; i < ticks; i++)
        {
            loop.StepOnce();
            TheKeptPlanIsTheFreshOne(world, $"tick {world.Tick}");
            string now = Written(world.KeptPlan.Now());
            moved += now == before ? 0 : 1;
            before = now;
        }

        _output.WriteLine($"{ticks} ticks, the plan different after {moved}");
        Assert.True(moved >= 4, $"the premise: the plan moved as the village ran ({moved} of {ticks})");
    }

    /// <summary>A tick that throws half-runs and leaves the clock where it was: what it did is seen, though the tick's number is the same.</summary>
    [Fact]
    public void AHalfRunTickIsSeen()
    {
        SimWorld world = APausedVillage().World;
        world.KeptPlan.Now();
        var loop = new SimLoop(world, new ISimSystem[] { new Breaks() });
        ulong tick = world.Tick;
        int made = world.LabourPlansMade;
        Assert.Throws<SimSystemException>(loop.StepOnce);
        Assert.Equal(tick, world.Tick);
        world.KeptPlan.Now();
        Assert.Equal(made + 1, world.LabourPlansMade);
        TheKeptPlanIsTheFreshOne(world, "after a tick that threw");
    }

    private sealed class Breaks : ISimSystem
    {
        public string Name => "breaks";

        public void Execute(SimWorld world)
        {
            world.Workplaces.Remove(The(world, JobKind.Smoker));
            throw new InvalidOperationException("half way");
        }
    }

    // ---- 2. the count -----------------------------------------------------

    /// <summary>⭐ Sixty frames of a paused village with a dozen buildings nobody works in: one plan, where each used to make its own every frame.</summary>
    [Fact]
    public void AVillageOfEmptyWorkplacesMakesOnePlanNotOneABuildingAFrame()
    {
        SimLoop loop = APausedVillage();
        SimWorld world = loop.World;
        foreach (Workplace place in world.Workplaces)
        {
            place.WorkerIds.Clear();
        }

        int empty = world.Workplaces.Count(w => !w.IsSite && w.WorkerIds.Count == 0);
        Assert.True(empty >= 12, $"the premise: a dozen stand empty ({empty})");

        int before = world.LabourPlansMade;
        world.IdleReasonOf(The(world, JobKind.Smoker));
        world.IdleReasonOf(The(world, JobKind.Smith));
        Assert.True(world.LabourPlansMade == before + 2, "the premise: asked without the kept plan, each building makes one");

        Assert.Equal(1, PlansOver(60));
        loop.StepOnce();
        foreach (Workplace place in world.Workplaces)
        {
            place.WorkerIds.Clear();
        }

        Assert.Equal(1, PlansOver(60));

        // And with more asked for than there are, where a card asks twice more to say whose fault it is.
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.JobLimits.Set(kind, 2);
        }

        Assert.Contains("your numbers ask for more people than there are", Said(world, null), StringComparison.Ordinal);
        Assert.Equal(1, PlansOver(60));

        int PlansOver(int frames)
        {
            int were = world.LabourPlansMade;
            for (int frame = 0; frame < frames; frame++)
            {
                Said(world, world.KeptPlan);
            }

            return world.LabourPlansMade - were;
        }
    }

    // ---- 3. no door forgotten ---------------------------------------------

    /// <summary>What the player can do that changes nothing the plan reads, and why.</summary>
    private static readonly Dictionary<string, string> LeavesThePlanAlone = new()
    {
        ["Rename"] = "a building's name: the plan has none in it, and the sentences read it fresh",
        ["ChooseTheSong"] = "a tune quickens a trade's work; the plan is reckoned on the plainest hand",
        ["SilenceMoment"] = "which panels come up",
        ["Narrate"] = "a line in the log",
        ["Log"] = "a line in the log",
        ["PaintPaving"] = "stakes on a path: the builders raise the site in a tick",
    };

    /// <summary>Doors that every change goes through a counted thing: the sets of numbers, the painted zones, the ground.</summary>
    private static readonly Dictionary<string, string> CountedByWhatTheyChange = new()
    {
        ["SetJobLimit"] = "JobLimits.Set(",
        ["SetStockLimit"] = "StockLimits.Set(",
        ["PaintResidential"] = "Zones.SetResidential(",
        ["EraseResidential"] = "Zones.SetResidential(",
        ["PaintHarvest"] = "Zones.SetHarvest(",
        ["EraseHarvest"] = "Zones.SetHarvest(",
        ["PaintDestroy"] = "Zones.SetDestroy(",
        ["EraseDestroy"] = "Zones.SetDestroy(",
        ["PaintWorkGround"] = "Zones.SetWorkGround(",
        ["EraseWorkGround"] = "Zones.SetWorkGround(",
        ["SetTerrain"] = "_terrainGeneration++",
    };

    /// <summary>A name that asks: everything else that could be an answer or an act is taken for an act.</summary>
    private static readonly Regex Asks = new(
        "^(Is|Has|Find|HouseKept|NameOn|Can|Knows|Kept|Known|May|Carries|Crop|Footprint|Ground|Hearth|Laid|Limit|On[A-Z]|Rests|Shear|Stands|The[A-Z]|Town|Wool|Buffer|Say|Why|What|Who|Which|Homes|Any|Over)"
        + "|(Note|At|For|Of|In|To|From|With|Brings|Here|Name|Line|Words|Heading|Called)$");

    private static string Folder(string project) => Path.Combine(ShippedConfig.RepoRoot(), "src", project);

    private static IEnumerable<(string Name, string Text)> SourceOf(string project) =>
        Directory.EnumerateFiles(Folder(project), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin|\.godot)[\\/]"))
            .Select(f => (Path.GetFileName(f), WithoutComments(File.ReadAllText(f))));

    private static string WithoutComments(string text) => Regex.Replace(text, @"^\s*//.*$", string.Empty, RegexOptions.Multiline);

    /// <summary>
    /// ⛔ Every method the game's screen calls on the village that could change it moves a counter the kept plan watches, or is on the short
    /// list above with its reason. A new one is red until it is one or the other.
    /// </summary>
    [Fact]
    public void NoDoorIsForgotten()
    {
        string view = string.Join('\n', SourceOf("Kith.Game").Select(f => f.Text));
        string sim = string.Join('\n', SourceOf("Kith.Sim").Where(f => f.Name.StartsWith("SimWorld", StringComparison.Ordinal)).Select(f => f.Text));
        var couldAct = new[] { typeof(void), typeof(PlacementVerdict), typeof(bool), typeof(string), typeof(Household) };
        string[] doors = typeof(SimWorld).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && couldAct.Contains(m.ReturnType))
            .Where(m => m.ReturnType == typeof(void) || !Asks.IsMatch(m.Name))
            .Select(m => m.Name).Distinct()
            .Where(n => Regex.IsMatch(view, $@"\.{n}\("))
            .Order(StringComparer.Ordinal).ToArray();

        var forgotten = new List<string>();
        int bodies = 0;
        foreach (string door in doors.Where(d => !LeavesThePlanAlone.ContainsKey(d)))
        {
            string counts = CountedByWhatTheyChange.GetValueOrDefault(door, "ChangedOutsideTheTick();");
            foreach (Match at in Regex.Matches(sim, $@"^    public (?!static)[^\n=(]*\b{door}\((?:[^()]|\([^()]*\))*\)\s*(?<rest>=>[^;]*;|\{{.*?^    \}})", RegexOptions.Multiline | RegexOptions.Singleline))
            {
                bodies++;
                string body = at.Groups["rest"].Value;
                bool handsOn = body.StartsWith("=>", StringComparison.Ordinal) && body.Contains($"{door}(", StringComparison.Ordinal);
                if (!handsOn && !body.Contains(counts, StringComparison.Ordinal))
                {
                    forgotten.Add($"{door} ({at.Value.Split('\n')[0].Trim()})");
                }
            }
        }

        _output.WriteLine($"{doors.Length} doors, {bodies} methods read: {string.Join(' ', doors)}");
        Assert.True(doors.Length >= 45 && bodies >= doors.Length, $"the premise: the doors were read ({doors.Length}, {bodies} methods)");
        Assert.True(LeavesThePlanAlone.Keys.Concat(CountedByWhatTheyChange.Keys).All(doors.Contains), "a name on a list here is no longer a door");
        Assert.True(forgotten.Count == 0, $"changes the village and tells no counter (`KeptLabourPlan`), so a paused badge could be wrong: {string.Join("; ", forgotten)}");
    }

    /// <summary>⛔ The village's own switches, which the screen flips with no method between: these three, and the plan reads none of them.</summary>
    [Fact]
    public void TheSwitchesTheScreenFlipsAreNotInThePlan()
    {
        string[] flipped = SourceOf("Kith.Game").SelectMany(f => Regex.Matches(f.Text, @"_loop\.World\.(\w+) [-+?|&]*= ").Select(m => m.Groups[1].Value))
            .Distinct().Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "LettersEnabled", "NomadsEnabled", "VillageSharesOutWork" }, flipped);

        SimWorld world = APausedVillage().World;
        world.KeptPlan.Now();
        world.LettersEnabled = !world.LettersEnabled;
        world.NomadsEnabled = !world.NomadsEnabled;
        world.VillageSharesOutWork = !world.VillageSharesOutWork;
        TheKeptPlanIsTheFreshOne(world, "the three switches flipped");
    }

    // ---- 4. nobody takes the wrong one ------------------------------------

    /// <summary>⛔ The map and the panels never make a plan of their own, nor ask for a sentence without handing the kept one over.</summary>
    [Fact]
    public void TheScreenNeverMakesAPlanOfItsOwn()
    {
        var wrong = new List<string>();
        int asked = 0;
        foreach ((string name, string text) in SourceOf("Kith.Game").Where(f => !f.Name.Contains("Probe", StringComparison.Ordinal)))
        {
            if (Regex.IsMatch(text, @"LabourQuota\.(For|MakesDo|WhyTheVillageWantsNone)\("))
            {
                wrong.Add($"{name} makes a plan");
            }

            foreach (Match call in Regex.Matches(text, @"\.(IdleNote|IdleReasonOf|NobodyPostedNote)\((?<with>(?:[^()]|\([^()]*\))*)\)"))
            {
                asked++;
                if (!call.Groups["with"].Value.Contains("KeptPlan", StringComparison.Ordinal))
                {
                    wrong.Add($"{name}: {call.Value}");
                }
            }
        }

        Assert.True(asked >= 7, $"the premise: the askings were read ({asked})");
        Assert.True(wrong.Count == 0, $"a whole plan a frame for each of: {string.Join("; ", wrong)}");
    }

    /// <summary>⛔ The village's own reckoning never takes the plan kept for the screen, and nor does the hash or a save.</summary>
    [Fact]
    public void TheVillageNeverReadsTheKeptPlan()
    {
        string[] declared = { "KeptLabourPlan.cs", "SimWorld.KeptPlan.cs" };
        string[] readers = SourceOf("Kith.Sim").Where(f => !declared.Contains(f.Name) && Regex.IsMatch(f.Text, @"\bKeptPlan\b|\bLabourPlansMade\b(?!\+\+)|\bChangesOutsideTheTick\b"))
            .Select(f => f.Name).ToArray();
        Assert.True(readers.Length == 0, $"read by {string.Join(", ", readers)}");
    }

    /// <summary>⭐ Looking changes nothing: the same village watched every tick and never watched is the same village.</summary>
    [Fact]
    public void AVillageWatchedIsTheVillageUnwatched()
    {
        SimLoop watched = APausedVillage(), alone = APausedVillage();
        for (int i = 0; i < 400; i++)
        {
            Said(watched.World, watched.World.KeptPlan);
            watched.StepOnce();
            alone.StepOnce();
            Assert.Equal(StateHash.Compute(alone.World), StateHash.Compute(watched.World));
        }
    }
}

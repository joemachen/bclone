using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W6 piece 2, steps 2–3 (`specs/health.md §6.2–6.3`, D954): herbs and the remedy, kept at the hut; the herbalist's hut, learned
/// at the first illness, 2×2, one herbalist wanted all year and never stood down; the herbalist's year — herbs home, a remedy while
/// there are herbs and room, herbs gathered spring to autumn in the ring, a laborer between.
/// </summary>
public sealed class HerbalistTests
{
    /// <summary>The fixture village with the shipped fever on (the fixture keeps it off, D955).</summary>
    private static SimConfig Config => VillageFixtures.Village with { FeverDays = 10 };

    private static SimLoop Founded(SimConfig? config = null) => SimFactory.CreatePhase0(config ?? Config, new InMemoryLogSink());

    /// <summary>A herbalist's hut raised outright beside the founding, the village having known herbalism since Year 1.</summary>
    internal static Workplace RaiseAHut(SimWorld world)
    {
        world.FirstIllnessTick ??= 0UL;
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);

        // Its seat taken by a pinned hand — a founding has none to spare, so the labour pass would take the seat back (the
        // groundskeeper's pose, `CemeteryTests.Keep`).
        world.VillageSharesOutWork = false;
        Villager hand = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(hand.Id);
        }

        hut.WorkerIds.Add(hand.Id);
        hand.WorkplaceId = hut.Id;
        hand.PinnedTrade = JobKind.Herbalist;
        return hut;
    }

    /// <summary>A world posed at the first tick of <paramref name="season"/> (0 spring … 3 winter).</summary>
    private static void At(SimWorld world, int season) =>
        world.Tick = (ulong)world.Config.TicksPerDay * (ulong)world.Config.DaysPerSeason * (ulong)season;

    // ---------------------------------------------------------------
    //  Step 2 — herbs and the remedy
    // ---------------------------------------------------------------

    /// <summary>⭐ Herbs and remedy are goods, not food, and kept at the hut: no store building takes either.</summary>
    [Fact]
    public void HerbsAndTheRemedyAreKeptAtTheHut()
    {
        SimWorld world = Founded().World;
        foreach (Goods g in new[] { Goods.Herbs, Goods.Remedy })
        {
            GoodRow row = world.GoodsCatalog[g];
            Assert.Equal(new[] { StoreKind.Hut }, row.StoredBy);
            Assert.DoesNotContain(g, world.GoodsCatalog.EdibleGoods);
            Assert.All(world.StoreBuildings, s => Assert.False(s.Accepts(g), $"{s.Name} would take {row.Name}"));
        }

        Assert.Equal(("herbs", "remedy"), (world.GoodsCatalog.NameOf(Goods.Herbs), world.GoodsCatalog.NameOf(Goods.Remedy)));
    }

    /// <summary>The remedy is made on W1's batch row: two herbs in, one remedy out, no firing, both kept at the hut.</summary>
    [Fact]
    public void TheRemedyIsMadeOnTheBatchRowKeptAtTheHut()
    {
        SimWorld world = Founded(ShippedConfig.Load()).World;
        BatchRow row = Assert.Single(world.Batches.Rows, r => r.Trade == JobKind.Herbalist);
        Assert.True(row.KeptAtTheHut);
        Assert.Equal((Goods.Herbs, 2, Goods.Remedy, 1, 0), (row.Input, row.InputPerBatch, row.Output, row.OutputPerBatch, row.Firing));
        Assert.Equal((BatchHands.EverySeatAllYear, false), (row.Hands, row.StandsDownInFamine));
    }

    /// <summary>Joe's numbers ship (D954): the hut 20 logs and 5 stone, 2×2, one seat; 4 herbs a gather, 2 a remedy; 10 and 20.</summary>
    [Fact]
    public void JoesNumbersShip()
    {
        SimConfig c = ShippedConfig.Load();
        BuildingRow hut = Founded(c).World.BuildingsCatalog[BuildingKind.HerbalistsHut]!;
        Assert.Equal((2, 2, 1), (hut.ExtentWidth, hut.ExtentHeight, hut.Seats));
        Assert.Equal((20, 5), (c.HerbalistsHutLogs, c.HerbalistsHutStone));
        Assert.Equal((4, 2), (c.HerbsPerGather, c.HerbsPerRemedy));
        Assert.Equal((20, 10), (c.StartingStockLimits["herbs"], c.StartingStockLimits["remedy"]));
    }

    // ---------------------------------------------------------------
    //  Step 3 — the hut, learned at the first illness
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The hut is learned at the village's first illness (Joe's call 5), with its moment, once — and with fever off it never is
    /// (nothing for it to answer).
    /// </summary>
    [Fact]
    public void TheHutIsLearnedAtTheFirstIllness()
    {
        SimWorld world = Founded().World;
        Assert.Equal(SimWorld.NobodyHasBeenIllYet, world.WhyNotYet(BuildingKind.HerbalistsHut));
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        world.GiveAFever(v[0]);
        Assert.Null(world.WhyNotYet(BuildingKind.HerbalistsHut));
        world.GiveAFever(v[1]);
        Assert.Single(world.Moments, m => m.Title == "The first illness");

        SimWorld off = Founded(Config with { FeverDays = 0 }).World;
        Villager a = off.Villagers.First(x => x.Alive);
        a.PlainSeasons = 12;
        off.SayTheyFellIll(a);
        Assert.Equal(SimWorld.NobodyHasBeenIllYet, off.WhyNotYet(BuildingKind.HerbalistsHut));
    }

    /// <summary>Herbs and remedy are known with the hut — the limits panel does not list them before.</summary>
    [Fact]
    public void HerbsAndTheRemedyAreKnownWithTheHut()
    {
        SimWorld world = Founded().World;
        Assert.False(world.KnowsOf(Goods.Herbs));
        Assert.False(world.KnowsOf(Goods.Remedy));
        world.FirstIllnessTick = 0;
        Assert.True(world.KnowsOf(Goods.Herbs));
        Assert.True(world.KnowsOf(Goods.Remedy));
    }

    /// <summary>
    /// ⭐ One herbalist a standing hut, all year — with no herbs and a full shelf, and ⛔ in a famine too (Joe's call 8: a need, not a
    /// comfort).
    /// </summary>
    [Fact]
    public void TheVillageWantsOneHerbalistAHutAllYearAndInAFamine()
    {
        SimWorld world = Founded().World;
        Assert.Equal(0, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));
        Workplace hut = RaiseAHut(world);
        Assert.Equal(1, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));
        hut.Store.Receive(Goods.Remedy, 50);
        Assert.Equal(1, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));

        // a famine: every granary emptied
        foreach (StoreBuilding s in world.StoreBuildings)
        {
            foreach (Goods g in world.GoodsCatalog.EdibleGoods)
            {
                s.Store.TryTake(g, s.Store[g]);
            }
        }

        Assert.True(LabourQuota.VillageIsShortOfFood(world));
        Assert.Equal(1, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));
    }

    // ---------------------------------------------------------------
    //  Step 3 — the herbalist's year
    // ---------------------------------------------------------------

    /// <summary>⭐ In spring the herbalist gathers herbs in the ring and puts them on the hut's shelf, and nobody carries them away.</summary>
    [Fact]
    public void AHerbalistGathersHerbsAndShelvesThemAtTheHut()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        Assert.True(world.HerbsAGatherAt(hut) > 0, "the hut's ring has no woods");
        bool gathering = false;
        for (int t = 0; t < world.Config.TicksPerDay * 20; t++)
        {
            loop.StepOnce();
            gathering |= world.Villagers.Any(x => x.State == VillagerState.GatheringHerbs);
        }

        Assert.True(gathering, "nobody was seen gathering herbs");
        Assert.True(hut.Store[Goods.Herbs] + hut.Store[Goods.Remedy] > 0, "nothing on the hut's shelf");
        Assert.All(world.StoreBuildings, s => Assert.Equal((0, 0), (s.Store[Goods.Herbs], s.Store[Goods.Remedy])));
    }

    /// <summary>⭐ With herbs on the shelf the herbalist makes remedies there — two herbs a remedy — onto the same shelf.</summary>
    [Fact]
    public void AHerbalistMakesRemediesFromTheShelfsHerbs()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Herbs, 10);
        for (int t = 0; t < world.Config.TicksPerDay * 30 && hut.Store[Goods.Remedy] < 5; t++)
        {
            loop.StepOnce();
        }

        Assert.Equal(5, hut.Store[Goods.Remedy]);
        Assert.Equal(0, world.InStores(Goods.Remedy));  // on the hut's shelf, nowhere else
    }

    /// <summary>The shelf stops at the player's limit, and says why; and with no herbs the hut says what a remedy wants.</summary>
    [Fact]
    public void TheShelfStopsAtTheLimitAndSaysWhy()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        world.StockLimits.Set(Goods.Remedy, 10);
        Assert.Equal($"Nothing to make — {hut.Name} holds 0 herbs, and a remedy takes 2.", world.WhyTheBatchWaits(hut));
        hut.Store.Receive(Goods.Herbs, 40);
        Assert.Null(world.WhyTheBatchWaits(hut));
        hut.Store.Receive(Goods.Remedy, world.StockLimits.For(Goods.Remedy)!.Value);
        Assert.StartsWith("Nothing to make — you asked the village to keep 10 remedy", world.WhyTheBatchWaits(hut), StringComparison.Ordinal);
    }

    /// <summary>
    /// In winter with nothing on the shelf to make and no herbs to gather, the herbalist helps out — a laborer between — and the
    /// card says why.
    /// </summary>
    [Fact]
    public void WithNothingToDoTheHerbalistHelpsOut()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        At(world, 3);
        for (int t = 0; t < world.Config.TicksPerDay * 3; t++)
        {
            loop.StepOnce();
        }

        Villager herbalist = Assert.Single(world.Villagers, x => x.Alive && x.WorkplaceId == hut.Id);
        Assert.Equal(BehaviorSystem.NothingForTheHerbalist, herbalist.WorkNote);
        Assert.NotEqual(VillagerState.GatheringHerbs, herbalist.State);
    }

    // ---------------------------------------------------------------
    //  Step 4 — tending the sick
    // ---------------------------------------------------------------

    /// <summary>A village with a hut, its herbalist pinned, a shelf of <paramref name="remedies"/>, in a winter a year after its first illness.</summary>
    private static (SimLoop Loop, Workplace Hut, Villager Herbalist) Kept(int remedies, SimConfig? config = null)
    {
        SimLoop loop = Founded(config);
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Remedy, remedies);
        At(world, 7);
        world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;
        Villager herbalist = world.Villagers.Single(x => x.WorkplaceId == hut.Id);
        return (loop, hut, herbalist);
    }

    private static void StepDays(SimLoop loop, int days)
    {
        for (int t = 0; t < loop.World.Config.TicksPerDay * days; t++)
        {
            loop.StepOnce();
        }
    }

    /// <summary>
    /// ⭐ The herbalist takes a remedy from the shelf to a fevered patient's home and sits with them (Joe's call 6): tended, the
    /// fever is over well inside its ten days, and the log says who came.
    /// </summary>
    [Fact]
    public void AHerbalistTendsTheFeveredWithARemedy()
    {
        var log = new InMemoryLogSink();
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(3, Config with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0 });
        SimWorld world = loop.World;
        Villager ada = world.Villagers.First(x => x.Alive && x.Id != herbalist.Id);
        world.GiveAFever(ada);
        int days = 0;
        while (ada.TendedBy == 0 && days < 8)
        {
            StepDays(loop, 1);
            days++;
        }

        Assert.Equal(herbalist.Id, ada.TendedBy);
        Assert.True(world.IsTended(ada));
        Assert.Equal(2, hut.Store[Goods.Remedy]);
        int fevered = days;
        while (ada.FeverDay > 0 && fevered < 12)
        {
            StepDays(loop, 1);
            fevered++;
        }

        Assert.True(fevered < world.Config.FeverDays, $"tended on day {days}, and still fevered for {fevered} days");
        Assert.Equal(0, ada.TendedBy);
    }

    /// <summary>⭐ A tended patient never dies of it, weak or not, crisis or not; the untended one beside them may.</summary>
    [Fact]
    public void ATendedPatientNeverDiesOfIt()
    {
        SimWorld world = Founded(Config with { FeverKillOneIn = 1, FeverCrisisDay = 2, FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 }).World;
        At(world, 7);
        world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        foreach (Villager x in v.Take(2))
        {
            x.PlainSeasons = 12;
            x.PlainOn = FoodGroup.Forage;
            world.GiveAFever(x);
        }

        v[0].TendedBy = v[3].Id;
        world.Tick += (ulong)world.Config.TicksPerDay;
        new HealthSystem().Execute(world);
        Assert.True(v[0].Alive);
        Assert.False(v[1].Alive);
    }

    /// <summary>The weak are tended before the well, and with no remedy on the shelf nobody is.</summary>
    [Fact]
    public void TheWeakFirstAndNoRemedyNoTending()
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(1, Config with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 });
        SimWorld world = loop.World;
        Villager[] others = world.Villagers.Where(x => x.Alive && x.Id != herbalist.Id).ToArray();
        Villager well = others[0], weak = others[1];
        weak.PlainSeasons = 12;
        weak.PlainOn = FoodGroup.Forage;
        world.GiveAFever(well);
        world.GiveAFever(weak);

        // Up to nine days: their home is twenty ticks' walk from the hut, by the road round the woods.
        for (int d = 0; d < 9 && weak.TendedBy == 0; d++)
        {
            StepDays(loop, 1);
        }

        Assert.Equal(herbalist.Id, weak.TendedBy);
        Assert.Equal(0, well.TendedBy);
        Assert.Equal(0, hut.Store[Goods.Remedy]);
        Assert.EndsWith("Nobody has tended them yet.", world.HealthNoteFor(well), StringComparison.Ordinal);
    }

    /// <summary>The card says who tended them and when they will be up; and someone on the way says so.</summary>
    [Fact]
    public void TheCardSaysWhoCame()
    {
        SimWorld world = Founded().World;
        At(world, 3);
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        world.GiveAFever(v[0]);
        v[1].TendingWhom = v[0].Id;
        Assert.EndsWith($"{v[1].Name} is on the way.", world.HealthNoteFor(v[0]), StringComparison.Ordinal);
        v[0].TendedBy = v[1].Id;
        v[0].FeverDay = 7;
        Assert.Equal($"{v[0].Name} has a fever; {v[1].Name} has tended them, and they'll be up in four days.", world.HealthNoteFor(v[0]));
    }

    [Theory]
    [InlineData("tended")]
    [InlineData("whom")]
    public void TheTendingFieldsAreHashed(string field)
    {
        SimWorld world = Founded().World;
        Villager a = world.Villagers.First(x => x.Alive);
        ulong before = Kith.Sim.Determinism.StateHash.Compute(world);
        if (field == "tended") { a.TendedBy = 2; } else { a.TendingWhom = 2; }
        Assert.NotEqual(before, Kith.Sim.Determinism.StateHash.Compute(world));
    }

    [Fact]
    public void TheTendingFieldsAreSaved()
    {
        SimLoop loop = Founded();
        Villager a = loop.World.Villagers.First(x => x.Alive);
        a.TendedBy = 3;
        a.TendingWhom = 4;
        var document = Kith.Sim.Persistence.SaveGame.Capture(loop, "test", "now", "test");
        SimWorld back = Kith.Sim.Persistence.SaveGame.Load(System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), loop.World.Config).World;
        Villager b = back.Villagers.Single(x => x.Id == a.Id);
        Assert.Equal((3, 4), (b.TendedBy, b.TendingWhom));
    }

    // ---------------------------------------------------------------
    //  Step 5 — herbalism, and the old remedies (written down)
    // ---------------------------------------------------------------

    /// <summary>The herbalist grows a skill of their own, and its technique is the old remedies — written down (Joe, D954).</summary>
    [Fact]
    public void HerbalismIsASkillAndTheOldRemediesAreWrittenDown()
    {
        SimWorld world = Founded(ShippedConfig.Load()).World;
        SkillRow skill = Assert.Single(world.Config.Skills, s => s.GrownBy == JobKind.Herbalist);
        Assert.Equal("herbalism", skill.Name);
        TechniqueRow remedies = Assert.Single(world.Config.Techniques, t => t.Skill == skill.Id);
        Assert.Equal(("the old remedies", 25), (remedies.Name, remedies.TendedDaysLeftPercent));
        Assert.True(remedies.Recordable, "Joe (D954): the old remedies are written down in the library");
        Assert.True(world.BuildingsCatalog[BuildingKind.GreatLibrary]!.Shelves >= world.Config.Techniques.Count);
    }

    /// <summary>⭐ Known, the old remedies leave a tended patient a quarter of their fever's days left; untaught, half.</summary>
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 1)]
    public void TheOldRemediesGetThemUpTwiceAsFast(bool known, int daysLeft)
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(1, Config with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 });
        SimWorld world = loop.World;
        int id = world.Config.Techniques.Single(t => t.Name == "the old remedies").Id;
        Villager ada = world.Villagers.First(x => x.Alive && x.Id != herbalist.Id);
        world.GiveAFever(ada);
        for (int t = 0; t < world.Config.TicksPerDay * 9 && ada.TendedBy == 0; t++)
        {
            // Known posed each tick: with nobody alive who knows it the knowledge pass would lock it again, as it should.
            if (known)
            {
                world.KnowledgeStates[id] = KnowledgeState.Known;
            }

            ada.FeverDay = 3;  // seven days left when the herbalist arrives
            loop.StepOnce();
        }

        Assert.Equal(herbalist.Id, ada.TendedBy);
        Assert.Equal(daysLeft, world.Config.FeverDays - ada.FeverDay);
    }

    // ---------------------------------------------------------------
    //  Step 6 — fever foretold at autumn's turn
    // ---------------------------------------------------------------

    /// <summary>The autumn turn's read, on a village posed at it.</summary>
    private static IReadOnlyList<string> Foretold(SimWorld world)
    {
        int before = world.Moments.Count;
        At(world, 6);
        new HealthSystem().Execute(world);
        return world.Moments.Skip(before).Where(m => m.Title == "Fever comes with the winter").Select(m => m.Body).ToList();
    }

    /// <summary>
    /// ⭐ At autumn's turn a village with weak people and no herbalist is told (Joe's call 4): who could die of it, and what would
    /// see them through.
    /// </summary>
    [Fact]
    public void AnAutumnWithTheWeakAndNoHerbalistIsForetold()
    {
        SimWorld world = Founded().World;
        world.FirstIllnessTick = 0;
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        v[0].PlainSeasons = 12;
        v[1].PlainSeasons = 12;
        v[2].LifeStage = LifeStage.Elder;
        string said = Assert.Single(Foretold(world));
        Assert.Equal("Fever comes with the winter. Here two are run down and one is old; a herbalist could see them through it.", said);
    }

    /// <summary>A herbalist with too few remedies for the weak is foretold too; one with enough, or a village with nobody weak, is not.</summary>
    [Fact]
    public void ShortOfRemediesIsForetoldAndEnoughIsNot()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        v[0].PlainSeasons = 12;
        v[1].PlainSeasons = 12;
        Assert.Equal("Fever comes with the winter. The herbalist has no remedies for the two here who could die of it.", Assert.Single(Foretold(world)));
        hut.Store.Receive(Goods.Remedy, 2);
        Assert.Empty(Foretold(world));

        SimWorld well = Founded().World;
        Assert.Empty(Foretold(well));
        SimWorld off = Founded(Config with { FeverDays = 0 }).World;
        off.Villagers.First(x => x.Alive).PlainSeasons = 12;
        Assert.Empty(Foretold(off));
    }

    /// <summary>A ring with no woods gives no herbs (call 7: a hut with no woods near gathers nothing).</summary>
    [Fact]
    public void ABaldRingGivesNoHerbs()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        Assert.True(world.HerbsAGatherAt(hut) > 0);
        int radius = hut.GatheringRadius + 1;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Forest)
                {
                    world.SetTerrain(at, Terrain.Grass);
                }
            }
        }

        Assert.Equal(0, world.HerbsAGatherAt(hut));
    }
}

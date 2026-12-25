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
/// ⭐ W6 — the founders' remedy chest and fever from outside (`specs/health.md §7.11`; Joe's calls 14–19, D990: <i>"all as recommended
/// and we should hide the health badge until the first fever"</i>). No fever starts until the first band of nomads (or, nomads off,
/// ten people); a cold start's cart carries ten remedies and one founder knows herbs; she sits with the fevered from the chest; the
/// herbalist's hut is learned when the chest is down to two; nothing of health is shown, and nobody takes to bed, before the first
/// fever.
/// </summary>
public sealed class FoundersChestTests
{
    /// <summary>The shipped config: a cold start, the chest packed, fever from outside.</summary>
    private static SimLoop ColdStart(Func<SimConfig, SimConfig>? change = null)
    {
        SimConfig c = ShippedConfig.Load();
        c = change?.Invoke(c) ?? c;
        return SimFactory.CreatePhase0(c, new InMemoryLogSink());
    }

    /// <summary>Nobody starts or catches a fever unless the test gives it.</summary>
    private static SimConfig Quiet(SimConfig c) => c with
    {
        FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0,
    };

    private static void At(SimWorld world, int season) =>
        world.Tick = (ulong)world.Config.TicksPerDay * (ulong)world.Config.DaysPerSeason * (ulong)season;

    private static void ADay(SimWorld world)
    {
        world.Tick += (ulong)world.Config.TicksPerDay;
        new HealthSystem().Execute(world);
    }

    private static Villager[] Living(SimWorld world) => world.Villagers.Where(v => v.Alive).ToArray();

    [Fact]
    public void JoesNumbersShip()
    {
        SimConfig c = ShippedConfig.Load();
        Assert.Equal((10, 2, 15), (c.FoundersRemedies, c.FoundersRemediesLow, c.FeverArrivesPeople));
    }

    // ---------------------------------------------------------------
    //  The chest and the founder who knows herbs
    // ---------------------------------------------------------------

    /// <summary>⭐ A cold start's cart carries the chest, and one founder knows herbs — a journeyman, as every journeyman founder is.</summary>
    [Fact]
    public void TheFoundersBringAChestAndAHealer()
    {
        SimWorld world = ColdStart().World;
        Assert.Equal(10, world.FoundersRemedies);
        Villager healer = Assert.IsType<Villager>(world.TheFoundersHealer);
        Assert.True(healer.Founder);
        SkillRow herbalism = world.Config.Skills.Single(s => s.GrownBy == JobKind.Herbalist);
        Assert.Equal(world.Config.MasteryWorkFor(herbalism) * 3 / 4, healer.FindProgressIn(herbalism.Id)!.Work);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    public void OffThereIsNoChestAndNoHealer(int remedies, int feverDays)
    {
        SimWorld world = ColdStart(c => c with { FoundersRemedies = remedies, FeverDays = feverDays }).World;
        Assert.Equal((0, 0), (world.FoundersRemedies, world.FoundersHealerId));
    }

    /// <summary>⭐ She sits with someone fevered: to the cart for a remedy, to their bed, and they are tended — the chest one fewer.</summary>
    [Fact]
    public void TheFounderWhoKnowsHerbsTendsFromTheChest()
    {
        SimLoop loop = ColdStart(c => Quiet(c) with { FeverDays = 40 });
        SimWorld world = loop.World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        Villager ada = Living(world).First(v => v.Id != healer.Id && v.HouseholdId != healer.HouseholdId);
        foreach (Villager housemate in Living(world).Where(v => v.HouseholdId == ada.HouseholdId && v.Id != ada.Id))
        {
            housemate.SickDays = 60; // ill in bed — nobody at home to fetch, so the visit is hers
        }

        world.GiveAFever(ada);
        var seen = new HashSet<VillagerState>();
        for (int t = 0; t < world.Config.TicksPerDay * 12 && ada.TendedBy == 0; t++)
        {
            loop.StepOnce();
            seen.Add(healer.State);
        }

        Assert.Equal(healer.Id, ada.TendedBy);
        Assert.Equal(9, world.FoundersRemedies);
        Assert.Contains(VillagerState.TendingTheSick, seen); // a cold start's homes are the cart, so the walk may be none
    }

    /// <summary>⭐ The hut's moment (call 16): the chest down to two, once fever has come. Low is not gone: never before the first fever.</summary>
    [Theory]
    [InlineData(3, true, false)]
    [InlineData(2, true, true)]
    [InlineData(2, false, false)]
    [InlineData(1, false, false)]
    public void TheHutIsLearnedWhenTheChestRunsLow(int left, bool feverCome, bool learned)
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        world.TheCart!.Store.TryTake(Goods.Remedy, 10 - left);
        world.FirstFeverTick = feverCome ? world.Tick : null;
        Assert.Equal(world.TheChestWillDo, world.WhyNotYet(BuildingKind.HerbalistsHut));
        world.CheckTheFoundersChest();
        Assert.Equal(learned, world.FirstIllnessTick is not null);
        Assert.Equal(learned ? 1 : 0, Told(world).Length);
    }

    /// <summary>The hut's moment, as it was told.</summary>
    private static string[] Told(SimWorld world) =>
        world.Moments.Where(m => m.Title == "The founders' remedies").Select(m => m.Body).ToArray();

    // ---------------------------------------------------------------
    //  ⭐ The chest gone teaches the hut (D1384) — Joe, asked "Let the herbalist's hut be built once the founders' medicine is
    //  gone?": "Yes, do that". However it goes, that moment, fever or no fever; and told once.
    // ---------------------------------------------------------------

    /// <summary>A home for a household: its first cabin, on open ground a walk from the founding.</summary>
    private static Point Housed(SimWorld world, Household family, int walk = 6)
    {
        GridPos site = world.Map.FoundingSite;
        GridPos at = Enumerable.Range(0, world.Map.Width * world.Map.Height)
            .Select(i => new GridPos(i % world.Map.Width + world.Map.MinX, i / world.Map.Width + world.Map.MinY))
            .First(t => world.Map.TerrainAt(t) == Terrain.Grass && Math.Abs(t.X - site.X) + Math.Abs(t.Y - site.Y) == walk
                && world.HouseholdAt(t) is null && world.TravelCost.TicksBetween(site, t) < 200);
        family.HomePosition = Point.CentreOf(at);
        return family.HomePosition.Value;
    }

    /// <summary>Every remedy taken, counted: a chest that never emptied fails here rather than running for ever (D1385's mutant I).</summary>
    private static void UseTheChestUp(SimWorld world)
    {
        for (int left = world.FoundersRemedies; left > 0; left--)
        {
            Assert.True(world.TakeFromTheChest());
        }

        Assert.False(world.TakeFromTheChest());
    }

    /// <summary>The cart pulled down with only the chest in it.</summary>
    private static void PullTheCartDown(SimWorld world)
    {
        Assert.True(world.MarkDemolition(OnlyTheChest(world).Tile).Allowed);
        Assert.Null(world.TheCart);
    }

    // ---------------------------------------------------------------
    //  ⭐ The medicine saved (D1385) — Joe: "yes, save it - where can it be temp stored?" The home of the founder who knows herbs.
    // ---------------------------------------------------------------

    /// <summary>⭐ The cart pulled down: the founder who knows herbs has the chest, one line says who and how much, and nothing is learned.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThePulledDownCartsChestGoesToTheHealer(bool housed)
    {
        var sink = new InMemoryLogSink();
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), sink).World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        Household family = world.HouseholdOf(healer);
        Point? home = housed ? Housed(world, family) : null;
        PullTheCartDown(world);

        Assert.Equal((10, 10), (world.FoundersRemedies, world.FoundersChestKept));
        Assert.Equal(home ?? Point.CentreOf(world.Map.FoundingSite), world.TheChestAt); // no home: where they sleep
        Assert.Equal(!housed, world.TheHealerHasTheChestByThem);
        string said = Assert.Single(sink.Entries, e => e.Message.Contains("founders' chest", StringComparison.Ordinal)).Message;
        Assert.Contains(
            housed ? $"The cart was pulled down, and {healer.FullName} took the founders' chest home — 10 remedies."
                : $"The cart was pulled down, and {healer.FullName} keeps the founders' chest by them until they have a home — 10 remedies.",
            said, StringComparison.Ordinal);
        Assert.Equal(housed ? $"The founders' chest is kept here — 10 remedies, and {healer.Name} knows the herbs."
            : $"They keep the founders' chest by them — 10 remedies, and {healer.Name} knows the herbs.", world.SayTheChestIsKeptAt(family));
        Assert.Equal(housed ? null : "Keeps the founders' chest by them — 10 remedies.", world.SayTheChestIsWith(healer));

        // Not gone, so nothing is learned: the hut waits for the chest as it does with the cart standing.
        ADay(world);
        Assert.False(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.Equal(world.TheChestWillDo, world.WhyNotYet(BuildingKind.HerbalistsHut));
        Assert.Empty(Told(world));
    }

    /// <summary>With no home the chest is with the healer; the day they have one, it is there.</summary>
    [Fact]
    public void TheChestGoesHomeTheDayThereIsAHome()
    {
        SimWorld world = ColdStart().World;
        PullTheCartDown(world);
        Assert.True(world.TheHealerHasTheChestByThem);
        Point home = Housed(world, world.HouseholdOf(world.TheFoundersHealer!));
        Assert.Equal(home, world.TheChestAt);
        Assert.False(world.TheHealerHasTheChestByThem);
    }

    /// <summary>⛔ It is nobody's food and in nobody's store: no larder, shelf or total holds it.</summary>
    [Fact]
    public void TheChestAtHomeIsNoStoresGoods()
    {
        SimWorld world = ColdStart().World;
        Housed(world, world.HouseholdOf(world.TheFoundersHealer!));
        int food = world.FoodTheVillageHolds();
        PullTheCartDown(world);
        Assert.Equal(10, world.FoundersRemedies);
        Assert.Equal((0, 0), (world.InStores(Goods.Remedy), world.OnTheGround(Goods.Remedy)));
        Assert.All(world.Households, h => Assert.Equal(0, h.Stockpile[Goods.Remedy]));
        Assert.All(world.Villagers, v => Assert.Equal(0, v.Carried[Goods.Remedy]));
        Assert.True(world.FoodTheVillageHolds() <= food);
    }

    /// <summary>⭐ They go on tending from it — fetched from home, or on the spot with no home yet — and a housemate may fetch from the home.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void TheSickAreTendedFromTheChestAtHome(bool housed, bool byAHousemate)
    {
        SimLoop loop = ColdStart(c => Quiet(c) with { FeverDays = 40 });
        SimWorld world = loop.World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        if (housed)
        {
            Housed(world, world.HouseholdOf(healer));
        }

        PullTheCartDown(world);
        Villager ada = Living(world).First(v => v.HouseholdId != healer.HouseholdId);
        Villager tom = Living(world).First(v => v.HouseholdId == ada.HouseholdId && v.Id != ada.Id);
        if (byAHousemate)
        {
            healer.SickDays = 60;
        }
        else
        {
            tom.SickDays = 60;
        }

        world.GiveAFever(ada);
        bool wentThere = false;
        for (int t = 0; t < world.Config.TicksPerDay * 12 && ada.TendedBy == 0; t++)
        {
            loop.StepOnce();
            wentThere |= world.TheChestAt is Point at && (byAHousemate ? tom : healer).Tile == at.ToTile();
        }

        Assert.Equal(byAHousemate ? tom.Id : healer.Id, ada.TendedBy);
        Assert.Equal((9, 9), (world.FoundersRemedies, world.FoundersChestKept));
        Assert.True(!housed || wentThere);
    }

    /// <summary>Their own fever is dosed from it too; and low, or used up, it teaches the hut as the cart's did.</summary>
    [Fact]
    public void TheChestAtHomeRunsLowAndRunsOut()
    {
        SimWorld world = ColdStart(Quiet).World;
        At(world, 3);
        PullTheCartDown(world);
        world.GiveAFever(world.TheFoundersHealer!);
        world.DoseTheirOwnFever(world.TheFoundersHealer!);
        Assert.Equal(9, world.FoundersRemedies);
        for (int left = 9; left > 3; left--)
        {
            Assert.True(world.TakeFromTheChest());
        }

        Assert.Equal(3, world.FoundersRemedies);

        world.CheckTheFoundersChest();
        Assert.Empty(Told(world));
        Assert.True(world.TakeFromTheChest());
        world.CheckTheFoundersChest();
        Assert.StartsWith("The founders' remedies are nearly gone.", Assert.Single(Told(world)), StringComparison.Ordinal);
        Assert.True(world.TakeFromTheChest() && world.TakeFromTheChest());
        Assert.False(world.TakeFromTheChest());
        Assert.Single(Told(world));
    }

    /// <summary>The last of it used before it was ever low at a day's end: all used, said so, though the cart is long down.</summary>
    [Fact]
    public void TheLastOfTheChestAtHomeIsSaidToBeUsed()
    {
        SimWorld world = ColdStart().World;
        PullTheCartDown(world);
        UseTheChestUp(world);
        Assert.StartsWith("The founders' remedies are all used.", Assert.Single(Told(world)), StringComparison.Ordinal);
    }

    /// <summary>⭐ The first hut takes what is left of it to its shelf, and the healer, as from a standing cart.</summary>
    [Fact]
    public void TheFirstHutTakesTheChestFromTheHome()
    {
        SimWorld world = ColdStart().World;
        Villager healer = world.TheFoundersHealer!;
        Household family = world.HouseholdOf(healer);
        Housed(world, family);
        PullTheCartDown(world);
        world.FirstIllnessTick = 0;
        healer.WorkplaceId = 0;
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        Assert.Equal((0, 0, 10), (world.FoundersRemedies, world.FoundersChestKept, hut.Store[Goods.Remedy]));
        Assert.Equal(hut.Id, healer.WorkplaceId);
        Assert.Null(world.SayTheChestIsKeptAt(family));
        Assert.Null(world.TheChestAt);
    }

    /// <summary>
    /// ⭐ The healer dead, nothing is lost: it stays with the family; the family gone, it passes to another founder's; and the last
    /// of a family going to live with others takes it along. The hut is learned at the healer's death.
    /// </summary>
    [Fact]
    public void TheChestOutlivesTheHealerAndTheFamily()
    {
        var sink = new InMemoryLogSink();
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), sink).World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        Household family = world.HouseholdOf(healer);
        Household others = world.Households.First(h => h.Id != family.Id && world.LivingMembersOf(h) > 0);
        Point home = Housed(world, family);
        Point theirs = Housed(world, others, walk: 9);
        PullTheCartDown(world);

        MortalitySystem.Kill(world, healer, CauseOfDeath.Cold, "test");
        Assert.Equal((10, home), (world.FoundersRemedies, world.TheChestAt!.Value));
        Assert.True(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.StartsWith("Nobody is left who knows the herbs", Assert.Single(Told(world)), StringComparison.Ordinal);
        Assert.Equal("The founders' chest is kept here — 10 remedies, until a herbalist's hut stands.", world.SayTheChestIsKeptAt(family));
        Assert.Contains(sink.Entries, e => e.Message.Contains($"The founders' chest stays with {FamilyWords.TheFamily(family.Name)} — 10 remedies.", StringComparison.Ordinal));

        foreach (Villager last in Living(world).Where(v => v.HouseholdId == family.Id))
        {
            MortalitySystem.Kill(world, last, CauseOfDeath.Cold, "test");
        }

        Assert.Equal((10, theirs), (world.FoundersRemedies, world.TheChestAt!.Value));
        Assert.Contains(sink.Entries, e => e.Message.Contains($"The founders' chest passes to {FamilyWords.TheFamily(others.Name)} — 10 remedies.", StringComparison.Ordinal));
        Assert.Null(world.SayTheChestIsKeptAt(family));
    }

    /// <summary>⭐ A home pulled down takes nothing with it: the chest is wherever the family is; burnt out, with the ones who took them in.</summary>
    [Fact]
    public void TheChestMovesWithTheFamily()
    {
        SimWorld world = ColdStart().World;
        Villager healer = world.TheFoundersHealer!;
        Household family = world.HouseholdOf(healer);
        Household others = world.Households.First(h => h.Id != family.Id && world.LivingMembersOf(h) > 0);
        Housed(world, family);
        Point theirs = Housed(world, others, walk: 9);
        PullTheCartDown(world);

        family.HomeClosed = true;
        world.TakenIn[family.Id] = others.Id;
        Assert.Equal((10, theirs), (world.FoundersRemedies, world.TheChestAt!.Value));
        Assert.NotNull(world.SayTheChestIsKeptAt(others));

        world.TakenIn.Clear();
        family.HomeClosed = false;
        family.HomePosition = null;
        Assert.Equal((10, true), (world.FoundersRemedies, world.TheHealerHasTheChestByThem));
        Point rebuilt = Housed(world, family, walk: 12);
        Assert.Equal(rebuilt, world.TheChestAt);
    }

    /// <summary>⭐ The healer dead and the last of the family gone to live with another: the chest goes with them, not left in an empty house.</summary>
    [Fact]
    public void TheLastOfTheFamilyTakesTheChestAlong()
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        Household family = world.HouseholdOf(healer);
        Household others = world.Households.First(h => h.Id != family.Id && world.LivingMembersOf(h) > 0);
        PullTheCartDown(world);
        MortalitySystem.Kill(world, healer, CauseOfDeath.Cold, "test");
        Villager last = Assert.Single(Living(world), v => v.HouseholdId == family.Id);
        HouseholdSystem.MoveIn(world, last, others, home: null);
        Assert.Equal((10, others.Id), (world.FoundersRemedies, world.FoundersChestHousehold));
    }

    /// <summary>The whole valley dead, the chest is still there for whoever comes: the new village has it.</summary>
    [Fact]
    public void TheChestWaitsInAnEmptyValley()
    {
        SimWorld world = ColdStart(c => c with { RefoundYearsFloor = 1, RefoundYearsSpread = 1 }).World;
        At(world, 3);
        PullTheCartDown(world);
        foreach (Villager v in Living(world))
        {
            MortalitySystem.Kill(world, v, CauseOfDeath.Cold, "test");
        }

        Assert.Equal(10, world.FoundersRemedies);
        for (int year = 2; year < 40 && world.Population == 0; year++)
        {
            world.Tick = (ulong)(world.Config.TicksPerYear * year);
            world.RefoundIfTheValleyHasWaited();
        }

        Assert.True(world.Population > 0);
        Assert.Equal((10, Living(world)[0].HouseholdId), (world.FoundersRemedies, world.FoundersChestHousehold));

        // The cart they came with has none of it, and its card does not claim it has.
        world.FirstFeverTick = world.Tick;
        Assert.NotNull(world.TheCart);
        Assert.Null(world.SayTheFoundersChest());
    }

    /// <summary>Hashed and saved: how much, and whose since the healer died.</summary>
    [Fact]
    public void TheKeptChestIsHashedAndSaved()
    {
        SimLoop loop = ColdStart();
        SimWorld world = loop.World;
        PullTheCartDown(world);
        ulong ten = StateHash.Compute(world);
        world.FoundersChestKept = 9;
        Assert.NotEqual(ten, StateHash.Compute(world));
        SimWorld back = Reloaded(loop).World;
        Assert.Equal((9, 0), (back.FoundersChestKept, back.FoundersChestHousehold));
        Assert.Null(back.FirstIllnessTick); // not gone, so a load teaches nothing

        Villager healer = world.TheFoundersHealer!;
        MortalitySystem.Kill(world, healer, CauseOfDeath.Cold, "test");
        Assert.Equal((9, healer.HouseholdId), (world.FoundersChestKept, world.FoundersChestHousehold));
        ulong theirs = StateHash.Compute(world);
        world.FoundersChestHousehold = world.Households.First(h => h.Id != healer.HouseholdId && world.LivingMembersOf(h) > 0).Id;
        Assert.NotEqual(theirs, StateHash.Compute(world));
        back = Reloaded(loop).World;
        Assert.Equal((9, world.FoundersChestHousehold), (back.FoundersChestKept, back.FoundersChestHousehold));
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back));
    }

    /// <summary>⭐ The founder who knows herbs dead, or gone from the valley: the same moment, told so.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheHealerGoneTeachesTheHutAtOnce(bool dies)
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        if (dies)
        {
            MortalitySystem.Kill(world, healer, CauseOfDeath.Cold, "test");
        }
        else
        {
            world.LetThemGo(new[] { healer }, Array.Empty<Villager>());
        }

        Assert.Null(world.FirstFeverTick);
        Assert.True(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.Equal(
            "Nobody is left who knows the herbs the founders brought. Someone will have to learn them — a herbalist's hut can be built now.",
            Assert.Single(Told(world)));
    }

    /// <summary>Anybody else's death teaches nothing: the chest and its healer are still there.</summary>
    [Fact]
    public void AnotherDeathTeachesNothing()
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        MortalitySystem.Kill(world, Living(world).First(v => v.Id != world.FoundersHealerId), CauseOfDeath.Cold, "test");
        Assert.False(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.Empty(Told(world));
    }

    /// <summary>⭐ The last remedy taken teaches the hut the moment it leaves the chest, whoever takes it, and says it is used.</summary>
    [Theory]
    [InlineData("her own fever")]
    [InlineData("her visit")]
    [InlineData("a housemate")]
    public void TheLastRemedyUsedTeachesTheHut(string taker)
    {
        // `founders_remedies_low` 0 and the day's check never reached with the chest low: only the taking itself can teach it.
        SimLoop loop = ColdStart(c => Quiet(c) with { FeverDays = 40, FoundersRemediesLow = 0 });
        SimWorld world = loop.World;
        At(world, 3);
        world.TheCart!.Store.TryTake(Goods.Remedy, taker == "a housemate" ? 8 : 9);
        Villager healer = world.TheFoundersHealer!;
        if (taker == "her visit")
        {
            Villager ada = Living(world).First(v => v.HouseholdId != healer.HouseholdId);
            foreach (Villager housemate in Living(world).Where(v => v.HouseholdId == ada.HouseholdId && v.Id != ada.Id))
            {
                housemate.SickDays = 60;
            }

            world.GiveAFever(ada);
        }
        else
        {
            world.GiveAFever(healer);
            world.DoseTheirOwnFever(healer);
            if (taker == "a housemate")
            {
                world.GiveAFever(Living(world).First(v => v.HouseholdId != healer.HouseholdId));
            }
        }

        for (int t = 0; t < world.Config.TicksPerDay * 12 && world.FoundersRemedies > 0; t++)
        {
            Assert.Empty(Told(world));
            loop.StepOnce();
        }

        Assert.Equal(0, world.FoundersRemedies);
        Assert.True(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.Equal(
            "The founders' remedies are all used. Someone will have to gather herbs to make more — a herbalist's hut can be built now.",
            Assert.Single(Told(world)));
    }

    /// <summary>
    /// ⭐ The autumn warning waits until the hut can be built (Joe's Hollowmere: <i>"why does the game tell me about a herbalist when i
    /// cant build one yet?"</i>): a village with its chest — in the cart, or kept at a founder's — is not warned, though fever may
    /// kill; the last remedy used, it is.
    /// </summary>
    [Theory]
    [InlineData("cart", false)]
    [InlineData("kept", false)]
    [InlineData("used up", true)]
    public void TheAutumnWarningWaitsUntilTheHutCanBeBuilt(string pose, bool warnedOf)
    {
        SimWorld world = ColdStart(c => Quiet(c) with { FeverArrivesPeople = 4 }).World;
        Living(world).First(v => v.Id != world.FoundersHealerId).LifeStage = LifeStage.Elder;
        if (pose == "kept")
        {
            PullTheCartDown(world);
        }
        else if (pose == "used up")
        {
            PullTheCartDown(world);
            UseTheChestUp(world);
        }

        At(world, 6); // the second autumn's turn, the year's grace behind it
        Assert.True(world.FeverMayCome && world.FeverCanKill);
        new HealthSystem().Execute(world);
        string[] warned = world.Moments.Where(m => m.Title == "Fever comes with the winter").Select(m => m.Body).ToArray();
        Assert.Equal(
            warnedOf ? new[] { "Fever comes with the winter. Here one is old; a herbalist could save some of them." } : Array.Empty<string>(),
            warned);
    }

    /// <summary>⛔ When fever may kill is not moved by the hut coming sooner (the option Joe did not pick): the founding's grace still.</summary>
    [Fact]
    public void TheHutComingSoonerMovesNothingOfWhenFeverKills()
    {
        SimWorld world = ColdStart().World;
        At(world, 7);
        Assert.True(world.FeverCanKill);
        MortalitySystem.Kill(world, world.TheFoundersHealer!, CauseOfDeath.Cold, "test");
        Assert.True(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.True(world.FeverCanKill);
        Assert.Equal(0UL, world.HerbsKnownSince);
    }

    /// <summary>
    /// ⭐ A save from before this whose chest is gone already gets the hut as it loads, and is told; one with its chest gets nothing;
    /// one that knows the hut keeps the day it learned it. And a second load says nothing more.
    /// </summary>
    [Theory]
    [InlineData("cart gone", true)]
    [InlineData("healer dead", true)]
    [InlineData("chest there", false)]
    public void AnOldSaveWithTheChestGoneLearnsTheHutAsItLoads(string pose, bool learned)
    {
        SimLoop loop = ColdStart();
        At(loop.World, 5);
        if (pose == "cart gone")
        {
            PullTheCartDown(loop.World);
            loop.World.FoundersChestKept = 0; // lost with the cart, as it was until D1385: it does not come back
        }
        else if (pose == "healer dead")
        {
            MortalitySystem.Kill(loop.World, loop.World.TheFoundersHealer!, CauseOfDeath.Cold, "test");
        }

        loop.World.FirstIllnessTick = null; // as a save before D1384 has it
        loop.World.Moments.Clear();
        SimLoop back = Reloaded(loop);
        Assert.Equal(learned, back.World.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.Equal(learned ? 1 : 0, Told(back.World).Length);
        if (pose == "cart gone")
        {
            Assert.Equal(
                "The founders' remedies went with their cart. Someone will have to gather herbs to make more — a herbalist's hut can be built now.",
                Told(back.World)[0]);
        }

        SimLoop again = Reloaded(back);
        Assert.Equal(Told(back.World).Length, Told(again.World).Length);
        Assert.Equal(StateHash.Compute(back.World), StateHash.Compute(again.World));

        back.World.FirstIllnessTick = 3;
        Assert.Equal(3UL, Reloaded(back).World.FirstIllnessTick);
    }

    private static SimLoop Reloaded(SimLoop loop) =>
        SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject(), loop.World.Config);

    /// <summary>The healer the last to die: the hut is learned for whoever comes next, and no banner stops an empty valley.</summary>
    [Fact]
    public void AnEmptyValleyIsNotStoppedForTheHerbs()
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        foreach (Villager v in Living(world).OrderBy(v => v.Id == world.FoundersHealerId ? 1 : 0))
        {
            MortalitySystem.Kill(world, v, CauseOfDeath.Cold, "test");
        }

        Assert.Equal(0, world.Population);
        Assert.True(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.False(Assert.Single(world.Moments, m => m.Title == "The founders' remedies").WaitsToBeDismissed);
    }

    /// <summary>⭐ The person's card names the tailor's shop only once the village can build one (D1381, the same fault found by the sweep).</summary>
    [Fact]
    public void TheCoatLineNamesTheTailorsShopOnlyOnceItIsKnown()
    {
        SimWorld world = ColdStart().World;
        Assert.False(world.IsUnlocked(BuildingKind.TailorShop));
        Assert.Equal(string.Empty, world.WhereACoatComesFrom);
        world.LeatherEverHeld = world.Config.TailorUnlockLeather;
        Assert.True(world.IsUnlocked(BuildingKind.TailorShop));
        Assert.StartsWith(" A tailor's shop sews coats from leather;", world.WhereACoatComesFrom, StringComparison.Ordinal);
    }

    /// <summary>The chest still there and low says so, as before.</summary>
    [Fact]
    public void AChestRunningLowIsSaidToBeNearlyGone()
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        Assert.Equal(
            "The founders' chest will do for now — 10 remedies — the herbs are learned when it runs low.",
            world.WhyNotYet(BuildingKind.HerbalistsHut));
        Assert.True(world.TheCart!.Store.TryTake(Goods.Remedy, 8));
        world.FirstFeverTick = world.Tick;
        world.CheckTheFoundersChest();
        Assert.StartsWith(
            "The founders' remedies are nearly gone.",
            Assert.Single(world.Moments, m => m.Title == "The founders' remedies").Body, StringComparison.Ordinal);
    }

    /// <summary>With the chest, a first illness teaches nothing: the hut waits for the chest (an old village keeps the first illness).</summary>
    [Fact]
    public void AFirstFeverDoesNotTeachTheHutWithAChest()
    {
        SimWorld world = ColdStart(Quiet).World;
        At(world, 3);
        world.GiveAFever(Living(world)[0]);
        Assert.Null(world.FirstIllnessTick);
        Assert.Equal(world.Tick, world.FirstFeverTick);
    }

    /// <summary>⭐ A housemate may fetch from the cart, as from a hut's shelf, while no hut stands — the founder fevered herself.</summary>
    [Fact]
    public void AHousemateFetchesFromTheCart()
    {
        SimLoop loop = ColdStart(c => Quiet(c) with { FeverDays = 40 });
        SimWorld world = loop.World;
        At(world, 3);
        Villager healer = world.TheFoundersHealer!;
        world.GiveAFever(healer);
        world.DoseTheirOwnFever(healer); // from the chest, as the day's fever pass does — and she is in bed
        Villager ada = Living(world).First(v => v.HouseholdId != healer.HouseholdId);
        Villager tom = Living(world).First(v => v.HouseholdId == ada.HouseholdId && v.Id != ada.Id);
        world.GiveAFever(ada);
        for (int t = 0; t < world.Config.TicksPerDay * 12 && ada.TendedBy == 0; t++)
        {
            loop.StepOnce();
        }

        Assert.Equal(tom.Id, ada.TendedBy);
        Assert.Equal(healer.Id, healer.TendedBy);
        Assert.Equal(8, world.FoundersRemedies);
    }

    /// <summary>The grace before fever may kill counts from the founding where a founder knows herbs (call 3 as she makes it).</summary>
    [Fact]
    public void TheHerbsAreKnownFromTheFounding()
    {
        SimWorld world = ColdStart().World;
        At(world, 3);
        Assert.False(world.FeverCanKill);
        At(world, 7);
        Assert.True(world.FeverCanKill);
        Assert.Null(world.FirstIllnessTick);
    }

    /// <summary>⭐ The first hut takes what is left of the chest, and the founder who knows herbs keeps it.</summary>
    [Fact]
    public void TheFirstHutTakesTheChestAndHer()
    {
        SimWorld world = ColdStart().World;
        world.FirstIllnessTick = 0;
        Villager healer = world.TheFoundersHealer!;
        healer.WorkplaceId = 0;
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        Assert.Equal((0, 10), (world.FoundersRemedies, hut.Store[Goods.Remedy]));
        Assert.Equal(hut.Id, healer.WorkplaceId);
        Assert.Contains(healer.Id, hut.WorkerIds);
    }

    // ---------------------------------------------------------------
    //  Fever from outside
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ No fever starts until the village has held fifteen (Joe, D993) — nomads or not; the founders' four are at the gate when it is
    /// four. As built with the gate at 0.
    /// </summary>
    [Theory]
    [InlineData("closed", false)]
    [InlineData("nomads, still small", false)]
    [InlineData("held enough", true)]
    [InlineData("gate off", true)]
    public void FeverComesFromOutside(string pose, bool fever)
    {
        SimWorld world = ColdStart(c => c with { FeverStartWellOneIn = 1, FeverStartWeakOneIn = 1, FeverStartRunDownOneIn = 1,
            FeverArrivesPeople = pose == "gate off" ? 0 : pose == "held enough" ? 4 : 15 }).World;
        At(world, 3);
        if (pose == "nomads, still small")
        {
            world.BandsEverKnocked = 1;
        }

        ADay(world);
        Assert.Equal(fever, world.Villagers.Any(v => v.FeverDay > 0));
    }

    /// <summary>The first fever says how it came (call 19).</summary>
    [Fact]
    public void TheNomadsBroughtAFeverWithThem()
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { FeverStartWellOneIn = 1, FeverArrivesPeople = 4 }, log);
        SimWorld world = loop.World;
        At(world, 3);
        world.BandsEverKnocked = 1;
        ADay(world);
        Assert.Contains(log.Entries, e => e.Message.Contains("with the winter. The nomads brought a fever with them.", StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------
    //  Nothing of health before the first fever (Joe, D990)
    // ---------------------------------------------------------------

    [Fact]
    public void HealthIsShownFromTheFirstFever()
    {
        SimWorld world = ColdStart().World;
        Assert.False(world.HealthShown);
        world.FirstFeverTick = 5;
        Assert.True(world.HealthShown);
        Assert.True(ColdStart(c => c with { FeverArrivesPeople = 0 }).World.HealthShown);
    }

    /// <summary>⭐ Nobody takes to bed before the first fever (call 17(a)); from it, the run down fall ill as before.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void NobodyFallsIllBeforeTheFirstFever(bool feverCome, bool ill)
    {
        SimWorld world = ColdStart(c => Quiet(c) with { HealthFallIllOneInDays = 1 }).World;
        At(world, 1);
        Villager a = Living(world)[0];
        a.PlainSeasons = 12;
        a.PlainOn = FoodGroup.Forage;
        world.FirstFeverTick = feverCome ? 1UL : null;
        ADay(world);
        Assert.Equal(ill, a.SickDays > 0);
    }

    /// <summary>⭐ The diet's two warnings wait for the first fever too; the count still reads.</summary>
    [Fact]
    public void TheDietIsNotToldBeforeTheFirstFever()
    {
        SimWorld world = ColdStart(Quiet).World;
        At(world, 1);
        foreach (Villager v in Living(world))
        {
            v.PlainSeasons = 3;
            v.AteThisSeason[FoodGroups.Slot(FoodGroup.Forage)] += 60;
            v.MealsThisSeason += 6;
        }

        world.Tick = (ulong)world.Config.TicksPerDay * (ulong)world.Config.DaysPerSeason * 2;
        new HealthSystem().Execute(world);
        Assert.Equal(0, world.Moments.Count(m => m.Title == "A plain diet"));
        Assert.All(Living(world), v => Assert.Equal(4, v.PlainSeasons));
    }

    // ---------------------------------------------------------------
    //  Saved, hashed
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("fever")]
    [InlineData("healer")]
    public void TheFieldsAreHashed(string field)
    {
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
        ulong before = StateHash.Compute(world);
        switch (field)
        {
            case "fever": world.FirstFeverTick = 3; break;
            case "healer": world.FoundersHealerId = 2; break;
            default: throw new ArgumentOutOfRangeException(nameof(field), field, "no such field");
        }

        Assert.NotEqual(before, StateHash.Compute(world));
    }

    /// <summary>Both survive a save; a save from before with a fever on record has had its first fever.</summary>
    [Fact]
    public void TheFieldsAreSavedAndAnOldFeverCounts()
    {
        SimLoop loop = ColdStart();
        loop.World.FirstFeverTick = 77;
        JsonObject doc = SaveGame.Capture(loop, "test", "now", "test");
        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(doc))!.AsObject(), loop.World.Config).World;
        Assert.Equal((77UL, loop.World.FoundersHealerId), (back.FirstFeverTick!.Value, back.FoundersHealerId));
        Assert.NotEqual(0, back.FoundersHealerId);

        loop.World.FirstFeverTick = null;
        Living(loop.World)[0].FeverYear = 1;
        JsonObject old = SaveGame.Capture(loop, "test", "now", "test");
        old["world"]!.AsObject().Remove("first_fever_tick");
        SimWorld oldBack = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(old))!.AsObject(), loop.World.Config).World;
        Assert.NotNull(oldBack.FirstFeverTick);
    }

    // ---------------------------------------------------------------
    //  ⭐ The chest is not cargo (D1256) — Joe, Willowdale Year 6: "it says there are 9 items in it so i cant demolish, but the
    //  cart doesn't show any items in it. and its been like this for a few years." The 9 were the chest: remedies, which only a
    //  herbalist's hut keeps, so no store would take them, the emptying never ended, and the card hid a row its kind cannot hold.
    // ---------------------------------------------------------------

    /// <summary>Take everything out of the cart but the chest, and put back <paramref name="firewood"/>.</summary>
    private static StoreBuilding OnlyTheChest(SimWorld world, int firewood = 0)
    {
        StoreBuilding cart = world.TheCart!;
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            var goods = (Goods)g;
            if (goods != Goods.Remedy && cart.Store[goods] > 0)
            {
                Assert.True(cart.Store.TryTake(goods, cart.Store[goods]));
            }
        }

        cart.Store.Receive(Goods.Firewood, firewood);
        return cart;
    }

    /// <summary>A storage pile raised beside the founding site, as a player would put one.</summary>
    private static StoreBuilding StandAPile(SimWorld world)
    {
        GridPos centre = world.Map.FoundingSite;
        for (int ring = 2; ring < 30; ring++)
        {
            for (int dy = -ring; dy <= ring; dy++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    var at = new GridPos(centre.X + dx, centre.Y + dy);
                    if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Grass && world.CanBuildAt(BuildingKind.Pile, at).Allowed)
                    {
                        world.Mark(BuildingKind.Pile, at);
                        if (world.StoreAt(at) is StoreBuilding instant)
                        {
                            return instant;
                        }

                        Workplace site = world.Workplaces.Single(w => w.Tile == at && w.IsSite);
                        foreach (MaterialCost owed in site.Construction!.Recipe.Materials)
                        {
                            site.Construction.Deliver(owed.Goods, owed.Amount);
                        }

                        while (!site.Construction.IsFinished)
                        {
                            site.Construction.Work();
                        }

                        world.Complete(site);
                        return world.StoreAt(at)!;
                    }
                }
            }
        }

        throw new InvalidOperationException("No buildable tile near the village.");
    }

    /// <summary>⭐ What a store can be emptied of is what its kind keeps: the chest is in the cart, never part of its cargo.</summary>
    [Fact]
    public void TheChestIsNotCargo()
    {
        SimWorld world = ColdStart().World;
        StoreBuilding cart = world.TheCart!;
        Assert.Equal(10, cart.Store[Goods.Remedy]);
        Assert.Equal(cart.Store.Held - 10, cart.Cargo);
        Assert.Equal(25, OnlyTheChest(world, firewood: 25).Cargo);
    }

    /// <summary>⭐ The emptying ends when the cargo is out: the cart closes with the chest still in it.</summary>
    [Fact]
    public void TheCartsEmptyingEndsWithTheChestLeftInIt()
    {
        SimLoop loop = ColdStart(Quiet);
        SimWorld world = loop.World;
        StandAPile(world);
        StoreBuilding cart = OnlyTheChest(world, firewood: 25);
        world.SetStocking(cart, Stocking.Emptying);
        Assert.Equal(Stocking.Emptying, cart.Stocking);

        for (int t = 0; t < world.Config.TicksPerSeason * 2 && cart.Stocking == Stocking.Emptying; t++)
        {
            loop.StepOnce();
        }

        Assert.Equal((Stocking.Closed, 0, 10), (cart.Stocking, cart.Cargo, world.FoundersRemedies));

        // And told to empty with only the chest in it, it is closed at once, as an empty store is (D413).
        cart.Stocking = Stocking.Open;
        world.SetStocking(cart, Stocking.Emptying);
        Assert.Equal(Stocking.Closed, cart.Stocking);
    }

    /// <summary>⭐ The refusal counts the cargo; with only the chest left the cart comes down, and the log says who has the chest.</summary>
    [Fact]
    public void TheCartComesDownWithTheChestAndSaysSo()
    {
        var sink = new InMemoryLogSink();
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), sink).World;
        StoreBuilding cart = OnlyTheChest(world, firewood: 7);
        PlacementVerdict refused = world.MarkDemolition(cart.Tile);
        Assert.False(refused.Allowed);
        Assert.StartsWith("There are 7 goods in the cart", refused.Reason, StringComparison.Ordinal);

        Assert.True(cart.Store.TryTake(Goods.Firewood, 7));
        Assert.True(world.MarkDemolition(cart.Tile).Allowed);
        Assert.Null(world.TheCart);
        Assert.Equal(10, world.FoundersRemedies);
        Assert.Contains(sink.Entries, e => e.Message.Contains("keeps the founders' chest by them until they have a home — 10 remedies", StringComparison.Ordinal));
    }

    /// <summary>⭐ A cart a save left emptying with only the chest in it — Joe's — is closed when it loads.</summary>
    [Fact]
    public void ACartLeftEmptyingWithOnlyTheChestIsClosedOnLoad()
    {
        SimLoop loop = ColdStart();
        StoreBuilding cart = OnlyTheChest(loop.World);
        cart.Stocking = Stocking.Emptying; // as a save before D1256 kept it, for years
        JsonObject doc = SaveGame.Capture(loop, "test", "now", "test");
        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(doc))!.AsObject(), loop.World.Config).World;
        Assert.Equal((Stocking.Closed, 10), (back.TheCart!.Stocking, back.FoundersRemedies));
    }

    /// <summary>The cart's card says the chest stays, and what pulling it down does — once it is not open.</summary>
    [Fact]
    public void TheCartSaysTheChestStays()
    {
        SimWorld world = ColdStart().World;
        StoreBuilding cart = OnlyTheChest(world);
        Assert.Null(world.SayTheChestStays(cart));
        cart.Stocking = Stocking.Closed;
        Assert.Equal(
            "The founders' chest stays in it — 10 remedies, which only a herbalist's hut keeps. "
                + $"Pull the cart down and {world.TheFoundersHealer!.Name} keeps it until one stands.",
            world.SayTheChestStays(cart));
    }

    /// <summary>
    /// ⭐ Empty on a store with nothing to carry out answers (D1258) — Joe: <i>"Willowdale cart, clicking "empty" doesnt have any
    /// effect. open/closed buttons work. empty doesnt."</i> D1256 closed his cart, and an Empty on a closed store with no cargo was
    /// swallowed: no change, no word. The card and the Removal tab's Empty tool both say the verdict's sentence.
    /// </summary>
    [Fact]
    public void EmptyOnACartHoldingOnlyTheChestSaysWhy()
    {
        SimWorld world = ColdStart().World;
        StoreBuilding cart = OnlyTheChest(world);
        cart.Stocking = Stocking.Closed;
        PlacementVerdict said = world.SetStocking(cart, Stocking.Emptying);
        Assert.Equal(Stocking.Closed, cart.Stocking);
        Assert.Equal(
            "Nothing in the cart goes to a store: what is left is the founders' chest — 10 remedies, which only a herbalist's hut keeps. "
                + $"Pull the cart down and {world.TheFoundersHealer!.Name} keeps it until one stands.",
            said.Warning);
    }

    /// <summary>⭐ An empty store told to empty says it is empty — and is closed, as before (D413).</summary>
    [Fact]
    public void EmptyOnAnEmptyStoreSaysItIsEmpty()
    {
        SimWorld world = ColdStart().World;
        StoreBuilding cart = OnlyTheChest(world);
        Assert.True(cart.Store.TryTake(Goods.Remedy, 10));
        PlacementVerdict said = world.SetStocking(cart, Stocking.Emptying);
        Assert.Equal(Stocking.Closed, cart.Stocking);
        Assert.Equal("The cart is already empty — there is nothing to carry out. It stays closed until you open it.", said.Warning);
    }

    /// <summary>A store with cargo is emptied with no warning: the log's own line says it (D389).</summary>
    [Fact]
    public void EmptyOnAStoreWithCargoNeedsNoAnswer()
    {
        SimWorld world = ColdStart().World;
        StoreBuilding cart = OnlyTheChest(world, firewood: 5);
        PlacementVerdict said = world.SetStocking(cart, Stocking.Emptying);
        Assert.Equal((Stocking.Emptying, false), (cart.Stocking, said.HasWarning));
    }
}

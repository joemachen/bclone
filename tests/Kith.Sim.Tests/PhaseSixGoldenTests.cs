using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The golden over Phase 6's systems — Phase 5's posed village, with a school, a herbalist's hut, an infirmary and a field
/// out of every well's reach marked as a player marks them, on the shipped data.
/// </summary>
/// <remarks>
/// <para>
/// <b>Phase 6's exit gate, item 2</b> (`specs/phase-6-golden.md`, D1218). The audit replayed every pinned village golden and
/// counted what each Phase 6 system did in it: <b>no golden reaches the school</b>; drought, blight, fire and the carter are
/// reached only by Phase 5's golden, which asserts none of them; the well's water is asserted there, the river bank's nowhere;
/// fever, the herbalist and the infirmary are reached by short posed goldens of their own (two years, sixteen days, twenty days)
/// and the diet by a six-year forage village, never alongside a farm, a school or a dry year. ⭐ And the one place two Phase 6
/// systems meet in the sim — a school's graduate reading the year and telling a dry year the winter before
/// (<c>TheGraduateWhoReadsTheYear</c>) — no golden reaches at all.
/// </para>
/// <para>
/// <b>Morale's departures are not posed here, on purpose (§4 there).</b> Every fifty-year golden reaches them (five to nine gone,
/// most of them unsettled) and <c>ContentmentTests.TheGoldenThatSeesADeparture</c> asserts them; in this kept village the first
/// family leaves in year 36, one event four years past the cutoff — the coverage test D643 refused to build over one cull.
/// </para>
/// <para>
/// <b>⛔ A GREEN GOLDEN CAN MEAN "NOT COVERED" (D157)</b>, so <see cref="EveryPhaseSixSystemTurnsOver"/> stands beside the
/// hash in the same run and fails if any system stops turning over.
/// </para>
/// </remarks>
public sealed class PhaseSixGoldenTests
{
    private readonly ITestOutputHelper _output;

    public PhaseSixGoldenTests(ITestOutputHelper output) => _output = output;

    /// <summary>Years the pose runs for.</summary>
    /// <remarks>
    /// <b>Thirty-five, measured (§5).</b> The last system to turn over for the first time is the infirmary, in year 26 (fever comes
    /// with the fifteenth villager, in year 20); by 35 there have been five patients there and five tended, so no guard rests on
    /// one event near the cutoff.
    /// </remarks>
    private const int Years = 35;

    // ⭐ FIRST TAKEN with the pose (D1218). ⚠️ WHEN THIS MOVES, SAY WHY IN ONE SENTENCE AND WRITE IT HERE (D152): any change to a
    // Phase 6 system will move it, which is the point of it.
    private const ulong PhaseSixGoldenHash = 3095792677309661465UL; // 10333729285277047513 until a new bridge kept a tile off every home's yard (D1391): this posed village marks the first crossing it may, and that one ran beside a yard, so its bridge is the next one along (proved by ablation: the refusal off gives this number back; the yards' own ring moves nothing). Before that, 16946722555161150056 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 9033301551893845821 until work paint cleared the home paint under it (D1365, Joe: "Yes, clear it"; proved by ablation: the clearing off gives this number back). 14872452615531640910 until the post's number made what it holds (D1361; proved by ablation: the merchant's two files at cee73fa0 give the old number). 3738683444990644275 until Joe's scale of trade values (D1360; proved by ablation: HEAD's values on the step's tree give the old number). 9165437070119512581 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 8163328775628220770 until Tobin no sooner than Year 25 (D1353; proved by ablation: carter_first_year 1 gives the old number).  2919203089894844610 until the drove (D1345): the four cattle the post orders walk from the post to the barn now, a tile a tick, so the herd lands days later than it did (`holding-pen.md §5.8`). ⭐ PROVEN BY ABLATION: with the drove landing at once and taking no id, the old value passes. Before that, 5731617130923484058 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames alone unmixed the old value passes, so nothing is played differently. Before that 15922897640420899521 until bad years came rarer (D1314, `drought.md §5.1`, Joe: *"they should be rarer"*): dry years 12–20 apart, blights 16–24, four years between any two, and this village's dry years were 6, 14, 20 and 28, now 6 and 24 — ⭐ PROVEN BY ABLATION: with the old spacing (6–10, 8–12, never the same year) the old values pass, this pose's two and the other's; and the pose keeps a builder from fifteen people, or neither dry summer has a fire (4126252947321491204 without one); 5162138840683571588 until the way onto a bridge was kept clear (D1312, `bridges.md §4.2`, Joe: *"how can we prevent houses from being built in front of bridges"*): this posed village raises a bridge and builds beside it — ⭐ PROVEN BY ABLATION: with the approach kept at no tiles the old values pass, this pose's two and the other's; 1978767982935727684 until the economy review's C1 (D1292, `economy-review.md`): a shipped game founds with handcarts' limit at 10 and the drinks' at 150, and the limits are hashed (D697) — ⭐ PROVEN BY ABLATION: with the starting limits back (handcarts 50, ale, cider, perry and mead 50, planks 300, roof tiles 200) the old value passes, the tavern's stock, the honey and the milk's cap left in; 7958269209723645019 until a hut emptied only as far as the stores have room, and a fisher's or hunter's food with nowhere to go back into the hut (D1280, `food-in-the-huts.md §5a`, Joe: *"Build (A)"*): this posed village's huts clear their buffers into storage — ⭐ PROVEN BY ABLATION: with both switched off (the cap's room lifted, `TookItBackToTheHut` refusing) both old values pass; 1536758438777425974 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): each of A (a builder's load goes to the site first), B (a second builder fetches only what is still owed), D (the yard learned at 1,000 stone laid, not a quarry in spring) and E (cut stone and slate limits 40 and 20) moves it alone — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly; 11647675182077077882 until the mason's yard and the kiln were learned (7H, D1255, `materials.md §0` call 4): a quarry stands in spring and the ovens pass 2,000 bread — ⭐ PROVEN BY ABLATION: with both latches never set, both values pass; either alone set moves them; the sawpit's moves nothing here; 17327561029274207143 until the kitchen (7G, D1253, `kitchen.md §0` call 6): this posed village keeps cattle with a herdsman and brings in 20,000 meat and fish, so it learns the creamery and the smokehouse — their latches (`0xCE`, `0xCF`) and the starting limits of milk, cheese and the smoked goods are hashed — ⭐ PROVEN BY ABLATION: with both latches never set the old value passes; with either one alone set it moves; 4617477560081964096 until the farmyard (7F, D1249, `farmyard.md §0` calls 5 and 7): the neighbours keep pigs, hens and goats, and the posed herdsman works out selective breeding — proven by ablation, with the neighbours' new herds and the technique's row both out the old value passes, with either one in it moves (4965248508602919468 the technique alone, 16090051178390875781 the herds alone); the eggs' limit, held back until the first egg, moves nothing; 10521882519167873002 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`): a forager's autumn trip on the deep wood or its edge brings nuts or roots, held as their own goods — proven by ablation, the forage piece alone moves it and the hunt's kinds and trapping alone move nothing; 16613209655296651231 until rye was learned at the first dry year's warning (D1242, `fields-garden.md §7`): this village is told a dry year, so it remembers rye — the latch (`0xCB`) and rye's starting limit (2,000) are hashed — ⭐ PROVEN BY ABLATION: with the tag out alone it still moves; with the tag and the limit out, the old value passes; 12682138425244132639 until barley waited for 14,000 forage (D1223, `barley.md §11.7`; ablated: 8,000 back, it returns) ⭐ RE-TAKEN (D1236, 7C, `orchards-bees.md §7`): this village gathers 20,000 from the wild and learns the orchard — the latch's `0xCA` byte and the seven starting limits enter the hash. PROVEN BY ABLATION, TWICE: the learning switched off gives the old value back; the learning on with only the byte and the limits unmixed gives it back again — nobody does anything differently. Was 17048173729615511604.

    private const ulong PhaseSixBeforeAnybodyGotBetter = 3440962523632016454UL; // 2884015851247600039 until a new bridge kept a tile off every home's yard (D1391): this posed village marks the first crossing it may, and that one ran beside a yard, so its bridge is the next one along (proved by ablation: the refusal off gives this number back; the yards' own ring moves nothing). Before that, 13877328334583178357 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 4151770101686697466 until work paint cleared the home paint under it (D1365, Joe: "Yes, clear it"; proved by ablation: the clearing off gives this number back). 3266313432502698986 until the post's number made what it holds (D1361; proved by ablation: the merchant's two files at cee73fa0 give the old number). 16742627444890098531 until Joe's scale of trade values (D1360; proved by ablation: HEAD's values on the step's tree give the old number). 10085685290620267593 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 578927379643392297 until Tobin no sooner than Year 25 (D1353; the same ablation passed it).  2105730542284651173 until the drove (D1345): the four cattle the post orders walk from the post to the barn now, a tile a tick, so the herd lands days later than it did (`holding-pen.md §5.8`). ⭐ PROVEN BY ABLATION: with the drove landing at once and taking no id, the old value passes. Before that, 3398347750645137437 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames alone unmixed the old value passes, so nothing is played differently. Before that 9198928593720732501 until bad years came rarer (D1314, `drought.md §5.1`, Joe: *"they should be rarer"*): dry years 12–20 apart, blights 16–24, four years between any two — the same ablation; 17730064362012796911 without the pose's builder; 6738110513752098756 until the way onto a bridge was kept clear (D1312, `bridges.md §4.2`, Joe: *"how can we prevent houses from being built in front of bridges"*): this posed village raises a bridge and builds beside it — ⭐ PROVEN BY ABLATION: with the approach kept at no tiles the old values pass, this pose's two and the other's; 17753863670188420100 until the economy review's C1 (D1292, `economy-review.md`) — the same ablation: with the starting limits back the old value passes; 9812105390886099055 until the §5a carry (D1280, `food-in-the-huts.md §5a`) — the same ablation: with the cap's room lifted and `TookItBackToTheHut` refusing, both old values pass; 12707669335705571551 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): each of A (a builder's load goes to the site first), B (a second builder fetches only what is still owed), D (the yard learned at 1,000 stone laid, not a quarry in spring) and E (cut stone and slate limits 40 and 20) moves it alone — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly (hidden behind the golden above until it was re-taken); 18305838888960766481 until the mason's yard and the kiln were learned (7H, D1255; with its golden above, the same ablation — hidden behind it until it was re-taken); 2898196887031313772 until the kitchen (7G, D1253; with its golden above, the same ablation: both latches never set, it returns); 9464083469249923907 until the farmyard (7F, D1249; ablated: with the neighbours' new herds and selective breeding's row both out it returns, with either one in it moves — 7291993427812381281 the technique alone, 2208331910711724912 the herds alone); 16946232929344655196 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 13061435094316358305 until rye was learned at the first dry year's warning (D1242, with its golden above, the same ablation: the tag and rye's limit out, the old value passes); 16616766376247313760 until barley waited for 14,000 forage (D1223, `barley.md §11.7`; ablated: 8,000 back, it returns) ⭐ RE-TAKEN (D1236, 7C, `orchards-bees.md §7`), the companion behind the golden above (D537): the same orchard learned. PROVEN BY ABLATION, TWICE, with the golden above held at its old value so this one is reached: the learning off, and the learning on with only the `0xCA` byte and the limits unmixed, each give this old value back. Was 4040105920243150166.

    // One run for both facts: thirty-five posed years are the dearest thing in this file, and determinism makes sharing them safe.
    private static readonly Lazy<(ulong Hash, ulong WithoutSkills, Coverage Seen)> Run = new(PoseAndStep);

    [Fact]
    public void ThePosedPhaseSixVillageRunsTheSameWayEveryTime()
    {
        (ulong actual, ulong withoutSkills, _) = Run.Value;

        _output.WriteLine($"hash after {Years} years: {actual}; ignoring skills: {withoutSkills}");

        Assert.Equal(PhaseSixGoldenHash, actual);
        Assert.Equal(PhaseSixBeforeAnybodyGotBetter, withoutSkills);
    }

    [Fact]
    public void EveryPhaseSixSystemTurnsOver()
    {
        Coverage seen = Run.Value.Seen;

        _output.WriteLine(
            $"over {Years} years: pupil-ticks {seen.PupilTicks}, teacher-ticks {seen.TeacherTicks}, schooled {seen.Schooled}, "
            + $"dry years told by a graduate {seen.ToldByAGraduate}; plain-diet days {seen.PlainDays}; fevers {seen.Fevers}, "
            + $"tended {seen.Tended}, herbs made {seen.HerbsMade}, remedies made {seen.RemediesMade}, infirmary patients "
            + $"{seen.InfirmaryPatients}; ticks drawing at a well {seen.WellTicks}, at the river {seen.RiverTicks}; dry days "
            + $"{seen.DryDays}, most withered {seen.Withered}; most blighted {seen.Blighted}; fires {seen.Fires}; days the carter was "
            + $"here {seen.CarterDays}; alive {seen.Alive} of {seen.People}, first death in year {seen.FirstDeathYear}");

        // Every guard is read before any fails, so a system that stops names itself even when another stops with it (the school's
        // pupils and its teacher fall together): the red-check counts each mutant against its own guard's words (D326, D1218).
        List<string> stopped = new();
        Down(seen.PupilTicks > 0, "No child ever sat in the school.");
        Down(seen.TeacherTicks > 0, "No teacher was ever seated at the school.");
        Down(seen.Schooled > 0, "Nobody left the run with any schooling.");
        Down(seen.ToldByAGraduate > 0, "No graduate ever read the year and told a dry year the winter before.");
        Down(seen.PlainDays > 0, "The diet never once called a season's eating plain.");
        Down(seen.Fevers > 0, "Nobody ever took a fever.");
        Down(seen.Tended > 0, "No herbalist ever tended another villager's fever.");
        Down(seen.HerbsMade > 0, "The herbalist's hut never gathered herbs.");
        Down(seen.RemediesMade > 0, "The herbalist's hut never made a remedy.");
        Down(seen.InfirmaryPatients > 0, "Nobody ever lay in a bed at the infirmary.");
        Down(seen.WellTicks > 0, "Nobody ever drew water at a well.");
        Down(seen.RiverTicks > 0, "Nobody ever drew water at the river bank.");
        Down(seen.DryDays > 0, "No dry year ever came.");
        Down(seen.Withered > 0, "A dry year withered nothing.");
        Down(seen.Blighted > 0, "Blight never blackened a field.");
        Down(seen.Fires > 0, "No fire ever started.");
        Down(seen.CarterDays > 0, "The carter never came.");

        Assert.True(stopped.Count == 0, string.Join(" ", stopped));

        void Down(bool turnedOver, string message)
        {
            if (!turnedOver)
            {
                stopped.Add(message);
            }
        }
    }

    // ---------------------------------------------------------------

    private sealed class Coverage
    {
        internal long PupilTicks;
        internal long TeacherTicks;
        internal int Schooled;
        internal int ToldByAGraduate;
        internal long PlainDays;
        internal int Fevers;
        internal int Tended;
        internal int HerbsMade;
        internal int RemediesMade;
        internal int InfirmaryPatients;
        internal long WellTicks;
        internal long RiverTicks;
        internal int DryDays;
        internal int Withered;
        internal int Blighted;
        internal int Fires;
        internal int CarterDays;
        internal int Alive;
        internal int People;
        internal int FirstDeathYear;
    }

    /// <summary>§5's pose, stepped <see cref="Years"/> years, with what each system did along the way.</summary>
    private static (ulong, ulong, Coverage) PoseAndStep()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        var seen = new Coverage { FirstDeathYear = -1 };

        // ---- Phase 5's pose, line for line (`PhaseFiveGoldenTests.PoseAndStep`, D648) ----
        Assert.True(world.Mark(BuildingKind.Farmhouse, FarmFixtures.ClearGroundNear(world)).Allowed);
        FoodChainTests.RaiseA(world, BuildingKind.Mill);
        FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        Workplace quarry = QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        QuarryTests.GiveItRock(world, quarry, 6);
        Workplace mine = MineTests.RaiseAMine(world, MineTests.TheNearestReachable(world, Terrain.IronDeposit));
        MineTests.GiveItIron(world, mine, 6);
        ToolsTests.RaiseASmithy(world);
        ObstacleTests.RaiseAWellNearTheFounding(world);
        TradeTests.RaiseAPost(world);
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 20);
        world.TradeKeep.Set(Goods.Firewood, 100);
        world.TradeBuy.Set(Goods.Stone, 50);
        Assert.True(world.SetTradeBuyHead(4).Allowed);

        // ---- and Phase 6's, on top (§5) ----
        // The school is learned at once, its library gate skipped as Phase 5 skipped the mill's: the golden pins the system, the
        // unlock keeps its own tests (`SchoolTests.TheSchoolIsLearnedOnceALibraryStands`).
        world.LearnTheSchool();

        Workplace? farm = null;
        Bridge? bridge = null;
        GridPos? dryGround = null;
        Workplace? farField = null;
        bool schoolMarked = false, hutMarked = false, infirmaryMarked = false;
        var fevers = new HashSet<(int, int)>();
        var tended = new HashSet<(int, int)>();
        var patients = new HashSet<(int, int)>();
        for (int t = 0; t < Years * config.TicksPerYear; t++)
        {
            loop.StepOnce();

            if (farm is null && world.Workplaces.FirstOrDefault(w => w.Kind == JobKind.Farmer && !w.IsSite) is Workplace stood)
            {
                farm = stood;
                FarmFixtures.GiveItGround(world, farm, reach: 2);
            }

            if (bridge is null && world.MostEverAlive >= config.BridgeUnlockPopulation)
            {
                HashSet<GridPos> before = BridgeTests.Reached(world);
                bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world));
                Assert.True(world.Mark(BuildingKind.Well, BridgeTests.AcrossTheRiver(world, before, bridge)).Allowed);
            }

            if (barn.HerdHead > 0 && !world.Villagers.Any(v => v.Alive && v.CanWork && v.PinnedTrade == JobKind.Herdsman))
            {
                Villager hand = world.Villagers.Where(v => v.Alive && v.CanWork).OrderByDescending(v => v.Id).First();
                world.SetPinnedTrade(hand, JobKind.Herdsman);
            }

            // One hand kept as the builder once there are fifteen, as a player keeps one: no fire comes to a dry summer with nobody at work
            // as a builder, and since D1314 this village has two dry years in its thirty-five where it had four.
            if (world.Population >= 15 && !world.Villagers.Any(v => v.Alive && v.CanWork && v.PinnedTrade == JobKind.Builder))
            {
                Villager hand = world.Villagers.Where(v => v.Alive && v.CanWork && v.PinnedTrade is null).OrderBy(v => v.Id).First();
                world.SetPinnedTrade(hand, JobKind.Builder);
            }

            // A second field, marked once the first stands, on the nearest clear ground no well or the river waters in a dry year
            // — so a dry year has something to wither (Phase 5's one field lies inside its well's twelve tiles, D1099).
            if (farm is not null && dryGround is null)
            {
                dryGround = GroundNoWellWaters(world);
                Assert.True(world.Mark(BuildingKind.Farmhouse, dryGround.Value).Allowed);
            }

            if (dryGround is GridPos at && farField is null
                && world.Workplaces.FirstOrDefault(w => w.Kind == JobKind.Farmer && !w.IsSite && w.Tile == at) is Workplace stoodFar)
            {
                farField = stoodFar;
                FarmFixtures.GiveItGround(world, farField, reach: 2);
            }

            // The school marked once a child is of school age, and one teacher asked for in Professions, as the player does.
            if (!schoolMarked && world.Villagers.Any(v => v.Alive && v.AgeYears >= config.SchoolStartingAge && v.AgeYears < config.SchoolLeavingAge))
            {
                schoolMarked = MarkNearTheFounding(world, BuildingKind.School);
                if (schoolMarked)
                {
                    Assert.True(world.SetJobLimit(JobKind.Teacher, 1).Allowed);
                }
            }

            // The herbalist's hut marked the season it is learned, at the first illness. The infirmary with it: its own gate (three
            // fevered at once) is not met in thirty-five years, so it is skipped — set as the hut is marked — as the school's is.
            if (!hutMarked && world.IsUnlocked(BuildingKind.HerbalistsHut))
            {
                hutMarked = MarkNearTheFounding(world, BuildingKind.HerbalistsHut);
            }

            if (hutMarked && !infirmaryMarked)
            {
                world.FirstOutbreakTick ??= world.Tick;
                infirmaryMarked = MarkNearTheFounding(world, BuildingKind.Infirmary);
            }

            Count(world, seen, fevers, tended, patients);
        }

        seen.Fevers = fevers.Count;
        seen.Tended = tended.Count;
        seen.InfirmaryPatients = patients.Count;
        seen.Schooled = world.Villagers.Count(v => v.SchoolTicks > 0);
        seen.ToldByAGraduate = world.Moments.Count(m => m.Title == "A dry year coming");
        seen.HerbsMade = world.Workplaces.Sum(w => w.MadeEverOf(Goods.Herbs));
        seen.RemediesMade = world.Workplaces.Sum(w => w.MadeEverOf(Goods.Remedy));
        seen.Alive = world.Villagers.Count(v => v.Alive);
        seen.People = world.Villagers.Count;

        return (StateHash.Compute(world), StateHash.ComputeIgnoringSkills(world), seen);
    }

    private static void Count(SimWorld world, Coverage seen, HashSet<(int, int)> fevers, HashSet<(int, int)> tended, HashSet<(int, int)> patients)
    {
        bool day = world.Tick % (ulong)world.Config.TicksPerDay == 0;
        foreach (Villager v in world.Villagers)
        {
            if (!v.Alive)
            {
                if (seen.FirstDeathYear < 0 && v.DiedAtTick is not null)
                {
                    seen.FirstDeathYear = world.Clock.Year;
                }

                continue;
            }

            seen.PupilTicks += v.IsPupil ? 1 : 0;
            seen.WellTicks += v.State == VillagerState.DrawingWater ? 1 : 0;
            seen.RiverTicks += v.State == VillagerState.DrawingAtTheRiver ? 1 : 0;
            if (v.FeverDay > 0)
            {
                fevers.Add((v.Id, v.FeverYear));
            }

            // Tended by another: a herbalist who doses her own fever sets TendedBy to herself (SimWorld.Fever), and counting that
            // kept this guard green with tending another knocked out (D1218's red-check).
            if (v.TendedBy != 0 && v.TendedBy != v.Id)
            {
                tended.Add((v.Id, v.FeverYear));
            }

            if (v.State == VillagerState.SickInBed && v.BedAt != 0 && world.FindWorkplace(v.BedAt) is Workplace bed && SimWorld.IsAnInfirmary(bed))
            {
                patients.Add((v.Id, v.FeverYear));
            }

            if (day && v.PlainSeasons > 0)
            {
                seen.PlainDays++;
            }
        }

        seen.TeacherTicks += world.Workplaces.Any(w => w.Kind == JobKind.Teacher && !w.IsSite && w.WorkerIds.Count > 0) ? 1 : 0;
        seen.Withered = Math.Max(seen.Withered, world.WitheredTiles.Count);
        seen.Blighted = Math.Max(seen.Blighted, world.BlightedTiles.Count);
        seen.Fires = Math.Max(seen.Fires, world.FireMarks.Count);
        if (day)
        {
            seen.DryDays += world.DryYearNow ? 1 : 0;
            seen.CarterDays += world.Carter is not null ? 1 : 0;
        }
    }

    /// <summary>The first tile outward from the founding where <paramref name="kind"/> can be marked, marked; false if none.</summary>
    private static bool MarkNearTheFounding(SimWorld world, BuildingKind kind)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 3; radius < 30; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var tile = new GridPos(site.X + dx, site.Y + dy);
                    if (world.CanBuildAt(kind, tile).Allowed && world.Mark(kind, tile).Allowed)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>The nearest clear ground for a farmhouse whose whole field (four tiles round) no well or the river waters.</summary>
    private static GridPos GroundNoWellWaters(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 4; radius < 40; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (!world.HasSomethingToHarvest(at) && world.CanBuildAt(BuildingKind.Farmhouse, at).Allowed && NoneWatered(world, at))
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("No ground out of every well's reach for the second field.");
    }

    private static bool NoneWatered(SimWorld world, GridPos at)
    {
        for (int dy = -4; dy <= 4; dy++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                if (world.IsWatered(new GridPos(at.X + dx, at.Y + dy)))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

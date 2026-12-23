namespace Kith.Sim.World;

/// <summary>The four seasons, in order. Winter is the one with teeth.</summary>
public enum Season
{
    Spring = 0,
    Summer = 1,
    Fall = 2,
    Winter = 3,
}

/// <summary>What the calendar decides, asked of the season rather than listed at call sites.</summary>
/// <remarks>
/// <b>Deliberately the same shape as <see cref="TerrainRules"/></b>, which is this project's
/// existing answer to the same problem: a rule about a value belongs with the value, not
/// repeated at eleven call sites where one of them eventually gets it backwards.
/// </remarks>
public static class SeasonRules
{
    /// <summary>
    /// Nothing can be picked in winter, which is what makes it the year's pressure.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Food scarcity was winter's <em>only</em> weapon in Phase 0, whose spec ruled out
    /// "a second overlapping death system" by name. D17 reversed that deliberately once
    /// there were households to heat, so cold is now a second axis — see
    /// <see cref="Villager.Cold"/> and <see cref="CauseOfDeath.Cold"/>. The half of the
    /// Phase 0 reasoning that did not expire is that a death must never be ambiguous
    /// between the two.
    /// </para>
    /// <para>
    /// <b>This was <c>FoodSource.IsGatherable</c> until D159</b>, and it was the only live
    /// member of a class whose other half — a position and a yield — belonged to Phase 0's
    /// single berry patch and had been dead since step C retired it. Reading
    /// <c>FoodSource.IsGatherable(season)</c> asked a berry patch a question in a game that
    /// no longer has berry patches.
    /// </para>
    /// </remarks>
    public static bool IsGatherable(Season season) => season != Season.Winter;

    /// <summary>Spring, and only spring — the year's one commitment (D161).</summary>
    /// <remarks>
    /// <b>⚠️ A missed sowing is a missed year, and that is the mechanic rather than a
    /// harshness.</b> If a field could be sown in summer, spring would stop being a decision
    /// and the calendar would stop having a shape — which is the whole thing
    /// <c>crops-and-orchards.md</c> exists to give the year. It is only fair because the
    /// village says so early and loudly (§5.1, §1.1, D88).
    /// </remarks>
    public static bool IsSowing(Season season) => season == Season.Spring;

    /// <summary>Autumn, and only autumn. What fall is <em>for</em>.</summary>
    /// <remarks>
    /// The counterweight to <see cref="IsSowing"/>: a standing crop that is not taken in autumn
    /// is taken by winter instead (Joe — *use it or lose it*).
    /// </remarks>
    public static bool IsReaping(Season season) => season == Season.Fall;

    /// <summary>
    /// The season as the player reads it: <i>Autumn</i>, never the enum's <i>Fall</i> (the screens review, finding 19,
    /// D1286) — the build cards and the wild said autumn while every date said Fall. The enum keeps its name: saves and
    /// the season icons are keyed by it.
    /// </summary>
    public static string Named(Season season) => season == Season.Fall ? "Autumn" : season.ToString();

    /// <summary>Every season but winter — a forester's saplings go into ground that is not frozen (D728).</summary>
    /// <remarks>
    /// <para>
    /// Joe, 2026-11-11: <i>"should a forester plant trees in the winter? seems weird. am i wrong?"</i> He was not. Real
    /// planting is done in the dormant season, but never in frozen ground, and this game's winters are white. So a
    /// forester with nothing to fell is a spare hand in winter, as a farmer is (`crops-and-orchards.md §5`).
    /// </para>
    /// <para>
    /// <b>Felling is not asked this</b>: timber is cut all year, and winter is when wood is cut. The economy had
    /// already assumed it — <c>VillageEconomy.YearsToRewoodOnesGround</c> budgets planting on the gatherable
    /// three-quarters of the year — and the behaviour planted in all four (`forests-and-gathering.md §10`).
    /// </para>
    /// </remarks>
    public static bool IsPlanting(Season season) => season != Season.Winter;
}

/// <summary>What a villager is doing right now.</summary>
public enum VillagerState
{
    Idle,
    TravelingToFood,
    Gathering,
    TravelingHome,
    TravelingToTrees,
    Cutting,
    Resting,
    Dead,

    /// <summary>Walking to the woodcutter's hut.</summary>
    TravelingToHut,

    /// <summary>Splitting logs into firewood at the hut (D29).</summary>
    MakingFirewood,

    /// <summary>Hauling a load to a store building (D30).</summary>
    HaulingToStore,

    /// <summary>Walking to a store to collect what the household is short of (D30).</summary>
    FetchingFromStore,

    /// <summary>Breaking off work to get to a fire before the cold does for them (D45).</summary>
    SeekingShelter,

    /// <summary>A marketer walking to pick up goods that are in the wrong place (D14).</summary>
    CollectingForMarket,

    /// <summary>
    /// A marketer carrying a load to the <b>market's own store</b>
    /// (`storage-and-distribution.md §14.8`, D197).
    /// </summary>
    /// <remarks>
    /// <b>Its own state rather than a variant of <see cref="HaulingToStore"/>, for the reason
    /// <see cref="HaulingToFarm"/> is one:</b> `HaulingToStore` re-asks *"which store is nearest
    /// with room?"* on every tick of the walk, so a marketer who picked up at the granary would
    /// re-target the granary and put the load straight back. **This leg has a destination that
    /// was chosen when it was planned**, which is the same rule the collect and deliver legs
    /// already follow — *re-deciding mid-walk let a marketer shuttle between two sources for
    /// ever and complete nothing.*
    /// </remarks>
    StockingTheMarket,

    /// <summary>A builder fetching materials for a site the player marked out (D43).</summary>
    FetchingMaterials,

    /// <summary>A builder raising a marked building.</summary>
    Building,

    /// <summary>Clearing a tile the village painted for harvest (D87).</summary>
    /// <remarks>
    /// <b>Not a job, and that is the point.</b> This is what an able adult does when their
    /// own work has nothing for them this tick — a laborer who holds no job at all, or a
    /// forester in a winter with no timber wanted, or a woodcutter whose yard is empty.
    /// Their primary work always comes first (Joe, D87); this is helping out on the side.
    /// </remarks>
    Clearing,

    /// <summary>Fetching a load somebody left on the ground and taking it to a store (D96).</summary>
    /// <remarks>
    /// <b>Its own errand, and it has to be.</b> Goods on the ground are supply-invisible, so
    /// nothing can pull them in the way <em>"the village wants more food"</em> pulls a
    /// forager — that question reads stores. The errand is stated from the other end instead:
    /// <em>there is a load lying about; take it to a store.</em> That is D66's missing hauling
    /// arriving a second time, and unlike the first it needs no construction site to exist.
    /// Like <see cref="Clearing"/> it is what somebody does when their own work has nothing
    /// for them this tick.
    /// </remarks>
    TidyingGround,

    /// <summary>Walking out to a tile of the farm's own ground (`crops-and-orchards.md`).</summary>
    TravelingToField,

    /// <summary>Putting a tile of field under seed. Spring's one commitment.</summary>
    Sowing,

    /// <summary>Taking a tile of standing crop. What autumn is for.</summary>
    Reaping,

    /// <summary>
    /// At the water with a line in — <b>the one kind of work winter does not stop</b>.
    /// </summary>
    Fishing,

    /// <summary>
    /// On the way to the water — <b>and it is a state of its own for a reason</b>.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>FISHING FIRST REUSED <see cref="TravelingToFood"/> AND THAT SHIPPED A LIVELOCK.</b>
    /// Two predicates in `BehaviorSystem` read that state as *foraging*: `ErrandKind` maps it to
    /// `JobKind.Forager`, so `HoldsTheJobFor` was false for a fisher and **`GoHome` fired on the
    /// very next tick, every tick** — Joe watched a fisherman walk two steps toward a hut
    /// seventeen tiles off, turn round, eat, rest, and start again for years. And `IsForaging`
    /// meant **winter recalled him**, which is the one season a fishery exists for.
    /// ⭐ *A state is not a label; it is what every predicate in the file will classify it as.*
    /// </remarks>
    TravelingToWater,

    /// <summary>
    /// Carrying a harvest to the farm's own store, which is underfoot (`farm_store_cap`).
    /// </summary>
    /// <remarks>
    /// <b>Its own state rather than a variant of <see cref="HaulingToStore"/>, because the
    /// destination is a different kind of thing.</b> A <c>StoreBuilding</c> and a
    /// <c>Workplace.Store</c> live in two lists with two id spaces (D36's seam), and
    /// <c>StoreForTheLoad</c> answers only about the first. Folding them together would make
    /// this a second way to find a store, which D145 names as the moment a control becomes
    /// unsafe — so the two destinations stay two answers, chosen once, in one place.
    /// </remarks>
    HaulingToFarm,

    /// <summary>Walking to a store the player has asked to be cleared out.</summary>
    /// <remarks>
    /// <b>Its own errand, and it only carries the OUTWARD leg.</b> Once they have an armful the
    /// ordinary carrying logic takes over -- `HaulOrSetDown` walks it to the nearest store that
    /// will have it, and the emptying store refuses everything while the request stands, so the
    /// load can never come straight back. <em>Two rules, no shuttling, and no new hauling
    /// machinery.</em>
    ///
    /// Appended, never renumbered, like every other hashed enum in this project.
    /// </remarks>
    /// <summary>
    /// Out after game — <b>its own state, and that is not tidiness</b>.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>D281 IS WHY THIS IS NOT <see cref="TravelingToFood"/> REUSED.</b> Fishing
    /// walked in that state and TWO predicates read it as foraging: <c>ErrandKind</c> mapped it
    /// to <c>Forager</c>, so <c>HoldsTheJobFor</c> was false for a fisher and the recall fired
    /// **every tick for ever**; and <c>IsForaging</c> meant **winter marched him home**, deleting
    /// the fishery in the season it exists for. *A reused state is a reused classification.*
    /// </remarks>
    TravelingToGame,

    /// <summary>Working a hunt at the lodge — the longest action in the game.</summary>
    Hunting,

    ClearingAStore,

    /// <summary>
    /// Walking to a workplace whose buffer holds an armful of food nobody can eat, to carry it to a
    /// store (D362) — the spare hands' answer to a lodge full of meat beside empty granaries.
    /// </summary>
    /// <remarks>
    /// Like <see cref="TidyingGround"/>: nobody's trade, what somebody does when their own work has
    /// nothing for them. Joe's village starved with 1,780 meat in the lodge because only the
    /// marketer ever carried from a buffer, forty an armful.
    /// </remarks>
    ClearingABuffer,

    /// <summary>
    /// Walking to a store for a tool (D391) — a hand with a job in a tool trade and nothing in it.
    /// </summary>
    /// <remarks>
    /// Nobody's trade, like <see cref="ClearingABuffer"/>: not a work errand, so the recall for a
    /// job no longer held leaves it alone, and the errand's tile is fixed at departure.
    /// </remarks>
    FetchingATool,

    /// <summary>Walking to the smithy to forge (D391).</summary>
    /// <remarks>
    /// ⛔ Its own state rather than <see cref="TravelingToHut"/> reused — that one is read as a
    /// woodcutter's by <c>ErrandKind</c>, and a smith classified as a woodcutter is recalled home
    /// every tick for ever (D281's lesson, a third time).
    /// </remarks>
    TravelingToSmithy,

    /// <summary>At the forge, one tool at a time — the stint (D391).</summary>
    Forging,

    /// <summary>Walking to the household's nearest well for water (D427).</summary>
    /// <remarks>
    /// ⛔ Not <see cref="TravelingToWater"/>, which is the fisher's walk to the river. Its own state
    /// rather than folded into <see cref="DrawingWater"/>, because a slower
    /// <c>travel_ticks_per_unit</c> puts a wait on every step and a walk that shared the action's
    /// state would finish the action mid-walk.
    /// </remarks>
    WalkingToTheWell,

    /// <summary>At the well, drawing water — <c>well_draw_ticks</c>, then home (D427).</summary>
    DrawingWater,

    /// <summary>Walking to a face on the quarry's ground (D434).</summary>
    /// <remarks>
    /// ⛔ Its own state, not <see cref="TravelingToTrees"/> reused — that one is read as a
    /// forester's by <c>ErrandKind</c>, and a quarrier classified as a forester is recalled home
    /// every tick for ever (D281's lesson, a fourth time).
    /// </remarks>
    TravelingToQuarry,

    /// <summary>At the face, cutting stone — the stint (D434, `quarry.md §3.5`).</summary>
    Quarrying,

    /// <summary>Walking to a face on the mine's ground (D449).</summary>
    /// <remarks>⛔ Its own state, not <see cref="TravelingToQuarry"/> reused — D281's lesson a fifth time.</remarks>
    TravelingToMine,

    /// <summary>At the face, digging iron — the stint (D449, `iron-mine.md §3.2`).</summary>
    Mining,

    /// <summary>A summer farmhand walking from the steading to a sown tile to tend it (D511).</summary>
    /// <remarks>
    /// ⛔ Not <see cref="TravelingToField"/> reused — that one arrives as a sow or a reap and is read
    /// as a farmer's work errand by <c>ErrandKind</c>. Tending is the look only: not work, no skill,
    /// no recall (`specs/work-from-the-steading.md §5`).
    /// </remarks>
    WalkingOutToTend,

    /// <summary>On a sown tile, tending it — <c>tend_ticks</c>, then back to the steading (D511).</summary>
    Tending,

    /// <summary>Walking back to the steading after a tend, to rest there (D511).</summary>
    /// <remarks>
    /// ⛔ <b>Not <see cref="TravelingHome"/>, and the reason is the skill clock.</b>
    /// <c>SkillSystem.OutOnTheWork</c> counts the walk home as work — and a tend walked back as
    /// <c>TravelingHome</c> would grow farming skill all summer, skill bites yield, and a look would
    /// have moved the harvest.
    /// </remarks>
    WalkingBackToTheSteading,

    /// <summary>
    /// ⭐ Walking to the hut of a batch trade they hold a seat at — the mill, the oven, the tailor's shop, the workshop, or a
    /// modder's (W1, Joe's call A, D792; `batch-trade.md §7`). <b>Whose batch it is is <see cref="Villager.BatchTrade"/></b>,
    /// beside the state: the state cannot say it, and the D281 recall reads it.
    /// </summary>
    /// <remarks>
    /// Was four states, one a trade (<c>TravelingToMill</c>, <c>TravelingToBakery</c>, <c>TravelingToTailor</c>,
    /// <c>TravelingToWorkshop</c>); an old save's names are read as this and the trade (<c>Villager.FromSave</c>). Number 41,
    /// the miller's old walk.
    /// </remarks>
    TravelingToABatch,

    /// <summary>
    /// ⭐ At a batch trade's hut, turning one good into another a batch at a time — the stint (W1, D792). Was
    /// <c>Grinding</c>, <c>Baking</c>, <c>Sewing</c> and <c>Making</c>. Number 42.
    /// </summary>
    WorkingABatch,

    // ⛔ 43 AND 44 ARE RETIRED (W1, D792) — the baker's old walk and work — AND NEVER REUSED. The state is hashed as its
    // number (`StateHash`), so every state after them keeps the number it shipped with, and only a village with a batch hut
    // in it hashes differently. 53–56 likewise, below.

    /// <summary>
    /// Out to a pasture tile and cutting it for hay — the herdsman's growing seasons (D593, `livestock.md §0.1`).
    /// </summary>
    CuttingHay = 45,

    /// <summary>To the barn for an armful of hay to feed out (D593).</summary>
    FetchingHay,

    /// <summary>Carrying the hay out to the herd and putting it out — winter's work, outdoors (D593).</summary>
    FeedingTheHerd,

    /// <summary>At the barn, culling a beast the pasture cannot hold (D593; Joe, D588: meat and leather).</summary>
    Culling,

    /// <summary>To the store that holds a good the village sells, for an armful above the keep (D594, `trade.md §4.5`).</summary>
    CollectingForThePost,

    /// <summary>Carrying goods to sell down to the trading post (D594).</summary>
    StockingThePost,

    /// <summary>To the trading post for what a boat left, to carry it home (D594).</summary>
    FetchingFromThePost,

    /// <summary>
    /// To the store that holds a coat, for one of their own (D659, `clothing.md §3.3`) — the tool's errand one good
    /// over, and every adult's rather than a trade's.
    /// </summary>
    FetchingACoat,

    // ⛔ 53–56 ARE RETIRED (W1, D792) — the tailor's and the carpenter's old walks and work — AND NEVER REUSED (see 43).

    /// <summary>
    /// To the store that holds a handcart, for the household's own (`handcart.md §3`, Slice H) — the coat's errand one
    /// good over, and the household's rather than the person's: one fetcher a household, none once it has one.
    /// </summary>
    FetchingAHandcart = 57,

    /// <summary>Pushing the household's new handcart home from the store, to park it at the door (`handcart.md §3`).</summary>
    PushingAHandcart,

    /// <summary>
    /// ⭐ THE MARKETER'S FIRST LEG (`handcart.md §13.2a`; Joe, 2026-11-06: <i>"have the marketer's day begin with a walk to
    /// the market so the cart gets used on nearly every trip"</i>): a marketer deciding away from the market — at home after a
    /// rest, or at the store a haul ended at — with an errand to run and the market's cart parked at its door walks to the
    /// market first, empty-handed, and sets out from there with the cart. D693 measured half the counter trips beginning
    /// away from the door and going on foot; this is the leg that puts the cart under them.
    /// </summary>
    WalkingToTheMarket,

    /// <summary>Walking to the school — a pupil to their place, a teacher to their seat (D754, `school-and-education.md §12`).</summary>
    WalkingToSchool,

    /// <summary>A pupil at the school, a lesson at a time (D754).</summary>
    AtSchool,

    /// <summary>A teacher at the school, a lesson at a time (D754).</summary>
    Teaching,

    /// <summary>Walking to the river bank for the household's water, where no well is nearer (D779, `water-need.md §5` step 3).</summary>
    /// <remarks>⛔ Not <see cref="TravelingToWater"/>, the fisher's walk, nor <see cref="WalkingToTheWell"/>: the art lane draws the
    /// bank and the well apart (`water-need.md §4`), and the arrival must know which it is checking. At the end of the list, so
    /// no state already saved or hashed changes its number.</remarks>
    WalkingToTheRiver,

    /// <summary>At the river bank, drawing water — <c>well_draw_ticks</c>, then home (D779).</summary>
    DrawingAtTheRiver,

    /// <summary>
    /// Gone from the valley, unsettled two years (W2 step 5, `morale.md §13.2`): a fate beside <see cref="Dead"/> — not alive, not
    /// dead. At the end of the list, so no state already saved or hashed changes its number.
    /// </summary>
    Left,

    /// <summary>
    /// Walking to the tavern of an evening (W3, `tavern.md §5.4b`) — an errand offered where a rest at home would begin, as
    /// the well's is; or a keeper walking to their tavern. At the end of the list, so no state saved or hashed moves.
    /// </summary>
    WalkingToTheTavern,

    /// <summary>An evening at the tavern — <c>tavern_sit_ticks</c>, one ale drunk, warm inside — then home (W3).</summary>
    AtTheTavern,

    /// <summary>A tavern keeper walking to the store that holds ale, empty-handed (W3, `tavern.md §5.4a`, Joe's call 3a).</summary>
    FetchingAle,

    /// <summary>A tavern keeper carrying an armful of ale from the store to the tavern (W3, call 3a).</summary>
    CarryingAle,

    /// <summary>A tavern keeper keeping the tavern — the teacher's lesson's shape, a day, then home (W3).</summary>
    KeepingTheTavern,

    /// <summary>
    /// Walking to the library for paper (`library-borrowing.md §5.1`) — an errand offered where a rest at home would begin, the
    /// tavern evening's shape. At the end of the list, so no state saved or hashed moves.
    /// </summary>
    WalkingToTheLibrary,

    /// <summary>At the library taking paper — <c>library_sit_ticks</c>, then home with it in hand (§5.1).</summary>
    AtTheLibrary,

    /// <summary>A groundskeeper walking to where one of the dead lies, to take them up (W4, `cemetery.md §6.2`). Appended.</summary>
    FetchingTheDead,

    /// <summary>A groundskeeper carrying one of the dead to the cemetery — nothing else in the arms (§6.2).</summary>
    CarryingTheDead,

    /// <summary>Digging the grave and laying them to rest — <c>grave_dig_ticks</c> and <c>grave_fill_ticks</c> (§6.2).</summary>
    Burying,

    /// <summary>A groundskeeper keeping the cemetery — a day of it, then home, the tavern keeper's shape (§6.1, D905).</summary>
    KeepingTheCemetery,

    /// <summary>One of the family walking to the grave of one of their own (W4, `cemetery.md §6.3`; Joe's call 4 a).</summary>
    WalkingToTheGrave,

    /// <summary>Standing at the grave a day, then home. It changes nothing (§6.3).</summary>
    AtTheGrave,

    /// <summary>
    /// ⭐ Ill, at home, in bed (W6, `health.md §5.5`) — <c>health_sick_days</c> of it, then up again. A visible absence, never a
    /// slower pace (D207): they eat as anyone does, keep their job and do none of it.
    /// </summary>
    SickInBed,

    /// <summary>The herbalist walking to a wooded tile in the hut's ring to gather herbs (W6 piece 2, `health.md §6.2`).</summary>
    WalkingToTheHerbs,

    /// <summary>The herbalist gathering herbs, stooped, with a sickle and a trug (A331).</summary>
    GatheringHerbs,

    /// <summary>The herbalist carrying the herbs back to the hut's shelf.</summary>
    CarryingHerbs,

    /// <summary>The herbalist to the hut for a remedy, someone fevered waiting (W6 piece 2, `health.md §6.3`).</summary>
    FetchingARemedy,

    /// <summary>The herbalist walking to a fevered patient's home with a remedy.</summary>
    WalkingToTheSick,

    /// <summary>
    /// ⭐ The herbalist at a fevered patient's bedside, a day — indoors at the patient's home (A331). Not <see cref="Tending"/>,
    /// which is the farmhand's in a sown field (D956).
    /// </summary>
    TendingTheSick,

    /// <summary>
    /// ⭐ The herbalist waiting at the hut in winter, ready for the sick — a tick at a time, so a fever is seen the tick it begins
    /// (Joe's call 13(a), D960, `health.md §6.3`). Walking there too, as the groundskeeper's keeping is. Appended.
    /// </summary>
    WaitingAtTheHut,

    /// <summary>
    /// ⭐ A well grown-up walking to the herbalist's hut for a remedy for someone fevered at home (Joe's call 16(a), D961) — or
    /// carrying back one nobody needed. Appended.
    /// </summary>
    FetchingARemedyForHome,

    /// <summary>A well grown-up bringing a remedy home to someone fevered there (call 16(a)). Appended.</summary>
    BringingARemedyHome,

    /// <summary>
    /// ⭐ An infirmary's herbalist walking to a herbalist's hut for remedies for its beds (W6 piece 3, Joe's call 11, D987); home
    /// with them as <see cref="CarryingHerbs"/>. Appended.
    /// </summary>
    StockingTheBeds,

    /// <summary>
    /// ⭐ A herdsman shearing the flock, a head at a time, in summer (W10, `warm-clothing.md §5.3`) — out where each sheep grazes
    /// from D1059, at the fold since D1064 (`SimWorld.ShearingFold`). Appended.
    /// </summary>
    Shearing,

    /// <summary>
    /// ⭐ A herdsman tending a beast of his herd where it grazes, spring to autumn, when the herd's work is done (D1060, Joe's call 14,
    /// `warm-clothing.md §12.4`): the look only, as a farmer's tending (D511) — nothing made, grown or learned. Appended.
    /// </summary>
    TendingTheHerd,

    /// <summary>
    /// ⭐ Walking to the fountain for the midsummer gathering (W12, `specs/gifts.md §5.3`) — offered where a rest at home would begin,
    /// the grave visit's shape. Appended.
    /// </summary>
    WalkingToTheFountain,

    /// <summary>⭐ At the midsummer gathering — <c>midsummer_stay_ticks</c> round the fountain with the village, then home (§5.3).</summary>
    AtTheGathering,

    /// <summary>
    /// ⭐ A herbalist walking to herbs or remedies lying on the ground, to carry them to the hut (D1161, Joe's Willowdale note 12): no
    /// store building takes either, so the tidy errand never will. Appended.
    /// </summary>
    FetchingHerbsOffTheGround,

    /// <summary>
    /// ⭐ Walking to the chapel for a service (7B, `specs/faith-chapel.md §5.4`) — offered where a rest at home would begin, the
    /// tavern evening's shape. Appended.
    /// </summary>
    WalkingToTheService,

    /// <summary>⭐ At the service — <c>chapel_sit_ticks</c> at the chapel, then home (7B, §5.4). Appended.</summary>
    AtTheService,

    /// <summary>⭐ A priest leading the services at their chapel, a day at a time (7B, §5.3) — the tavern keeper's day. Appended.</summary>
    LeadingTheServices,

    /// <summary>⭐ A beekeeper walking to their apiary (7C, `orchards-bees.md §5.6`). Appended.</summary>
    WalkingToTheHives,

    /// <summary>⭐ A beekeeper tending the hives, a day at a time, in spring and summer (7C, §5.6). Appended.</summary>
    TendingTheHives,

    /// <summary>⭐ Walking out through the gate to a bed of the household's kitchen garden (7D, `fields-garden.md §5.2`). Appended.</summary>
    WalkingToTheGarden,

    /// <summary>⭐ Sowing a garden bed in spring, or lifting one in autumn (7D, §5.2). Appended.</summary>
    InTheGarden,

    /// <summary>⭐ A tavern keeper walking to a store for the pot, empty-handed (7G, `kitchen.md §5.4`) — <see cref="FetchingAle"/>'s shape. Appended.</summary>
    FetchingForThePot,

    /// <summary>⭐ A tavern keeper carrying an armful of food to the tavern's pot (7G, §5.4). Appended.</summary>
    CarryingToThePot,

    /// <summary>
    /// ⭐ Walking out to the midwinter fire (D1324, `specs/minstrels-and-bonfire.md §4`) — offered where a rest at home would begin,
    /// the midsummer gathering's shape. Appended.
    /// </summary>
    WalkingToTheMidwinterFire,

    /// <summary>⭐ Standing round the midwinter fire — <c>midwinter_fire_stay_ticks</c> beside a lit hearth, then home (D1324). Appended.</summary>
    AtTheMidwinterFire,

    /// <summary>⭐ A laborer walking to a store for a holding pen's feed (`holding-pen.md §5.3`). Appended.</summary>
    FetchingFeed,

    /// <summary>⭐ A laborer carrying an armful of hay or grain to a holding pen (`holding-pen.md §5.3`). Appended.</summary>
    CarryingFeed,

    /// <summary>
    /// ⭐ A child out with a parent at the parent's work (`family.md §5.1`, D1373) — walking beside them, standing beside them, home when
    /// their work is done (<see cref="Villager.TagAlongWith"/>). Appended.
    /// </summary>
    TaggingAlong,
}

/// <summary>
/// Coarse bands of physical decline, used to narrate the turn of a life once
/// rather than every tick.
/// </summary>
public enum VigourStage
{
    /// <summary>Working at full strength.</summary>
    Prime = 0,

    /// <summary>Past their peak — the same work takes more trips.</summary>
    Slowing = 1,

    /// <summary>Visibly failing. Every winter is now a question.</summary>
    Frail = 2,
}

/// <summary>
/// What a villager is capable of, derived from age.
/// </summary>
/// <remarks>
/// Childhood exists from Phase 1 rather than Phase 0 because it only makes sense
/// once there is a household to depend on — a frail child alone is just an
/// unsurvivable opening (decision D13).
/// </remarks>
public enum LifeStage
{
    /// <summary>Too young to work. Eats from the household store and gives nothing back.</summary>
    Child = 0,

    /// <summary>Working age.</summary>
    Adult = 1,

    /// <summary>Still working, but visibly declining — see <see cref="VigourStage"/>.</summary>
    Elder = 2,
}

/// <summary>How a villager's life ended.</summary>
public enum CauseOfDeath
{
    /// <summary>Still alive.</summary>
    None,

    /// <summary>Ran out of food. The failure arc.</summary>
    Starvation,

    /// <summary>Lived a full life. The good arc.</summary>
    OldAge,

    /// <summary>
    /// Froze. The household ran out of firewood in winter (D29).
    /// </summary>
    /// <remarks>
    /// Phase 0 refused a second death system on the grounds that winter's danger
    /// should be food and nothing else. Reversing that is deliberate, and the
    /// condition attached to the reversal is that a death must never be <em>ambiguous</em>
    /// between this and <see cref="Starvation"/> — see <c>MortalitySystem</c>.
    /// </remarks>
    Cold,

    /// <summary>
    /// A winter's fever, untended (W6 piece 2, `health.md §6.1`): only the weak — the run down, the old, the under-fives — and
    /// only from the fever's crisis. Appended: the number is the save's.
    /// </summary>
    Fever,
}

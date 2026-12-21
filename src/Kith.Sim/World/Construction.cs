using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>The ids that stay in <see cref="BuildingKind"/> after their building left the game (D571).</summary>
/// <remarks>
/// ⛔ A kind is hashed by position and saved by number, so a removed building's id is never renumbered and never
/// reissued — it ships no row, the catalogue's slot is null, and the missing-id check lets it be. Named once, here.
/// </remarks>
public static class BuildingKinds
{
    /// <summary>Whether <paramref name="kind"/> is a retired id — one that ships no row and may be absent from any catalogue.</summary>
    public static bool IsRetired(BuildingKind kind) => kind == BuildingKind.Longhouse;

    /// <summary>Whether <paramref name="kind"/> is one of the three houses (`house-tiers.md §4.1`) — the cabin, the cottage, the manor.</summary>
    public static bool IsDwelling(BuildingKind kind) => kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor;

    /// <summary>
    /// Where a house stands on the ladder (`house-tiers.md §4.5`): the cabin 0, the cottage 1, the manor 2 — what a
    /// rebuild compares, so a manor is never "rebuilt" as a cottage. −1 for anything that is not a house.
    /// </summary>
    public static int TierOf(BuildingKind kind) => kind switch
    {
        BuildingKind.Home => 0,
        BuildingKind.Cottage => 1,
        BuildingKind.Manor => 2,
        _ => -1,
    };
}

/// <summary>What the player can put up.</summary>
/// <remarks>
/// Deliberately a small closed set rather than "any building". Forage sites and tree
/// stands are terrain — you find them, you do not build them — and homes are not here
/// either, because the player paints a residential zone and the village builds inside
/// it (D42) rather than placing houses one at a time.
/// </remarks>
public enum BuildingKind
{
    Granary = 0,
    Warehouse = 1,
    Market = 2,
    WoodcutterHut = 3,

    /// <summary>
    /// A storage pile — cleared ground with goods stacked on it (D76).
    /// </summary>
    /// <remarks>
    /// <b>The one building that costs nothing</b>, and the first the player places.
    /// <b>⚠️ That sentence used to carry a warning that is now spent</b>, and the reason is worth
    /// keeping: <see cref="BuildingRecipe.For"/>'s default arm once handed out the woodcutter's
    /// hut's recipe, so <em>a pile silently cost 25 logs</em> — which would have deleted the
    /// entire reason it exists. <b>The cost is a row now</b> (`specs/buildings-catalog.md`), and a
    /// building nobody has priced throws rather than becoming a hut.
    /// </remarks>
    Pile = 4,

    /// <summary>
    /// A house — and it is a construction site like everything else now (Joe, D102).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The one inconsistency `specs/cold-start.md §7.1b` has been carrying since Joe's
    /// second run</b>: <em>"they built homes (immediate builds btw, not a visual timed thing
    /// like other buildings)"</em>. `HouseTheRoofless` and `FormNewHouseholds` took the timber
    /// and set `HomePosition` in a single tick, where every other building is marked, hauled
    /// to and worked on. That hid what a house costs, and — worse — meant houses never
    /// competed with anything for builders, which is exactly the distortion that made winter 1
    /// look winnable when it was not.
    /// </para>
    /// <para>
    /// <b>Still not player-placed</b>, and that is D42's settled division rather than an
    /// oversight: the player paints the neighbourhood and the sim picks the tile, because
    /// `MaxHomeToWorkTiles` is the bound the whole food economy is derived against. What
    /// changes is that the house the sim chose now has to be <em>built</em>.
    /// </para>
    /// </remarks>
    Home = 5,

    /// <summary>
    /// A builder's hut — where the village's builders work from (D64, D108).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>It changes what a construction site IS.</b> Joe: <em>"a construction site is a place
    /// that builders should treat as errands. If there is an incomplete construction site on the
    /// map and an active/staffed builder's hut, then the builders' priority should be completing
    /// the construction site."</em> A site stops being somewhere people are assigned and becomes
    /// a job of work the hut's crew walks out to, taken in build-queue order (D105).
    /// </para>
    /// <para>
    /// <b>Free and instant, like the pile (Joe).</b> It is the one building that must exist
    /// before any other can be raised, so charging timber for it would be the same circle the
    /// pile exists to avoid. Its cost is the ground it stands on and the hands the player puts
    /// in it.
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — the same rule <see cref="Goods"/> and
    /// <see cref="JobKind"/> carry, for the same reason.
    /// </para>
    /// </remarks>
    BuilderHut = 6,

    /// <summary>
    /// A gatherer's hut — where food comes from, and the first building whose yield
    /// depends on the ground around it (`specs/forests-and-gathering.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ It has a ring, and the trees inside it decide what a trip is worth</b> (Joe):
    /// <em>"the gatherer's hut should have a maximum gatherable area in a ring and workers
    /// cannot gather outside that ring — the number of trees/forest in the circle has a
    /// relation to the volume of food gathered. Less trees = less food."</em>
    /// </para>
    /// <para>
    /// <b>That is what makes the harvest brush cost something.</b> Until now felling was free
    /// money — paint trees, get logs. Timber and food come out of the same wood now, so a
    /// player clearing the ground beside their gatherers is spending food to get logs and can
    /// see themselves doing it. §2.3's *"every escalating problem should be back-traceable to
    /// something the player did"*, arriving out of a system built for another reason.
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — the same rule <see cref="Goods"/> and
    /// <see cref="JobKind"/> carry, for the same reason.
    /// </para>
    /// </remarks>
    GathererHut = 7,

    /// <summary>
    /// A forester's hut — a wood somebody keeps, rather than one they only ever take from
    /// (`specs/forests-and-gathering.md`, D86).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ It is the first workplace that can PUT SOMETHING BACK.</b> Joe: <em>"foresters can
    /// plant trees/forests in a painted area — this will allow the user to sculpt their forests
    /// to their own desires."</em> Every other job in this game consumes or converts; a forester
    /// with the planting mode on is the only one that makes the valley richer than they found
    /// it.
    /// </para>
    /// <para>
    /// <b>And that is what makes over-clearing recoverable rather than terminal</b>, which
    /// §0.1 requires of any mistake: *"you lose villagers, not runs"*. It is the safety net that
    /// has to exist before the thickets can retire, because after that a felled ring is a
    /// village with no food.
    /// </para>
    /// <para>
    /// ⚠️ <b>Planting ships UNGATED (Joe), overturning `building-placement.md §12.5(3)` and
    /// `professions.md §6.2`</b>, which held it behind the managed-forestry unlock. The cost is
    /// named in `forests-and-gathering.md §6`: §2.7's headline unlock-by-doing example loses its
    /// content, and the node survives with different content — a debt taken on purpose.
    /// </para>
    /// </remarks>
    ForesterHut = 8,

    /// <summary>
    /// A farmhouse — the steading a painted field is worked from
    /// (`specs/crops-and-orchards.md §3`, D161).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ A FARM IS A FORESTER'S HUT WITH A DIFFERENT VERB, and that closes an open
    /// question rather than dodging it.</b> `buildings-plan.md §8.1` argued fields should be
    /// brushes rather than a building with a radius and left the resolution open —
    /// <em>"likely a zone plus a small steading that is the workplace, worth deciding
    /// deliberately rather than by default"</em>. Decided: exactly that, and it costs no new
    /// mechanic, because a workplace whose extent is painted work ground already exists (D86,
    /// D118) and its brush is already a standing instruction rather than a one-off order
    /// (D127).
    /// </para>
    /// <para>
    /// <b>What that buys on day one, stated so it is not re-litigated:</b> the work-ground
    /// allowance, the overstretched warning, the labour quota, the idle ring (D147), the
    /// refusal sentences (D43) and the build queue all apply, because they are properties of
    /// <em>a workplace with painted ground</em> rather than of forestry.
    /// </para>
    /// <para>
    /// <b>⭐ And it is where <c>Workplace.Store</c> comes alive</b> —
    /// `professions.md §4`'s fifth element, on the type since D30 and never once written to.
    /// A harvest is exactly the case that needs a local buffer: reaping is bursty and the
    /// granary is across the village. See <c>SimConfig.FarmStoreCap</c>.
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — the same rule <see cref="Goods"/> and
    /// <see cref="JobKind"/> carry, for the same reason.
    /// </para>
    /// </remarks>
    Farmhouse = 9,

    /// <summary>
    /// A library — where a technique outlives the person who worked it out
    /// (`specs/tech-tree.md §7c`, Phase 4 slice 2).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE FIRST BUILDING THAT IS NEITHER A STORE, A WORKPLACE NOR A HOME</b>, and the first
    /// whose point is not production at all. It holds <em>records</em>: a hard number of shelves,
    /// one technique each, no bundling.
    /// </para>
    /// <para>
    /// <b>⛔ IT IS A BUILDING, AND THAT WAS A CONTRADICTION TO RESOLVE RATHER THAN A GIVEN.</b>
    /// `content-inventory.md` finding 3 found three sources disagreeing, **two of them Joe's own
    /// words at different times** — `tech-tree.md §7c` gives it a building, `buildings-plan.md §6`
    /// cut it as *"not a building, the room the scriptorium's output lives in"*, and **D196 says
    /// *"the next woodcutter can spend idle time in the library"***. The cut is void on its own
    /// terms: it cut the library because it was a room inside the scriptorium, and **D204 took the
    /// scriptorium off the path entirely.** *A room inside a building nobody is building is not a
    /// room.*
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — the same rule <see cref="Goods"/>, <see cref="JobKind"/>
    /// and the buildings catalogue all carry.
    /// </para>
    /// </remarks>
    Library = 10,

    /// <summary>
    /// A town hall — the monument the village raises to the people who founded it, and the place
    /// it afterwards keeps its own records (`specs/town-hall.md`, `tech-tree.md §7f`, D251, D252).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE FIRST SINGLETON IN THE GAME</b> (D38; `building-placement.md` has listed the town
    /// hall as <em>the</em> example of a build-once building since long before one existed). Every
    /// other kind is multi-instance, so the refusal sentence for a second one is genuinely new
    /// machinery rather than an existing rule applied.
    /// </para>
    /// <para>
    /// <b>⛔ AND IT IS NOT A KNOWLEDGE BUILDING WITH EXTRAS</b> (D251, Joe). Knowledge is about a
    /// fifth of it: it also <b>widens the nomads</b> (D563 — they knock on their own clock, and come more
    /// often and a family larger once the hall stands; D251's <em>triggers</em> is amended), <b>itemises
    /// everything the village has ever met</b> — crops, animals, techniques, buildings, <em>"in a collectors' sort of way"</em> —
    /// and carries the <b>charts</b>. §8's knowledge screen is one tab. <em>A session that builds
    /// "the knowledge screen, in a building" has built the wrong thing.</em>
    /// </para>
    /// <para>
    /// <b>⭐ It produces no food, no goods and no labour</b>, which makes it the first building in
    /// this game whose entire output is information about yourself — and the reason it is
    /// <b>given</b> rather than bought: <em>nobody sells you a monument to your own dead.</em>
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — the same rule <see cref="Goods"/>, <see cref="JobKind"/>
    /// and the buildings catalogue all carry.
    /// </para>
    /// </remarks>
    TownHall = 11,

    /// <summary>
    /// A hut on the riverbank — <b>the first building that gives the river a purpose</b>.
    /// </summary>
    /// <remarks>
    /// <b>⛔ THE FIRST BUILDING WITH A POSITIVE TERRAIN REQUIREMENT.</b> Every refusal in
    /// <c>CanBuildAt</c> until now was either an impossibility (water, occupied, off-map,
    /// unreachable) or a warn-and-allow; *"it must touch water"* is a fourth kind.
    /// <para>
    /// ⭐ `pathfinding-and-water.md §12` records that the village always forms away from the
    /// river — *"the river is scenery again; it is just enforced scenery now."* **This is what
    /// stops that being true.**
    /// </para>
    /// </remarks>
    FishingHut = 12,

    /// <summary>
    /// Where hunters work — <b>and the second building whose placement asks about the ground</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The fishing hut must touch water; this one needs <b>forest within its reach</b>, because
    /// game lives in the woods (Joe). Two different mistakes get two different sentences (D43).
    /// </para>
    /// <para>
    /// ⛔ <b>IT HAS NO <c>GatheringRadius</c>, AND THAT IS LOAD-BEARING.</b> <c>SharersOf</c>
    /// asks <c>GatheringRadius &gt; 0</c> and deliberately never asks <c>JobKind</c>, so a lodge
    /// given a ring would silently start <b>competing with forager huts over TREES</b>. Game is
    /// not wood. It carries <c>HuntingRadius</c> instead — see `specs/hunting.md §3`.
    /// </para>
    /// </remarks>
    HunterLodge = 13,

    /// <summary>
    /// ⛔ <b>Retired (D571).</b> The longhouse — D320's three-by-one store, the first building that was not one tile;
    /// D566's nomads' house — was removed after play (Joe, D568: <i>"longhouse should be removed from the game"</i>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The id stays, ships no row, is never renumbered and never reissued</b> — kinds are hashed by position and
    /// saved by number, and a save or a share code from the branch that had one must not read as a different
    /// building. <see cref="BuildingKinds.IsRetired"/> exempts it from the catalogue's missing-id check; the
    /// catalogue's slot is null and <c>BuildingsCatalog.Has</c> says so.
    /// </para>
    /// <para>
    /// A modder may type a row with this id, which is then whatever its columns say — the geometry guards do
    /// (`BuildFixtures.WithTheOldLonghouseStore`, the three-tile warehouse D322 built), so extent and facing keep
    /// their one shipped-shape proof in the suite even though nothing in the shipped game is wider than two.
    /// </para>
    /// </remarks>
    Longhouse = 14,

    /// <summary>
    /// The smith's hut — iron and firewood into tools (D391, `specs/tools-and-the-smith.md`).
    /// </summary>
    /// <remarks>
    /// Phase 5's first production chain, and the first whose input is neither food nor wood: the
    /// iron the laborers clear off a seam becomes the tools every trade wears. One building by
    /// Joe's call; the smelter and the charcoal burner are later nodes of `tech-tree.md §9.4`.
    /// <b>Appended at 15, never renumbered</b> — hashed by position like every kind above.
    /// </remarks>
    Smithy = 15,

    /// <summary>
    /// A well — where households walk for water (D427, `specs/organic-housing.md §9.12`).
    /// </summary>
    /// <remarks>
    /// The focal point a neighbourhood gathers round: a term in where a household sites its home,
    /// and the far end of the water trip that wears the lane to it. <b>Appended at 16.</b>
    /// </remarks>
    Well = 16,

    /// <summary>
    /// A quarry — painted rock that never runs out (D434, `specs/quarry.md`).
    /// </summary>
    /// <remarks>
    /// D84's other half: a seam is a deposit and is cleared for good, a quarry is a building and
    /// its faces never empty. It keeps work ground like the forester's hut, but only rock takes
    /// its paint. Unlocked by stone dug by hand (<c>quarry_unlock_stone</c>). <b>Appended at 17.</b>
    /// </remarks>
    Quarry = 17,

    /// <summary>
    /// An iron mine — painted iron that never runs out (D449, `specs/iron-mine.md`).
    /// </summary>
    /// <remarks>
    /// The quarry's twin on an iron seam: it keeps work ground, only an iron seam takes its paint,
    /// and its faces never empty. Unlocked by the smith's first iron tool
    /// (<c>mine_unlock_iron_tools</c>). <b>Appended at 18.</b>
    /// </remarks>
    Mine = 18,

    /// <summary>
    /// A mill — wheat into flour (D522, `specs/food-chain.md`).
    /// </summary>
    /// <remarks>
    /// One mill, anywhere (Joe, §9 call 2: the watermill by the river is a later slice). Learned by
    /// reaping wheat (<c>mill_unlock_wheat</c>), paid for. <b>Appended at 19.</b>
    /// </remarks>
    Mill = 19,

    /// <summary>
    /// A bakery — flour into bread (D522, `food-chain.md`).
    /// </summary>
    /// <remarks>
    /// Learned with the mill, on reaped wheat (<c>mill_unlock_wheat</c>, Joe D523), paid for. <b>Appended at 20.</b>
    /// </remarks>
    Bakery = 20,

    /// <summary>
    /// A wooden bridge — a deck over the water, one tile wide, bank to bank (D40, D546, `specs/bridges.md`).
    /// </summary>
    /// <remarks>
    /// Not a building that stands on the ground but a deck over it: the tiles stay water and become
    /// walkable (`SimWorld.IsWalkable`). Learned when the village has held <c>bridge_unlock_population</c>
    /// people. <b>Appended at 21.</b>
    /// </remarks>
    Bridge = 21,

    /// <summary>
    /// A stone bridge — the wooden one's span set in stone: a quicker deck (D546, `bridges.md §5.3`).
    /// </summary>
    /// <remarks>
    /// Placed fresh, or rebuilt over a standing wooden bridge, which carries traffic until the stone is
    /// finished. Learned by crossings walked (<c>stone_bridge_unlock_crossings</c>). <b>Appended at 22.</b>
    /// </remarks>
    StoneBridge = 22,

    /// <summary>
    /// A barn — the herdsman's workplace, the hay store, and its painted ground the pasture (D590; Joe, D588:
    /// *one barn*; `specs/livestock.md §0`).
    /// </summary>
    /// <remarks>Learned once the town hall stands, with the post. <b>Appended at 23.</b></remarks>
    Barn = 23,

    /// <summary>
    /// A trading post on the river bank — where the merchant carries the village's goods to sell and a boat docks
    /// (D590, `specs/trade.md §4.1`).
    /// </summary>
    /// <remarks>
    /// Must touch water (the fishery's rule); learned once the town hall stands (Joe, D587 call 1). <b>Appended at 24.</b>
    /// </remarks>
    TradingPost = 24,

    /// <summary>
    /// A fence round a barn's pasture, with one gate (D598, `specs/livestock.md §0.2`) — put up from the barn's card, never
    /// placed by hand; its row prices one length of fence. <b>Appended at 25.</b>
    /// </summary>
    PastureFence = 25,

    /// <summary>
    /// The tailor's shop (D659, `clothing.md §3.5`) — leather sewn into clothing, the mill's and the oven's `Batch`
    /// shape. Learned at fifty leather ever held (§3.6). <b>Appended at 26.</b>
    /// </summary>
    TailorShop = 26,

    /// <summary>
    /// The workshop (D678, `workshop-and-the-carpenter.md §4.1`) — logs made into handcarts by the carpenter, in the
    /// smithy's shape: two seats, a hut's footprint, no forge. Learned by felling wood: <c>workshop_unlock_logs</c>
    /// against <c>SimWorld.LogsEverFelled</c> (§4.1a; Joe, D675–D676). <b>Appended at 27.</b>
    /// </summary>
    Workshop = 27,

    /// <summary>
    /// ⭐ The Stone Cottage — the house ladder's second rung (`specs/house-tiers.md`, D716–D718): a dwelling row on the
    /// cabin's 2×1 ground that burns half the firewood, keeps a bigger larder, lasts twice as long and stays warm longer
    /// without a fire. Learned on the family tree (piece 3); a household lives in one when <c>Household.HomeKind</c> says so.
    /// </summary>
    Cottage = 28,

    /// <summary>The Insulated Manor — the third rung (`specs/house-tiers.md`): the same 2×1 ground, drawn bigger.</summary>
    Manor = 29,

    /// <summary>
    /// The school (D754, `school-and-education.md §12` step 1) — a workplace for teachers, and the places their pupils
    /// fill. Learned once a library stands (<see cref="SimWorld.SchoolLearned"/>), placed anywhere (`tech-tree.md §7e`
    /// withdrawn). <b>Appended at 30.</b>
    /// </summary>
    School = 30,

    /// <summary>
    /// The brewery (W3, `tavern.md §5.2`, D834) — the brewer's batch of barley into ale, by the oven's firing. Learned with
    /// barley, at the forager's find (Joe's call 2A). <b>Appended at 31.</b>
    /// </summary>
    Brewery = 31,

    /// <summary>
    /// The tavern (W3, `tavern.md §5.4`, D834) — kept by a tavern keeper, who carries its ale in; open only while kept and
    /// holding ale; where adults within reach spend an evening, warm inside. Learned with the brewery. <b>Appended at 32.</b>
    /// </summary>
    Tavern = 32,

    /// <summary>
    /// The market stall (W14, `market-stand.md §5.1`, D852) — the market at a smaller size, for the far houses: one marketer's
    /// seat, half the room, half the starting limit a good, a handcart. Its row stores as a market, so every rule a shopper
    /// or a marketer follows treats it as one; its workplace remembers it is a stall (<c>Workplace.RaisedAs</c>), because the
    /// marketer's trade works at two buildings. Learned by the long walk (§5.4). <b>Appended at 33.</b>
    /// </summary>
    MarketStall = 33,

    /// <summary>
    /// The cemeteries (W4, `cemetery.md §5.2`; Joe, D905: <i>"there should be small/medium/large size options"</i>) — placed like
    /// any building, at three sizes, one grave a tile; fenced, so walked to and not through; a groundskeeper each. Learned at
    /// the village's first death, the small one free (D906). <b>Appended at 34–36.</b>
    /// </summary>
    CemeterySmall = 34,

    /// <inheritdoc cref="CemeterySmall"/>
    CemeteryMedium = 35,

    /// <inheritdoc cref="CemeterySmall"/>
    CemeteryLarge = 36,

    /// <summary>
    /// ⭐ The great library (W5, `skills-for-every-trade.md §7a`, D922; Joe's, working name his to change) — a library with
    /// a shelf for every technique, given when the village has learned every technique there is. <b>Appended at 37.</b>
    /// </summary>
    GreatLibrary = 37,

    /// <summary>
    /// ⭐ The herbalist's hut (W6 piece 2, `health.md §6.3`; Joe's calls, D954) — 2×2, one herbalist, its herbs and remedies kept
    /// on its own shelf. Learned at the village's first illness. <b>Appended at 38.</b>
    /// </summary>
    HerbalistsHut = 38,

    /// <summary>
    /// ⭐ The infirmary (W6 piece 3, `health.md §7`; Joe's calls, D983) — a bigger herbalist's house, 3×2, with six beds where the
    /// fevered lie kept apart from their families and are tended as they lie down. Kept by a herbalist (the hut's trade at a second
    /// building, as the marketer at the stall). Learned the first time three lie fevered at once. <b>Appended at 39.</b>
    /// </summary>
    Infirmary = 39,

    /// <summary>
    /// ⭐ A gravel road (W9, `specs/paving.md`) — one tile of a worn path paved with the quarry's chippings: staked out with the
    /// paving brush, laid by the builders as a site its stone is hauled to, priced <b>per tile</b> as a bridge is. Never placed.
    /// Learned once a quarry stands (Joe, A336). <b>Appended at 40.</b>
    /// </summary>
    GravelRoad = 40,

    /// <summary>
    /// ⭐ A cobbled road (W9) — the same, in cobbles: learned while the village has a master builder living (Joe, A336, §2.7's
    /// knowledge in a person). <b>Appended at 41.</b>
    /// </summary>
    CobbledRoad = 41,

    /// <summary>
    /// ⭐ The fountain (W12, `specs/gifts.md §5.1`, D1114) — a tier-2 gift, given when the village finds its middle: a well (it
    /// draws water), where the midsummer gathering stands, and where <c>Home</c> brings the view. <b>Appended at 42.</b>
    /// </summary>
    Fountain = 42,

    /// <summary>
    /// ⭐ The Shining Rock (W12, §5.2) — a tier-2 gift struck by a master miner once 500 iron is out of the ground and the hall
    /// stands; a monument with the finder's name on it, and word of it travels. <b>Appended at 43.</b>
    /// </summary>
    ShiningRock = 43,

    /// <summary>
    /// ⭐ The chapel (7B, `specs/faith-chapel.md §5.2`; Joe, D1031–D1033) — a priest's, where the homes within its reach go to a
    /// service; the service eases grief and nothing else. Learned at the village's fifth burial. <b>Appended at 44.</b>
    /// </summary>
    Chapel = 44,

    /// <summary>
    /// ⭐ The church (7B, §5.6) — the chapel grown: the same ground in stone, its services reaching further. Learned when the village
    /// has once held <c>church_unlock_population</c>; placed fresh, or rebuilt over a standing chapel. <b>Appended at 45.</b>
    /// </summary>
    Church = 45,

    /// <summary>
    /// ⭐ The orchard (7C, `orchards-bees.md §5.1`; Joe, D1236) — a packing shed whose painted ground is planted with fruit
    /// trees, a tree a tile, that bear from <c>bears_after_years</c> on. Worked by the farmers (<c>also_works_at</c>), a
    /// farmer's workplace raised as an orchard. Learned at a forager's find. <b>Appended at 46.</b>
    /// </summary>
    Orchard = 46,

    /// <summary>
    /// ⭐ The apiary (7C, `specs/orchards-bees.md §5.6`): a stand of hives — honey from a beekeeper's spring and summer, and fields and
    /// orchards within <c>bees_reach_tiles</c> bearing <c>bees_bonus_percent</c> more while a beekeeper is seated. Learned with the
    /// orchard. <b>Appended at 47.</b>
    /// </summary>
    Apiary = 47,

    /// <summary>
    /// ⭐ The creamery (7G, `specs/kitchen.md §5.1`): a dairy hand turns the barn's milk into cheese on W1's batch row, as the oven
    /// turns flour into bread. Learned the first spring a barn keeps cattle or goats with a herdsman seated. <b>Appended at 48.</b>
    /// </summary>
    Creamery = 48,

    /// <summary>
    /// ⭐ The smokehouse (7G, `specs/kitchen.md §5.3`): a smoker smokes fish or a meat — picked on its card — into food worth twice
    /// as much, burning firewood each stint. Learned once the village has brought in <c>smokehouse_unlock_food</c> meat and fish.
    /// <b>Appended at 49.</b>
    /// </summary>
    Smokehouse = 49,

    /// <summary>⭐ The sawpit (7H, `specs/materials.md §5.1`) — a sawyer saws logs into planks. <b>Appended at 50.</b></summary>
    Sawpit = 50,

    /// <summary>⭐ The mason's yard (7H) — a mason dresses stone, or splits it into slate. <b>Appended at 51.</b></summary>
    MasonsYard = 51,

    /// <summary>⭐ The clay pit (7H) — on the bank; a clay digger digs clay. <b>Appended at 52.</b></summary>
    ClayPit = 52,

    /// <summary>⭐ The kiln (7H) — a potter fires clay into bricks or roof tiles; keeps a fire. <b>Appended at 53.</b></summary>
    Kiln = 53,

    /// <summary>⭐ A holding pen (`specs/holding-pen.md`, D1342): beasts with no barn wait here, ten head of any kind.</summary>
    Pen = 54,
}

/// <summary>One material a building costs, and how much of it.</summary>
/// <remarks>
/// <b>A row in a building's cost list</b> since the buildings catalogue landed, so the names are
/// spelled for a config file. The good may be written as a name (<c>"Stone"</c>) or as an id
/// (<c>6</c>) — <b>a mod's good has an id and no enum name</b>, so the number has to be legal.
/// </remarks>
public readonly record struct MaterialCost(
    [property: System.Text.Json.Serialization.JsonPropertyName("goods")] Goods Goods,
    [property: System.Text.Json.Serialization.JsonPropertyName("amount")] int Amount);

/// <summary>Reading a cost list (7A, D1228).</summary>
public static class MaterialCosts
{
    /// <summary>How much of one good a cost list asks — nought when it asks none.</summary>
    public static int AmountOf(this IReadOnlyList<MaterialCost> costs, Goods goods)
    {
        ArgumentNullException.ThrowIfNull(costs);
        int amount = 0;
        for (int i = 0; i < costs.Count; i++)
        {
            if (costs[i].Goods == goods)
            {
                amount += costs[i].Amount;
            }
        }

        return amount;
    }
}

/// <summary>What a building costs to raise.</summary>
/// <remarks>
/// <para>
/// <b>Data, not code</b> — the recipe comes out of config so a modder can change what a
/// granary costs without touching the sim (DESIGN.md §3). Materials and work are separate
/// on purpose: materials are what the village must *have*, and work is what it must *spend*,
/// and a building that is expensive in one and cheap in the other is a different
/// decision from one that is expensive in both.
/// </para>
/// <para>
/// <b>⭐⭐ IT WAS ONE MATERIAL SLOT — <c>(int Logs, int WorkTicks)</c> — FOR THE WHOLE
/// CATALOGUE</b> (`content-inventory.md` finding 2, D213). `buildings-plan.md §4.2` has the
/// mason's yard *"gating every durable building"* and §4.3 puts stone behind the civic tier;
/// `TECH-EXAMPLE.md` prices **every one of Joe's 45 buildings in two to four goods**, from
/// *"10 Wood, 10 Cut Stone"* on the first well up to *"80 Stone, 50 Planks, 20 Iron"* on the
/// town hall. <b>There is no version of that content that fits one slot</b>, so this was never
/// a question, only a schedule.
/// </para>
/// <para>
/// <b>A list of pairs rather than an array indexed by good</b>, deliberately. A building costs
/// one to four materials against a catalogue of up to 62 goods, so a per-good array would be
/// mostly zeros — and, worse, it would have to be sized from the run's goods catalogue, which
/// <see cref="For"/> does not have and should not need. The list is <b>sorted by good id and
/// carries no zeros</b>, so iteration is deterministic and two recipes that cost the same
/// things are the same recipe (D5's ordering rule, one type over).
/// </para>
/// </remarks>
public sealed class BuildingRecipe
{
    private readonly MaterialCost[] _materials;

    /// <summary>A recipe costing <paramref name="materials"/> and <paramref name="workTicks"/>.</summary>
    /// <remarks>
    /// <b>Zeros are dropped and the rest are put in good order here</b>, so no caller has to
    /// remember to — <c>For</c> below writes a line per material whether or not the config
    /// prices it, which is what keeps a building's cost readable as one statement.
    /// </remarks>
    public BuildingRecipe(int workTicks, params MaterialCost[] materials)
    {
        ArgumentNullException.ThrowIfNull(materials);

        WorkTicks = workTicks;

        var kept = new List<MaterialCost>(materials.Length);
        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i].Amount > 0)
            {
                kept.Add(materials[i]);
            }
        }

        kept.Sort(static (a, b) => ((int)a.Goods).CompareTo((int)b.Goods));
        _materials = kept.ToArray();
    }

    /// <summary>Everything it costs, in good order. Empty for a building that is free.</summary>
    public IReadOnlyList<MaterialCost> Materials => _materials;

    /// <summary>Ticks of work it owes once the materials are on site.</summary>
    public int WorkTicks { get; }

    /// <summary>How much of one good it costs. Zero for a good it does not want.</summary>
    public int Of(Goods goods)
    {
        for (int i = 0; i < _materials.Length; i++)
        {
            if (_materials[i].Goods == goods)
            {
                return _materials[i].Amount;
            }
        }

        return 0;
    }

    /// <summary>Everything it costs, added up — for a progress bar and for a refund.</summary>
    public int TotalMaterials
    {
        get
        {
            int total = 0;
            for (int i = 0; i < _materials.Length; i++)
            {
                total += _materials[i].Amount;
            }

            return total;
        }
    }

    /// <summary>What it costs, as a sentence: <em>"40 logs and 10 stone"</em>.</summary>
    public string Describe(GoodsCatalog catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);

        if (_materials.Length == 0)
        {
            return "nothing";
        }

        var said = new System.Text.StringBuilder();
        for (int i = 0; i < _materials.Length; i++)
        {
            if (i > 0)
            {
                said.Append(i == _materials.Length - 1 ? " and " : ", ");
            }

            said.Append(_materials[i].Amount)
                .Append(' ')
                .Append(catalogue.NameOf(_materials[i].Goods));
        }

        return said.ToString();
    }

    /// <summary>The recipe for a kind, read from the buildings catalogue.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ IT WAS A SWITCH OVER PER-KIND CONFIG KEYS, AND THAT WAS THE LAST PLACE A BUILDING'S
    /// COST COULD ONLY EVER BE ONE OF TEN</b> (`specs/buildings-catalog.md`). Every arm read
    /// <c>config.GranaryLogs</c>, <c>config.HutStone</c> and their siblings, so a modded building had
    /// nowhere to state a price and the default arm could only throw. <b>The cost is a column on the
    /// row now</b>, and the config keys survive as the dials the built-in ten are priced from.
    /// </para>
    /// <para>
    /// <b>⚠️ A scan rather than an index, deliberately:</b> this takes a <see cref="SimConfig"/>
    /// rather than a <see cref="BuildingsCatalog"/>, because the call sites that have a config and no
    /// world would otherwise each have to build one. It is called at marking and at demolition,
    /// never in a tick loop.
    /// </para>
    /// </remarks>
    public static BuildingRecipe For(BuildingKind kind, SimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        IReadOnlyList<BuildingRow> rows = config.BuildingRows;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id != (int)kind)
            {
                continue;
            }

            var priced = new MaterialCost[rows[i].Materials.Count];
            for (int m = 0; m < priced.Length; m++)
            {
                priced[m] = rows[i].Materials[m];
            }

            return new BuildingRecipe(rows[i].WorkTicks, priced);
        }

        // ⭐ A KIND NOBODY HAS PRICED IS A BUG, NOT A HUT (D108). The old default arm handed out the
        // woodcutter's hut's recipe — 25 logs and 40 ticks — so a new kind silently cost a hut, and
        // `BuildingKind.Pile`'s own remarks were written about that trap. It is a missing row now
        // rather than a missing arm, and it still says so out loud.
        throw new ArgumentOutOfRangeException(
            nameof(kind), kind, "That kind of building has no row, so it has no recipe.");
    }
}

/// <summary>
/// A building that has been decided on but not yet raised.
/// </summary>
/// <remarks>
/// <para>
/// <b>A building does not appear the instant it is paid for</b> (D43). The player marks
/// a site, materials are carried to it, somebody builds it, and only then is it a
/// building. That is the same claim D14 makes about distribution and D29 about
/// processing: things that happen in this village are work somebody does.
/// </para>
/// <para>
/// It buys three things. A half-built granary is legible on the map — you can see what
/// the village is spending itself on. Building competes for hands with eating, so
/// placement is a real trade rather than a purchase. And §2.6's desire paths get a
/// burst of traffic to a spot the player chose.
/// </para>
/// <para>
/// The site is carried by a <see cref="Workplace"/> of kind
/// <see cref="JobKind.Builder"/>, so it inherits labour allocation, catchment and
/// refusal reasons rather than growing a second system that does the same things
/// slightly differently.
/// </para>
/// </remarks>
/// <summary>Which of the village's gifts a site spent (D1223) — given back if the site is called off.</summary>
public enum BuildingGift
{
    None,
    Library,
    GreatLibrary,
    Smithy,
    Cemetery,
    TownHall,
    Fountain,
    ShiningRock,
}

public sealed class ConstructionSite
{
    public required BuildingKind Kind { get; init; }

    /// <summary>What it will be called once it stands.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// The household this is being built for, or 0 for a building that belongs to the
    /// village (D102).
    /// </summary>
    /// <remarks>
    /// <b>Only a home has one</b>, because a home is the one building that belongs to
    /// somebody. Recorded on the site rather than worked out at completion, so a family who
    /// waited two years for a house gets <em>that</em> house — the one the sim sited for them
    /// while they were still counted as roofless — rather than whichever roofless family
    /// happens to be first in the list on the day it is finished.
    /// </remarks>
    public int ForHouseholdId { get; init; }

    /// <summary>
    /// The tile a building is being moved <em>from</em>, or null for an ordinary new building.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ RELOCATION IS A BUILDER'S JOB, NOT A TELEPORT</b> (Joe, 2026-08-26: the sim may only
    /// impose a placement if the player has a remedy). Everything in this village happens because
    /// somebody does it — D14 for distribution, D29 for processing, D43 for building — and **a
    /// building that moved itself would be the one thing on the map that did not.** So a
    /// relocation is a site like any other: it owes <b>work ticks and no materials</b>, because
    /// the timber and stone walk over with the crew.
    /// </para>
    /// <para>
    /// <b>⭐ A TILE RATHER THAN AN ID, AND THAT IS WHY THIS WORKS FOR ALL THREE KINDS.</b> Stores,
    /// workplaces and libraries have three separate id spaces and a library has no id at all — but
    /// <b>only one building can stand on a tile</b>, which the placement rules already guarantee.
    /// *The tile is the identity that all three share.*
    /// </para>
    /// <para>
    /// ⚠️ <b>The source may be gone by the time the crew finish</b> — the player can demolish it
    /// mid-move. <c>SimWorld.Complete</c> says so and abandons rather than raising a phantom.
    /// </para>
    /// </remarks>
    public GridPos? MovingFrom { get; init; }

    /// <summary>
    /// Whether this site is pulling a building <em>down</em> rather than putting one up.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ DEMOLITION IS A BUILDER'S JOB, AND IT TAKES TIME</b> (Joe, 2026-08-26): *"when a
    /// building is marked for demolition, it is a builder's job to demolish it. The demolition
    /// should take time, like the construction. Reverse-construction, essentially."* **It used to
    /// be instant** — a click and the building was gone — which made it the one piece of work in
    /// the village that nobody did.
    /// </para>
    /// <para>
    /// <b>⭐ It owes work and no materials, and the work comes off the building's own recipe</b>
    /// (<c>demolition_work_percent</c>). *So a stockpile, which owed nothing to raise, owes nothing
    /// to pull down* — the free-and-instant rule falls straight out of the data rather than needing
    /// a second special case (D108's lesson, one system over).
    /// </para>
    /// <para>
    /// ⚠️ <b>A demolition cannot be cancelled once the crew have started, and construction can</b>
    /// (<c>SimWorld.CancelConstruction</c> refunds what was delivered). **That asymmetry is
    /// deliberate and it is Joe's call:** a half-built house was never a house, and a half-demolished
    /// one is no longer one. *Repainting the ground under a house un-marks it right up until
    /// somebody swings the first hammer.*
    /// </para>
    /// </remarks>
    /// <summary>Which way the finished building will face (gridless 2b, D320).</summary>
    /// <remarks>
    /// ⭐ <b>The site carries it, because the decision is made when the player marks the ground and
    /// the building does not exist until years later.</b> Without this the facing would be chosen,
    /// shown in the ghost, and then quietly thrown away the moment a builder finished the work —
    /// which is the shape of D227's complaint, a feature that exists everywhere except where the
    /// player would look for it.
    /// </remarks>
    public Angle Facing { get; init; }

    public bool Demolishing { get; init; }

    /// <summary>
    /// For a bridge, the far end — where the player let go of the drag, across the water (D546, D549,
    /// `bridges.md §5.1`).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The site stands on the near end</b>, dry ground builders can walk to, and the bridge is the straight
    /// line from there to this. Null for every other site.
    /// </remarks>
    public Point? BridgeTo { get; init; }

    /// <summary>
    /// Whether this site rebuilds the standing bridge between its two abutments rather than raising a
    /// new one (`bridges.md §5.3`) — the old deck carries traffic until this one is finished.
    /// </summary>
    public bool RebuildsBridge { get; init; }

    /// <summary>
    /// Whether this site rebuilds a standing house as <see cref="Kind"/> where it stands (`house-tiers.md §4.5`, D721) —
    /// the bridge's <see cref="RebuildsBridge"/> shape: the family lives in the old house until this one is finished, the
    /// fence, the door and the plot are kept, and the old timber is not refunded.
    /// </summary>
    /// <remarks>
    /// ⭐ It stands on the house, as a repair's site does, so it waits on no clearing and is no second shape on the ground
    /// (<c>SimWorld.StandsOnABuilding</c>). It belongs to no household: the house is found by its tile when it is done,
    /// so a family that died out meanwhile hands the cottage to whoever moved in.
    /// </remarks>
    public bool RebuildsHome { get; init; }

    /// <summary>
    /// Whether this site rebuilds the standing chapel on its tiles as a church (7B, `faith-chapel.md §5.6`) — the house's
    /// <see cref="RebuildsHome"/> shape: the chapel holds its services until the church is finished, its priest and its name
    /// are kept, and the old timber is not refunded. It stands on the chapel, so it waits on no clearing.
    /// </summary>
    public bool RebuildsChapel { get; init; }

    /// <summary>
    /// For a pasture's fence, its barn's workplace id (D598, `livestock.md §0.2`) — the site stands at the gate's outside
    /// tile and finishing it walls that barn's fenced tiles. Zero for every other site.
    /// </summary>
    public int FencesBarnId { get; init; }

    /// <summary>
    /// Whether this site mends the building standing on its tiles rather than raising one (`building-condition.md
    /// §4.3`, D555) — the demolition site's shape the other way round: it owes a share of the row's logs and work,
    /// is worked by the builders like any site, and finishing it stamps the building's <c>RepairedAtTick</c>.
    /// </summary>
    public bool Repairing { get; init; }

    /// <summary>
    /// ⭐ A repair that raises again what a fire burnt down (W8, `fire-and-blight.md §5.2.4`, call 9): priced at the building's
    /// full recipe, and taken ahead of all other mending (<see cref="Workplace.EffectiveQueueRank"/>). Saved only when set.
    /// </summary>
    public bool AfterAFire { get; init; }

    /// <summary>
    /// ⭐ A repair that lays a roof that never burns (7H, `materials.md §5.5`, call 7): the good it roofs the building in. Its recipe is that
    /// good alone; its finish mends the building and lays the roof (<c>SimWorld.RoofsLaid</c>). Null for every other site; saved only when set.
    /// </summary>
    public Goods? RoofsIn { get; init; }

    /// <summary>
    /// ⭐ A repair that builds a brick hearth in the house (`materials.md §13.2`): its recipe is the hearth's bricks; its finish mends the
    /// house and gives it the hearth (<c>Household.BrickHearth</c>). Saved only when set.
    /// </summary>
    public bool BuildsAHearth { get; init; }

    /// <summary>
    /// ⭐ For a stretch of road (W9, `paving.md §4.4`), the staked tiles it lays, in the order they are laid — the site stands
    /// in among them and each turns to stone as its share of the work is done. Null for every other site. Saved only when set.
    /// </summary>
    public IReadOnlyList<GridPos>? PavesTiles { get; init; }

    /// <summary>
    /// ⭐ The tiles this site itself marked for clearing (D100), and only those — a tile the player had painted before the site
    /// was marked is not in it. Taken off again if the site is called off (D1223, Joe's walk: *"i started to build a library and
    /// then demolished it before it was built, but the outline is still on the map"*): the mark was the village's, asked for the
    /// building, and with no building coming it is a standing order nobody gave (D127 keeps the player's own). Saved only when set.
    /// </summary>
    public IReadOnlyList<GridPos> ClearingAsked { get; internal set; } = Array.Empty<GridPos>();

    /// <summary>
    /// ⭐ The gift this site spent, if it was one (D1223): the free library, smithy, cemetery, town hall, fountain, Shining Rock or
    /// great library. Called off, the site gives it back — the materials the village gathered are still gathered. Saved only when set.
    /// </summary>
    public BuildingGift Gift { get; internal set; }

    /// <summary>How many of <see cref="PavesTiles"/> the work done so far has paid for — the first that many are laid.</summary>
    public int TilesWorked => PavesTiles is { Count: > 0 } tiles && Recipe.WorkTicks > 0
        ? Math.Min(tiles.Count, WorkDone * tiles.Count / Recipe.WorkTicks)
        : 0;

    /// <summary>What it costs. Set once, at marking.</summary>
    /// <remarks>
    /// <b>A constructor parameter rather than an <c>init</c> property since D213</b>, because
    /// the delivery counts are sized from it: an object initialiser cannot guarantee the recipe
    /// is set before the site starts counting deliveries against it.
    /// </remarks>
    public BuildingRecipe Recipe { get; }

    /// <summary>How much of each material has arrived, parallel to <c>Recipe.Materials</c>.</summary>
    /// <remarks>
    /// <b>Parallel to the recipe's own list, not indexed by good</b> — a site can only ever
    /// receive what its recipe asks for, so the recipe's ordering is the natural index and
    /// there are no empty slots for the sixty-odd goods a building does not want.
    /// </remarks>
    private readonly int[] _delivered;

    public ConstructionSite(BuildingRecipe recipe)
    {
        Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
        _delivered = new int[recipe.Materials.Count];
    }

    /// <summary>Ticks of work put in so far.</summary>
    public int WorkDone { get; private set; }

    /// <summary>Logs carried here so far — a named reader over the one array.</summary>
    public int LogsDelivered => Delivered(Goods.Logs);

    /// <summary>How much of one good has been carried here.</summary>
    public int Delivered(Goods goods)
    {
        for (int i = 0; i < _delivered.Length; i++)
        {
            if (Recipe.Materials[i].Goods == goods)
            {
                return _delivered[i];
            }
        }

        return 0;
    }

    /// <summary>Everything carried here so far, of every kind.</summary>
    public int TotalDelivered
    {
        get
        {
            int total = 0;
            for (int i = 0; i < _delivered.Length; i++)
            {
                total += _delivered[i];
            }

            return total;
        }
    }

    /// <summary>Whether everything it needs has been carried here.</summary>
    public bool HasMaterials
    {
        get
        {
            for (int i = 0; i < _delivered.Length; i++)
            {
                if (_delivered[i] < Recipe.Materials[i].Amount)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Whether it is finished and ready to become a building.</summary>
    public bool IsFinished => HasMaterials && WorkDone >= Recipe.WorkTicks;

    /// <summary>How much of one good is still wanted here.</summary>
    public int StillNeeded(Goods goods)
    {
        for (int i = 0; i < _delivered.Length; i++)
        {
            if (Recipe.Materials[i].Goods == goods)
            {
                int shortfall = Recipe.Materials[i].Amount - _delivered[i];
                return shortfall < 0 ? 0 : shortfall;
            }
        }

        return 0;
    }

    /// <summary>
    /// The next material this site is short of, or null when it has everything.
    /// </summary>
    /// <remarks>
    /// <b>In recipe order, which is good order</b> — so two runs of one seed send a builder for
    /// the same thing, and a site short of two materials is filled in a fixed sequence rather
    /// than by whichever the nearest store happened to hold most of.
    /// </remarks>
    public Goods? NextMaterialWanted()
    {
        for (int i = 0; i < _delivered.Length; i++)
        {
            if (_delivered[i] < Recipe.Materials[i].Amount)
            {
                return Recipe.Materials[i].Goods;
            }
        }

        return null;
    }

    /// <summary>Everything still wanted here, as a sentence: <em>"13 logs and 4 stone"</em>.</summary>
    public string DescribeWhatIsMissing(GoodsCatalog catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);

        var missing = new List<MaterialCost>();
        for (int i = 0; i < _delivered.Length; i++)
        {
            int shortfall = Recipe.Materials[i].Amount - _delivered[i];
            if (shortfall > 0)
            {
                missing.Add(new MaterialCost(Recipe.Materials[i].Goods, shortfall));
            }
        }

        return new BuildingRecipe(0, missing.ToArray()).Describe(catalogue);
    }

    /// <summary>Everything carried here so far, for a refund.</summary>
    public IReadOnlyList<MaterialCost> Held()
    {
        var held = new List<MaterialCost>();
        for (int i = 0; i < _delivered.Length; i++)
        {
            if (_delivered[i] > 0)
            {
                held.Add(new MaterialCost(Recipe.Materials[i].Goods, _delivered[i]));
            }
        }

        return held;
    }

    /// <summary>Take in a material somebody carried over. Returns how much was accepted.</summary>
    /// <remarks>
    /// <b>A good this building never asked for is refused rather than swallowed</b>, so the load
    /// stays in the carrier's arms and walks back to a store — D96's conservation rule, which a
    /// second material makes reachable for the first time.
    /// </remarks>
    public int Deliver(Goods goods, int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), $"Cannot deliver {amount} {goods}.");
        }

        for (int i = 0; i < _delivered.Length; i++)
        {
            if (Recipe.Materials[i].Goods != goods)
            {
                continue;
            }

            int room = Recipe.Materials[i].Amount - _delivered[i];
            int accepted = amount < room ? amount : room;
            accepted = accepted < 0 ? 0 : accepted;
            _delivered[i] += accepted;
            return accepted;
        }

        return 0;
    }

    /// <summary>Put a tick of work in. Does nothing until the materials are here.</summary>
    /// <remarks>
    /// Materials first, deliberately: a builder cannot make progress on a site with
    /// nothing delivered to it, which is what makes the hauling a real leg of the job
    /// rather than a formality that happens to precede it.
    /// </remarks>
    public void Work()
    {
        if (HasMaterials && WorkDone < Recipe.WorkTicks)
        {
            WorkDone++;
        }
    }

    /// <summary>Everything handed back if the site is abandoned before it is finished.</summary>
    /// <remarks>
    /// <b>Every material, not the timber</b> (D213). A site abandoned with stone on it would
    /// have handed back only its logs — which, once a recipe can ask for two things, is the
    /// conservation rule leaking in the one direction nothing ever notices: the total only
    /// falls.
    /// </remarks>
    public IReadOnlyList<MaterialCost> Abandon()
    {
        IReadOnlyList<MaterialCost> back = Held();

        for (int i = 0; i < _delivered.Length; i++)
        {
            _delivered[i] = 0;
        }

        WorkDone = 0;
        return back;
    }

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md §5.2`)
    // ---------------------------------------------------------------
    //
    // ⭐ A half-built site is state the hash never mixes (`Workplace.Construction` is not in it), so this
    // is one of the things a save "beside StateHash" would have lost. ⚠️ And the recipe is SAVED, not
    // looked up again: a site is built to the recipe it was marked with (a demolition's is its own,
    // `SimWorld.MarkDemolition`), so a recipe changed in `data/` reaches the next site, not this one.

    internal JsonObject ToSave()
    {
        var materials = new JsonArray();
        for (int i = 0; i < Recipe.Materials.Count; i++)
        {
            materials.Add(new JsonObject
            {
                ["goods"] = SaveWriter.Good(Recipe.Materials[i].Goods),
                ["amount"] = Recipe.Materials[i].Amount,
                ["delivered"] = _delivered[i],
            });
        }

        return new JsonObject
        {
            ["kind"] = SaveWriter.Enum(Kind),
            ["name"] = Name,
            ["for_household"] = ForHouseholdId,
            ["moving_from"] = SaveWriter.GridPos(MovingFrom),
            ["facing"] = SaveWriter.Angle(Facing),
            ["demolishing"] = Demolishing,
            ["bridge_to"] = SaveWriter.Point(BridgeTo),
            ["rebuilds_bridge"] = RebuildsBridge,
            ["rebuilds_home"] = RebuildsHome,
            ["rebuilds_chapel"] = RebuildsChapel ? true : null,
            ["fences_barn"] = FencesBarnId,
            ["repairing"] = Repairing,
            ["after_a_fire"] = AfterAFire ? true : null,
            ["roofs_in"] = RoofsIn is Goods roof ? SaveWriter.Good(roof) : null,
            ["builds_a_hearth"] = BuildsAHearth ? true : null,
            ["paves"] = PavesTiles is null ? null : SaveWriter.GridPositions(PavesTiles),
            ["clearing_asked"] = ClearingAsked.Count == 0 ? null : SaveWriter.GridPositions(ClearingAsked),
            ["gift"] = Gift == BuildingGift.None ? null : SaveWriter.Enum(Gift),
            ["work_ticks"] = Recipe.WorkTicks,
            ["materials"] = materials,
            ["work_done"] = WorkDone,
        };
    }

    /// <param name="save">The site's object in the save.</param>
    /// <param name="buildings">Today's catalogue — a town hall's site saved as <i>"town hall 1"</i> will stand as <i>"town hall"</i> (D1296).</param>
    internal static ConstructionSite FromSave(SaveReader save, BuildingsCatalog buildings)
    {
        var costs = new List<MaterialCost>();
        var delivered = new List<int>();
        foreach (SaveReader material in save.Objects("materials"))
        {
            costs.Add(new MaterialCost(material.Good("goods"), material.Int("amount")));
            delivered.Add(material.Int("delivered"));
        }

        var site = new ConstructionSite(new BuildingRecipe(save.Int("work_ticks"), costs.ToArray()))
        {
            Kind = save.Enum<BuildingKind>("kind"),
            Name = buildings.NameAsItReadsToday(save.Enum<BuildingKind>("kind"), save.String("name")),
            ForHouseholdId = save.Int("for_household"),
            MovingFrom = save.NullableGridPos("moving_from"),
            Facing = save.Angle("facing"),
            Demolishing = save.Bool("demolishing"),
            BridgeTo = save.NullablePoint("bridge_to"),
            RebuildsBridge = save.Bool("rebuilds_bridge"),
            RebuildsHome = save.Bool("rebuilds_home"),
            RebuildsChapel = save.HasValue("rebuilds_chapel") && save.Bool("rebuilds_chapel"),
            FencesBarnId = save.HasValue("fences_barn") ? save.Int("fences_barn") : 0,
            Repairing = save.Bool("repairing"),
            AfterAFire = save.HasValue("after_a_fire") && save.Bool("after_a_fire"),
            RoofsIn = save.HasValue("roofs_in") ? save.Good("roofs_in") : null,
            BuildsAHearth = save.HasValue("builds_a_hearth") && save.Bool("builds_a_hearth"),
            PavesTiles = save.HasValue("paves") ? save.GridPositions("paves") : null,
            ClearingAsked = save.HasValue("clearing_asked") ? save.GridPositions("clearing_asked") : Array.Empty<GridPos>(),
            Gift = save.HasValue("gift") ? save.Enum<BuildingGift>("gift") : BuildingGift.None,
            WorkDone = save.Int("work_done"),
        };

        // ⚠️ The recipe drops a zero and sorts by good, so a saved list that is not already in that
        // shape is not one this code wrote.
        if (site._delivered.Length != delivered.Count)
        {
            throw new SaveFormatException($"{save.Path}.materials: not a recipe this build writes.");
        }

        delivered.CopyTo(site._delivered);
        return site;
    }
}

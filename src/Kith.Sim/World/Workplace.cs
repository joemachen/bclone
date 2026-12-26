using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>Kinds of work. Data-driven content lands here in a later pass.</summary>
/// <remarks>
/// <b>On the names:</b> a <see cref="Forester"/> fells trees and a
/// <see cref="Woodcutter"/> splits the logs into firewood (D29). That follows
/// <em>Banished</em>, and it cuts against everyday usage — colloquially a woodcutter
/// is the one with the axe in the forest. The split is deliberate: they are two
/// different jobs in two different places, and the chain between them is the first
/// secondary processing in the game.
/// <para>
/// The first of those was <c>Logger</c> until D86 made the timber chain something the
/// player sites and keeps rather than something the generator provides. A forester fells
/// <em>and</em> replants; a logger only ever took. Renaming was cheaper and more honest
/// than a second job kind — see the value's own remarks.
/// </para>
/// </remarks>
public enum JobKind
{
    /// <summary>Gather food from a wild source.</summary>
    Forager = 0,

    /// <summary>
    /// Work a wood — fell trees for logs, and in time plant them again (D86).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This was <c>Logger</c>, and it is a rename rather than a new job</b> — the same
    /// person, doing the same work, on ground somebody chose instead of at an
    /// inexhaustible stand the generator dropped. Adding <c>JobKind.Forester</c> beside
    /// <c>Logger</c> would have meant a second quota arm, a second slot in the allocator's
    /// scarcity order, a second plural, a second behaviour branch and a rule somewhere to
    /// stop the village staffing both — **machinery invented purely to undo a type that
    /// should not have existed**, which is the argument D66 made against
    /// <c>JobKind.Laborer</c> almost word for word.
    /// </para>
    /// <para>
    /// <b>The value stays 1 on purpose.</b> It is hashed by position, so renumbering would
    /// silently reinterpret every golden as being about a different job.
    /// </para>
    /// </remarks>
    Forester = 1,

    /// <summary>Split logs into firewood at a hut. Consumes an input (D29).</summary>
    Woodcutter = 2,

    /// <summary>
    /// Move goods between the stores and the homes — the market's trade (D14).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first job that <b>produces nothing</b>. A forager makes food appear and a
    /// woodcutter turns one good into another; a marketer only ever moves what already
    /// exists. That is the point — D14's claim is that distribution is work somebody
    /// does rather than a policy slider, and a job with no yield is what that claim
    /// looks like in code.
    /// </para>
    /// <para>
    /// It is also the only job that can be <em>switched off with no one dying</em>, and
    /// that is a deliberate property rather than an accident. Households still fetch
    /// for themselves (spec §3), so an unstaffed market means longer walks and stranded
    /// goods, never a household that cannot eat.
    /// </para>
    /// </remarks>
    Marketer = 3,

    /// <summary>
    /// Raise a building the player has marked out (D43).
    /// </summary>
    /// <remarks>
    /// Like the marketer, produces nothing — but unlike everything else, the workplace
    /// itself is temporary: a builder's job disappears the moment the thing they were
    /// building exists. That is why a construction site is a workplace rather than a
    /// system of its own; it gets catchment, allocation and refusal reasons for free,
    /// and then it stops.
    /// </remarks>
    Builder = 4,

    /// <summary>
    /// Sow a field in spring and reap it in autumn (`specs/crops-and-orchards.md`, D161).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE FIRST JOB THIS PROJECT HAS ADDED RATHER THAN RENAMED, and the bar it had to
    /// clear is on record twice.</b> <c>Logger → Forester</c> (D96) and the gatherer's hut
    /// (D112) both <em>reused</em> a kind, on the argument that a second value means a second
    /// quota arm, a second slot in the scarcity order, a second plural, a second behaviour
    /// branch and a rule to stop the village staffing both. **A farmer earns all five**, because
    /// none of them is the same as a forager's: the work is on ground the player painted, it
    /// happens in two seasons and not three, and it produces nothing at all in the other two.
    /// Folding it into <see cref="Forager"/> would mean one job whose demand is seasonal in two
    /// incompatible ways.
    /// </para>
    /// <para>
    /// <b>⚠️ AND THE ONE WITH TEETH IS THE DEMAND</b> (`crops-and-orchards.md §11b`).
    /// <c>SetStaffing</c> is a ceiling and not a summons (D146), so if
    /// <see cref="LabourQuota"/> does not actively <em>want</em> farmers when the fields are
    /// ripe, the harvest stands until winter takes it and every guard blames
    /// <c>CropSystem</c>, which will be working perfectly. That is D146's bug waiting one job
    /// over, and it is why the seasonal arm was built and proved before a single tile could be
    /// sown.
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — hashed by position, like every other value here.
    /// </para>
    /// </remarks>
    Farmer = 5,

    /// <summary>
    /// Works a fishing hut on the riverbank — <b>food that does not run out</b> (Joe, 2026-09-02).
    /// </summary>
    /// <remarks>
    /// <b>⭐ A step up from foraging per worker, and the ranking is deliberate</b>: forager 2 seats,
    /// fisher 4. The seat count is the RANK of a food source now — *"foraging is bottom of the
    /// totem pole"* — and a fishery is the first thing a village should want to leave it for.
    /// </remarks>
    Fisher = 6,

    /// <summary>
    /// Take wild game from the woods — <b>slower than a cast, and worth more</b> (Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, 2026-09-02:</b> *"Hunting ultimately yields more food, but it takes longer and
    /// isn't instantaneous. 3 hunters per hunting lodge."* So the totem pole he has stated, bottom
    /// to top, is <b>foraging → fishing → hunting</b>.
    /// </para>
    /// <para>
    /// ⛔ <b>THE VALUE IS 7 AND IT IS APPENDED, NEVER INSERTED.</b> Job kinds are hashed by
    /// position, so renumbering would silently reinterpret every golden as being about a different
    /// trade — the warning <see cref="Forester"/> already carries, for the same reason.
    /// </para>
    /// </remarks>
    Hunter = 7,

    /// <summary>
    /// Forge tools from iron and firewood at the smithy (D391) — the woodcutter's shape, one good
    /// over: an input taken from a store, a stint at the hut, an output to a store.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>THE VALUE IS 8 AND IT IS APPENDED, NEVER INSERTED</b>, for the reason
    /// <see cref="Hunter"/> and <see cref="Forester"/> both carry.
    /// </remarks>
    Smith = 8,

    /// <summary>
    /// Cut stone from a quarry's painted rock (D434, `specs/quarry.md §3.5`) — a stint at the
    /// face until the arms are full, then to a store; the face is never spent.
    /// </summary>
    /// <remarks>⛔ Appended at 9, never inserted — hashed by position.</remarks>
    Quarrier = 9,

    /// <summary>
    /// Dig iron from a mine's painted seam (D449, `specs/iron-mine.md §3.2`) — the quarrier's
    /// stint on iron; the face is never spent.
    /// </summary>
    /// <remarks>⛔ Appended at 10, never inserted — hashed by position.</remarks>
    Miner = 10,

    /// <summary>
    /// Grind wheat into flour at a mill (D522, `specs/food-chain.md §4.3`) — the woodcutter's stint,
    /// one good over, and never while the village is hungry.
    /// </summary>
    /// <remarks>⛔ Appended at 11, never inserted — hashed by position.</remarks>
    Miller = 11,

    /// <summary>
    /// Bake flour into bread at a bakery (D522, `food-chain.md §4.4`) — the forge's shape: flour and
    /// the oven's firewood from one store, the oven lit once a stint, never with the winter's firewood.
    /// </summary>
    /// <remarks>⛔ Appended at 12, never inserted — hashed by position.</remarks>
    Baker = 12,

    /// <summary>
    /// Keep the herd: cut and carry hay in the growing seasons, feed it out in winter, cull above what the pasture
    /// holds (D590, `specs/livestock.md §0`). Works at a barn.
    /// </summary>
    /// <remarks>⛔ Appended at 13. Asked for by nothing until the herd behaves (`trade.md §11` commit 3).</remarks>
    Herdsman = 13,

    /// <summary>
    /// Carry what the village sells down to the trading post before a boat, and what it bought back to the stores
    /// after (D590, `specs/trade.md §4.5`). Works at a trading post.
    /// </summary>
    /// <remarks>
    /// ⛔ Appended at 14. Asked for by <c>LabourQuota.MerchantsWanted</c> where a post has work (D594). <b>The merchant</b>, not
    /// the trader (Joe, D591): the marketer's plural is <i>traders</i> (D188), and so is half this codebase's prose.
    /// </remarks>
    Merchant = 14,

    /// <summary>
    /// Sew leather into coats at the tailor's shop (D659, `clothing.md §3.5`) — the miller's stint, one recipe over.
    /// Wanted against <c>LabourQuota.ClothingShortfall</c>, the smith's shape.
    /// </summary>
    /// <remarks>⛔ Appended at 15.</remarks>
    Tailor = 15,

    /// <summary>
    /// Make handcarts from logs at the workshop (D678, `workshop-and-the-carpenter.md §4.2`) — the tailor's stint, one
    /// recipe over. Wanted against <c>LabourQuota.HandcartsShortfall</c>, one cart a household and a spare.
    /// </summary>
    /// <remarks>⛔ Appended at 16.</remarks>
    Carpenter = 16,

    /// <summary>
    /// The teacher (D754, `school-and-education.md §12` step 1) — at the school, where each brings
    /// <c>school_places_per_teacher</c> places the village fills from its 12–15-year-olds. Staffed like any trade, the
    /// player saying how many and never who (D51); no skill of their own (§11.3 call 5). <b>Appended at 17.</b>
    /// </summary>
    Teacher = 17,

    /// <summary>
    /// The brewer (W3, `tavern.md §5.2`, D834) — barley into ale at the brewery, W1's batch row a fifth time. Every seat with
    /// work is wanted until the ale limit (Joe, D838), the oven's shape; stood down while the village is short of food (barley is food).
    /// <b>Appended at 18.</b>
    /// </summary>
    Brewer = 18,

    /// <summary>
    /// The tavern keeper (W3, `tavern.md §5.4a`; Joe's call 3B, D834) — carries ale from the stores into the tavern and keeps
    /// it open: a tavern with no keeper is shut. One a tavern, asked for by the village while there is ale to pour; no skill.
    /// <b>Appended at 19.</b>
    /// </summary>
    TavernKeeper = 19,

    /// <summary>
    /// The groundskeeper (W4, `cemetery.md §6`; Joe, D905: <i>"The groundskeeper does. gravedigger = groundskeeper"</i>) — buries
    /// the village's dead and tends the cemetery all year, with no laborer's fallback. One a cemetery, of any size; no skill.
    /// <b>Appended at 20.</b>
    /// </summary>
    Groundskeeper = 20,

    /// <summary>
    /// ⭐ The herbalist (W6 piece 2, `health.md §6.3`) — tends the fevered in winter, makes remedies, gathers herbs, and is a
    /// laborer between. <b>Appended at 21.</b>
    /// </summary>
    Herbalist = 21,

    /// <summary>
    /// ⭐ The priest (7B, `specs/faith-chapel.md §5.3`; Joe, D1031–D1033) — leads the services at a chapel or a church, a day at a
    /// time; a chapel with no priest holds none. One a chapel, asked for by the village after the groundskeeper; stands down in
    /// famine. A skill of the tavern keeper's kind: the years and the line, nothing faster. <b>Appended at 22.</b>
    /// </summary>
    Priest = 22,

    /// <summary>
    /// ⭐ The beekeeper (7C, `specs/orchards-bees.md §5.6`; Joe's calls 4 and 6, D1236) — tends the hives at an apiary in spring and
    /// summer, a day at a time, and carries the honey to a granary; a laborer between, the groundskeeper's shape. One an apiary, asked
    /// for after the herdsman; never stood down in a famine, for honey is food. The bees reach only while a beekeeper is seated.
    /// <b>Appended at 23.</b>
    /// </summary>
    Beekeeper = 23,

    /// <summary>
    /// ⭐ The dairy hand (7G, `specs/kitchen.md §5.1`) — makes cheese from milk at a creamery, a batch trade. <b>Appended at 24.</b>
    /// </summary>
    DairyHand = 24,

    /// <summary>
    /// ⭐ The smoker (7G, `specs/kitchen.md §5.3`) — smokes fish or a meat at a smokehouse, a batch trade that burns firewood.
    /// <b>Appended at 25.</b>
    /// </summary>
    Smoker = 25,

    /// <summary>⭐ The sawyer (7H, `specs/materials.md §5.1`) — saws logs into planks at a sawpit. <b>Appended at 26.</b></summary>
    Sawyer = 26,

    /// <summary>⭐ The mason (7H) — dresses stone or splits slate at a mason's yard. <b>Appended at 27.</b></summary>
    Mason = 27,

    /// <summary>⭐ The clay digger (7H) — digs clay at a clay pit. <b>Appended at 28.</b></summary>
    ClayDigger = 28,

    /// <summary>⭐ The potter (7H) — fires clay into bricks or roof tiles at a kiln. <b>Appended at 29.</b></summary>
    Potter = 29,
}

/// <summary>
/// Somewhere work happens, with a demand for labour and a reach.
/// </summary>
/// <remarks>
/// <para>
/// The pillar this serves (<c>DESIGN.md §2.2</c>): the player never slots N workers
/// into a building. A workplace states <em>how much work it wants</em> and
/// <em>how far it is reasonable to come from</em>, and villagers take the work
/// themselves.
/// </para>
/// <para>
/// <b>It used to state how far it was reasonable to come from, and that fence is gone</b>
/// (`forests-and-gathering.md §3`). Distance still decides who works where — the allocator
/// sorts candidates by travel cost off the one shared <see cref="TravelCostField"/>, so the
/// nearest hands are claimed first — but it no longer <em>refuses</em>. What used to kill the
/// villager who walked across the map for one log is now the walk itself costing them their
/// working year, which is a consequence rather than a rule, and one they can see.
/// </para>
/// </remarks>
/// <summary>What a workplace is currently set to do, where it can do more than one thing.</summary>
/// <remarks>
/// <b>`professions.md §3`'s "optional sixth part", arriving for the first time.</b> Every
/// profession so far does exactly one thing; a forester's hut can take trees down or put them
/// back, and which one is the player's standing instruction rather than something the village
/// works out. <b>Appended, never renumbered</b> — it is hashed by position.
/// </remarks>
public enum WorkMode
{
    /// <summary>
    /// Put trees back and take none — the wood is resting.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ THIS SLOT MEANT THE OPPOSITE UNTIL D146, AND IT IS THE ONE PLACE THAT MATTERS.</b>
    /// It was <c>Harvest</c> — <em>fell and never plant</em> — and it is now <em>plant and
    /// never fell</em>. Renaming rather than appending keeps the numbering the remark below
    /// promises, and it moves no golden because <c>Mode</c> is hashed <b>sparsely against
    /// <see cref="Workplace.DefaultMode"/></b>: a village where nobody has touched a toggle
    /// mixes nothing at all, and no golden in the suite touches one.
    /// </remarks>
    PlantOnly = 0,

    /// <summary>
    /// Fell what is standing on this hut's ground and put back what is not. The default.
    /// </summary>
    FellAndPlant = 1,
}

public sealed class Workplace
{
    public required int Id { get; init; }

    public required JobKind Kind { get; init; }


    private string _name = string.Empty;

    /// <summary>
    /// What the village calls it. Born with a place name; the player may give it another
    /// (D376) — ⛔ only through <c>SimWorld.Rename</c>, which validates and logs.
    /// </summary>
    public required string Name
    {
        get => _name;
        init { _name = value; BornAs = value; }
    }

    /// <summary>The name it was founded with — what a blank rename hands back.</summary>
    public string BornAs { get; private set; } = string.Empty;

    /// <summary>The player's name for it, or null while it carries the one it was born with — hashed sparsely.</summary>
    public string? GivenName => _name == BornAs ? null : _name;

    internal void Rename(string? given) => _name = given ?? BornAs;

    private Point _position;

    /// <summary>Where it stands — its true centre, not the tile it is filed under (D329).</summary>
    /// <remarks>
    /// <b>⚠️ <c>init</c> for building it, <see cref="MoveTo"/> for moving it, and nothing else.</b>
    /// Relocation is a builder's job with a construction site behind it, and this is the one door
    /// it comes through.
    /// ⭐⭐ <b>It is a <see cref="Point"/> since gridless 2c</b>, so a building stands where the
    /// player put it rather than in the middle of the nearest square. <see cref="Tile"/> is the
    /// derived index — *"which tile is this?"* rather than *"where is this?"* (`Point.cs`).
    /// </remarks>
    public required Point Position { get => _position; init => _position = value; }

    /// <summary>Which tile this building is filed under — derived, never stored.</summary>
    /// <remarks>
    /// ⛔ <b>Everything that asks the cost field or the map asks THIS.</b> Terrain, zones and
    /// travel cost stay tile-indexed for ever and deliberately (`specs/gridless.md §10.2`, Joe's
    /// call), so the grid did not go away — it stopped being where things ARE and became what the
    /// ground is like. <b>Derived rather than stored, or it is a second copy to keep in step</b>,
    /// which is this project's recurring bug.
    /// </remarks>
    public GridPos Tile => _position.ToTile();

    /// <summary>Move it. Only a finished relocation may.</summary>
    internal void MoveTo(Point to, Angle facing)
    {
        _position = to;
        _facing = facing;
        _covered = null;
    }

    /// <summary>The tiles this building stands on — kept, because builders ask every tick (B5, D497).</summary>
    /// <remarks>
    /// ⭐ <b>Derived from position, extent and facing, so computed once and dropped on a move</b>
    /// (CLAUDE.md: nothing derivable is rebuilt per tick). `SimWorld.FootprintIsClear` asks it of
    /// every unfinished site for every builder on every tick; <see cref="Footprint.CoveredTiles"/>
    /// is a list and a few dozen rotations each time. ⚠️ <b>Never hashed</b> (D335): it restates the
    /// position, it is not a second fact.
    /// </remarks>
    internal IReadOnlyList<GridPos> CoveredTiles => _covered ??= Footprint.CoveredTiles();

    private List<GridPos>? _covered;

    /// <summary>Which way this building is turned (gridless 2b, D319).</summary>
    /// <remarks>
    /// ⭐ <b>Per instance, not per row</b> — <c>extent</c> is a property of the KIND of building and
    /// lives on <see cref="BuildingRow"/>; which way <em>this</em> one faces is a property of the
    /// building the player placed. <b>Zero for everything the village raises today</b>, so it costs
    /// nothing until something sets it.
    /// </remarks>
    public Angle Facing { get => _facing; init => _facing = value; }

    private Angle _facing;

    /// <summary>How many tiles across, before turning — from the building's row.</summary>
    public int ExtentWidth { get; init; } = 1;

    /// <summary>How many tiles deep, before turning — from the building's row.</summary>
    public int ExtentHeight { get; init; } = 1;

    /// <summary>The ground this building stands on.</summary>
    /// <remarks>
    /// ⭐ For the 1×1 buildings that are all this village has, this is exactly
    /// <c>Footprint.OneTile(Position)</c> at any facing — see
    /// <c>FootprintTests.NoRotationOfAOneTileBuildingEverLeavesItsTile</c>.
    /// </remarks>
    public Footprint Footprint => new()
    {
        Origin = _position,
        Width = ExtentWidth,
        Height = ExtentHeight,
        Facing = Facing,
    };

    /// <summary>
    /// How many people can physically work here at once. <b>A local fact about the
    /// place</b>, fixed for its lifetime.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This used to be called <c>LabourDemand</c> and carried village-level meaning —
    /// it was recomputed every season from the population, so one berry patch's field
    /// had to express "how many foragers does the whole village need?". That is a
    /// global constraint written into a local variable, and
    /// <c>specs/labour-allocation.md §3</c> records the four different values of it
    /// that each broke the village in a different way.
    /// </para>
    /// <para>
    /// The village-level question now lives in <see cref="LabourQuota"/>, where it can
    /// actually be answered. This field went back to meaning the only thing a single
    /// site can honestly know: how many hands fit.
    /// </para>
    /// </remarks>
    public required int Capacity { get; init; }

    // ⭐ `CatchmentRadius` IS DELETED (`forests-and-gathering.md §3`, Joe's third call).
    // *"How far it is reasonable to travel here"* was a number the village enforced as a
    // refusal — past ten tiles you simply could not hold the job. It is a **cost** now, not
    // a fence: candidates are sorted cost-first, so a nearer workplace still wins, and a
    // ruinous commute is a mistake the player can make, see and pay for.
    //
    // **Deleted rather than zeroed** (D98): a radius of zero would mean *nobody may work
    // anywhere*, which is not what "no fence" means, and a number nothing reads is a lie
    // waiting to be found. The only thing that disqualifies a workplace now is
    // `TravelCostField.Unreachable`, which is a fact about the valley rather than a rule.

    /// <summary>
    /// How far this place reaches for what it harvests, in tiles. Zero for everything that
    /// does not (`specs/forests-and-gathering.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The gatherer's hut is the first building whose yield depends on the ground around
    /// it</b> (Joe): the trees inside this ring decide what a trip is worth, and nothing
    /// outside it counts for anything. Zero means *"this place has no ring"* — a berry patch,
    /// a tree stand, a market — and those yield what they have always yielded.
    /// </para>
    /// <para>
    /// <b>In tiles, not in travel cost.</b> A ring is about *area* — it is drawn on the map
    /// and the player counts it in squares — where every other distance in this game is a
    /// walk that has to go round the river.
    /// </para>
    /// </remarks>
    public int GatheringRadius { get; init; }

    /// <summary>
    /// Wooded tiles last counted in this place's ring, and the terrain it was counted against.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠️ Derived state, and deliberately NOT hashed.</b> It is a count of terrain, and
    /// terrain is already hashed — hashing this too would mix the same fact twice and, worse,
    /// would let a stale cache become a determinism failure instead of the performance bug it
    /// actually is. <c>SimWorld.WoodedTilesAround</c> owns both fields; nothing else may
    /// write them.
    /// </para>
    /// <para>
    /// <b>It exists because the alternative is a per-gather O(R²) scan</b>, and D87 has already
    /// taught this suite what a per-tick per-villager scan costs — the run went from four
    /// minutes to over ten until a village that had painted nothing paid one integer compare.
    /// </para>
    /// </remarks>
    internal int CachedWoodedTiles;

    /// <summary>Which terrain generation <see cref="CachedWoodedTiles"/> was counted against.</summary>
    internal int CachedAtTerrainGeneration = -1;


    /// <summary>
    /// What this place is set to do — <see cref="WorkMode.FellAndPlant"/> unless the player
    /// says otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Player intent, so it is sim state and it is hashed</b> — but <b>sparsely</b>, in the
    /// same shape and for the same reason as <see cref="QueueRank"/>: a village where nobody has
    /// ever touched a mode mixes nothing at all, so the control is a provable no-op until
    /// somebody uses it and no golden moves for its existing. <b>The sentinel in
    /// <c>StateHash</c> tracks this default and must keep tracking it</b> — it tests against
    /// whatever "untouched" means, never against a mode by name.
    /// </para>
    /// <para>
    /// <b>⭐ THE TOGGLE IS FELLING, NOT PLANTING (Joe, D146), AND THAT IS THE THIRD READING OF
    /// THIS CONTROL.</b> <i>"Planting should be on by default for a painted area, and felling
    /// should be the toggle on/off now that I think about it."</i> He is right, and the reason
    /// is that <b>painting ground for a hut is already the instruction to keep it wooded</b> —
    /// so planting was never the interesting question. What the player actually decides is
    /// whether they are <em>taking timber out of this wood</em> or letting it come back.
    /// </para>
    /// <para>
    /// <b>It also collapses two mechanisms into one</b>, which is why it is worth the rename: a
    /// met Logs limit is simply <em>felling off, temporarily</em>. `SimWorld.MayFell` is the one
    /// place that answers it, and the toggle and the cap now go through it together instead of
    /// being two rules that could disagree (D145's one-door finding, applied the day after).
    /// </para>
    /// <para>
    /// <b>The state this deletes is fell-only</b>, and it is not missed: clearing a wood for
    /// good is what the harvest brush does (D87), and the brush has been a standing instruction
    /// since D127. A forester's ground is a <em>managed</em> wood by definition.
    /// </para>
    /// <para>
    /// The two readings before this one, kept because each cost something. D137: the modes were
    /// exclusive — <c>wantsTrees = Mode == Harvest</c> — so a hut set to plant never felled, and
    /// flipping the default on that reading failed eight tests including D130's stockpile tool.
    /// D137 fixed the reading rather than the default, giving a forester who <em>tends</em>.
    /// D142 then found that the reading had reached two of its three call sites, and every fell
    /// in the village had been billed at <c>PlantTicks</c> ever since.
    /// </para>
    /// </remarks>
    public WorkMode Mode { get; internal set; } = DefaultMode;

    /// <summary>
    /// What a smithy forges — the player's choice on its card, <b>stone tools unless they say
    /// otherwise</b> (Joe, D434; `tools-and-the-smith.md §9.3`). Ignored by every other workplace.
    /// </summary>
    /// <remarks>
    /// Set through <c>SimWorld.SetForgeGood</c>, which refuses a good no smith can make. The smith
    /// never switches kind on their own: a smithy set to iron with no iron says so and waits. Hashed
    /// sparsely, against the default, so a smithy nobody has touched mixes nothing.
    /// </remarks>
    public Goods ForgeGood { get; set; } = Goods.Tools;

    /// <summary>
    /// What a workshop makes — the player's choice on its card, <b>handcarts unless they say otherwise</b> (D678,
    /// `workshop-and-the-carpenter.md §4.3`; Joe, D675 call 3: the field now, with one item to choose). Ignored by
    /// every other workplace.
    /// </summary>
    /// <remarks>
    /// <see cref="ForgeGood"/>'s twin: set through <c>SimWorld.SetMakeGood</c>, which refuses a good with no
    /// <c>made_from</c>. Hashed sparsely against <see cref="DefaultMakeGood"/>, so a workshop left on handcarts mixes
    /// nothing; saved as <c>make_good</c> on every workplace (a <c>Workplace</c> is one shape, as <c>forge_good</c> is).
    /// </remarks>
    public Goods MakeGood { get; set; } = DefaultMakeGood;

    /// <summary>What a workshop makes before anybody touches it — the handcart. <see cref="Determinism.StateHash"/> tests against this.</summary>
    public const Goods DefaultMakeGood = Goods.Handcart;

    /// <summary>
    /// ⭐ Which coat a tailor's shop sews — the player's pick on its card, <b>its row's own coat (leather) unless they say otherwise</b>
    /// (Joe, D1057: *"no auto."*, *"Yes, leather default"*; `warm-clothing.md §12.2`). Null is the row's own coat. Ignored by every
    /// other workplace.
    /// </summary>
    /// <remarks>
    /// <see cref="ForgeGood"/>'s shape: set through <c>SimWorld.SetSewsCoat</c>, which refuses a coat the shop's row cannot sew and
    /// the wool coat before the village has learned it. <b>The shop never switches coat on its own</b> — set to wool with no wool in
    /// reach, it waits and says so. Hashed and saved only when set (<c>sews_coat</c>), so every shop in a save from before it, and
    /// every shop nobody touched, sews leather — his old Ashbourne's shop too, which sewed wool by itself before D1057.
    /// </remarks>
    public Goods? SewsCoat { get; set; }

    /// <summary>
    /// ⭐ Which drink a brewery brews (7C, `orchards-bees.md §5.5`) — the player's pick on its card, <b>its row's own (ale) unless
    /// they say otherwise</b>; null is ale. <see cref="SewsCoat"/>'s shape: set through <c>SimWorld.SetBrews</c>, which refuses a
    /// good that is not a drink and a drink whose fruit or honey the village does not know of; never switched by the brewery. Hashed
    /// and saved only when set (<c>brews</c>), so a brewery nobody touched brews ale and mixes nothing new.
    /// </summary>
    public Goods? Brews { get; set; }

    /// <summary>
    /// ⭐ What a smokehouse smokes (7G, `kitchen.md §5.3`) — the player's pick on its card, <b>its row's own (fish) unless they say
    /// otherwise</b>; null is fish. <see cref="Brews"/>'s shape: set through <c>SimWorld.SetSmokes</c>, which refuses a good no smoked
    /// good is smoked from and one the village does not know of; never switched by the smokehouse. Hashed and saved only when set.
    /// </summary>
    public Goods? Smokes { get; set; }

    /// <summary>
    /// ⭐ What a farm sows — a crop row's id, the player's choice on its card, <b>wheat unless they say otherwise</b> (W7,
    /// `barley.md §4`; Joe, call 3, D823: one crop a farm, from the next spring). Ignored by every other workplace.
    /// </summary>
    /// <remarks>
    /// <see cref="MakeGood"/>'s shape a third time: set through <c>SimWorld.SetGrows</c>, which refuses a crop no row
    /// defines and one the village has not learned. <b>Read at the sowing, never at the reap</b> — a sown tile carries its
    /// own crop id (D161), so a change in summer leaves this year's field what it was. Hashed sparsely against
    /// <see cref="DefaultGrows"/>, so a farm left on wheat mixes nothing; saved as <c>grows</c>, and a save from before
    /// it reads wheat.
    /// </remarks>
    public int Grows { get; set; } = DefaultGrows;

    /// <summary>What a farm sows before anybody touches it — wheat, crop 1. <see cref="Determinism.StateHash"/> tests against this.</summary>
    public const int DefaultGrows = 1;

    /// <summary>
    /// What a place is set to before anybody touches it. <see cref="Determinism.StateHash"/>
    /// tests against this rather than against a named mode, so that changing the default cannot
    /// silently move every golden in the suite — which is a trap that was walked into and out
    /// of once already, and the constant is what stops the next attempt hitting it.
    /// </summary>
    public const WorkMode DefaultMode = WorkMode.FellAndPlant;

    /// <summary>Villagers currently holding a job here, in id order.</summary>
    public List<int> WorkerIds { get; } = new();

    /// <summary>
    /// The building being raised here, when this is a construction site. Null otherwise.
    /// </summary>
    /// <remarks>
    /// Hung off the workplace rather than kept in a parallel list, so a site cannot
    /// exist without somewhere to work at it and a builder cannot hold a job at a site
    /// that has finished. Two lists that must agree is the shape of half the bugs in
    /// this project's history.
    /// </remarks>
    public ConstructionSite? Construction { get; init; }

    /// <summary>
    /// True when this is a construction site rather than a place anybody works at (D108).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A site stopped being staffed when the builder's hut arrived.</b> Builders hold a
    /// job at the hut and treat sites as errands (Joe), so a site has no seats, takes no
    /// workers, and must not be offered to the allocator or described to an idle villager
    /// as somewhere they might have worked.
    /// </para>
    /// <para>
    /// <b>Asked here rather than by comparing <see cref="Capacity"/> to zero</b>, which is
    /// the same thing today and stops being so the moment anything else has no seats. Every
    /// reader that has to skip sites asks this one question — the seam <c>StoreKind</c> ran
    /// to five instalments before anybody named (D76).
    /// </para>
    /// </remarks>
    public bool IsSite => Construction is not null;

    /// <summary>
    /// Goods held at this place.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A buffer at the point of production (D30): a few logs beside the stumps, a
    /// little firewood at the hut. Not the village's whole stock — that belongs in a
    /// granary or a warehouse, and carrying it there is the trip that makes distribution
    /// work somebody does rather than a rule the world enforces from nowhere.
    /// </para>
    /// <para>
    /// <b>⭐ IT WAS DEAD FROM D30 UNTIL THE FARM, and <c>init</c> is what woke it up.</b>
    /// `professions.md §4` lists <em>a local store with a stated cap</em> as the fifth part of
    /// every profession and records that this one *"exists and is dead"* — nothing in the sim
    /// had ever written to it, and the building panel carried a branch that could never be
    /// true. A farm holds up to <c>farm_store_cap</c> of its own harvest (Joe), so the store
    /// now needs a capacity it can be given at construction rather than one fixed at
    /// <see cref="int.MaxValue"/> for everything.
    /// </para>
    /// <para>
    /// <b>⚠️ Everything else still gets the uncapped default</b>, which is exactly as dead as
    /// it was — this is not the slice that gives the woodcutter a yard. `professions.md §11`
    /// planned to prove the local store on the forester and the woodcutter and it is proved
    /// here instead, on Joe's call; that spec's ordering is corrected rather than left to
    /// disagree (D159's lesson).
    /// </para>
    /// </remarks>
    public required Stockpile Store { get; init; }

    // -----------------------------------------------------------------
    //  ⭐⭐ WHAT THIS FARM HAS LEARNED IT CAN BRING IN
    //  (`specs/per-site-yield.md §4.2a`, D194)
    // -----------------------------------------------------------------
    //
    // ⛔ THE THING THESE FOUR FIELDS REPLACE WAS A PREDICTION, AND IT WAS WRONG IN THE
    // DIRECTION THAT MAKES ITSELF TRUE. `SimWorld.ReapableShareAt` scaled a farm's field by
    // `budgeted ÷ haul` — and those are not the same kind of quantity: `budgeted` is a ROUND
    // TRIP inside the field (4 ticks) and `haul` is a ONE-WAY walk to a store (10). Measured,
    // it left a farm ten ticks out committing five tiles when it could bring in six, and then
    // RESTING FOR 27% OF THE AUTUMN it was supposedly too busy for. At sixteen ticks 45%; at
    // twenty-two, 55%. **The cap cut the field and the idleness read back as proof the field
    // had been too big.**
    //
    // ⭐ AND NO FORMULA REPLACES IT, WHICH IS THE FINDING RATHER THAN A SHRUG. The true ceiling
    // depends on how fast the market drains the farm's buffer, on the shape of the painted
    // ground, on how full the granary is and on how many hands turned up. The measured curve
    // fits no closed form — `season ÷ (reap + walk)` wants a different constant at every
    // distance, and the constant moves the wrong way with distance. **A spring-time formula is
    // a guess by construction.** So the farm remembers instead.

    /// <summary>
    /// Tiles standing on this farm's ground when autumn began — <b>the year's lesson, and the
    /// gate on there being one</b>.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ NOT OPTIONAL, AND THE TRAP IT CLOSES IS SUBTLE.</b> A farm held by a met stock
    /// limit sows nothing and ends autumn with nothing standing — <b>which is indistinguishable
    /// from having cleared its field</b>. Without this gate such a farm would read years of
    /// idleness as years of success, climb to the derived cap, and over-commit the moment the
    /// player raised the limit. <i>A year with no crop teaches nothing.</i>
    /// </remarks>
    public int FieldSixteenthsSown { get; set; }

    /// <summary>Hands standing in this farm when autumn opened, for reading the lesson per hand.</summary>
    /// <remarks>
    /// <b>⚠️ Taken at the START of autumn, not at its end, and the difference is a bug.</b>
    /// D44 stands seasonal trades down at winter, so a farm can be <em>empty</em> on the very
    /// tick the lesson is taken — dividing that autumn's harvest by nought hands, or by the one
    /// straggler still there, would make a two-handed farm's record look twice what it was.
    /// </remarks>
    public int FieldHandsAtAutumn { get; set; }

    /// <summary>
    /// Tiles <b>one pair of hands</b> at this farm has learned it can actually bring in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Per hand, like <c>SimWorld.WorkGroundAllowanceFor</c></b>, so losing a farmhand in
    /// summer halves next spring's field without the farm forgetting what it knows.
    /// </para>
    /// <para>
    /// <b>Zero means it has never sown anything</b>, and that is the state a brand-new farm is
    /// in — <see cref="Core.SimWorld.HarvestOneFarmCanBringIn"/> falls back to the old
    /// prediction as an opening guess. The prediction is demoted from a ruling to a first
    /// guess rather than deleted, so <b>nobody is ever worse than today</b>.
    /// </para>
    /// </remarks>
    public int FieldTilesLearned { get; set; }

    /// <summary>
    /// The walk to the nearest food store that <see cref="FieldTilesLearned"/> was learned at.
    /// </summary>
    /// <remarks>
    /// <b>⭐ A memory that cannot be revised by the player is a scar.</b> The farm learned an
    /// answer about a walk; when the player builds a granary by the fields — or demolishes the
    /// near one — the old answer stopped being true, and the farm re-reckons from a fresh
    /// guess. <b>That is the lever that actually buys the thirteen tiles</b>, and it is the
    /// reason §4.3's placement warning ships in the same slice.
    /// </remarks>
    public int FieldWalkWhenLearned { get; set; } = -1;

    /// <summary>
    /// The tick the last standing tile of this autumn's crop was reaped — <b>how much autumn the
    /// farm had to spare</b> (D361). Zero until the field is cleared; reset when the crop ripens.
    /// </summary>
    /// <remarks>
    /// The measurement behind the probe: a farm that finished its autumn with time to reap one more
    /// tile per hand learns one more (<see cref="Core.SimWorld.LearnFromTheAutumn"/>). Under clock
    /// A the hands changing between spring and autumn probed the cap by accident often enough that
    /// a deliberate probe measured zero (D194's note); under clock B, with shorter walks and no
    /// such accident, a farm ten ticks out sat at five a hand with 18% of its autumn idle — the
    /// self-fulfilling cap D194 deleted, back by the side door.
    /// </remarks>
    public ulong FieldClearedAtTick { get; set; }

    /// <summary>The tick this was finished — what its condition is read from (`building-condition.md §4.1`, D552).</summary>
    public ulong RaisedAtTick { get; set; }

    /// <summary>
    /// ⭐ The id of the site this was raised from, or last moved to where it stands by — 0 for none: the founders', one laid out free,
    /// and any from a save before D1387. The view lays its ground out by this, so a building stands at the end of its plot it was
    /// watched going up at (`larkspur-art.md`; Joe: <i>"Systems carries it"</i>); 0 is laid out by its own id, as it always was.
    /// </summary>
    /// <remarks>⛔ Saved and never hashed: nothing in the sim reads it (`StateHash`, where the raise is mixed). A sim rule that ever does hashes it first.</remarks>
    public int RaisedFromSiteId { get; internal set; }

    /// <summary>
    /// ⭐ The door it had as it was raised, or as it was moved to where it stands (D1392, `doors.md §13`): the view lays it out by this, so a
    /// door that goes to another wall turns no roof round. None for a building with no door.
    /// </summary>
    /// <remarks>⛔ Saved and never hashed: nothing in the sim reads it (`SimWorld.DoorAsRaised.cs`).</remarks>
    public DoorPlace? DoorAsRaised { get; internal set; }

    /// <summary>The tick the builders last mended it, or 0 never — the clock starts over from the later stamp.</summary>
    public ulong RepairedAtTick { get; set; }

    /// <summary>
    /// Whether it has fallen in — closed until the builders mend it (`building-condition.md §4.5`, D555). Set by the
    /// season's walk when its condition turns <em>ruin</em>, cleared by the repair; a decision made at a moment, so a
    /// fact (hashed sparsely, saved), not a per-read derivation.
    /// </summary>
    public bool Closed { get; set; }

    /// <summary>
    /// A tavern's evenings this season (W3) — the card's count of who came; cleared at the season's turn. Bookkeeping for the
    /// card: saved, not hashed (it restates the evenings the villagers' own hashed counts already carry, D335).
    /// </summary>
    public int EveningsThisSeason { get; set; }

    /// <summary>
    /// Days a groundskeeper has begun keeping this cemetery this season (W4, `cemetery.md §5.2`, call 9) — at the season's turn,
    /// <c>cemetery_tended_days_a_season</c> of them make it sound again; cleared there. Saved when set, and hashed sparsely: it decides a
    /// repair stamp.
    /// </summary>
    public int TendedDaysThisSeason { get; set; }

    /// <summary>Whether this year's field is one tile a hand bigger than the farm had proven (D361) — the probe, so a rot can undo it.</summary>
    public bool FieldProbedThisYear { get; set; }

    /// <summary>
    /// The probe failed once at this walk — the extra tile rotted — so the farm does not try again
    /// until the walk changes (D361). Without this a farm at its true limit would rot a tile every
    /// other year, which is the weather D167 spent a decision deleting.
    /// </summary>
    public bool FieldProbeFailed { get; set; }

    /// <summary>
    /// How many head the herd on this barn has (D590, `livestock.md §0`: the herd lives on the barn). Zero on every
    /// other workplace, and on a barn until a boat brings one.
    /// </summary>
    public int HerdHead { get; set; }

    /// <summary>
    /// The herd's growth toward its next head — an integer accumulator with a stated threshold (`livestock.md §6.2`),
    /// stepped in commit 2.
    /// </summary>
    public int HerdGrowth { get; set; }

    /// <summary>
    /// Hay a herdsman has put out on the pasture and the herd has not yet eaten (D593) — what the herd eats in winter,
    /// never the barn's store directly.
    /// </summary>
    public int HayPutOut { get; set; }

    /// <summary>Pasture tiles cut for hay this year, in the pasture's own order — back to none each spring (D593).</summary>
    public int HayCutThisYear { get; set; }

    /// <summary>
    /// The kind of animal this barn keeps (W10, `warm-clothing.md §5.1`) — an id in <c>SimConfig.Animals</c>, picked on the
    /// barn's card while it holds no head (<c>SimWorld.SetHerdKind</c>). Null for a barn never picked, which keeps cattle:
    /// every herd before W10. Read through <c>SimWorld.AnimalOf</c>, never directly. A fact: saved and hashed only when set.
    /// </summary>
    public int? HerdKind { get; set; }

    /// <summary>
    /// Head shorn this year (W10, `warm-clothing.md §5.3`) — <see cref="HayCutThisYear"/>'s shape: a cursor, back to none at the
    /// year's turn, never a memory per head. The view draws that many of the flock shorn (§8).
    /// </summary>
    public int ShornThisYear { get; set; }

    /// <summary>
    /// How far across the pasture the shearing has got this year (D1059) — one cursor a barn, back to none at the year's turn, never a
    /// memory per head: every head whose <c>SimWorld.ShearKey</c> is below it is shorn. Across the pasture in strips, so the next
    /// sheep is a step or none from the last; a lamb born behind it is never shorn that year, and no sheep the view has drawn shorn
    /// is drawn fleeced again.
    /// </summary>
    public long ShearFrontier { get; set; }

    /// <summary>
    /// The trips left in the building's handcart — <b>0 for no cart</b> (`handcart.md §13.2`; Joe, 2026-11-05: <i>"one more
    /// owner of the same good"</i>). Only a standing market or trading post ever owns one (<see cref="IsACartOwner"/>); every
    /// other workplace stays at nought for ever.
    /// </summary>
    /// <remarks>
    /// <c>Household.HandcartUses</c>' shape one owner over: the cart serves the <i>counter</i>, which is the building's, as the
    /// household's serves the larder. Filled from a store's count by a worker who pushes it here (<c>BehaviorSystem.TakeAHandcart</c>),
    /// worn a trip when a worker brings it back to the door, gone at nought and another fetched. Who has it in their hands is
    /// <c>Villager.CartForTheWorks</c> (with <c>PushingACart</c>); a cart nobody has out stands at the building, which is where
    /// the map draws it. Hashed sparsely under its own tag, so a village whose trades have no cart hashes as before.
    /// </remarks>
    public int HandcartUses { get; set; }

    /// <summary>
    /// The building this workplace stands in, when it is not its trade's own (<c>JobRow.WorksAt</c>) — a marketer's
    /// <see cref="BuildingKind.MarketStall"/> (W14, D852). Null for every other workplace, which stands in its trade's
    /// building; read through <c>SimWorld.BuildingKindOf(Workplace)</c>, never directly. Saved and hashed only when set.
    /// </summary>
    public BuildingKind? RaisedAs { get; internal set; }

    /// <summary>
    /// Whether this building may own a handcart (`handcart.md §13.2`): a <b>standing, open</b> market or trading post. A site
    /// is not an owner, and a closed building asks the carpenter for nothing.
    /// </summary>
    public bool IsACartOwner => IsAHutCartOwner || (!IsSite && Places > 0 && Kind is JobKind.Marketer or JobKind.Merchant);

    /// <summary>
    /// ⭐ A hunter's lodge or a fishing hut owns its own handcart (`food-in-the-huts.md §5`, D965; Joe: <i>"(a) The hut's own
    /// cart"</i>) — §13's works' cart one more owner over: a standing lodge or hut with seats. Its worker takes it at the door to
    /// carry <c>cart_armfuls</c> out of the buffer, and pushes it back to the hut. ⚠️ Not the forager's hut: Joe's ask named the
    /// hunters and the fishers, and a forager's buffer is a gather or two.
    /// </summary>
    public bool IsAHutCartOwner => !IsSite && Places > 0 && Kind is JobKind.Hunter or JobKind.Fisher;

    /// <summary>
    /// The pasture a barn's fence closes round — its tiles as the zone map indexes them, sorted, frozen at <i>Fence the
    /// pasture</i> (D598, `livestock.md §0.2`). Empty on every other workplace and on an unfenced barn. A fact: saved,
    /// hashed sparsely. ⛔ Never follows the paint — the ground is locked while it is not empty.
    /// </summary>
    public List<int> FencedTiles { get; set; } = new();

    /// <summary>The tile outside the fence's gate — the lane into the pasture (D598). Null with no fence.</summary>
    public GridPos? FenceGate { get; set; }

    /// <summary>Whether the fence stands (its walls are up) — false while its site is being built (D598).</summary>
    public bool FenceStands { get; set; }

    /// <summary>True when there is no room for anyone else.</summary>
    /// <summary>
    /// How many hands the player has insisted on here, or null to let the village
    /// decide (D51).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ NULL IS NO LONGER REACHABLE FROM THE GAME, AND THE IDEA IT NAMED IS GONE</b>
    /// (Joe, 2026-08-16: *"i want village decides gone entirely from all aspects of the game
    /// for now"*). It survives as one thing only: <em>nobody has turned this building down
    /// yet</em>, which is why <see cref="Places"/> falls back to <see cref="Capacity"/>. There
    /// is no control that returns a building to it, and no label that mentions it.
    /// </para>
    /// <para>
    /// <b>⚠️ It is kept rather than replaced with an explicit seed for one measured reason:</b>
    /// the state hash mixes it <em>sparsely</em>, so a village nobody has staffed by hand
    /// hashes exactly as it did before this control existed. Seeding every workplace at its
    /// capacity would be behaviourally identical (that is what the fallback already does) and
    /// would move every golden in the suite for no change in the game — a cost with no payoff.
    /// </para>
    /// <para>
    /// <b>Null was the default and stays the default.</b> The pillar this sits
    /// beside (§2.2) exists to delete Banished's slotting of N workers into a building,
    /// and a game that opens with a number on every workplace is that game whatever the
    /// numbers say. An override is opt-in: a player who never touches one plays the
    /// village the quota describes.
    /// </para>
    /// <para>
    /// <b>What is overridden is the count, never the person.</b> The player says how
    /// many; proximity, household and catchment still choose who, and every "why is
    /// Elias here?" sentence stays true. That is D42's zoning pattern applied to
    /// labour — you paint the neighbourhood, the sim picks the tile.
    /// </para>
    /// <para>
    /// Player intent, so it is sim state: hashed, deterministic, part of the seed
    /// contract, exactly as zones are.
    /// </para>
    /// </remarks>
    public int? StaffingOverride { get; set; }

    /// <summary>
    /// Where the player has asked this site to sit in the build queue, or null for
    /// "wherever it was marked" (D105).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Null and a number are different states, exactly as with
    /// <see cref="StaffingOverride"/></b> — "I have not touched this" is not the same fact as
    /// "I put it third", and the state hash keeps them apart. It also means the control is a
    /// provable no-op until somebody uses it: a village played without ever reordering
    /// anything hashes as though the control did not exist.
    /// </para>
    /// <para>
    /// <b>Sorted against <see cref="Id"/> when it is null</b>, so the default order is the
    /// order things were marked and a player who reorders one site does not have to reorder
    /// all of them.
    /// </para>
    /// </remarks>
    public int? QueueRank { get; set; }

    /// <summary>What this site sorts by in the build queue.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ A DEMOLITION LEADS THE QUEUE, AND WITHOUT THAT A BUSY VILLAGE WOULD NEVER PULL
    /// ANYTHING DOWN.</b> A demolition site takes a fresh workplace id, and the fallback rank is
    /// the id — so it sorted **behind every site already marked**, and a player who keeps building
    /// keeps pushing it back for ever. *Marking something for demolition and watching nothing
    /// happen is the shape Joe hit.*
    /// </para>
    /// <para>
    /// <b>⭐ It is also the right order on its own terms:</b> demolition is cheap (half the work,
    /// no materials) and is usually **clearing the way for the very thing behind it in the queue**.
    /// Taking it first is what a crew would do. ⚠️ It cannot starve construction for long — there
    /// is a bounded number of things standing to pull down, and each is quick.
    /// </para>
    /// <para>
    /// ⚠️ <b>Demolitions still sort among themselves by id</b>, so the order they were marked in
    /// survives — the same promise the ordinary fallback makes.
    /// </para>
    /// <para>
    /// ⭐ <b>And a house's rebuild trails it</b> (`house-tiers.md §4.5`, D721): behind every other site, among themselves by
    /// id — so a granary, a roofless family's house or a repair is never delayed by a village improving its streets. There
    /// is only ever one standing, and <c>SimWorld.MoveInBuildQueue</c> will not move it.
    /// </para>
    /// </remarks>
    public int EffectiveQueueRank => Construction switch
    {
        { Demolishing: true } => int.MinValue / 2 + Id,
        // ⭐ W8 (`fire-and-blight.md §5.2.4`): what a fire burnt down is raised again ahead of everything but a demolition.
        { AfterAFire: true } => int.MinValue / 4 + Id,
        { RebuildsHome: true } => int.MaxValue / 2 + Id,
        // ⭐ W9 (`paving.md §4.5`, assumed overnight): a stretch of road trails every building the player has marked — it is
        // the village improving its streets — unless the player moves it up the queue himself.
        { PavesTiles: not null } => QueueRank ?? (int.MaxValue / 4) + Id,
        _ => QueueRank ?? Id,
    };

    /// <summary>
    /// Hands the village will actually staff here — the override if there is one,
    /// otherwise what physically fits.
    /// </summary>
    /// <remarks>
    /// The single place the two are reconciled. Everything that used to ask
    /// <see cref="Capacity"/> asks this instead, so an override cannot be honoured by
    /// half the code and ignored by the other half — which is this project's most
    /// repeated bug.
    /// </remarks>
    public int Places => Closed ? 0 : StaffingOverride ?? Capacity;

    // ---------------------------------------------------------------
    //  Its history (`specs/building-history.md §2.1–§2.2`, D1172)
    // ---------------------------------------------------------------

    private readonly SortedDictionary<Goods, int> _madeEver = new();

    /// <summary>
    /// ⭐ What this workplace has made in its life, a count a good — sparse, in good order (`building-history.md §2.1`).
    /// </summary>
    /// <remarks>
    /// Added to where the village's own tally is, by the same amount (<c>SimWorld.MadeAt</c>), so the sum over workplaces
    /// of a good is the village's count of it made at a workplace. ⛔ Saved and hashed. On an older save it starts at the
    /// load (<see cref="KeptSince"/>).
    /// </remarks>
    public IReadOnlyDictionary<Goods, int> MadeEver => _madeEver;

    /// <summary>How much of <paramref name="good"/> this workplace has made — nought for a good it never made.</summary>
    public int MadeEverOf(Goods good) => _madeEver.TryGetValue(good, out int made) ? made : 0;

    /// <summary>Count <paramref name="amount"/> of <paramref name="good"/> made here. ⛔ Only through <c>SimWorld.MadeAt</c>.</summary>
    internal void Made(Goods good, int amount) => _madeEver[good] = MadeEverOf(good) + amount;

    private readonly List<RollRow> _roll = new();

    /// <summary>
    /// ⭐ Everyone who has held a job here, in the order they first did (`building-history.md §2.2`). ⛔ Saved and hashed.
    /// </summary>
    public IReadOnlyList<RollRow> Roll => _roll;

    /// <summary>Which row is whose — derived from <see cref="Roll"/>, built on the first ask, ⛔ never saved or hashed (D335).</summary>
    private Dictionary<int, RollRow>? _rollIndex;

    /// <summary>The villager's row here, or null if they have never held a job here.</summary>
    public RollRow? RowOf(int villagerId) => RollIndex().TryGetValue(villagerId, out RollRow? row) ? row : null;

    /// <summary>
    /// ⛔ The tick this workplace's history began to be kept when it is not the day it was raised — the load of a save
    /// written before the history existed (§2.1). Null for every building raised since (its history is its whole life).
    /// </summary>
    /// <remarks>Saved (<c>kept_since</c>) and hashed, sparsely: a building whose history is its whole life mixes nothing.</remarks>
    public ulong? KeptSince { get; internal set; }

    /// <summary>
    /// ⭐ The longest-serving — the row with the most <see cref="RollRow.TicksWorked"/>, the earlier first on a tie, then the
    /// lower id. Read, never stored (§2.2).
    /// </summary>
    public RollRow? LongestServing
    {
        get
        {
            RollRow? best = null;
            foreach (RollRow row in _roll)
            {
                if (best is null || row.TicksWorked > best.TicksWorked
                    || (row.TicksWorked == best.TicksWorked && row.FirstTick < best.FirstTick)
                    || (row.TicksWorked == best.TicksWorked && row.FirstTick == best.FirstTick && row.VillagerId < best.VillagerId))
                {
                    best = row;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// The building burnt down (§2.2, D1178): what it made, who worked it and when that began to be kept go with it. `BurnDown`
    /// closes the workplace and `Mend` reopens the same object, so without this the history would outlive the fire.
    /// </summary>
    internal void ForgetTheHistory()
    {
        _madeEver.Clear();
        _roll.Clear();
        _rollIndex = null;
        KeptSince = null;
    }

    /// <summary>
    /// One tick of <paramref name="villagerId"/> holding a job here: their row, added the first tick it is asked, grows by
    /// one. ⛔ Only through <c>SimWorld.KeepTheRolls</c>.
    /// </summary>
    internal void WorkedATick(int villagerId, ulong tick)
    {
        Dictionary<int, RollRow> index = RollIndex();
        if (!index.TryGetValue(villagerId, out RollRow? row))
        {
            row = new RollRow(villagerId, tick);
            _roll.Add(row);
            index.Add(villagerId, row);
        }

        row.TicksWorked++;
    }

    private Dictionary<int, RollRow> RollIndex()
    {
        if (_rollIndex is null)
        {
            _rollIndex = new Dictionary<int, RollRow>(_roll.Count);
            foreach (RollRow row in _roll)
            {
                _rollIndex.Add(row.VillagerId, row);
            }
        }

        return _rollIndex;
    }

    public bool IsFull => WorkerIds.Count >= Places;

    /// <summary>Room still going spare.</summary>
    public int OpenPositions => Places - WorkerIds.Count;

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md §5`)
    // ---------------------------------------------------------------
    //
    // ⚠️ `Kind`, `Capacity` and `GatheringRadius` are not in the hash and ARE the building (§5.2). The
    // seats a building was raised with stay its seats — a re-tuned row reaches the next one built.
    // Left out: `_covered` and the wooded-tile cache, which are rebuilt on the first ask.

    internal JsonObject ToSave() => new()
    {
        ["id"] = Id,
        ["kind"] = SaveWriter.Enum(Kind),
        ["born_as"] = BornAs,
        ["given_name"] = GivenName,
        ["at"] = SaveWriter.Point(_position),
        ["facing"] = SaveWriter.Angle(Facing),
        ["width"] = ExtentWidth,
        ["height"] = ExtentHeight,
        ["capacity"] = Capacity,
        ["gathering_radius"] = GatheringRadius,
        ["mode"] = SaveWriter.Enum(Mode),
        ["forge_good"] = SaveWriter.Good(ForgeGood),
        ["make_good"] = SaveWriter.Good(MakeGood),

        // Only off its default (W7), so a save of a village that never touched it reads as one from before it existed.
        ["grows"] = Grows == DefaultGrows ? null : Grows,
        ["sews_coat"] = SewsCoat is Goods coat ? SaveWriter.Good(coat) : null,
        ["brews"] = Brews is Goods drink ? SaveWriter.Good(drink) : null,
        ["smokes"] = Smokes is Goods smoked ? SaveWriter.Good(smoked) : null,
        ["workers"] = SaveWriter.Ints(WorkerIds),
        ["construction"] = Construction?.ToSave(),
        ["store"] = Store.ToSave(),
        ["field_sixteenths_sown"] = FieldSixteenthsSown,
        ["field_hands_at_autumn"] = FieldHandsAtAutumn,
        ["field_tiles_learned"] = FieldTilesLearned,
        ["field_walk_when_learned"] = FieldWalkWhenLearned,
        ["field_cleared_at"] = SaveWriter.Hex(FieldClearedAtTick),
        ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
        ["raised_from_site"] = RaisedFromSiteId != 0 ? RaisedFromSiteId : null, // D1387: optional, so an older save reads none
        ["repaired_at"] = SaveWriter.Hex(RepairedAtTick),
        ["door_as_raised"] = DoorPlace.ToSave(DoorAsRaised), // D1392: optional, so an older save reads none
        ["closed"] = Closed,

        // W3's card count (D836) — an optional key, so a save from before reads a tavern nobody has come to yet.
        ["evenings_this_season"] = EveningsThisSeason != 0 ? EveningsThisSeason : null,
        ["tended_days"] = TendedDaysThisSeason != 0 ? TendedDaysThisSeason : null,
        ["field_probed_this_year"] = FieldProbedThisYear,
        ["field_probe_failed"] = FieldProbeFailed,
        ["staffing_override"] = StaffingOverride,
        ["queue_rank"] = QueueRank,
        ["herd_head"] = HerdHead,
        ["herd_growth"] = HerdGrowth,
        ["hay_put_out"] = HayPutOut,
        ["hay_cut_this_year"] = HayCutThisYear,

        // W10: only when a barn's kind is picked, so a save of a barn never picked reads as one from before there was a pick.
        ["herd_kind"] = HerdKind,
        ["shorn_this_year"] = ShornThisYear != 0 ? ShornThisYear : null,
        ["shear_frontier"] = ShearFrontier != 0 ? SaveWriter.Hex(ShearFrontier) : null,
        ["handcart_uses"] = HandcartUses,

        // W14 (D852): only when the workplace stands in a building that is not its trade's own — a marketer's stall.
        ["raised_as"] = RaisedAs is BuildingKind raised ? SaveWriter.Enum(raised) : null,
        ["fenced_tiles"] = FencedTiles.Count == 0 ? null : SaveWriter.Ints(FencedTiles),
        ["fence_gate"] = SaveWriter.GridPos(FenceGate),
        ["fence_stands"] = FenceStands,

        // ⭐ Its history (`building-history.md §2`, D1172): what it made and who worked it. `roll` is written for every workplace,
        // empty or not — its presence is what says the history was kept, so a save without it is one from before.
        ["made_ever"] = MadeEverToSave(),
        ["roll"] = RollToSave(),
        ["kept_since"] = SaveWriter.Hex(KeptSince),
    };

    private JsonArray MadeEverToSave()
    {
        var array = new JsonArray();
        foreach (KeyValuePair<Goods, int> made in _madeEver)
        {
            array.Add(new JsonArray(SaveWriter.Good(made.Key), made.Value));
        }

        return array;
    }

    private JsonArray RollToSave()
    {
        var array = new JsonArray();
        foreach (RollRow row in _roll)
        {
            array.Add(new JsonArray(row.VillagerId, checked((int)row.FirstTick), checked((int)row.TicksWorked)));
        }

        return array;
    }

    /// <param name="save">The workplace's object in the save.</param>
    /// <param name="loadTick">The tick the save was written at — where an older save's history begins (D1172).</param>
    /// <param name="buildings">Today's catalogue — a singleton's site saved as <i>"town hall 1 (building)"</i> reads <i>"town hall (building)"</i> (D1296).</param>
    internal static Workplace FromSave(SaveReader save, ulong loadTick, BuildingsCatalog buildings)
    {
        SaveReader? site = save.NullableObject("construction");
        string bornAs = site is null ? save.String("born_as") : buildings.NameAsItReadsToday(site.Enum<BuildingKind>("kind"), save.String("born_as"));
        var workplace = new Workplace
        {
            Id = save.Int("id"),
            Kind = save.Enum<JobKind>("kind"),
            Name = bornAs,
            Position = save.Point("at"),
            Facing = save.Angle("facing"),
            ExtentWidth = save.Int("width"),
            ExtentHeight = save.Int("height"),
            Capacity = save.Int("capacity"),
            GatheringRadius = save.Int("gathering_radius"),
            Mode = save.Enum<WorkMode>("mode"),
            ForgeGood = save.Good("forge_good"),
            MakeGood = save.Good("make_good"),
            Grows = save.NullableInt("grows") ?? DefaultGrows,
            SewsCoat = save.HasValue("sews_coat") ? save.Good("sews_coat") : null,
            Brews = save.HasValue("brews") ? save.Good("brews") : null,
            Smokes = save.HasValue("smokes") ? save.Good("smokes") : null,
            Construction = site is null ? null : ConstructionSite.FromSave(site, buildings),
            Store = Stockpile.FromSave(save.Object("store")),
            FieldSixteenthsSown = save.Int("field_sixteenths_sown"),
            FieldHandsAtAutumn = save.Int("field_hands_at_autumn"),
            FieldTilesLearned = save.Int("field_tiles_learned"),
            FieldWalkWhenLearned = save.Int("field_walk_when_learned"),
            FieldClearedAtTick = save.ULong("field_cleared_at"),
            RaisedAtTick = save.ULong("raised_at"),
            RaisedFromSiteId = save.HasValue("raised_from_site") ? save.Int("raised_from_site") : 0,
            RepairedAtTick = save.ULong("repaired_at"),
            DoorAsRaised = DoorPlace.FromSave(save),
            Closed = save.HasValue("closed") && save.Bool("closed"),
            EveningsThisSeason = save.HasValue("evenings_this_season") ? save.Int("evenings_this_season") : 0,
            TendedDaysThisSeason = save.HasValue("tended_days") ? save.Int("tended_days") : 0,
            FieldProbedThisYear = save.Bool("field_probed_this_year"),
            FieldProbeFailed = save.Bool("field_probe_failed"),
            StaffingOverride = save.NullableInt("staffing_override"),
            QueueRank = save.NullableInt("queue_rank"),
            HerdHead = save.Int("herd_head"),
            HerdGrowth = save.Int("herd_growth"),
            HayPutOut = save.Int("hay_put_out"),
            HayCutThisYear = save.Int("hay_cut_this_year"),
            HerdKind = save.HasValue("herd_kind") ? save.NullableInt("herd_kind") : null,
            // ⚠️ "not_asking_the_boats" (W10's barn ask, D1040–D1045) is read by nobody since D1046: the post's order buys.
            ShornThisYear = save.HasValue("shorn_this_year") ? save.Int("shorn_this_year") : 0,
            ShearFrontier = save.HasValue("shear_frontier") ? save.Long("shear_frontier") : 0,
            HandcartUses = save.Int("handcart_uses"),
            RaisedAs = save.HasValue("raised_as") ? save.NullableEnum<BuildingKind>("raised_as") : null,

            // Read tolerantly (D598): a format-8 save written before fences has none of the three.
            FencedTiles = save.HasValue("fenced_tiles") ? save.Ints("fenced_tiles") : new List<int>(),
            FenceGate = save.HasValue("fence_gate") ? save.NullableGridPos("fence_gate") : null,
            FenceStands = save.HasValue("fence_stands") && save.Bool("fence_stands"),
        };

        workplace.Rename(save.NullableString("given_name"));
        workplace.WorkerIds.AddRange(save.Ints("workers"));
        workplace.ReadTheHistory(save, loadTick);
        return workplace;
    }

    /// <summary>
    /// ⭐ What it made and who worked it, as saved — or, from a save written before the history existed, a history that begins
    /// at the load: nothing made, and a row for each hand holding a job here, from the load (`building-history.md §2.1–§2.2`).
    /// A site keeps no history (its builders are not the building's; the building raised is a new workplace).
    /// </summary>
    private void ReadTheHistory(SaveReader save, ulong loadTick)
    {
        if (save.Has("roll"))
        {
            List<(int Good, int Made)> made = save.Pairs("made_ever");
            for (int i = 0; i < made.Count; i++)
            {
                _madeEver.Add(save.GoodAt(made[i].Good, $"made_ever[{i}][0]"), made[i].Made);
            }

            foreach ((int id, int first, int ticks) in save.Triples("roll"))
            {
                _roll.Add(new RollRow(id, (ulong)first, (ulong)ticks));
            }

            KeptSince = save.NullableULong("kept_since");
            return;
        }

        if (IsSite)
        {
            return;
        }

        KeptSince = loadTick;
        foreach (int worker in WorkerIds)
        {
            _roll.Add(new RollRow(worker, loadTick));
        }
    }
}

/// <summary>
/// One stint's recipe at a mill or an oven (D522, `specs/food-chain.md §4`) — see
/// <c>SimWorld.BatchFor</c>.
/// </summary>
/// <param name="Trade">Who works it.</param>
/// <param name="Input">What one batch takes.</param>
/// <param name="InputPerBatch">How much of the input one batch takes.</param>
/// <param name="Output">What one batch makes.</param>
/// <param name="OutputPerBatch">How much one batch makes, before a tool and a technique.</param>
/// <param name="Firing">Firewood burned once a stint, when the oven is lit — nought for the mill.</param>
/// <param name="Ticks">Ticks one batch takes.</param>
/// <param name="PerStint">Batches before walking home.</param>
/// <param name="Verb">The card's verb: grind, bake.</param>
/// <param name="OneOf">One batch, in a sentence: a grind, a bake.</param>
public readonly record struct Batch(
    JobKind Trade, Goods Input, int InputPerBatch, Goods Output, int OutputPerBatch,
    int Firing, int Ticks, int PerStint, string Verb, string OneOf);

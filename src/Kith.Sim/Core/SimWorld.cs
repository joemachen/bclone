using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// The single root of all simulation state.
/// </summary>
/// <remarks>
/// <para>
/// If it affects the simulation, it lives here (or is reachable from here) and
/// is mixed into <see cref="StateHash"/>. One root makes "what is the state?" a
/// question with exactly one answer — which is what makes determinism testable,
/// saves possible, and desyncs findable.
/// </para>
/// <para>
/// The renderer may <em>read</em> this. It must never write to it (DESIGN.md §3).
/// </para>
/// </remarks>
public sealed partial class SimWorld : IObstacles
{
    /// <summary>
    /// Ticks elapsed. The sim's only notion of time — there is no wall clock in
    /// here, by design and by build-time enforcement (BannedSymbols.txt).
    /// </summary>
    public ulong Tick { get; internal set; }

    /// <summary>
    /// Days elapsed, counting the first as 1 — so 0 can mean "never" in a day stamp (D427).
    /// </summary>
    /// <remarks>
    /// Derived from <see cref="Tick"/>, never stored. ⚠️ A day is <c>ticks_per_day</c> — four
    /// ticks — which is why nothing in the village can do a thing "every day" that takes longer
    /// than a tile's walk.
    /// </remarks>
    public int Today => (int)(Tick / (ulong)Config.TicksPerDay) + 1;

    /// <summary>
    /// Seasons since the founding, the first being 0 — the clock contentment's held causes count in (W2, D800). A season
    /// turns on the tick this changes.
    /// </summary>
    public int SeasonNumber => (int)(Tick / ((ulong)Config.TicksPerDay * (ulong)Config.DaysPerSeason));

    /// <summary>Seeded generator. Its state is part of world state.</summary>
    public DeterministicRandom Rng;

    /// <summary>Tunables for this run. Immutable once the run starts.</summary>
    public SimConfig Config { get; }

    /// <summary>
    /// What the goods are — <b>the one place the sim asks</b> (`goods-catalog.md`, D210).
    /// </summary>
    /// <remarks>
    /// Built once from <see cref="Config"/> and never mutated, like the config itself. Everything
    /// that used to <c>switch</c> over <see cref="Goods"/> asks this instead.
    /// </remarks>
    public GoodsCatalog GoodsCatalog { get; }

    /// <summary>What the fields can grow — the one place the sim asks (`Crop.cs`, D348).</summary>
    public CropsCatalog Crops { get; }

    /// <summary>What the trades are — the one place the sim asks (`jobs-catalog.md`, D218).</summary>
    public JobsCatalog JobsCatalog { get; }

    /// <summary>The batch trades — the mill, the oven, the tailor's shop, the workshop — as rows (`batch-trade.md §3`, W1).</summary>
    public BatchCatalog Batches { get; }

    /// <summary>What the techniques are — the one place the sim asks (`tech-tree.md`).</summary>
    public TechniquesCatalog TechniquesCatalog { get; }

    /// <summary>
    /// Things worth stopping for, waiting for the view to show them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠️ NOT HASHED, AND IT MUST NOT BE.</b> This is a queue for the view, not a fact about the
    /// village — the same class of thing as <c>_terrainGeneration</c>, whose own comment says
    /// *"bookkeeping about a cache, not a fact about the village."* **Two runs that disagree about
    /// what is in here have already diverged on whatever raised it**, and every raiser writes to
    /// the village log too.
    /// </para>
    /// <para>
    /// <b>⛔ It is drained by whoever reads it, and a headless run simply never does.</b> That has
    /// to be harmless: the sim must not care whether anybody is watching, so nothing here is ever
    /// waited on and the list growing unread across a three-hundred-year run costs a few strings.
    /// </para>
    /// </remarks>
    public List<Moment> Moments { get; } = new();

    /// <summary>Raise something worth stopping for — <b>and say it in the log as well</b>.</summary>
    /// <remarks>
    /// <b>One call does both on purpose.</b> A moment that only appeared in a modal would be a
    /// thing the audit trail never knew happened, and this project has spent whole sessions inside
    /// that log.
    /// </remarks>
    internal void RaiseMoment(
        string title,
        string body,
        bool stops = true,
        LogCategory category = LogCategory.Discovery,
        IReadOnlyList<MomentMark>? marks = null)
    {
        var moment = new Moment { Title = title, Body = body, WaitsToBeDismissed = stops, Marks = marks?.ToArray() ?? Array.Empty<MomentMark>() };
        Moments.Add(moment);
        Narrate(moment.LogLine, category);
    }

    /// <summary>The libraries standing in the village, and what is written in them.</summary>
    /// <remarks>
    /// <b>Its own list, because a library is not a store, a workplace or a home</b> — see
    /// <see cref="Library"/>. Order is placement order and it is hashed, like every other list of
    /// buildings here.
    /// </remarks>
    public List<Library> Libraries { get; } = new();

    /// <summary>The town hall, if one stands. <b>There is never more than one</b> (D38).</summary>
    /// <remarks>
    /// <b>A nullable field rather than a list, and that is the singleton stated in the type</b> —
    /// <em>a list that can only hold one thing is a list somebody will eventually put two things
    /// in.</em> See <see cref="TownHall"/> and `specs/town-hall.md`.
    /// </remarks>
    public TownHall? TownHall { get; internal set; }

    /// <summary>The wells standing in the village (D427, `organic-housing.md §9.12`).</summary>
    /// <remarks>
    /// <b>Its own list, for the library's reason</b> — a well is not a store, a workplace or a home.
    /// Placement order, hashed sparsely: a village with none hashes as it did before wells existed.
    /// </remarks>
    public List<Well> Wells { get; } = new();

    /// <summary>
    /// The tick the village's first granary began keeping count, or 0 if none ever has.
    /// </summary>
    /// <remarks>
    /// <b>Never cleared</b> — pulling the granary down does not unlearn writing, any more than
    /// burning a ledger un-teaches the person who kept it.
    /// </remarks>
    public ulong FirstGranaryTick { get; private set; }

    /// <summary>
    /// ⭐ W6 piece 2 (`health.md §6.3`): the tick of the village's first illness — piece 1's or a first fever — when herbalism is
    /// learned; null until then. Fever kills nobody until <c>fever_grace_years</c> after it (Joe's call 3). Set once and never
    /// moved; saved; hashed sparsely. A save from before reads null, and the next illness sets it.
    /// </summary>
    public ulong? FirstIllnessTick { get; set; }

    /// <summary>
    /// ⭐ W6 piece 3 (`health.md §7.2`): the tick of the village's first outbreak — the first day <c>infirmary_outbreak_at</c> (3)
    /// lay fevered at once — when the infirmary is learned; null until then. Set once and never moved; saved; hashed sparsely. A
    /// save from before reads null, and the next day's count sets it.
    /// </summary>
    public ulong? FirstOutbreakTick { get; set; }

    /// <summary>Whether the village has already been told it can write. An edge, said once.</summary>
    internal bool SaidTheyCanWrite { get; set; }

    // ---------------------------------------------------------------
    //  The food ledger (D387, `specs/storage-and-distribution.md §12.4`)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ THE BIRTH GATE READS THE HARVEST, NOT THE GRANARY. §12.3 said it in July: *the granary
    // is a stock and the gate wants a rate — a proportional birth gate is the real answer.* The
    // stock gate (D153/D385) opens whenever the granary holds what everyone alive would want, and
    // a full granary says nothing about whether the huts can feed one more; an unattended village
    // bred to the granary's ceiling of twenty-six on two forager seats that feed fourteen, and
    // starved, every time the dice fell that way (D385 recovered; D386's plots did not). The
    // ledger is what the village actually brought in — every gather, catch, kill and reaped
    // tile, the year it happened — and a couple has a child only if last year's harvest fed
    // everyone alive with one more mouth to spare. ⛔ Hashed, all three: they decide births.

    /// <summary>Food produced since the year began — every gather, catch, kill and reaped tile.</summary>
    public int FoodProducedThisYear { get; private set; }

    /// <summary>What the last full year brought in.</summary>
    public int FoodProducedLastYear { get; private set; }

    /// <summary>How many full years the ledger has closed. Zero means there is no harvest to judge by yet.</summary>
    public int FoodLedgerYears { get; private set; }

    /// <summary>Food eaten since the year began — every meal, from a larder, a shelf or somebody's arms.</summary>
    /// <remarks>
    /// ⭐⭐ THE HARVEST IS JUDGED AGAINST WHAT WAS EATEN, NOT WHAT WOULD BE. The first draft
    /// compared the ledger to the meals everyone alive <em>would</em> eat in a year, and the
    /// shipped village — shelves full, foragers idle, bringing in exactly what was eaten —
    /// read as short by a tenth every year, bred nothing for thirty, and aged out for want of a
    /// generation: people eat when they are hungry, not on the calendar the sum assumes. What
    /// came in against what went down is the one pair that says whether the village lived
    /// within its harvest, and at a full shelf the two are equal, which is what a full shelf
    /// means. ⚠️ Three other readings were built and measured first — a year the shelves stood
    /// full at a season's turn (they refill every summer through a growing deficit), the
    /// hands' idle ticks credited as harvest (a thinning ring does not scale), and the shelf
    /// level year on year (it bounces round full and the gate with it) — and every one of them
    /// let the fixture breed to twenty and starve.
    /// </remarks>
    public int FoodEatenThisYear { get; private set; }

    /// <summary>What was eaten over the last full year.</summary>
    public int FoodEatenLastYear { get; private set; }

    /// <summary>A producer put food into the world (D387). Called where the food comes into being, never where it is put down.</summary>
    internal void RecordFoodProduced(Goods goods, int amount)
    {
        if (amount > 0)
        {
            FoodProducedThisYear += amount;
            FoodEverProduced += amount;
            _foodEverProducedOf[goods] = FoodEverProducedOf(goods) + amount;
        }
    }

    /// <summary>Somebody ate (D387). Called from the one place a meal is taken.</summary>
    internal void RecordFoodEaten(int amount)
    {
        if (amount > 0)
        {
            FoodEatenThisYear += amount;
            FoodEverEaten += amount;
        }
    }

    /// <summary>Every unit of food any source ever produced, and every unit ever eaten (D397).</summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The two ends of the food journey, for the conservation guard</b> — Joe: *"double
    /// check the journey for all food from all sources … through the delivery to the granary /
    /// market then to the villager's homes and then being consumed."* Produced − eaten − held
    /// anywhere (<see cref="FoodHeldAnywhere"/>) must read zero on every tick, or a unit has gone
    /// somewhere the village cannot name. The founding cart's food was never produced, so the
    /// guard reads what is held at tick zero as its baseline.
    /// </para>
    /// <para>
    /// Statistics, not state — the shape of <see cref="LogsEverFelled"/>: nothing in the sim
    /// reads them, so they are not hashed.
    /// </para>
    /// </remarks>
    public int FoodEverProduced { get; private set; }

    /// <summary>
    /// Food that came up the valley with a band of nomads (D572) — neither produced nor eaten here, so the ledger's
    /// third door: produced + brought in − eaten = held. Saved; not hashed, like its siblings.
    /// </summary>
    public int FoodEverBroughtIn { get; internal set; }

    /// <summary>What each edible good's sources ever produced — the same counter, by good (D397).</summary>
    public int FoodEverProducedOf(Goods goods) =>
        _foodEverProducedOf.TryGetValue(goods, out int amount) ? amount : 0;

    private readonly Dictionary<Goods, int> _foodEverProducedOf = new();

    public int FoodEverEaten { get; private set; }

    /// <summary>
    /// Every unit of food anywhere in the valley — every stockpile (shelves, larders, huts),
    /// every villager's hands, and every heap on the ground (D397).
    /// </summary>
    /// <remarks>
    /// ⚠️ Not <see cref="FoodTheVillageHolds"/>, which is the number the RULES read (shelves that
    /// accept food, and huts) and deliberately leaves out larders, a closed store's shelves, hands
    /// and the ground. This is the accountant's number, for the conservation guard alone.
    /// </remarks>
    public int FoodHeldAnywhere()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += FoodIn(store);
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            total += FoodIn(Villagers[i].Carried);
        }

        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            for (int g = 0; g < edible.Count; g++)
            {
                if (GroundStacks[i].Goods == edible[g])
                {
                    total += GroundStacks[i].Amount;
                }
            }
        }

        return total;
    }

    /// <summary>The year turned: last year's harvest is what this year's births are judged by (D387).</summary>
    internal void CloseTheFoodYear()
    {
        FoodProducedLastYear = FoodProducedThisYear;
        FoodEatenLastYear = FoodEatenThisYear;
        FoodProducedThisYear = 0;
        FoodEatenThisYear = 0;
        FoodLedgerYears++;

        if (!TheHarvestFeedsOneMore() && Population > 0)
        {
            Narrate(
                $"Last year the village brought in {FoodProducedLastYear.Grouped()} food and ate "
                + $"{FoodEatenLastYear.Grouped()} — no room at the table for another child until "
                + $"the harvest catches up. {Clock.SeasonAndYear()}.", LogCategory.Season);
        }
    }

    /// <summary>
    /// Whether the village lived within its harvest last year (D387) — what came in was at least
    /// what was eaten — and so may have one more mouth. True until a first full year has been
    /// recorded, because there is nothing to judge by.
    /// </summary>
    /// <remarks>
    /// <b>No margin, on purpose.</b> At a full shelf the two are equal, and a margin of even a
    /// child's share held the gate shut through whole generations. A village at its harvest's
    /// edge bears a child in a year the ledger says it can, eats a little more the next, and
    /// the ledger says it cannot — that is the damped hover at capacity D155 called pressure,
    /// against the twenty-two-to-five crash the level gate alone allowed.
    /// </remarks>
    public bool TheHarvestFeedsOneMore() =>
        FoodLedgerYears == 0
        || FoodProducedLastYear >= FoodEatenLastYear;

    /// <summary>
    /// Whether anybody here can write — <b>and it comes out of the granary</b> (D32, §7a).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE PLAYER DOES NOT SET OUT TO INVENT WRITING. THEY SET OUT NOT TO STARVE.</b>
    /// `tech-tree.md §7a`, Joe's own design: <em>"the granary is a staffed building whose job is
    /// counting. A keeper who has tallied stores for long enough begins marking the sacks with
    /// signs of her own devising. Tally marks → notation → letters."</em>
    /// </para>
    /// <para>
    /// <b>⛔ IT EXISTS BECAUSE THE LIBRARY WAS OFFERED FROM TICK ONE AND THAT READ AS WRONG</b>
    /// (Joe, from play): *"it feels too early for the library to be necessary… you just stabilised,
    /// now build a library? Maybe a smoother transition to writing."* **`buildings-plan.md §10`
    /// had said the same thing in a different vocabulary** — knowledge is step 8 of 11 — and the
    /// phase plan argued its way past that for the techniques and then shipped the *building*
    /// anyway. *He found it by playing in ten minutes.*
    /// </para>
    /// <para>
    /// <b>⭐ And it makes the storage branch feed the knowing branch</b>, which is §7a's structural
    /// point rather than its flavour: the tree stops being parallel columns and becomes a web.
    /// </para>
    /// </remarks>
    public bool HasLiteracy =>
        FirstGranaryTick > 0
        && Tick >= FirstGranaryTick + ((ulong)Config.LiteracyYears * (ulong)Config.TicksPerYear);

    /// <summary>
    /// Raise a library for nothing, beside the granary that taught them. Returns where, or null.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ BESIDE THE GRANARY, AND THE POSITION IS THE STORY.</b> Literacy came out of keeping
    /// that building's count (D32, `tech-tree.md §7a`), so the records start where the counting
    /// happened. *A library dropped at the village centre would be sited sensibly and mean
    /// nothing.*
    /// </para>
    /// <para>
    /// <b>⛔ Free, and the only free one.</b> Every library after this costs materials — which is
    /// what keeps *which techniques do you preserve?* a decision rather than a formality.
    /// </para>
    /// <para>
    /// ⚠️ <b>It can fail, and failing quietly would be the worst version.</b> A valley with no
    /// clear ground near the granary gets told so; the caller says it out loud.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether the village has been given a library it has not yet put anywhere.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE GIFT IS THE MATERIALS, AND THE PLAYER CHOOSES THE SPOT</b> (Joe, from play,
    /// 2026-08-26): *"I think it's best to let the user place the library."* **The sim sited the
    /// first one beside the granary and he did not want that** — which is the same instinct that
    /// produced the relocate condition, arriving one step earlier: *the village may give you a
    /// building; it should not choose where you keep it.*
    /// </para>
    /// <para>
    /// <b>⭐ Materials free, work still owed.</b> The villagers gathered the timber and stone; they
    /// still have to raise the thing. **A building that appeared finished would be the only one in
    /// the game nobody built** — the exception D230 has just finished removing from demolition.
    /// </para>
    /// <para>
    /// ⛔ <b>Exactly one.</b> It is spent by the first library marked, and every library after it
    /// costs what a library costs — which is what keeps the shelf cap a decision.
    /// </para>
    /// </remarks>
    public bool AFreeLibraryIsOwed { get; internal set; }

    /// <summary>
    /// Whether the village has been given a smithy it has not yet put anywhere (D395, D444) — the
    /// library's gift, one building over: materials free, work owed, the player's spot, exactly one.
    /// </summary>
    public bool AFreeSmithyIsOwed { get; internal set; }

    /// <summary>
    /// ⭐ Whether the village has learned every technique there is, once (W5, D922) — the latch the great library is learned
    /// on. Never cleared: a technique lost afterwards does not take the building back.
    /// </summary>
    public bool GreatLibraryLearned { get; internal set; }

    /// <summary>The great library's gift, unplaced — the library's shape: materials free, work owed, exactly one (D922).</summary>
    public bool AFreeGreatLibraryIsOwed { get; internal set; }

    /// <summary>Whether the village log has already said the first path wore through (D358). Once, ever.</summary>
    /// <remarks>Hashed sparsely: a village whose grass is still whole mixes nothing.</remarks>
    public bool AFirstPathHasWorn { get; internal set; }

    /// <summary>
    /// Whether the village has been given a town hall it has not yet put anywhere.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE SAME GIFT MECHANISM AS THE LIBRARY, ON PURPOSE</b> (`specs/town-hall.md §4`).
    /// The materials are free, the crew still raise it, and <b>the player chooses the spot</b> —
    /// three rulings Joe already made once, and a second gift that behaved differently would be a
    /// second thing to learn for no reason.
    /// </para>
    /// <para>
    /// <b>⛔ EXACTLY ONE, EVER — and here that is stronger than the library's "exactly one free".</b>
    /// A town hall is a <b>singleton</b> (D38), so there is no second one to charge for. Pulling it
    /// down does not re-offer the gift: <em>the founders only die once.</em> Moving it (D229) is
    /// the answer to putting it in the wrong place.
    /// </para>
    /// </remarks>
    public bool ATownHallIsOwed { get; internal set; }

    /// <summary>
    /// Whether the village has already been told its founders are all gone.
    /// </summary>
    /// <remarks>
    /// <b>Fires once, ever.</b> Separate from <see cref="ATownHallIsOwed"/> because the gift is
    /// spent when the hall is marked and this is not — <em>"has this village outlived its
    /// founders?"</em> stays true afterwards, and a later slice's collections tab reads it.
    /// </remarks>
    public bool SaidTheFoundersAreGone { get; internal set; }

    /// <summary>Whether any standing library has a shelf free.</summary>
    public bool AnyShelfFree()
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (!Libraries[i].Closed && Libraries[i].HasRoom)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Write a technique down, if there is a shelf for it. Returns the library that took it.
    /// </summary>
    /// <remarks>
    /// <b>⭐ THE FIRST LIBRARY WITH ROOM, IN PLACEMENT ORDER</b> — stated so it cannot become an
    /// unordered tie (D15). It matters more than it looks: **which building holds a record is what
    /// a later slice's fire will take**, so *"whichever happened to be first in memory"* would make
    /// a fire's outcome unreproducible from the seed.
    /// </remarks>
    internal Library? WriteDown(int techniqueId, string foundBy)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            // A library that has fallen in takes no record and gives none (`building-condition.md §4.5`).
            if (!Libraries[i].Closed && Libraries[i].HasRoom)
            {
                Libraries[i].Records.Add(new LibraryRecord(techniqueId, foundBy, Clock.Year));
                return Libraries[i];
            }
        }

        return null;
    }

    /// <summary>Pull down a library, and lose whatever was written in it.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THIS IS WHAT KEEPS `Established` FROM BEING A RATCHET IN THIS SLICE.</b> Fire is not in
    /// this phase (`phase-4-the-tech-tree.md §3`), so **demolition is the only way a record can be
    /// lost** — and without it, everything written down would be permanent and §11's *"the
    /// collections become a ratchet"* failure mode would arrive by the back door. A technique whose
    /// record is gone falls back to being worth exactly as many living knowers as it has.
    /// </para>
    /// <para>
    /// <b>⛔ It warns by saying what is being destroyed</b>, the way demolishing a full store does
    /// — the player is told what they are about to forget, not merely that a building is going.
    /// </para>
    /// </remarks>
    public void Demolish(Library library)
    {
        ArgumentNullException.ThrowIfNull(library);

        StandingChanged();
        if (!Libraries.Remove(library))
        {
            throw new ArgumentException($"{library.Name} is not standing.", nameof(library));
        }

        if (library.Records.Count == 0)
        {
            Narrate($"{Capitalised(library.Name)} was pulled down. Nothing was written in it. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
            return;
        }

        var lost = new System.Text.StringBuilder();
        for (int i = 0; i < library.Records.Count; i++)
        {
            if (i > 0)
            {
                lost.Append(i == library.Records.Count - 1 ? " and " : ", ");
            }

            lost.Append(TechniquesCatalog[library.Records[i].TechniqueId].Name);
        }

        Narrate($"{Capitalised(library.Name)} was pulled down, and with it the village's record "
            + $"of {lost}. {Clock.SeasonAndYear()}.", LogCategory.Discovery);
    }

    /// <summary>Whether a technique is written down anywhere that still stands.</summary>
    public bool IsWrittenDown(int techniqueId)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (!Libraries[i].Closed && Libraries[i].Holds(techniqueId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What the village knows, one state per technique, indexed by technique id.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ REDUNDANT BY CONSTRUCTION, AND STORED ANYWAY — FOR THE EDGE.</b>
    /// <see cref="Systems.KnowledgeSystem"/> recomputes it every tick from who is alive, so it can
    /// never disagree with the village's own people. **What it buys is the transition**: the log
    /// has to say *"the village learned this"* and *"this went with her"*, and a sentence on an
    /// edge needs to know what was true a tick ago.
    /// <b>It is hashed</b>, because <see cref="YieldWithTechnique"/> reads it — and state the sim
    /// reads that the hash cannot see is two runs that read identical and are not.
    /// </remarks>
    public KnowledgeState[] KnowledgeStates { get; }

    /// <summary>
    /// The villager id who last held each technique, so the village can name them when it is lost.
    /// </summary>
    /// <remarks>
    /// <b>An id rather than a name</b>, because a name is a string and this is hashed state. The
    /// dead stay in <see cref="Villagers"/> with <c>Alive</c> false, so the name is still there to
    /// be looked up on the tick it is needed.
    /// </remarks>
    public int[] LastKnowerIds { get; }

    /// <summary>What the buildings are — the one place the sim asks (`buildings-catalog.md`).</summary>
    /// <remarks>
    /// <b>The last of the four enums D168 named</b> (<c>Goods</c>, <c>JobKind</c>,
    /// <c>BuildingKind</c>, <c>Terrain</c>) to get a row behind it. Everything that used to
    /// <c>switch</c> over a building — its name, its cost, the store it becomes, the trade worked
    /// there, its ring, its buffer, how many live in it — asks this instead.
    /// </remarks>
    public BuildingsCatalog BuildingsCatalog { get; }

    /// <summary>
    /// A stockpile with a slot for every good <em>this run</em> has (D210, slice 1b).
    /// </summary>
    /// <remarks>
    /// <b>⭐ One place, so a new kind of store cannot be born the wrong size.</b> Every larder,
    /// buffer and cart in the village is sized from the same catalogue — which is what stops a
    /// village holding a good its own state hash never mixes, a determinism bug that would surface
    /// as an unreproducible run rather than as an error.
    /// </remarks>
    internal Stockpile NewStockpile() => new(GoodsCatalog.Count);

    /// <summary>A household's larder — <b>the one stockpile whose walls come from a building row</b> (D399).</summary>
    /// <remarks>
    /// The home's <c>local_store_cap</c>, so house tiers raise it later by changing a row (D206).
    /// ⚠️ A household with no house still has a larder of this size: they are a family, not a
    /// building (the cold start), and giving the roofless an unbounded shelf would make *"build a
    /// house"* a storage decision.
    /// </remarks>
    internal Stockpile NewLarder() =>
        new(GoodsCatalog.Count) { Capacity = LarderCapacity };

    /// <summary>How much a larder holds, food and firewood together (D399) — the cabin's, and a roofless family's.</summary>
    public int LarderCapacity => LarderCapacityOf(BuildingKind.Home);

    /// <summary>A dwelling row's larder (`house-tiers.md §4.1`): 400 a cabin, 600 a cottage, 800 a manor as shipped.</summary>
    public int LarderCapacityOf(BuildingKind dwelling) =>
        BuildingsCatalog[dwelling]?.LocalStoreCap is int cap && cap > 0
            ? cap
            : int.MaxValue;

    /// <summary>
    /// ⭐ THE ONE DOOR (`house-tiers.md §4.6`, D719): the row the family's house is — cabin, cottage or manor — and the
    /// cabin's for a family with no house. Everything about a house that a row says (its burn, its larder, its wear,
    /// its warmth, its recipe, how many it holds) is asked here. ⚠️ The house's GROUND is not: every dwelling row stands
    /// on the cabin's extent (the validator refuses any other), so the footprint, the plot and the fence read the cabin.
    /// </summary>
    public BuildingRow HomeRowOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        BuildingKind kind = household.HasHome ? household.HomeKind : BuildingKind.Home;
        return BuildingsCatalog[kind] ?? BuildingsCatalog[BuildingKind.Home]
            ?? throw new InvalidOperationException("The catalogue has no house row.");
    }

    /// <summary>
    /// Make the family's house <paramref name="dwelling"/> — the kind and the larder's walls together, so a larder is
    /// never the wrong size for its house (`house-tiers.md §4.1`). A family moving into a smaller house keeps what it
    /// holds; the walls only refuse what comes next.
    /// </summary>
    internal void SetHomeKind(Household household, BuildingKind dwelling)
    {
        ArgumentNullException.ThrowIfNull(household);
        household.HomeKind = dwelling;
        household.Stockpile.Capacity = LarderCapacityOf(dwelling);
    }

    /// <summary>
    /// Firewood the family's house burns in a winter (`house-tiers.md §4.2`) — its row's <c>winter_firewood</c>. For the
    /// cabin it is <see cref="VillageEconomy.FirewoodPerHouseholdPerWinter"/> to the log.
    /// </summary>
    public int WinterFirewoodOf(Household household) => HomeRowOf(household).WinterFirewood;

    /// <summary>
    /// What the family keeps at home against a winter — a winter's burn and the buffer over it, the household's own
    /// house's (`house-tiers.md §4.3`). For the cabin it is <see cref="VillageEconomy.FirewoodStoreWantedPerHousehold"/>.
    /// ⛔ The survival floor is NOT this: <c>VillageEconomy</c> still derives against the cabin (§4.3).
    /// </summary>
    public int FirewoodWantedFor(Household household) =>
        WinterFirewoodOf(household) * Config.WinterBufferPercent / 100;

    /// <summary>Structured sink. Entries are stamped with the current tick.</summary>
    public ISimLogger Logger { get; }

    /// <summary>
    /// The calendar for the current tick.
    /// </summary>
    /// <remarks>
    /// Computed on demand rather than stored. Storing it meant the clock lagged
    /// <see cref="Tick"/> by one — the tick counter advanced at the end of
    /// <c>StepOnce</c> while the cached calendar still described the tick just
    /// finished — so the UI would have shown a date and a tick that disagreed.
    /// Deriving it makes that class of bug impossible, and keeps the calendar out
    /// of the state hash entirely, since it carries no information the tick does
    /// not already have.
    /// </remarks>
    public SimClock Clock => SimClock.FromTick(Tick, Config);

    /// <summary>
    /// Everyone in the village, ordered by id and never reordered.
    /// </summary>
    /// <remarks>
    /// A stable ordered list, deliberately not a dictionary. .NET guarantees no
    /// iteration order for <c>Dictionary</c>, and with N villagers competing for M
    /// jobs, iteration order decides who picks first — which would make the whole
    /// village non-deterministic (spec §4b).
    /// </remarks>
    public List<Villager> Villagers { get; } = new();

    /// <summary>Every household, ordered by id.</summary>
    public List<Household> Households { get; } = new();

    /// <summary>
    /// The shared travel-cost field. One instance, for everything that asks
    /// "how far is that" (DESIGN.md §2.6).
    /// </summary>
    public TravelCostField TravelCost { get; }

    /// <summary>
    /// ⭐ The furthest one walking tick can carry anybody, in tiles (D1029): base ⁄ the cheapest ground there is to enter —
    /// cobbles (`paving.md`), or a bridge's deck if a kind of bridge is cheaper still.
    /// </summary>
    /// <remarks>
    /// D463's steady pace strides <c>BaseTileCost ⁄ entry cost</c> a tick, and nothing makes a tick longer: a slope and a
    /// cart on grass only make the ground dearer (both validated at 100 % or more). Until W9 the cheapest ground was packed earth,
    /// 1.25 tiles, under the √2 the view snaps past; cobbles stride 1.67 and gravel 1.43, and every walking tick on a road
    /// was drawn as a hop and a freeze (Joe: <i>"all kinds of villagers jumping around on the hollowmere save"</i>). The
    /// view's snap line reads this. Config and catalog never change in play, so it is worked out once; not hashed (D335).
    /// </remarks>
    public Fixed LongestStride => _longestStride ??= Fixed.FromRatio(TravelCostField.BaseTileCost, CheapestGround());

    private Fixed? _longestStride;

    /// <summary>The cheapest entry cost any ground can have: cobbles (validated the cheapest path), or a cheaper deck.</summary>
    private int CheapestGround()
    {
        int cheapest = Config.PathCobbleTileCost;
        for (int id = 0; id < BuildingsCatalog.Count; id++)
        {
            if (BuildingsCatalog.Has(id) && BuildingsCatalog[id].DeckTileCost is > 0 and int deck && deck < cheapest)
            {
                cheapest = deck;
            }
        }

        return cheapest;
    }

    /// <summary>
    /// The valley, generated from this run's seed (D18).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>No longer immutable</b> (`specs/mutable-terrain.md`). It said the hash *"covers it
    /// once and it can never drift"*, which was true of the contents and never of the
    /// hashing: <c>StateHash.MixMap</c> has always walked the live tile array on every
    /// <c>Compute</c>, so a changed tile has always been covered. What genuinely had to be
    /// built was the cache-invalidation path D41 predicted.
    /// </para>
    /// <para>
    /// <b>Change it through <see cref="SetTerrain"/>, not through the map</b>, or nothing
    /// finds out.
    /// </para>
    /// </remarks>
    public GeneratedMap Map { get; }

    /// <summary>Where the player has said the village may build (D42).</summary>
    public ZoneMap Zones { get; private set; } = null!;

    /// <summary>How trodden every tile is — the desire paths (§2.6, D358). Sim state, hashed.</summary>
    public PathWear Paths { get; private set; } = null!;

    /// <summary>How much of each good the player wants kept (D62).</summary>
    /// <remarks>
    /// Player intent, so it lives beside <see cref="Zones"/> rather than in
    /// <see cref="Config"/>: a config value is what the world is made of, and this is
    /// something somebody decided during a run.
    /// </remarks>
    public StockLimits StockLimits { get; }

    /// <summary>
    /// The trading post's standing orders, <i>keep N</i>: sell what the village holds above N (Joe, D586 call 3;
    /// `trade.md §4.5`).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>A stock limit's shape exactly</b> — a nullable number a good, null and zero different instructions — so it
    /// <i>is</i> one: the same class, saved and hashed the same sparse way (D590). The merchant reads it (D594):
    /// <c>SimWorld.AboveTheKeep</c> is the most he carries down.
    /// </remarks>
    public StockLimits TradeKeep { get; }

    /// <summary>The trading post's standing orders, <i>buy up to M</i> (`trade.md §4.5`) — <see cref="TradeKeep"/>'s twin.</summary>
    public StockLimits TradeBuy { get; }

    /// <summary>
    /// The next boat — due, on its way, at the post, or leaving (`trade.md §4.4`, D590). Null only until the region
    /// wakes: from then on the next is scheduled the tick the last has gone (D595), so it is never null between visits.
    /// </summary>
    public TradeBoat? Boat { get; internal set; }

    /// <summary>How many boats have come — the count the boat's clock hashes on, as the knock's does (`trade.md §4.4`).</summary>
    public int BoatsEverCame { get; internal set; }

    /// <summary>
    /// What each neighbour holds, in <c>neighbours</c> row order (`trade.md §4.2`, D590) — all zero until the region
    /// wakes with the first trading post.
    /// </summary>
    public IReadOnlyList<NeighbourStock> NeighbourStocks { get; }

    /// <summary>How many people the player wants on each kind of work (D106).</summary>
    /// <remarks>
    /// Banished's professions panel. <b>The player always has an opinion</b> — every
    /// profession carries an explicit number from the first frame (D136), and since
    /// 2026-08-16 there is no *"village decides"* anywhere in the game to hand one back to.
    /// See <see cref="JobLimits"/> for why this is allowed to ask for <em>more</em> than the
    /// village would choose, where a stock limit may only ask for less.
    /// </remarks>
    public JobLimits JobLimits { get; } = new();

    /// <summary>
    /// Whether the village <b>shares the work out among itself</b> every few years, or leaves
    /// everyone where they stand — <b>on unless the player switches it off</b> (Joe, 2026-09-03).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ WHAT IT SWITCHES OFF IS THE TEARDOWN, AND NOTHING ELSE.</b>
    /// <see cref="Systems.LabourAllocator.Reshuffle"/> clears <em>every</em> allocation in the
    /// village and rebuilds it from scratch, which is how somebody who has spent fifteen years
    /// becoming a good woodcutter ends up a marketer. With this off, that pass does not run and
    /// <see cref="Systems.LabourAllocator.TakeUpSlack"/> runs in its place.
    /// </para>
    /// <para>
    /// ⛔ <b>THE VILLAGE DOES NOT STOP REACTING, AND IT MUST NOT.</b> Slack still fills empty
    /// seats, still lets go of anyone who can no longer do the job, and still answers a death the
    /// same tick (D47) — *"the one person who split logs dies in the first week of winter"* is not
    /// something a preference may switch off. **What stops is the churn, not the labour system.**
    /// </para>
    /// <para>
    /// ⚠️ <b>So "off" means: your professions numbers are the only thing that moves anybody.</b>
    /// A player who never touches the panel and switches this off gets a village that keeps the
    /// arrangement it has — which is the point, and also the failure mode: nobody is ever
    /// re-matched to a nearer workplace, so a bad early posting is now permanent until you say
    /// otherwise. *That is a fair trade to offer and a rotten one to make silently*, which is why
    /// it is a switch and not a tuning value.
    /// </para>
    /// <para>
    /// ⭐ <b>Player intent, so it lives here beside <see cref="JobLimits"/> and
    /// <see cref="StockLimits"/> rather than in <see cref="Config"/></b> — a config value is what
    /// the world is made of; this is something somebody decided during a run. It is hashed
    /// <b>only when it is off</b>, so a village that never opens Settings is byte-identical to one
    /// from before the switch existed.
    /// </para>
    /// </remarks>
    public bool VillageSharesOutWork { get; set; } = true;

    /// <summary>
    /// Set or clear how many people should be on a kind of work, and say what it will cost.
    /// </summary>
    /// <remarks>
    /// <b>Always obeyed, and warned about when it takes hands off something that keeps people
    /// alive</b> — D62's shape exactly. A game that refuses the player's number is arguing with
    /// them; one that obeys silently has killed them without saying so. The warning fires once,
    /// when the number is set, rather than every tick the village is short (D42's rule about
    /// the distance warning).
    /// </remarks>
    public PlacementVerdict SetJobLimit(JobKind kind, int? target)
    {
        if (!JobLimits.Set(kind, target))
        {
            return PlacementVerdict.Fine;
        }

        // ⭐ THE CHANGE LANDS THE SAME CALL, NOT ON THE NEXT SLACK PASS (D396, Joe's QA pass:
        // a number typed on the professions panel took up to fifteen days to move anybody —
        // `labour_slack_ticks` is 60 — and read as the sim ignoring him). The death rule (D47)
        // already runs the slack pass off-cadence; a player's instruction is at least as urgent.
        // Only when something changed: `JobLimits.Set` returned false above for a no-op.
        Systems.LabourAllocator.TakeUpSlack(this);

        if (target is not int asked)
        {
            Log(Logging.LogLevel.Info, "labour",
                $"{Describe(kind)} is left to the village again. {Clock.SeasonAndYear()}.");
            return PlacementVerdict.Fine;
        }

        int seats = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == kind)
            {
                seats += Workplaces[i].Capacity;
            }
        }

        Log(Logging.LogLevel.Info, "labour",
            $"You asked for {asked} on {Describe(kind)}. {Clock.SeasonAndYear()}.");

        if (asked > seats)
        {
            return PlacementVerdict.Yes(
                $"There is only room for {seats} on {Describe(kind)}, so {asked} cannot all be "
                + "put to work. Build somewhere for them first.");
        }

        // ⛔ NO WARNING FOR A ZERO (D373, Joe: *"remove the firewood warning from the control
        // bar"*). This said *"Nobody will be put on splitting firewood at all"* the moment the
        // row read 0 and sat on the placement line for the rest of the session — a sentence about
        // a number the player had just typed and could see. The row is the warning.
        return PlacementVerdict.Fine;
    }

    // ⭐ Six arms naming six trades; the gerund is a column on the row now (D218). The old
    // default arm — `kind.ToString().ToLowerInvariant()` — is gone with them: a trade that
    // reaches here has a row, because the validator refuses a catalogue missing a built-in id.
    private string Describe(JobKind kind) => JobsCatalog.DoingOf(kind);

    /// <summary>
    /// Everyone old enough and well enough to hold a job — the number
    /// <see cref="Laborers"/> is the remainder of.
    /// </summary>
    /// <remarks>
    /// <b>Beside <see cref="Laborers"/> on purpose (D148).</b> The professions panel showed
    /// *"Laborer 1"* to a player with four villagers who had assigned all four, and there was
    /// no figure anywhere saying what the 1 was one *of*. Keeping the two definitions adjacent
    /// is what stops them drifting into disagreeing about who counts.
    /// </remarks>
    public int AbleAdults
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                // A pupil is not one of the village's hands (D754) — at school instead of at work, which is the cost.
                if (Villagers[i].Alive && Villagers[i].CanTakeAJob)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>Able adults with no job — the hands everything spare is done by (D63).</summary>
    public int Laborers
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                if (Villagers[i].IsLaborer)
                {
                    count++;
                }
            }

            return count;
        }
    }

    // `world.FoodSource` and `world.TreeStand` went in `forests-and-gathering.md` slice 5.
    // They were Phase 0's single berry patch and single stand of trees, and they outlived the
    // plural lists that replaced them by five phases — a yield-per-gather and a
    // yield-per-cut, read from one place while the village worked eight others.
    //
    // ⚠️ THE FIELDS WENT THERE; THE CLASSES DID NOT, AND THIS COMMENT SAID OTHERWISE FOR A
    // MONTH (D159). `TreeStand` survived holding nothing at all and `FoodSource` survived
    // holding one static predicate, which is now `SeasonRules.IsGatherable`. Both are gone.

    /// <summary>Every workplace, ordered by id.</summary>
    public List<Workplace> Workplaces { get; } = new();

    /// <summary>
    /// Buildings that exist to hold things — the granary and the materials warehouse.
    /// </summary>
    /// <remarks>
    /// Ordered by id and never reordered, for the same reason the villagers are: this
    /// list decides which store a producer walks to when two are equally close, and a
    /// tie resolved by iteration order is a desync waiting to happen.
    /// </remarks>
    public List<StoreBuilding> StoreBuildings { get; } = new();

    // ---------------------------------------------------------------
    //  Stores, in the plural (D38)
    // ---------------------------------------------------------------
    //
    // There used to be a Granary, a StorageShed and a Market here, each returning
    // the FIRST building of its kind. Thirteen call sites read them, and every one
    // was correct only while the village had exactly one of each — so the moment
    // placement let a player build a second granary, it would have been silently
    // ignored by, among other things, the gate that decides whether anyone is born.
    //
    // They are deleted rather than kept alongside these, deliberately: each of those
    // call sites needed a DECISION, not a rename — is this question about the whole
    // village, or about the nearest building? Leaving a singular accessor in place
    // would have let the ones nobody re-read keep the old answer.

    /// <summary>Total food across every granary in the village.</summary>
    /// <remarks>
    /// <b>⚠️ Literally what it says, and that is why it is no longer what decisions read.</b>
    /// It counts <see cref="StoreBuildings"/> and nothing else. Use it for the panel, where the
    /// player is being told what is in the buildings; use <see cref="FoodTheVillageHolds"/> for
    /// any question of the form *does the village have enough food?*
    /// </remarks>
    public int FoodInGranaries()
    {
        int total = 0;
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;

        for (int i = 0; i < edible.Count; i++)
        {
            Goods goods = edible[i];
            total += TotalAccepting(goods, store => store[goods]);
        }

        return total;
    }

    /// <summary>
    /// Food in the households' larders — <b>the part no rule reads</b> (D394, Joe: *"I don't want
    /// what is in the home larders to count against the limit. The limit should be what is in
    /// storage, in transit to storage and in markets — what is available to villagers outside of
    /// their home storage"*). Shown, never decided on.
    /// </summary>
    public int FoodInLarders()
    {
        int total = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            total += FoodIn(Households[i].Stockpile);
        }

        return total;
    }

    /// <summary>
    /// Food waiting in the huts — the producers' buffers, and the armfuls in transit — which is
    /// <see cref="FoodTheVillageHolds"/> less what is on the shelves (D394).
    /// </summary>
    public int FoodWaitingInHuts() => FoodTheVillageHolds() - FoodInGranaries();

    /// <summary>
    /// A hut's buffer in armfuls still to be carried in — the number to say out loud when a
    /// lodge fills twenty times faster than it empties (D394).
    /// </summary>
    /// <remarks>
    /// Joe's lodge held 2,103 meat behind a bar reading *food 245*: a hunt brings 900 in fifteen
    /// ticks and a carry takes forty, so the buffer swells and nothing on screen said so. A
    /// buffer at half its capacity or more is one the hands cannot keep up with.
    /// </remarks>
    public int ArmfulsWaitingIn(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        int food = FoodIn(workplace.Store);
        int armful = Config.CarryCapacity < 1 ? 1 : Config.CarryCapacity;
        return (food + armful - 1) / armful;
    }

    /// <summary>Whether a hut's buffer has outrun the carrying — half full or more (D394).</summary>
    public bool BufferIsSwollen(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return !workplace.IsSite && workplace.Store.Capacity > 0
            && FoodIn(workplace.Store) * 2 >= workplace.Store.Capacity;
    }

    /// <summary>
    /// ⭐ The seats a met limit keeps for the carrying (D683): every seat of every standing hut of this trade whose
    /// buffer is swollen. Zero while none is — and then the old rule holds, a met limit stands the trade down.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe's Hollowmere, Year 25: the lodge held 2,184 meat and the shelves 636, so the 2,500 meat row was met —
    /// <see cref="HeldAgainstItsLimit"/> counts every buffer (D420) — and the met limit stood the hunters down. Nobody
    /// but the producer and the marketer clears a buffer (D370), the marketer reaches a lodge only after every counter
    /// is stocked and every dead larder emptied, and one carrier at a time took an armful a trip: the uncollected meat
    /// kept the limit met, the met limit kept the hunters off, and the lodge drained over years while two laborers
    /// stood idle. Joe's pick of three (D683): <i>"Hunters carry it in."</i> Measured first on the unattended harness
    /// (`ZzLodge`): with a free lodge and the shipped limits, the lodge fills in Year 1 and sits swollen for the whole
    /// fifty years with nobody seated in 29 valleys of 30 — there is no market there, so no marketer ever comes.
    /// </para>
    /// <para>
    /// <b>Every seat, not one, and not "the seats held now".</b> Swollen is D394's own word for a buffer the hands
    /// cannot keep up with, so the answer is all the hands. The quota derives what the village wants from its state
    /// (D16); reading who happens to hold a seat would make what it wants depend on what the allocator last did, and
    /// would read zero in exactly the stalled state this exists for. One carrier per hunt waiting
    /// (<c>ceil(food / meat_yield)</c>) was the other candidate: on a three-seat lodge it differs from this by one seat
    /// over a third of the swollen band, which no harness can tell apart, and it leaves a hunter standing as a laborer
    /// beside a lodge whose card says the hands cannot keep up. The seats fall to zero the tick the buffer drops below
    /// half; the marketer takes the rest as before.
    /// </para>
    /// </remarks>
    public int SeatsKeptToDrainSwollenBuffers(JobKind kind)
    {
        int seats = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace workplace = Workplaces[i];
            if (workplace.Kind == kind && BufferIsSwollen(workplace))
            {
                seats += workplace.Places;
            }
        }

        return seats;
    }

    /// <summary>
    /// ⭐ Whether every one of a hut's own hands may carry out of its buffer at once rather than one at a time (D683):
    /// the buffer is swollen (D394) and holds an armful for every seat filled, so nobody walks to it for nothing.
    /// </summary>
    /// <remarks>
    /// <see cref="SomebodyIsClearing"/>'s one claim per hut (D370) was written for a buffer of about one armful, where a
    /// second walker finds it empty; a lodge holds sixty-seven. Read only by the producer's own clearing
    /// (<c>TryClearOwnBuffer</c>) — the marketer's single claim in <c>PlanMarketErrand</c> is untouched. A buffer below
    /// an armful a hand keeps D370's one claim, so a farm's one-load buffer (D171) seldom qualifies and never sends a
    /// farmer for an empty armful.
    /// </remarks>
    public bool EveryHandMayCarry(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        return BufferIsSwollen(hut) && FoodIn(hut.Store) >= Config.CarryCapacity * hut.WorkerIds.Count;
    }

    /// <summary>
    /// The card's sentence for a buffer the hands cannot keep up with (D394) — and, when a met limit has stood the
    /// trade down and kept its seats for the carrying (D683), why the hands are carrying rather than working.
    /// </summary>
    /// <remarks>
    /// Joe's lodge card read <i>"Working — 2,184 waiting to be carried in, 55 armfuls"</i> with one hunter of three
    /// seated and the meat row met, and he asked whether there were not enough hunters. The reason is the limit, and
    /// the card names it; the top bar's ⚠ says the same thing from anywhere (<see cref="WhyTheLimitIsMet"/>).
    /// </remarks>
    public string SwollenBufferNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        int food = FoodIn(workplace.Store);
        int armfuls = ArmfulsWaitingIn(workplace);
        if (JobsCatalog.LimitedBy(workplace.Kind) is Goods limited && LimitIsMet(limited) && StockLimits.For(limited) is int limit)
        {
            return $"The village has its {limit.Grouped()} {GoodsCatalog.NameOf(limited)} ({HeldAgainstItsLimit(limited).Grouped()} stored), "
                + $"so the {JobsCatalog.PluralOf(workplace.Kind)} are carrying it in rather than {JobsCatalog.DoingOf(workplace.Kind)} — "
                + $"{food.Grouped()} waiting, {armfuls} armfuls.";
        }

        // ⭐ The warning first while it holds (`food-in-the-huts.md §4`, D964): the shelves thin, and the food here.
        return FoodWaitingNote(workplace) ?? $"Working — {food.Grouped()} waiting to be carried in, {armfuls} armfuls.";
    }

    /// <summary>
    /// Why nobody is posted at a workplace the village has no use for just now — or null while somebody is, while the
    /// village wants hands here (<see cref="IdleNote"/> says so and lights the marker), or while the player asked for
    /// nobody (D136).
    /// </summary>
    /// <remarks>
    /// D147 kept the map's marker quiet for an empty building the village has no use for and promised the inspector the
    /// sentence instead — <i>"nobody works here — the village needs no foresters at the moment, because the logs limit
    /// of 200 is met"</i> — and the card read <i>"Working — 0 of 3 at it"</i> instead for two months, until Joe's lodge
    /// with nobody seated said it was working (D683). The reason is the quota's own
    /// (<see cref="LabourQuota.WhyTheVillageWantsNone"/>), never restated here; the marker stays quiet.
    /// </remarks>
    public string? NobodyPostedNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (workplace.IsSite || workplace.Closed || workplace.StaffingOverride == 0 || workplace.WorkerIds.Count > 0
            || LabourQuota.For(this).For(workplace.Kind) > 0)
        {
            return null;
        }

        string why = LabourQuota.WhyTheVillageWantsNone(this, workplace.Kind)
            ?? $"the village needs no {JobsCatalog.PluralOf(workplace.Kind)} at the moment";
        string waiting = BufferWorthClearing(workplace)
            ? $" The marketer carries in what is left — {FoodIn(workplace.Store).Grouped()} waiting."
            : string.Empty;
        return $"Nobody is posted here — {why}.{waiting}";
    }

    /// <summary>
    /// ⭐ All the food the village is holding — its stores <em>and</em> its workplaces (D161).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This exists because <see cref="Workplace.Store"/> is about to be written to for the
    /// first time.</b> It has been on the type since D30 and nothing has ever put anything in
    /// it, so <see cref="FoodInGranaries"/> and <see cref="TotalFood"/> have never once
    /// disagreed. The farm fills a local store (`crops-and-orchards.md §3.1`), and on that day
    /// they diverge by up to a hundred food per farm — with the **birth gate**, the village-wide
    /// reason to gather, and the food stock limit all reading the blind one.
    /// </para>
    /// <para>
    /// <b>The failure it prevents is a village that quietly stops having children</b> because
    /// its food is in the wrong building — D155's symptom from a new direction, and structurally
    /// D81's bug: one comparison asking two different questions. D81 is recorded as *D76's seam
    /// for the fifth time*. **Found by writing the spec, before the farm existed.**
    /// </para>
    /// <para>
    /// <b>⚠️ Larders are deliberately excluded, and that boundary is load-bearing.</b> This sits
    /// between the two readers that already exist: wider than the granaries, narrower than
    /// <see cref="TotalFood"/>. A household's larder is food already *distributed* — counting it
    /// here would re-add the household term D153 deliberately removed from the birth gate.
    /// </para>
    /// </remarks>
    public int FoodTheVillageHolds()
    {
        int total = FoodInGranaries();
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Stockpile store = Workplaces[i].Store;
            for (int g = 0; g < edible.Count; g++)
            {
                total += store[edible[g]];
            }
        }

        return total;
    }

    /// <summary>Total logs anywhere a household or a builder could fetch them from.</summary>
    public int LogsInWarehouses() => TotalAccepting(Goods.Logs, static store => store.Logs);

    /// <summary>
    /// Total firewood the village can actually reach — the supply the fuel quota reads.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Any store that takes firewood, not only a warehouse (D79).</b> D29's rule is that a pile
    /// in <em>somebody's house</em> is not supply, because no errand reaches it — and that
    /// still holds, because household larders are not stores. But a cart and a storage pile
    /// are, and reading only warehouses made them invisible.
    /// </para>
    /// <para>
    /// <b>Measured by Joe, twice, and it starved his village.</b> A cold start has no warehouse,
    /// so this returned zero however much fuel was standing about: `WoodcuttersWanted` saw a
    /// village with no firewood at all and put every spare hand on the fuel chain, forever.
    /// His cart held <b>541 firewood</b> and nobody was foraging — <em>"they were cold too,
    /// but it was hunger that killed them."</em>
    /// </para>
    /// <para>
    /// <b>This is the D76 seam on the quota side</b>, which `specs/storage-piles.md §4.1`
    /// named and then did not fix. The lesson is that widening the finders was half the job:
    /// anything that answers <em>how much has the village got?</em> had the same bug.
    /// </para>
    /// </remarks>
    public int FirewoodInWarehouses() => TotalAccepting(Goods.Firewood, static store => store.Firewood);

    /// <summary>Firewood lying in heaps on the ground — split with nowhere to put it (D96), not yet carried in.</summary>
    public int FirewoodOnTheGround() => OnTheGround(Goods.Firewood);

    /// <summary>
    /// ⭐⭐ The firewood the village has made and nobody has burned — its stores' and its heaps'
    /// (D407). What a limit is met against and what the homes' want is weighed against.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>THE HEAPS WERE INVISIBLE, AND THAT WAS D395.</b> When the woodyard's store was full a
    /// split went down on the ground beside the hut (D96), and every "has the village enough?"
    /// counted the stores alone — so the woodcutter never saw the pile and split on: a two-home
    /// cold start held <b>718 firewood on the ground by tick 312</b> and 742 split for homes that
    /// wanted ~134, and the haulers later carried the heaps in past any limit (Joe, D395: *"firewood
    /// rose 400 → 962 past a set limit"*).
    /// </remarks>
    public int FirewoodTheVillageHas() => FirewoodInWarehouses() + FirewoodOnTheGround();

    /// <summary>
    /// ⭐⭐ Whether the village wants more firewood split — <b>the one question</b>, asked where a
    /// woodcutter sets out, before every split of a stint, and by the hiring quota (D407).
    /// </summary>
    /// <remarks>
    /// <para>
    /// With a limit set it is the player's number, met against the stores AND the heaps (D62's
    /// ceiling, and an ambition when it sits above what the homes want — the log limit's rule).
    /// With none, it is what the homes want: <see cref="LabourQuota.FirewoodShortfall"/>, the
    /// per-home target and the winter to come, against what they can fetch — the stores.
    /// </para>
    /// <para>
    /// ⚠️ <b>A split still goes ahead with the stores full</b> and sets its firewood down (D96): a
    /// split takes six logs out of the store, which is room, and a first draft that refused to split
    /// without room froze a village whose stores were packed with logs — the old endless splitting
    /// had been making that room all along (trap 117's shape).
    /// </para>
    /// <para>
    /// ⛔ <b>IT USED TO BE ONLY THE LIMIT</b> at the place a woodcutter set out, so with no limit set
    /// anybody seated at the hut split whenever there were logs — Joe, 2026-09-26: *"I can skip 10
    /// years without a woodcutter and still have lots of firewood. It seems like a non-factor."*
    /// </para>
    /// </remarks>
    public bool TheVillageWantsMoreFirewood() =>
        StockLimits.For(Goods.Firewood) is not null
            ? !LimitIsMet(Goods.Firewood)
            : LabourQuota.FirewoodShortfall(this) > 0;

    /// <summary>
    /// Whether a woodcutter may split a batch now (D538, `armful-and-meals.md §7a`): the village wants more
    /// firewood, and either it is short of its winter's need or the logs in store are more than the sites wait on.
    /// </summary>
    /// <remarks>
    /// <b>Derived floor, player ceiling (D62), and the ceiling yields to building between the two.</b> Under the
    /// derived need fuel comes first, as it always has (D17, D515), so nobody this rule holds back can freeze for
    /// it. Over it, the player's limit still asks for more — from spare logs only.
    /// </remarks>
    public bool MaySplitLogs() =>
        TheVillageWantsMoreFirewood()
        && (LabourQuota.FirewoodShortfall(this) > 0
            || LogsInWarehouses() - LogsTheSitesStillNeed() >= Config.LogsPerSplit);

    /// <summary>
    /// Logs every unfinished site still waits on — what a woodcutter leaves in the stores once the winter's
    /// firewood is in (D538). Summed when a woodcutter asks, never per tick for the village.
    /// </summary>
    public int LogsTheSitesStillNeed()
    {
        int waiting = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { IsFinished: false, Demolishing: false } site)
            {
                waiting += site.StillNeeded(Goods.Logs);
            }
        }

        return waiting;
    }


    /// <summary>
    /// How much of any good the village's stores hold between them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The general form of the three named totals above</b>, added for the overview panel,
    /// which lists every value of <see cref="Goods"/> rather than the three the economy
    /// happens to be derived against. Driving that panel off the enum is what makes a new
    /// good appear the day it is added instead of the day somebody remembers the panel.
    /// </para>
    /// <para>
    /// <b>The named three stay</b>, and are not thin wrappers over this one: each carries a
    /// hard-won argument about <em>which</em> stores count (D79's firewood, above), and
    /// collapsing them into a general reader is how those arguments get lost. This answers a
    /// different question — <em>what is standing in the stores?</em> — and callers that mean
    /// one of the other three should keep saying so.
    /// </para>
    /// </remarks>
    public int InStores(Goods goods) => TotalAccepting(goods, store => store[goods]);

    /// <summary>Sum a good across every store that will hold it, reachable or not — a fallen-in one's too: it still gives.</summary>
    private int TotalAccepting(Goods goods, Func<Stockpile, int> read)
    {
        int total = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Gives(goods))
            {
                total += read(StoreBuildings[i].Store);
            }
        }

        return total;
    }

    /// <summary>How much food the village's granaries can hold between them.</summary>
    public int GranaryCapacity() => TotalIn(StoreKind.Granary, static store => store.Capacity);

    private int TotalIn(StoreKind kind, Func<Stockpile, int> read)
    {
        int total = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Kind == kind)
            {
                total += read(StoreBuildings[i].Store);
            }
        }

        return total;
    }

    /// <summary>
    /// The nearest store of a kind that satisfies <paramref name="usable"/>, or null.
    /// </summary>
    /// <remarks>
    /// <b>Nearest by travel cost, not by list order</b>, so a village with two granaries
    /// sends people to the one they can actually get to — which is the whole point of
    /// being allowed to build a second. Unreachable stores are skipped: with water
    /// impassable (D40) a granary on the far bank is not a long walk, it is no walk at
    /// all. Ties go to the lower id so two runs never disagree.
    /// </remarks>
    /// <summary>
    /// The nearest store that will <em>take</em> this good, whatever kind of building it is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Ask by what a store holds, not by which building it is.</b> This is the fix for a
    /// bug that has now been patched four times: <c>TryTakeBuildingTimber</c>,
    /// <c>StoreForTheLoad</c>, the builder's material fetch and the woodcutter's log fetch
    /// each named <see cref="StoreKind.Warehouse"/> and each went blind the moment the goods were
    /// somewhere else. The founders' cart was the first store to expose it and the storage
    /// pile would have been the fifth.
    /// </para>
    /// <para>
    /// <em>"Where is the nearest warehouse?"</em> is a question about buildings.
    /// <em>"Where can I put these logs?"</em> is a question about goods, and only the second
    /// survives a new kind of store. <see cref="NearestStore"/> stays for the cases that
    /// genuinely mean a particular building — naming one, or refunding a demolition — but
    /// nothing that moves goods should be asking it.
    /// </para>
    /// <para>
    /// Unreachable stores are skipped and ties go to the lower id, exactly as
    /// <see cref="NearestStore"/> does: with water impassable (D40) a pile on the far bank
    /// is not a long walk, it is no walk at all.
    /// </para>
    /// </remarks>
    public StoreBuilding? NearestStoreAccepting(
        GridPos from, Goods goods, Func<StoreBuilding, bool> usable)
    {
        ArgumentNullException.ThrowIfNull(usable);

        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (!store.Accepts(goods) || !usable(store))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    public StoreBuilding? NearestStore(GridPos from, StoreKind kind, Func<StoreBuilding, bool> usable)
    {
        ArgumentNullException.ThrowIfNull(usable);

        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (store.Kind != kind || !usable(store))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    // ---------------------------------------------------------------
    //  Goods on the ground (D96)
    // ---------------------------------------------------------------

    /// <summary>
    /// Loads people have set down because nothing would take them (D96).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A list of its own, beside <see cref="StoreBuildings"/> and never inside it.</b> That
    /// separation is D96's supply-invisible restraint, bought structurally: every reader that
    /// answers <em>what has the village got?</em> or <em>where can this go?</em> walks the
    /// store list, so a heap is invisible to all of them without one of them being told.
    /// See <see cref="GroundStack"/> for why a fifth <see cref="StoreKind"/> would have been
    /// the sixth instalment of D76.
    /// </para>
    /// <para>
    /// Appended in the order things were put down and never reordered, for the reason the
    /// villagers and the stores are: this list decides which heap somebody walks to when two
    /// are equally close, and a tie resolved by iteration order is a desync waiting to happen.
    /// </para>
    /// </remarks>
    public List<GroundStack> GroundStacks { get; } = new();

    /// <summary>
    /// ⭐ What hunts for the hide left in the woods (D1004, `store-limits-by-trade.md §4.2`) — not the village's: not food, not
    /// counted against any row, not fetched. Appended as left; <see cref="Systems.CarcassSystem"/> takes each at its tick.
    /// </summary>
    public List<Carcass> Carcasses { get; } = new();

    /// <summary>The carcasses left since the season turned — the log says it once at the turn (D1004).</summary>
    public int CarcassesLeftThisSeason { get; set; }

    /// <summary>
    /// A hunt for the hide leaves its meat where the animal fell, to rot in <c>carcass_rot_days</c> (D1004; Joe: <i>"they should still hunt for leather and discard the meat if the leather cap isn't reached"</i>).
    /// </summary>
    public void LeaveACarcass(GridPos at, int meat)
    {
        Carcasses.Add(new Carcass
        {
            Position = at,
            Meat = meat,
            RotsAtTick = Tick + ((ulong)Config.CarcassRotDays * (ulong)Config.TicksPerDay),
        });
        CarcassesLeftThisSeason++;
    }

    /// <summary>How much of one good is lying in heaps across the valley.</summary>
    /// <remarks>
    /// <b>D134: the player could not see this, and it was the whole answer to a bug they could
    /// see.</b> Joe: <i>"it still feels wrong — there's never enough wood but so many trees are
    /// harvested."</i> Measured on his shape of village: **320 logs in store and 5,977 lying on
    /// the ground**, because a valley has one timber store, it fills, and every load after that
    /// is set down outside it and then correctly refused for pickup — there is still nowhere to
    /// put it. The Overview read "Logs 320" and said nothing about the mountain in the yard.
    /// A village drowning in timber that reports a shortage is a §1.1 failure, not a balance
    /// one, so the number exists to be shown.
    /// </remarks>
    public int OnTheGround(Goods goods) => _onTheGround[(int)goods];

    /// <summary>
    /// What lies in heaps, per good — <b>kept where a heap changes, never summed per ask</b> (D409).
    /// </summary>
    /// <remarks>
    /// ⭐ Every stock limit is met against the heaps now (D407's rule for firewood, made general),
    /// and <see cref="MayTake"/> is asked for every good by every idle adult with painted ground
    /// in front of them — a walk of every heap in the valley per good per adult per tick is
    /// exactly what CLAUDE.md's ⛔ rule forbids. <see cref="SetDown"/> and
    /// <see cref="TakeFromGround"/> are the only two places a heap changes, so the count moves
    /// there. ⚠️ A derived index: it restates <see cref="GroundStacks"/>, so it is not hashed (D335).
    /// </remarks>
    private readonly int[] _onTheGround;

    /// <summary>
    /// Put a load down where somebody is standing. The one door in.
    /// </summary>
    /// <remarks>
    /// <b>Last resort, never a choice</b> (D96) — the callers are the ones that have just
    /// found nowhere at all to put a load, and there are only three of them. Merged into a
    /// heap of the same good already on the tile, so a clearing worked over a year is one
    /// pile of logs rather than fifty stacked in the same square.
    /// </remarks>
    public void SetDown(GridPos position, Goods goods, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        SayIfThereIsNowhereAtAllForThis(goods);

        for (int i = 0; i < GroundStacks.Count; i++)
        {
            if (GroundStacks[i].Position == position && GroundStacks[i].Goods == goods)
            {
                GroundStacks[i].Amount += amount;
                _onTheGround[(int)goods] += amount;
                return;
            }
        }

        GroundStacks.Add(new GroundStack { Position = position, Goods = goods, Amount = amount });
        _onTheGround[(int)goods] += amount;
    }

    /// <summary>A free building the player marked, waiting for its ground to be cleared.</summary>
    /// <remarks>
    /// <b>The kind travels with the tile (D108).</b> This was a bare list of positions when the
    /// pile was the only free building; the builder's hut is the second, and a list that
    /// remembered only <em>where</em> would have raised a pile on ground somebody asked for a
    /// hut on.
    /// </remarks>
    /// <summary>A free building waiting for its ground to be cleared.</summary>
    /// <remarks>
    /// ⚠️ <b>The angle is here for the same reason <c>Kind</c> is</b> — that field was added when the
    /// builder's hut became the second free building, and the identical argument for the facing
    /// was simply not made at the time (D326). Without it a free building marked on wooded ground
    /// loses which way it was turned between the mark and the clearing, and cannot recover it.
    /// </remarks>
    /// <remarks>
    /// ⚠️ <b><c>internal</c> so <c>StateHash</c> could see the whole record</b> (D329). It used to be
    /// private, and the only thing outside this class could reach was a flattened list of tiles —
    /// **so which building was waiting, and which way round, was sim state nothing hashed.**
    /// ⭐ <b>Public since D726, for the second reader that needed all of it: the map.</b> A free building
    /// marked on wooded ground drew nothing, because the view could reach only the tiles (A36). A
    /// value type with no setters, so reading it changes nothing.
    /// </remarks>
    public readonly record struct PendingBuilding(Point Position, BuildingKind Kind, Angle Facing);

    private readonly List<PendingBuilding> _waitingOnTheGround = new();

    /// <summary>
    /// Free buildings the player has marked whose ground is still being cleared (D100, D108).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Player intent, so it is sim state and it is hashed</b> (D42's rule, D51's case): two
    /// runs of one seed given the same marks must produce the same village, and a building that
    /// is coming is a different world from one that is not.
    /// </para>
    /// <para>
    /// <b>Deliberately not a <see cref="ConstructionSite"/>.</b> A site needs a builder to tick
    /// it, and the whole point of a free building is that it needs nobody — a site would put
    /// the builder dependency back and re-open the window D95 died in. This is a waiting list,
    /// which is what it actually is.
    /// </para>
    /// </remarks>
    public IReadOnlyList<GridPos> BuildingsWaitingOnTheGround
    {
        get
        {
            var tiles = new List<GridPos>(_waitingOnTheGround.Count);
            for (int i = 0; i < _waitingOnTheGround.Count; i++)
            {
                tiles.Add(_waitingOnTheGround[i].Position.ToTile());
            }

            return tiles;
        }
    }

    /// <summary>
    /// The waiting list itself — kind, place and facing, in marking order — for the two things that need
    /// all of it: the hash, and the map that draws each one as a site in the clearing's colour (D726).
    /// </summary>
    public IReadOnlyList<PendingBuilding> BuildingsWaiting => _waitingOnTheGround;

    /// <summary>
    /// Raise any free building that was waiting for this tile to be cleared.
    /// </summary>
    /// <remarks>
    /// <b>Hung off <see cref="SetTerrain"/> — the one door terrain changes through (D85).</b>
    /// Hooking <c>Harvest</c> instead would have been the same thing today and wrong the day
    /// anything else clears ground; the rule that door exists for is that there is one place
    /// to ask. Guarded by an empty-list compare, so a village that has marked nothing free
    /// pays nothing for the check.
    /// </remarks>
    private void RaiseAnythingWaitingOn(GridPos tile)
    {
        if (_waitingOnTheGround.Count == 0
            || TerrainRules.Yields(Map.TerrainAt(tile)) is not null)
        {
            return;
        }

        for (int i = 0; i < _waitingOnTheGround.Count; i++)
        {
            // ⛔ ITS LAST TILE, NOT ITS ANCHOR (B5, D497). This asked `Position.ToTile() == tile`,
            // which raised a 2×1 hut the moment its anchor came clear with a tree still under its
            // other half — and raised nothing at all if the other half was cleared last.
            Footprint ground = FootprintOf(
                _waitingOnTheGround[i].Kind, _waitingOnTheGround[i].Position, _waitingOnTheGround[i].Facing);
            if (!ground.Covers(tile) || !AllClear(ground.CoveredTiles()))
            {
                continue;
            }

            BuildingKind kind = _waitingOnTheGround[i].Kind;
            Angle facing = _waitingOnTheGround[i].Facing;
            Point position = _waitingOnTheGround[i].Position;
            GridPos at = position.ToTile();
            _waitingOnTheGround.RemoveAt(i);
            BuildingGeneration++;
            string name = NameFor(kind);

            // Something may have gone up here while the trees were coming down. Said out
            // loud rather than silently dropped: a mark the player made and never sees the
            // result of is the untraceable outcome §1.1 forbids.
            if (SomethingOverlaps(ground))
            {
                Narrate($"The ground at {at} was cleared, but something else stands there "
                    + $"now, so {name} was never laid out. {Clock.SeasonAndYear()}.", LogCategory.Warning);
                return;
            }

            // ⚠️ At the POINT it was marked at (D382): this raised at the tile's centre, which
            // snapped a free-placed mark and would anchor an even extent on a centre — the 3×3.
            RaiseFreeBuilding(kind, position, name, facing);
            Narrate($"{Capitalised(name)} was laid out on the ground the village just "
                + $"cleared. {Clock.SeasonAndYear()}.", LogCategory.Building);
            return;
        }
    }

    /// <summary>Put up a building that costs nothing — a store, or a workplace (D108).</summary>
    /// <remarks>
    /// One place, so the two ways a free building can arrive — marked on clear ground, or
    /// raised later when its ground is cleared — cannot disagree about what it becomes. The
    /// same argument <see cref="RaiseStore"/> makes about the two ways a store arrives.
    /// </remarks>
    private void RaiseFreeBuilding(
        BuildingKind kind, Point position, string name, Angle facing = default)
    {
        // ⭐ IT IS THE SAME METHOD AS THE FINISHED PATH NOW, WHICH IS WHAT THIS METHOD'S OWN
        // REMARKS HAVE ASKED FOR SINCE D108: *"one place, so the two ways a free building can
        // arrive cannot disagree about what it becomes."* It was two hand-written arms — a
        // stockpile became a store, a builder's hut became a workplace — and the row says which
        // without either being written down twice.
        //
        // ⚠️ Free-ness itself is not a column: `Mark` asks the recipe (D108), and a row that costs
        // nothing and owes no work is the whole of it.
        RaiseFinished(kind, position, name, facing);
    }

    /// <summary>Whether anyone in the village builds — that is, whether a hut stands.</summary>
    /// <remarks>
    /// <b>Asked of the world rather than remembered</b> (D66, D71): a flag is one more thing
    /// that can be set and not cleared, and a village whose only hut was pulled down while a
    /// flag still said otherwise would wait forever for a builder who is never coming.
    /// </remarks>
    public bool HasABuildersHut()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Builder && !Workplaces[i].IsSite)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Bumped whenever any tile changes, so cached counts of terrain know they are stale.</summary>
    /// <remarks>
    /// <b>Not hashed, and it must not be.</b> It is bookkeeping about a cache, not a fact about
    /// the village — two runs of one seed that cleared the same tiles in the same order would
    /// agree on it anyway, and two that did not have already diverged somewhere that IS hashed.
    /// </remarks>
    private int _terrainGeneration;

    /// <summary>
    /// How many times the ground has changed. <b>For cache invalidation only.</b>
    /// </summary>
    /// <remarks>
    /// Exposed so the view can bake the valley into a texture once instead of redrawing
    /// nine thousand tiles a frame, and so it asks <em>the same</em> question the hut rings
    /// ask rather than inventing a second way to notice a felled tree. Never a source of
    /// truth about anything — see the field's own note for why it is not hashed.
    /// </remarks>
    public int TerrainGeneration => _terrainGeneration;

    /// <summary>
    /// ⭐ How many times a site has been marked out, raised or pulled down, or a free building
    /// has joined or left the queue waiting on its ground. <b>For cache invalidation only</b>
    /// (D350).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The <see cref="TerrainGeneration"/> shape, for the buildings: the view's zone tracer
    /// leaves a site's own clearing mark (D100) undrawn and draws the site orange instead, and a
    /// trace cached on the paint alone would not notice a site arriving on ground the player had
    /// already marked, or leaving it. <em>A monotonic counter is the cheapest honest answer to
    /// "has this changed since I last looked?"</em> (<c>CLAUDE.md</c>).
    /// </para>
    /// <para>
    /// <b>Not hashed, and it must not be</b> — bookkeeping about a cache, not a fact about the
    /// village, for exactly the reason <c>_terrainGeneration</c>'s own note gives.
    /// </para>
    /// </remarks>
    public int BuildingGeneration { get; private set; }

    /// <summary>
    /// Wooded tiles inside a workplace's ring — what its trips are worth
    /// (`specs/forests-and-gathering.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Counted once per terrain change, not once per gather.</b> A ring of radius eight is a
    /// hundred and forty-five tiles and this is asked by every gatherer on every trip; D87 is
    /// the recorded case of what that costs. The count is kept on the workplace and thrown away
    /// by <see cref="SetTerrain"/>.
    /// </para>
    /// <para>
    /// <b>Water and rock count against the hut, and that is the design.</b> The denominator is
    /// the whole ring, so a hut with the river through its ground genuinely feeds fewer people —
    /// a real, visible trade-off about where you site it, rather than a hidden exemption.
    /// </para>
    /// </remarks>
    public int WoodedTilesAround(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.GatheringRadius <= 0)
        {
            return 0;
        }

        if (workplace.CachedAtTerrainGeneration == _terrainGeneration)
        {
            return workplace.CachedWoodedTiles;
        }

        int radius = workplace.GatheringRadius;
        int wooded = 0;

        for (int dy = -radius; dy <= radius; dy++)
        {
            int span = radius - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(workplace.Tile.X + dx, workplace.Tile.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest)
                {
                    wooded++;
                }
            }
        }

        workplace.CachedWoodedTiles = wooded;
        workplace.CachedAtTerrainGeneration = _terrainGeneration;
        return wooded;
    }

    /// <summary>
    /// Ground shared by more than one hut is worth less to each — <b>rings compete</b> (D260, Joe).
    /// </summary>
    /// <returns>
    /// The ring's wooded tiles weighted by how many huts draw on each, in <see cref="ShareScale"/>ths
    /// of a tile.
    /// </returns>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS IS THE HALF THAT MAKES A SEAT CAP MEAN ANYTHING</b> (Joe, 2026-08-29): *"the
    /// player has to build more if it wants more forest — but a 2nd hut should 'compete' with the
    /// first hut for gathered food resources if they are too close."* ⛔ **Without it, capping the
    /// seats is a tax rather than a decision**: two huts on the same copse each counted every tree
    /// twice and doubled the village's food for the price of some timber. *"Build another hut" was
    /// the answer to every food problem, and where you put it did not matter at all.*
    /// </para>
    /// <para>
    /// <b>⛔ A TREE IS ONE TREE. Split evenly between the huts that reach it</b>, so two overlapping
    /// rings are worth what one was and the overlap is pure waste. **Spreading out is the whole
    /// skill the cap is meant to ask for**, and the player can see the rings, so the decision is
    /// legible before it is made rather than discovered afterwards (`DESIGN.md §1`).
    /// </para>
    /// <para>
    /// ⚠️ <b>Fixed point at 2,520 — the least common multiple of one through ten — so an even split
    /// stays EXACT for up to ten overlapping huts.</b> Integer division at a smaller scale would
    /// round a third of a tree away each time and quietly make crowding cheaper than it is.
    /// </para>
    /// <para>
    /// <b>⛔⛔ DELIBERATELY NOT CACHED, AND THE FIRST VERSION WAS.</b> <see cref="WoodedTilesAround"/>
    /// beside it caches against the terrain generation, because what it counts depends only on the
    /// ground. **This depends on WHO ELSE IS STANDING NEARBY**, so it goes stale on a second door —
    /// a hut raised, moved or pulled down — and *the cached version returned the uncontested number
    /// for ever with nothing looking wrong.* ⭐ **A guard caught it in one run**: two huts stacked on
    /// one copse reported the first still holding every tree.
    /// </para>
    /// <para>
    /// ⚠️ <b>The cost is a ring sweep times the standing huts, and it is affordable because of WHO
    /// ASKS.</b> A gather completes about every fifteen ticks per forager, and the panel asks once a
    /// frame — this is not a per-tick, per-villager question. *A cache that can be wrong is worse
    /// than a loop that is slow, when the loop is this small.*
    /// </para>
    /// <para>
    /// <b>⚠️ Asked of standing gathering workplaces, not of forager huts by name.</b> Anything with
    /// a ring competes with anything else with a ring, so a modder's building is in the rule the day
    /// it exists. **Sites do not compete** — a hut that is still a footprint has nobody working it.
    /// </para>
    /// </remarks>
    public int WoodedShareAround(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.GatheringRadius <= 0)
        {
            return 0;
        }

        int radius = workplace.GatheringRadius;
        int share = 0;

        for (int dy = -radius; dy <= radius; dy++)
        {
            int span = radius - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(workplace.Tile.X + dx, workplace.Tile.Y + dy);
                if (!Map.Contains(at) || Map.TerrainAt(at) != Terrain.Forest)
                {
                    continue;
                }

                share += ShareScale / SharersOf(at);
            }
        }

        return share;
    }

    /// <summary>
    /// How many forest tiles lie within <paramref name="reach"/> of a spot — <b>what a lodge has
    /// to hunt</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>DELIBERATELY NOT <see cref="WoodedShareAround"/>, AND THE DIFFERENCE IS THE WHOLE
    /// DESIGN.</b> That one divides each tile by <c>SharersOf</c> — D260's rule that *a tree two
    /// huts can both reach is one tree*. <b>This counts trees whole</b>, because a lodge is not
    /// competing for wood with anybody: nobody FELLS anything here, the trees are where the game
    /// lives, and a forager picking berries under them takes nothing a hunter wanted.
    /// </para>
    /// <para>
    /// ⚠️ <b>Two lodges sharing a wood is a different question, and it belongs to slice 2.</b>
    /// Game depletes and recovers (`specs/hunting.md §4`), so what two lodges share is the
    /// ABUNDANCE, not the tiles — and that number does not exist yet. Dividing by sharers here
    /// would be the right answer to the wrong question, and would silently make a second lodge
    /// worthless before there is anything for it to run out of.
    /// </para>
    /// <para>
    /// ⭐ <b>Asked of a POSITION rather than a workplace</b>, because placement asks it before any
    /// workplace exists — *"is there anything to hunt here?"* is a question about the ground.
    /// </para>
    /// </remarks>
    public int ForestTilesWithin(GridPos centre, int reach)
    {
        if (reach <= 0)
        {
            return 0;
        }

        int trees = 0;
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(centre.X + dx, centre.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest)
                {
                    trees++;
                }
            }
        }

        return trees;
    }

    /// <summary>Fixed-point denominator for a shared tile. LCM of 1..10, so ties divide exactly.</summary>
    public const int ShareScale = 2520;

    /// <summary>
    /// Put what the founders carried into the granary of a village that already has one (D262).
    /// </summary>
    /// <remarks>
    /// <b>⭐ The warm start's half of <c>RaiseTheCart</c>.</b> A cold start gets the wagon and its
    /// <c>cart_food</c>; a warm start got the buildings and, until now, <b>nothing to put in them</b>.
    /// ⚠️ <b>Food and tools only</b> — the same two things the cart carries (D64), for the same
    /// reason: *what the founders arrived with is what they could pull.* No timber, because they
    /// did not drag a woodpile across the map.
    /// </remarks>
    private void StockTheFoundingStores(SimConfig config)
    {
        bool food = false;
        bool tools = false;
        for (int i = 0; i < StoreBuildings.Count && !(food && tools); i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (!food && store.Kind == StoreKind.Granary)
            {
                store.Store.Receive(Goods.Produce, config.CartFood);
                food = true;
            }

            // ⛔ THE TOOLS WERE NEVER PUT ANYWHERE (found D391). The remark above said *food and
            // tools* and the loop stopped at the granary, which holds no tools — harmless for as
            // long as nothing spent one, and the day a tool meant something every warm village
            // would have started without the twenty the cold one gets. Into the warehouse, which
            // is where the cart's tools go once there is one.
            if (!tools && store.Kind == StoreKind.Warehouse)
            {
                store.Store.Receive(Goods.Tools, config.CartTools);
                tools = true;
            }
        }
    }

    /// <summary>How many standing gathering places reach a tile. Never below one for its own ring.</summary>
    private int SharersOf(GridPos tile)
    {
        int sharers = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace other = Workplaces[i];
            if (other.GatheringRadius <= 0 || other.IsSite)
            {
                continue;
            }

            int distance = Math.Abs(other.Tile.X - tile.X) + Math.Abs(other.Tile.Y - tile.Y);
            if (distance <= other.GatheringRadius)
            {
                sharers++;
            }
        }

        // ⚠️ A hut asking about its own ring is always at least one sharer — but the caller may be
        // a SITE, which does not count itself. Floored so a preview never divides by zero.
        return sharers < 1 ? 1 : sharers;
    }

    /// <summary>
    /// Where a forager gathers this trip: a wooded tile of the hut's ring within
    /// <see cref="SimConfig.GatherWalkTiles"/> of the hut, or the hut itself when the near ring is
    /// bald (D384, `specs/trades-visibly-work.md §3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The candidates are the forest tiles of the diamond, in row order, that nothing stands on;
    /// the one taken is picked by a hash of the villager and their trip count, so the same
    /// forager spreads over the near ring trip by trip and two foragers at one hut do not walk
    /// in step. ⛔ Never an <c>Rng</c> draw: a look must not reshuffle every seed (D355's rule
    /// for plots). A candidate nobody can walk to (a pocket, a bank) is passed over for the
    /// next in order — one cached field a candidate, and the ring's fields outlive the trip.
    /// </para>
    /// <para>
    /// The yield is still the ring's (<see cref="GatherYieldAt"/>): the tile is where the
    /// forager is seen, not a per-tile larder.
    /// </para>
    /// </remarks>
    public GridPos AGatheringTileFor(Workplace hut, Villager villager)
    {
        ArgumentNullException.ThrowIfNull(hut);
        ArgumentNullException.ThrowIfNull(villager);

        int reach = Math.Min(Config.GatherWalkTiles, hut.GatheringRadius);
        if (reach <= 0)
        {
            return hut.Tile;
        }

        var candidates = new List<GridPos>();
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest && !StandsOn(at))
                {
                    candidates.Add(at);
                }
            }
        }

        if (candidates.Count == 0)
        {
            return hut.Tile;
        }

        uint mix = unchecked(((uint)villager.Id * 2654435761u) ^ ((uint)villager.TotalGathers * 2246822519u));
        mix ^= mix >> 15;
        mix = unchecked(mix * 2654435761u);
        mix ^= mix >> 13;
        int first = (int)(mix % (uint)candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            GridPos pick = candidates[(first + i) % candidates.Count];
            if (TravelCost.CanReach(hut.Tile, pick))
            {
                return pick;
            }
        }

        return hut.Tile;
    }

    /// <summary>
    /// What one gathering trip at this place is worth, before vigour.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Linear in the wooded fraction of the ring, and with no floor</b> (Joe:
    /// *"less trees = less food available to gather"*). *"Half the trees, half the food"* is a
    /// sentence a player can hold in their head while deciding whether to fell the wood beside
    /// their hut, which is the whole point of the mechanic (§1.6). A floor would be kinder and
    /// would make **no forest, no food** untrue, which is the rule Joe asked for by name.
    /// </para>
    /// <para>
    /// <b>Zero trees yields zero food.</b> The safety is that it is <em>visible</em> — the hut's
    /// panel says what its ring holds and what that is worth — not that it is softened.
    /// </para>
    /// <para>
    /// <b>Every gathering place has a ring now</b> (slice 5). The arm for one that did not was
    /// the berry patch, which yielded a flat <c>gather_yield</c> wherever it stood; with the
    /// patches retired there is nothing left that gathers without a ring, so a radius of zero
    /// is a hut with no reach and correctly worth nothing.
    /// </para>
    /// </remarks>
    public int GatherYieldAt(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        // ⭐ THE SHARED COUNT, NOT THE RAW ONE (D260). A tree two huts can both reach is one tree,
        // and each of them gets half of it — so crowding two rings together buys nothing and the
        // player has to spread out to feed more people.
        int ring = VillageEconomy.TilesInRing(workplace.GatheringRadius);
        int perTrip = ring <= 0
            ? 0
            : Config.GatherYield * WoodedShareAround(workplace) / (ring * ShareScale);

        // Tended patches, if anybody alive knows the woods that well (Phase 4). Applied here so
        // the panel and the sim quote the same number: the hut says what a trip is worth, and a
        // village that knows the technique is told the truth about it.
        return YieldWithTechnique(JobKind.Forager, perTrip);
    }

    /// <summary>
    /// What one tile of crop is worth — <c>crop_yield_per_tile</c>, with the village's technique.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>THE SAME ON EVERY TILE OF THE VALLEY (D395, built in D470).</b> Joe: <em>"remove the
    /// 'ground' quality functionality from the game entirely — it's going to complicate things too
    /// much."</em> It was the farm's half of per-site yield (D178): a multiplier on the soil byte
    /// around a reference, so a field on rich ground reaped more. The overlay, the <c>G</c> key,
    /// the inspector's ground sentence and the soil term here went together; a farm's place still
    /// matters through the walk, which is the half of D58 that was always legible.
    /// </para>
    /// <para>
    /// <see cref="GatherYieldAt"/> keeps its per-site shape — a gatherer's hut is worth the trees
    /// in its ring, which the player can see.
    /// </para>
    /// </remarks>
    public int CropYield() =>
        // Crop rotation, if anybody alive knows to rest a field (Phase 4) — DESIGN.md §2.7's own
        // worked example.
        YieldWithTechnique(JobKind.Farmer, Config.CropYieldPerTile);

    /// <summary>
    /// A tile of this workplace's own ground for it to work next, or null if there is none.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>One question, two answers, decided by <see cref="MayFell"/></b>
    /// (`forests-and-gathering.md`): a forester that may fell wants a wooded tile of its ground
    /// while any is standing, and one that may not wants a bare one to put a tree back on.
    /// Written as one method because they are the same walk to the same ground for the same
    /// person — two methods would be two places to teach about a third mode.
    /// </para>
    /// <para>
    /// <b>Nearest by travel cost, from where the worker stands</b> — the same rule every other
    /// errand in this game uses, off the one shared cost field (§2.6), so a forester works
    /// outward from where they are rather than criss-crossing their own wood.
    /// </para>
    /// <para>
    /// <b>Walks the owned tiles, never the valley.</b> `ZoneMap` keeps a per-owner list, so a
    /// hut with forty tiles looks at forty — not at 9,600, which is the mistake
    /// <see cref="NearestHarvest(GridPos)"/> had to be rescued from when the valley became wooded.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether this workplace is allowed to take a tree down at this moment.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE ONE DOOR (D146), and it exists because D145 had just finished writing down why
    /// controls need one.</b> Two separate things can stop a forester felling — the player's
    /// per-hut toggle, and a met Logs limit — and they are the same instruction seen from two
    /// distances: <em>stop taking timber out</em>. Answering them in one place is what stops the
    /// tile-picker, the action's duration and its outcome from ever disagreeing about which job
    /// is being done, which is the exact bug D142 spent a session on.
    /// </para>
    /// <para>
    /// <b>Planting is not gated by either of them</b> (Joe): <i>"a capped hut can replant.
    /// Priority should be replant → extra-hands labour. It just shouldn't fell if it has met its
    /// cap."</i> So a hut that may not fell is not idle — it puts its ground back, and only
    /// falls through to spare work once there is nothing bare left to plant.
    /// </para>
    /// </remarks>
    public bool MayFell(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        return workplace.Mode == WorkMode.FellAndPlant && MayTake(Goods.Logs);
    }

    /// <summary>
    /// Whether the village still wants more of a good — <b>the limit's one door</b> (D212).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ D146 cut this door for the forester and for nobody else.</b> <see cref="MayFell"/>
    /// asked the Logs limit by name, so the <em>hut</em> obeyed the player and the
    /// <em>harvest brush</em> did not — and the brush is the only source of stone and iron the
    /// game has. A player could type <em>"keep 100 stone"</em>, watch every seam in the valley
    /// come out of the ground, and get no sentence explaining it.
    /// </para>
    /// <para>
    /// <b>⚠️ It reads <see cref="InStores"/> for every good, and that is not a widening of what
    /// <see cref="MayFell"/> counted.</b> `stock-limits-and-laborers.md §4.1` is emphatic that a
    /// limit must read the same supply the good's demand function reads — D29 froze a village to
    /// extinction on the other reading. <c>InStores(Goods.Logs)</c> and <see cref="LogsInWarehouses"/>
    /// are the same sum over the same stores (<c>store.Logs</c> <em>is</em>
    /// <c>store[Goods.Logs]</c>), so the forester's question is unchanged to the byte. The spec's
    /// own answer for a good with no demand function yet — stone, iron, tools — is <em>"the limit
    /// reads village stores"</em>, which is this.
    /// </para>
    /// <para>
    /// <b>⛔ Nothing switches on a good by name here</b>, which is `goods-catalog.md §2.1`'s rule
    /// and the reason a mod-added good is limited the day it is added.
    /// </para>
    /// </remarks>
    public bool MayTake(Goods goods) => !StockLimits.IsMet(goods, HeldAgainstItsLimit(goods));

    /// <summary>
    /// ⭐⭐ What a good's stock limit is met against — <b>one number per good, read by the rule, the
    /// panel and the ⚠️ on the bar alike</b> (D409).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The stores, the heaps, and — for anything edible — the huts' buffers.</b> Each half is a
    /// ruling this game already paid for, now read the same way for every good instead of by name:
    /// the heaps are D407's (a split with the stores full went down on the ground and every count
    /// read the stores alone, so a woodcutter split into a heap of 718); the buffers are D161's (a
    /// farm's buffer is food the village has — Joe's lodge held 2,103 meat behind a bar that read
    /// 245).
    /// </para>
    /// <para>
    /// ⭐ <b>The heaps are what make Joe's rule on logs hold</b> (D408): *"if the user paints an area
    /// for tree harvest and the village limit for logs is reached, the laborers should not harvest
    /// the trees."* A cold start's cart takes no logs and its pile is small, so a limit met against
    /// the stores alone was never met — the laborers cleared into heaps, 19,818 on shipped seed 1.
    /// </para>
    /// <para>
    /// ⛔ <b>No food total any more</b> (Joe, 2026-09-26: *"i dont think it makes sense to have a
    /// 'food' overall limit + individual limits for each sub category"*). Forage, wheat, fish and
    /// meat each have their own row and each stops its own trade.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>AND A LOAD ON ITS WAY TO STORAGE, AND EVERY GOOD'S BUFFER</b> (D420, Joe: *"loads in
    /// transit should count and the market's shelf should count toward the limit too"* — the market
    /// already did, through <see cref="InStores"/>). A villager carries no flag saying what a load
    /// is for, so the state is the signal and the rule is an inclusion list:
    /// <c>HaulingToStore</c> ends in storage, <c>HaulingToFarm</c> in the hut's buffer, which counts.
    /// A household's fetch rides home as <c>TravelingHome</c> — the state an interrupted producer
    /// walks home in too — which is why this is not "everything in anyone's arms". The dead keep
    /// their arms and are nobody's haul. The buffers count for every good now because the hide goes
    /// into the lodge (`stock-limits-and-laborers.md §4.5`).
    /// </para>
    /// </remarks>
    public int HeldAgainstItsLimit(Goods goods)
    {
        int held = InStores(goods) + OnTheGround(goods);
        for (int i = 0; i < Workplaces.Count; i++)
        {
            held += Workplaces[i].Store[goods];
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive && villager.State is VillagerState.HaulingToStore or VillagerState.HaulingToFarm
                or VillagerState.CarryingAle or VillagerState.CarryingHerbs or VillagerState.WalkingToTheSick
                or VillagerState.FetchingARemedyForHome or VillagerState.BringingARemedyHome)
            {
                held += villager.Carried[goods];
            }
        }

        return held;
    }

    /// <summary>Whether the player's limit on this good is set and met — the ⚠️ on the bar (D409).</summary>
    public bool LimitIsMet(Goods goods) => !MayTake(goods);

    /// <summary>
    /// ⭐ The ⚠️'s sentence: who a met limit has stopped, and how to undo it — or null while the
    /// limit is not met (D408, D409).
    /// </summary>
    /// <remarks>
    /// Joe: *"there should be a message or signal somewhere visible for the user in the UI to
    /// indicate that the limit for logs is reached and that is why more aren't being generated."*
    /// The trades are the ones whose job names this good (<c>limited_by</c>) and the harvest paint is
    /// named when the good is taken from painted ground — both read from the rows, never by name.
    /// </remarks>
    public string? WhyTheLimitIsMet(Goods goods)
    {
        if (!LimitIsMet(goods) || StockLimits.For(goods) is not int limit)
        {
            return null;
        }

        var stopped = new List<string>();
        for (int id = 0; id < JobsCatalog.Count; id++)
        {
            // The smith's good is what the smithies are set to forge (§9.3), not the row's alone.
            if (LabourQuota.GoodTheTradeMakes(this, (JobKind)id) == goods)
            {
                stopped.Add(JobsCatalog.PluralOf((JobKind)id));
            }
        }

        string who = stopped.Count > 0
            ? $"the {string.Join(" and the ", stopped)} have stopped"
            : "nothing more is made";
        string paint = GoodsCatalog.YieldPerTileOf(goods) > 0
            ? $", and ground painted for harvest in {GoodsCatalog.SourceNameOf(goods)} is left standing"
            : string.Empty;
        return $"At your limit of {limit.Grouped()} {GoodsCatalog.NameOf(goods)} ({HeldAgainstItsLimit(goods).Grouped()} stored, not counting home larders) — "
            + $"{who}{paint}. Raise it under Stock limits." + (goods == Goods.Firewood ? TheWinterOutgrewTheLimit() is string winter ? " " + winter : string.Empty : string.Empty);
    }

    /// <summary>
    /// ⭐ When the player's firewood limit is what keeps the village short of its winter (D600) — said in those words, or
    /// null. The limit is met, so the woodcutters have stopped; and the winter the homes are about to burn, with their
    /// larders topped up, is more than the stores hold (<c>LabourQuota.FirewoodShortfall</c>, the one copy of that sum).
    /// </summary>
    /// <remarks>
    /// Joe's village (D600, willowdale-dove-flint-67, Year 70): a limit of 600 set when it was small, 37 households
    /// needing 1,631 — short by 1,011 for ever, its smithy cold (iron tools burn firewood and wait on that shortfall) and its
    /// people "dangerously cold" each winter, while the limit's own sentence said only that the woodcutters had stopped.
    /// </remarks>
    public string? TheWinterOutgrewTheLimit()
    {
        int short_ = LabourQuota.FirewoodShortfall(this);
        if (short_ <= 0 || !LimitIsMet(Goods.Firewood) || StockLimits.For(Goods.Firewood) is not int limit)
        {
            return null;
        }

        int homes = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            homes += LivingMembersOf(Households[i]) > 0 ? 1 : 0;
        }

        return $"The village has outgrown it: {homes} households need {(HeldAgainstItsLimit(Goods.Firewood) + short_).Grouped()} "
            + $"firewood for the winter and the limit of {limit.Grouped()} stops the woodcutters {short_.Grouped()} short.";
    }

    /// <summary>
    /// The food limits added up — <b>the most food the village will ever keep</b> — or null while
    /// any food has no limit, which is no ceiling at all (D409).
    /// </summary>
    public int? FoodLimitsCeiling()
    {
        int sum = 0;
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog.CategoryOf((Goods)id) != GoodCategory.Food)
            {
                continue;
            }

            if (StockLimits.For((Goods)id) is not int limit)
            {
                return null;
            }

            sum += limit;
        }

        return sum;
    }

    /// <summary>
    /// ⭐ What the birth gate asks the village to hold for a village of this size — <b>one door</b>,
    /// read by <see cref="Systems.HouseholdSystem"/> and by the Food heading's ⚠️ (D409).
    /// </summary>
    /// <remarks>
    /// The tension D409 opened: with no food total, the food rows can add up to less than the next
    /// child needs, and births stop there however hard anybody works. Measured: forage at 1,000
    /// held every cold start at about ten people. The heading says so when it happens.
    /// </remarks>
    public int FoodABirthNeeds(int population) =>
        Config.StockpileTarget * population * Config.BirthFoodPercent / 100;


    /// <summary>Whether any of the four tiles around this one is the ground named.</summary>
    /// <remarks>
    /// <b>Orthogonal, not diagonal</b>, and the same shape as <c>RegrowthSystem.TouchesWood</c> —
    /// which is the only other adjacency question in the sim, so the two agree about what
    /// "touching" means rather than each deciding for itself.
    /// </remarks>
    private bool Touches(GridPos position, Terrain terrain)
    {
        return Is(position.X + 1, position.Y) || Is(position.X - 1, position.Y)
            || Is(position.X, position.Y + 1) || Is(position.X, position.Y - 1);

        bool Is(int x, int y)
        {
            var at = new GridPos(x, y);
            return Map.Contains(at) && Map.TerrainAt(at) == terrain;
        }
    }

    /// <summary>What the village calls a kind of ground, for a refusal a person can act on.</summary>
    private static string NameOfTerrain(Terrain terrain) => terrain switch
    {
        Terrain.Water => "water",
        Terrain.Forest => "woodland",
        Terrain.Rock => "stone",
        Terrain.IronDeposit => "an iron seam",
        _ => terrain.ToString().ToLowerInvariant(),
    };

    /// <summary>How much edible food a pile holds — <b>a larder, a pair of arms, a buffer</b>.</summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>D277 CONVERTED THE VILLAGE TOTALS AND LEFT THE LARDER NAMING `Goods.Produce`, AND
    /// THAT MADE FISH DECORATIVE.</b> `FoodTheVillageHolds` counted fish from the day it shipped,
    /// so the birth gate and the food limit believed the village fed — while `TryEat` could only
    /// take `Goods.Produce` and a household holding nothing but fish **starved beside it**. Measured
    /// on the fishery guard: *population 3 → 0, five starved.*
    /// </para>
    /// <para>
    /// ⭐ That is D79's recorded failure exactly — *"a village must never starve with a full
    /// granary and an empty larder"* — reached by a new road: **the granary was full of something
    /// the eating code could not see.**
    /// </para>
    /// </remarks>
    public int FoodIn(Stockpile store)
    {
        ArgumentNullException.ThrowIfNull(store);

        int total = 0;
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            total += store[edible[i]];
        }

        return total;
    }

    /// <summary>
    /// Take a meal's worth out of a pile, from whatever is edible — <b>a varied diet</b>
    /// (<see cref="FoodToTake"/>): the best food first, and among foods worth the same, a share of each.
    /// </summary>
    public bool TakeAMealFrom(Stockpile store, int cost) => TakeAMealFrom(store, cost, out _, out _);

    /// <summary>
    /// Take a meal, and say what it was worth (<paramref name="worth"/>: units × nutrition) and the best
    /// food in it — `food-chain.md §3.2`. Worth equals <paramref name="cost"/> for any meal of foods
    /// worth one.
    /// </summary>
    public bool TakeAMealFrom(Stockpile store, int cost, out int worth, out Goods best) =>
        TakeAMealFrom(store, cost, null, out worth, out best);

    /// <summary>
    /// The same meal, eaten by <paramref name="eater"/> — <b>what they ate goes on their season's plate by food group</b> (W6,
    /// `health.md §5.2`), with one meal counted. Null for a meal nobody is keeping count of.
    /// </summary>
    public bool TakeAMealFrom(Stockpile store, int cost, Villager? eater, out int worth, out Goods best)
    {
        ArgumentNullException.ThrowIfNull(store);

        worth = 0;
        best = Goods.Produce;
        if (cost <= 0 || FoodIn(store) < cost)
        {
            return false;
        }

        int owed = cost;
        List<(Goods Good, int Amount)> plate = FoodToTake(store, cost);
        for (int k = 0; k < plate.Count; k++)
        {
            (Goods good, int take) = plate[k];
            if (store.TryTake(good, take))
            {
                if (owed == cost)
                {
                    best = good;
                }

                owed -= take;
                worth += take * GoodsCatalog.NutritionOf(good);
                if (eater is not null && Config.HealthOn)
                {
                    eater.AteThisSeason[FoodGroups.Slot(GoodsCatalog.FoodGroupOf(good))] += take;
                }
            }
        }

        // ⭐ Counted only while health is read: with it off nothing of W6 is kept, so a village plays and hashes as before it.
        if (eater is not null && Config.HealthOn)
        {
            eater.MealsThisSeason++;
        }

        RecordFoodEaten(cost - owed);
        return owed == 0;
    }

    /// <summary>
    /// ⭐ What a meal or a fetch takes out of a pile — <b>a varied diet</b> (Joe, D523; `food-chain.md §3.3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The best food first</b>, all of it that is needed (bread before grain, Joe's §9 call 4). <b>Among
    /// foods worth the same, a share of each in proportion to what the pile holds</b> — a plate is a mix of
    /// what the larder has, and a fetch brings home a mix of what the store has. Rounded by largest
    /// remainder (ties to the bigger pile, then the lower id), so it is exact, integer and deterministic.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>Why not id order, which this was:</b> forage is good 0 and wheat good 9, so a village with forage
    /// never ate a grain of its wheat — the larders held nothing else, the granary's wheat met its limit after
    /// one harvest and the farm stood idle for fifty years (D521 §8.1, 13 of 13 valleys).
    /// </para>
    /// <para>
    /// ⛔ <b>And not "the biggest pile first"</b>, which was built first and measured: forage's limit (2,000)
    /// sits above wheat's (1,000), so the foragers kept forage the bigger pile for ever and the farm still
    /// stalled (1,494 reaped by Year 3 and by Year 6). In proportion, wheat is always eaten at its share, so
    /// a farm is never stood down by wheat nobody eats — which is what keeps a 5,000–10,000 mill unlock
    /// reachable (Joe: <i>"1000 wheat should be reapable within one season. that is much too fast"</i>).
    /// </para>
    /// <para>
    /// Built per call over the edible goods — it reads the pile as it is now, so there is no index to keep
    /// (CLAUDE.md's rule is about derivable state, and it is not a zero-allocation rule).
    /// </para>
    /// </remarks>
    public List<(Goods Good, int Amount)> FoodToTake(Stockpile from, int upTo)
    {
        ArgumentNullException.ThrowIfNull(from);

        var taken = new List<(Goods Good, int Amount)>();
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        int owed = upTo;
        int i = 0;
        while (i < edible.Count && owed > 0)
        {
            // One worth at a time, best first — `EdibleGoods` is ordered that way.
            int worth = GoodsCatalog.NutritionOf(edible[i]);
            int end = i;
            long held = 0;
            while (end < edible.Count && GoodsCatalog.NutritionOf(edible[end]) == worth)
            {
                held += from[edible[end]];
                end++;
            }

            if (held > 0)
            {
                int take = held < owed ? (int)held : owed;
                int count = end - i;
                var shares = new int[count];
                var remainders = new long[count];
                int given = 0;
                for (int k = 0; k < count; k++)
                {
                    long exact = (long)take * from[edible[i + k]];
                    shares[k] = (int)(exact / held);
                    remainders[k] = exact % held;
                    given += shares[k];
                }

                // The units the floors left over go to the largest remainders — each at most one more, which
                // never takes a pile past what it holds.
                while (given < take)
                {
                    int best = -1;
                    for (int k = 0; k < count; k++)
                    {
                        if (remainders[k] > 0 && (best < 0
                            || remainders[k] > remainders[best]
                            || (remainders[k] == remainders[best] && from[edible[i + k]] > from[edible[i + best]])))
                        {
                            best = k;
                        }
                    }

                    shares[best]++;
                    remainders[best] = 0;
                    given++;
                }

                for (int k = 0; k < count; k++)
                {
                    if (shares[k] > 0)
                    {
                        taken.Add((edible[i + k], shares[k]));
                    }
                }

                owed -= take;
            }

            i = end;
        }

        return taken;
    }

    /// <summary>
    /// What the card says about a full belly (Joe, `food-chain.md §9` call 5) — or null when this
    /// villager's last meal holds nothing off.
    /// </summary>
    public string? FullNote(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (villager.FullFor <= 0)
        {
            return null;
        }

        int perDay = Config.TicksPerDay < 1 ? 1 : Config.TicksPerDay;
        int days = (villager.FullFor + (perDay / 2)) / perDay;
        days = days < 1 ? 1 : days;
        return $"Full from a meal of {GoodsCatalog.NameOf(villager.FullFrom)} — not hungry for another "
            + $"{days} {(days == 1 ? "day" : "days")}.";
    }

    /// <summary>Whether a store would ever take anything anybody can eat.</summary>
    /// <remarks>
    /// <b>⭐ THE "IS THIS A FOOD STORE?" QUESTION, ASKED OF THE CATALOGUE.</b> It used to be
    /// `CanEverHold(Goods.Produce)` in three places — correct while food was one good, and wrong the
    /// moment a fishery fills a granary with fish. `goods-catalog.md §2.2` named this exact seam:
    /// *"every reader of 'how much food has the village got' has to ask a capability question
    /// instead of naming a good."*
    /// </remarks>
    public bool CanEverHoldFood(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);

        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (store.CanEverHold(edible[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a store would take anything edible <em>right now</em>.</summary>
    /// <remarks>
    /// The narrower sibling of <see cref="CanEverHoldFood"/>: this one respects the player's
    /// filter and whether the store is being emptied, so it answers *"is there anywhere to put
    /// this catch?"* rather than *"is this the kind of building food lives in?"*.
    /// </remarks>
    public bool AcceptsFood(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);

        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (store.Accepts(edible[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Why this workplace cannot do its job right now, or <c>null</c> if it can.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE MAP MARKER'S RULE, IN ONE PLACE (Joe, D147).</b> <i>"Idle huts should get an
    /// indicator like full storage buildings."</i> D140 put an amber ring on a store with no
    /// room; this is the same idea for a building that is not working — and it earns its place
    /// because <b>three separate times this session a building looked idle for a reason set on
    /// a different panel</b> (a log limit, a firewood limit, ground nobody ever painted). §1.1
    /// is the whole argument: the player cannot answer a problem they cannot see.
    /// </para>
    /// <para>
    /// <b>⚠️ "IDLE" IS NOT ONE FACT THE WAY "FULL" IS, AND THAT IS WHAT THIS METHOD IS FOR.</b>
    /// A store is full or it is not. A workplace has half a dozen reasons for having nothing to
    /// do and most of them are fine — so a marker that lit up for all of them would be
    /// wallpaper, which is exactly what D42 and D123 moved <em>out</em> of the Overview. The
    /// rule is therefore narrow: <b>this building cannot do its job, and the fix is the
    /// player's.</b>
    /// </para>
    /// <list type="bullet">
    /// <item><b>Not flagged: a hut the player emptied on purpose.</b> <c>StaffingOverride == 0</c>
    /// is an instruction, not a fault, and D42's rule is that an instruction is obeyed rather
    /// than argued with. This is why the null-versus-zero distinction D136 fought for matters
    /// here as well.</item>
    /// <item><b>Not flagged: a gatherer in winter.</b> Seasonal, expected, and nothing the
    /// player can do about it — the definition of a marker that teaches people to ignore
    /// markers.</item>
    /// <item><b>Not flagged: a forester that is replanting.</b> It is working (D146).</item>
    /// <item><b>Flagged: a met stock limit.</b> The one case where "the player already knows"
    /// is <em>not</em> a good enough answer, because the number lives on another panel
    /// entirely — which is the finding that made this feature worth building.</item>
    /// </list>
    /// <para>
    /// A sentence rather than a flag, so the panel and the marker cannot drift apart, and so
    /// every reason has to be sayable before it is allowed to light anything up.
    /// </para>
    /// </remarks>
    public string? IdleNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        // A site is not a workplace yet; the build queue is where it explains itself.
        if (workplace.IsSite)
        {
            return null;
        }

        // It has fallen in: nobody works a ruin until the builders mend it (`building-condition.md §4.5`, D555).
        if (workplace.Closed)
        {
            return $"{Capitalised(workplace.Name)} has fallen in — it waits on the builders.";
        }

        // "Nobody here" is an instruction when the player typed it (D136's null-versus-zero).
        if (workplace.StaffingOverride == 0)
        {
            return null;
        }

        if (workplace.WorkerIds.Count == 0)
        {
            // ⛔⛔ AN EMPTY BUILDING THE VILLAGE HAS NO USE FOR IS NOT A FAULT (Joe, 2026-08-30).
            // This fired for every unstaffed workplace, so a forester's hut standing quiet
            // because the player's own log limit was met got the same marker as one the village
            // was crying out for. **That is D147's own rule broken by D147's own method**: *"a
            // marker that fired for all of them would be the always-on alert D42 and D123
            // deleted."*
            //
            // ⭐ The sentence has not been lost, it has moved to where it can be complete: the
            // inspector says *"nobody works here — the village needs no foresters at the moment,
            // because the logs limit of 200 is met"*, which is the thing Joe actually wanted and
            // which a one-line marker could never carry.
            //
            // ⚠️ Still flagged when the village DOES want hands here, because that is a real
            // shortage with a real remedy — and `LabourSystem` narrates the same state on its edge.
            return LabourQuota.For(this).For(workplace.Kind) > 0
                ? $"Nobody is working {workplace.Name}."
                : null;
        }

        // ⭐ An infirmary makes nothing (W6 piece 3, Joe's call 11, D987): the batch's reasons are not its, and it is never idle
        // for want of herbs — found by the art lane mocking it (every infirmary wore the idle ring all the time).
        if (IsAnInfirmary(workplace))
        {
            return null;
        }

        // Every batch trade by its row (W1): the one copy of its reasons.
        if (Batches.For(workplace.Kind) is not null)
        {
            return WhyTheBatchWaits(workplace) is string waits ? $"{workplace.Name}: {waits}" : null;
        }

        return workplace.Kind switch
        {
            JobKind.Forester => ForesterIdleNote(workplace),
            JobKind.Woodcutter => WoodcutterIdleNote(workplace),
            JobKind.Smith => SmithyIdleNote(workplace),
            JobKind.Quarrier or JobKind.Miner =>
                WhyTheFaceIsIdle(workplace) is string idle ? $"{workplace.Name}: {idle}" : null,
            JobKind.Forager => ForagerIdleNote(workplace),
            JobKind.Farmer => FarmIdleNote(workplace),

            // Builders and marketers are idle whenever the village has nothing to build or
            // move, which is the ordinary state of a settled village rather than a fault.
            _ => null,
        };
    }

    /// <summary>Why a farm has nothing to do, when that is something the player can fix.</summary>
    /// <remarks>
    /// <para>
    /// <b>D147's rule, and the design work is all in what does NOT light up.</b> A workplace
    /// has half a dozen reasons for having nothing to do and most of them are fine; a marker
    /// that fired for all of them would be the always-on alert D42 and D123 deleted. So:
    /// </para>
    /// <list type="bullet">
    /// <item><b>Not flagged: summer and winter.</b> Seasonal, expected and unfixable — the
    /// definition of a marker that teaches people to ignore markers, exactly as a gatherer in
    /// winter is not flagged.</item>
    /// <item><b>Flagged: no ground.</b> A farmhouse with nothing painted for it is a building
    /// that cannot do its job, and the fix is one brush stroke away.</item>
    /// <item><b>⭐ Flagged: a standing harvest nobody is reaping.</b>
    /// `crops-and-orchards.md §5.1` makes this the load-bearing half of use-it-or-lose-it —
    /// the loss is only fair if it could be seen coming, and it has to be sayable
    /// <em>while it can still be acted on</em>.</item>
    /// <item><b>⭐ Flagged: a met food limit.</b> D147's own finding — the one case where
    /// *"the player already knows"* is not good enough, because the number lives two windows
    /// away from the building that stopped.</item>
    /// </list>
    /// </remarks>
    private string? FarmIdleNote(Workplace farm)
    {
        if (Zones.WorkGroundTiles(farm.Id) == 0)
        {
            return $"{farm.Name} has no ground to work — paint some for it.";
        }

        // Still a tile to sow or a tile to reap: it is working.
        if (NextFieldToWork(farm, farm.Tile) is not null)
        {
            return null;
        }

        // ⭐ THE MET LIMIT, AND IT IS D147'S OWN FINDING: the one case where "the player
        // already knows" is not good enough, because the number lives two windows away from
        // the building that stopped. Said only in the season it actually stops anything —
        // and since 2026-09-05 that season is AUTUMN, not spring: the limit gates the
        // harvest now, and sowing goes ahead regardless so the year is not thrown away in
        // April on the strength of a number that may be false by August.
        if (MayReapToday() && GrainHeldBackAt(farm) is Goods grown)
        {
            return $"{farm.Name} has stopped reaping — you asked the village to keep "
                + $"{StockLimits.For(grown)} {GoodsCatalog.NameOf(grown)} and it has {HeldAgainstItsLimit(grown)} stored. "
                + "The crop stands until the village eats into it, and winter takes the rest.";
        }

        // ⚠️ A HARVEST STANDING IN AUTUMN WITH NOBODY TAKING IT. The one sentence in this
        // method that is about a loss rather than about idleness, and it is the reason the
        // method is worth having: winter takes what is left, and this is the last window in
        // which the player can do anything about it.
        if (MayReapToday() && StandingCropSixteenths(farm) > 0)
        {
            return $"{farm.Name} has a crop standing and nobody reaping it — winter will "
                + "take what is left.";
        }

        // Summer and winter are not faults, and neither is a farm that has finished.
        return null;
    }

    /// <summary>
    /// Tiles of crop this farm can actually reap in one autumn — <b>what it may commit in
    /// spring</b>.
    /// </summary>
    /// <remarks>
    /// <b>The hands that are there, not the seats that exist</b>, exactly as
    /// <see cref="WorkGroundAllowanceFor"/> does it: a farm that loses somebody in summer
    /// should commit less ground the following spring, and a farm nobody works should commit
    /// none. <b>Floored at one where anybody is standing in it</b>, so a single farmer is never
    /// told their field is too big to start.
    /// <para>
    /// <b>⭐⭐ AND IT ASKS *THIS* FARM'S WALK, NOT THE AVERAGE FARM'S</b> (D178,
    /// `per-site-yield.md §4.2`). <see cref="VillageEconomy.FieldTilesOneFarmerKeeps"/> charges
    /// *"a round trip to the steading"* in its own words and is **one number for every farm in
    /// the valley** — so a farm ten ticks from the store it actually hauls to was committing
    /// ground a farm next door could reap, and rotting the difference. Measured over ten years
    /// (D171): **93–96% brought in next door, 46% at ten ticks, 25% at twenty-two.**
    /// </para>
    /// <para>
    /// <b>The derivation keeps its meaning — <em>what a well-sited farm manages</em> — and a
    /// badly-sited one now commits less</b> rather than committing the same and losing it to
    /// winter. ⭐ **That is what makes the rot line honest**, which is the whole of D167's
    /// argument: rot meant *you over-painted* or *you lost a farmer*, and **distance was a third
    /// cause the game could not say.** A rot line the player cannot act on is weather.
    /// </para>
    /// <para>
    /// ⛔ <b><c>farm_store_cap</c> is not the lever and is untouched</b> — measured at nought to
    /// seven points across one armful against thirteen (D171).
    /// </para>
    /// </remarks>
    public int HarvestOneFarmCanBringIn(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        int hands = farm.WorkerIds.Count;
        int tiles = hands * FieldTilesThisFarmCommitsPerHand(farm);

        return hands > 0 && tiles < 1 ? 1 : tiles;
    }

    /// <summary>
    /// Tiles <b>one pair of hands</b> at this farm commits next spring — <b>what it has learned,
    /// not what anybody predicted</b> (`per-site-yield.md §4.2a`, D194).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ A farm tries one more tile every year until it cannot bring the crop in, then
    /// settles one back and stays there.</b> That sentence is the whole mechanism, and it is
    /// deliberately something a player could be told.
    /// </para>
    /// <para>
    /// <b>⛔ WHAT IT REPLACED WAS SELF-FULFILLING.</b> <see cref="ReapableShareAt"/> cut a
    /// distant farm's field, the farmer then had nothing left to do, and the idleness read back
    /// as proof the field had been too big — <b>27% of the autumn resting at ten ticks out, 45%
    /// at sixteen, 55% at twenty-two</b>, while the farm could in fact bring in one to two more
    /// tiles at every distance. See <see cref="Workplace.FieldTilesLearned"/> for why no formula
    /// replaces it.
    /// </para>
    /// <para>
    /// <b>⛔ NEVER PAST <see cref="VillageEconomy.FieldTilesOneFarmerKeeps"/>.</b> That is the
    /// survival floor the whole economy is solved against (D16, D189), and a well-sited farm's
    /// measured physical ceiling is <b>21</b> tiles against the derivation's <b>13</b>. Thirteen
    /// wins: a memory allowed to climb past it would inflate a derived, locked number from the
    /// far end, which is exactly the move D189 refused for <c>crop_yield_per_tile</c>.
    /// </para>
    /// <para>
    /// <b>The opening guess is the old prediction</b>, so a brand-new farm commits exactly what
    /// it commits today and then learns. <i>Nobody is ever worse than today.</i>
    /// </para>
    /// </remarks>
    public int FieldTilesThisFarmCommitsPerHand(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        int derived = VillageEconomy.FieldTilesOneFarmerKeeps(Config);

        // ⭐ THE WALK CHANGED, SO THE ANSWER DID. A farm that learned its limit at ten ticks
        // out was answering a question about a walk; a granary built beside the fields makes
        // that answer stale, and the farm re-reckons from a fresh guess rather than insisting
        // on a number the valley no longer supports. Checked here rather than on a store being
        // built, because there are four ways the walk can move — a store raised, demolished,
        // filled, or told to stop taking food — and one door beats four notifications (D142).
        int walk = HaulWalkFor(farm);
        if (farm.FieldTilesLearned > 0 && farm.FieldWalkWhenLearned != walk)
        {
            // Take the better of what it knows and what the fresh walk suggests, and let it
            // climb again. A shorter walk raises the guess and the farm jumps to it rather
            // than crawling up a tile a year; a longer one keeps the record and lets the next
            // autumn settle it down honestly.
            farm.FieldTilesLearned =
                Math.Max(farm.FieldTilesLearned, OpeningGuessFor(farm, derived));
            farm.FieldWalkWhenLearned = walk;

            // A new walk is a new question; a probe that failed at the old one may succeed here.
            farm.FieldProbeFailed = false;
        }

        if (farm.FieldTilesLearned <= 0)
        {
            return OpeningGuessFor(farm, derived);
        }

        return farm.FieldTilesLearned > derived ? derived : farm.FieldTilesLearned;
    }

    /// <summary>What a farm with no history commits — <b>the old prediction, demoted</b>.</summary>
    private int OpeningGuessFor(Workplace farm, int derived)
    {
        int guess = derived * ReapableShareAt(farm) / 100;
        return guess < 1 ? 1 : guess > derived ? derived : guess;
    }

    /// <summary>
    /// The walk this farm's harvest actually makes — <b>to the nearest store that takes
    /// food</b>, or -1 where there is none.
    /// </summary>
    /// <remarks>
    /// <b>One place asks it, and three read the answer</b> — the memory's staleness check, the
    /// opening guess, and the placement warning (§4.3). Two copies of one walk is how they come
    /// to disagree (D142's three call sites, D148's two meanings).
    /// </remarks>
    public int HaulWalkFor(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        return HaulWalkFrom(farm.Tile);
    }

    /// <summary>
    /// ⭐⭐ How many homes a market on this tile would be <b>the nearest food store for</b> — its
    /// service area, stated truthfully (D201, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe asked to see the market's service radius before placing it.</b> ⛔ <b>There is no
    /// radius, and drawing one would be drawing a lie</b> — a marketer picks the cheapest errand
    /// from wherever they are standing (§14.2) and households fetch from whatever store is
    /// nearest (§3), so nothing in the model refuses a distance. <b>Inventing a ring would also
    /// rebuild the catchment fence D120 deleted</b>, which is the one thing this project has
    /// already paid to take out.
    /// </para>
    /// <para>
    /// <b>⭐ So the honest answer is a count rather than a circle</b>, and it is exactly what
    /// makes a market worth having: *the homes for which this would be the closest place to get
    /// food.* Those are the households whose walk it shortens. **It is not circular** — it
    /// depends on where the granary and every other store already are, which is the point Joe
    /// made about positioning: a market beside the granary serves nobody, because the granary was
    /// already nearer.
    /// </para>
    /// <para>
    /// <b>Strictly nearer</b>, so a tie goes to the store that already exists — a market that
    /// merely matches the granary's walk has not shortened anybody's errand.
    /// </para>
    /// <para>
    /// <b>Occupied homes only</b>, since a market's job is feeding families rather than
    /// buildings — the same live-count rule <c>VillageEconomy.MarketStockWanted</c>'s caller uses.
    /// </para>
    /// </remarks>
    public int HomesAMarketHereWouldBeNearestFor(GridPos position)
    {
        int served = 0;

        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (household.HomeTile is not GridPos home || LivingMembersOf(household) == 0)
            {
                continue;
            }

            int here = TravelCost.Cost(home, position);
            if (here == TravelCostField.Unreachable)
            {
                continue;
            }

            bool nearest = true;
            for (int s = 0; s < StoreBuildings.Count && nearest; s++)
            {
                StoreBuilding store = StoreBuildings[s];
                if (!CanEverHoldFood(store))
                {
                    continue;
                }

                int theirs = TravelCost.Cost(home, store.Tile);
                nearest = theirs == TravelCostField.Unreachable || here < theirs;
            }

            if (nearest)
            {
                served++;
            }
        }

        return served;
    }

    /// <summary>The walk from a tile to the nearest store that takes food, or -1.</summary>
    public int HaulWalkFrom(GridPos position)
    {
        StoreBuilding? store = NearestStoreAccepting(
            position, Goods.Produce, CanEverHoldFood);

        return store is null ? -1 : TravelCost.TicksBetween(position, store.Tile);
    }

    /// <summary>
    /// Take this autumn's lesson — <b>run once, on the turn of winter, before the rot sweep</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Before the rot, and that ordering is the whole reading.</b> What is still standing at
    /// the turn of winter <em>is</em> the answer to *did this farm bring in what it sowed?*, and
    /// <see cref="Systems.CropSystem"/> is about to clear it.
    /// </para>
    /// <para>
    /// <b>±1 with a latch, and the simplicity is deliberate.</b> The richer rule — *settle on
    /// exactly what you brought in* — has to divide a tile count by the hands that worked the
    /// autumn, and <b>the hand count at the turn of winter is not that number</b>: D44 stands
    /// seasonal trades down, so a farm can be empty on the very tick the lesson is taken. ±1
    /// needs no hand count at all and converges in three years.
    /// </para>
    /// </remarks>
    public void LearnFromTheAutumn(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        if (farm.Kind != JobKind.Farmer || farm.IsSite)
        {
            return;
        }

        int sown = farm.FieldSixteenthsSown;
        int hands = farm.FieldHandsAtAutumn;
        farm.FieldSixteenthsSown = 0;
        farm.FieldHandsAtAutumn = 0;

        // ⭐ A CROP THE PLAYER'S ROW HELD ON THE STALK TEACHES NOTHING (D1004, Joe's call (a): *"Both as recommended"*). It
        // stood because the village had enough, not because the hands could not reach it — counted as unreaped, a probe year
        // stepped the farm back and never tried again, so a full granary taught the farm to sow less: the farmer stopping
        // sowing at the limit by the back door, which his rule says he must not. The year is left out; the farm sows the same.
        // ⭐ AND A DRY AUTUMN TEACHES NOTHING (W8, `drought.md §5.2`, D1011): the tiles it withered left the field early and
        // would read as a field brought in with time to spare, so the farm would sow more into the next year for the drought.
        // ⭐ AND NEITHER DOES A BLIGHTED ONE, AT A FARM IT STRUCK (W8 piece 2, `fire-and-blight.md §5.1`, D1017): the same reason.
        if (GrainHeldBackAt(farm) is not null || ADryAutumn || ABlightedAutumnAt(farm))
        {
            farm.FieldProbedThisYear = false;
            return;
        }

        // A year with no crop teaches nothing — see `Workplace.FieldSixteenthsSown`. An empty
        // field at the turn of winter is what a met stock limit looks like, and it is identical
        // to what success looks like.
        if (sown <= 0 || hands <= 0)
        {
            return;
        }

        // ⚠️ Sown and brought in are SIXTEENTHS (D369); the lesson is still whole tiles a hand,
        // rounded down — a hand that brought in five tiles and a sliver learned five.
        int derived = VillageEconomy.FieldTilesOneFarmerKeeps(Config);
        int broughtIn = sown - StandingCropSixteenths(farm);
        int record = broughtIn / hands / SubTile.PerWholeTile;
        int knew = farm.FieldTilesLearned;

        // ⛔⛔ A HIGH-WATER MARK, AND NOTHING ELSE — no probe, no latch, no settling back.
        // Two drafts of this method had a `+1` that made the farm try one more tile a year and
        // a flag that stopped it once a tile rotted. **Deleting both changed nothing anywhere
        // it could be measured**: 6/5/4 tiles learned and 72/60/48 reaped at ten, sixteen and
        // twenty-two ticks, identical either way. The reason is that
        // <see cref="HarvestOneFarmCanBringIn"/> multiplies by the hands standing in the field
        // *at that moment*, so a farm with two hands in spring and one by autumn already
        // commits ground for two — **the village probes on its own, and a deliberate probe was
        // a fifth invisible no-op** (D56, D177, D187 are the other four).
        //
        // ⭐ And the failure modes point the same way. Without a probe the worst a farm can do
        // is sit on its opening guess, which is exactly today's behaviour — *nobody is ever
        // worse than today*. With one, the worst it can do is rot a tile every year, which is
        // the weather D167 spent a decision deleting.
        if (record > farm.FieldTilesLearned)
        {
            farm.FieldTilesLearned = record > derived ? derived : record;
        }

        // ⭐⭐ THE PROBE, AND ITS RETREAT (D361, clock B). The high-water mark above can only rise
        // when a year brings in more per hand than the farm has ever sown per hand — and it sows
        // what it learned, so on its own it never rises. Under clock A the hands changing between
        // spring and autumn probed it by accident often enough that a deliberate `+1` measured
        // zero and was deleted (the note above). Under clock B a farm ten ticks out sat at five a
        // hand with **18% of its autumn idle** — the cap proving itself right, which is exactly
        // what D194 deleted. So: a farm that brought in everything it sowed AND had autumn enough
        // left to reap one more tile a hand (a reap and a haul there and back) tries one more next
        // spring. If that tile rots, it steps back and does not try again at this walk — a tile
        // rotting every other year would be the weather D167 refused.
        bool allIn = broughtIn >= sown;
        if (farm.FieldProbedThisYear)
        {
            farm.FieldProbedThisYear = false;
            if (!allIn)
            {
                farm.FieldTilesLearned--;
                farm.FieldProbeFailed = true;
                Narrate(
                    $"{farm.Name} tried one more field a hand this year and could not bring it in "
                    + $"— back to {farm.FieldTilesLearned}. {Clock.SeasonAndYear()}.",
                    LogCategory.Season);
            }
        }

        // ⚠️ Only a year the farm sowed its whole allowance can say the allowance was too small: a
        // one-tile year under a met stock limit, or with the hands gone, brings everything in with
        // the whole autumn to spare and proves nothing (`AThinYearNeverLowersWhatTheFarmHasAlreadyProved`
        // found the probe climbing three tiles on three miserable years).
        bool atTheCap = sown >= hands * knew * SubTile.PerWholeTile;
        int haul = HaulWalkFor(farm);
        long oneMoreTile = Config.ReapTicks + (2L * (haul < 0 ? 0 : haul));
        if (allIn && atTheCap && !farm.FieldProbeFailed && farm.FieldTilesLearned < derived
            && farm.FieldClearedAtTick > 0 && Tick - farm.FieldClearedAtTick >= (ulong)oneMoreTile)
        {
            farm.FieldTilesLearned++;
            farm.FieldProbedThisYear = true;
            Narrate(
                $"{farm.Name} brought the harvest in with {Tick - farm.FieldClearedAtTick} ticks of autumn "
                + $"to spare — next spring it will sow one more field a hand, {farm.FieldTilesLearned}. "
                + $"{Clock.SeasonAndYear()}.",
                LogCategory.Season);
        }

        // What a farm brought in once it can bring in again; a thin year is about the hands
        // that turned up, not about the ground. That is D183's *give, never take* one system
        // over, and it is what stops one short-staffed autumn becoming a permanent verdict.
        if (farm.FieldTilesLearned < 1)
        {
            farm.FieldTilesLearned = 1;
        }

        farm.FieldWalkWhenLearned = HaulWalkFor(farm);

        if (Logs(LogLevel.Debug))
        {
            Log(
                LogLevel.Debug,
                "crops",
                $"{farm.Name} had {sown} standing on {hands} pair(s) of hands and brought in "
                + $"{broughtIn}; it has learned it can bring in {farm.FieldTilesLearned} a hand "
                + $"({farm.FieldWalkWhenLearned} ticks from a store). {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// What share of a well-sited farm's autumn <em>this</em> farm can actually manage, as a
    /// percentage — <b>a brand-new farm's opening guess, and nothing more</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ DEMOTED FROM A RULING TO A FIRST GUESS (D194), AND THE REASON IS THAT IT IS
    /// DIMENSIONALLY WRONG.</b> It divides <c>budgeted</c> — a ROUND TRIP inside the field, 4
    /// ticks — by <c>haul</c>, a ONE-WAY walk to a store, 10. <b>The ratio is not a share of
    /// anything</b>, and that it lands near the right answer at ten ticks is arithmetic
    /// coincidence. Measured, it left a farm ten ticks out sowing five tiles when it could bring
    /// in six, and <b>resting for 27% of the autumn</b> it was supposedly too busy for — 45% at
    /// sixteen ticks, 55% at twenty-two. <b>The cap cut the field and the idleness read back as
    /// proof the field had been too big.</b>
    /// </para>
    /// <para>
    /// <b>It is kept, not deleted, because a brand-new farm has no history to read</b> and this
    /// is a safe place to start from: it is what the game commits today, so <i>nobody is ever
    /// worse than today</i>. One autumn later
    /// <see cref="FieldTilesThisFarmCommitsPerHand"/> is reading
    /// <see cref="Workplace.FieldTilesLearned"/> instead and this number never speaks again.
    /// </para>
    /// <para>
    /// <b>The derivation budgets a round trip to the steading</b>
    /// (<see cref="VillageEconomy.FieldTileTicks"/>), and that is true right up until the farm's
    /// own buffer is full — after which every armful walks to the granary instead
    /// (`crops-and-orchards.md §3.2a`). So the honest question is *how much longer is this
    /// farm's real haul than the one the economy paid for?*, and the answer scales the ground
    /// it may commit.
    /// </para>
    /// <para>
    /// <b>Measured against the nearest store that takes food</b>, because that is where the
    /// harvest actually ends up once the buffer fills. A farm with its granary next door is
    /// unaffected — which is why <see cref="VillageEconomy.FieldTilesOneFarmerKeeps"/> keeps its
    /// meaning as *what a well-sited farm manages* and needs no re-derivation.
    /// </para>
    /// <para>
    /// <b>Never below a tenth.</b> A farm at the far edge of the valley should be a poor idea,
    /// not an impossible one — D43 and D86's standing rule that the player is warned and never
    /// refused. And **never above 100**: being nearer than the budget is already worth
    /// something (fewer wasted ticks), and letting it *raise* the cap would quietly re-derive
    /// the economy upward, which is the trap `skills-catalog.md §3.2` names.
    /// </para>
    /// </remarks>
    public int ReapableShareAt(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        int haul = HaulWalkFor(farm);
        int budgeted = VillageEconomy.FieldHaulTicksBudgeted(Config);

        if (haul < 0)
        {
            return 100;
        }

        if (haul <= budgeted || budgeted <= 0)
        {
            return 100;
        }

        int share = budgeted * 100 / haul;
        return share < 10 ? 10 : share;
    }

    /// <summary>
    /// How much of this farm's ground has a crop standing on it, <b>in sixteenths of a tile</b>
    /// — the painted sub-tiles of every standing-crop tile (D369).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>IT COUNTED TILES, AND A TILE WAS NO LONGER A UNIT.</b> D352 made any painted quarter
    /// of a tile a quarter of a field — a quarter-row sliver at the fence yields a quarter of a
    /// tile's crop — and the sowing cap (<see cref="HarvestOneFarmCanBringIn"/>, in tiles) went on
    /// charging that sliver as a whole tile. D360 sowed the whole tiles first so the year was not
    /// spent on slivers, which left every rim sliver ploughed, bare and unsown until the cap grew
    /// past the whole-tile count — one tile a year at most (D361), so years. Joe, on a square
    /// field with a dark strip inside its fence: *"square farms should take up the full area.
    /// there is a gap between the sown land and the field edge."* `handoff.md` trap 26 named the
    /// shape: *a cap that counts tiles over ground where tiles are no longer equal is a cap on the
    /// wrong thing.*
    /// </para>
    /// <para>
    /// A whole-tile village sums sixteen sixteenths a tile and is exactly what it was. Zero paint
    /// on a standing crop cannot happen (the un-plough takes the crop with the paint, D350) and is
    /// read as a whole tile if it does — the same reading the reap uses.
    /// </para>
    /// </remarks>
    public int StandingCropSixteenths(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        int standing = 0;

        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            if (IsStandingCrop(Map.TerrainAt(at)))
            {
                int painted = Zones.WorkGroundSubTilesOn(at);
                standing += painted > 0 ? painted : SubTile.PerWholeTile;
            }
        }

        return standing;
    }

    /// <summary>
    /// Whether this workplace's own buffer is <b>worth a trader's trip</b> (D171, D185).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ ONE CONDITION, TWO CALLERS, AND THE BUG THIS METHOD EXISTS TO CLOSE WAS THE
    /// SECOND CALLER NOT HAVING IT.</b> `crops-and-orchards.md §3.2` has said since the farm
    /// shipped that the buffer is free and *"running it dry is the market's job"*, and D171
    /// built the leg in <c>BehaviorSystem.PlanMarketErrand</c> that does it. But
    /// <see cref="World.LabourQuota.MarketersWanted"/> counted errands by looping over
    /// households **and nothing else** — so **the village never staffed a marketer because a
    /// farm needed emptying.** A trader who happened to be working would clear it; if every
    /// household was content, nobody was working, and the farm sat full however long it stood.
    /// </para>
    /// <para>
    /// <b>The behaviour existed and the demand did not</b>, which is D36's own rule —
    /// *"bounded by errands and never by spare hands"* — applied to two of three leg types.
    /// **The fix is not a second copy of the comparison**: two copies of one sum is how they
    /// come to disagree (D142's three call sites, D148's two meanings), and this bug is that
    /// failure one level up. So both callers ask here.
    /// </para>
    /// <para>
    /// <b>⭐ THE CONDITION IS DERIVED, NOT TUNED</b> (D16, and D171's own standard). A buffer is
    /// worth clearing exactly when it can no longer take a whole armful — which is precisely
    /// when <c>HaulTheHarvest</c> stops choosing it and starts sending the farmer to the
    /// granary. No threshold, no new number, one comparison.
    /// </para>
    /// <para>
    /// <b>A workplace with no store of its own has <c>int.MaxValue</c> capacity</b>, so this is
    /// also what keeps every other building out without naming a kind.
    /// </para>
    /// </remarks>
    /// <summary>
    /// How long this villager takes over one action of <paramref name="trade"/> — <b>where
    /// mastery finally bites</b> (`skills-catalog.md §3.3`, Phase 3 landing 2).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS IS THE METHOD THAT STOPS THE SKILL PILLAR BEING DECORATIVE.</b> Landing 1
    /// shipped proficiency that accrues, is hashed and is visible and **changes nothing** —
    /// which is the exact shape of D56's clothing, measured as a no-op over 300 years and
    /// blocked for it. Everything before this call site was bookkeeping.
    /// </para>
    /// <para>
    /// <b>⛔ A NOVICE GETS EXACTLY TODAY'S NUMBER, TO THE TICK.</b> Zero progress scales nothing,
    /// so `VillageEconomy`'s survival floor — solved about the least skilled person in the
    /// valley — is untouched and every number derived from it still holds (§3.2). **Nobody is
    /// ever worse than today**; a master is simply better.
    /// </para>
    /// <para>
    /// <b>Linear in work up to mastery, then flat.</b> Traceable rather than clever (§1.6): a
    /// villager halfway to mastery is halfway to the bonus, and the player can be told that in
    /// one sentence. A curve would need a reason, and nothing in the design supplies one.
    /// </para>
    /// <para>
    /// <b>⚠️ IN PRACTICE IT IS A STEP, NOT A RAMP, AND THE DURATIONS ARE WHY.</b> A three-tick
    /// action can only become two, so the bonus buys nothing until it rounds to a whole tick —
    /// at 34% that is around 84% of the way to mastery. **That is the tier model arriving
    /// through arithmetic rather than through a design decision**, and it is worth knowing
    /// before §12's tier names get chosen: the sim already behaves as though there are two
    /// tiers, because it cannot express any others at these durations.
    /// </para>
    /// <para>
    /// <b>Never below one tick.</b> An action that costs nothing is an action that happens
    /// infinitely often, which is a hang rather than a fast farmer.
    /// </para>
    /// <para>
    /// <b>⭐ THE TOOL IN HAND COUNTS HERE TOO (D429, `tools-and-the-smith.md §3.4`).</b> Joe moved
    /// the tool's bonus onto the ticks (D395), and his call on stacking was <b>multiply, one
    /// rounding</b>: ticks left = base × (1 − mastery) × (1 − tool), rounded once, so the order the
    /// two are applied in cannot change the answer. A master's three ticks go to one with a tool;
    /// a master's four stay at two. With no tool the product is exactly the mastery arithmetic it
    /// always was, to the unit — so a village with no tools hashes as it did.
    /// </para>
    /// </remarks>
    public int WorkTicksFor(Villager villager, JobKind trade, int baseTicks)
    {
        ArgumentNullException.ThrowIfNull(villager);

        if (baseTicks <= 1)
        {
            return baseTicks;
        }

        // Each bonus as a percentage off; zero where it does not apply. Mastery is scaled by the
        // share of the way there (hundredths of a percent, out of 10,000); the tool is whole.
        long masteryOff = MasteryOffFor(villager, trade);
        int toolOff = ToolWorksFor(villager, trade)
            ? GoodsCatalog[villager.ToolGood].ToolSpeedBonusPercent
            : 0;

        if (masteryOff <= 0 && toolOff <= 0)
        {
            return baseTicks;
        }

        // Integer throughout (D2), and ONE rounding: what is left is (10,000 − mastery) out of
        // 10,000 times (100 − tool) out of 100, so the reduction is base × (1,000,000 − that) out of
        // 1,000,000, rounded down. With no tool this is base × mastery / 10,000 — today's number.
        // `long` because the product is where an int overflow would hide if the durations grew.
        long left = (10000 - masteryOff) * (100 - toolOff);
        long faster = (long)baseTicks * (1_000_000 - left) / 1_000_000;
        int ticks = baseTicks - (int)faster;

        return ticks < 1 ? 1 : ticks;
    }

    /// <summary>
    /// Mastery's share of an action's ticks, in hundredths of a percent (0 to
    /// <c>mastery_speed_bonus_percent</c> × 100) — linear in work up to mastery, then flat.
    /// </summary>
    private long MasteryOffFor(Villager villager, JobKind trade)
    {
        if (Config.MasterySpeedBonusPercent <= 0 || SkillGrownBy(trade) is not SkillRow skill)
        {
            return 0;
        }

        int mastery = Config.MasteryWorkFor(skill);
        SkillProgress? progress = mastery <= 0 ? null : villager.FindProgressIn(skill.Id);
        if (progress is null || progress.Work <= 0)
        {
            return 0;
        }

        // Share of the way to mastery, 0–100. Capped rather than allowed to run on: a master
        // who keeps working is a master, not somebody who eventually works in no time at all.
        long share = (long)progress.Work * 100 / mastery;
        if (share > 100)
        {
            share = 100;
        }

        return Config.MasterySpeedBonusPercent * share;
    }

    /// <summary>
    /// Begin one work action: wear the tool in this villager's hands by a use, and say how many
    /// ticks the action takes (D391, `specs/tools-and-the-smith.md §3.3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE ONE PLACE A TOOL WEARS, AND IT IS WHERE EVERY ACTION BEGINS.</b> The ten sites
    /// that used to call <see cref="WorkTicksFor"/> call this: a gather, a fell or a planting, a
    /// split, a cast, a hunt, a tile sown or reaped, a forge. <see cref="WorkTicksFor"/> stays the
    /// pure reader its name says it is; the wear is the one thing this adds.
    /// </para>
    /// <para>
    /// <b>The tool in hand and the action's trade, not the job held.</b> A forager who helps clear
    /// painted ground swings the axe in their hands and wears it — the work in hand is what wears
    /// a tool. A trade whose row says no tool (the marketer, the builder for now) wears nothing.
    /// </para>
    /// <para>
    /// When the last use goes the log says so, and the villager works on at today's number: the
    /// slide back to the baseline is one use at a time and visible on the card (D353, no cliff).
    /// </para>
    /// <para>
    /// <b>⭐ The ticks are read BEFORE the wear (D429).</b> The tool that begins an action is the
    /// tool that quickens it, so the last use speeds its own action and the next one is bare.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ The extra units of a site's work a builder's tool does this tick (D617, `tools-and-the-smith.md §10.2`) — so the
    /// site takes about <c>1 − bonus</c> of the time, as a tool takes its bonus off any action's ticks: stone's 34 % one
    /// extra unit about every other tick, iron's 50 % one every tick.
    /// </summary>
    /// <remarks>
    /// Derived from the world's tick — <c>⌊(t+1)·b ÷ (100−b)⌋ − ⌊t·b ÷ (100−b)⌋</c> — so nothing new is stored or hashed.
    /// Nothing for a builder with empty hands, or when the builder's row says no tool. The tool wears through
    /// <see cref="BeginWork"/> when the builder sets to work, not here.
    /// </remarks>
    /// <summary>
    /// ⭐ Whether the tool in these hands works for this trade (D617) — the one answer for the ticks, the yield, the wear and
    /// a builder's extra work: a tool in hand, a trade whose row carries one, and, for a trade whose tool waits for the
    /// smithy (the builder, the herdsman), a smithy standing. Before it, a tool kept from another trade is neither worn nor
    /// used at that work — the founders' few stay whole for the trades that feed and warm the village.
    /// </summary>
    public bool ToolWorksFor(Villager villager, JobKind trade)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.ToolUses > 0 && JobsCatalog.UsesTool(trade)
            && (!JobsCatalog.ToolWaitsForTheSmithy(trade) || ASmithyStands());
    }

    private int _smithyCheckedAt = -1;
    private bool _aSmithyStands;

    /// <summary>
    /// Whether a finished smithy stands — tools can be made (D617). Kept on <see cref="StandingGeneration"/>, which moves
    /// whenever a building appears, finishes or goes: asked on every building tick, so never a walk of the workplaces per
    /// ask (Joe's 2026-09-10 rule). Derived, never hashed.
    /// </summary>
    public bool ASmithyStands()
    {
        if (_smithyCheckedAt != StandingGeneration)
        {
            _smithyCheckedAt = StandingGeneration;
            _aSmithyStands = false;
            for (int i = 0; i < Workplaces.Count && !_aSmithyStands; i++)
            {
                _aSmithyStands = Workplaces[i].Kind == JobKind.Smith && !Workplaces[i].IsSite;
            }
        }

        return _aSmithyStands;
    }

    public int ToolWorkThisTick(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (!ToolWorksFor(villager, JobKind.Builder))
        {
            return 0;
        }

        long bonus = GoodsCatalog[villager.ToolGood].ToolSpeedBonusPercent;
        if (bonus <= 0 || bonus >= 100)
        {
            return 0;
        }

        long t = (long)Tick;
        return (int)((((t + 1) * bonus) / (100 - bonus)) - ((t * bonus) / (100 - bonus)));
    }

    public int BeginWork(Villager villager, JobKind trade, int baseTicks)
    {
        ArgumentNullException.ThrowIfNull(villager);

        if (WorkActionsBegun.Length < JobsCatalog.Count)
        {
            WorkActionsBegun = new int[JobsCatalog.Count];
        }

        WorkActionsBegun[(int)trade]++;

        int ticks = WorkTicksFor(villager, trade, baseTicks);

        if (ToolWorksFor(villager, trade))
        {
            villager.ToolUses--;
            if (villager.ToolUses == 0 && Logs(LogLevel.Debug))
            {
                Log(LogLevel.Debug, "behavior", $"{villager.Name}'s tool is worn out — {Clock}.");
            }
        }

        return ticks;
    }

    /// <summary>
    /// What one action brings in for this villager — the village's technique, then the tool in
    /// their hands (D391, `specs/tools-and-the-smith.md §3.4`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The sibling of <see cref="YieldWithTechnique"/>, one villager closer.</b> A technique is
    /// the village's and takes no villager; a tool is in one pair of hands. Both are percentages
    /// on today's number, integer and rounded down (D2), so neither invents a unit. Called where
    /// the action completes — the forager's trip, the farm's reaped tile, the forester's fell, the
    /// fisher's cast, the hunter's kill, the woodcutter's split, the smith's forge.
    /// </para>
    /// <para>
    /// <b>⭐ Beside the ticks, not instead of them (D429).</b> D395 moved the tool's bonus to the
    /// ticks (<see cref="WorkTicksFor"/>); measured, ticks alone were worth about half of this,
    /// because a forager's trip is one gather between two walks. Joe kept both.
    /// </para>
    /// <para>
    /// <b>⛔ Nothing here reaches <see cref="VillageEconomy"/>.</b> No tool is today's number to
    /// the unit; a tool is upside above the floor, as a technique is. A null villager — the
    /// harvest brush asking what a tile is worth — gets the technique alone.
    /// </para>
    /// </remarks>
    public int YieldFor(Villager? villager, JobKind trade, int baseAmount) =>
        WithTool(villager, trade, YieldWithTechnique(trade, baseAmount));

    /// <summary>
    /// The tool's share alone, on an amount the technique is already counted in — for the two
    /// sites whose base number folds the technique in before the villager is known
    /// (<see cref="GatherYieldAt"/>, <see cref="CropYield"/>, which the panels quote).
    /// </summary>
    /// <remarks>
    /// So the tool is a percentage of what the action brings in <em>with</em> the village's
    /// technique everywhere — one rule, whichever way a site happens to be written.
    /// </remarks>
    public int WithTool(Villager? villager, JobKind trade, int amount)
    {
        if (amount <= 0 || villager is null || !ToolWorksFor(villager, trade))
        {
            return amount;
        }

        // The held tool's own row (`tools-and-the-smith.md §9.2`) — stone is today's number.
        int bonus = GoodsCatalog[villager.ToolGood].ToolYieldBonusPercent;
        return bonus <= 0 ? amount : amount + (amount * bonus / 100);
    }
    /// <summary>Remember who holds a technique, so the village can name them when it is lost.</summary>
    internal void RememberKnowerOf(int techniqueId, Villager knower)
    {
        ArgumentNullException.ThrowIfNull(knower);
        LastKnowerIds[techniqueId] = knower.Id;
    }

    /// <summary>
    /// The name of the last soul who held a technique, for the sentence about losing it.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ Looked up among the dead as well as the living, on purpose</b> — by the tick this is
    /// asked, the person it names has just died, which is the entire reason the sentence is being
    /// written. Falls back to <em>"somebody"</em> rather than throwing: a village that lost a
    /// technique still has to be able to say so, and a missing name is a worse sentence rather than
    /// a broken run.
    /// </remarks>
    public string LastKnowerOf(int techniqueId)
    {
        int id = LastKnowerIds[techniqueId];
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].Id == id)
            {
                return Villagers[i].Name;
            }
        }

        return "Somebody";
    }

    /// <summary>
    /// What a trade brings in, once the village's own techniques are counted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE PLACE, DELIBERATELY — the sibling of <see cref="WorkTicksFor"/>.</b> That method is
    /// the single seam where mastery bites (D187); this is the single seam where a <em>technique</em>
    /// does. Four production sites call it, and a fifth trade added tomorrow gets the behaviour by
    /// calling it rather than by remembering a formula. **Two copies of a multiplier is how a bonus
    /// comes to be applied twice in one place and not at all in another**, which `StoreKind` has
    /// taught this project five times (D76).
    /// </para>
    /// <para>
    /// <b>⭐⭐ IT IS THE VILLAGE'S BONUS, NOT THE WORKER'S, AND IT TAKES NO VILLAGER.</b> That is the
    /// signature saying so. Once anybody has worked a technique out, <em>everyone</em> in that trade
    /// does the job the better way — which is what makes a technique different from proficiency, and
    /// what makes the whole village's output drop when the last knower dies. A per-villager bonus
    /// would be indistinguishable from mastery, which already bites.
    /// </para>
    /// <para>
    /// <b>⚠️ NOTHING HERE REACHES <see cref="VillageEconomy"/>, AND THAT IS THE POINT.</b> The
    /// survival floor is solved against the base config numbers, so **it assumes a village that
    /// knows nothing.** A technique is upside above that line and never a move in the line itself —
    /// so losing one can cost a village its surplus and can never cost it the run. *§0.1's "you lose
    /// villagers, not runs", applied to knowledge.*
    /// </para>
    /// </remarks>
    /// <summary>The techniques this person carries, in catalogue order.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Joe, 2026-08-27:</b> <i>"if a villager has unlocked a technique, it should be
    /// highlighted in their 'inspector' going forward."</i> The sim knew this all along and had
    /// no way to be asked — <c>KnowledgeStates</c> says what the <em>village</em> has and
    /// `SkillProgress` says what a <em>person</em> has mastered, and nothing joined them.
    /// </para>
    /// <para>
    /// <b>The join is the same one <c>KnowledgeSystem</c> makes</b> — a technique is carried by
    /// anyone who has mastered its skill, once the village has the technique at all. Written
    /// here rather than in the view so the villager panel and §8's knowledge screen cannot end
    /// up disagreeing about who knows what, which is D188's lesson one system over.
    /// </para>
    /// <para>
    /// ⚠️ <b>An <c>Established</c> technique still needs a living master to be CARRIED.</b> The
    /// record preserves the method, never the proficiency (§3a) — so somebody learning from a
    /// library holds nothing yet, and this list is honest about that rather than crediting them
    /// with years they have not spent.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether this villager carries this technique: a master of its skill — or, for one that cannot be written down, a
    /// villager with <c>technique_carried_after_years</c> beside a master (W5, D922). Not whether the village knows it.
    /// </summary>
    public bool Carries(Villager villager, TechniqueRow technique)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(technique);
        if (!villager.Alive || villager.FindProgressIn(technique.Skill) is not { } progress)
        {
            return false;
        }

        return progress.Mastered
            || (!technique.Recordable
                && Config.TechniqueCarriedAfterYears > 0
                && progress.BesideAMaster >= Config.TechniqueCarriedAfterYears * Config.TicksPerYear);
    }

    public List<TechniqueRow> TechniquesCarriedBy(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);

        var carried = new List<TechniqueRow>();
        if (!villager.Alive)
        {
            return carried;
        }

        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            TechniqueRow row = TechniquesCatalog[id];
            if (KnowledgeStates[id] != KnowledgeState.Unknown && Carries(villager, row))
            {
                carried.Add(row);
            }
        }

        return carried;
    }

    /// <summary>Whether this person is the only living soul carrying that technique.</summary>
    /// <remarks>
    /// <b>What turns a list into a warning.</b> A technique two people know is a fact about the
    /// village; one that rests on a single pair of hands is a decision the player can still act
    /// on — put somebody beside them, or build a library. The same claim
    /// <see cref="KnowledgeAtRiskNote"/> makes about a skill, asked about a technique.
    /// </remarks>
    public bool IsOnlyCarrierOf(Villager villager, TechniqueRow technique)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(technique);

        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager other = Villagers[i];
            if (other.Alive && other.Id != villager.Id && Carries(other, technique))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The uses a tool of this kind starts with when a villager takes it up — its row's, and a quarter more while the
    /// village knows tempering (W5, `skills-for-every-trade.md §4`; <see cref="TechniqueRow.ToolUsesBonusPercent"/>).
    /// </summary>
    /// <remarks>Integer and rounded down (D2); every known technique with the column counts, in id order.</remarks>
    public int ToolUsesWhenTaken(Goods kind)
    {
        int uses = GoodsCatalog[kind].ToolUses;
        int bonus = 0;
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (TechniquesCatalog[id] is { ToolUsesBonusPercent: > 0 } row && KnowledgeStates[id] != KnowledgeState.Unknown)
            {
                bonus += row.ToolUsesBonusPercent;
            }
        }

        return bonus <= 0 ? uses : uses + (uses * bonus / 100);
    }

    public int YieldWithTechnique(JobKind trade, int baseAmount)
    {
        if (baseAmount <= 0)
        {
            return baseAmount;
        }

        SkillRow? skill = SkillGrownBy(trade);
        if (skill is null)
        {
            return baseAmount;
        }

        int id = TechniquesCatalog.FromSkill(skill.Id);
        if (id < 0 || KnowledgeStates[id] == KnowledgeState.Unknown)
        {
            return baseAmount;
        }

        int bonus = TechniquesCatalog[id].YieldBonusPercent;

        // Integer only (D2). Rounded down, so a technique never invents a unit out of rounding —
        // the village's gain has to come from the percentage being real.
        return bonus <= 0 ? baseAmount : baseAmount + (baseAmount * bonus / 100);
    }


    /// <summary>How practised this villager is in one skill, in words (§3.2c, D190).</summary>
    /// <remarks>
    /// <para>
    /// <b>A reading of the one integer, computed every time and never stored</b> — see
    /// <see cref="SkillTier"/> for why a stored tier would be two sources of truth for one fact.
    /// </para>
    /// <para>
    /// <b>The bands are halves, which is the plainest thing that could be true:</b> a novice has
    /// done none of it, an apprentice is on the way, a journeyman is past halfway, and a master
    /// has arrived. **<see cref="SkillProgress.Mastered"/> is what makes the top one permanent**
    /// — it is §5.4's record of achievement, so somebody who mastered a trade and moved on is
    /// still a master of it.
    /// </para>
    /// <para>
    /// ⚠️ <b>The speed step falls at about 70% of mastery, inside the journeyman band</b> (D187).
    /// So the tier a player reads and the speed the sim runs at change at different moments, and
    /// that is a consequence of three-tick actions rather than a design.
    /// </para>
    /// </remarks>
    public SkillTier TierOf(Villager villager, SkillRow skill)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(skill);

        SkillProgress? progress = villager.FindProgressIn(skill.Id);
        if (progress is null || progress.Work <= 0)
        {
            return SkillTier.Novice;
        }

        if (progress.Mastered)
        {
            return SkillTier.Master;
        }

        int mastery = Config.MasteryWorkFor(skill);
        if (mastery <= 0)
        {
            return SkillTier.Novice;
        }

        return progress.Work * 2 >= mastery ? SkillTier.Journeyman : SkillTier.Apprentice;
    }

    /// <summary>The skill this kind of work grows, or null if no row claims it.</summary>
    /// <remarks>
    /// <b>⚠️ Not assumed to be one-to-one</b> (§4.3). The catalogue happens to be 1:1 today and
    /// **the model must not depend on it**, because a skill two jobs grow — a smith and a
    /// farrier — is obviously coming. The first row that claims the trade wins, in catalogue
    /// order, which is stated so it cannot become an unordered tie (D15).
    /// </remarks>
    public SkillRow? SkillGrownBy(JobKind trade)
    {
        for (int i = 0; i < Config.Skills.Count; i++)
        {
            if (Config.Skills[i].GrownBy == trade)
            {
                return Config.Skills[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Whether a workplace's own buffer is <b>full enough to be worth a marketer's walk</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>BOTH HALVES OF THIS WERE FARM-SHAPED AND NEITHER COULD SEE A FISHERY</b>
    /// (2026-09-03). It asked <c>workplace.Store[Goods.Produce] &gt; 0</c>, so a hut brimming with **fish**
    /// read as empty; and it measured "nearly full" against <c>crop_yield_per_tile</c>, which is
    /// what one tile of a FARM gives up. *A farmhouse was the only building with a buffer when
    /// this was written, and it was written as though it always would be.*
    /// </para>
    /// <para>
    /// ⭐ It asks the catalogue now (D277's <c>EdibleGoods</c> door) and measures the room against
    /// <b>what this workplace puts down in one go</b>, so the farm's own answer is unchanged and a
    /// fishery gets the same rule honestly rather than by coincidence.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND FOOD IN A BUFFER IS FOOD NOBODY CAN EAT UNTIL SOMEBODY CARRIES IT — SO AN ARMFUL
    /// OF IT IS WORTH THE WALK WHENEVER A STORE HAS ROOM</b> (D362). "Nearly full" was written when
    /// the only buffer was a farm's hundred; D290, D293 and D361 made the fishing hut and the
    /// lodge three loads deep, and Joe's village starved beside 1,780 meat: seven hunts filled the
    /// lodge, `FoodTheVillageHolds` counted it (D161, correctly — it IS the village's food), every
    /// food producer's Wants went to 0, one marketer moved 40 an armful, and the moment the lodge
    /// was a load short of full it was *"not worth clearing"* — so fifteen people rested for two
    /// years while the granaries drained to nothing. Thirteen starved in Fall of Year 31. A
    /// buffer is a pass-through, and D161's count is honest only while it behaves like one.
    /// </para>
    /// </remarks>
    public bool BufferWorthClearing(Workplace workplace) => GoodWorthClearing(workplace) is not null;

    /// <summary>
    /// The good in a workplace's buffer worth somebody's walk — <b>food first, then any other good</b>
    /// (D420) — or null when there is none.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Every good, because the hide goes into the lodge now</b> (D420,
    /// `stock-limits-and-laborers.md §4.5`). A buffer that only its food could leave would fill with
    /// hides until the meat had no room — the room is shared. Food is asked first, so a hut holding
    /// food answers exactly as it did.
    /// </para>
    /// <para>
    /// ⭐ AN ARMFUL, AND SOMEWHERE TO PUT IT — asked of STORAGE (D370). The first draft of D362 asked
    /// every store, market included, and the code's own comment at `StoreForTheLoad` describes what
    /// two finders that disagree about "room" do: a carrier takes an armful because the market has
    /// space, is sent to a granary because only storage may take it, finds it full, sets the load
    /// down at the door and goes home — and comes back for it. The "nearly full" arm this used to
    /// end with is gone: a buffer below an armful is not worth anybody's walk, full or not.
    /// </para>
    /// </remarks>
    public Goods? GoodWorthClearing(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.IsSite)
        {
            return null;
        }

        // ⭐ A SHOP STARVING FOR ITS INPUT OUTRANKS A ROUTINE FOOD ARMFUL (D665): one armful of hides for the tailor, then
        // the meat again. Joe's Greyford lodge held 1,800 meat the whole year with the hunters at work, so "food first"
        // named the meat on every trip and 16 hides waited as they had before D664. One armful of hides between meat
        // armfuls locks no food in (D362's fear); a coat's worth is 5.
        for (int g = 0; g < workplace.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (AStandingShopIsShortOf(goods, workplace.Store[goods]) && SomewhereToPut(goods))
            {
                return goods;
            }
        }

        // ⭐ EVERY FOOD IS ASKED (D665). Until then the first food held decided for all of them and a `break` followed —
        // so 11 forage a hunter had put down with his catch (he puts down everything he carries, D420) kept 2,622 meat in
        // Joe's lodge for a season with an empty granary set to meat beside it: nobody came, because the first food was
        // short of an armful and the meat was never asked. A food short of an armful keeps nothing in — not the meat,
        // not the hides.
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (WorthTheWalk(edible[i]))
            {
                return edible[i];
            }
        }

        for (int g = 0; g < workplace.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (!GoodsCatalog.Edible(goods) && WorthTheWalk(goods))
            {
                return goods;
            }
        }

        return null;

        // ⭐ An armful — or, for a hide, a coat's worth when the tailor has nothing to sew (D664, rule B).
        bool WorthTheWalk(Goods goods) =>
            (workplace.Store[goods] >= Config.CarryCapacity || AStandingShopIsShortOf(goods, workplace.Store[goods]))
            && SomewhereToPut(goods);
    }

    /// <summary>
    /// ⭐ Whether a standing batch workplace takes this good as its input and the stores hold less than one batch of it
    /// (D664, `clothing.md §3.5`) — then a buffer holding a batch's worth is worth the walk short of an armful. Joe's
    /// Year-54 village: 50 hides in the lodge, none in any store, a tailor with nothing to sew, for two years. This is
    /// the one case D370's <i>below an armful is nobody's walk</i> gives way, and it is named: a good a standing shop
    /// is starving for. Never a food — a hungry village is the food floor's business (D362), not a shop's.
    /// </summary>
    /// <remarks>
    /// <para>Asked when a carrier decides and when the quota counts the marketer's errands — never per tick.</para>
    /// <para>
    /// ⛔ <b>"Short" is the shop's own question: no store it can reach holds a batch</b> (D713, <see cref="StoreHoldingABatchOf"/>).
    /// It was the stores' TOTAL against a batch, and the two disagreed in Joe's Elderwood for forty years: 1 leather in the
    /// stockpile and 1 in the warehouse made 2, a coat's worth, so the 77 hides in the lodge were "not needed" — while
    /// the tailor, who fetches a batch from one store, found none and sewed nothing from Year 70.
    /// </para>
    /// </remarks>
    public bool AStandingShopIsShortOf(Goods goods, int held)
    {
        if (GoodsCatalog.Edible(goods))
        {
            return false;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace shop = Workplaces[i];
            if (shop.IsSite || Batches.For(shop.Kind) is null)
            {
                continue;
            }

            // The shop's own batch — a tailor's shop's the coat its card is set to (D1057), so the fleeces in a barn's buffer go to a
            // store for a shop set to wool, and to none for a village whose shops all sew leather.
            if (BatchAt(shop) is not Batch batch || batch.Input != goods)
            {
                continue;
            }

            return held >= batch.InputPerBatch && StoreHoldingABatchOf(shop.Tile, batch) is null;
        }

        return false;
    }

    /// <summary>
    /// ⭐⭐ Whether any STORAGE building would take this good right now — <b>the one answer to
    /// "is there room?"</b> (D370).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: *"when the granary is full and there is no more food storage on the map, the villagers
    /// will constantly bounce back and forth between their home and the granary."* Four
    /// predicates asked the question and disagreed — the heap fetch and the buffer rule asked
    /// every store, the market included; the load's destination asked storage only (D199, the
    /// market is a counter) and then fell back to a granary full or not (D48/D80). This is the
    /// door they all go through now: storage only, room for the good, the market never.
    /// </para>
    /// <para>
    /// A marketer stocking the counter asks <c>NearestCounterWithRoomFor</c> instead; that is
    /// the trade's own leg and the market's own cap (D358).
    /// </para>
    /// </remarks>
    public bool SomewhereToPut(Goods goods)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].IsStorage && StoreBuildings[i].HasRoomFor(goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The nearest storage building with room for the good, by travel cost — or null. See <see cref="SomewhereToPut"/>.</summary>
    public StoreBuilding? NearestStorageWithRoomFor(GridPos from, Goods goods) =>
        NearestStoreAccepting(from, goods, store => store.IsStorage && store.HasRoomFor(goods));

    /// <summary>
    /// Whether a producer's hut can no longer take what one more cast, kill or reap puts in it —
    /// <b>the moment the buffer becomes the producer's own errand</b> (D370).
    /// </summary>
    /// <remarks>
    /// Joe: *"it should only be 1) the fisherman (when its full) and 2) the marketer (when they have
    /// nothing more pressing). it is first and foremost the fisherman's job."*
    /// </remarks>
    public bool HutCannotTakeAnotherLoad(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return !workplace.IsSite && workplace.Store.FreeSpace < OneLoadFrom(workplace);
    }

    /// <summary>
    /// Whether somebody is already on their way to clear this hut's buffer — <b>a positional
    /// claim, no new state</b> (D370).
    /// </summary>
    /// <remarks>
    /// A villager walking to a buffer carries its tile as their errand, whether they are the
    /// producer (<c>ClearingABuffer</c>) or a marketer (<c>CollectingForMarket</c>); so "is
    /// somebody clearing it?" is a read of what is already hashed. Without it two marketers would
    /// pick the same nearest hut on the same tick and one would walk for nothing.
    /// </remarks>
    public bool SomebodyIsClearing(GridPos hut)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive
                && villager.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket
                && villager.ErrandX == hut.X && villager.ErrandY == hut.Y)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What a workplace puts into its own buffer in one go — <b>the measure of "nearly full"</b>.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Asked of the trade rather than the building's name</b>, so a modder's building
    /// inherits it through the job that works there. The farm's number is unchanged, which is the
    /// thing the guards check: a change that alters the farm is this change leaking.
    /// </remarks>
    private int OneLoadFrom(Workplace workplace) => workplace.Kind switch
    {
        JobKind.Fisher => Config.FishYield,
        JobKind.Hunter => Config.MeatYield,
        _ => Config.CropYieldPerTile,
    };

    /// <summary>
    /// Where a hunter hunts this trip: a forest tile of the lodge's range within
    /// <see cref="SimConfig.HuntWalkTiles"/> of the lodge, or the lodge itself when there is none
    /// (D384, `specs/trades-visibly-work.md §4`).
    /// </summary>
    /// <remarks>
    /// The forager's rule one trade over (<see cref="AGatheringTileFor"/>): the forest tiles of
    /// the diamond in row order, nothing standing on them, the one taken picked by a hash of the
    /// villager and the tick the trip is decided, a tile nobody can walk to passed over for the
    /// next. ⛔ Never an <c>Rng</c> draw. The yield is still the range's
    /// (<see cref="HuntYieldAt"/>): the tile is where the hunter is seen.
    /// </remarks>
    public GridPos AGameTileFor(Workplace lodge, Villager villager)
    {
        ArgumentNullException.ThrowIfNull(lodge);
        ArgumentNullException.ThrowIfNull(villager);

        int range = BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0;
        int reach = Math.Min(Config.HuntWalkTiles, range);
        if (reach <= 0)
        {
            return lodge.Tile;
        }

        var candidates = new List<GridPos>();
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(lodge.Tile.X + dx, lodge.Tile.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest && !StandsOn(at))
                {
                    candidates.Add(at);
                }
            }
        }

        if (candidates.Count == 0)
        {
            return lodge.Tile;
        }

        uint mix = unchecked(((uint)villager.Id * 2654435761u) ^ ((uint)Tick * 2246822519u));
        mix ^= mix >> 15;
        mix = unchecked(mix * 2654435761u);
        mix ^= mix >> 13;
        int first = (int)(mix % (uint)candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            GridPos pick = candidates[(first + i) % candidates.Count];
            if (TravelCost.CanReach(lodge.Tile, pick))
            {
                return pick;
            }
        }

        return lodge.Tile;
    }

    /// <summary>
    /// What one hunt is worth at this lodge — <b>the yield, thinned by how wooded the range is</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The forager's shape, one building over.</b> <c>GatherYieldAt</c> prices a trip by the
    /// wooded share of a ring; this prices a hunt by the wooded share of a range, so **where the
    /// player puts a lodge is the decision** and a lodge in thin scrub is honestly worth less.
    /// </para>
    /// <para>
    /// ⛔ <b>It counts trees WHOLE, where the forager divides them</b> — see
    /// <see cref="ForestTilesWithin"/>. Nobody fells anything here and a forager under the same
    /// trees takes nothing a hunter wanted, so D260's shared-count rule has nothing to divide.
    /// </para>
    /// </remarks>
    public int HuntYieldAt(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        int reach = BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0;
        if (reach <= 0)
        {
            return 0;
        }

        int range = VillageEconomy.TilesInRing(reach);
        return range <= 0
            ? 0
            : Config.MeatYield * ForestTilesWithin(workplace.Tile, reach) / range;
    }

    private string? ForesterIdleNote(Workplace hut)
    {
        if (Zones.WorkGroundTiles(hut.Id) == 0)
        {
            return $"{hut.Name} has no ground to work — paint some for it.";
        }

        // Still something to fell or something to plant: it is working.
        if (NextGroundToWork(hut, hut.Tile) is not null)
        {
            return null;
        }

        // ⭐ Winter, with bare ground it would otherwise be planting: the frost is the reason, whatever else holds (D728).
        if (!SeasonRules.IsPlanting(Clock.Season) && HasGroundToPlant(hut))
        {
            return $"{hut.Name} is waiting out the winter — its ground is frozen, and planting waits for spring.";
        }

        if (hut.Mode != WorkMode.PlantOnly && LimitIsMet(Goods.Logs))
        {
            return $"{hut.Name} has stopped — you asked the village to keep "
                + $"{StockLimits.For(Goods.Logs)} logs and it has {HeldAgainstItsLimit(Goods.Logs)} stored.";
        }

        return hut.Mode == WorkMode.PlantOnly
            ? $"{hut.Name} is resting its wood, and its ground is wooded again."
            : $"{hut.Name} has nothing left to fell or to plant on its ground.";
    }

    private string? WoodcutterIdleNote(Workplace hut)
    {
        if (LimitIsMet(Goods.Firewood))
        {
            return $"{hut.Name} has stopped — you asked the village to keep "
                + $"{StockLimits.For(Goods.Firewood)} firewood and it has {HeldAgainstItsLimit(Goods.Firewood)} stored.";
        }

        if (!TheVillageWantsMoreFirewood())
        {
            return $"{hut.Name} has stopped — the homes have the firewood they want, "
                + $"and the stores hold {FirewoodTheVillageHas()}.";
        }


        return NearestStoreAccepting(
                hut.Tile, Goods.Logs, store => store.Store.Logs >= Config.LogsPerSplit)
            is null
            ? $"{hut.Name} has no logs to split — no store in reach holds the "
                + $"{Config.LogsPerSplit} a batch needs."
            : null;
    }

    // ---------------------------------------------------------------
    //  The quarry (D434, `specs/quarry.md`)
    // ---------------------------------------------------------------

    /// <summary>
    /// Whether this tile is a face — a seam held by the trade that works it, never cleared
    /// (`quarry.md §3.4`; D449 made it one rule for the quarry and the mine).
    /// </summary>
    /// <remarks>
    /// The terrain is asked first, so the owner lookup (a walk over the workplaces) is paid only on
    /// a held seam tile.
    /// </remarks>
    public bool IsFace(GridPos tile) =>
        Map.Contains(tile)
        && TerrainRules.Yields(Map.TerrainAt(tile)) is not null
        && Zones.WorkGroundOwner(tile) is int owner and not 0
        && FindWorkplace(owner) is Workplace holder
        && JobsCatalog.FaceOf(holder.Kind) == Map.TerrainAt(tile);

    /// <summary>The seam this workplace works as a face, or null (D449).</summary>
    public Terrain? FaceOf(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return JobsCatalog.FaceOf(workplace.Kind);
    }

    /// <summary>The good a face of this seam gives up — stone for rock, iron for an iron seam.</summary>
    private static Goods GoodOfTheFace(Terrain face) =>
        TerrainRules.Yields(face)
        ?? throw new InvalidOperationException($"{face} is worked as a face and yields nothing.");

    /// <summary>A face's seam in a word a sentence can hold — "rock", "iron".</summary>
    private string FaceWord(Terrain face) =>
        face == Terrain.Rock ? "rock" : GoodsCatalog.NameOf(GoodOfTheFace(face));

    /// <summary>The name of the building a trade works at — "quarry", "iron mine".</summary>
    private string BuildingNameFor(JobKind kind) =>
        JobsCatalog.WorksAt(kind) is BuildingKind building
            ? BuildingsCatalog.NameOf(building)
            : JobsCatalog.NameOf(kind);

    /// <summary>A trade's building with its article — "a quarry", "an iron mine".</summary>
    private string ABuildingFor(JobKind kind)
    {
        string name = BuildingNameFor(kind);
        return ("aeiou".Contains(name[0], StringComparison.Ordinal) ? "an " : "a ") + name;
    }

    /// <summary>Why the player may not mark this building yet — or null when they may (`quarry.md §3.3`).</summary>
    /// <remarks>
    /// <b>One rule in the sim, read by the view's build bar and by <see cref="Mark(BuildingKind, Point, Angle)"/></b>,
    /// so the button and the placement cannot disagree. The quarry waits on stone dug by hand
    /// (D434). ⚠️ The library and the town hall are still gated in the view (`Main.EarnedYet`) —
    /// moving them here is their own change, not this one's.
    /// </remarks>
    public string? WhyNotYet(BuildingKind kind) => kind switch
    {
        BuildingKind.Quarry when StoneEverDug < Config.QuarryUnlockStone =>
            $"Nobody knows how to cut a quarry yet — the village has dug {StoneEverDug} of the "
            + $"{Config.QuarryUnlockStone} stone by hand it takes to learn.",

        // ⭐ THE SMITHY IS A GIFT AFTER 50 IRON DUG (Joe, D395; `tools-and-the-smith.md §9.1`).
        BuildingKind.Smithy when IronEverDug < Config.SmithyUnlockIron =>
            $"The smith's craft has not come to the village yet — it has dug {IronEverDug} of the "
            + $"{Config.SmithyUnlockIron} iron by hand it takes.",

        // ⭐ THE MINE WAITS ON THE SMITH'S FIRST IRON TOOL (Joe, D449; `iron-mine.md §3.4`).
        // ⭐ THE MILL AND THE BAKERY ARE LEARNED TOGETHER, ON REAPED WHEAT (Joe, D523: *"the mill and bakery
        // should unlock together. it doesnt make sense to mill something … and then unlock the bakery"*).
        // ⭐ THE BREWERY AND THE TAVERN ARE LEARNED WITH BARLEY, AT THE FORAGER'S FIND (W3, Joe's call 2A, D834) — the latch,
        // never the counter, as the workshop's: it is what is hashed.
        // ⭐ THE GREAT LIBRARY IS LEARNED WHEN THE VILLAGE KNOWS EVERY TECHNIQUE THERE IS (W5, D922) — the latch, never the count.
        BuildingKind.GreatLibrary when !GreatLibraryLearned =>
            $"The great library waits until the village knows every technique there is — it knows {TechniquesKnown()} of "
            + $"{TechniquesCatalog.Count}.",

        BuildingKind.Brewery or BuildingKind.Tavern when !BarleyLearned =>
            "Nobody here brews yet — it comes with barley, once the foragers find it growing wild "
            + $"({FoodEverProducedOf(Goods.Produce)} of the {Config.BarleyUnlockForage} gathered).",

        BuildingKind.Mill or BuildingKind.Bakery when WheatEverReaped < Config.MillUnlockWheat =>
            $"Nobody here mills or bakes yet — the village has reaped {WheatEverReaped} of the "
            + $"{Config.MillUnlockWheat} wheat it takes to learn.",

        // ⭐ THE TAILOR'S SHOP IS LEARNED AT FIFTY LEATHER HANDLED (Joe, D659; `clothing.md §3.6`), the smithy's shape.
        BuildingKind.TailorShop when LeatherEverHeld < Config.TailorUnlockLeather =>
            $"Nobody here sews yet — the village has handled {LeatherEverHeld} of the "
            + $"{Config.TailorUnlockLeather} leather it takes to learn.",

        // ⭐ THE WORKSHOP IS LEARNED BY FELLING WOOD (Joe, D675–D676; `workshop-and-the-carpenter.md §4.1a`). ⚠️ The gate
        // reads the FLAG, set where the counter crosses (`Felled`), never the counter — the flag is what is hashed; the
        // sentence reads the counter and the knob so the player can see how far.
        // ⭐ THE SCHOOL IS LEARNED ONCE A LIBRARY STANDS (Joe, D754 call 1; `school-and-education.md §11.3`). The flag is
        // the gate, set where a library is raised; no library-in-catchment rule (`tech-tree.md §7e`, withdrawn).
        BuildingKind.School when !SchoolLearned =>
            "Nobody here teaches yet — a school comes once the village has a library.",

        // ⭐ THE MARKET STALL IS LEARNED BY THE LONG WALK (W14, `market-stand.md §5.4`, D839, D852) — the latch, never the count.
        BuildingKind.MarketStall when !MarketStallLearned => WhyNoStallYet(),

        BuildingKind.Workshop when !WorkshopLearned =>
            $"Nobody here builds carts yet — the village has felled {LogsEverFelled} of the "
            + $"{Config.WorkshopUnlockLogs} logs it takes to learn.",

        BuildingKind.Mine when IronToolsEverForged < Config.MineUnlockIronTools =>
            "Nobody knows how to sink a mine yet — the smith has not worked iron. Set a smithy to "
            + $"forge iron tools ({IronToolsEverForged} of {Config.MineUnlockIronTools} forged).",

        // ⭐ TRADE AND THE HERD WAIT FOR THE TOWN HALL (Joe, D587 call 1: *"once the Town Hall is built"*; D590). The
        // hall raised, not owed: a village that has not placed it is not yet a recognised settlement.
        BuildingKind.Barn or BuildingKind.TradingPost when TownHall is null =>
            "Strangers do not trade with a homestead — the village needs its town hall standing first.",

        // ⭐ THE HOUSES (`house-tiers.md §4.4`, D721): the family tree, both rungs — read off the latches, never the counters.
        BuildingKind.Cottage or BuildingKind.Manor => WhyNoHouseYet(kind),

        // ⭐ THE CEMETERIES (W4, `cemetery.md §5.1`; D395, Joe's): learned at the village's first death — a leaver is not one.
        _ when BuildingsCatalog[kind]?.Graves > 0 => DeathsEver == 0 ? NobodyHasDiedYet : null,

        // ⭐ THE HERBALIST'S HUT IS LEARNED AT THE FIRST ILLNESS (W6 piece 2, `health.md §6.3`; Joe's call 5).
        BuildingKind.HerbalistsHut when FirstIllnessTick is null => FoundersHealerId != 0 ? TheChestWillDo : NobodyHasBeenIllYet,

        // ⭐ THE INFIRMARY IS LEARNED AT THE FIRST OUTBREAK (W6 piece 3, `health.md §7.2`; Joe's call 2, D983).
        BuildingKind.Infirmary when FirstOutbreakTick is null => NoOutbreakYet,

        // ⭐ THE ROADS (W9, `paving.md §4.5`; Joe, A336): gravel while a quarry stands, cobbles while a master builder lives.
        BuildingKind.GravelRoad or BuildingKind.CobbledRoad => WhyNoRoadYet(kind),

        // ⭐ THE BRIDGES (D546): wood by the village's size, stone by the crossings walked.
        _ => WhyNoBridgeYet(kind),
    };

    /// <summary>
    /// Whether the village has been shown the tech-tree map — set by the first building it learns
    /// by doing with its hands (Joe, D440; `tech-tree-map.md §3.5`). Hashed sparsely.
    /// </summary>
    public bool ShownTheTechTree { get; internal set; }

    /// <summary>
    /// ⭐ A building learned by doing stops the village (D442) — and the first such moment introduces
    /// the tech-tree map (D440). The library and the town hall raise their own moments and never
    /// come through here, so they never introduce it (Joe).
    /// </summary>
    private void LearnedByDoing(string title, string body, MomentMark mark = MomentMark.None)
    {
        if (!ShownTheTechTree)
        {
            ShownTheTechTree = true;
            // The player's word is Lore (D815, Joe's play note 6); the flag and the code keep "tech tree".
            body += " It is the first thing this village has learned by doing — Lore shows what "
                + "else it may, and what each will take.";
        }

        RaiseMoment(title, body, marks: mark == MomentMark.None ? null : new[] { mark });
    }

    /// <summary>Whether the player may mark this building — see <see cref="WhyNotYet"/>.</summary>
    public bool IsUnlocked(BuildingKind kind) => WhyNotYet(kind) is null;

    /// <summary>
    /// Whether the village knows this good exists — what the view may list in a store, the stock
    /// limits and the bar (`professions.md §3.0`, D502, Joe: <i>"iron tools are unlocked later, and
    /// shouldn't be storable … yet"</i>).
    /// </summary>
    /// <remarks>
    /// A forged good is unknown until the smithy is, because nothing else makes it — except the tool
    /// the founders' cart carries, which the village holds from the first day. Read off the goods
    /// rows and <see cref="IsUnlocked"/>, so a modded forged good hides with no line here. ⭐ And a
    /// good only a mill or an oven makes — flour, bread — is unknown until that building is (D522).
    /// </remarks>
    public bool KnowsOf(Goods goods) => KnowsOf(goods, IsUnlocked);

    /// <summary>
    /// <see cref="KnowsOf(Goods)"/> with the gates given — the view passes the flags its build bar
    /// latched from <see cref="IsUnlocked"/>, so the bar and its lists cannot disagree.
    /// </summary>
    /// <remarks>
    /// <paramref name="cropKnown"/> answers for a crop's good the way <paramref name="known"/> does for a building's — the
    /// view passes its own latched flag, so its lists cannot disagree with it; null asks the sim (<see cref="WhyCannotGrow"/>).
    /// </remarks>
    public bool KnowsOf(Goods goods, Func<BuildingKind, bool> known, Func<int, bool>? cropKnown = null)
    {
        ArgumentNullException.ThrowIfNull(known);
        if ((int)goods < 0 || (int)goods >= GoodsCatalog.Count)
        {
            return true;
        }

        if (GoodsCatalog[goods].ForgedFrom.Count > 0)
        {
            return known(BuildingKind.Smithy) || (goods == Goods.Tools && Config.CartTools > 0);
        }

        // ⭐ WOOL AND THE WOOL COAT WAIT ON THE FIRST SHEEP (W10, call 8; W6's lesson, D990): nowhere — no store's row, no limit,
        // no list — until a flock is kept, a fleece has been held, or a boat has brought either.
        if (WaitsOnTheFirstSheep(goods))
        {
            return WoolIsKnown();
        }

        // A batch trade's good waits on the building that makes it — every batch row (W1), the mill's, the oven's, the
        // tailor's, the carpenter's and a modder's. ⭐ And a good kept at a hut (W6 piece 2) waits on that hut, its input too:
        // the herbalist's herbs as well as the remedy.
        foreach (BatchRow row in Batches.Rows)
        {
            if (row.KeptAtTheHut && row.Input == goods && JobsCatalog.WorksAt(row.Trade) is BuildingKind gatheredAt)
            {
                return known(gatheredAt);
            }

            // The row's own recipe (W10): the tailor's coat choice is not what a village knows of — wool and the wool coat are
            // hidden by their own rule.
            if (BatchFrom(row, choose: false) is Batch batch && batch.Output == goods
                && JobsCatalog.WorksAt(row.Trade) is BuildingKind maker)
            {
                return known(maker);
            }
        }

        // ⭐ A good only a barn keeps waits on the barn (D590): hay, which nothing else may hold. By its row, so a
        // modder's silage stored by barns alone waits too.
        if (GoodsCatalog[goods].StoredBy is [StoreKind.Barn])
        {
            return known(BuildingKind.Barn);
        }

        // ⭐ A good only a crop yields waits on the crop (W7, D825): barley is unknown until a forager finds it, so no store,
        // limit or market sets room aside for it first — its 1,000 at every market would have taken an eighth of the room
        // from the founding. Asked of the rows: known once any crop that yields it may be sown; a good no crop yields is not
        // a crop's to hide.
        bool aCropYieldsIt = false;
        for (int id = 1; id < Crops.Count; id++)
        {
            if (Crops[id] is CropRow crop && crop.Yields == goods)
            {
                aCropYieldsIt = true;
                if (cropKnown?.Invoke(id) ?? WhyCannotGrow(id) is null)
                {
                    return true;
                }
            }
        }

        return !aCropYieldsIt;
    }

    /// <summary>
    /// The face a quarrier or miner walks to next: the cheapest tile of its seam on the workplace's
    /// own ground, or null (`quarry.md §3.5`, `iron-mine.md §3.2`).
    /// </summary>
    /// <remarks>
    /// The <see cref="NextGroundToWork"/> shape — the building's own tiles from the owner index,
    /// never a scan of the valley; lowest travel cost; map order breaks ties; never an
    /// <c>Rng</c> draw.
    /// </remarks>
    public GridPos? NextFace(Workplace workplace, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (FaceOf(workplace) is not Terrain face)
        {
            return null;
        }

        GridPos? best = null;
        int cheapest = int.MaxValue;
        IReadOnlyList<int> ground = Zones.WorkGroundOf(workplace.Id);
        for (int i = 0; i < ground.Count; i++)
        {
            GridPos at = Zones.PositionOf(ground[i]);
            if (Map.TerrainAt(at) != face)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost != TravelCostField.Unreachable && cost < cheapest)
            {
                cheapest = cost;
                best = at;
            }
        }

        return best;
    }

    /// <summary>
    /// Why a quarry or a mine is not working its face, in a sentence the player can act on — or
    /// null when it can. <b>One copy</b>, read by the hand before the walk and after every dig, and
    /// by the card (D76's lesson).
    /// </summary>
    public string? WhyTheFaceIsIdle(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (FaceOf(workplace) is not Terrain face)
        {
            return null;
        }

        Goods good = GoodOfTheFace(face);
        if (LimitIsMet(good))
        {
            return $"Nothing to dig — you asked the village to keep {StockLimits.For(good)} "
                + $"{GoodsCatalog.NameOf(good)} and it has {HeldAgainstItsLimit(good)} stored.";
        }

        if (Zones.WorkGroundTiles(workplace.Id) == 0)
        {
            return $"No {FaceWord(face)} painted for it — give it ground on "
                + $"{GoodsCatalog.SourceNameOf(good)}.";
        }

        return null;
    }

    /// <summary>The ground a tile is, in a word a sentence can hold.</summary>
    /// <summary>
    /// Why this building may not stand here for want of its ground nearby — or null when a tile of it the village can
    /// walk to lies within the rule's reach (D540).
    /// </summary>
    private string? WhyNotNearItsGround(BuildingKind kind, IReadOnlyList<GridPos> footprint, NearRule near, GridPos village, Footprint? itself = null)
    {
        bool cutOff = false;
        Workplace? heldBy = null;
        bool claims = BuildingsCatalog.EmployedBy(kind) is JobKind faceTrade && JobsCatalog.FaceOf(faceTrade) is not null;

        // ⭐ WITHIN REACH OF THE BUILDING'S NEAREST TILE (D701), not of its anchor tile alone — the same tiles the claim reads
        // (`SeamToClaim`), so a quarry allowed here always has a seam to claim. Rings of increasing distance, so the scan past
        // the reach below reports the nearest.
        foreach ((GridPos at, int distance) in TilesWithinReachOf(footprint, near.Tiles + NearestSeamTold))
        {
            if (!Map.Contains(at) || Map.TerrainAt(at) != near.Terrain)
            {
                continue;
            }

            if (distance > near.Tiles)
            {
                // Out of reach: the sentence below names how far the nearest reachable seam nobody holds is (D701), so the
                // player can tell a seam two tiles too far from no seam at all. Nothing else is read out here.
                if (TravelCost.CanReach(village, at) && (!claims || HolderOfTheSeam(SeamPatchOf(at)) is null))
                {
                    string groundOff = Describe(near.Terrain);
                    string nameOff = BuildingsCatalog[kind]!.Name;
                    string anOff = "aeiou".Contains(nameOff[0], StringComparison.Ordinal) ? "An" : "A";
                    return heldBy is not null || cutOff
                        ? NotNearSentence(kind, near, heldBy, cutOff)
                        : $"{anOff} {nameOff} has to stand near {groundOff}, and there is none within {near.Tiles} tiles of there — "
                            + $"the nearest is {distance} tiles off.";
                }

                continue;
            }

            if (TravelCost.CanReach(village, at))
            {
                // ⭐ A SEAM OF ITS OWN (D613): a quarry or a mine claims the seam it stands by, so one another building
                // holds is no ground for a new one. ⚠️ Not asked of a move — the building's own seam is its own.
                if (claims && HolderOfTheSeam(SeamPatchOf(at)) is Workplace holder && holder.Footprint != itself)
                {
                    heldBy ??= holder;
                    continue;
                }

                return null;
            }

            cutOff = true;
        }

        return NotNearSentence(kind, near, heldBy, cutOff);
    }

    /// <summary>How far past the reach the refusal looks for the nearest seam to name (D701) — rings, never the whole map.</summary>
    private const int NearestSeamTold = 4;

    /// <summary>The refusal when nothing within reach will do: held by another, cut off, or none at all (`seam-reach.md §3`).</summary>
    private string NotNearSentence(BuildingKind kind, NearRule near, Workplace? heldBy, bool cutOff)
    {
        string ground = Describe(near.Terrain);
        string named = BuildingsCatalog[kind]!.Name;
        if (heldBy is not null)
        {
            string an = "aeiou".Contains(named[0], StringComparison.Ordinal) ? "an" : "a";
            return $"The {WithoutArticle(ground)} there is {heldBy.Name}'s — {an} {named} needs a seam of its own.";
        }

        if (cutOff && BuildingsCatalog.EmployedBy(kind) is JobKind trade)
        {
            return CutOff(WithoutArticle(ground), JobsCatalog.PluralOf(trade));
        }

        string name = BuildingsCatalog[kind]!.Name;
        string a = "aeiou".Contains(name[0], StringComparison.Ordinal) ? "An" : "A";
        return $"{a} {name} has to stand near {ground}, and there is none within {near.Tiles} tiles of there.";
    }

    /// <summary>The sentence for ground in reach that nobody can walk to (D540, D110).</summary>
    private static string CutOff(string ground, string workers) =>
        $"The {ground} there is cut off — across the water or walled in — and the {workers} could not reach it.";

    /// <summary><c>"an iron seam"</c> → <c>"iron seam"</c>, for a sentence that brings its own article.</summary>
    private static string WithoutArticle(string ground) =>
        ground.StartsWith("an ", StringComparison.Ordinal) ? ground[3..]
        : ground.StartsWith("a ", StringComparison.Ordinal) ? ground[2..]
        : ground;

    private static string Describe(Terrain terrain) => terrain switch
    {
        Terrain.Grass => "grass",
        Terrain.Forest => "woodland",
        Terrain.Rock => "rock",
        Terrain.IronDeposit => "an iron seam",
        Terrain.Sapling => "a young tree",
        Terrain.Field or Terrain.Sown or Terrain.Ripe => "a field",
        _ => terrain.ToString().ToLowerInvariant(),
    };

    // ---------------------------------------------------------------
    //  The mill and the oven (D522, `specs/food-chain.md §4–§5`)
    // ---------------------------------------------------------------

    /// <summary>
    /// One stint's recipe at a batch trade's hut — what goes in, what comes out, how long, how many, and what the hut
    /// burns when it is lit. Null for any trade that is not a batch trade.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>One shape for every batch trade</b>, so the walk, the batch, the put-away and every reason it stands still are
    /// written once (`food-chain.md §4`) — <b>and since W1 read off the trade's row</b> (`batch-trade.md §3`), so a new
    /// batch trade is a row. The smith keeps its own path: a forge's recipe is its tool's row and its card chooses the tool.
    /// </remarks>
    public Batch? BatchFor(JobKind trade) => Batches.For(trade) is BatchRow row ? BatchFrom(row) : null;

    /// <summary>
    /// ⭐ One hut's batch (D1057): <see cref="BatchFor"/>, but a tailor's shop sews the coat ITS card is set to, so two shops can
    /// sew two coats. Every reader that knows the hut — the walk, the stint, the waits, the card — asks this.
    /// </summary>
    public Batch? BatchAt(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        if (Batches.For(hut.Kind) is not BatchRow row)
        {
            return null;
        }

        return row.FromTheProduct || BatchFrom(row, choose: false) is not Batch own ? BatchFrom(row) : CoatBatchAt(hut, row, own);
    }

    /// <summary>
    /// A row's batch. ⭐ A row whose recipe is the product's (the carpenter, D678, `workshop-and-the-carpenter.md §4.3`)
    /// reads what the trade's first standing hut is set to make, and that good's <c>made_from</c> — one line today (the
    /// <see cref="Batch"/> has one input) — as the smith reads its tool's <c>forged_from</c> (D446). With one product in
    /// the game every workshop's is the handcart, and the batch is asked of the trade, not the building.
    /// </summary>
    /// <remarks>
    /// ⭐ A row whose output is a coat reads the coat its trade's first standing shop is set to (D1057, <see cref="BatchAt"/> for a
    /// given shop) — unless <paramref name="choose"/> is false, which asks for the row's own recipe.
    /// </remarks>
    private Batch? BatchFrom(BatchRow row, bool choose = true)
    {
        if (!row.FromTheProduct)
        {
            var own = new Batch(
                row.Trade, row.Input, row.InputPerBatch, row.Output, row.OutputPerBatch,
                row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, row.Output));
            if (choose)
            {
                for (int i = 0; i < Workplaces.Count; i++)
                {
                    if (Workplaces[i] is { IsSite: false } shop && shop.Kind == row.Trade)
                    {
                        return CoatBatchAt(shop, row, own);
                    }
                }
            }

            return own;
        }

        Goods made = Workplace.DefaultMakeGood;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { IsSite: false } hut && hut.Kind == row.Trade)
            {
                made = hut.MakeGood;
                break;
            }
        }

        if ((int)made < 0 || (int)made >= GoodsCatalog.Count || GoodsCatalog[made].MadeFrom is not { Count: > 0 } recipe)
        {
            return null;
        }

        return new Batch(
            row.Trade, recipe[0].Goods, recipe[0].Amount, made, row.OutputPerBatch,
            row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, made));
    }

    /// <summary>
    /// A batch trade's words for the card and the log, its product put in (W1) — what <see cref="Villager.BatchWords"/>
    /// holds. The product is the trade's batch's output: the first standing workshop's, or the row's.
    /// </summary>
    internal BatchWords WordsFor(JobKind trade, Workplace? hut = null)
    {
        BatchRow row = Batches.For(trade) ?? throw new ArgumentOutOfRangeException(nameof(trade), trade, "not a batch trade");
        Goods made = (hut is null ? BatchFor(trade) : BatchAt(hut))?.Output ?? row.Output;
        return new BatchWords(Worded(row.WalkTo, made), Worded(row.Working, made), row.StintWord, Worded(row.FirstBatch, made));
    }

    /// <summary>Put a villager on a batch trade — whose batch it is and its words, together (W1, D792).</summary>
    internal void SetBatchOf(Villager villager, JobKind trade, Workplace? hut = null) => villager.SetBatch(trade, WordsFor(trade, hut));

    /// <summary>
    /// A batch row's words with its good put in: <c>{products}</c> the good's name, <c>{product}</c> one of it — so the
    /// workshop says what it makes rather than the word <em>"handcarts"</em> (`batch-trade.md §4`).
    /// </summary>
    internal string Worded(string text, Goods made) =>
        text.Contains('{', StringComparison.Ordinal)
            ? text.Replace("{products}", GoodsCatalog.NameOf(made), StringComparison.Ordinal)
                .Replace("{product}", Singular(GoodsCatalog.NameOf(made)), StringComparison.Ordinal)
            : text;

    /// <summary>"handcarts" → "handcart", "planks" → "plank" — a good's row names the plural, the batch speaks of one.</summary>
    private static string Singular(string plural) =>
        plural.EndsWith('s') && plural.Length > 1 ? plural[..^1] : plural;

    /// <summary>Why the mill's stones are still, in a sentence naming the store — or null when it can grind.</summary>
    public string? WhyTheMillIsStill(Workplace mill) => WhyTheBatchWaits(mill);

    /// <summary>Why the oven is cold, in a sentence naming the store — or null when it can bake.</summary>
    public string? WhyTheOvenIsCold(Workplace bakery) => WhyTheBatchWaits(bakery);

    /// <summary>
    /// Why a mill or an oven is not running — or null when it can (`food-chain.md §5`).
    /// </summary>
    /// <remarks>
    /// <b>One copy, read by the worker before the walk and after every batch, and by the card</b> — so
    /// a stint ends for exactly the reasons it would not have started (the forge's rule). In the order
    /// they are cheapest to say: the player's limit, the village's hunger (the mill), what the ovens
    /// will use (the mill, with no limit set), the winter's firewood (the oven), the input.
    /// </remarks>
    public string? WhyTheBatchWaits(Workplace at)
    {
        ArgumentNullException.ThrowIfNull(at);
        if (BatchAt(at) is not Batch batch)
        {
            return null;
        }

        string nothing = $"Nothing to {batch.Verb}";
        if (LimitIsMet(batch.Output))
        {
            return $"{nothing} — you asked the village to keep {StockLimits.For(batch.Output)} "
                + $"{GoodsCatalog.NameOf(batch.Output)} and it has {HeldAgainstItsLimit(batch.Output)} stored.";
        }

        // ⭐ A shop set to the warmer coat (D1057) stops when every grown villager has one, or one on the shelf.
        if (NobodyWantsTheWarmCoat(batch) is string nobody)
        {
            return nobody;
        }

        // ⭐ KEPT AT THE HUT (W6 piece 2): the herbs on the hut's own shelf, never a store's.
        if (Batches.For(at.Kind) is { KeptAtTheHut: true })
        {
            return at.Store[batch.Input] >= batch.InputPerBatch
                ? null
                : $"{nothing} — {at.Name} holds {at.Store[batch.Input]} {GoodsCatalog.NameOf(batch.Input)}, and {batch.OneOf} takes "
                    + $"{batch.InputPerBatch}.";
        }

        // ⭐ THE ROW'S OWN STOP (`batch-trade.md §3`, W1) — each a named demand rule, read in the order they always were.
        BatchStop stop = Batches.For(at.Kind)!.Stop;

        // ⛔ FLOUR IS NOT FOOD (§5 rule 1). Grinding the last of the wheat in a hungry spring turns a meal into a sack nobody
        // can eat until a baker gets to it.
        if ((stop & BatchStop.FedFirst) != 0 && LabourQuota.VillageIsShortOfFood(this))
        {
            return $"{nothing} — the village needs its grain to eat.";
        }

        // With no limit of the player's, the stones turn for what the ovens will bake, and no more: flour that sits is wheat
        // nobody can eat.
        if ((stop & BatchStop.OvensSupplied) != 0 && StockLimits.For(batch.Output) is null
            && HeldAgainstItsLimit(batch.Output) >= LabourQuota.FlourWantedForTheOvens(this))
        {
            return $"{nothing} — the ovens have flour enough ({HeldAgainstItsLimit(batch.Output)} stored).";
        }

        // ⭐ THE TAILOR, WITH NO LIMIT OF THE PLAYER'S, SEWS TOWARD WHAT THE SHELVES SHOULD HOLD (`clothing.md §3.5`, D659):
        // a coat for every adult without one and a year's wear beside them — the derived default under the ceiling
        // (D62), the mill's rule for flour one good over. A set limit is the ceiling, read above.
        // W10: every coat counts toward it, of either kind — the want is the village's, not the cloth's.
        if ((stop & BatchStop.EveryoneClothed) != 0 && StockLimits.For(batch.Output) is null
            && CoatsHeld() >= LabourQuota.ClothingWanted(this))
        {
            return $"{nothing} — every adult has a coat, and the shelves hold a year's wear "
                + $"({CoatsHeld()} stored).";
        }

        // ⭐ THE CARPENTER, WITH NO LIMIT OF THE PLAYER'S, MAKES ONE A HOUSEHOLD AND A SPARE (`workshop-and-the-carpenter.md
        // §4.4`, D678): the tailor's rule one good over. ⚠️ Read where the work is decided, never per tick: a count over the
        // households list. The spare is `LabourQuota.HandcartSpare`, so the stop and the hiring cannot disagree.
        if ((stop & BatchStop.EveryHouseholdCarted) != 0 && StockLimits.For(batch.Output) is null
            && HeldAgainstItsLimit(batch.Output) >= LabourQuota.HandcartsWanted(this) + LabourQuota.HandcartSpare)
        {
            return $"{nothing} — every household has a handcart, and the shelves hold one for the next "
                + $"({HeldAgainstItsLimit(batch.Output)} stored).";
        }

        // ⛔ The oven never takes firewood the homes still want (§5 rule 2, the forge's rule).
        if (batch.Firing > 0 && LabourQuota.FirewoodShortfall(this) > 0)
        {
            return $"{nothing} — the village needs its firewood for the winter.";
        }

        if (StoreForTheBatch(at.Tile, batch) is null)
        {
            string firing = batch.Firing > 0
                ? $" and the {batch.Firing} {GoodsCatalog.NameOf(Goods.Firewood)} to light the oven"
                : string.Empty;
            return $"{nothing} — no store within reach of {at.Name} has the {batch.InputPerBatch} "
                + $"{GoodsCatalog.NameOf(batch.Input)}{firing} {batch.OneOf} takes.";
        }

        return null;
    }

    /// <summary>
    /// The nearest store holding one batch's input — and, for the oven, the firewood to light it — never
    /// the market, whose counter is the households' shop (`storage-and-distribution.md §14.9`).
    /// </summary>
    /// <remarks>
    /// The forge's question, one recipe over: a bake that found its flour in one store and its firewood
    /// in another would be two walks the stint does not price.
    /// </remarks>
    public StoreBuilding? StoreForTheBatch(GridPos from, Batch batch) =>
        NearestStoreAccepting(
            from,
            batch.Input,
            store => HoldsABatchOf(store, batch) && store.Store[Goods.Firewood] >= batch.Firing);

    /// <summary>
    /// The nearest store holding one batch's <b>input</b>, firewood aside — the half of <see cref="StoreForTheBatch"/> that
    /// <see cref="AStandingShopIsShortOf"/> asks, so the shop's fetch and the carriers' "is it short?" are one question (D713).
    /// </summary>
    public StoreBuilding? StoreHoldingABatchOf(GridPos from, Batch batch) =>
        NearestStoreAccepting(from, batch.Input, store => HoldsABatchOf(store, batch));

    private static bool HoldsABatchOf(StoreBuilding store, Batch batch) =>
        store.Kind != StoreKind.Market && store.Store[batch.Input] >= batch.InputPerBatch;

    /// <summary>
    /// Where a batch's output goes: the store it came from if that takes it, else the nearest store
    /// that takes it with room — a granary first for food, because the birth gate reads granaries —
    /// and ⛔ never the market (only a trader stocks the counter, D358). Null when nothing has room.
    /// </summary>
    public StoreBuilding? StoreForTheOutput(GridPos from, Goods made, StoreBuilding? source)
    {
        if (source is not null && source.Kind != StoreKind.Market && source.Accepts(made) && source.HasRoomFor(made))
        {
            return source;
        }

        if (GoodsCatalog.Edible(made)
            && NearestStore(from, StoreKind.Granary, store => store.Accepts(made) && store.HasRoomFor(made)) is StoreBuilding granary)
        {
            return granary;
        }

        return NearestStoreAccepting(from, made, store => store.Kind != StoreKind.Market && store.HasRoomFor(made));
    }

    /// <summary>A batch has come out of a mill or an oven — counted where it is made (D522); <paramref name="shelf"/> is where it went, for the first cart's line (D678).</summary>
    internal void Batched(Goods made, int amount, StoreBuilding? shelf = null)
    {
        if (made == Goods.Flour)
        {
            FlourEverGround += amount;
        }
        else if (made == Goods.Bread)
        {
            BreadEverBaked += amount;
            RecordFoodProduced(Goods.Bread, amount);
        }
        else if (made == Goods.Clothing)
        {
            CoatsEverSewn += amount;
        }
        else if (made == Goods.Handcart)
        {
            // ⭐ The story's line, once (D8/D9; `workshop-and-the-carpenter.md §6`): the first cart, and where it stands.
            // Nothing per cart — the audit trail at DEBUG has every one.
            if (HandcartsEverMade == 0 && Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "village", shelf is null
                    ? $"The first handcart is made, and waits on the ground by the workshop for a store to take it — {Clock}."
                    : $"The first handcart stands in {shelf.Name} — {Clock}.");
            }

            HandcartsEverMade += amount;
        }
    }

    /// <summary>Handcarts ever made at a workshop — a statistic, not hashed, as <see cref="CoatsEverSewn"/> (D678).</summary>
    public int HandcartsEverMade { get; internal set; }

    /// <summary>
    /// Whether the village has learned the workshop (D678, `workshop-and-the-carpenter.md §4.1a`) — set in
    /// <see cref="Felled"/> when <see cref="LogsEverFelled"/> crosses <c>workshop_unlock_logs</c>; what
    /// <see cref="WhyNotYet"/> reads for the workshop.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, and hashed sparsely</b> (a tag byte when true, <see cref="ShownTheTechTree"/>'s shape): it decides what
    /// the player may build. The counter beside it stays a statistic — the flag is set from it where it moves, and the
    /// flag is the state (D676). Saved as <c>workshop_learned</c>. Joe's call (D675): *"a larger number than anything else
    /// we currently have in-game"* — 2,500 (D676), then 1,500 once he had played it (D682: *"it took me too long"*).
    /// </remarks>
    public bool WorkshopLearned { get; internal set; }

    /// <summary>
    /// ⭐ Whether the village has learned barley — <b>a forager's find</b> (W7, Joe, D824: *"Yes, the forager's find"*;
    /// `barley.md §9.1`): set where the forage count crosses <c>barley_unlock_forage</c> (<see cref="Foraged"/>), read by
    /// <see cref="WhyCannotGrow"/> and the <c>barley</c> node in Lore.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, hashed sparsely</b> (a tag byte when true) — <see cref="WorkshopLearned"/>'s shape exactly (D676): it
    /// decides what a farm may sow. The count beneath it is <see cref="FoodEverProducedOf"/> for produce, a statistic
    /// that every save already carries — so a save from before barley learns it at its next gather if it is past the gate.
    /// Saved as <c>barley_learned</c>; a save without the key reads false.
    /// </remarks>
    public bool BarleyLearned { get; internal set; }

    /// <summary>
    /// A forager has brought <paramref name="amount"/> forage home — counted in the food ledger, and barley learned when
    /// the produce ever gathered crosses <c>barley_unlock_forage</c> (D824): a stop like the workshop's, no gift.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The one door a forager's load comes through</b>, and the latch is set here and only here — checked where the
    /// counter moves, never per tick (CLAUDE.md's rule).
    /// </remarks>
    internal void Foraged(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        RecordFoodProduced(Goods.Produce, amount);
        int gathered = FoodEverProducedOf(Goods.Produce);
        if (!BarleyLearned && gathered >= Config.BarleyUnlockForage)
        {
            BarleyLearned = true;

            // The crop the find unlocks is the node's (data), so the moment names what the data says was found.
            string found = CropFoundWild() ?? "barley";
            LearnedByDoing(
                $"A forager found wild {found}",
                $"The village's foragers have gathered {gathered} from the wild, and one of them has come home with an armful "
                + $"of wild {found}. {WhatTheFindMeansHere(found)} {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// ⭐ The find's sentence, by what the village has (Joe, 2026-11-21: <i>"if the player has not already built a farm …
    /// reference that … now you can build a farm, plant barley … if the player already has a farm built … the villagers are
    /// excited for you to plant it at a farm"</i>). A farm marked but not yet raised counts as one: the player has chosen
    /// where the fields go, and "build a farm" would tell them to do what they have done.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>And the brewing clause (W3, `tavern.md §5.5`, D834)</b> — Joe's D826 words, <i>"plant barley, and brew beer"</i> —
    /// said only when the brewery is learned with the find (his call 2A), read off the brewery's gate, so the moment never
    /// promises a building the village cannot yet place (legibility, §1.1: no moment sends the player looking for a building that is not there).
    /// </remarks>
    private string WhatTheFindMeansHere(string found)
    {
        string brew = IsUnlocked(BuildingKind.Brewery)
            ? $" And {found} brews: build a brewery to make ale of it, and a tavern to drink it in."
            : string.Empty;

        Workplace? only = null;
        int farms = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Farmer)
            {
                farms++;
                only ??= Workplaces[i];
            }
        }

        if (farms == 0)
        {
            return $"The villagers are excited: build a farm, and it can sow {found} as well as wheat — choose it on the "
                + $"farm's card, and it goes in the ground the next spring.{brew}";
        }

        string where = farms == 1 ? only!.Name : "the village's farms";
        return $"The villagers are excited to see it sown at {where} — choose {found} on a farm's card, and it goes in the "
            + $"ground the next spring.{brew}";
    }

    /// <summary>The name of the crop the forager's find unlocks — the first <c>ForageGathered</c> node's — or null.</summary>
    private string? CropFoundWild()
    {
        IReadOnlyList<TechNodeRow> nodes = Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Condition == TechCondition.ForageGathered && nodes[i].UnlocksCrop is int crop && Crops[crop] is CropRow row)
            {
                return row.Name;
            }
        }

        return null;
    }

    /// <summary>
    /// Why a farm may not be set to sow this crop — or null when it may (W7, `barley.md §4`). One sentence, read by the
    /// card and by <see cref="SetGrows"/>.
    /// </summary>
    public string? WhyCannotGrow(int cropId)
    {
        if (Crops[cropId] is not CropRow crop)
        {
            return "A farm grows only a crop the village knows of.";
        }

        // ⭐ A CROP A NODE UNLOCKS WAITS FOR THE NODE (W7, `barley.md §9.1`) — barley's is a forager's find (D824), and the
        // sentence reads the counter and the knob so the player can see how far. Data, not a name: a modder's oats behind a
        // node of their own wait the same way, and a crop no node names is sown from the founding, as wheat is.
        IReadOnlyList<TechNodeRow> nodes = Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].UnlocksCrop != cropId || TechTree.StateOf(this, nodes[i]).State == TechState.Known)
            {
                continue;
            }

            return nodes[i].Condition == TechCondition.ForageGathered
                ? $"Nobody here has sown {crop.Name} yet — a forager may find it growing wild once the village has "
                  + $"gathered {Config.BarleyUnlockForage} from the wild ({FoodEverProducedOf(Goods.Produce)} so far)."
                : $"Nobody here has sown {crop.Name} yet — Lore shows what it will take ({nodes[i].Name}).";
        }

        return null;
    }

    /// <summary>
    /// ⭐ Set what a farm sows from its next sowing (W7, `barley.md §4`; Joe, call 3, D823) — the workshop's
    /// <see cref="SetMakeGood"/> a third time. Refuses a building that is not a farm and a crop the village cannot sow.
    /// </summary>
    public PlacementVerdict SetGrows(Workplace farm, int cropId)
    {
        ArgumentNullException.ThrowIfNull(farm);

        if (farm.Kind != JobKind.Farmer)
        {
            return PlacementVerdict.No($"{farm.Name} is not a farm; nothing is sown there.");
        }

        if (WhyCannotGrow(cropId) is string why)
        {
            return PlacementVerdict.No(why);
        }

        if (farm.Grows != cropId)
        {
            farm.Grows = cropId;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{farm.Name} is set to sow {Crops[cropId]!.Name} from its next spring — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>The good a farm's choice of crop yields (W7) — what its limit is read against, and its sentences name.</summary>
    public Goods GoodGrownAt(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        return Crops.GoodOf((byte)farm.Grows);
    }

    /// <summary>
    /// Whether the village has learned the school (D754, `school-and-education.md §11.3` call 1) — <b>a latch, set where a
    /// library is raised</b> (<see cref="LearnTheSchool"/>) and kept if the library later comes down: what was learned is
    /// not unlearned by a building. Saved as <c>school_learned</c>; hashed only when set.
    /// </summary>
    public bool SchoolLearned { get; internal set; }

    /// <summary>A library stands: the school is learned, said once (D754).</summary>
    internal void LearnTheSchool()
    {
        if (SchoolLearned)
        {
            return;
        }

        SchoolLearned = true;
        Narrate(
            "With a library standing, somebody thinks to teach the young. Build a school, and each teacher there takes "
            + $"{Config.SchoolPlacesPerTeacher} of the village's {Config.SchoolStartingAge}- to {Config.SchoolLeavingAge - 1}-year-olds "
            + $"for the years before they work. {Clock.SeasonAndYear()}.",
            LogCategory.Discovery);
    }

    /// <summary>
    /// <paramref name="amount"/> logs have come off a tree — counted at the stump (D382), and the workshop learned when
    /// the count crosses <c>workshop_unlock_logs</c> (D678): a stop like the quarry's, paid for, no gift.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>Checked where the counter moves, never per tick</b> (CLAUDE.md's rule), and <b>the flag is set here and only
    /// here</b>, so a village loaded under a lowered knob learns at its next fell rather than at load — said in
    /// `workshop-and-the-carpenter.md §4.1a`. Both fell paths come through here: the forester's stint
    /// (`BehaviorSystem`) and the brush's clearing (<c>TakeFromTheGround</c>).
    /// </remarks>
    internal void Felled(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        LogsEverFelled += amount;
        if (!WorkshopLearned && LogsEverFelled >= Config.WorkshopUnlockLogs)
        {
            WorkshopLearned = true;
            LearnedByDoing(
                "The village learned the wheelwright's trade",
                $"The village has felled {LogsEverFelled} logs, and somebody has worked out how to true a wheel and hang "
                + "a bed on it. Build a workshop, and a carpenter there makes a household's handcart from the village's "
                + $"logs. {Clock.SeasonAndYear()}.");
        }
    }

    private string? SmithyIdleNote(Workplace smithy) =>
        WhyTheForgeIsCold(smithy) is string cold ? $"{smithy.Name}: {cold}" : null;

    /// <summary>
    /// Why the forge is not running, in a sentence naming the store — or null when it can run
    /// (D391, `tools-and-the-smith.md §3.7`).
    /// </summary>
    /// <remarks>
    /// <b>One copy, read by the smith before the walk and after every forge, and by the card</b>
    /// — so a stint ends for exactly the reasons it would not have started, and the card says
    /// the same thing (D76's lesson: two copies of a rule is how they come to disagree). The
    /// three reasons in the order they are cheapest to say: the player's limit, the winter's
    /// firewood, the input.
    /// </remarks>
    public string? WhyTheForgeIsCold(Workplace smithy)
    {
        ArgumentNullException.ThrowIfNull(smithy);

        // What the card says to forge (`tools-and-the-smith.md §9.3`) — its own limit and recipe.
        Goods tool = smithy.ForgeGood;
        GoodRow row = GoodsCatalog[tool];
        int held = HeldAgainstItsLimit(tool);
        if (LimitIsMet(tool))
        {
            return $"Nothing to forge — you asked the village to keep "
                + $"{StockLimits.For(tool)} {row.Name} and it has {held} stored.";
        }

        if (row.ForgedFrom.Count == 0)
        {
            return $"Nothing to forge — {row.Name} are not made at a forge.";
        }

        // ⛔ Only a recipe with fire in it asks after the winter's firewood (§3.7): a stone tool
        // takes none, so it never waits on the homes' woodpile.
        if (TakesFirewood(row) && LabourQuota.FirewoodShortfall(this) > 0)
        {
            // ⭐ And when it is the player's own limit that keeps the village short, the forge says so (D600) — the
            // smithy was the place Joe looked, and *"needs its firewood for the winter"* did not name his limit.
            return TheWinterOutgrewTheLimit() is string limitIsWhy
                ? $"Nothing to forge — the firewood limit is too low. {limitIsWhy} Raise it under Stock limits, or set the smithy to stone tools, which take no fire."
                : "Nothing to forge — the village needs its firewood for the winter.";
        }

        if (NearestStoreForTheForge(smithy.Tile, tool) is null)
        {
            return $"Nothing to forge — no store within reach of {smithy.Name} has the "
                + $"{DescribeRecipe(row.ForgedFrom)} a forge of {row.Name} takes.";
        }

        return null;
    }

    /// <summary>Whether one forge of this tool burns firewood.</summary>
    private static bool TakesFirewood(GoodRow row)
    {
        for (int i = 0; i < row.ForgedFrom.Count; i++)
        {
            if (row.ForgedFrom[i].Goods == Goods.Firewood)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><em>"4 iron and 4 firewood"</em> — a recipe in the village's words.</summary>
    private string DescribeRecipe(IReadOnlyList<MaterialCost> recipe)
    {
        var parts = new List<string>(recipe.Count);
        for (int i = 0; i < recipe.Count; i++)
        {
            parts.Add($"{recipe[i].Amount} {GoodsCatalog.NameOf(recipe[i].Goods)}");
        }

        return parts.Count <= 1
            ? string.Concat(parts)
            : string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " and " + parts[^1];
    }

    /// <summary>
    /// The nearest store holding everything one forge of this tool takes — the woodyard's question
    /// asked of the whole recipe at once, because a forge that found its iron in one store and its
    /// firewood in another would be two walks the stint does not price.
    /// </summary>
    /// <remarks>Null for a good with no recipe: nothing forges it.</remarks>
    public StoreBuilding? NearestStoreForTheForge(GridPos from, Goods tool)
    {
        IReadOnlyList<MaterialCost> recipe = GoodsCatalog[tool].ForgedFrom;
        if (recipe.Count == 0)
        {
            return null;
        }

        return NearestStoreAccepting(
            from,
            recipe[0].Goods,
            store =>
            {
                for (int i = 0; i < recipe.Count; i++)
                {
                    if (store.Store[recipe[i].Goods] < recipe[i].Amount)
                    {
                        return false;
                    }
                }

                return true;
            });
    }

    /// <summary>
    /// Set what a smithy forges (`tools-and-the-smith.md §9.3`) — refused, in a sentence, for
    /// anything that is not a smithy or a good no forge makes.
    /// </summary>
    public PlacementVerdict SetForgeGood(Workplace smithy, Goods tool)
    {
        ArgumentNullException.ThrowIfNull(smithy);

        if (smithy.Kind != JobKind.Smith)
        {
            return PlacementVerdict.No($"{smithy.Name} is not a smithy; nothing is forged there.");
        }

        // A recipe is what makes a good forgeable, and the config refuses one on anything that is not
        // a tool — so this one test refuses stone, leather and a tool nobody forges alike.
        if ((int)tool < 0 || (int)tool >= GoodsCatalog.Count || GoodsCatalog[tool] is not { } row
            || row.ForgedFrom.Count == 0)
        {
            return PlacementVerdict.No("A smithy forges tools, and only tools a forge can make.");
        }

        if (smithy.ForgeGood != tool)
        {
            smithy.ForgeGood = tool;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{smithy.Name} is set to forge {row.Name} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// Set what a workshop makes (`workshop-and-the-carpenter.md §4.3`, D678) — <see cref="SetForgeGood"/>'s twin: refused,
    /// in a sentence, for anything that is not a workshop or a good with no <c>made_from</c>.
    /// </summary>
    public PlacementVerdict SetMakeGood(Workplace workshop, Goods made)
    {
        ArgumentNullException.ThrowIfNull(workshop);

        // A hut whose recipe is the product's (the workshop, by its batch row — W1).
        if (Batches.For(workshop.Kind) is not { FromTheProduct: true })
        {
            return PlacementVerdict.No($"{workshop.Name} is not a workshop; nothing is made there.");
        }

        if ((int)made < 0 || (int)made >= GoodsCatalog.Count || GoodsCatalog[made] is not { } row
            || row.MadeFrom.Count == 0)
        {
            return PlacementVerdict.No("A workshop makes only what a carpenter has a recipe for.");
        }

        if (workshop.MakeGood != made)
        {
            workshop.MakeGood = made;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{workshop.Name} is set to make {row.Name} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    private string? ForagerIdleNote(Workplace hut)
    {
        // Winter is not a fault, and marking it would teach the player to ignore the marker.
        if (!SeasonRules.IsGatherable(Clock.Season))
        {
            return null;
        }

        return GatherYieldAt(hut) == 0
            ? $"{hut.Name} has no trees left in its ring, so a trip brings back nothing."
            : null;
    }

    /// <summary>
    /// Seats at forester's huts that still own ground with no tree on it — <b>the village's
    /// demand for planting</b>, as opposed to for timber.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>What a capped hut is wanted for (D146).</b> When a Logs limit is met the village
    /// stops wanting timber, and <c>LabourQuota</c> used to zero the foresters outright — which
    /// left <see cref="MayFell"/> sending nobody to bare ground, because the allocator had
    /// emptied the building. <b>A staffing number is a ceiling, not a summons</b>, so the
    /// demand has to say what the hands are <em>for</em>.
    /// </para>
    /// <para>
    /// <b>Derived, and it falls to zero by itself</b> (D16): once every painted tile is wooded
    /// again there is nothing to plant, this is zero, and the hands become laborers — which is
    /// Joe's ordering, <i>replant until the painted area is maxed out, then extra hands</i>,
    /// expressed as a quantity rather than as a rule.
    /// </para>
    /// <para>
    /// Counted in <see cref="Workplace.Places"/> rather than <c>Capacity</c>, so a hut the
    /// player has turned down does not ask for hands it would refuse.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Every seat the village has to gather from — <b>the ceiling on how many can feed it</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE QUOTA HAD NO IDEA THE SEATS COULD RUN OUT, AND CAPPING THE HUT AT TWO IS WHAT
    /// EXPOSED IT (D262).</b> <c>LabourQuota</c> took as many hands as it needed to feed everyone
    /// and left the rest to farm, cut timber and mind the market. **With seven seats a hut, "as
    /// many as it needs" was always seatable.** With two, the quota reserves five hands for a job
    /// that has room for two — and **the other three do nothing at all**, because they were spent
    /// from the pool before farming or timber was asked.
    /// </para>
    /// <para>
    /// <b>⛔ SO A VILLAGE SHORT OF FOOD FROZE ITS OWN WORKFORCE.</b> Measured before the fix:
    /// *"nobody was ever posted to the forester's hut"*, markets unstaffed, farms sowing with
    /// hands that had been booked for a hut they could not get into. **Hands the food work cannot
    /// use must go back to the pool**, or the cap is a labour bug wearing a design's clothes.
    /// </para>
    /// <para>
    /// ⚠️ <b>It bounds what is TAKEN, never what is WANTED.</b> <c>ForagersToFeedEveryone</c> stays
    /// the honest need, so the panel can still say *"the village wants five"* while only two can
    /// sit down — which is the sentence that tells the player to build another hut.
    /// </para>
    /// <para>
    /// ⛔ <b>COUNTED IN <see cref="Workplace.Places"/>, NOT <c>Capacity</c>, and the first cut of
    /// this method got it wrong.</b> `Places` is the override reconciled with what physically
    /// fits, and its own doc names the reason: *an override cannot be honoured by half the code
    /// and ignored by the other half — which is this project's most repeated bug.* Asking
    /// `Capacity` here would have the quota book hands for seats **the player has already turned
    /// off**, which is the same bug this method was written to end, one field over.
    /// </para>
    /// </remarks>
    public int GatheringSeats()
    {
        int seats = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace place = Workplaces[i];
            if (place.GatheringRadius > 0 && !place.IsSite)
            {
                seats += place.Places;
            }
        }

        return seats;
    }

    /// <summary>Whether a forester could put a sapling on this ground.</summary>
    /// <remarks>
    /// <b>Grass only — asked once, so the seats and the errand cannot drift (D448's small fix).</b>
    /// The planting demand used to count every owned tile that was not woodland, while the
    /// errand only ever planted grass: a hut whose paint covered a seam, or whose ground was
    /// already planted and growing, asked for seats nobody could use (found D434). Rock, iron,
    /// water and a sapling are not bare ground, and <see cref="Plant"/> keeps the same restraint.
    /// </remarks>
    public static bool IsGroundToPlant(Terrain terrain) => terrain == Terrain.Grass;

    /// <summary>Seats at forester's huts that still have bare ground of their own to plant — the planting demand.</summary>
    /// <remarks>
    /// <b>Zero in winter (D728)</b>, as <see cref="FarmerSeatsWithGroundToWork"/> is out of season: nothing is planted
    /// in frozen ground, so a capped hut's hands are spare until spring and wanted again then.
    /// </remarks>
    public int ForesterSeatsWithGroundToPlant()
    {
        if (!SeasonRules.IsPlanting(Clock.Season))
        {
            return 0;
        }

        int seats = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace workplace = Workplaces[i];
            if (workplace.Kind == JobKind.Forester && !workplace.IsSite && HasGroundToPlant(workplace))
            {
                seats += workplace.Places;
            }
        }

        return seats;
    }

    /// <summary>Whether any of this workplace's own ground is bare grass a forester could plant.</summary>
    /// <remarks>
    /// The season is not asked here: it is the ground's question. The seat count asks the season; the notes ask both,
    /// to say <i>frozen</i> only of a hut that would otherwise be planting (D728).
    /// </remarks>
    public bool HasGroundToPlant(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(workplace.Id);
        for (int t = 0; t < owned.Count; t++)
        {
            if (IsGroundToPlant(Map.TerrainAt(Zones.PositionOf(owned[t]))))
            {
                return true;
            }
        }

        return false;
    }

    public GridPos? NextGroundToWork(Workplace workplace, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(workplace.Id);
        if (owned.Count == 0)
        {
            return null;
        }

        // ⭐ PLANTING IS ALWAYS ON; FELLING IS THE TOGGLE (Joe, D146). Painting ground for a hut
        // is already the instruction to keep it wooded, so the question the player actually
        // answers is whether they are taking timber out of this wood or letting it come back.
        //
        // So: **fell while anything is standing, and plant the bare tiles whenever felling is
        // not allowed or nothing is left to fell.** `MayFell` is the single place that answers
        // "is felling allowed here, right now", and it folds the toggle together with a met
        // Logs limit — a cap is simply felling switched off for a while.
        bool mayFell = MayFell(workplace);
        bool anyStanding = false;

        if (mayFell)
        {
            for (int i = 0; i < owned.Count && !anyStanding; i++)
            {
                anyStanding = Map.TerrainAt(Zones.PositionOf(owned[i])) == Terrain.Forest;
            }
        }

        bool wantsTrees = mayFell && anyStanding;

        // ⭐ NOTHING BARE IS WORKED IN WINTER (D728): the ground is frozen. Felling goes on — timber is cut all year — so
        // a forester with trees to fell fells, and one with only bare ground is a spare hand until spring, as a farmer is.
        if (!wantsTrees && !SeasonRules.IsPlanting(Clock.Season))
        {
            return null;
        }

        GridPos? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            bool wooded = Map.TerrainAt(at) == Terrain.Forest;

            if (wooded != wantsTrees)
            {
                continue;
            }

            // Planting needs bare ground, and rock or water is not bare ground — it is
            // ground nothing will ever grow on.
            if (!wantsTrees && !IsGroundToPlant(Map.TerrainAt(at)))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost < bestCost)
            {
                best = at;
                bestCost = cost;
            }
        }

        return best;
    }

    // ---------------------------------------------------------------
    //  The farm (`specs/crops-and-orchards.md`, D161)
    // ---------------------------------------------------------------

    /// <summary>Whether a farm could put this ground under seed.</summary>
    /// <remarks>
    /// <b>Two terrains, and they are the same fact wearing two faces.</b>
    /// <see cref="Terrain.Field"/> is ground a farm has already broken;
    /// <see cref="Terrain.Grass"/> is ground it has not got to yet — a tile the laborers
    /// cleared after the brush went over it, or one the plough at painting time could not
    /// take. Both are bare ground a farm owns, and asking the question once is what stops
    /// the two answers drifting apart (D76's seam, named before it could open).
    /// </remarks>
    public static bool IsSowable(Terrain terrain) =>
        terrain is Terrain.Field or Terrain.Grass;

    /// <summary>Whether this ground has a crop standing on it — this year's food, unreaped.</summary>
    public static bool IsStandingCrop(Terrain terrain) =>
        terrain is Terrain.Sown or Terrain.Ripe;

    /// <summary>Break ground for a field. The farm's answer to <see cref="Plant"/>.</summary>
    /// <remarks>
    /// <para>
    /// <b>Through <see cref="SetTerrain"/> like every other change of ground</b> (D85), so
    /// the flow-field cache and every hut's tree count hear about it by the one door rather
    /// than by somebody remembering to tell them.
    /// </para>
    /// <para>
    /// <b>Open ground and seedlings — never a wood, a rock or a river.</b> A sapling is pulled
    /// up (B4, D491): left alone, every sapling on a measured farm was a tree within a year, so a
    /// farm painted over saplings became a farm with a wood on it. A grown tree is the laborers'
    /// to clear (<see cref="AfterGivingGround"/> marks it), and a seam is never farm ground at all
    /// (<see cref="CanPaintWorkGround"/>).
    /// </para>
    /// </remarks>
    public bool Plough(GridPos tile) =>
        Map.TerrainAt(tile) is Terrain.Grass or Terrain.Sapling && SetTerrain(tile, Terrain.Field);

    /// <summary>
    /// How many of a farm's tiles still stand under trees for the laborers to clear (B4, D491) —
    /// the card's caption. A walk of the farm's own ground: ask it when <see cref="TerrainGeneration"/>
    /// or <see cref="ZoneMap.Edits"/> has moved, not every frame.
    /// </summary>
    public int TreesToClearOn(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        int trees = 0;
        for (int i = 0; i < owned.Count; i++)
        {
            trees += Map.TerrainAt(Zones.PositionOf(owned[i])) == Terrain.Forest ? 1 : 0;
        }

        return trees;
    }

    /// <summary>
    /// Whether this tile is a farm's ground — what the farm's clearing, plough and regrowth rules
    /// ask (B4, D491).
    /// </summary>
    public bool IsFarmGround(GridPos tile)
    {
        int owner = Zones.WorkGroundOwner(tile);
        return owner != 0 && FindWorkplace(owner)?.Kind == JobKind.Farmer;
    }

    /// <summary>
    /// Whether a farm may <b>bring the harvest in</b> — <c>false</c> once the player's food limit
    /// is met.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS GATE USED TO BE ON SOWING, WHICH IS THE ONE PLACE IT COULD DO REAL DAMAGE</b>
    /// (Joe, 2026-09-05): *"farmers should plant in spring whether or not the food limit is met —
    /// they just shouldn't gather it if the limit is met."*
    /// </para>
    /// <para>
    /// ⛔ <b>Spring happens once.</b> A limit met in April stopped the sowing, and then nothing
    /// could be harvested that autumn <em>however hungry the village became in between</em> — the
    /// field was empty and no amount of eating could refill it. **A limit is a ceiling on the
    /// store, and it was silently acting as a ceiling on the whole year.**
    /// </para>
    /// <para>
    /// ⭐ <b>On reaping it costs nothing and reads as storage on the stalk.</b> The crop stands
    /// there; the village eats; the total drops under the limit; the farmers walk back out and
    /// bring in exactly what was needed. ⚠️ What is still standing when winter arrives rots, and
    /// <c>CropSystem.Rot</c> already narrates that loss — which is the honest bill for capping
    /// food while keeping farmers on, and the signal to lower one or raise the other.
    /// </para>
    /// <para>
    /// ⭐ <b>The farmer's own good since D409</b> — the row the farmer's job names
    /// (<c>limited_by</c>, wheat today), not a total over every food. D348's wheat row already meant
    /// *"what stops the farmers"*; the food total that stood beside it is gone.
    /// </para>
    /// <para>
    /// ⭐ <b>And the crop's own good since W7</b> (`barley.md §4.1`): asked of the grain a tile carries, so a barley farm
    /// stops at the barley limit and a wheat farm beside it reaps on. The row's <c>limited_by</c> now says only <i>whether</i>
    /// farms are limited — null, and they never stop.
    /// </para>
    /// </remarks>
    public bool MayReap(Goods grain) => JobsCatalog.LimitedBy(JobKind.Farmer) is null || MayTake(grain);

    /// <summary>
    /// The grain a farm has ripe and may not reap for its limit — the first such tile's — or null when every ripe tile may
    /// be taken (W7): what the farm's card and its farmers' note name.
    /// </summary>
    public Goods? GrainHeldBackAt(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        var limits = new ReapLimits(this);
        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            if (Map.TerrainAt(at) == Terrain.Ripe && !limits.May(Map.CropAt(at)))
            {
                return Crops.GoodOf(Map.CropAt(at));
            }
        }

        return null;
    }

    /// <summary>
    /// The crop id standing on a farm's field — the first sown or ripe tile's — or null when nothing stands (W7): what the
    /// card compares against the farm's choice to say a change lands next spring.
    /// </summary>
    public int? CropStandingAt(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            if (IsStandingCrop(Map.TerrainAt(at)))
            {
                return Map.CropAt(at);
            }
        }

        return null;
    }

    /// <summary>
    /// <see cref="MayReap"/> asked once per crop id within one call — a farm's tiles are read one by one, and the limit
    /// sums the stores (W7). A struct on the stack: nothing is kept between calls, so nothing goes stale.
    /// </summary>
    private struct ReapLimits
    {
        private readonly SimWorld _world;
        private ulong _asked;
        private ulong _allowed;

        public ReapLimits(SimWorld world)
        {
            _world = world;
            _asked = 0;
            _allowed = 0;
        }

        public bool May(byte crop)
        {
            if (crop >= 64)
            {
                return _world.MayReap(_world.Crops.GoodOf(crop));
            }

            ulong bit = 1UL << crop;
            if ((_asked & bit) == 0)
            {
                _asked |= bit;
                if (_world.MayReap(_world.Crops.GoodOf(crop)))
                {
                    _allowed |= bit;
                }
            }

            return (_allowed & bit) != 0;
        }
    }

    /// <summary>
    /// Seats at farmhouses the year still has work for — <b>the village's demand for farmers</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ THIS IS THE ONE WITH TEETH, and it was built and proved before a single tile
    /// could be sown</b> (`crops-and-orchards.md §11b`). <c>SetStaffing</c> is a ceiling and
    /// not a summons (D146): if the village does not <em>actively want</em> farmers when the
    /// fields are ripe, the harvest stands until winter takes it, and every guard written for
    /// the crop blames <see cref="Systems.CropSystem"/> — which will be working perfectly.
    /// That is D146's bug waiting one job over.
    /// </para>
    /// <para>
    /// <b>⚠️ AND SUMMER IS WANTED TOO, WHICH IS A CORRECTION TO THE OBVIOUS READING OF THE
    /// CALENDAR.</b> `crops-and-orchards.md §5` says a farmer *tends* in summer and is *a
    /// spare hand* in winter — so the seasonal fact is what a farmer <em>does</em>, not
    /// whether the village wants one. Making the demand zero in summer looks right and is a
    /// trap: <see cref="Systems.LabourSystem"/> reshuffles the whole village every three years
    /// and <c>TakeUpSlack</c> only ever fills openings from villagers who are <em>idle</em>, so
    /// a reshuffle landing in July would empty the farm and autumn would find nobody free to
    /// put back in it. <b>The standing crop is why the hands are wanted</b>, which is a truer
    /// sentence anyway — somebody has to be there in September, and the village decides that
    /// in June.
    /// </para>
    /// <para>
    /// <b>Winter is the one season it really is zero</b>, and that costs nothing: the forager
    /// quota is zero in winter too (D44), so the village is full of idle hands when spring
    /// comes and the scarce kinds are matched first.
    /// </para>
    /// <para>
    /// Derived and falling to zero by itself (D16), counted in <see cref="Workplace.Places"/>
    /// rather than <c>Capacity</c> so a farm the player has turned down does not ask for hands
    /// it would refuse — both exactly as <see cref="ForesterSeatsWithGroundToPlant"/> does.
    /// </para>
    /// </remarks>
    public int FarmerSeatsWithGroundToWork()
    {
        bool sowing = SeasonRules.IsSowing(Clock.Season);

        // ⚠️ AND THE HARVEST ARM ANSWERS TO THE LIMIT (2026-09-05, Joe). Without this the
        // gate below never bites: `StoppedByAStockLimit` asks for a met limit AND no ground
        // to work, so a standing crop kept the seats open and the cap stopped nothing.
        // ⭐ Asked of each tile's own crop since W7 (`barley.md §4.1`), once per crop per call.
        var limits = new ReapLimits(this);
        int seats = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace farm = Workplaces[i];
            if (farm.Kind != JobKind.Farmer || farm.IsSite)
            {
                continue;
            }

            IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
            for (int t = 0; t < owned.Count; t++)
            {
                Terrain here = Map.TerrainAt(Zones.PositionOf(owned[t]));

                // Bare ground in spring is a year waiting to be committed; a standing crop
                // in any season is this year's food, and somebody has to be here to take it.
                if ((sowing && IsSowable(here))
                    || (IsStandingCrop(here) && limits.May(Map.CropAt(Zones.PositionOf(owned[t])))))
                {
                    seats += farm.Places;
                    break;
                }
            }
        }

        return seats;
    }

    /// <summary>The tile a farmer should walk to next, or null if the farm has nothing to do.</summary>
    /// <remarks>
    /// <para>
    /// <b>The same shape as <see cref="NextGroundToWork"/>, and deliberately not the same
    /// method.</b> A forester asks *tree or bare?*; a farm asks *what season is it?* — and the
    /// two verbs must not share a door, which is the rule `crops-and-orchards.md §6` states
    /// about the harvest brush and is worth keeping one level up as well.
    /// </para>
    /// <para>
    /// <b>Whole tiles first, then nearest, off the one shared cost field</b> (§2.6, D360), so a
    /// farmer works the field outward from where they are standing and reaches the quarter-painted
    /// margins last — never in the order the tiles were painted.
    /// </para>
    /// <para>
    /// <b>⚠️ Sowing is spring and only spring</b> (<see cref="SeasonRules.IsSowing"/>): a
    /// missed sowing is a missed year, and that is what makes spring a decision rather than a
    /// deadline that slides. Reaping is autumn and only autumn, because winter takes what is
    /// left standing (Joe — use it or lose it).
    /// </para>
    /// </remarks>
    public GridPos? NextFieldToWork(Workplace farm, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(farm);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        if (owned.Count == 0)
        {
            return null;
        }

        bool sowing = SeasonRules.IsSowing(Clock.Season);
        bool reaping = MayReapToday();
        if (!sowing && !reaping)
        {
            return null;
        }

        // ⭐ The limit asked of each ripe tile's own crop (W7, `barley.md §4.1`) — a barley farm stops at the barley limit
        // and a wheat field beside it is reaped on. Once per crop per call, never once per tile.
        var limits = new ReapLimits(this);

        // ⭐⭐ A FARM SOWS ONLY WHAT IT CAN BRING IN (Joe, 2026-08-16: *"2x farmers planted 20
        // fields in the spring, and harvested only 9 in the fall"*).
        //
        // **It was worse than he saw: measured over his own run, every year was ~17 sown and
        // ~5 reaped, with twelve to sixteen fields rotting — for ever.** Sowing is cheap (a
        // step between rows, carrying nothing) and reaping is dear (an armful to a store), so
        // a spring will always commit two or three times the ground an autumn can take. The
        // economy already knows the number — `FieldTilesOneFarmerKeeps` takes the SMALLER of
        // the two seasons for exactly this reason — but nothing was enforcing it on the
        // sowing, so the derivation described a farm nobody was running.
        //
        // ⚠️ **This is what makes use-it-or-lose-it mean anything** (`crops-and-orchards.md
        // §5.1`). A rot line every single year by construction is weather, not a consequence;
        // the player cannot act on it and learns to ignore it. Rot should say *you over-painted,
        // or you lost a farmer* — which it now does, because a farm that is within its hands
        // sows within its hands.
        //
        // Counted in `WorkerIds` rather than `Places`, like `WorkGroundAllowanceFor`: the crop
        // a farm can bring in depends on who is actually standing in it, so losing a farmer in
        // summer correctly means next spring commits less ground (D86's live-allowance rule).
        // ⚠️ In sixteenths (D369): the cap is tiles a year, the standing crop is painted area, and
        // a quarter-row sliver at the fence costs a quarter of a tile — not a whole one.
        if (sowing && StandingCropSixteenths(farm) >= HarvestOneFarmCanBringIn(farm) * SubTile.PerWholeTile)
        {
            return null;
        }

        // ⭐ NEAREST FIRST, WHOLE TILE OR SLIVER ALIKE (D369). D360 sowed the whole tiles before
        // the margins, and the reason was the cap: it counted TILES, so a square stroke's edge a
        // quarter into a row made the one farmer's six tiles a year the six quarter-slivers nearest
        // the farmhouse — a tile and a half of wheat and a gold stripe under the fence (Joe: *"some
        // weird sowing-on-the-edge-of-the-boundary thing"*). The cap charges a sliver by its area
        // now and a sliver's sowing and reaping take their share of the ticks, so that year cannot
        // happen — and the whole-tiles-first order left every rim sliver ploughed, bare and unsown
        // for as long as the cap sat below the whole-tile count: the dark strip inside the fence
        // Joe called *"a gap between the sown land and the field edge."* Nearest first sows the
        // field outward from the farmhouse to its fence.
        // ⚠️ MEASURED, AND THE SLIVERS STILL COST VISITS: a reap ends in a haul whatever is in the
        // arms, so a quarter sliver is a walk for a quarter load. On a field twice what its hands
        // can keep (40 whole + 10 slivers, two hands) nearest-first brought in 6% less wheat over
        // six years than whole-tiles-first and rotted two more times; on fields within the cap the
        // two orders are identical. Hauling an armful rather than a tile is the fix for that, and
        // its own slice.
        GridPos? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            Terrain here = Map.TerrainAt(at);

            bool wanted = sowing ? IsSowable(here) : here == Terrain.Ripe && limits.May(Map.CropAt(at));
            if (!wanted)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost < bestCost)
            {
                best = at;
                bestCost = cost;
            }
        }

        return best;
    }

    /// <summary>Put a tree back on a tile. The other half of <see cref="Harvest"/>.</summary>
    /// <remarks>
    /// <b>⭐ The first thing in this game that makes the valley richer than it found it.</b>
    /// Everything else consumes or converts. Through <see cref="SetTerrain"/> like every other
    /// change of ground (D85), so the flow-field cache and every hut's tree count learn about it
    /// by the same door rather than by anybody remembering to tell them.
    /// </remarks>
    public bool Plant(GridPos tile)
    {
        // ⭐ A SAPLING, NOT A TREE (Joe, D126). Planting used to produce full-grown woodland
        // the instant the forester finished, which made a planted wood indistinguishable
        // from an old one and gave the player no way to see the years they had bought.
        // A planted tile now grows up on the same clock as one that came back by itself —
        // *"sapling for the first six months, mature tree after a year"* — so the two kinds
        // of recovery cost the same time and only differ in who started them.
        // ⭐ AND NOT IN FROZEN GROUND (D728, Joe: *"should a forester plant trees in the winter? seems weird"*). The
        // door every forester's sapling goes in by, so it is the guarantee: whatever sends a forester to bare ground —
        // a walk set out in autumn, a stint begun on its last day — no sapling goes in in winter.
        if (!SeasonRules.IsPlanting(Clock.Season)
            || !IsGroundToPlant(Map.TerrainAt(tile))
            || !SetTerrain(tile, Terrain.Sapling))
        {
            return false;
        }

        // ⭐ PLANTED, SO IT WAITS ITS FULL PERIOD (D220). Without this the sweep would mature
        // it on its next visit — which may be the very next tick — where a sapling the sweep
        // seeded itself is not seen again for a whole period. See `GeneratedMap.IsYoungSapling`.
        Map.SetYoungSapling(tile, true);
        return true;
    }

    /// <summary>Whether the village has already been told it has nowhere for a good.</summary>
    /// <remarks>
    /// <b>Gates narration and nothing else</b>, which is why it is not in the state hash: two
    /// runs of one seed say the same sentence at the same tick because everything that decides
    /// it is hashed. It exists for D42's rule about the distance warning — one considered
    /// sentence, rather than a nag the player learns to click past.
    /// </remarks>
    private readonly bool[] _saidThereIsNowhereFor;

    /// <summary>
    /// Which (villager, skill) pairs the village has already been warned about
    /// (`skills-catalog.md §7`).
    /// </summary>
    /// <remarks>
    /// <b>Gates narration and nothing else, so it is not in the state hash</b> — the same
    /// standing as <see cref="_saidThereIsNowhereFor"/> above and for the same reason: two runs
    /// of one seed say the same sentence on the same tick because <em>everything that decides
    /// it</em> is hashed. It starts empty and is driven entirely by hashed state.
    /// <para>
    /// <b>Entries are removed as well as added</b>, which is what makes this an *edge* detector
    /// rather than a one-shot. A trade that gains a second master and later loses them is at
    /// risk again, and the village should be told again — D123 and D147's rule is *narrate on
    /// the change*, and a flag that only ever sets would silently swallow the second warning.
    /// </para>
    /// </remarks>
    private readonly HashSet<(int Villager, int Skill)> _saidKnowledgeIsAtRisk = new();

    /// <summary>
    /// ⭐⭐ <b>The at-risk sentence, or null</b> — *"Mabel is 68 and the only soul who knows
    /// herbalism."* (`skills-catalog.md §7`, `DESIGN.md §2.1`/§2.7.)
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>§2.1's failure mode is what this exists to answer:</b> *"punishing the player for
    /// losses they couldn't foresee. Knowledge-at-risk must be **visible and actionable**."*
    /// Without it, a village loses its last master farmer and the only evidence is that
    /// everything quietly got slower — <b>which is a funeral surprise, and D103's rule is that a
    /// feature the player cannot reach does not exist.</b>
    /// </para>
    /// <para>
    /// <b>⭐ THE SENTENCE OR NOTHING, FROM ONE PLACE</b> — D147's shape for <c>IdleNote</c>,
    /// taken deliberately. The village log and the villager's own panel both read this, so
    /// <b>they cannot disagree about who is at risk</b>; two copies of one condition is how they
    /// come to (D142's three call sites, D148's two meanings).
    /// </para>
    /// <para>
    /// <b>⭐ BOTH HALVES ARE DERIVED, AND NEITHER IS A NEW NUMBER.</b> *Near the end* is
    /// <see cref="LifeStage.Elder"/>, which the game already derives from vigour and already
    /// calls by that name. *The only soul who knows* is <b>the only living master</b> — and
    /// mastery is the one threshold this design already has, already narrates and already keeps
    /// in <c>data/</c>. A fraction picked here would be a number with no derivation behind it,
    /// which is what D16 refuses.
    /// </para>
    /// <para>
    /// ⚠️ <b>It names the trade a second hand would learn</b>, because the action is the point:
    /// the player's remedy is to staff somebody beside them, and `skills-catalog.md §5.3` is
    /// explicit that this is the lever rather than a pairing screen. **A warning whose remedy is
    /// unstated is an alert, not information.**
    /// </para>
    /// </remarks>
    public string? KnowledgeAtRiskNote(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);

        SkillRow? skill = OnlyLivingMasterOf(villager);
        if (skill is null)
        {
            return null;
        }

        return $"{villager.Name} is {villager.AgeYears} and the only soul in the village who has "
            + $"mastered {skill.Name.ToLowerInvariant()}. Put somebody beside them to learn it, "
            + "or it goes with them.";
    }

    /// <summary>
    /// The skill this elder is the last living master of, or null.
    /// </summary>
    /// <remarks>
    /// <b>The first one in id order where it is true</b>, so a villager who is the last master of
    /// two things is warned about one of them and the sentence stays a sentence. The second is
    /// not lost — it is still true next year, and the village is told then.
    /// </remarks>
    private SkillRow? OnlyLivingMasterOf(Villager villager)
    {
        if (!villager.Alive || villager.LifeStage != LifeStage.Elder)
        {
            return null;
        }

        for (int i = 0; i < Config.Skills.Count; i++)
        {
            SkillRow skill = Config.Skills[i];
            if (villager.FindProgressIn(skill.Id) is not { Mastered: true })
            {
                continue;
            }

            bool anybodyElse = false;
            for (int v = 0; v < Villagers.Count && !anybodyElse; v++)
            {
                Villager other = Villagers[v];
                anybodyElse = other.Alive
                    && other.Id != villager.Id
                    && other.FindProgressIn(skill.Id) is { Mastered: true };
            }

            if (!anybodyElse)
            {
                return skill;
            }
        }

        return null;
    }

    /// <summary>
    /// Tell the village about knowledge that is about to be lost — <b>once, on the edge</b>.
    /// </summary>
    /// <remarks>
    /// <b>Swept rather than triggered, and that is not laziness.</b> The condition turns true for
    /// three different reasons — this villager ages into <see cref="LifeStage.Elder"/>, this
    /// villager masters something, or <em>somebody else dies</em> — and the third has nothing to
    /// do with the person being warned about. **One sweep beats three notifications** (D142), and
    /// a year is the right cadence for a warning about a lifetime.
    /// </remarks>
    public void SayWhatKnowledgeIsAtRisk()
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            SkillRow? skill = OnlyLivingMasterOf(villager);

            if (skill is null)
            {
                // Not at risk any more — for any reason, including having died. Forgetting is
                // what lets the warning fire again if it becomes true again.
                _saidKnowledgeIsAtRisk.RemoveWhere(said => said.Villager == villager.Id);
                continue;
            }

            if (_saidKnowledgeIsAtRisk.Add((villager.Id, skill.Id)))
            {
                Narrate(KnowledgeAtRiskNote(villager)!, LogCategory.Warning);
            }
        }
    }

    /// <summary>Sites already reported as waiting, so the sentence is said once (D142).</summary>
    /// <remarks>
    /// <b>Per SITE, not per site-and-material</b>, and the first draft had it the other way.
    /// A granary short of both its logs and its stone announced itself twice in one season,
    /// which is two lines about one building standing still — <b>one sweep beats three
    /// notifications</b> (D142) applies inside a single building too.
    /// </remarks>
    private readonly HashSet<int> _saidSiteIsWaiting = new();

    /// <summary>
    /// Why a marked-out building is not being raised, or null when nothing is holding it up.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ JOE'S GRANARY STOOD UNBUILT FOR TWENTY-ONE YEARS AND NOTHING EVER SAID SO</b>
    /// (2026-08-27). Marked out in Winter, Year 23, needing 40 logs and 10 stone; still a site
    /// at Year 44 while three houses went up around it. **That is the silent stall §1.1
    /// forbids** — the player has no way to tell a building that is coming slowly from one that
    /// is never coming at all.
    /// </para>
    /// <para>
    /// <b>The condition is "the village cannot otherwise get this"</b>, which is the same test
    /// <c>NearestHarvest</c>'s <c>waitedOn</c> already makes: the site still wants the material
    /// and <em>no store anywhere holds any of it</em>. A site merely waiting on a builder's legs
    /// is not stalled, and saying so would be a nag.
    /// </para>
    /// <para>
    /// ⚠️ <b>It names the remedy, because a warning whose remedy is unstated is an alert rather
    /// than information</b> — the rule <see cref="KnowledgeAtRiskNote"/> is written to, one
    /// system over.
    /// </para>
    /// </remarks>
    public string? SiteWaitingNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.Construction is not { IsFinished: false } plan)
        {
            return null;
        }

        // ⛔ A SITE NOBODY CAN REACH IS NEVER SERVED (D614) — `NextToBuild` skips it, by the same question asked here, so
        // the player hears it rather than watching a ruin wait for ever. Established seed 18's woodcutter's hut was walled
        // in for twelve years in silence and the village froze for it.
        if (!TravelCost.CanReach(FirstHomeOrFoundingSite(), workplace.Tile))
        {
            // ⭐ "OR MARK IT SOMEWHERE ELSE" (D650): Joe's iron mine was walled in by its own split footprint, with nothing
            // to clear, and moving it was the remedy he found. Moving a site is always one.
            return $"{plan.Name} is walled in — nobody can reach it, so the builders cannot raise it. Clear a way to it, "
                + "or mark it somewhere else.";
        }

        for (int m = 0; m < plan.Recipe.Materials.Count; m++)
        {
            Goods wants = plan.Recipe.Materials[m].Goods;
            int short_ = plan.StillNeeded(wants);
            if (short_ <= 0 || AnyStoreHolding(wants))
            {
                continue;
            }

            return $"{plan.Name} is waiting for {short_} {GoodsCatalog.NameOf(wants)} and the "
                + "village has none in store. Paint ground that yields it for clearing, or it "
                + "will stand as it is.";
        }

        return null;
    }

    /// <summary>Say, once, which marked-out buildings the village cannot currently raise.</summary>
    /// <remarks>
    /// <b>Swept rather than triggered, and forgotten when it stops being true</b> — the shape
    /// <see cref="SayWhatKnowledgeIsAtRisk"/> uses, and for the same reason: the condition can
    /// end for reasons that have nothing to do with the site (somebody clears a seam a mile
    /// away), and forgetting is what lets the warning fire again if it comes back.
    /// </remarks>
    public void SayWhatIsWaitingToBeBuilt()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace workplace = Workplaces[i];

            if (SiteWaitingNote(workplace) is not string note)
            {
                // Not stalled any more — for any reason, including having been built or
                // cancelled. Forgetting is what lets it fire again if it comes back.
                _saidSiteIsWaiting.Remove(workplace.Id);
                continue;
            }

            if (_saidSiteIsWaiting.Add(workplace.Id))
            {
                Narrate($"{note} {Clock.SeasonAndYear()}.", LogCategory.Warning);
            }
        }
    }

    /// <summary>
    /// Say so, once, when a good is being set down because the village has nowhere for it
    /// at all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ This is the sentence that keeps D90 step 4 fair.</b> The cart stopped taking logs,
    /// so a founding that paints trees and places no store fells timber into a field where
    /// <c>LogsInWarehouses</c> cannot see it — goods on the ground are supply-invisible by design —
    /// and the hut then reports <em>"no logs here to split"</em> while four hundred logs lie
    /// about. <b>That is D89's silent strangling in a new costume</b>, and D89 is the decision
    /// that named it as a legibility failure before a balance one.
    /// </para>
    /// <para>
    /// <b>Nowhere AT ALL, not merely full.</b> A village whose stores are packed has a problem
    /// it can see in its own stores; a village with no store that will take a good has a
    /// problem it cannot see anywhere, and only the second is worth interrupting for. So this
    /// fires roughly once a game, on the first felled tree of a founding with no pile.
    /// </para>
    /// </remarks>
    private void SayIfThereIsNowhereAtAllForThis(Goods goods)
    {
        if (_saidThereIsNowhereFor[(int)goods])
        {
            return;
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Accepts(goods))
            {
                return;
            }
        }

        _saidThereIsNowhereFor[(int)goods] = true;

        Narrate(
            $"There is nowhere in the village to keep {goods.ToString().ToLowerInvariant()}, "
            + "so it is being left "
            + "on the ground where it falls — and goods on the ground feed nobody and build "
            + $"nothing. A stockpile costs only the cleared ground it stands on. "
            + $"{Clock.SeasonAndYear()}.", LogCategory.Warning);
    }

    /// <summary>Take up to <paramref name="amount"/> off a heap; it goes when it is empty.</summary>
    public int TakeFromGround(GridPos position, Goods goods, int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        for (int i = 0; i < GroundStacks.Count; i++)
        {
            GroundStack stack = GroundStacks[i];
            if (stack.Position != position || stack.Goods != goods)
            {
                continue;
            }

            int taken = amount < stack.Amount ? amount : stack.Amount;
            stack.Amount -= taken;
            _onTheGround[(int)goods] -= taken;
            if (stack.Amount == 0)
            {
                GroundStacks.RemoveAt(i);
            }

            return taken;
        }

        return 0;
    }

    /// <summary>How much of one good is lying on a tile.</summary>
    /// <summary>Every heap on a tile, in the order they were set down (D390: a heap is clickable, and the *what's here* window lists it).</summary>
    public List<GroundStack> GroundStacksAt(GridPos position)
    {
        var here = new List<GroundStack>();
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            if (GroundStacks[i].Position == position && GroundStacks[i].Amount > 0)
            {
                here.Add(GroundStacks[i]);
            }
        }

        return here;
    }

    public int GroundStackAt(GridPos position, Goods goods)
    {
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            if (GroundStacks[i].Position == position && GroundStacks[i].Goods == goods)
            {
                return GroundStacks[i].Amount;
            }
        }

        return 0;
    }

    /// <summary>
    /// The nearest heap worth walking to, or null if no trip would achieve anything.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Only a heap a store would actually take.</b> Without that condition somebody
    /// picks up the load beside a full warehouse and carries it straight back to the same full
    /// warehouse, forever. With it, a village whose stores are all full simply leaves its heaps
    /// alone until there is room — which is the self-correcting behaviour D96 predicted, and
    /// it needs no rule telling anybody to.
    /// </para>
    /// <para>
    /// <b>The empty-list guard is not an optimisation.</b> This is asked by every able adult
    /// with nothing else to do, every tick — the same position that took the suite from four
    /// minutes to over ten when <see cref="NearestHarvest(GridPos)"/> shipped without one (D87). A
    /// village that has never dropped anything pays one integer compare.
    /// </para>
    /// </remarks>
    /// <summary>Whether a reachable storage building has room for this stack's good — the one question a heap fetch asks (D371).</summary>
    public bool HasAShelf(GroundStack stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        return NearestStorageWithRoomFor(stack.Position, stack.Goods) is not null;
    }

    /// <summary>Whether somebody is already walking to the heap on this tile (D371) — a read of the errand tile, no new state.</summary>
    public bool SomebodyIsFetching(GridPos heap)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive && villager.State == VillagerState.TidyingGround
                && villager.ErrandX == heap.X && villager.ErrandY == heap.Y)
            {
                return true;
            }
        }

        return false;
    }

    public GroundStack? NearestGroundStack(GridPos from)
    {
        if (GroundStacks.Count == 0)
        {
            return null;
        }

        GroundStack? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < GroundStacks.Count; i++)
        {
            GroundStack stack = GroundStacks[i];

            // ⛔⛔ THIS STACK, TO A SHELF IT CAN REACH — the same question the haul will ask
            // (D371). D370 asked `SomewhereToPut` (storage with room, anywhere) and it was still
            // the wrong question twice over: it ignored reachability, and the pick-up takes every
            // good on the TILE in id order, so a heap of fish beside a heap of leather at a full
            // granary's door was approved for the leather, the fish was what came up, the full
            // granary was one tile away, and eight villagers cycled *fetching → walking home* at
            // its door every two ticks in Joe's year-41 log with nobody ever picking anything up.
            // `HasAShelf` is what `StoreForTheLoad` will answer for this good from this tile.
            if (!HasAShelf(stack))
            {
                continue;
            }

            // ⭐ AND ONE WALKER PER HEAP (D371) — the `SomebodyIsClearing` shape: a heap somebody
            // is already on their way to is nobody else's errand this tick.
            if (SomebodyIsFetching(stack.Position))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, stack.Position);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = stack;
            }
        }

        return best;
    }

    // ---------------------------------------------------------------
    //  Placement (D43) — the first thing the player actually does
    // ---------------------------------------------------------------

    /// <summary>Next id for a workplace, so construction sites never collide with one.</summary>
    private int _nextWorkplaceId = 1;

    // ---------------------------------------------------------------
    //  The residential brush (D42)
    // ---------------------------------------------------------------

    /// <summary>
    /// Paint one tile as somewhere the village may build homes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Painting is <b>permissive about where and firm about what</b>: water and ground
    /// outside the valley are simply never painted, so the shape the player gets is the
    /// shape they can actually use, and no home is ever promised on a tile that could
    /// not hold one.
    /// </para>
    /// <para>
    /// <b>The distance check happens here, once</b>, rather than on every house the
    /// village later builds inside it (D42). That is the whole reason zoning was the
    /// better answer than per-house placement: one considered warning about a
    /// neighbourhood, instead of a nag the player learns to click past.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether this tile would take residential paint, <b>and what the player should be told</b>
    /// — pure (D198).
    /// </summary>
    /// <remarks>
    /// <b>The <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> / <see cref="Mark(BuildingKind, GridPos)"/> split, applied to the brush.</b> The
    /// view could show a ghost under the cursor for a *building* and could show nothing at all
    /// for a *brush*, because every paint method mixed the test with the doing — so the only way
    /// to ask *"would this tile take?"* was to paint it. Joe, playing: *"when I'm painting I
    /// don't see an outline of the area I'm about to paint. I just have to point and click and
    /// hope."*
    /// <para>
    /// <b>One condition, two callers</b> (D142's three call sites, D148's two meanings):
    /// <see cref="PaintResidential(GridPos)"/> asks this and then acts, so the preview and the paint can
    /// never disagree about which tiles are in.
    /// </para>
    /// </remarks>
    public PlacementVerdict CanPaintResidential(GridPos tile)
    {
        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        if (Map.TerrainAt(tile) == Terrain.Water)
        {
            return PlacementVerdict.No("Nobody can live on the water.");
        }

        // ⛔ NOR ON STEEP GROUND (D814): a house is a building. Paint already there stays; the chooser will not raise a house
        // on its steep tiles either (`Household.TilesClippedOff`).
        if (TooSteepToBuild(tile))
        {
            return PlacementVerdict.No(TooSteepSentence);
        }

        // ⚠️ Asked BEFORE the tile is painted and it does not read the zone, so the answer is
        // the same either side of the stroke — which is what makes it safe to show in advance.
        int budget = VillageEconomy.MaxHomeToWorkTiles(Config);

        // ⭐ BY THE WALK TO THE NEAREST SHOP (D744; D668 outcome 2): since D385 a household eats from a store, never from the
        // forage, and that walk was a fifth of every adult's ticks in Joe's villages with the brush measuring the wrong one.
        // Until the village has a shop, the forage is still the honest question.
        if (NearestShopWalk(tile) is int toShop)
        {
            return toShop > budget
                ? PlacementVerdict.Yes(
                    $"That corner is {toShop} tiles from the nearest shop; the village budgets {budget}. " +
                    "Families there will spend their days walking for food.")
                : PlacementVerdict.Fine;
        }

        int toWork = NearestForageDistance(tile);
        return toWork > budget
            ? PlacementVerdict.Yes(
                $"That corner is {toWork} tiles from the nearest food; the village budgets " +
                $"{budget}. Families there will go hungry.")
            : PlacementVerdict.Fine;
    }

    public PlacementVerdict PaintResidential(GridPos tile)
    {
        PlacementVerdict verdict = CanPaintResidential(tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetResidential(tile, true);
        CancelDemolition(tile);
        return verdict;
    }

    /// <summary>
    /// ⭐⭐ The same act, at the resolution the brush now works in (D336).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The VERDICT is asked of the tile and the PAINT is laid on the sub-tile</b>, and that
    /// split is the whole design. Whether ground may be painted is a question about terrain, and
    /// terrain is tiled — *a quarter of a tile is not under water on its own.* Where the player
    /// chose to paint is finer than that, and it is the only thing that got finer.
    /// </remarks>
    public PlacementVerdict PaintResidential(SubTile at)
    {
        PlacementVerdict verdict = CanPaintResidential(at.Tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetResidential(at, true);

        // REPAINTING IS A REAL UNDO, RIGHT UP UNTIL SOMEBODY SWINGS A HAMMER (Joe, 2026-08-26):
        // "if the user repaints the residential area before the house is demolished, then the
        // house is no longer marked for demolition. But if the house is mid-demolition when the
        // area is re-painted, the demolishing job should finish."
        //
        // CancelDemolition returns false once any work is done, so this one line is both halves
        // of that rule and neither is special-cased here. A half-demolished house is no longer a
        // house, and the family rebuilds on the ground now painted for them -- which costs them
        // half the timber and a few cold seasons for the dithering.
        CancelDemolition(at.Tile);
        return verdict;
    }

    // ---------------------------------------------------------------
    //  Work ground, and the first limit in this game that is not distance (D86)
    // ---------------------------------------------------------------

    /// <summary>
    /// How much ground a workplace can keep, given the hands currently assigned to it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Read off the workers actually assigned, not off the building's capacity</b> —
    /// Joe's wording, and the livelier of the two. A hut whose forester dies becomes
    /// overstretched that moment and can say so, where a capacity-based allowance would go
    /// on claiming the land was fine while nobody worked it.
    /// </para>
    /// <para>
    /// <b>The "to a limit" in D86 needs no number of its own</b>, and that is the whole
    /// reason to state the rule this way: a workplace cannot be staffed past its capacity,
    /// so the largest ground anyone can hold is capacity × per-worker, derived rather than
    /// typed (D16). A second cap would be a number to argue about that says nothing new.
    /// </para>
    /// </remarks>
    public int WorkGroundAllowanceFor(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.WorkerIds.Count * TilesOneWorkerKeeps(workplace);
    }

    /// <summary>
    /// The ground one worker keeps at this workplace — <see cref="TilesOneWorkerKeeps(JobKind)"/>, except a barn's, which is
    /// its own kind's (W10): the pasture of the herd one herdsman's hay feeds — eight cattle at five tiles, sixteen sheep at two.
    /// </summary>
    public int TilesOneWorkerKeeps(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (workplace.Kind != JobKind.Herdsman)
        {
            return TilesOneWorkerKeeps(workplace.Kind);
        }

        return AnimalOf(workplace) is AnimalRow animal
            ? VillageEconomy.HeadOneHerdsmanKeeps(Config, animal) * animal.PastureTilesPerHead
            : 0;
    }

    /// <summary>
    /// How much ground one pair of hands can look after, given what they are doing to it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠️ IT USED TO BE ONE NUMBER FOR EVERYTHING, AND THE FARM IS WHERE THAT STOPPED BEING
    /// HONEST.</b> D86 priced work ground in workers — <c>work_ground_tiles_per_worker</c>,
    /// *"how much land one person can look after"* — and D112 reused it for the gatherer's
    /// ring on the stated grounds that <em>one rule serving two buildings beats two numbers
    /// that can drift apart</em>. That argument still holds and this does not break it, because
    /// the second figure is <b>derived rather than typed</b> and therefore cannot drift.
    /// </para>
    /// <para>
    /// <b>The difference is mechanical.</b> A forester visits each of their tiles once, at any
    /// time of year. A farmer must visit each tile <em>twice</em> — sowing it in spring and
    /// reaping it in autumn — and both visits are confined to one season. So the ground one
    /// farmer keeps is what <see cref="VillageEconomy.FieldTilesOneFarmerKeeps"/> says, and
    /// pretending otherwise would have the overstretched warning call a farm comfortable while
    /// most of its field lay fallow every year — a control saying the opposite of what is
    /// happening, which is D148's bug and D139's.
    /// </para>
    /// </remarks>
    public int TilesOneWorkerKeeps(JobKind kind) => kind switch
    {
        JobKind.Farmer => VillageEconomy.FieldTilesOneFarmerKeeps(Config),

        // ⭐ A herd GRAZES its pasture; the herdsman cuts the winter's hay off part of it (D593). So the ground one
        // herdsman keeps is the pasture of the herd his hay feeds (D597; D596 priced it as a farm's thirteen, which is
        // what he cuts, and told Joe 89 of 102 tiles would go untended) — and since W10 that is the barn's own kind's.
        // ⛔ Asked of the trade it has no answer: pass the barn.
        JobKind.Herdsman => throw new ArgumentException(
            "A barn's ground is its kind's (W10): ask TilesOneWorkerKeeps(Workplace) with the barn.", nameof(kind)),

        // A face never empties, so a quarrier needs a few to stand at, not a wood to tend (D434).
        JobKind.Quarrier => Config.QuarryTilesPerWorker,

        // An iron seam is about seven tiles; two miners hold most of one (D449).
        JobKind.Miner => Config.MineTilesPerWorker,
        _ => Config.WorkGroundTilesPerWorker,
    };

    /// <summary>
    /// Whether this kind of work is done on ground the player paints for it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THE VIEW ASKED THIS BY NAMING A KIND, AND THE FARM SHIPPED WITH NO BRUSH BECAUSE OF
    /// IT.</b> `Main.cs` read <c>staffable is { Kind: JobKind.Forester }</c> under a comment
    /// promising the opposite — *"shown by whether the building CAN own ground rather than by
    /// what kind it is, so the next one needs no line here"*. The next one was the farmhouse,
    /// and it needed a line: Joe placed a farm, read <em>"give it some with the work-ground
    /// brush"</em> on its own panel, and **there was no brush**. A feature the player cannot
    /// reach does not exist (D103), and a comment describing code that does something else is
    /// D159's finding in miniature.
    /// </para>
    /// <para>
    /// <b>So the question lives here, once, where both the sim and the view can ask it</b> —
    /// and the promise the comment made is now true: the third building that owns ground adds
    /// a value to this line and nothing else anywhere.
    /// </para>
    /// </remarks>
    public static bool KeepsWorkGround(JobKind kind) =>
        kind is JobKind.Forester or JobKind.Farmer or JobKind.Quarrier or JobKind.Miner or JobKind.Herdsman;

    /// <summary>Whether a workplace has been given more ground than it has hands for.</summary>
    /// <remarks>
    /// <b>A state, not just a moment.</b> The warning fires when land is painted, but the
    /// condition outlives the painting — somebody dies, the staffing is turned down, and the
    /// ground is suddenly too much. The panel needs to be able to ask.
    /// </remarks>
    public bool IsOverstretched(Workplace workplace) =>
        Zones.WorkGroundTiles(workplace.Id) > WorkGroundAllowanceFor(workplace);

    /// <summary>
    /// Why this workplace's ground is more than its hands can keep, in a sentence — or
    /// <c>null</c> when it is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE DOOR FOR THE SENTENCE (D147's shape, and D145's rule).</b> The brush says it
    /// once per stroke (D42) and the panel says it for as long as the state lasts, and those
    /// are two places, so the sentence is written here rather than in either of them. A
    /// warning composed twice is a warning that can disagree with itself — which is D148's
    /// bug, one panel over.
    /// </para>
    /// <para>
    /// <b>⭐ AND A FARM SAYS IT DIFFERENTLY, WHICH IS THE POINT</b> (Joe, 2026-08-22:
    /// *"at this size you dont have enough farmers to utilize the land — add more farmers or
    /// make your field smaller"*). The old sentence was written for a forester and a farm
    /// inherited it word for word: *"…and 1 pair of hands to keep them — enough for 24. The
    /// rest will go untended."* **Untended is the wrong word for a field**, and not merely a
    /// stylistic one: since D167 a farm sows only what its hands can bring in
    /// (<see cref="HarvestOneFarmCanBringIn"/>, the same headcount this allowance is read
    /// from), so the surplus is not tended badly — <b>it is never sown at all</b>. Saying
    /// *fallow* is the true word and it is also the one that makes the remedy obvious.
    /// </para>
    /// <para>
    /// <b>⛔ IT NAMES THE TWO REMEDIES AND REFUSES NOTHING</b> (D86, D43, and Joe saying so
    /// outright: *"which the user can choose to ignore and 'waste' land if they want"*).
    /// Painting big and hiring afterwards is an ordinary way to play; wasting land on purpose
    /// is a decision the player is allowed to make. This is a sentence, never a gate.
    /// </para>
    /// </remarks>
    public string? OverstretchedNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!IsOverstretched(workplace))
        {
            return null;
        }

        string name = Capitalised(workplace.Name);
        int tiles = Zones.WorkGroundTiles(workplace.Id);
        int allowance = WorkGroundAllowanceFor(workplace);
        int hands = workplace.WorkerIds.Count;

        if (workplace.Kind == JobKind.Farmer)
        {
            return hands == 0
                ? $"{name} is {tiles} tiles of field with nobody farming it, so none of it "
                  + "will be sown. Put a farmer on, or paint a smaller field."
                : $"{name} is {tiles} tiles of field and {Hands(hands)} can sow "
                  + $"{allowance} of them. The other {tiles - allowance} will lie fallow — "
                  + "put another farmer on, or paint a smaller field.";
        }

        // A barn's pasture is said in head, and in the herdsman's trade (D597 — it said "put another forester on").
        if (workplace.Kind == JobKind.Herdsman)
        {
            int perHead = AnimalOf(workplace)?.PastureTilesPerHead ?? 1;
            return hands == 0
                ? $"{name}'s pasture has room for {tiles / perHead} head and no herdsman, so no hay will be cut for them. "
                  + "Put a herdsman on, or paint less."
                : $"{name}'s pasture has room for {tiles / perHead} head, and {Hands(hands)} can cut the hay for "
                  + $"{allowance / perHead}. A herd grown past that runs short in winter — put another herdsman on, "
                  + "or paint less.";
        }

        // ⛔ NEVER FOR A FACE SINCE D613 (Joe's call): a quarry or a mine claims the whole seam it stands by, nobody paints
        // it, and a face never runs out — the tiles past the hands are where a worker stands, not work undone. Staffing is
        // the idle note's to say (`WhyTheFaceIsIdle`).
        if (FaceOf(workplace) is not null)
        {
            return null;
        }

        return hands == 0
            ? $"{name} has {tiles} tiles and nobody working it, so none of it will be kept. "
              + $"Put a forester on, or paint less — one pair of hands keeps "
              + $"{TilesOneWorkerKeeps(workplace)}."
            : $"{name} has {tiles} tiles and {Hands(hands)} to keep them — enough for "
              + $"{allowance}. The other {tiles - allowance} will go untended — put another "
              + "forester on, or paint less.";
    }

    /// <summary>"1 pair of hands" / "2 pairs of hands", so the sentences read as English.</summary>
    private static string Hands(int hands) =>
        hands == 1 ? "1 pair of hands" : $"{hands} pairs of hands";

    /// <summary>
    /// Give one tile of ground to a workplace, and say so if it is now more than its
    /// hands can keep.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A warning, never a refusal</b> (D86, and D43's rule for a site that is merely
    /// far). Painting big and hiring afterwards is an ordinary way to play, and a brush that
    /// stopped at the current headcount would make the player fight the staffing control
    /// with every stroke.
    /// </para>
    /// <para>
    /// <b>Ground already held by another building is left alone and reported</b>, so a
    /// careless drag across the valley cannot quietly unstaff somebody else's hut. The
    /// caller decides how loudly to say it: this returns a verdict per tile, and D42
    /// settled that a brush speaks <em>once per stroke</em>.
    /// </para>
    /// <para>
    /// <b>Water is never painted</b>, matching <see cref="PaintResidential(GridPos)"/> — the shape
    /// the player gets is the shape they can actually use.
    /// </para>
    /// </remarks>
    /// <summary>Whether this workplace could be given this tile — pure (D198).</summary>
    /// <remarks>
    /// The preview's door and the paint's — see <see cref="CanPaintResidential"/>. <b>The
    /// overstretch warning is deliberately not here</b>: it is about the workplace's total
    /// ground rather than about this tile, so it belongs to the stroke rather than to the ghost,
    /// and <see cref="OverstretchedNote"/> stays its single author.
    /// </remarks>
    public PlacementVerdict CanPaintWorkGround(Workplace workplace, GridPos tile)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        if (Map.TerrainAt(tile) == Terrain.Water)
        {
            return PlacementVerdict.No("Nobody can work the water.");
        }

        // ⭐ A QUARRY IS CUT INTO ROCK (Joe, D434), A MINE INTO AN IRON SEAM (D449) — and only its
        // seam takes its paint, said in words so the player learns the rule from the brush rather
        // than from an idle building.
        if (FaceOf(workplace) is Terrain face && Map.TerrainAt(tile) != face)
        {
            string building = ABuildingFor(workplace.Kind);
            return PlacementVerdict.No(
                $"{char.ToUpperInvariant(building[0])}{building[1..]} works {Describe(face)} — this is "
                + $"{Describe(Map.TerrainAt(tile))}.");
        }

        // ⭐ AND ONLY THE SEAM IT STANDS BY (Joe, D540: *"yes"* to Q2; widened in D561). Otherwise the placement rule is a
        // formality — stand beside one stray rock, then paint the big seam across the valley, which is the walk the rule
        // exists to stop. Until D561 this was the placement diamond itself, 2 tiles of the building's one tile (D541): a
        // quarry beside an outcrop of thirty tiles could paint four of them. Joe: *"the volume of give-able ground for iron
        // and stone nodes ... doesn't seem to line up very well with the map and the stone one is very small."* So: the
        // seam with a tile in that diamond, ALL of it (`SimWorld.Seams.cs`), and no other.
        if (BuildingKindOf(workplace) is BuildingKind works
            && BuildingsCatalog[works]?.MustBeNear is NearRule near)
        {
            string bare = WithoutArticle(Describe(near.Terrain));
            if (!IsOnASeamItStandsBy(workplace, near, tile))
            {
                return PlacementVerdict.No(
                    $"Not the seam the {BuildingsCatalog[works]!.Name} stands by — it works the {bare} within {near.Tiles} "
                    + $"tiles of it, and all the {bare} joined to that.");
            }

            if (!TravelCost.CanReach(FirstHomeOrFoundingSite(), tile))
            {
                return PlacementVerdict.No(CutOff(bare, JobsCatalog.PluralOf(workplace.Kind)));
            }
        }

        // ⛔ A FENCED PASTURE IS LOCKED (D598, `livestock.md §0.2.3` rule 3) — take the fence down to change it.
        if (WhyThePastureIsLocked(workplace) is string locked)
        {
            return PlacementVerdict.No(locked);
        }

        // ⛔ A FIELD IS NEVER PAINTED ON A SEAM (Joe, B4, D491): the stroke goes round it. Trees are
        // the laborers' to clear (`AfterGivingGround`); stone and iron are dug or destroyed first,
        // and the cleared ground is grass the brush then takes.
        if (workplace.Kind is JobKind.Farmer or JobKind.Herdsman && TerrainRules.IsSeam(Map.TerrainAt(tile)))
        {
            return PlacementVerdict.No("Not on a seam — clear it first.");
        }

        // ⛔ NOR A FIELD OR A PASTURE ON STEEP GROUND (D814, Joe: "farm fields or livestock fields"). A quarry, a mine and the
        // woods are worked on any slope, as they were: a face is cut into a hillside.
        if (workplace.Kind is JobKind.Farmer or JobKind.Herdsman && TooSteepToBuild(tile))
        {
            return PlacementVerdict.No(TooSteepSentence);
        }

        int owner = Zones.WorkGroundOwner(tile);
        if (owner != 0 && owner != workplace.Id)
        {
            Workplace? other = FindWorkplace(owner);
            return PlacementVerdict.No(
                other is null
                    ? "That ground is already spoken for."
                    : $"That ground belongs to {other.Name}.");
        }

        // ⛔ NOT IN SOMEBODY'S YARD (D404). A yard is walled and gated now, and a field painted
        // inside one is ground its farmer reaches only through a family's gate — the fixture's
        // farm was given five of the Fletchers' yard tiles and reaped two tiles in four years.
        if (WhoseYard(tile) is string yard)
        {
            return PlacementVerdict.No($"That is {yard} yard.");
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// "the Fletchers'" if this tile is in a household's plot, else null (D404) — the one
    /// sentence the yard refusals share.
    /// </summary>
    private string? WhoseYard(GridPos tile)
    {
        int plot = Zones.PlotOwner(tile);
        if (plot == 0)
        {
            return null;
        }

        return FindHousehold(plot) is Household family ? $"the {family.Name}s'" : "somebody's";
    }

    public PlacementVerdict PaintWorkGround(Workplace workplace, GridPos tile)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        PlacementVerdict verdict = CanPaintWorkGround(workplace, tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetWorkGround(tile, workplace.Id);
        AfterGivingGround(workplace, tile);

        return OverstretchedNote(workplace) is string whole
            ? PlacementVerdict.Yes(whole)
            : PlacementVerdict.Fine;
    }

    /// <summary>
    /// ⭐⭐ The same act, at the resolution the brush now works in (D336).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The VERDICT is asked of the tile and the PAINT is laid on the sub-tile</b>, and that
    /// split is the whole design. Whether ground may be painted is a question about terrain, and
    /// terrain is tiled — *a quarter of a tile is not under water on its own.* Where the player
    /// chose to paint is finer than that, and it is the only thing that got finer.
    /// </remarks>
    public PlacementVerdict PaintWorkGround(Workplace workplace, SubTile at)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        PlacementVerdict verdict = CanPaintWorkGround(workplace, at.Tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        if (!Zones.SetWorkGround(at, workplace.Id))
        {
            return verdict;
        }

        // ⛔⛔ ONLY ONCE THE TILE IS HELD (D350). This ploughed on the FIRST quarter while the farm
        // held nothing until the eighth, so every tile a brush grazed became a field the farm did
        // not work — Joe, with a screenshot of furrows a full tile past his paint: *"the farm field
        // is built outside of its painted area."* ⭐ Since D352 the hold IS the first quarter (a
        // farm works every tile it has any paint on, and the harvest is in proportion), so the gate
        // is the same question asked once rather than two thresholds that can drift apart.
        if (Zones.Holds(workplace.Id, at.Tile))
        {
            AfterGivingGround(workplace, at.Tile);
        }

        return OverstretchedNote(workplace) is string note
            ? PlacementVerdict.Yes(note)
            : PlacementVerdict.Fine;
    }

    /// <summary>What giving a farm ground does to the ground itself.</summary>
    private void AfterGivingGround(Workplace workplace, GridPos tile)
    {
        // ⭐ A FARM BREAKS THE GROUND IT IS GIVEN, AND THE PLAYER SEES THE FIELD APPEAR.
        //
        // The one thing a farm's brush does that a forester's does not, and it is here rather
        // than in the farmer's work for a legibility reason (§1.1): paint a field in autumn and
        // nothing would happen until the following spring, so the player would have no way to
        // tell a farm they had given ground from one they had not.
        //
        // ⚠️ It is not load-bearing, deliberately. Sowing takes `Grass` as readily as `Field`
        // (`IsSowable`), so a tile this could not plough joins the field once it is cleared.
        // The plough is what the player can see; the sowing is what is true.
        if (workplace.Kind != JobKind.Farmer)
        {
            return;
        }

        Plough(tile);

        // ⭐ AND THE LABORERS CLEAR ITS TREES (Joe, B4, D491) — D100's rule for a building's site,
        // for a field: the village marks the wood, and the harvest errand it already walks takes
        // it (first after the building sites, `NearestHarvest`). Nothing marked them before; the
        // comment here assumed somebody would, and measured, 11 of 12 trees still stood at year 3.
        if (Map.TerrainAt(tile) == Terrain.Forest)
        {
            Zones.SetHarvest(tile, true);
        }
    }

    /// <summary>
    /// ⭐⭐ What taking a farm's ground back does to the ground itself — <b>the plough, run
    /// backwards</b> (D350).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"'removing' farm land leaves a field (right click while painting) that can't be
    /// removed."*</b> Nothing had ever turned a <see cref="Terrain.Field"/> back to grass, so the
    /// brush's take-back and a farmhouse's demolition each left furrows standing on ground nobody
    /// owned, for ever. D84's rule for a dug seam — <em>no scar</em> — applied to a field: ground
    /// the village stops working is ground again.
    /// </para>
    /// <para>
    /// <b>A standing crop goes with it, and the tile forgets what it grew.</b> A sown or ripe tile
    /// the farm no longer holds would never be reaped and would rot to a bare field at winter — a
    /// field that then stands for ever. <c>CropSystem.Rot</c> keeps the crop id so *"a field
    /// remembers what it grows"*; a field that is not there any more has nothing to remember.
    /// The stroke counts what it gave up and says so once (<c>VillageMap.PaintAround</c>).
    /// </para>
    /// <para>
    /// Through <see cref="SetTerrain"/> like every change of ground (D85), so the routes, the hut
    /// rings and the view's bake all hear about it by the one door.
    /// </para>
    /// </remarks>
    private void AfterTakingGround(Workplace workplace, GridPos tile)
    {
        if (workplace.Kind != JobKind.Farmer)
        {
            return;
        }

        Terrain was = Map.TerrainAt(tile);
        if (was == Terrain.Field || IsStandingCrop(was))
        {
            SetTerrain(tile, Terrain.Grass);
            Map.SetCrop(tile, 0);
        }

        // The clearing mark the giving laid goes with the ground (B4): a wood no farm wants is
        // not the laborers' to fell. ⚠️ A mark the player laid there themselves goes too — the
        // two are one bit, and a field's own wood is the only reason either would be there.
        if (was == Terrain.Forest)
        {
            Zones.SetHarvest(tile, false);
        }
    }

    /// <summary>Take one sub-tile of ground back from a workplace (D336).</summary>
    public bool EraseWorkGround(Workplace workplace, SubTile at)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!CanEraseWorkGround(workplace, at.Tile).Allowed || !Zones.SetWorkGround(at, 0))
        {
            return false;
        }

        // ⭐ The mirror of the plough gate above: the field goes when the HOLD goes — the last
        // quarter rubbed out (D352); a nibbled edge is still a field.
        if (!Zones.Holds(workplace.Id, at.Tile))
        {
            AfterTakingGround(workplace, at.Tile);
        }

        return true;
    }

    /// <summary>Take one tile of ground back from a workplace.</summary>
    public bool EraseWorkGround(Workplace workplace, GridPos tile)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!CanEraseWorkGround(workplace, tile).Allowed || !Zones.SetWorkGround(tile, 0))
        {
            return false;
        }

        AfterTakingGround(workplace, tile);
        return true;
    }

    // ---------------------------------------------------------------
    //  The harvest brush (D87)
    // ---------------------------------------------------------------

    /// <summary>
    /// Paint one tile as somewhere the village means to take what is standing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Painting harvest is <em>taking</em>; a forester's ground is <em>keeping</em></b>
    /// (D87). This is the brush the opening runs on: the founders mark the trees they mean
    /// to fell, and the hands no workplace wants go and fell them. The forester's hut is
    /// what answers running out, and it comes later on purpose — the pressure first, the
    /// sustainable answer second, which is the argument §12.7 already makes about planting.
    /// </para>
    /// <para>
    /// <b>Permissive about where and firm about what</b>, like
    /// <see cref="PaintResidential(GridPos)"/>: a tile with nothing on it to take is simply never
    /// painted, so the shape the player gets is work that actually exists rather than a
    /// promise the village cannot keep.
    /// </para>
    /// </remarks>
    /// <summary>Whether this tile would take harvest paint — pure (D198).</summary>
    /// <remarks>
    /// <b>The preview's door, and the paint's</b> — see <see cref="CanPaintResidential"/> for why
    /// the split exists. <b>This is the brush where it matters most</b>: the mode is a filter
    /// (D90), so half the tiles under a stroke routinely refuse it, and *"the brush is set to
    /// fell trees and that is a stone seam"* is a sentence the player should be able to see
    /// coming rather than discover by clicking.
    /// </remarks>
    public PlacementVerdict CanPaintHarvest(
        GridPos tile, HarvestBrush brush = HarvestBrush.Everything)
    {
        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        Goods? standing = TerrainRules.Yields(Map.TerrainAt(tile));
        if (standing is null)
        {
            return PlacementVerdict.No("There is nothing standing there to take.");
        }

        // One instruction per tile (D493): a red mark is taken back with the destroy brush's
        // right-click, not painted over in orange.
        if (Zones.IsDestroy(tile))
        {
            return PlacementVerdict.No("That is marked to be destroyed — take the mark back first.");
        }

        if (IsFace(tile))
        {
            Workplace holder = FindWorkplace(Zones.WorkGroundOwner(tile))!;
            return PlacementVerdict.No(
                $"That {FaceWord(Map.TerrainAt(tile))} is the {BuildingNameFor(holder.Kind)}'s — it is "
                + "worked there, never cleared.");
        }

        Goods? takes = WhatTheBrushTakes(brush);
        return takes is not null && standing.Value != takes.Value
            ? PlacementVerdict.No(
                $"The brush is set to {Describe(brush)}, and that is {Describe(standing.Value)}.")
            : PlacementVerdict.Fine;
    }

    /// <remarks>
    /// ⭐ <b>THE MODE IS A FILTER AND IS THEN FORGOTTEN</b> (D90, Joe's call of two). A marked
    /// tile is simply marked; what a laborer gets from it is whatever is standing there. So
    /// *"clear the stone and leave the wood"* works by the wood never taking the paint, rather
    /// than by storing three layers and letting a tile be marked for a good it does not have.
    /// <para>
    /// <b>The whole test lives in <see cref="CanPaintHarvest"/></b>, so the preview under the
    /// cursor and the paint under the click are the same answer (D198).
    /// </para>
    /// </remarks>
    public PlacementVerdict PaintHarvest(GridPos tile, HarvestBrush brush = HarvestBrush.Everything)
    {
        PlacementVerdict verdict = CanPaintHarvest(tile, brush);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetHarvest(tile, true);
        return WithTheLastRockWarning(verdict, tile);
    }

    /// <summary>
    /// ⭐⭐ The same act, at the resolution the brush now works in (D336).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The VERDICT is asked of the tile and the PAINT is laid on the sub-tile</b>, and that
    /// split is the whole design. Whether ground may be painted is a question about terrain, and
    /// terrain is tiled — *a quarter of a tile is not under water on its own.* Where the player
    /// chose to paint is finer than that, and it is the only thing that got finer.
    /// </remarks>
    public PlacementVerdict PaintHarvest(SubTile at, HarvestBrush brush = HarvestBrush.Everything)
    {
        PlacementVerdict verdict = CanPaintHarvest(at.Tile, brush);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetHarvest(at, true);
        return WithTheLastRockWarning(verdict, at.Tile);
    }

    /// <summary>
    /// ⭐ The stroke that marks the last rock the village can walk to says so (`quarry.md §3.8`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A quarry is cut only into rock (D434) and a laborer clears rock for good (D84), so a valley
    /// whose reachable rock is all marked is a valley that can never quarry. **A warning, never a
    /// refusal** — D86's shape: a player who clears it anyway has decided, and now knows.
    /// </para>
    /// <para>
    /// ⛔ Asked only when the tile is rock, and it stops at the first other rock it finds — so a
    /// stroke over trees costs nothing and a valley with rock left pays for a handful of tiles.
    /// Reach is one cached field toward the founding site (<c>Cost(rock, founding)</c>), never a
    /// field per tile. It is asked at the stroke, never per tick.
    /// </para>
    /// </remarks>
    private PlacementVerdict WithTheLastRockWarning(PlacementVerdict verdict, GridPos tile)
    {
        // ⭐ ROCK AND IRON ALIKE SINCE D449 (`iron-mine.md §3.5`): any seam a trade works as a face
        // is a seam a valley can strand itself out of.
        Terrain seam = Map.TerrainAt(tile);
        if (TheTradeThatWorks(seam) is not JobKind trade || AnyOtherSeamLeftToReach(tile, seam))
        {
            return verdict;
        }

        return PlacementVerdict.Yes(
            $"This is the last {FaceWord(seam)} the village can reach. Cleared, it is gone for good — "
            + $"and {ABuildingFor(trade)} can only be cut into {Describe(seam)}.");
    }

    /// <summary>The trade that works this seam as a face, or null — the first by id.</summary>
    private JobKind? TheTradeThatWorks(Terrain seam)
    {
        for (int id = 0; id < JobsCatalog.Count; id++)
        {
            if (JobsCatalog.FaceOf((JobKind)id) == seam)
            {
                return (JobKind)id;
            }
        }

        return null;
    }

    /// <summary>Whether any of this seam the village can walk to is left unmarked, besides this tile.</summary>
    private bool AnyOtherSeamLeftToReach(GridPos except, Terrain seam)
    {
        for (int i = 0; i < Map.Tiles.Count; i++)
        {
            if (Map.Tiles[i] != seam)
            {
                continue;
            }

            GridPos at = Zones.PositionOf(i);
            if (at != except
                && !Zones.IsHarvest(at)
                && !Zones.IsDestroy(at)
                && TravelCost.Cost(at, Map.FoundingSite) != TravelCostField.Unreachable)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The good a brush setting will accept, or null for "anything".</summary>
    private static Goods? WhatTheBrushTakes(HarvestBrush brush) => brush switch
    {
        HarvestBrush.Trees => Goods.Logs,
        HarvestBrush.Stone => Goods.Stone,
        HarvestBrush.Iron => Goods.Iron,
        _ => null,
    };

    private static string Describe(HarvestBrush brush) => brush switch
    {
        HarvestBrush.Trees => "fell trees",
        HarvestBrush.Stone => "clear stone",
        HarvestBrush.Iron => "dig iron",
        _ => "clear everything",
    };

    // ⭐ Was a switch naming three goods; the words live in the row now (D210). The fallback to
    // the good's own name is preserved inside `SourceNameOf`, so every sentence this writes is
    // unchanged.
    private string Describe(Goods goods) => GoodsCatalog.SourceNameOf(goods);

    /// <summary>
    /// ⛔⛔ Take the harvest mark off ground a building now stands on — <b>and this
    /// is NOT a reversal of D127</b> (D344).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, at an orange smudge he had not painted: *"is that the area the laborers cleared to
    /// be able to build the gatherers hut? i didnt mark it for harvest… lets solve for this
    /// thing that shouldn't even show up."*</b> D100 paints a tile for harvest when a building is
    /// marked on ground that yields something, so the laborers clear the site — *the village
    /// asked for that, not the player* — and until now **nothing ever took it off again.**
    /// </para>
    /// <para>
    /// ⛔ <b>D127 is the reason this needs an argument at all.</b> That decision — Joe's
    /// — is that cleared painted ground keeps its mark, because *"with regrowth, a bare
    /// painted tile is not finished work, it is work that is waiting."* **That reasoning is about
    /// ground that will grow back.** Nothing grows back under a building: the tile is occupied
    /// for as long as the building stands, so a harvest mark on it can never again mean work
    /// waiting. ⭐ *It is inert, and that is why removing it needs no provenance and cannot
    /// erase a standing order the player meant.*
    /// </para>
    /// <para>
    /// ⚠️ <b>Every covered tile, not just the anchor</b>, though D100 only ever paints
    /// the anchor. The superset is free and it is correct: none of a building's ground can be
    /// harvested while it stands there.
    /// </para>
    /// </remarks>
    private void RetireTheClearingMark(Footprint shape)
    {
        foreach (GridPos tile in shape.CoveredTiles())
        {
            Zones.SetHarvest(tile, false);
        }
    }

    /// <summary>Un-paint a tile the village had meant to clear.</summary>
    public bool EraseHarvest(GridPos tile) => Zones.SetHarvest(tile, false);

    /// <summary>Rub out one sub-tile of the marking (D336).</summary>
    public bool EraseHarvest(SubTile at) => Zones.SetHarvest(at, false);

    // ---------------------------------------------------------------
    //  The destroy brush (D493, `specs/destroy-brush.md §3.1–§3.2`)
    // ---------------------------------------------------------------

    /// <summary>What the destroy brush takes: a tree, a sapling, a rock or an iron seam.</summary>
    public static bool IsDestroyable(Terrain terrain) =>
        terrain is Terrain.Forest or Terrain.Sapling or Terrain.Rock or Terrain.IronDeposit;

    /// <summary>Whether this tile would take the destroy brush — pure (D198), the preview's door and the paint's.</summary>
    /// <remarks>
    /// <b>The red brush MARKS; the village does the work</b> (Joe's call, D491 — D100's rule: the
    /// village clears the ground, not the player). Refused: outside, a tile something stands on,
    /// a quarry's or mine's working face, and ground with nothing on it to destroy (water and a
    /// field included — taking a farm's ground back already returns it to grass).
    /// </remarks>
    public PlacementVerdict CanPaintDestroy(GridPos tile)
    {
        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        if (SomethingStandsAt(tile))
        {
            return PlacementVerdict.No("Something stands there — demolish it first.");
        }

        if (IsFace(tile))
        {
            Workplace holder = FindWorkplace(Zones.WorkGroundOwner(tile))!;
            return PlacementVerdict.No(
                $"That {FaceWord(Map.TerrainAt(tile))} is the {BuildingNameFor(holder.Kind)}'s — take it back "
                + "from the building first.");
        }

        return IsDestroyable(Map.TerrainAt(tile))
            ? PlacementVerdict.Fine
            : PlacementVerdict.No("There is nothing there to destroy.");
    }

    /// <summary>Mark one tile for the village to destroy what stands on it.</summary>
    public PlacementVerdict PaintDestroy(GridPos tile)
    {
        PlacementVerdict verdict = CanPaintDestroy(tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        // ⭐ The red brush overrides the orange (D493): one instruction per tile, the later one —
        // a tree marked both to fell and to destroy would ask a laborer to keep the logs and lose them.
        Zones.SetHarvest(tile, false);
        Zones.SetDestroy(tile, true);
        return WithTheLastRockWarning(verdict, tile);
    }

    /// <summary>The same at the brush's resolution (D336): the verdict of the tile, the mark on the sub-tile.</summary>
    public PlacementVerdict PaintDestroy(SubTile at)
    {
        PlacementVerdict verdict = CanPaintDestroy(at.Tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetHarvest(at, false);
        Zones.SetDestroy(at, true);
        return WithTheLastRockWarning(verdict, at.Tile);
    }

    /// <summary>Take a destroy mark back off one tile.</summary>
    public bool EraseDestroy(GridPos tile) => Zones.SetDestroy(tile, false);

    /// <summary>Take a destroy mark back off one sub-tile (D336).</summary>
    public bool EraseDestroy(SubTile at) => Zones.SetDestroy(at, false);

    /// <summary>
    /// ⭐ Destroy what stands on a tile — <b>the goods are lost, and the ground is laid bare</b>
    /// (Joe, B4: *"the village loses the goods"*; *"trees do not grow back"*). A laborer's work,
    /// called when their errand ends (<c>BehaviorSystem</c>, <c>Clearing</c>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>No counter moves</b>: not <see cref="LogsEverFelled"/>, not <see cref="StoneEverDug"/>,
    /// not <see cref="IronEverDug"/>. The quarry and the smith are earned by digging (`quarry.md
    /// §3.2`); a brush that unlocked them by deleting seams would be a shortcut round the knowledge
    /// tree (Non-Negotiable 1, DESIGN §2.7).
    /// </para>
    /// <para>
    /// Laid bare, the tile never seeds again (<see cref="GeneratedMap.IsLaidBare"/>) until a
    /// forester plants it. On a farm's ground it is ploughed at once, as a felled farm tree is
    /// (D491). The mark retires through <see cref="SetTerrain"/>: grass has nothing to destroy.
    /// </para>
    /// </remarks>
    /// <returns>Whether anything was destroyed — false if the tile had nothing left on it.</returns>
    public bool Destroy(GridPos tile)
    {
        if (!IsDestroyable(Map.TerrainAt(tile)))
        {
            Zones.SetDestroy(tile, false);
            return false;
        }

        SetTerrain(tile, Terrain.Grass);
        Map.LayBare(tile);

        if (IsFarmGround(tile))
        {
            Zones.SetHarvest(tile, false);
            Plough(tile);
        }

        return true;
    }

    /// <summary>
    /// Whether a tile has been cleared of everything standing on it — so a site here may be
    /// worked (D101).
    /// </summary>
    /// <remarks>
    /// <b>The inverse of <see cref="HasSomethingToHarvest"/>, and named for the question its
    /// callers are actually asking.</b> A builder does not want to know whether there is a
    /// harvest here; they want to know whether they can start. Two readings of one fact, and
    /// the reason both exist is that <c>!HasSomethingToHarvest(x)</c> at a building call site
    /// is the sort of double negative somebody eventually gets backwards.
    /// </remarks>
    public bool GroundIsClearAt(GridPos tile) => !HasSomethingToHarvest(tile);

    /// <summary>
    /// ⭐ Whether EVERY tile this building covers is clear — so a site may be worked (D101, every
    /// tile: B5, D497, `footprints.md §7`).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Not <c>GroundIsClearAt(site.Tile)</c>, which is what every gate asked</b> while
    /// buildings were one tile — and went on asking once a house was two (D386). Measured in D496:
    /// 30 of 80 houses stood on a tree or rock that never went. Asks the workplace's kept tiles,
    /// so a builder's per-tick question costs a lookup a tile.
    /// </remarks>
    public bool FootprintIsClear(Workplace site) => FirstTileStandingUnder(site) is null;

    /// <summary>The first tile under a building, in footprint order, with something still standing on it.</summary>
    internal GridPos? FirstTileStandingUnder(Workplace site)
    {
        ArgumentNullException.ThrowIfNull(site);

        // ⭐ A BRIDGE NEVER WAITS ON ITS BANK (D546): trees and rock are walkable, so an abutment needs no
        // clearing and nobody is asked to clear it — a wooded bank would otherwise hold its builders for ever.
        if (IsABridgeSite(site))
        {
            return null;
        }

        // ⭐ NOR DOES A REPAIR (D555): it stands on the building it mends, whose ground was cleared when it went up —
        // and a bridge's repair stands on a bank, which may be wooded and is walkable as it is. Nor a house's rebuild (D721).
        if (StandsOnABuilding(site))
        {
            return null;
        }

        // ⭐ NOR A STRETCH OF ROAD (W9): it is staked only on open ground, and a tile that grew a sapling since is passed over.
        if (IsAPavingSite(site))
        {
            return null;
        }

        IReadOnlyList<GridPos> covered = site.CoveredTiles;
        for (int i = 0; i < covered.Count; i++)
        {
            if (HasSomethingToHarvest(covered[i]))
            {
                return covered[i];
            }
        }

        return null;
    }

    private bool AllClear(List<GridPos> tiles)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            if (HasSomethingToHarvest(tiles[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// ⭐ Mark every tile a building will cover for clearing — the one door D100's promise goes
    /// through, for a site, a house and a move (B5, D497). True if anything was standing.
    /// </summary>
    /// <remarks>
    /// <i>"The village clears the ground, the player does not have to"</i> (Joe, D100) — written for
    /// a one-tile building and painted on the anchor only, so the far half of every house and the
    /// other three tiles of every granary were never asked for.
    /// </remarks>
    private bool AskForTheGroundUnder(Footprint footprint)
    {
        bool anything = false;
        List<GridPos> covered = footprint.CoveredTiles();
        for (int i = 0; i < covered.Count; i++)
        {
            if (HasSomethingToHarvest(covered[i]))
            {
                Zones.SetHarvest(covered[i], true);
                anything = true;
            }
        }

        return anything;
    }

    /// <summary>Whether a tile holds anything a laborer could take.</summary>
    /// <remarks>
    /// <para>
    /// <b>One question, so a new harvestable terrain is answered here and nowhere else.</b>
    /// Forest, stone seams and iron seams — <c>TerrainRules.Yields</c> is the list. This is
    /// deliberately the same shape as <c>TerrainRules.IsPassable</c> — the seam D76 spent
    /// five instalments learning to recognise.
    /// </para>
    /// <para>
    /// ⚠️ <b>It said <em>"only forest today; stone and iron are D84's finite deposits and land
    /// next"</em> until D211</b>, and that stopped being true the day the seams shipped. It is
    /// recorded rather than quietly deleted because the stale sentence was read as evidence
    /// while `goods-catalog.md §4.0` was working out whether a villager could reach a seam at
    /// all — <b>a comment that lies is worse than no comment, because it is believed at exactly
    /// the moment somebody is orienting.</b>
    /// </para>
    /// </remarks>
    public bool HasSomethingToHarvest(GridPos tile) =>
        TerrainRules.Yields(Map.TerrainAt(tile)) is not null;

    /// <summary>
    /// The nearest tile the village has asked to be cleared, or null if there are none.
    /// </summary>
    /// <remarks>
    /// <b>Measured from where the villager is standing, not from home.</b> A laborer holds
    /// no job, so this is an errand rather than a commute — there is no daily walk for it to
    /// flicker against, and taking the nearest tree to hand is what a person would do.
    /// Walked in a fixed order so two runs pick the same tree.
    /// </remarks>
    public GridPos? NearestHarvest(GridPos from) => NearestHarvest(from, out _);

    /// <summary>
    /// The nearest tile to clear, and — when there is none — <b>the good a limit held back</b>.
    /// </summary>
    /// <remarks>
    /// <b>The out-parameter is for the sentence, not for the decision</b> (D212, METHODOLOGY §4:
    /// every refusal writes its own reason). A laborer who walks past a painted seam because the
    /// village already has enough stone must be able to say so, and working that out afterwards
    /// would mean a second scan of the painted tiles for every idle adult on every tick. This
    /// scan already knows.
    /// </remarks>
    public GridPos? NearestHarvest(GridPos from, out Goods? heldBackBy)
    {
        heldBackBy = null;
        // ⭐ NOTHING PAINTED, NOTHING TO SCAN — and this line is not an optimisation, it
        // is the difference between the feature being free and being ruinous. This is
        // asked by every able adult who has nothing else to do, every tick, and the scan
        // below walks the whole valley: 9,600 tiles × everybody idle × every tick. The
        // full suite went from four minutes to over ten the moment laborers could clear,
        // in a suite where almost nothing paints anything.
        //
        // A village that has never used the brush now pays one integer compare, which is
        // the same argument the sparse hashing makes one file over: a feature nobody has
        // switched on should cost nothing at all.
        if (Zones.HarvestTiles == 0 && Zones.DestroyTiles == 0)
        {
            return null;
        }

        // ⭐ A FOOTPRINT SOMEBODY IS WAITING ON COMES FIRST, BECAUSE NEAREST-FIRST NEVER GETS
        // TO IT. D100 paints a marked building's tile for harvest and promises *the village
        // clears the ground, the player does not have to*; D127 then made the paint a standing
        // instruction whose wood grows back, so every tile nearer than the footprint returns as
        // work before the footprint is ever reached. Measured on the shipped opening: a
        // gatherer's hut marked eight tiles out in real woodland is still standing on Forest
        // after forty years, while the panel says "the ground it stands on is still being
        // cleared" — a sentence that was never going to come true.
        //
        // ⚠️ WALKED FROM THE BUILDINGS, NOT FROM THE PAINT, and that is a cost decision rather
        // than a style one. Asking "is a building waiting on this tile?" inside the scan below
        // is the whole workplace list per painted tile per idle adult per tick, which is the
        // ruin this method's own comment already warns about. A village has a handful of
        // unraised buildings and hundreds of painted tiles, so the short list is the one to
        // walk.
        GridPos? blocked = NextFootprintToClear(from);
        if (blocked is not null)
        {
            return blocked;
        }

        GridPos? best = null;
        int bestCost = int.MaxValue;
        GridPos? needed = null;
        int neededCost = int.MaxValue;
        GridPos? farm = null;
        int farmCost = int.MaxValue;

        // ⭐ WHAT THE VILLAGE HAS ENOUGH OF, ASKED ONCE (D212). A limit is a ceiling on
        // production (D62), and clearing painted ground is production — it was simply the one
        // producer nobody had wired the control to.
        //
        // ⚠️ COMPUTED HERE RATHER THAN PER TILE, and that is not tidiness. `MayTake` sums a good
        // across every store that accepts it, and the loop below runs over every painted tile
        // for every idle adult on every tick — the exact ruin this method's own comments above
        // are about. One pass over the goods, then an array lookup per tile.
        //
        // ⛔ AND `AnySet` IS THE EARLY-OUT THAT KEEPS THE FEATURE FREE. A village that has never
        // opened the control pays one boolean, which is the argument the sparse hashing and the
        // `HarvestTiles == 0` line above both make: a feature nobody has switched on should cost
        // nothing at all. It is also why no golden moves for this — `null` is the default and
        // means *"the player has not said"*.
        bool[]? enoughOf = null;
        if (StockLimits.AnySet)
        {
            enoughOf = new bool[GoodsCatalog.Count];
            for (int g = 0; g < enoughOf.Length; g++)
            {
                enoughOf[g] = !MayTake((Goods)g);
            }
        }

        // ⭐⭐ WHAT A BUILDING IS WAITING ON COMES BEFORE WHAT IS MERELY NEAREST (D215).
        //
        // **This is `NextFootprintToClear`'s exception, one good over, and its comment already
        // wrote the reason: *"nearest-first never gets to it."*** Stone sits on a ring fourteen
        // tiles out by design (*"STONE NEAR, IRON FAR"*), while a village paints its trees on its
        // doorstep and the wood **grows back** (D126) — so there is always something cheaper to
        // walk to, for ever. Measured on the shipped opening with both painted: **one seam of
        // four cleared in five years and not one stone reaching a store**, while the huts that
        // needed three of it stayed sites and everybody froze.
        //
        // ⚠️ ONLY WHEN NOTHING IN STORE CAN SERVE IT. If a warehouse already holds the stone, a
        // builder fetches it and this is not clearing work at all — the rule is *"the village
        // cannot otherwise get this"*, not *"a site wants this"*, which would send laborers to
        // the rock every time a granary was marked.
        bool[]? waitedOn = null;

        // ⭐ AND A FARM'S TREES BEFORE WHAT IS MERELY NEAREST (B4, D491) — the same argument a third
        // time: the field is waiting on them, and nearer painted wood grows back for ever (D126).
        // The farms are asked here, from the short list, for the cost reason the footprint branch
        // gives: never "whose ground is this?" walked per painted tile.
        List<int>? farms = null;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Farmer && !Workplaces[i].IsSite)
            {
                farms ??= new List<int>();
                farms.Add(Workplaces[i].Id);
            }

            if (Workplaces[i].Construction is not { IsFinished: false } plan
                || !FootprintIsClear(Workplaces[i]))
            {
                continue;
            }

            for (int m = 0; m < plan.Recipe.Materials.Count; m++)
            {
                Goods wants = plan.Recipe.Materials[m].Goods;
                if (plan.StillNeeded(wants) <= 0 || AnyStoreHolding(wants))
                {
                    continue;
                }

                waitedOn ??= new bool[GoodsCatalog.Count];
                waitedOn[(int)wants] = true;
            }
        }

        // ⭐ THE PAINTED TILES THEMSELVES, NOT THE WHOLE VALLEY (`forests-and-gathering.md`).
        // This walked all 9,600 tiles, guarded by the early-out above — which was enough while
        // almost no village painted anything. A WOODED VALLEY BROKE THAT: every house the
        // village sites now lands on trees and paints itself for clearing (D100), so the guard
        // stopped firing for anybody and the full scan came back. Measured: the twelve-seed arm
        // went from about three minutes to six.
        //
        // The list is in map order, so ties break exactly as they did and no golden moves for
        // what is meant to be a pure speed-up. Copied first because un-painting a spent tile
        // edits the list underneath us.
        var painted = new List<int>(Zones.PaintedHarvest);

        for (int i = 0; i < painted.Count; i++)
        {
            GridPos at = Zones.PositionOf(painted[i]);

            // ⭐ SKIPPED, NOT UN-PAINTED (Joe, D127). Empty painted ground used to have its
            // paint taken off here, on the reasoning that a tree already gone stops being
            // work. **That was true only while nothing grew back.** With regrowth, a bare
            // painted tile is not finished work — it is work that is waiting, and the wood
            // will be standing on it again within the year.
            //
            // So the village passes it over this tick and comes back when there is
            // something there. A sapling answers no here too, which is exactly right: it is
            // left to grow up rather than cut down the season it appears.
            if (!HasSomethingToHarvest(at))
            {
                continue;
            }

            // ⛔ NEVER A FACE (D434, D449): clearing it would spend the seam a quarry or a mine works
            // for ever. Painted before the building claimed it, the paint waits.
            if (IsFace(at))
            {
                continue;
            }

            // ⭐ A farm's tree is cleared whatever the log limit says — a field waiting on its
            // ground is a building's footprint's case (D212's exception below), not production.
            if (farms is not null && farms.Contains(Zones.WorkGroundOwner(at)))
            {
                int toField = TravelCost.Cost(from, at);
                if (toField < farmCost)
                {
                    farm = at;
                    farmCost = toField;
                }

                continue;
            }

            // ⭐ AND IT IS LEFT STANDING WHEN THE VILLAGE HAS ENOUGH (D212). Skipped, never
            // un-painted — the rule D127 wrote three paragraphs up: the paint is a standing
            // instruction, so a seam the village is currently full of is *work that is waiting*
            // and it comes back the moment the stores are spent down. The player raises the
            // limit or spends the stone; the village does not forget what they asked for.
            //
            // ⛔ THE FOOTPRINT BRANCH ABOVE RETURNS BEFORE THIS, AND MUST. A building's ground
            // is cleared whatever the limit says, or the village deadlocks on its own
            // instruction: the site waits on the ground, the ground waits on the limit, and the
            // limit waits on nothing at all. Guarded by
            // `HarvestLimitTests.GroundABuildingWaitsOnIsClearedEvenAtTheLimit`.
            if (enoughOf is not null)
            {
                Goods standing = TerrainRules.Yields(Map.TerrainAt(at))!.Value;
                if (enoughOf[(int)standing])
                {
                    heldBackBy ??= standing;
                    continue;
                }
            }

            int cost = TravelCost.Cost(from, at);

            // A tile something is waiting on outranks every merely-nearer tile, and is still
            // chosen by cost among its own kind — so the village goes to the closest rock, not
            // to a random one.
            if (waitedOn is not null
                && waitedOn[(int)TerrainRules.Yields(Map.TerrainAt(at))!.Value])
            {
                if (cost < neededCost)
                {
                    needed = at;
                    neededCost = cost;
                }

                continue;
            }

            if (cost < bestCost)
            {
                best = at;
                bestCost = cost;
            }
        }

        if (needed is not null)
        {
            heldBackBy = null;
            return needed;
        }

        if (farm is not null)
        {
            heldBackBy = null;
            return farm;
        }

        // ⭐ THEN WHAT THE PLAYER MARKED TO DESTROY (D493), before ordinary harvest paint — the
        // farm's argument again: painted wood grows back for ever (D126), so a red mark ranked by
        // distance among it would wait behind a coppice that never runs out. A destroy mark is an
        // order that ends; nothing is produced, so no limit holds it back.
        if (NearestMarkedToDestroy(from) is GridPos destroy)
        {
            heldBackBy = null;
            return destroy;
        }

        // Only a refusal if it is the reason there is nothing to do. Somebody who walked past a
        // capped seam on the way to a tree is not being held back by anything.
        if (best is not null)
        {
            heldBackBy = null;
        }

        return best;
    }

    /// <summary>
    /// The tile the next building in the queue is waiting on, or null if none is blocked (D100).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Both kinds of waiting building, because both stall the same way.</b> A free building
    /// sits in <see cref="_waitingOnTheGround"/> and a costed one is a
    /// <see cref="ConstructionSite"/> that <see cref="NextBuildableSite"/> refuses while
    /// <see cref="GroundIsClearAt"/> is false — different machinery, one symptom.
    /// </para>
    /// <para>
    /// <b>⭐ THE BUILD QUEUE'S ORDER, NOT THE NEAREST ONE (Joe, D157).</b> The first version of
    /// this took the nearest blocked footprint, which is a second ordering over the same list —
    /// and <see cref="NextToBuild"/>'s own comment names *two orderings that must agree* as the
    /// shape of half the bugs in this project. So clearing defers to building: the ground gets
    /// cleared in the order the village will actually raise things, rank then id, exactly as
    /// <see cref="BuildQueue"/> sorts. A player who moves a site up the list moves its clearing
    /// with it, which is the whole point of the list.
    /// </para>
    /// <para>
    /// <b>Free buildings come before the queue, because they are not in it and everything else
    /// waits on them.</b> A pile and a builder's hut cost nothing but the ground (D96, D108) —
    /// and until the pile stands there is nowhere to put a felled log, so clearing anything
    /// else first produces timber the village cannot see (D95). Marking order among them, which
    /// is the order they were added.
    /// </para>
    /// <para>
    /// <b>The paint is still required</b>, so this is a change of priority and not of scope:
    /// <see cref="Mark(BuildingKind, GridPos)"/> puts it on, and a player who deliberately takes it off is telling
    /// the village something. What moves is only which painted tile is taken first.
    /// </para>
    /// </remarks>
    /// <summary>The nearest tile marked to destroy that still has something on it, or null (D493).</summary>
    private GridPos? NearestMarkedToDestroy(GridPos from)
    {
        if (Zones.DestroyTiles == 0)
        {
            return null;
        }

        GridPos? best = null;
        int bestCost = int.MaxValue;
        IReadOnlyList<int> marked = Zones.MarkedToDestroy;
        for (int i = 0; i < marked.Count; i++)
        {
            GridPos at = Zones.PositionOf(marked[i]);
            if (!IsDestroyable(Map.TerrainAt(at)))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost < bestCost)
            {
                best = at;
                bestCost = cost;
            }
        }

        return best;
    }

    private GridPos? NextFootprintToClear(GridPos from)
    {
        // ⭐ EVERY TILE A BUILDING COVERS, IN FOOTPRINT ORDER (B5, D497) — this asked the anchor
        // only, so the far half of a house was never anyone's errand.
        for (int i = 0; i < _waitingOnTheGround.Count; i++)
        {
            Footprint ground = FootprintOf(
                _waitingOnTheGround[i].Kind, _waitingOnTheGround[i].Position, _waitingOnTheGround[i].Facing);
            if (FirstToClearIn(ground.CoveredTiles()) is GridPos at)
            {
                return at;
            }
        }

        Workplace? head = null;
        GridPos headTile = default;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];

            // ⚠️ Reachable FROM THE VILLAGER, not from the village. The queue asks whether the
            // settlement can get there at all; this asks whether the person being sent can, and
            // a laborer who cannot walk to the head of the queue must fall through to work they
            // can reach rather than stand still.
            if (candidate.Construction is not { IsFinished: false }
                || FirstToClearIn(candidate.CoveredTiles) is not GridPos tile)
            {
                continue;
            }

            if (head is null
                || candidate.EffectiveQueueRank < head.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == head.EffectiveQueueRank
                    && candidate.Id < head.Id))
            {
                head = candidate;
                headTile = tile;
            }
        }

        return head is null ? null : headTile;

        GridPos? FirstToClearIn(IReadOnlyList<GridPos> tiles)
        {
            for (int t = 0; t < tiles.Count; t++)
            {
                GridPos at = tiles[t];
                if (Zones.IsHarvest(at) && HasSomethingToHarvest(at) && TravelCost.CanReach(from, at))
                {
                    return at;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Take what is standing on a tile: the ground is cleared and the goods come out.
    /// </summary>
    /// <remarks>
    /// <b>The tile is spent</b> — this is D84's deposit rule, and the difference between
    /// the brush and the forester's hut in one method. Terrain goes through
    /// <see cref="SetTerrain"/> so the routing cache hears about it.
    /// <para>
    /// <b>⭐ THE PAINT STAYS ON (Joe, D127).</b> It used to come off here, *because the job
    /// is done* — and with regrowth the job is not done, it is due again. A painted patch is
    /// now **a standing instruction rather than a one-off order**: the wood grows back and
    /// the village fells it again, indefinitely, which turns the harvest brush from a queue
    /// of chores into something closer to a coppice the player has designated.
    /// </para>
    /// <para>
    /// <b>Only the player takes paint off</b>, with <em>Unmark</em>. That is the whole of
    /// Joe's rule — <em>"it's up to the user to clear the paint if the area is empty"</em> —
    /// and it is the same shape as every other zone in this game: the brush says what the
    /// player wants, and the village keeps doing it until told otherwise.
    /// </para>
    /// </remarks>
    public (Goods Goods, int Amount) Harvest(GridPos tile, Villager? by = null)
    {
        Goods? yields = TerrainRules.Yields(Map.TerrainAt(tile));
        if (yields is null)
        {
            return (Goods.Logs, 0);
        }

        SetTerrain(tile, Terrain.Grass);

        // ⭐ A FARM'S TREE, FELLED, IS FIELD AT ONCE (B4, D491): the mark retires — the plough makes
        // the ground a field, which never grows back, so D127's standing instruction has nothing
        // left to stand for (the `RetireTheClearingMark` argument) — and the player sees the field
        // take the tile the moment the stump is gone, not the next spring.
        if (IsFarmGround(tile))
        {
            Zones.SetHarvest(tile, false);
            Plough(tile);
        }

        // ⭐ One number per kind of ground, and the terrain is what says which — a new harvestable
        // kind is a row in TerrainRules.Yields and a row here, not a fifth place to remember.
        // This comment asked for exactly the change D210 made: the three loose config keys it used
        // to read were used by this switch and by nothing else in the codebase.
        int amount = GoodsCatalog.YieldPerTileOf(yields.Value);

        // ⚠️ COPPICING IS A TECHNIQUE ABOUT WOOD, AND THIS METHOD IS NOT ABOUT WOOD — it hands out
        // whatever the ground yields, which is stone from a seam and iron from a deposit as
        // readily as logs from a stand. **Applying the forester's technique unconditionally here
        // would have made a master forester improve the village's QUARRY**, silently, with nothing
        // to see but a number that was slightly too good. Asked of the good rather than of the
        // caller, because the caller is the harvest brush and it does not know which trade it is
        // standing in.
        if (yields.Value == Goods.Logs)
        {
            // ⭐ And the tool in the feller's hands (D391) — applied here, before the count at the
            // stump, so `LogsEverFelled` is what actually came off the tile.
            amount = YieldFor(by, JobKind.Forester, amount);

            // Counted at the stump — the whole tile's timber, whether it is carried off or set
            // down beside it (D382; see `LogsEverFelled`) — and the workshop learned when the count crosses (D678).
            Felled(amount);
        }
        else if (yields.Value == Goods.Stone)
        {
            // ⭐ Dug by hand, the whole tile (`quarry.md §3.2`, D434) — what the quarry's unlock
            // counts. A quarry's own digs never come through here: its face is not spent.
            bool knewHow = IsUnlocked(BuildingKind.Quarry);
            StoneEverDug += amount;
            if (!knewHow && IsUnlocked(BuildingKind.Quarry))
            {
                // ⭐ A STOP, NOT A LOG LINE (Joe, D440: *"i did miss the log announcing the quarry …
                // slowing down the game to 1x and a pop-up modal"*). The gifts' moment — the view
                // slows to 1× and holds the panel until it is dismissed — but no gift: the quarry is
                // paid for, by his call.
                LearnedByDoing(
                    "The village learned to quarry",
                    $"The village has dug {StoneEverDug} stone by hand, and somebody has worked out how "
                    + "to cut a quarry into a seam. Build one beside the rock and give it the seam — a "
                    + $"quarry's face never runs out. {Clock.SeasonAndYear()}.");
            }
        }
        else if (yields.Value == Goods.Iron)
        {
            // The smithy gift's count (`tools-and-the-smith.md §9.1`).
            bool hadTheSmith = IsUnlocked(BuildingKind.Smithy);
            IronEverDug += amount;
            if (!hadTheSmith && IsUnlocked(BuildingKind.Smithy))
            {
                // ⭐ A GIFT, IN THE LIBRARY'S SHAPE (D395, D444): the materials free, the work owed,
                // the spot the player's, exactly one. And it may be the first thing learned by doing,
                // in which case it introduces the tree (D440).
                AFreeSmithyIsOwed = true;
                LearnedByDoing(
                    "The smith's craft comes to the village",
                    $"The village has dug {IronEverDug} iron by hand, and somebody knows what to do with "
                    + "it. They have gathered the timber and stone for a smithy — put it wherever you "
                    + $"like, and it will cost you nothing. {Clock.SeasonAndYear()}.");
            }
        }

        return (yields.Value, amount);
    }

    /// <summary>Place names read "a forester's hut"; sometimes one has to start a sentence.</summary>
    private static string Capitalised(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>
    /// Set or clear how much of a good the village should keep (D62).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Always obeyed, and warned about when it is below what the village needs to
    /// live.</b> That is the whole of D62's "derived floor, player ceiling": the economy goes
    /// on deriving the floor, the player sets the ceiling, and a ceiling set under the floor
    /// is a decision with a consequence rather than an error to reject. A game that refuses
    /// the player's number is arguing with them; a game that obeys it silently has killed
    /// them without saying so.
    /// </para>
    /// <para>
    /// <b>The warning fires here, once, when the limit is set</b> — not every tick the
    /// village is short. That is D42's rule about the distance warning happening per brush
    /// stroke rather than per house: one considered sentence, instead of a nag the player
    /// learns to click past.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Tell a store whether it will take a kind of goods. The one door in (D141).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: <i>"user should be able to set which materials are stored in which buildings."</i>
    /// Routed through the world rather than set on the building, for the reason
    /// <see cref="SetTerrain"/> is (D85): this is hashed state, and state the view can poke
    /// directly is state nothing can guard.
    /// </para>
    /// <para>
    /// <b>⚠️ IT NARROWS ONLY.</b> Asking a granary to take logs is refused rather than obeyed —
    /// what a kind can hold is the model (D32), not a preference. So the verdict says no, and
    /// says why, instead of producing a granary full of timber.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Open, close or empty a store (D389) — the one control on a store's card, and the
    /// Removal tab's <i>Empty</i> tool. A store told to empty with nothing in it is simply closed
    /// (D413): emptied is closed until the player opens it.
    /// </summary>
    public PlacementVerdict SetStocking(StoreBuilding store, Stocking state)
    {
        ArgumentNullException.ThrowIfNull(store);

        if (state == Stocking.Emptying && store.Store.Held <= 0)
        {
            state = Stocking.Closed;
        }

        if (store.Stocking == state)
        {
            return PlacementVerdict.Fine;
        }

        store.Stocking = state;
        Narrate(state switch
        {
            Stocking.Emptying => $"{store.Name} is being cleared out — its {store.Store.Held} goods will be carried to the other stores. {Clock.SeasonAndYear()}.",
            Stocking.Closed => $"{store.Name} is closed to deliveries — it holds {store.Store.Held}, and households still fetch from it. {Clock.SeasonAndYear()}.",
            _ => $"{store.Name} takes deliveries again. {Clock.SeasonAndYear()}.",
        }, LogCategory.Building);
        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// The last armful has left a store being emptied: it is <b>closed</b>, and says so once
    /// (D413, reversing D389's reopening). Called from the one errand that carries a store out.
    /// </summary>
    /// <remarks>
    /// Joe, 2026-09-26: *"an 'emptied' store should be 'closed' once it is marked to be emptied and remain closed until the user chooses to open it again."* D389 set it Open, and D412 found what that cost: a store emptied to be MOVED
    /// reopened as the last armful left and was refilled by a delivery the same tick, so the player
    /// could never catch it empty. Closed keeps what it has (nothing) and takes nothing; the player
    /// opens it, or moves it.
    /// </remarks>
    internal void CloseTheEmptiedStore(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (store.Stocking == Stocking.Emptying && store.Store.Held <= 0)
        {
            store.Stocking = Stocking.Closed;
            Narrate($"{store.Name} is empty, and stays closed until you open it. {Clock.SeasonAndYear()}.", LogCategory.Building);
        }
    }

    public PlacementVerdict SetStoreAccepts(StoreBuilding store, Goods goods, bool accepted)
    {
        ArgumentNullException.ThrowIfNull(store);

        // Start from "everything this kind can hold", so the first click narrows rather than
        // wiping. A mask of zero means no opinion, and turning one good off has to leave the
        // others on — otherwise the first click would empty the building.
        long mask = store.AllowedGoods;
        if (mask == 0)
        {
            for (int g = 0; g < GoodsCatalog.Count; g++)
            {
                if (store.CanEverHold((Goods)g))
                {
                    mask |= 1L << g;
                }
            }
        }

        // The player has now spoken, and that has to be recorded separately from WHAT they
        // said — otherwise switching off the last good lands back on zero, which means "no
        // opinion", and the store silently starts accepting everything again.
        mask |= StoreBuilding.Spoken;

        long bit = 1L << (int)goods;

        if (accepted)
        {
            // The kind is the authority on what is possible, and the player is not.
            if (!store.CanEverHold(goods))
            {
                return PlacementVerdict.No(
                    $"{store.Name} is a {store.Kind.ToString().ToLowerInvariant()}, and a "
                    + $"{goods.ToString().ToLowerInvariant()} is not something it can hold.");
            }

            mask |= bit;
        }
        else
        {
            mask &= ~bit;
        }

        store.AllowedGoods = mask;

        // Said once, when it is set, rather than nagged every tick — D42's rule.
        if (mask == StoreBuilding.Spoken)
        {
            return PlacementVerdict.Yes(
                $"{store.Name} will take nothing now. Anything carried to it will be set down "
                + "on the ground instead.");
        }

        return PlacementVerdict.Yes(string.Empty);
    }

    /// <summary>
    /// Set how much of a good the marketer keeps at <b>this</b> counter (D372, Joe) — the
    /// <see cref="SetStockLimit"/> shape: a verdict, with a warning past what the counter can hold.
    /// </summary>
    /// <remarks>
    /// Refused for anything but a market and for a good a market never holds — the row does not
    /// appear on the card either (`storage-and-distribution.md §14.9.3`). <c>null</c> hands the
    /// good back to the derived number.
    /// </remarks>
    /// <summary>The longest name a player may give a building or a household (D376).</summary>
    public const int NameLengthLimit = 40;

    /// <summary>Give a building the player's name (D376, Joe: *"the ability to rename the building"*).</summary>
    /// <remarks>
    /// Blank hands the name it was born with back; whitespace is trimmed; longer than
    /// <see cref="NameLengthLimit"/> is refused with the reason. The log says so, because a
    /// sentence a season later will use the new name and the player should be able to find where
    /// it came from.
    /// </remarks>
    public PlacementVerdict Rename(StoreBuilding store, string? name)
    {
        ArgumentNullException.ThrowIfNull(store);
        return Rename(name, store.Name, store.BornAs, store.Rename);
    }

    /// <inheritdoc cref="Rename(StoreBuilding, string?)"/>
    public PlacementVerdict Rename(Workplace workplace, string? name)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return Rename(name, workplace.Name, workplace.BornAs, workplace.Rename);
    }

    /// <inheritdoc cref="Rename(StoreBuilding, string?)"/>
    public PlacementVerdict Rename(Household household, string? name)
    {
        ArgumentNullException.ThrowIfNull(household);
        return Rename(name, household.Name, household.BornAs, household.Rename);
    }

    private PlacementVerdict Rename(string? typed, string was, string bornAs, Action<string?> give)
    {
        string trimmed = (typed ?? string.Empty).Trim();
        if (trimmed.Length > NameLengthLimit)
        {
            return PlacementVerdict.No($"A name can be {NameLengthLimit} letters at most; that one is {trimmed.Length}.");
        }

        string? given = trimmed.Length == 0 ? null : trimmed;
        give(given);

        string now = given ?? bornAs;
        if (now != was)
        {
            Log(Logging.LogLevel.Info, "village", $"{was} is called {now} now. {Clock.SeasonAndYear()}.");
        }

        return PlacementVerdict.Fine;
    }

    public PlacementVerdict SetMarketLimit(StoreBuilding market, Goods goods, int? limit)
    {
        ArgumentNullException.ThrowIfNull(market);

        if (market.Kind != StoreKind.Market)
        {
            return PlacementVerdict.No($"{market.Name} is not a market; its limits are the village's (the stock limits panel).");
        }

        if (!market.CanEverHold(goods))
        {
            return PlacementVerdict.No($"A market never holds {GoodsCatalog.NameOf(goods)}.");
        }

        // ⭐ THE LIMITS MAY NOT ADD UP PAST THE ROOM (D612, Joe: "limit the user from setting a total limit for all items
        // beyond the building's max capacity … add a limit enforcement"). D372 accepted any number and warned past the whole
        // room; now the number is refused, in words, past what the other goods leave. ⚠️ A lowering is always accepted,
        // so a save from before the rule, whose limits already pass the room, can be brought back under it.
        if (limit is int wanted && wanted > market.MostItMayKeep(goods) && wanted > market.KeepsUpTo(goods))
        {
            int most = market.MostItMayKeep(goods);
            string good = GoodsCatalog.NameOf(goods);
            return PlacementVerdict.No(
                $"{market.Name} holds {market.Store.Capacity:N0} in all and its other goods keep {market.Store.Capacity - most:N0} "
                + $"of it, so it can keep {most:N0} {good} at most. Lower another good to make room.");
        }

        market.Limits.Set(goods, limit);
        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// How much of a good the marketer keeps at this counter — the player's limit for this market, or the starting
    /// <c>market_starting_limit</c> out of what is left of the room (D612; <see cref="StoreBuilding.KeepsUpTo"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ THE ONE ANSWER for the restock offer, the load, the counter's room and the labour
    /// quota — four readers of *"is the counter short?"* that D148 and D370 both say must never
    /// carry their own copy of the sum.
    /// </para>
    /// <para>
    /// ⛔ <b>D612 reverses D197's sizing at Joe's word:</b> the derived target was <c>market_stock_per_household</c> × the
    /// occupied households, because a target sized to the building doubled the hauling. Joe: <i>"set the market's starting
    /// limits to 1000 for each item"</i> — flat, and measured before it shipped (`storage-and-distribution.md §14.9.3`).
    /// </para>
    /// </remarks>
    public int MarketStockLimit(StoreBuilding market, Goods goods)
    {
        ArgumentNullException.ThrowIfNull(market);
        return market.KeepsUpTo(goods);
    }

    /// <summary>
    /// A market is told the starting limit and what the village knows of (D612) — on every road a store enters the world
    /// by: raised, founded, loaded. Derived, so a load sets it as the raise did and the hash never sees it.
    /// </summary>
    private StoreBuilding KnowItsGoods(StoreBuilding store)
    {
        if (store.Kind == StoreKind.Market)
        {
            // ⭐ A stall keeps half the market's a good (W14, D839) — by the building it was raised as.
            store.StartingLimit = store.RaisedAs == BuildingKind.MarketStall ? Config.MarketStallStartingLimit : Config.MarketStartingLimit;
            store.Knows = KnowsOf;
        }

        return store;
    }

    /// <summary>Households with somebody living in them — what the derived market stock is sized to.</summary>
    public int OccupiedHouseholds()
    {
        int occupied = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            if (LivingMembersOf(Households[i]) > 0)
            {
                occupied++;
            }
        }

        return occupied;
    }

    /// <summary>
    /// Whether this counter is short of a good by at least an armful, under its limit, with a
    /// storehouse somewhere holding some — <b>a restock errand exists</b> (D372).
    /// </summary>
    /// <remarks>
    /// Asked by the marketer's plan and by <see cref="World.LabourQuota.MarketersWanted"/> — one
    /// predicate, both callers, the lesson of D185 (a leg the quota did not count never ran).
    /// Reachability is the plan's to check from where the marketer stands; here the question is
    /// whether the errand exists at all.
    /// </remarks>
    /// <summary>Whether any good a market holds is short at this counter — a restock errand exists (D372).</summary>
    public bool CounterWantsStocking(StoreBuilding market)
    {
        ArgumentNullException.ThrowIfNull(market);

        if (market.Kind != StoreKind.Market)
        {
            return false;
        }

        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            if (GoodsCatalog.StoredBy(goods, StoreKind.Market) && CounterShortOf(market, goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The standing market or post on a store's tile that can own a handcart (`handcart.md §13.2`), or null.</summary>
    /// <remarks>A scan of the workplaces, asked only while <c>restock_short_armfuls_with_cart</c> is above one (§13.2c).</remarks>
    private Workplace? TheCartOwnerAt(StoreBuilding store)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace works = Workplaces[i];
            if (works.IsACartOwner && works.Tile == store.Tile)
            {
                return works;
            }
        }

        return null;
    }

    public bool CounterShortOf(StoreBuilding market, Goods goods)
    {
        ArgumentNullException.ThrowIfNull(market);

        if (market.Kind != StoreKind.Market || !market.CanEverHold(goods) || !market.Accepts(goods))
        {
            return false;
        }

        // The counter's room for this good, by the one door (D612): its limit less what it holds, within the building.
        // ⭐ UNDER A CART THE COUNTER MAY RUN DOWN FURTHER FIRST (`handcart.md §13.2c`, D700): a market that owns a handcart
        // is short only with room for `restock_short_armfuls_with_cart` armfuls — 3 as shipped since D707 (1 is this rule to the letter)
        // (D696 measured a carted trip arriving to a shortfall of an armful and a bit, carrying 86–106 of 240); the number
        // was Joe's, left to Claude (D707). The scan for the owner runs only when the number is above one — a walk of the workplaces, not a rebuild.
        int armful = Config.CarryCapacity;
        if (Config.RestockShortArmfulsWithCart > 1 && TheCartOwnerAt(market) is { HandcartUses: > 0 })
        {
            armful *= Config.RestockShortArmfulsWithCart;
        }

        if (market.RoomFor(goods) < armful)
        {
            return false;
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (store.IsStorage && store.Store[goods] > 0)
            {
                return true;
            }
        }

        return false;
    }

    public PlacementVerdict SetStockLimit(Goods goods, int? limit)
    {
        if (!StockLimits.Set(goods, limit))
        {
            return PlacementVerdict.Fine;
        }

        if (limit is null)
        {
            return PlacementVerdict.Fine;
        }

        int floor = VillageEconomy.SurvivalFloorFor(Config, goods, Population, Households.Count);
        if (limit.Value >= floor)
        {
            return PlacementVerdict.Fine;
        }

        // ⭐ One of the two places that carried these three words; the other was `Stockpile.Name`,
        // with identical arms. D148 and D188's finding in code (D210).
        string name = GoodsCatalog.NameOf(goods);

        return PlacementVerdict.Yes(
            $"The village needs {floor} {name} to see the year out and you have asked it to "
            + $"stop at {limit.Value}. It will do as you say.");
    }

    /// <summary>
    /// Change what a tile is made of, and tell everything that had cached an opinion
    /// about it. Returns whether anything changed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The only way terrain should change during a run</b>
    /// (`specs/mutable-terrain.md §4.1`). A felled stand, a paved road, a bridge (D40) all
    /// come through here, so there is one place that knows the valley moved.
    /// </para>
    /// <para>
    /// <b>The cache is dropped on a change of passability, not on a change of terrain</b>,
    /// and that distinction is doing real work rather than being fussy. Every cached route is
    /// a full Dijkstra over the valley, one per destination, and a logger fells several times
    /// a year — dropping them all on every fell would rebuild the village's whole routing
    /// repeatedly for a change that moves no route. Grass and forest cost the same to cross,
    /// so felling genuinely changes nothing about travel; <b>that is now a rule with a test
    /// on it rather than the coincidence the cache had been relying on</b> (§12.3 of
    /// `building-placement.md` calls it luck, correctly).
    /// </para>
    /// <para>
    /// <b>Logged, because a valley changing shape is a thing an audit should be able to
    /// see</b> (METHODOLOGY §4) — and the route-affecting case says so at a level a player's
    /// bug report would carry.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Set one tile of a hut's ring back to sapling — <b>what a worked copse costs</b> (D257).
    /// </summary>
    /// <returns>Where it thinned, or null if the ring had no mature wood left to take.</returns>
    /// <remarks>
    /// <para>
    /// <b>⭐ NEAREST FIRST, SCANNING OUT FROM THE HUT, AND THAT IS BOTH THE DIEGETIC AND THE
    /// DETERMINISTIC ANSWER.</b> Foragers work the wood by the door before the wood at the edge, so
    /// the ring thins from the middle outward and the rim stays dark — **the hut's reach becomes
    /// something the player can see being used up.** ⛔ It also means **no RNG draw**: a seeded roll
    /// would have moved the draw order of every other system and every golden with it, for reasons
    /// that have nothing to do with foraging.
    /// </para>
    /// <para>
    /// <b>⚠️ Returning null is a real answer, not a failure.</b> A ring with no mature wood left is
    /// a hut already yielding nothing (<c>GatherYieldAt</c> reads the same tiles), and there is
    /// nothing further to take from it. *"No forest, no food" is already the rule; this cannot make
    /// it more true.*
    /// </para>
    /// </remarks>
    internal GridPos? ThinTheRingOf(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        int radius = workplace.GatheringRadius;
        if (radius <= 0)
        {
            return null;
        }

        for (int r = 0; r <= radius; r++)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int dx = r - Math.Abs(dy);
                for (int side = 0; side < 2; side++)
                {
                    int offset = side == 0 ? -dx : dx;
                    var at = new GridPos(workplace.Tile.X + offset, workplace.Tile.Y + dy);

                    if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest
                        && SetTerrain(at, Terrain.Sapling))
                    {
                        return at;
                    }
                }
            }
        }

        return null;
    }

    public bool SetTerrain(GridPos position, Terrain terrain)
    {
        Terrain before = Map.TerrainAt(position);
        if (!Map.SetTerrain(position, terrain))
        {
            return false;
        }

        // ⚠️ A tile that stops being a sapling stops being a YOUNG one (D220) — felled, built
        // on, or matured. Cleared here, at the one door terrain changes by (D85), so the bit
        // cannot be left behind for whatever occupies the tile next.
        if (terrain != Terrain.Sapling)
        {
            Map.SetYoungSapling(position, false);
        }

        // ⚠️ And a red mark on ground with nothing left to destroy retires (D493) — destroyed, dug,
        // or felled by a forester before a laborer got there — so a finished order never lingers
        // as paint, or as a count that keeps the laborers' search awake.
        if (!IsDestroyable(terrain) && Zones.AnyDestroyOn(position))
        {
            Zones.SetDestroy(position, false);
        }

        bool routeAffecting = TerrainRules.IsPassable(before) != TerrainRules.IsPassable(terrain);
        if (routeAffecting)
        {
            TravelCost.Forget();
        }

        // ⭐ AND EVERY RING'S TREE COUNT IS NOW STALE (`forests-and-gathering.md`). One
        // integer, bumped through the one door terrain changes by (D85), which is the same
        // hook `TravelCost.Forget()` hangs off and for the same reason: hooking `Harvest`
        // instead would be identical today and wrong the day anything else clears ground.
        //
        // A generation counter rather than a sweep over the workplaces, because felling
        // happens several times a year and there is no reason for one tile to cost a walk
        // over every hut in the village.
        _terrainGeneration++;
        // Every reader of terrain-derived cache is stale now, including the view's
        // (`Minimap` bakes the valley into a texture rather than redrawing 9,600 tiles a
        // frame). It reads the same counter the hut rings do, so there is one answer to
        // "has the ground changed?" and not two.

        if (Logs(LogLevel.Debug))
        {
            Log(
                LogLevel.Debug,
                "map",
                $"{position} became {terrain} (was {before})."
                + (routeAffecting
                    ? " Passability changed, so every cached route was dropped."
                    : " Passability is unchanged, so routes stand."));
        }

        // Ground that has just been cleared may be ground a pile was waiting for (D100).
        RaiseAnythingWaitingOn(position);

        return true;
    }

    /// <summary>
    /// Un-paint a tile, and pull down the house standing on it. Returns the household turned out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE BRUSH IS THE ONLY CONTROL HOUSING HAS, AND THAT IS NOW TRUE IN BOTH DIRECTIONS</b>
    /// (Joe, 2026-08-26): *"houses should not be relocatable. The way to demolish a house is to
    /// 'unpaint' the residential area underneath. And then the user paints another area to
    /// 'relocate' houses."* D42 settled that the player paints the neighbourhood and the sim picks
    /// the tile — so **the removal control has to be the brush too**, or housing would be the one
    /// thing you place with one tool and unplace with another. <b>A house is the one building the
    /// player never sited, so it is the one building they should not have to move by hand.</b>
    /// </para>
    /// <para>
    /// <b>⛔ THIS OVERTURNS WHAT THIS METHOD USED TO SAY, AND THE OBJECTION IT MADE WAS RIGHT:</b>
    /// <em>"Erasing is about where the village may build next, not a demolition order. Pulling
    /// houses down because somebody adjusted a brush would be a cruel reading of an undo."</em>
    /// **That is correct about an accident and wrong about an intent** — so the difference is made
    /// visible in the view rather than argued away here: erasing over occupied ground warns, names
    /// how many households it would turn out, and takes a second deliberate action (the arming
    /// pattern the demolish brush already uses).
    /// </para>
    /// <para>
    /// <b>⭐ "Relocating" a neighbourhood then needs no new mechanism at all</b> — unpaint here,
    /// paint there, and <c>HouseholdSystem.HouseTheRoofless</c> re-sites the family on whatever
    /// painted ground remains, exactly as it does for a new couple. **The timber is refunded at
    /// <c>demolition_returns_percent</c> like any other demolition**, so moving a neighbourhood
    /// costs half its houses — which is what keeps it a decision rather than a free redraw.
    /// </para>
    /// </remarks>
    public Household? EraseResidential(GridPos tile)
    {
        Zones.SetResidential(tile, false);

        Household? turnedOut = HouseholdAt(tile);
        if (turnedOut is null)
        {
            return null;
        }

        // ⭐⭐ MARKED, NOT LEVELLED (Joe, 2026-08-26). Unpainting is an *instruction*, and a
        // builder carries it out over the following seasons — *"reverse-construction, essentially."*
        // **The family lives there until the crew arrive**, which is what makes repainting a real
        // undo rather than a condolence.
        MarkDemolition(tile);
        return turnedOut;
    }

    /// <summary>
    /// Move a building that already stands to another tile — <b>a builder's job, not a teleport</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE REMEDY JOE'S CONDITION REQUIRES</b> (2026-08-26): *"if we are going to allow the
    /// sim to place it, then we need to add a 'relocate' function for all buildings."* **The sim may
    /// only impose a placement if the player can undo it** — `§0.1`'s *recoverable by design*
    /// applied to layout, and the reason a gifted building is a gift rather than a trap.
    /// </para>
    /// <para>
    /// ⛔ <b>NOT HOUSES</b> (D228). Housing is the brush's business in both directions: unpaint the
    /// ground and the house comes down, paint elsewhere and the family rebuilds. <b>A house is the
    /// one building the player never sited, so it is the one they never have to move by hand.</b>
    /// </para>
    /// <para>
    /// <b>⭐ Validated by <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/>, so every placement rule already written applies
    /// unchanged</b> — the water, the reachability, the *"something already stands there"*, the farm's
    /// distance warning, the library's literacy gate. *No second opinion about what a legal tile is,
    /// which is the mistake `Household.ChooseSite` made for a phase (D111).*
    /// </para>
    /// </remarks>
    public PlacementVerdict MarkRelocation(GridPos from, GridPos to) =>
        MarkRelocation(from, WhatStandsAt(from) is BuildingKind kind ? AnchorOn(kind, to) : Point.CentreOf(to));

    /// <summary>Pick a building up and put it down where the player pointed, facing as it faces now (D229, D329).</summary>
    /// <remarks>
    /// ⛔⛔ THE FACING TRAVELS WITH THE BUILDING (D328) — a moved granary once arrived at <c>Angle.Zero</c> however it had
    /// been turned. Read while the building still STANDS (D325's rule). Since D947 the player may turn it on the way.
    /// </remarks>
    public PlacementVerdict MarkRelocation(GridPos from, Point to) =>
        MarkRelocation(from, to, FacingOfWhatStandsAt(from));

    /// <summary>
    /// ⭐ Pick a building up and put it down where the player pointed, turned as the outline was turned (D947,
    /// `move-revamp.md §2.1`). <see cref="CanMoveTo"/> is the whole verdict, so the outline and the click cannot disagree.
    /// </summary>
    public PlacementVerdict MarkRelocation(GridPos from, Point to, Angle facing)
    {
        PlacementVerdict verdict = CanMoveTo(from, to, facing);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        BuildingKind kind = WhatStandsAt(from)!.Value;
        BuildingRecipe recipe = BuildingsCatalog.RecipeOf(kind);

        // ⭐ AND ITS NEW GROUND IS ASKED FOR, AS A MARK'S IS (B5, D497). Nothing was painted here, so
        // a move onto wood waited on the builder alone (D138), one tile at a time.
        AskForTheGroundUnder(FootprintOf(kind, to, facing));

        // A building on the move takes its stamps with it; its repair, if one was queued, is re-asked for
        // next season where it lands (`building-condition.md §7`).
        if (RepairSiteAt(from) is Workplace mending)
        {
            CancelConstruction(mending);
        }

        // ⭐ WORK BUT NO MATERIALS — the timber and stone walk over with the crew. A relocation
        // that also charged for the building would be a demolition and a rebuild wearing one name.
        RaiseSiteFor(
            kind,
            to,
            $"{NameOfWhatStandsAt(from)} (being moved)",
            new BuildingRecipe(recipe.WorkTicks),
            forHouseholdId: 0,
            movingFrom: from,
            facing: facing);

        Narrate($"{NameOfWhatStandsAt(from)} is being moved to {to}. {Clock.SeasonAndYear()}.", LogCategory.Building);
        return verdict;
    }

    /// <summary>
    /// ⭐⭐ Whether the building on <paramref name="from"/> may be moved to <paramref name="to"/>, turned to
    /// <paramref name="facing"/> — the outline's verdict, asked as the cursor moves (D947, `move-revamp.md §2.1`).
    /// </summary>
    /// <remarks>
    /// Every refusal a move has, then <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> with only the
    /// building's own footprint left out — so a move lands only where a fresh building could, and may cover its own old
    /// ground (call 5: turned where it stands). Pure: nothing is marked.
    /// </remarks>
    public PlacementVerdict CanMoveTo(GridPos from, Point to, Angle facing) =>
        WhyItStaysPut(from) is string stays
            ? PlacementVerdict.No(stays)
            : CanBuildAt(WhatStandsAt(from)!.Value, to, alreadyStanding: true, facing, itself: FootprintOn(from));

    /// <summary>
    /// ⭐ Why the building on <paramref name="from"/> cannot be moved anywhere at all, or null if it can (D947) — the
    /// refusals no spot could change, asked at the pick-up so the player is not handed a building only to be told on the
    /// second click.
    /// </summary>
    public string? WhyItStaysPut(GridPos from)
    {
        // ⚠️ THE HOUSE IS ASKED ABOUT FIRST, AND THE ORDER IS THE WHOLE ANSWER. A house is not in
        // the stores, the libraries or the workplaces — it is a position on a household — so
        // `WhatStandsAt` returns null for one, and asking it first told the player *"there is
        // nothing there to move"* while they were pointing at somebody's home. **A wrong sentence,
        // not a wrong outcome**, which is this project's hardest class of bug to notice.
        if (HouseholdAt(from) is not null)
        {
            return "A house is not moved by hand. Unpaint the ground under it and paint somewhere "
                + "else, and the family will rebuild there.";
        }

        BuildingKind? kind = WhatStandsAt(from);
        if (kind is null)
        {
            // ⚠️ A SITE IS NOT "NOTHING" (call 8, D947): it said *"There is nothing there to move"* over a marked-out
            // granary — the answer right and the reason false, D229's sentence-bug shape again.
            if (WorkplaceCovering(from) is { IsSite: true } site)
            {
                return site.Construction!.MovingFrom is not null
                    ? $"{Capitalised(site.Construction.Name)} is on its way here. Point Demolish at it to call the move off."
                    : "That is still being built. Demolish calls it off and gives back what was delivered; then place it again.";
            }

            return "There is nothing there to move.";
        }

        // ⛔ NOR A BRIDGE (D947): it is dragged bank to bank (D549), never put down at a point, so there is no outline to
        // move it by. Before, the move asked `CanBridgeAt` of one point and refused with a bridge-laying sentence.
        if (BuildingsCatalog[kind.Value]?.SpansWater == true)
        {
            return "A bridge is not moved. Pull it down and build another where you want it.";
        }

        // ⛔ NOR A CEMETERY WITH ANYBODY IN IT (W4, `cemetery.md §5.2`).
        if (WorkplaceCovering(from) is { Kind: JobKind.Groundskeeper } kept && WhyItStays(kept) is string stays)
        {
            return stays;
        }

        // ⛔ NOR A FENCED BARN (D598): its fence stands round ground the barn's move would leave behind.
        if (WorkplaceCovering(from) is { Kind: JobKind.Herdsman } fencedBarn && fencedBarn.FencedTiles.Count > 0)
        {
            return $"{Capitalised(fencedBarn.Name)}'s pasture is fenced — take the fence down to move it.";
        }

        // ⛔ A FULL STORE CANNOT BE CARRIED, AND THIS IS THE SENTENCE THAT SAYS SO RATHER THAN A
        // DISABLED CONTROL (D43). Joe named it as the second half of the feature: *"storage
        // buildings must be 'emptied' first."*
        if (StoreAt(from) is StoreBuilding store && store.Store.Held > 0)
        {
            return $"There are {store.Store.Held} goods inside {store.Name}. Empty it first, and "
                + "the village will carry them to the other stores.";
        }

        // ⛔ NOR ONE ALREADY ON THE MOVE (call 7): a second site would be a second lot of builder work, and whichever
        // finished last would find nothing left to move.
        if (MoveUnderWay(from) is not null)
        {
            return $"{Capitalised(NameOfWhatStandsAt(from))} is already being moved. Call that off from its card, or point "
                + "Demolish at its outline.";
        }

        return null;
    }

    /// <summary>The site a standing building is being moved to, or null (D947).</summary>
    /// <remarks>
    /// ⚠️ Matched by the building's footprint, not the tile: <c>MovingFrom</c> is whichever of its tiles the player
    /// pointed at, and a 2×2 has four.
    /// </remarks>
    public Workplace? MoveUnderWay(GridPos from)
    {
        if (WhatStandsAt(from) is null || FootprintOn(from) is not Footprint standing)
        {
            return null;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { MovingFrom: GridPos was } && standing.Covers(was))
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ Call off the move of the building on this tile (call 11, the card's <i>Call off the move</i>): its site goes,
    /// and it stays where it stands. False if it was not being moved.
    /// </summary>
    /// <remarks>Nothing is lost: a move's site owes work and no materials, so there is nothing to give back.</remarks>
    public bool CallOffTheMove(GridPos from)
    {
        if (MoveUnderWay(from) is not Workplace site)
        {
            return false;
        }

        string name = NameOfWhatStandsAt(from);
        CancelConstruction(site);
        Narrate($"{Capitalised(name)} is to stay where it is. {Clock.SeasonAndYear()}.", LogCategory.Building);
        return true;
    }

    /// <summary>
    /// Move whatever stands on one tile to another. False if there was nothing left to move.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE SAME BUILDING ARRIVES, WHICH IS THE WHOLE POINT.</b> Nothing is recreated, so a
    /// moved store keeps its name and its filter, a moved workplace keeps its workers and its
    /// painted ground, and <b>a moved library keeps its records</b> — the shelves are the building.
    /// </para>
    /// <para>
    /// ⚠️ <b>Painted work ground needs no thought here</b>, and that is worth saying because it
    /// looks like it should: <c>ZoneMap.WorkGround</c> stores the owning building's <em>id</em>, not
    /// its position, so a farm that moves is still the owner of its fields (D86, D118).
    /// </para>
    /// <para>
    /// ⚠️ <b>The travel-cost cache is forgotten</b>, because a building that moved is every route in
    /// the village answering a different question. That is the same invalidation D85 built for
    /// terrain, used for the same reason.
    /// </para>
    /// </remarks>
    private bool MoveWhatStandsAt(GridPos from, Point to, Angle facing)
    {
        if (StoreAt(from) is StoreBuilding store)
        {
            store.MoveTo(to, facing);
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        // ⛔ THIS WAS `Position ==` ON THREE COLLECTIONS (D328), AND THE HONEST ACCOUNT IS THAT IT
        // WAS NOT YET A BUG. Every movable workplace, every library and the town hall is one tile,
        // so the anchor and the footprint agree — **the red check that restored the comparison
        // scored ZERO, and that is written down rather than glossed** (`specs/gridless.md §10.3`'s
        // habit). *The only multi-tile building in the game is the longhouse, which is a STORE, and
        // `StoreAt` is footprint-aware and is asked first — so these arms are unreachable for the
        // one shape that could tell them apart.*
        // ⭐ It is converted because the finder is the rule, not because this arm was broken: an
        // exception that has to be re-derived every time somebody reads it is how the half-
        // conversion happened three times already.
        if (LibraryCovering(from) is Library library)
        {
            library.MoveTo(to, facing);
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        // ⭐ MOVING IT IS THE ANSWER TO PUTTING IT IN THE WRONG PLACE, and it is why demolishing it
        // does not re-offer the gift (`specs/town-hall.md §4`). *The founders only die once.*
        if (TownHall is { } hall && TownHallCovers(from))
        {
            hall.MoveTo(to, facing);
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        if (WellCovering(from) is Well well)
        {
            well.MoveTo(to, facing);
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        if (StandingWorkplaceCovering(from) is Workplace workplace)
        {
            workplace.MoveTo(to, facing);
            StandingChanged();
            TravelCost.Forget();

            // ⭐ A QUARRY OR A MINE MOVED LETS ITS OLD SEAM GO AND CLAIMS THE ONE WHERE IT LANDS (D613) — painted ground
            // travels with a farm, but a claim is the seam the building stands by, and it no longer stands by that one.
            if (JobsCatalog.FaceOf(workplace.Kind) is not null)
            {
                IReadOnlyList<int> held = Zones.WorkGroundOf(workplace.Id);
                var was = new List<GridPos>(held.Count);
                for (int i = 0; i < held.Count; i++)
                {
                    was.Add(Zones.PositionOf(held[i]));
                }

                Zones.ReleaseWorkGround(workplace.Id);
                for (int i = 0; i < was.Count; i++)
                {
                    AfterTakingGround(workplace, was[i]);
                }

                ClaimTheSeam(workplace);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Mark whatever stands on a tile to be pulled down. <b>A builder's job, not a click.</b>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ DEMOLITION USED TO BE THE ONE PIECE OF WORK IN THIS VILLAGE THAT NOBODY DID</b> — a
    /// click and the building vanished. Joe, 2026-08-26: *"it is a builder's job to demolish it.
    /// The demolition should take time, like the construction. Reverse-construction, essentially."*
    /// </para>
    /// <para>
    /// <b>⭐ Free buildings stay free to remove, with no second rule</b>: the work is a share of
    /// what the building owed to raise, and a stockpile owed nothing. *The data decides, which is
    /// D108's lesson arriving in a second system.*
    /// </para>
    /// </remarks>
    public PlacementVerdict MarkDemolition(GridPos tile)
    {
        if (DemolitionSiteAt(tile) is not null)
        {
            return PlacementVerdict.No("That is already being pulled down.");
        }

        // ⛔⛔ THE CART IS A BUILDING TO THE PLAYER AND NOT ONE TO THE CATALOGUE, AND THAT GAP TOLD
        // THEM A LIE (Joe, playing): *"when I try to demolish the cart, the UI tells me 'there is
        // nothing there to pull down'"* — while pointing at the wagon their founders arrived in,
        // with goods visibly inside it. **`WhatStandsAt` asks the buildings catalogue which
        // building stores as a `Cart`, and no row may claim that** (validated at load, deliberately:
        // the wagon is not something the player puts up). *A correct rule producing a false
        // sentence — the third time this session that a list which did not know about a kind of
        // thing said "there is nothing here."*
        //
        // ⭐ It comes down instantly and empty-handed, which is what D64 already said of it:
        // *"demolishable once empty."* A wagon is unloaded and wheeled away, not dismantled.
        if (StoreAt(tile) is { Kind: StoreKind.Cart } cart)
        {
            if (cart.Store.Held > 0)
            {
                return PlacementVerdict.No(
                    $"There are {cart.Store.Held} goods in {cart.Name}. Empty it first, or they "
                    + "go with it.");
            }

            Demolish(cart);
            return PlacementVerdict.Fine;
        }

        // A house is pulled down as a house site; its work is its own row's (a cottage takes longer, D719).
        Household? houseHere = HouseholdAt(tile);
        BuildingKind? kind = houseHere is not null
            ? BuildingKind.Home
            : WhatStandsAt(tile);

        if (kind is null)
        {
            return PlacementVerdict.No("There is nothing there to pull down.");
        }

        // ⛔ A CEMETERY WITH ANYBODY IN IT IS NEVER PULLED DOWN (W4, `cemetery.md §5.2`); an empty one is, like anything else.
        if (WorkplaceCovering(tile) is { Kind: JobKind.Groundskeeper } cemetery && WhyItStays(cemetery) is string stays)
        {
            return PlacementVerdict.No(stays);
        }

        string name = NameOfWhatStandsAt(tile);

        // ⭐ THE STANDING BUILDING'S TRUE ANGLE, ASKED BEFORE IT IS GONE (D325, Joe). D324 left
        // this deliberately unset and said so — nothing recorded which way a building was turned
        // once it became a demolition site, so the site drew the right SHAPE at the wrong ANGLE.
        // *The fix is to ask while the building is still there rather than to guess afterwards.*
        Angle facing = FacingOfWhatStandsAt(tile);

        int work = BuildingsCatalog.RecipeOf(houseHere?.HomeKind ?? kind.Value).WorkTicks
            * Config.DemolitionWorkPercent / 100;

        // Nothing to take apart — it goes now, exactly as it always did.
        if (work <= 0)
        {
            PullDownWhatStandsAt(tile);
            return PlacementVerdict.Fine;
        }

        // A building coming down has nothing to mend (`building-condition.md §7`), and a house nothing to rebuild (D721):
        // what was delivered goes back, as a cancelled site's does.
        if (RepairSiteAt(tile) is Workplace mending)
        {
            CancelConstruction(mending);
        }

        if (StandingRebuild() is Workplace rebuilding && rebuilding.Footprint.Covers(tile))
        {
            CancelConstruction(rebuilding);
        }

        StandingChanged();
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = NextWorkplaceId(),
            Kind = JobKind.Builder,
            Name = $"{name} (being pulled down)",
            Position = Point.CentreOf(tile),
            Capacity = 0,

            // ⭐ A DEMOLITION DRAINS THE SAME SHAPE IT WILL LEAVE BEHIND (D324). The site inherits
            // the extent so pulling down a three-tile longhouse empties three tiles rather than
            // one — *"reverse construction" is only legible if it reverses the same picture.*
            // ⭐ And the facing, read above while the building still stood (D325) and recorded here
            // on the site, so nothing after this needs the building to answer. Guarded since D455
            // (`ADemolitionSiteKeepsTheAngleOfWhatItTakesDown`), whose first run found the kind
            // wrong too: a store is asked for its building through `BuildingKindOf`.
            ExtentWidth = BuildingsCatalog[kind.Value]?.ExtentWidth ?? 1,
            ExtentHeight = BuildingsCatalog[kind.Value]?.ExtentHeight ?? 1,
            Facing = facing,
            Construction = new ConstructionSite(new BuildingRecipe(work))
            {
                Kind = kind.Value,
                Name = name,
                Demolishing = true,
            },
        });

        Narrate($"{Capitalised(name)} is to be pulled down. {Clock.SeasonAndYear()}.", LogCategory.Building);
        return PlacementVerdict.Fine;
    }

    /// <summary>The demolition job standing on a tile, or null.</summary>
    public Workplace? DemolitionSiteAt(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile)
                && Workplaces[i].Construction is { Demolishing: true })
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Call off a demolition nobody has started. Returns false if the crew are already at it.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ ONCE THE FIRST HAMMER HAS SWUNG, IT FINISHES — Joe's call, and it is a deliberate
    /// asymmetry with construction</b>, which <c>CancelConstruction</c> lets the player call off at
    /// any point. *A half-built house was never a house; a half-demolished one is no longer one.*
    /// </remarks>
    /// <summary>Which way the building standing on this tile is turned (D325).</summary>
    /// <remarks>
    /// ⭐ Asked of the same collections <c>SomethingStandsAt</c> walks, <b>and in the same order</b>,
    /// so *"what stands here?"* and *"which way is it facing?"* cannot disagree about which building
    /// they mean.
    /// ⛔ <b>IT ONLY ASKED TWO OF THE FIVE</b> (D328) — libraries and the town hall carry a facing
    /// and an extent from their row since D325, and this answered zero for both. A rotated library
    /// would have been drawn square for the years it took to pull down. *The claim in the sentence
    /// above was true of the ORDER and false of the LIST.*
    /// ⚠️ <b>A home genuinely has no facing</b>: housing is painted with the land brush and never
    /// placed by a button (D42, D102), so there is no moment at which a player could turn one.
    /// Zero is the truth there rather than a placeholder — and it falls out of the same order.
    /// </remarks>
    internal Angle FacingOfWhatStandsAt(GridPos tile)
    {
        if (HouseholdAt(tile) is Household home)
        {
            return home.HomeFacing;
        }

        if (WorkplaceCovering(tile) is Workplace workplace)
        {
            return workplace.Facing;
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Facing;
        }

        if (TownHall is { } hall && TownHallCovers(tile))
        {
            return hall.Facing;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Facing;
        }

        return StoreAt(tile) is StoreBuilding store ? store.Facing : Angle.Zero;
    }

    public bool CancelDemolition(GridPos tile)
    {
        if (DemolitionSiteAt(tile) is not Workplace site)
        {
            return false;
        }

        if (site.Construction!.WorkDone > 0)
        {
            return false;
        }

        RetireWorkplace(site);
        Narrate($"{Capitalised(site.Construction.Name)} is to stand after all. "
            + $"{Clock.SeasonAndYear()}.", LogCategory.Building);
        return true;
    }

    /// <summary>Actually remove whatever stands on a tile, whichever kind it is.</summary>
    private void PullDownWhatStandsAt(GridPos tile)
    {
        if (HouseholdAt(tile) is Household family)
        {
            StandingChanged();
            family.HomePosition = null;
            family.HomeFacing = Angle.Zero;
            family.HomeRaisedAtTick = 0;
            family.HomeRepairedAtTick = 0;
            family.WhyHere = "";
            BuildingKind was = family.HomeKind;
            SetHomeKind(family, BuildingKind.Home);
            family.KeepsItsHouse = false;
            ReleasePlotOf(family.Id);

            // The fence comes down with the house and its logs come back with it (D388).
            int yardTiles = family.FencedTiles.Count - (BuildingsCatalog[BuildingKind.Home]?.ExtentWidth ?? 1);
            family.FencedTiles = new List<GridPos>();

            string recovered = ReturnToStore(
                tile, RefundFor(HomeRecipeWithFence(yardTiles, was)));

            Narrate($"The {family.Name} household's house at {tile} came down — "
                + $"{recovered} went back to store. {Clock.SeasonAndYear()}.", LogCategory.Building);
            return;
        }

        if (StoreAt(tile) is StoreBuilding store)
        {
            Demolish(store);
            return;
        }

        if (LibraryCovering(tile) is Library library)
        {
            Demolish(library);
            return;
        }

        // ⛔ PULLING IT DOWN DOES NOT RE-OFFER THE GIFT, and the sentence says so rather than
        // leaving the player to find out (`specs/town-hall.md §4`). *The founders only die once.*
        // Moving it (D229) is the answer to having put it in the wrong place.
        if (TownHall is { } hall && TownHallCovers(tile))
        {
            StandingChanged();
            TownHall = null;
            Narrate($"{Capitalised(hall.Name)} was pulled down. The founders' names went with it, "
                + "and the village will have to raise another at its own cost to keep them. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
            return;
        }

        if (WellCovering(tile) is Well well)
        {
            Demolish(well);
            return;
        }

        if (StandingWorkplaceCovering(tile) is Workplace workplace)
        {
            Demolish(workplace);
        }
    }

    /// <summary>
    /// Whether the village already has one of these, standing or marked out.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ A SITE COUNTS, AND THAT IS THE HALF THAT IS EASY TO MISS.</b> A marked-out building is
    /// a building the village is going to have; refusing the second only once the first is finished
    /// would let a player queue five town halls and watch four of them fail at completion, in
    /// silence, having spent the timber. <b>The refusal has to happen where the player is looking.</b>
    /// ⭐ A relocation passes <c>alreadyStanding: true</c> and never reaches here — <em>moving the
    /// one hall is not building a second one.</em>
    /// </remarks>
    private bool OneIsAlreadyMarkedOrStanding(BuildingKind kind)
    {
        // ⚠️ THE STANDING HALF IS AS GENERIC AS THE WORLD IS, AND NO MORE — said plainly rather
        // than dressed up. There is no one list of standing buildings to scan: stores, workplaces,
        // libraries and the hall are four collections, and the civic one is the only singleton the
        // game has. **The day a second singleton exists, this needs the same clause for wherever
        // that one is kept** — which is a hole in `SimWorld`'s shape rather than in this rule.
        if (TownHall is not null && BuildingsCatalog[kind]?.Civic == true)
        {
            return true;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction?.Kind == kind)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What kind of building stands on a tile, or null.</summary>
    public BuildingKind? WhatStandsAt(GridPos tile)
    {
        if (StoreAt(tile) is StoreBuilding store)
        {
            return BuildingKindOf(store);
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Kind;
        }

        if (TownHallCovers(tile))
        {
            return BuildingKind.TownHall;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Kind;
        }

        if (StandingWorkplaceCovering(tile) is Workplace workplace)
        {
            return BuildingKindOf(workplace);
        }

        return null;
    }

    /// <summary>
    /// The building a store was raised as — <see cref="StoreBuilding.RaisedAs"/>, or, for the
    /// founders' stores that were never raised, the row that stores its kind (D455).
    /// </summary>
    public BuildingKind? BuildingKindOf(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);

        return store.RaisedAs ?? BuildingsCatalog.ThatStores(store.Kind);
    }

    /// <summary>
    /// The building a workplace stands in — <see cref="Workplace.RaisedAs"/> when it was raised as something other than its
    /// trade's own building (a marketer's stall, W14), and its trade's <c>works_at</c> otherwise. ⭐ The one door: every
    /// question about a standing workplace's building (its row, its door, its seam, its name) asks this, so a trade that
    /// works at two buildings is never read as the first.
    /// </summary>
    public BuildingKind? BuildingKindOf(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        return workplace.RaisedAs ?? JobsCatalog.WorksAt(workplace.Kind);
    }

    /// <summary>What the building on a tile is called, or "it".</summary>
    /// <summary>
    /// ⭐ Where a villager arriving on this tile should STAND — the <see cref="Point"/> of whatever
    /// stands there, or nothing if the tile is bare ground (gridless slice 3, D354).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A free-placed hut stands at (3.3, 7.6); its anchor tile's centre is (3.5, 7.5). Before this
    /// slice every arrival stood at the centre, half a tile from the door of the thing they had
    /// walked to. The walk is still tile to tile through the cost field; this is only the last
    /// step, asked once per journey at arrival, never per tick.
    /// </para>
    /// <para>
    /// Asked in the order <see cref="WhatStandsAt"/> asks, so a market — a store and a stall at one
    /// position (D36's seam) — answers with one point rather than two. A home is asked last because
    /// a house never shares a tile with anything else (<c>CanBuildAt</c> refuses the ground).
    /// </para>
    /// </remarks>
    public Point? StandingPlaceAt(GridPos tile)
    {
        if (StoreAt(tile) is StoreBuilding store)
        {
            return store.Position;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile))
            {
                return Workplaces[i].Position;
            }
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Position;
        }

        if (TownHall is { } hall && TownHallCovers(tile))
        {
            return hall.Position;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Position;
        }

        return HouseholdAt(tile)?.HomePosition;
    }

    public string NameOnTheTile(GridPos tile) => NameOfWhatStandsAt(tile);

    private string NameOfWhatStandsAt(GridPos tile)
    {
        if (StoreAt(tile) is StoreBuilding store)
        {
            return store.Name;
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Name;
        }

        if (TownHall is { } civic && TownHallCovers(tile))
        {
            return civic.Name;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Name;
        }

        if (StandingWorkplaceCovering(tile) is Workplace workplace)
        {
            return workplace.Name;
        }

        // A house and a site have names too (D383's "that would wall off X" needs them).
        if (HouseholdAt(tile) is Household home)
        {
            return $"the {home.Name} house";
        }

        if (WorkplaceCovering(tile) is Workplace site)
        {
            return site.Name;
        }

        return "it";
    }

    /// <summary>The store standing on a tile, or null.</summary>
    /// <summary>
    /// ⭐⭐ The five footprint-aware finders every "what is on this tile?" question goes through (D326).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ TWELVE METHODS WERE ASKING THIS QUESTION AND ONLY ONE KNEW ABOUT FOOTPRINTS.</b>
    /// <c>SomethingStandsAt</c> was converted in D321 and D325; its siblings were not, so a
    /// longhouse could be seen by the placement rules and be invisible to selection, demolition,
    /// naming and shelter on two of its three tiles.
    /// </para>
    /// <para>
    /// ⛔⛔ <b><c>MarkDemolition</c> disagreed with ITSELF</b>: <c>FacingOfWhatStandsAt</c> found the
    /// building and <c>NameOfWhatStandsAt</c> two lines later did not, so it answered *"There is
    /// nothing there to pull down"* about a building whose angle it had just measured.
    /// </para>
    /// <para>
    /// ⭐ <b>One finder per collection, and every caller goes through them</b> — the half-conversion
    /// has now happened twice, and it happened because each site owned its own loop.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND D326 ONLY GOT HALFWAY: TEN CALLERS STILL WALKED THEIR OWN COLLECTIONS</b>, found
    /// while scoping free placement (D328). Only <see cref="StoreAt"/> and <see cref="HouseholdAt"/>
    /// were actually being reused. <b>The one that mattered was <c>MoveWhatStandsAt</c>, which
    /// compared <c>Position ==</c></b> — harmless on a tile grid and <em>silently never true</em>
    /// the moment a position is a 64-bit fraction. *A half-conversion that is about to become a
    /// continuous coordinate is a bug with a fuse on it.*
    /// </para>
    /// <para>
    /// ⚠️ <b>Workplaces need FOUR finders, not one, because a workplace has four lives</b> — any at
    /// all (occupancy), standing and finished (naming, demolition, moving), an unfinished site, and
    /// a demolition site. **Named rather than given a boolean**, because a caller passing
    /// <c>false</c> does not say which question it is asking.
    /// </para>
    /// </remarks>
    public Workplace? WorkplaceCovering(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile))
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>The finished workplace standing on a tile — not a site. </summary>
    public Workplace? StandingWorkplaceCovering(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile) && !Workplaces[i].IsSite)
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    public Library? LibraryCovering(GridPos tile)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (Libraries[i].Footprint.Covers(tile))
            {
                return Libraries[i];
            }
        }

        return null;
    }

    public bool TownHallCovers(GridPos tile) => TownHall?.Footprint.Covers(tile) == true;

    /// <summary>
    /// The nearest well within <c>home_well_reach_tiles</c> of a tile, by the one cost field, and
    /// how many tiles' walk it is — or null (D427).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>One answer for the trip, the siting term, the daily walks and the card</b>, so the
    /// four cannot disagree about which well a household uses or whether it is in reach. Ties go
    /// to the earlier-placed well: the list is walked in order and only a strictly shorter walk
    /// replaces the best.
    /// </remarks>
    public Well? NearestWell(GridPos from, out int tiles)
    {
        Well? best = null;
        tiles = int.MaxValue;
        for (int i = 0; i < Wells.Count; i++)
        {
            // A well that has fallen in draws no water (`building-condition.md §4.5`).
            if (Wells[i].Closed)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, Wells[i].Tile);
            if (cost == TravelCostField.Unreachable)
            {
                continue;
            }

            int walk = cost / TravelCostField.BaseTileCost;
            if (walk <= Config.HomeWellReachTiles && walk < tiles)
            {
                tiles = walk;
                best = Wells[i];
            }
        }

        return best;
    }

    /// <summary>The well standing on a tile, or null (D427).</summary>
    public Well? WellCovering(GridPos tile)
    {
        for (int i = 0; i < Wells.Count; i++)
        {
            if (Wells[i].Footprint.Covers(tile))
            {
                return Wells[i];
            }
        }

        return null;
    }

    public StoreBuilding? StoreAt(GridPos tile)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Footprint.Covers(tile))
            {
                return StoreBuildings[i];
            }
        }

        return null;
    }

    /// <summary>The household whose house stands on a tile, or null.</summary>
    public Household? HouseholdAt(GridPos tile)
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is Footprint home && home.Covers(tile))
            {
                return Households[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Whether the village has run out of room to build and needs the player.
    /// </summary>
    /// <remarks>
    /// The other half of the brush (D42): the game says when a decision is due rather
    /// than expecting the player to notice. Reduce babysitting, do not add it (§1.2).
    /// </remarks>
    public bool NeedsMoreResidentialLand { get; internal set; }

    /// <summary>
    /// Whether work the village wants done currently has nobody on it (D47).
    /// </summary>
    /// <remarks>
    /// <b>An edge-detector, not a fact anybody reads.</b> It exists so the log line fires
    /// once when the state begins and once when it ends, rather than every tick — the same
    /// shape and the same reason as <see cref="NeedsMoreResidentialLand"/> beside it, and
    /// like that one it is <b>not hashed</b>: it is bookkeeping about narration, derived
    /// from workplaces and quotas that are hashed already.
    /// </remarks>
    public bool WorkIsGoingUndone { get; internal set; }

    /// <summary>
    /// Whether work was already seen unmanned at the previous labour pass.
    /// </summary>
    /// <remarks>
    /// The patience half of the pair above: a shortage is only worth a line if it survives
    /// one pass, because a season boundary produces one that does not. Not hashed, for the
    /// same reason as its neighbours.
    /// </remarks>
    public bool WorkSeenUndoneOnce { get; internal set; }

    /// <summary>Distance from a tile to the nearest place anyone forages.</summary>
    private int NearestForageDistance(GridPos from)
    {
        int nearest = int.MaxValue;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind != JobKind.Forager)
            {
                continue;
            }

            int distance = from.ManhattanDistanceTo(Workplaces[i].Tile);
            if (distance < nearest)
            {
                nearest = distance;
            }
        }

        return nearest == int.MaxValue ? 0 : nearest;
    }

    /// <summary>
    /// The land the exiles arrive having already chosen to live on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A village founded with nothing painted could never build a house at all, and
    /// the first thing the game asked of a player would be a decision they had no basis
    /// for (D43, spec §12.7). So the exiles turn up having decided where to live —
    /// plausible in fiction, and a gentle tutorial: you see what a zone looks like
    /// before being asked to paint one.
    /// </para>
    /// <para>
    /// Deliberately modest. Big enough that an unattended village behaves as it always
    /// has, small enough that a player who is actually growing the place will meet the
    /// brush rather than never needing it.
    /// </para>
    /// </remarks>
    private void PaintTheStarterZone(GridPos origin, SimConfig config) =>
        PaintTheStarterZone(origin, config.StartingResidentialRadius);

    private void PaintTheStarterZone(GridPos origin, int radius)
    {

        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (Math.Abs(dx) + Math.Abs(dy) > radius)
                {
                    continue;
                }

                // ⚠️ NOT WATER IS NOT THE SAME AS NOT CUT OFF BY WATER (D111). This painted
                // a diamond around the founding site skipping only water tiles — so in a
                // valley where the river runs close it painted the **far bank**, and
                // `ChooseSite` would then find a beautifully-scoring, permanently
                // unreachable home site there. That is how seed 11 froze a whole village
                // (D110): one house nobody could walk to sat at the head of the build queue
                // and starved every site behind it for a century.
                //
                // Asked of the shared cost field, which is the one place in this game that
                // knows the river goes round (§2.6). The starter zone is the village's own
                // land, so *reachable from the founding site* is exactly the right question.
                var tile = new GridPos(origin.X + dx, origin.Y + dy);
                if (Map.Contains(tile)
                    && Map.TerrainAt(tile) != Terrain.Water
                    && TravelCost.CanReach(origin, tile))
                {
                    Zones.SetResidential(tile, true);
                }
            }
        }
    }

    /// <summary>
    /// Whether a building may be marked here, and what the player should be told.
    /// </summary>
    /// <remarks>
    /// Pure — asks nothing of the world but questions, changes nothing. That is what
    /// lets the view call it every frame under the cursor and show the answer before
    /// anybody commits to it, which is the whole of D43's "warn and allow".
    /// </remarks>
    /// <summary>The ground a building of this kind would stand on, marked here (D321).</summary>
    /// <remarks>
    /// ⭐ One place that knows how to turn a kind and a tile into a footprint, so placement, the
    /// ghost and occupancy cannot drift apart. Facing is not a parameter yet: a building is only
    /// turned at the moment it is marked, and every 1×1 building covers its own tile at every
    /// angle regardless (`FootprintTests.NoRotationOfAOneTileBuildingEverLeavesItsTile`).
    /// </remarks>
    /// <summary>
    /// ⭐ <b>The tile overload means "centred on that tile"</b>, which is what a tile-placed
    /// building has always been (D329).
    /// </summary>
    /// <remarks>
    /// It is not a compatibility shim: <c>Point.CentreOf</c> is the honest reading of *"a building
    /// at tile (x, y)"*, and everything the SIM places — homes chosen inside a painted zone, the
    /// founding layout, the two free gifts — genuinely does belong on a tile centre (Joe's call).
    /// **Only what the player places by hand is free.**
    /// </remarks>
    public Footprint FootprintOf(BuildingKind kind, GridPos position, Angle facing = default) =>
        FootprintOf(kind, AnchorOn(kind, position), facing);

    /// <summary>
    /// Where a building of this kind stands when it is put <em>on a tile</em> — <b>the tile you
    /// point at is its south-east tile, and it grows west and north</b> (D382, `specs/footprints.md §3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The centre of the tile, less half a tile westward if the width is even and half a tile
    /// northward if the depth is even. ⛔ <b>Without the half-tile an even extent claims a tile
    /// too many on every side:</b> <see cref="Footprint.Covers(Point)"/> is the centre rule with
    /// an inclusive edge (D319), so a 2×2 anchored on a tile centre has its edges exactly on the
    /// four neighbours' centres and covers a 3×3. The longhouse never met this — 3 is odd — and
    /// every other building was 1×1 until D382 typed the table.
    /// </para>
    /// <para>
    /// ⚠️ <b>Minus, not plus, and the reason is <c>Tile</c>.</b> A building's <c>Tile</c> is its
    /// anchor's floor (D329), and every finder, site lookup and test keys on <em>the tile you
    /// pointed at</em>. An anchor half a tile east floors to the next tile over; half a tile west
    /// floors to the tile itself. So the pointed tile is the building's south-east corner — the
    /// ghost shows the rest.
    /// </para>
    /// <para>
    /// ⭐ One rule for every place the sim puts a building on a tile — the <c>GridPos</c>
    /// overloads of <c>Mark</c> / <c>CanBuildAt</c> / <c>FootprintOf</c>, the Move tool, the founding
    /// layout — and for the view's snap, so the ghost shows the tiles it will claim. Free
    /// placement (snap off) is the point the player chose and does not come through here.
    /// </para>
    /// </remarks>
    /// <summary>A building's extent from the catalogue, 1×1 for a kind the catalogue does not know.</summary>
    /// <remarks>
    /// ⚠️ The founding layout sets each building's <c>Position</c> by hand and, until D382, never
    /// its extent — so the fixture's granary read 1×1 at a tile corner the day the table was
    /// typed, while a granary the player marks read 2×2. One reader for both.
    /// </remarks>
    public (int Width, int Height) ExtentOf(BuildingKind kind) =>
        (BuildingsCatalog[kind]?.ExtentWidth ?? 1, BuildingsCatalog[kind]?.ExtentHeight ?? 1);

    public Point AnchorOn(BuildingKind kind, GridPos tile)
    {
        (int width, int height) = ExtentOf(kind);
        Point centre = Point.CentreOf(tile);
        return new Point(
            width % 2 == 0 ? centre.X - Fixed.FromRatio(1, 2) : centre.X,
            height % 2 == 0 ? centre.Y - Fixed.FromRatio(1, 2) : centre.Y);
    }

    public Footprint FootprintOf(BuildingKind kind, Point position, Angle facing = default) =>
        new()
        {
            Origin = position,
            Width = BuildingsCatalog[kind]?.ExtentWidth ?? 1,
            Height = BuildingsCatalog[kind]?.ExtentHeight ?? 1,
            Facing = facing,
        };

    // ---------------------------------------------------------------
    //  Homes in plots (D386, `specs/organic-housing.md`)
    // ---------------------------------------------------------------

    /// <summary>
    /// Where a house pointed at this tile stands for this facing — D382's anchor rule applied to
    /// the <em>turned</em> extent (§5): a 2×1 facing north or south is anchored half a tile west
    /// and covers the tile and its western neighbour; facing east or west, half a tile north and
    /// the tile and its northern neighbour. Exactly two tiles either way.
    /// </summary>
    /// <remarks>
    /// ⚠️ Not <see cref="AnchorOn"/>, which reads the extent unturned: a 2×1 anchored west and then
    /// turned a quarter has its long edges <em>on</em> two neighbours' centres (D331's slip) and
    /// claims four tiles. Homes are the one building the sim turns itself.
    /// </remarks>
    public Point HomeAnchorOn(GridPos tile, Angle facing)
    {
        (int width, int height) = ExtentOf(BuildingKind.Home);
        bool turned = PlotShape.LaneDirection(facing).X != 0;
        (int across, int deep) = turned ? (height, width) : (width, height);
        Point centre = Point.CentreOf(tile);
        return new Point(
            across % 2 == 0 ? centre.X - Fixed.FromRatio(1, 2) : centre.X,
            deep % 2 == 0 ? centre.Y - Fixed.FromRatio(1, 2) : centre.Y);
    }

    /// <summary>The footprint of a house pointed at this tile, facing this way.</summary>
    public Footprint HomeFootprintAt(GridPos front, Angle facing) =>
        FootprintOf(BuildingKind.Home, HomeAnchorOn(front, facing), facing);

    /// <summary>A household's house as it stands — its position and facing — or null while roofless.</summary>
    public Footprint? HomeFootprintOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return household.HomePosition is Point home
            ? FootprintOf(BuildingKind.Home, home, household.HomeFacing)
            : null;
    }

    /// <summary>The plot a house pointed here, facing this way, would give this household (§3.1, §9.5 P4).</summary>
    /// <remarks>
    /// The house's tiles are its footprint's by the centre rule — the tiles it stands on as an
    /// obstacle (D383) — so the plot, the obstacle and the fence cannot disagree about where the
    /// house is. The yard's reach and depth are the household's, by hash (D411).
    /// </remarks>
    public PlotShape PlotFor(GridPos front, Angle facing, int householdId)
    {
        // ⭐ A PURE FUNCTION, REMEMBERED (D411). A plot is arithmetic on these three and the
        // config, nothing in the world, and the chooser asks for the same one four times a facing
        // (its own fit, the gate, the trial fence, the detour) — rebuilt each time it was most of the
        // chooser's cost. The same inputs always give the same plot, so remembering it cannot change
        // an answer; it is never hashed and never read as state. Bounded, and emptied whole when full.
        var key = (front, facing.Raw, householdId);
        if (_plotsAsked.TryGetValue(key, out PlotShape known))
        {
            return known;
        }

        if (_plotsAsked.Count >= 65536)
        {
            _plotsAsked.Clear();
        }

        PlotShape plot = ShapeThePlot(front, facing, householdId);
        _plotsAsked[key] = plot;
        return plot;
    }

    private readonly Dictionary<(GridPos, ushort, int), PlotShape> _plotsAsked = new();

    private static readonly int[] TheTwoEnds = { 0, 1 };

    private PlotShape ShapeThePlot(GridPos front, Angle facing, int householdId)
    {
        Point centre = HomeAnchorOn(front, facing);
        Footprint footprint = FootprintOf(BuildingKind.Home, centre, facing);
        List<GridPos> house = footprint.CoveredTiles();
        Fixed gateEnd = Fixed.FromRatio(PlotShape.ByHash(householdId, PlotShape.SideSalt, Config.HomeYardSideQuarters), 4);
        Fixed otherEnd = Fixed.FromRatio(PlotShape.ByHash(householdId, PlotShape.OtherSideSalt, Config.HomeYardOtherSideQuarters), 4);
        Fixed back = Fixed.FromRatio(PlotShape.ByHash(householdId, PlotShape.BackSalt, Config.HomeYardBackQuarters), 4);
        bool gateOnTheLeft = PlotShape.ByHash(householdId, PlotShape.WhichSideSalt, TheTwoEnds) == 0;
        PlotShape plot = gateOnTheLeft
            ? PlotShape.Of(front, facing, centre, house, gateEnd, otherEnd, back)
            : PlotShape.Of(front, facing, centre, house, otherEnd, gateEnd, back);
        return plot with { Doorstep = FrontDoorstepOf(footprint) };
    }

    /// <summary>
    /// The tiles a house marked here today would fence (D388, `organic-housing.md §3.5`): the
    /// plot's rectangle less what the paint, the water, a building or another plot clips off — the
    /// house's own two tiles always. Fixed on the household at the marking; this is the one place
    /// the fence is decided.
    /// </summary>
    private static bool IsOneOf(IReadOnlyList<GridPos> tiles, GridPos tile)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i] == tile)
            {
                return true;
            }
        }

        return false;
    }

    internal List<GridPos> FencedTilesFor(PlotShape plot)
    {
        var fenced = new List<GridPos>(plot.Tiles.Count);
        for (int i = 0; i < plot.Tiles.Count; i++)
        {
            GridPos tile = plot.Tiles[i];
            bool house = IsOneOf(plot.House, tile);
            if (house
                || (Map.Contains(tile)
                    && Map.TerrainAt(tile) != Terrain.Water
                    && Zones.IsResidential(tile)
                    && !SomethingStandsAt(tile)
                    && !BesideAWell(tile)
                    && Zones.PlotOwner(tile) == 0
                    && !Zones.IsLane(tile)))
            {
                fenced.Add(tile);
            }
        }

        return fenced;
    }

    /// <summary>
    /// Whether a tile is a well's or one of the eight round it — <b>a well keeps a ring of public ground</b> (Joe, D604:
    /// <i>"homes built on top of a well - that shouldnt happens"</i>; `organic-housing.md §3.5`).
    /// </summary>
    /// <remarks>
    /// The yard clip took what stood on a tile and nothing round it, so a yard laid by a well wrapped it on three sides —
    /// both wells in Joe's Year-62 village, the fence down the well's sides and under it. A handful of wells, nine
    /// `Covers` each (the fast path, D329): cheap enough for the chooser, which asks this of every candidate's yard.
    /// </remarks>
    internal bool BesideAWell(GridPos tile)
    {
        for (int i = 0; i < Wells.Count; i++)
        {
            Footprint well = Wells[i].Footprint;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (well.Covers(new GridPos(tile.X + dx, tile.Y + dy)))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// A house's recipe with its fence (D388): the catalogue's house, plus
    /// <see cref="SimConfig.FenceLogsPerTile"/> for every yard tile the fence encloses.
    /// </summary>
    internal BuildingRecipe HomeRecipeWithFence(int yardTiles, BuildingKind dwelling = BuildingKind.Home)
    {
        BuildingRecipe house = BuildingRecipe.For(dwelling, Config);
        int fence = yardTiles < 0 ? 0 : yardTiles * Config.FenceLogsPerTile;
        if (fence <= 0)
        {
            return house;
        }

        var materials = new List<MaterialCost>(house.Materials.Count + 1);
        bool merged = false;
        for (int i = 0; i < house.Materials.Count; i++)
        {
            MaterialCost cost = house.Materials[i];
            if (cost.Goods == Goods.Logs)
            {
                materials.Add(new MaterialCost(Goods.Logs, cost.Amount + fence));
                merged = true;
            }
            else
            {
                materials.Add(cost);
            }
        }

        if (!merged)
        {
            materials.Add(new MaterialCost(Goods.Logs, fence));
        }

        return new BuildingRecipe(house.WorkTicks, materials.ToArray());
    }

    /// <summary>
    /// Give a household its plot — the tiles its fence encloses — when its house is marked out or
    /// raised at the founding, and raise its fence (D386, D388; a wall since D404). The zone map's
    /// index is maintained here, in <see cref="ReleasePlotOf"/> and in the hand-me-down, and
    /// nowhere else; it restates <see cref="Household.FencedTiles"/>.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>The house's own tiles are passed</b> so the fence is not raised on them: a house tile
    /// is already impassable and is entered only by the field whose destination it is, so a wall
    /// there is a family that can never get home (`fences-as-walls.md §3.1`). The routes notice
    /// by <see cref="WallGeneration"/>, as they notice a building by the standing generation.
    /// </remarks>
    internal void ClaimPlotFor(
        int householdId, IReadOnlyList<GridPos> fenced, IReadOnlyList<GridPos> lane, IReadOnlyList<GridPos> house) =>
        Zones.ClaimPlot(householdId, fenced, lane, house);

    /// <summary>The walls on a tile's edges (D404) — <see cref="IObstacles"/>.</summary>
    /// <remarks>
    /// ⭐ <b>The standing fences, plus whatever the site-chooser is standing for a moment</b>
    /// (<see cref="DetourOfAHouseAt"/>): a candidate plot's fence is part of the trial, so the
    /// same re-pricing that already refuses a house which would wall somebody off refuses a
    /// *fence* that would — no second sweep, no second rule.
    /// </remarks>
    public byte WallsOn(GridPos tile)
    {
        // ⭐ And a deck's sides (D858): boarded and left only at its ends — the routing reads it as a fence, with no new reader.
        byte standing = (byte)(Zones.WallsOn(tile) | DeckWallsOn(tile));
        if (_trialWalls is null)
        {
            return standing;
        }

        return _trialWalls.TryGetValue(tile, out byte trial) ? (byte)(standing | trial) : standing;
    }

    /// <summary>The fence the chooser is standing for the length of one measurement (D404).</summary>
    private Dictionary<GridPos, byte>? _trialWalls;

    /// <summary>Moves when a fence goes up or comes down (D404) — <see cref="IObstacles"/>.</summary>
    public int WallGeneration => Zones.WallGeneration;

    internal void ReleasePlotOf(int householdId) => Zones.ReleasePlot(householdId);

    public PlacementVerdict CanBuildAt(
        BuildingKind kind, GridPos position, bool alreadyStanding = false, Angle facing = default) =>
        CanBuildAt(kind, AnchorOn(kind, position), alreadyStanding, facing);

    /// <summary>
    /// Whether this building may stand here — asked of a real position, not a square (D329).
    /// </summary>
    public PlacementVerdict CanBuildAt(
        BuildingKind kind, Point where, bool alreadyStanding = false, Angle facing = default) =>
        CanBuildAt(kind, where, alreadyStanding, facing, itself: null);

    /// <summary>The placement check itself, told the footprint a moving building stands on now.</summary>
    /// <remarks>
    /// ⛔⛔ <b><c>itself</c> is the footprint a building being moved stands on now, and the ONLY thing the move may overlook</b>
    /// (`move-revamp.md §1.1`, D947). <c>alreadyStanding</c> used to skip the overlap, the doorstep, the wall-off and every
    /// covered tile to stop a moved building refusing itself — and so let one be moved onto another building, onto a
    /// doorstep, or with a 2×2's far end in the river. <c>alreadyStanding</c> now means only what it says about the
    /// VILLAGE (the unlock, the singleton, its own seam); the GROUND is asked of a move as of a fresh building, less this.
    /// </remarks>
    private PlacementVerdict CanBuildAt(
        BuildingKind kind, Point where, bool alreadyStanding, Angle facing, Footprint? itself)
    {
        // ⭐ THE TILE IS DERIVED, AND EVERY TILE-INDEXED QUESTION ASKS IT. Terrain, occupancy and
        // the cost field stay tile-indexed for ever (`gridless.md §10.2`); what became continuous
        // is where the building IS, not what the ground is like.
        GridPos position = where.ToTile();

        if (!Map.Contains(position))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        // ⭐ A BRIDGE IS DRAGGED, NOT PLACED (D549) — its own rule, `bridges.md §4`; one point is a click.
        if (BuildingsCatalog[kind]?.SpansWater == true)
        {
            return CanBridgeAt(kind, where);
        }

        // ⭐ A PASTURE FENCE IS PUT UP FROM ITS BARN (D598) — round the ground it was given, never placed by hand.
        if (BuildingsCatalog[kind]?.EnclosesPasture == true)
        {
            return PlacementVerdict.No("A pasture fence is put up from its barn's card — give the barn ground, then fence it.");
        }

        // ⭐ A ROAD IS STAKED OUT OVER A WORN PATH WITH THE PAVING BRUSH (W9, `paving.md §4.4`) — never placed.
        if (BuildingsCatalog[kind]?.Paves > 0)
        {
            return PlacementVerdict.No("A road is staked out along a worn path with the paving brush — drag it over the path.");
        }

        if (Map.TerrainAt(position) == Terrain.Water)
        {
            return PlacementVerdict.No("The ground there is under water.");
        }

        // ⛔⛔ RECTANGLE AGAINST RECTANGLE, NOT TILE AGAINST TILE (D331). Tile occupancy answered
        // this correctly while every building sat on a tile centre, and became wrong the moment
        // placement was free: **two huts a hair either side of a boundary claim different tiles and
        // stand on top of each other.** `gridless.md §7.3` promised *"collision becomes geometry
        // rather than is this tile taken"*, and this is where that promise is kept.
        // ⭐ A building being MOVED still stands where it was and would refuse itself, so its own footprint — and only
        // that — is left out (D947). Until then `alreadyStanding` skipped the whole test, and a move could land on another
        // building.
        if (SomethingOverlaps(FootprintOf(kind, where, facing), except: itself))
        {
            return PlacementVerdict.No("Something already stands there.");
        }

        // ⛔ AND NOT ON SOMEBODY'S YARD (D404). A yard's edges are walls now, so a building across
        // one has a fence running through the middle of it — the fixture's farmhouse was set down
        // with a corner on the Fletchers' yard and a wall between two of its own tiles. Asked of
        // every tile it would cover, moved or new: a building carried onto a yard is the same shape.
        List<GridPos> onTheGround = FootprintOf(kind, where, facing).CoveredTiles();

        // ⭐ A QUARRY AND A MINE STAND ON STEEP GROUND (D832; Joe: "yes, let quarries and mines stand on steep ground"). Seams
        // sit on the hills, so the ground in reach of one is steep, and his quarry beside his stone refused every tile. Decided
        // by the trade working a face — the same test the seam claim reads — never by a list of kinds.
        bool worksAFace = BuildingsCatalog.EmployedBy(kind) is JobKind faceTrade && JobsCatalog.FaceOf(faceTrade) is not null;
        for (int i = 0; i < onTheGround.Count; i++)
        {
            if (WhoseYard(onTheGround[i]) is string yard)
            {
                return PlacementVerdict.No($"That is {yard} yard.");
            }

            // ⛔ NOR ON STEEP GROUND (D814, `heights.md §13`; Joe: "Yes, as proposed"). Asked of every tile it would cover,
            // moved or new — a building carried onto a ridge is a new placement there. Not a quarry or a mine (D832, above).
            if (!worksAFace && TooSteepToBuild(onTheGround[i]))
            {
                return PlacementVerdict.No(TooSteepSentence);
            }

            // ⛔ NOR ON A BRIDGE'S END (D546): it is walkable, not an obstacle, so the overlap test above
            // cannot see it — and a building there would close the crossing it stands on.
            // ⛔ NOR ON A ROAD OR ITS STAKES (W9, S8): the stone is taken up first, with the paving brush's Take up road.
            if (RoadUnder(onTheGround[i]) is string road)
            {
                return PlacementVerdict.No(road);
            }

            if (BridgeLandsOn(onTheGround[i]))
            {
                return PlacementVerdict.No("A bridge lands there — it would close the crossing.");
            }

            // ⛔ NOR ON THE LANE IN FRONT OF A GATE (Joe, D448 — `fences-as-walls.md §9.3`). It was
            // allowed and shut the yard behind it; nothing entered a yard then, and the kitchen
            // garden will. One more lane tile the player may not build on, said in words.
            if (Zones.GateOwnerFacing(onTheGround[i]) is int gated and not 0)
            {
                string whose = FindHousehold(gated) is Household family ? $"the {family.Name}s'" : "a family's";
                return PlacementVerdict.No($"That is the lane in front of {whose} gate — it would shut their yard.");
            }

            // ⛔ NOR IN FRONT OF A DOOR (D622, `doors.md §4.5`): the tile a building's door opens onto is kept clear, said
            // by name before the sweep has to find it. A move may cover its own old doorstep, never another's (D947).
            if (WhoseDoorstep(onTheGround[i], except: itself) is string doorOf)
            {
                return PlacementVerdict.No($"That is in front of {doorOf}'s door.");
            }

            // ⛔ NOR INSIDE A FENCED PASTURE, NOR ON THE LANE AT ITS GATE (D598, `livestock.md §0.2.3` rule 3).
            if (FencedPastureAt(onTheGround[i]) is Workplace fenced)
            {
                return PlacementVerdict.No(onTheGround[i] == fenced.FenceGate
                    ? $"That is the way into {fenced.Name}'s pasture — it would shut the gate."
                    : $"That is inside {fenced.Name}'s fence.");
            }
        }

        // ⛔⛔ AND EVERY OTHER TILE THE BUILDING WILL COVER (D321). The three checks above ask
        // about the ANCHOR only, which was the whole truth while every building was one tile and
        // became a hole the day one was three: a longhouse could be marked with its far end in the
        // river, over a neighbour, or off the map, and nothing would object until it stood there.
        // ⭐ Asked of a move too since D947: this loop only asks the GROUND (the map's edge, the water), and a building's
        // own old ground is neither, so the exemption it carried was never needed here — and it let a 2×2 be moved with
        // its far end in the river.
        {
            // ⛔⛔ AT THE ANGLE IT WILL ACTUALLY STAND (D328). This defaulted the facing to zero
            // while `Mark`, `FootprintOf` and the ghost all carried one — **so for a turned
            // multi-tile building the verdict and the picture were answers about two different
            // shapes.** The ghost could be drawn green over a river the sim had not looked at.
            // *Every other caller of `FootprintOf` had been given the facing; the one that decides
            // whether the building may exist had not.*
            List<GridPos> covered = FootprintOf(kind, where, facing).CoveredTiles();
            for (int i = 0; i < covered.Count; i++)
            {
                GridPos tile = covered[i];
                if (tile == position)
                {
                    continue;
                }

                if (!Map.Contains(tile))
                {
                    return PlacementVerdict.No("It would reach outside the valley.");
                }

                if (Map.TerrainAt(tile) == Terrain.Water)
                {
                    return PlacementVerdict.No("One end of it would stand in the water.");
                }

                // ⚠️ The overlap test above has already answered "is anything standing here?" for
                // the whole rectangle. What is left for this loop is the GROUND — the two questions
                // a footprint asks of tiles rather than of other buildings.
            }
        }

        // ⛔⛔ AN UNLOCK IS NOT A PLACEMENT RULE, AND CONFLATING THEM REFUSED A LIBRARY THE VILLAGE
        // ALREADY OWNED. Relocation validates its destination through this method — so a library
        // being carried across the village was told *"nobody here can write yet"* in a valley
        // whose granary had taught them, simply because the check lives on the wrong side of the
        // question. **"May the village have one of these at all?" and "is this tile legal?" are
        // different questions**, and only the second one is about a tile.
        //
        // ⭐ So it is skipped for a building that already stands. *You do not re-earn a building by
        // moving it.*
        //
        // ⛔ A REFUSAL WITH A REASON, NOT A GREYED-OUT BUTTON (D43). The library waits on literacy,
        // and literacy comes out of the granary — so the sentence says **what to do**, not merely
        // that the answer is no. *"You cannot build this yet"* would be the untraceable outcome
        // §1.1 forbids; naming the granary makes it a plan.
        //
        // ⛔⛔ ASKED OF THE ROW, NOT OF THE KIND, AND THAT WAS A BUG BEFORE IT WAS A PRINCIPLE.
        // The first version compared `kind == BuildingKind.Library` — **a switch on a building by
        // name, which is the exact thing `buildings-catalog.md` exists to delete** — and it fired
        // on `ModdedBuildingTests`' boathouse within one test run, because that fixture's building
        // holds id 10 too. *A modder's building was refused for want of literacy it had no use
        // for.*
        //
        // ⭐ And the data-driven rule is the better sentence anyway: **you must be able to write
        // before you can build somewhere to write things down.** Any building with shelves waits
        // on literacy, including one this sim has never heard of.
        // ⛔ ONE, EVER — THE FIRST SINGLETON IN THE GAME (D38, D252). ⭐ Asked of the ROW, which is
        // the rule the literacy gate below learned the hard way: `kind == BuildingKind.TownHall`
        // would fire on a modder's building that happens to hold id 11, and would miss a modder's
        // own singleton entirely.
        //
        // ⚠️ IT COUNTS SITES AS WELL AS STANDING BUILDINGS. A marked-out hall is a hall the
        // village is going to have, and refusing the second only once the first is finished would
        // let a player queue five of them and watch four fail silently. `alreadyStanding` is the
        // relocation's flag — moving the one hall is not building a second one.
        // ⭐ The build card asks the same method (`build-cards.md §3.2`, D971), so its red line is this sentence.
        if (alreadyStanding is false && SingletonRefusal(kind) is string onlyOne)
        {
            return PlacementVerdict.No(onlyOne);
        }

        if (alreadyStanding is false && BuildingsCatalog[kind]?.Shelves > 0 && !HasLiteracy)
        {
            return PlacementVerdict.No(FirstGranaryTick == 0
                ? "Nobody here can write yet. Keeping a granary's count is what teaches it — "
                    + "build one, and give it years."
                : "Nobody here can write yet. The granary's count has not been kept long enough.");
        }

        // ⚠️ STANDING TREES ARE NOT A REFUSAL, and this is a correction rather than an
        // omission (Joe, D100). It refused a pile on wooded ground and told the player to
        // clear it first — which read the rule backwards. The village clears it: "I want
        // laborers to auto-remove the resources if a building is placed on a resource — the
        // user can if they choose to, but shouldn't have to."
        //
        // So `Mark` paints the ground for harvest instead, and a pile marked on a resource
        // waits for the clearing rather than being turned away. See `Mark`.

        // Reachable from where the people are. A building on the far bank is not a long
        // walk, it is no walk at all (D40), and it would look perfectly fine on the map.
        GridPos village = FirstHomeOrFoundingSite();
        if (!TravelCost.CanReach(village, position))
        {
            return PlacementVerdict.No("There is no route to there from the village.");
        }

        // ⛔⛔ GROUND THIS BUILDING MUST TOUCH — THE FIRST POSITIVE TERRAIN RULE IN THE GAME.
        //
        // ⚠️ IT SITS **BELOW** THE REACHABILITY CHECK ABOVE, AND THAT ORDER IS D110/D111.
        // *"NOT WATER IS NOT THE SAME AS NOT CUT OFF BY WATER."* A tile that touches the river
        // touches it on **both banks**, and the far bank is perfectly good ground that nobody can
        // walk to. `PaintTheStarterZone` made exactly this mistake — it skipped water tiles and
        // painted the far side anyway — and seed 11 froze a whole village for it.
        //
        // ⭐ So the player is told the true reason. A hut across the river is refused for having
        // no route, by the check above, and never reaches this one; a hut in a meadow is refused
        // here for being nowhere near the water. **Two different mistakes, two different
        // sentences**, which is what stops *"why not there?"* being unanswerable (D43).
        if (TouchRefusal(kind, position) is string notTouching)
        {
            return PlacementVerdict.No(notTouching);
        }

        // ⭐ AND A LODGE NEEDS SOMETHING TO HUNT — the same shape one building over, and the third
        // question the ground gets asked. Joe: *game lives in the forest*, so a lodge in open
        // meadow is not a lodge, it is a warehouse with a job title.
        //
        // ⚠️ A REACH, NOT A TOUCH, WHICH IS WHY IT IS NOT `MustTouch`. A fishery stands ON the
        // bank; a lodge stands where its RANGE holds woods, and the range is wide. Asking it to
        // touch a tree would put every lodge in the treeline and none of them near a village.
        if (HuntingRefusal(kind, position) is string nothingToHunt)
        {
            return PlacementVerdict.No(nothingToHunt);
        }

        // ⭐ AND A QUARRY OR A MINE STANDS NEAR ITS SEAM (Joe, D540: *"same way fishing hut is for water"*,
        // *"4 tiles"*; `specs/seam-reach.md`). The fishery's family — a rule about where the building may stand —
        // asked of a reach like the lodge's. ⚠️ Counted only where the village can walk (D110/D111): rock across
        // the river is not near, it is cut off, and the sentence says which mistake it is.
        if (BuildingsCatalog[kind]?.MustBeNear is NearRule near
            && WhyNotNearItsGround(kind, onTheGround, near, village, itself) is string notNear)
        {
            return PlacementVerdict.No(notNear);
        }

        // Legal, but perhaps unwise — and that is the player's call to make (D43). Two
        // things can be unwise about one tile, so they are collected rather than returned
        // from the first `if`: losing the distance warning because the ground also happened
        // to be sown would be the quieter half of a two-part mistake.
        string? standingCrop = WarningForBuildingOverACrop(position);

        // ⛔⛔ THE DISTANCE WARNING IS GONE (Joe, 2026-09-02: *"remove the distance warning
        // altogether"*), AND IT WENT OUT ONE DAY AFTER BEING REWRITTEN.
        //
        // It said *"that is 11 tiles from the village; it budgets 8"*, and Joe's first question
        // was the right one: *"people spend their time walking anywhere — im not sure what this
        // warning or line does now?"* D272 answered that by making it state the cost rather than
        // the budget — *"a pair of hands here does about 14% of the work a pair at the door
        // would"* — and one day of play settled it anyway: **a warning that fires on most of the
        // map is not a warning, it is a status bar.** `MaxHomeToWorkTiles` is 8 in a valley 120
        // tiles across, so nearly anywhere the player might expand tripped it.
        //
        // ⚠️ **The fishing hut is what made that undeniable**: the river is 2.5% of the valley
        // and always at the periphery (`pathfinding-and-water.md §12`), so a fishery could never
        // be placed WITHOUT the warning — the game nagging about the one spot it had just told
        // the player to build on.
        //
        // ⭐ The consequence itself is not lost, and that is why this is a deletion rather than a
        // regression: `LabourAllocator.DescribeTheCommute` still puts the same sentence on the
        // VILLAGER who actually walks it — *"it is 19 tiles to the forester's hut, so they bring
        // back about a third of what a pair of hands at the door would"* — which is the moment it
        // is true of somebody rather than of a tile. **The fact moved to where it has a subject.**
        // `SimWorld.ShareOfTheDayThatIsWork` is still the one copy of the arithmetic.
        string? longHaul = WarningForAFarmFarFromAStore(kind, position);

        // ⛔⛔ AND THE ONE THAT COST A VILLAGE (D322). Marking a building with no builder's hut
        // standing said "Marked out. The village will raise it when it can spare the hands." —
        // cheerful, and false: it cannot spare them, it has nowhere to put them, and nothing will
        // ever be raised. **The truth was in the village log the whole time and the line the player
        // reads at the moment of clicking contradicted it.**
        // ⭐ A WARNING RATHER THAN A REFUSAL, deliberately: laying a village out before you have the
        // hut is a reasonable thing to want, and this project's rule is that *a refusal is
        // information, not a dismissal*. The ghost turns amber and says why; it does not say no.
        string? noBuilders = WarningForNothingToRaiseItWith(kind);

        // ⛔ AND NOT IF IT WALLS SOMETHING IN (D383). Buildings are obstacles now, so a building
        // can close the last free tile beside a home, a store or a site — or stand in a pocket
        // nobody could reach. Two sweeps of the valley, cheap enough for the ghost to read every
        // frame, so the reason shows before the click. ⚠️ LAST, after every cheaper refusal: a
        // guard's scan of the bank for a fishing-hut site asks this of thousands of tiles, and
        // paying twenty thousand steps for each before the water rule had its say made the
        // fishery guards eight times slower. ⭐ Asked of a move too since D947, less its own old footprint and door: the
        // index still holds it at its old spot, so its old ground stays closed in both sweeps (the cautious reading).
        if (WhatThisWouldWallOff(FootprintOf(kind, where, facing), except: itself) is string walledOff)
        {
            return PlacementVerdict.No(walledOff);
        }

        if (standingCrop is null && longHaul is null && noBuilders is null)
        {
            return PlacementVerdict.Fine;
        }

        return PlacementVerdict.Yes(
            string.Join(
                ' ',
                new[] { standingCrop, longHaul, noBuilders }.Where(
                    static line => !string.IsNullOrEmpty(line))));
    }

    /// <summary>
    /// ⭐ A farm far from a store halves its own harvest, and until D194 nothing said so.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The distance warning above measures the wrong walk for a farmhouse.</b> It asks how
    /// far the building is from the <em>village</em>, which is about people's days; a farm's
    /// binding walk is to <b>the nearest store that takes food</b>, because that is where every
    /// armful past the first one goes (`crops-and-orchards.md §3.2a`). Measured, a farm ten
    /// ticks out brings in six tiles a hand against a well-sited farm's thirteen — <b>the
    /// single largest legible consequence in the farm, and it happened silently.</b>
    /// </para>
    /// <para>
    /// <b>⭐ AND IT IS THE LEVER THE PLAYER ACTUALLY HAS.</b> Thirteen tiles ten ticks from a
    /// granary is physically impossible — autumn is 120 ticks and it needs about 230 — so
    /// *"build a store near the fields"* is not advice, it is the only thing that works.
    /// </para>
    /// <para>
    /// <b>Warned, never refused</b> (D43, D86), and <b>only past the haul the economy budgets
    /// for</b>, so a farm beside the granary is not nagged — D42's one considered sentence
    /// rather than an alert the player learns to click past.
    /// </para>
    /// </remarks>
    private string? WarningForAFarmFarFromAStore(BuildingKind kind, GridPos position)
    {
        if (kind != BuildingKind.Farmhouse)
        {
            return null;
        }

        int haul = HaulWalkFrom(position);
        int budgeted = VillageEconomy.FieldHaulTicksBudgeted(Config);

        if (haul < 0)
        {
            return "There is no store here that takes food, so every armful of the harvest "
                + "will be set down where it stands.";
        }

        if (haul <= budgeted)
        {
            return null;
        }

        int derived = VillageEconomy.FieldTilesOneFarmerKeeps(Config);
        int share = ReapableShareAt(new Workplace
        {
            Store = NewStockpile(),
            Id = -1,
            Kind = JobKind.Farmer,
            Name = "ghost",
            Position = Point.CentreOf(position),
            Capacity = 1,
        });

        int tiles = derived * share / 100;
        return $"That is a {haul}-tick walk to the nearest store that takes food. A farmer "
            + $"there brings in about {(tiles < 1 ? 1 : tiles)} tiles of crop against "
            + $"{derived} beside a store — build a store near the fields.";
    }

    /// <summary>
    /// ⭐ Building over a standing crop is allowed, and it is said out loud (Joe, D161).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Warned, not refused, and Joe ruled it that way.</b> The alternative was tempting — a
    /// sown field is a year of food and a house on it destroys the lot — but refusing would let
    /// a field <em>permanently block the village from housing itself</em>, and D42 already
    /// settled that the player picks the neighbourhood. So this is D43's pattern exactly: a
    /// decision with a consequence, stated, rather than an error.
    /// </para>
    /// <para>
    /// <b>A bare <see cref="Terrain.Field"/> says nothing</b>, because nothing is lost — the
    /// ground is ploughed and empty. Only a crop actually standing is worth a sentence, which
    /// is the restraint D147 applies to the idle ring: a marker that fires for everything is
    /// the always-on alert D42 and D123 deleted.
    /// </para>
    /// </remarks>
    /// <summary>Nothing in the village can raise this, and the player should hear it now (D322).</summary>
    /// <remarks>
    /// ⚠️ Asks <c>HasABuildersHut</c> — a STANDING hut, not seats and not a staffed one — because
    /// that is the same question the site inspector and the mark-time narration already ask, and
    /// three surfaces disagreeing about one fact is what made this bug so expensive.
    /// ⭐ Silent for free buildings: a pile or a builder's hut costs no work, so it goes up without
    /// anybody building it — warning there would train the player to ignore the warning.
    /// </remarks>
    private string? WarningForNothingToRaiseItWith(BuildingKind kind)
    {
        if (HasABuildersHut())
        {
            return null;
        }

        BuildingRecipe recipe = BuildingRecipe.For(kind, Config);
        if (recipe.TotalMaterials == 0 && recipe.WorkTicks == 0)
        {
            return null;
        }

        return "No builder's hut stands, so nobody will raise it — one costs nothing but the "
            + "ground it stands on.";
    }

    private string? WarningForBuildingOverACrop(GridPos position) =>
        Map.TerrainAt(position) switch
        {
            Terrain.Sown =>
                "That ground is sown — building here loses this year's crop from it.",
            Terrain.Ripe =>
                "That ground is standing ripe — building here loses the harvest on it.",
            _ => null,
        };

    /// <summary>
    /// Mark out a building. It exists as a site, not a building, until somebody raises it.
    /// </summary>
    /// <returns>The verdict; the site is only created when it allows.</returns>
    /// <remarks>
    /// ⭐ <b>Building over a standing crop is allowed and said out loud</b> — see
    /// <see cref="WarningForBuildingOverACrop"/>.
    /// </remarks>
    /// <summary>Mark a building out on a tile, its door toward the nearest store (D623, `doors.md §4.7`, Joe's call 4).</summary>
    /// <remarks>
    /// ⭐ <b>The facing nobody chose is the ghost's starting facing</b>, so a building marked without one — by a test, a
    /// harness, a player who never presses R — opens toward the village instead of north (46 % of Joe's buildings were
    /// never turned, `doors.md §3`). It turns only as <see cref="FacingTheFoundingSite"/> does, so its tiles are the
    /// ones it always covered: ⛔ until D623 this said <i>"every existing caller means facing north"</i>.
    /// </remarks>
    public PlacementVerdict Mark(BuildingKind kind, GridPos position) =>
        Mark(kind, AnchorOn(kind, position), FacingTheNearestStore(kind, AnchorOn(kind, position)));

    public PlacementVerdict Mark(BuildingKind kind, Point position) =>
        Mark(kind, position, FacingTheNearestStore(kind, position));

    /// <summary>Mark a building out, turned the way the player is holding it (D320).</summary>
    /// <remarks>
    /// ⭐ <b>An overload rather than a changed signature</b>, because every existing caller means
    /// "facing north" and saying so at ninety call sites would be noise. The facing rides on the
    /// construction site and reaches the finished building years later.
    /// </remarks>
    public PlacementVerdict Mark(BuildingKind kind, GridPos position, Angle facing) =>
        Mark(kind, AnchorOn(kind, position), facing);

    /// <summary>
    /// ⭐⭐ Mark a building out <b>where the player actually put it</b> (gridless 2c, D329).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The tile overload above is not a shim.</b> Everything the sim places itself — a home
    /// chosen inside a painted zone, the founding layout, the two free gifts — belongs on a tile
    /// centre and says so by calling it (Joe's call). **Only what the player places by hand is
    /// free**, and that comes through here.
    /// </remarks>
    public PlacementVerdict Mark(BuildingKind kind, Point where, Angle facing)
    {
        GridPos position = where.ToTile();
        if (WhyNotYet(kind) is string locked)
        {
            return PlacementVerdict.No(locked);
        }

        PlacementVerdict verdict = CanBuildAt(kind, where, facing: facing);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        // A bridge marked at one point is a click (D549): a stone rebuild, or the drag's own refusal.
        if (BuildingsCatalog[kind]?.SpansWater == true)
        {
            return MarkBridge(kind, where, where);
        }


        BuildingRecipe recipe = BuildingRecipe.For(kind, Config);

        // ⭐ THE GIFT IS SPENT HERE, ON THE FIRST ONE MARKED. The villagers gathered the materials;
        // the crew still raise it, so the work stands and only the cost falls away.
        if (TheLibraryGiftCovers(kind))
        {
            AFreeLibraryIsOwed = false;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate("The timber and stone for the library were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE GREAT LIBRARY'S (W5, D922): asked of the row, as the library's is.
        if (TheGreatLibraryGiftCovers(kind))
        {
            AFreeGreatLibraryIsOwed = false;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate($"The timber and stone for the {BuildingsCatalog[kind]!.Name} were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE SMITHY'S (D444): the third gift, the same two rules — asked of the ROW (the trade
        // it employs), like the two around it, so a modder's forge can be the gift too.
        if (TheSmithyGiftCovers(kind))
        {
            AFreeSmithyIsOwed = false;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate("The timber and stone for the smithy were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE CEMETERY'S (W4, D906, Joe: *"first free"*): the row with the fewest graves, the same two rules.
        if (TheCemeteryGiftCovers(kind))
        {
            AFreeCemeteryIsOwed = false;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate($"The timber and stone for the {BuildingsCatalog[kind]!.Name} were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ THE SAME GIFT, THE SAME PLACE, THE SAME TWO RULES (D252): the materials fall away and
        // the work stands, because a building that appeared finished would be the only one in the
        // game nobody built. Asked of the ROW, like the library's above.
        if (TheTownHallGiftCovers(kind))
        {
            ATownHallIsOwed = false;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate("The timber and stone for the founders' hall were gathered by the village. "
                + $"Nobody was asked to. {Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        string name = NameFor(kind);

        // ⭐ THE VILLAGE CLEARS THE GROUND, THE PLAYER DOES NOT HAVE TO (Joe, D100).
        //
        // Marking anything on a tile that still has something standing paints that tile for
        // harvest, and the laborers who already do that work come and take it (D87). No new
        // machinery: the brush, the errand and the deposit rule all exist, and this simply
        // states the intent for them.
        //
        // "The user can if they choose to, but shouldn't have to" — so a player who clears it
        // by hand first sees exactly the same outcome, one step sooner.
        // ⭐ EVERY TILE IT WILL COVER (B5, D497), not the one it is filed under.
        bool groundIsBusy = AskForTheGroundUnder(FootprintOf(kind, where, facing));

        // ⭐ A FREE BUILDING IS NOT A CONSTRUCTION SITE, AND THAT IS THE POINT (D96, D108). It
        // costs nothing and owes no work, so a site for one would be a builder walking over to
        // a footprint to do nothing — and worse than pointless: D95 built the cart's refusal of
        // logs on top of a pile that WAS a site, and the window between marking one and it
        // standing left a forester with nowhere on earth to put a load. Nothing was built at
        // all, 0 homes. Raising it here closes that window rather than narrowing it.
        //
        // ASKED OF THE RECIPE, NOT OF THE KIND (D108). It read `kind == BuildingKind.Pile`,
        // which was true while the pile was the only free building and would have been the
        // sixth silent special case the day a second one arrived. "Does it cost anything?" is
        // the question this branch is actually asking.
        if (recipe.TotalMaterials == 0 && recipe.WorkTicks == 0)
        {
            // Clear ground: it stands now. Wooded ground: it stands the moment the wood is
            // gone, and THE CLEARING IS WHAT IT COSTS (D96) — which is still true, and is
            // now a price the village pays rather than an errand the player is sent on.
            if (!groundIsBusy)
            {
                RaiseFreeBuilding(kind, where, name, facing);
                Narrate($"{Capitalised(name)} was laid out on cleared ground. " +
                    $"{Clock.SeasonAndYear()}.", LogCategory.Building);
                return verdict;
            }

            var pending = new PendingBuilding(where, kind, facing);
            if (!_waitingOnTheGround.Contains(pending))
            {
                _waitingOnTheGround.Add(pending);
                BuildingGeneration++;
            }

            Narrate($"{Capitalised(name)} is marked out, and the ground is being cleared for "
                + $"it first. {Clock.SeasonAndYear()}.", LogCategory.Building);
            return verdict;
        }

        RaiseSiteFor(kind, where, name, recipe, forHouseholdId: 0, facing: facing);
        return verdict;
    }

    /// <summary>
    /// Mark out a house for a household that has none (D102).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Internal, because a house is not player-placed and that is settled (D42).</b> The
    /// player paints the neighbourhood and <see cref="Household.ChooseSite"/> picks the tile,
    /// because <c>MaxHomeToWorkTiles</c> is the bound the food economy is derived against.
    /// What D102 changes is only that the house then has to be built.
    /// </para>
    /// <para>
    /// It does not go through <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/>: <c>ChooseSite</c> has already found
    /// painted, reachable, buildable ground and thrown if there was none, so asking again
    /// would be a second opinion that can only disagree.
    /// </para>
    /// <para>
    /// <b>⭐ AND THAT SENTENCE IS TRUE AS OF D111, WHICH IT WAS NOT WHEN IT WAS WRITTEN.</b>
    /// <c>ChooseSite</c> scored candidates with a ruler and only checked that a tile was not
    /// water — never that it was not <em>cut off by</em> water — so "reachable" was a claim
    /// nothing backed. It walks the shared cost field now, and the starter zone does too.
    /// The warning below is kept as the guard on that promise rather than removed as
    /// redundant: <b>it should never fire again, and that is exactly why it stays.</b>
    /// </para>
    /// </remarks>
    internal void MarkHome(int householdId, HomeSite site)
    {
        GridPos position = site.Front;

        // ⭐ A SITE IS A CLAIM (D386, `specs/organic-housing.md §3.4`): the plot is the household's
        // from the day the house is marked out, so the next family's chooser cannot take ground
        // under a house that is still a plan. Released if the site is abandoned or finished
        // for nobody. ⭐ AND THE FENCE IS FIXED THAT DAY (D388): the yard as it stands now is what
        // gets built, a log a tile on the recipe, and the brush never moves it afterwards.
        PlotShape plot = PlotFor(site.Front, site.Facing, householdId);
        List<GridPos> fenced = FencedTilesFor(plot);
        ClaimPlotFor(householdId, fenced, plot.Lane, plot.House);
        if (FindHousehold(householdId) is Household family)
        {
            family.WhyHere = site.WhyHere;
            family.FencedTiles = fenced;
        }

        int yardTiles = fenced.Count - plot.House.Count;

        // ⭐ AT THE CHOSEN TIER (`house-tiers.md §4.5`, D721): that row's recipe and work, with the fence. The cabin's words
        // and price are today's to the letter, so a village that never chose marks exactly what it always did.
        BuildingKind dwelling = HomesBuiltAs;
        BuildingRecipe recipe = HomeRecipeWithFence(yardTiles, dwelling);
        string house = dwelling == BuildingKind.Home ? "a house" : WithArticle(BuildingsCatalog.NameOf(dwelling));
        string name = yardTiles > 0 ? $"{house} and {yardTiles} tiles of fence" : house;

        // ⚠️ AND WHEN THAT PROMISE IS BROKEN, SAY SO (D110). `ChooseSite` is supposed to have
        // found reachable ground, and in seed 11 of the twelve-seed arm it did not — a house
        // at (-1,-5), on the far bank, which no builder could ever walk to. It cost that
        // village its whole future and there was not one line in the log about it.
        //
        // Logged rather than refused, deliberately: refusing here would leave a roofless
        // family with no site and no explanation, which is the worse of the two silences. The
        // build queue skips what it cannot reach (see `NextToBuild`), so the damage is
        // contained; this is what makes the cause findable rather than the symptom.
        if (!TravelCost.CanReach(FirstHomeOrFoundingSite(), position))
        {
            Log(Logging.LogLevel.Warn, "placement",
                $"A house was sited at {position} for household {householdId}, and there is no "
                + $"route to it from the village — so nobody can ever build it. "
                + $"{Clock.SeasonAndYear()}.");
        }

        // The same rule every other site gets (D100): if something is standing here, the
        // village clears it, and nothing is built until it has — under BOTH of the house's tiles
        // (B5, D497; D496 measured 30 of 80 houses standing on a tree or rock under the other).
        AskForTheGroundUnder(HomeFootprintAt(site.Front, site.Facing));

        RaiseSiteFor(
            dwelling, HomeAnchorOn(site.Front, site.Facing), name, recipe, householdId,
            facing: site.Facing);
    }

    /// <summary>
    /// Every building waiting to be raised, in the order the village will get to them (D104).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE ORDER IS THE ORDER THINGS WERE MARKED. Nothing else.</b> Workplace ids only
    /// ever increase, so "first marked, first built" needs nothing stored and no rule anybody
    /// has to learn — which is the whole of what a player expects from a queue.
    /// </para>
    /// <para>
    /// <b>It was briefly "everything the player marked, then the houses" (D102), and Joe's
    /// village froze to death because of it.</b> He marked a granary in his first spring; it
    /// went in front of two houses that had been waiting since tick 4, took every builder for
    /// forty logs and sixty ticks of work, and <b>nobody ever got a roof</b>. Measured, exactly
    /// as he played it: <b>0 alive, 4 frozen, 0 houses</b>, the granary stuck at 46 of 60 —
    /// against 4 alive and 2 houses in the same opening without it.
    /// </para>
    /// <para>
    /// <b>Marking order solves what D102's rule was for, without that.</b> The founding case
    /// it existed to fix — two houses marked at tick 4 starving the woodcutter's hut — comes
    /// out right anyway, because the player marks the hut at tick 0 and `HouseTheRoofless`
    /// does not run until tick 4. <b>The hut is simply earlier.</b>
    /// </para>
    /// <para>
    /// ⚠️ <b>What it does not solve, and the honest limit of it:</b> a hut marked in year
    /// twenty queues behind every house already waiting, and there is no way to say
    /// <em>"that one first"</em>. That is what an editable priority list is for (Joe), and
    /// this is the order it should default to.
    /// </para>
    /// <para>
    /// The list is rebuilt on each call rather than maintained, for the reason
    /// <see cref="HomeSiteFor"/> gives: a cached order is one more thing that can disagree
    /// with the world.
    /// </para>
    /// </remarks>
    public List<Workplace> BuildQueue()
    {
        var queue = new List<Workplace>();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { IsFinished: false })
            {
                queue.Add(Workplaces[i]);
            }
        }

        // Rank first, then id — so a site nobody has touched sits where it was marked, and a
        // site the player moved sits where they put it (D105).
        queue.Sort(static (a, b) =>
        {
            int byRank = a.EffectiveQueueRank.CompareTo(b.EffectiveQueueRank);
            return byRank != 0 ? byRank : a.Id.CompareTo(b.Id);
        });

        return queue;
    }

    /// <summary>
    /// The site at the head of the build queue — what a builder walks out to (D108).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ The queue is what decides which site a builder goes to, and that is the whole
    /// of the rule.</b> Sites stopped being staffed when the hut arrived, so something had
    /// to say which one the crew works; making it the head of the queue means the player's
    /// ▲ Sooner / ▼ Later (D105) still moves real hands, and D102's guarantee — what the
    /// player marked before a house the village marked for itself — survives as marking
    /// order rather than as a rank the allocator applied. <b>The whole crew works the front
    /// of the queue</b>, which is what a queue means and what makes <em>"3rd of 5"</em> a
    /// sentence a player can plan against.
    /// </para>
    /// <para>
    /// <b>⚠️ A SITE NOBODY CAN WALK TO IS SKIPPED, NOT QUEUED BEHIND.</b> Measured, and it
    /// killed seed 11 of twelve: <c>ChooseSite</c> put a house at (-1,-5) on the far bank,
    /// and because the whole crew works the head of the queue, <b>every builder spent a
    /// century walking toward a place they could never arrive at</b> — eight sites behind it
    /// never raised, four households of eleven ever roofed, thirteen hundred logs in the warehouse,
    /// nobody starved, nobody frozen, the village simply aged out. That is the silent
    /// unrecoverable death §0.1 rules out.
    /// </para>
    /// <para>
    /// <b>It is the same question <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> refuses on</b>, asked from the same
    /// anchor — so a site the player could never have marked cannot arrive by another door and
    /// stop the village building. <b>The site that produced it should never have been marked</b>
    /// (see <see cref="MarkHome"/>); skipping it here is the belt to that braces, because one
    /// impossible footprint must not be able to cost a village its whole future.
    /// </para>
    /// <para>
    /// <b>One pass and no allocation</b>, unlike <see cref="BuildQueue"/>, which sorts. This
    /// is asked by every builder on every tick, and the suite has already been taught once
    /// what a per-tick per-villager scan costs (D87 — four minutes to over ten).
    /// </para>
    /// </remarks>
    /// <summary>
    /// The first site in the queue that a builder could actually put a day's work into.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ D135, and it is head-of-line blocking.</b> <see cref="NextToBuild"/> answers *what
    /// is first*, which is what the player's queue means and what materials should chase. Every
    /// builder asked only that — so when the head was short of timber and no store had any,
    /// **every builder in the village stood still**, however many sites behind it were stocked
    /// and ready. Measured: *"a house — 30 logs delivered, 0 still wanted"* sat untouched for
    /// three years while the builders shuttled for the site in front of it.
    /// </para>
    /// <para>
    /// Joe watched the same thing and described it exactly: <i>"the builder shouldn't just sit
    /// at the building waiting."</i> His woodcutter's hut was *"Queue: 1st of 3"* at 12 of 25
    /// logs with *"Work: 0 of 40 ticks done"*, and two sites queued behind it.
    /// </para>
    /// <para>
    /// <b>⚠️ THIS DOES NOT REORDER THE QUEUE, and that distinction is D102's.</b> Marking a
    /// granary in the first spring once jumped it ahead of two houses and killed the village,
    /// so the queue decides <em>where scarce timber goes</em> and still does — fetching always
    /// serves the head. What this changes is only what a builder does with time they would
    /// otherwise spend standing next to a site they cannot advance. Priority over materials,
    /// not over labour.
    /// </para>
    /// </remarks>
    /// <summary>Whether anywhere in the village is holding this good right now.</summary>
    public bool AnyStoreHolding(Goods goods)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Gives(goods) && StoreBuildings[i].Store[goods] > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The site a builder should serve right now — <b>the first in queue order they can
    /// actually advance</b> (D213).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ D135'S BUG, ARRIVING THROUGH A SECOND MATERIAL.</b> That decision gave a builder
    /// somewhere to go when the head of the queue was starved — *"the builder shouldn't just sit
    /// at the building waiting"* — and it asked <see cref="NextBuildableSite"/>, which only ever
    /// answers with a site that <b>already has everything</b> and is merely short of work. While
    /// timber was the only material that was nearly always true: the village makes logs, so a
    /// starved head was rare and short-lived.
    /// </para>
    /// <para>
    /// <b>Stone is not like that.</b> Nothing produces it until the player paints a seam, so
    /// *"the head wants something the village has not got"* is the NORMAL state of a fresh
    /// village — and the head then blocked every site behind it for ever. Measured before this
    /// existed: a played founding went to <b>0 alive, 4 frozen, no house ever built</b>, and a
    /// century of the shipped village finished at <b>0 alive</b> with four sites queued and 116
    /// logs in store. The houses were affordable the whole time and nobody could reach them.
    /// </para>
    /// <para>
    /// <b>⚠️ THE QUEUE IS STILL NOT REORDERED, which is D102's line and it holds.</b> This walks
    /// the same order <see cref="NextToBuild"/> does and prefers the head whenever the head can
    /// be advanced at all — so scarce timber still goes where the player pointed. What moves is
    /// only which site a builder serves when the head is waiting on something that does not
    /// exist yet.
    /// </para>
    /// <para>
    /// <b>⭐ ONE ORDERING, ASKED IN ONE PLACE.</b> <c>WorkTheSite</c> and <c>LoadMaterials</c>
    /// both ask this, so the site somebody walks to a store for and the site they carry the load
    /// back to cannot disagree — which is D157's rule about two orderings over one list being
    /// the shape of half the bugs in this project.
    /// </para>
    /// </remarks>
    public Workplace? NextSiteToServe()
    {
        Workplace? best = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false } plan
                || !FootprintIsClear(candidate)
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            // Either it is paid for and merely owes work, or the next thing it wants is
            // standing in a store somewhere. Anything else is a site nobody can move today.
            if (plan.NextMaterialWanted() is Goods wanted && !AnyStoreHolding(wanted))
            {
                continue;
            }

            if (best is null
                || candidate.EffectiveQueueRank < best.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == best.EffectiveQueueRank
                    && candidate.Id < best.Id))
            {
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ The site <b>this</b> builder should serve: the first in queue order that no other builder is serving (Joe, D602)
    /// — or, when every site a builder could serve already has one, <see cref="NextSiteToServe()"/>'s answer, the head
    /// first.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe, on his Year-70 village: <i>"despite having 3 builders, it takes a long time (months!) for a builder to start
    /// building after a building blueprint/ghost is placed."</i> Every builder served the head, so nine sites went up one
    /// at a time — the last 415 ticks after it was marked — with the timber for all of them in store.
    /// </para>
    /// <para>
    /// <b>⚠️ D102'S LINE HOLDS: SCARCE MATERIALS STILL GO WHERE THE QUEUE POINTS.</b> A site behind others is served only
    /// when the stores hold what every reachable site ahead of it still owes of the good it next wants — their whole
    /// recipes, not an armful — and its own share on top. So spreading spends surplus only: timber for one house raises
    /// the first, as it always did.
    /// </para>
    /// <para>
    /// ⛔ <b>Not an index, and it need not be one:</b> the served set is gathered from the villagers each time a builder
    /// decides — a handful of builders over a handful of sites, never per tick or per frame
    /// (`multi-material-construction.md §4.1`).
    /// </para>
    /// </remarks>
    public Workplace? NextSiteToServe(Villager builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        HashSet<int> served = SitesOtherBuildersServe(builder);
        List<Workplace> queue = BuildQueue();
        GridPos village = FirstHomeOrFoundingSite();
        int[] owedAhead = new int[builder.Carried.Slots];
        bool behind = false;
        for (int i = 0; i < queue.Count; i++)
        {
            Workplace candidate = queue[i];
            ConstructionSite plan = candidate.Construction!;
            if (!FootprintIsClear(candidate) || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            // The head is D213's: anything of what it wants in store will do. Behind it, the surplus over what the sites
            // ahead still owe must pay this site's own share of that good — a site half-paid with the last spare log only
            // sits there while its builder doubles back.
            Goods? wanted = plan.NextMaterialWanted();
            bool affordable = wanted is not Goods good
                || (behind
                    ? HeldForBuilding(good) >= owedAhead[(int)good] + plan.StillNeeded(good)
                    : HeldForBuilding(good) > 0);
            if (affordable && !served.Contains(candidate.Id))
            {
                return candidate;
            }

            behind = true;
            for (int g = 0; g < owedAhead.Length; g++)
            {
                owedAhead[g] += plan.StillNeeded((Goods)g);
            }
        }

        return NextSiteToServe();
    }

    /// <summary>
    /// The sites builders other than this one are serving (D602) — counted only while alive and seated at a builder's hut,
    /// so a stale id on somebody who has changed trade holds nothing. The one place that says it.
    /// </summary>
    public HashSet<int> SitesOtherBuildersServe(Villager builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var huts = new List<int>();
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Builder && !Workplaces[i].IsSite)
            {
                huts.Add(Workplaces[i].Id);
            }
        }

        var served = new HashSet<int>();
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager other = Villagers[i];
            if (other.Alive && other.Id != builder.Id && other.ServingSiteId != 0 && huts.Contains(other.WorkplaceId))
            {
                served.Add(other.ServingSiteId);
            }
        }

        return served;
    }

    /// <summary>How much of a good the stores a builder fetches from hold between them (D602).</summary>
    private int HeldForBuilding(Goods goods)
    {
        int held = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Gives(goods))
            {
                held += StoreBuildings[i].Store[goods];
            }
        }

        return held;
    }

    /// <summary>
    /// The first site, in queue order, that is paid for and already begun — work owed and
    /// nothing else (D453).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A builder finishes what was started before fetching for anything else</b>, and the
    /// quota keeps one hand for it when <c>free / 2</c> would round the builders to nobody.
    /// Found in D414 and measured in D453: a warehouse stood at <b>43 of 45 work for two years</b>
    /// in a fed village, because four hands less food and fuel left one spare and half of one is
    /// none. Its materials were already spent; only two ticks of a pair of hands were owed.
    /// </para>
    /// <para>
    /// <b>⚠️ BEGUN, NOT MERELY STOCKED, and that is what keeps it from being D103's rule.</b>
    /// "Never round a willing hand down to nobody" killed seed 11 of eleven — a builder kept for
    /// any marked site fetches for the head for ever. A begun site needs no fetching, so the hand
    /// it keeps costs the work it owes and then goes back. Finishing it moves no timber, so
    /// D102's queue still decides where scarce materials go.
    /// </para>
    /// </remarks>
    public Workplace? BegunSiteWithWhatItNeeds()
    {
        Workplace? best = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false, HasMaterials: true } plan
                || plan.WorkDone == 0
                || !FootprintIsClear(candidate)
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            if (best is null
                || candidate.EffectiveQueueRank < best.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == best.EffectiveQueueRank
                    && candidate.Id < best.Id))
            {
                best = candidate;
            }
        }

        return best;
    }

    public Workplace? NextBuildableSite()
    {
        Workplace? best = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false, HasMaterials: true }
                || !FootprintIsClear(candidate)
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            if (best is null
                || candidate.EffectiveQueueRank < best.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == best.EffectiveQueueRank
                    && candidate.Id < best.Id))
            {
                best = candidate;
            }
        }

        return best;
    }

    public Workplace? NextToBuild()
    {
        Workplace? head = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false }
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            // The same ordering BuildQueue sorts by, asked as a comparison: rank, then id,
            // so a site nobody has touched sits where it was marked. Two orderings that must
            // agree is the shape of half the bugs in this project's history, so this one is
            // guarded by a test that walks the queue and asks for its head.
            if (head is null
                || candidate.EffectiveQueueRank < head.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == head.EffectiveQueueRank
                    && candidate.Id < head.Id))
            {
                head = candidate;
            }
        }

        return head;
    }

    /// <summary>An unfinished construction site standing on this tile, or null.</summary>
    /// <remarks>
    /// <b>The site is read from where the villager is standing, not from a field on them</b>
    /// (D108). A builder walks to a site as an errand now, so the two legs of the job —
    /// loading materials, then raising the building — can no longer re-derive it from
    /// <c>WorkplaceOf(villager).Construction</c>, which is the hut and has none. A
    /// <c>Villager.SiteId</c> would be exactly the set-and-not-cleared flag D66 and D71 argue
    /// against, and would have to be hashed; asking the position is D87's rule, and the
    /// position is already remembered as the errand they set off for.
    /// </remarks>
    public Workplace? SiteAt(GridPos position)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(position)
                && Workplaces[i].Construction is { IsFinished: false })
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Move a site one place up or down the build queue (D105, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe's answer to his own village freezing:</b> <em>"I think this is solved by letting
    /// the user increase/decrease the priority level of a building under construction."</em>
    /// It is, and it is the better answer than any rule about which KINDS of building matter
    /// most — the village cannot know whether this winter needs a granary or a roof, and the
    /// player can.
    /// </para>
    /// <para>
    /// <b>A swap with the neighbour, not a number the player nudges.</b> One press moves it
    /// exactly one place, always — where incrementing a priority value would sometimes move it
    /// past two things and sometimes past none, depending on what its neighbours happened to
    /// hold. The panel says <em>"3rd of 5"</em>, so pressing up had better make it 2nd.
    /// </para>
    /// <para>
    /// Returns false when there is nowhere to move — already first, already last, or not a
    /// site at all — so the view can say nothing happened rather than pretending.
    /// </para>
    /// </remarks>
    public bool MoveInBuildQueue(Workplace site, int places)
    {
        ArgumentNullException.ThrowIfNull(site);

        List<Workplace> queue = BuildQueue();
        int at = queue.FindIndex(candidate => candidate.Id == site.Id);
        int to = at + places;
        if (at < 0 || to < 0 || to >= queue.Count || places == 0)
        {
            return false;
        }

        // ⛔ A house's rebuild waits behind every other site (D721) — it is not moved, and nothing is moved past it.
        if (site.Construction is { RebuildsHome: true } || queue[to].Construction is { RebuildsHome: true })
        {
            return false;
        }

        // Both ends are pinned explicitly, because either may still be sitting on its id.
        // Leaving one null would let it drift the moment anything else was reordered.
        Workplace other = queue[to];
        int mine = site.EffectiveQueueRank;
        int theirs = other.EffectiveQueueRank;

        site.QueueRank = theirs;
        other.QueueRank = mine;

        // Identical ranks fall back to id order, which would undo the swap. Nudge the one
        // that is meant to be earlier so the order is unambiguous.
        if (mine == theirs)
        {
            site.QueueRank = places < 0 ? theirs - 1 : theirs + 1;
        }

        Log(Logging.LogLevel.Info, "placement",
            $"{site.Construction!.Name} moved {(places < 0 ? "up" : "down")} the build queue — "
            + $"now {QueuePositionOf(site)} of {queue.Count}. {Clock.SeasonAndYear()}.");

        return true;
    }

    /// <summary>Where a site stands in <see cref="BuildQueue"/>, counting from one, or 0.</summary>
    public int QueuePositionOf(Workplace site)
    {
        ArgumentNullException.ThrowIfNull(site);

        List<Workplace> queue = BuildQueue();
        for (int i = 0; i < queue.Count; i++)
        {
            if (queue[i].Id == site.Id)
            {
                return i + 1;
            }
        }

        return 0;
    }

    /// <summary>The house being built for a household, or null if none is marked.</summary>
    /// <remarks>
    /// <b>Asked rather than recorded on the household</b> (D66, D71's rule): a flag is one more
    /// thing that can be set and not cleared, and a household whose site was cancelled while
    /// it still believed one was coming would wait for a house forever.
    /// </remarks>
    public Workplace? HomeSiteFor(int householdId)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            // Any house's (D721), never a rebuild: a rebuild belongs to no household, and its family already has a roof.
            if (Workplaces[i].Construction is { RebuildsHome: false } plan && BuildingKinds.IsDwelling(plan.Kind)
                && plan.ForHouseholdId == householdId)
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>Put a construction site into the world. One place, for the same reason
    /// <see cref="RaiseStore"/> is one place.</summary>
    /// <remarks>
    /// <b>⭐ NO SEATS (D108).</b> A site used to be a workplace people were assigned to, with
    /// <c>construction_site_capacity</c> hands at it. Joe: <em>"a construction site is a place
    /// that builders should treat as errands"</em> — so builders hold their job at the hut and
    /// walk out to whatever is at the head of the build queue, and a site is a job of work
    /// rather than a livelihood. It stays a <see cref="Workplace"/> because that is what
    /// carries its position, its name and its place in the queue; what it no longer carries is
    /// anybody's employment. <c>construction_site_capacity</c> is deleted rather than zeroed,
    /// on D98's rule that a number which is always zero is a lie waiting to be found.
    /// </remarks>
    private void RaiseSiteFor(
        BuildingKind kind,
        Point position,
        string name,
        BuildingRecipe recipe,
        int forHouseholdId,
        GridPos? movingFrom = null,
        Angle facing = default,
        Point? bridgeTo = null,
        bool rebuildsBridge = false,
        int fencesBarnId = 0,
        bool rebuildsHome = false)
    {
        BuildingGeneration++;
        StandingChanged();
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = NextWorkplaceId(),
            Kind = JobKind.Builder,
            Name = $"{name} (building)",
            Position = position,
            Capacity = 0,

            // ⛔ A SITE RESERVES THE GROUND THE BUILDING WILL NEED (D321). Without this a
            // three-tile longhouse occupied ONE tile while it was being built, so a second
            // building could be marked on ground the first one was already promised — and the
            // collision would only appear years later when it was raised.
            ExtentWidth = BuildingsCatalog[kind]?.ExtentWidth ?? 1,
            ExtentHeight = BuildingsCatalog[kind]?.ExtentHeight ?? 1,
            Facing = facing,
            Construction = new ConstructionSite(recipe)
            {
                Kind = kind,
                Name = name,
                ForHouseholdId = forHouseholdId,
                MovingFrom = movingFrom,
                Facing = facing,
                BridgeTo = bridgeTo,
                RebuildsBridge = rebuildsBridge,
                FencesBarnId = fencesBarnId,
                RebuildsHome = rebuildsHome,
            },
        });

        // ⭐ The cost is a sentence the recipe writes, not a format string naming one good
        // (D213). "40 logs and 10 stone" comes out of the same method the panel uses, so the
        // village log and the inspector can never describe one building two ways — D148 and
        // D188's finding, which is what put the words on the row in the first place.
        Log(Logging.LogLevel.Info, "placement",
            $"{name} was marked out — {recipe.Describe(GoodsCatalog)} and "
            + $"{recipe.WorkTicks} ticks of work. {Clock.SeasonAndYear()}.");

        // ⭐ AND IT SAYS SO WHEN NOBODY WILL COME (D108). A hut is the only path to a
        // building now, so a village without one can mark out as much as it likes and watch
        // none of it rise. **A silent stall is the one thing that would make this unfair
        // rather than hard** — D93's ruling, and §1.1: a footprint that never moves and never
        // explains itself is the untraceable outcome the whole design refuses. Narrated
        // rather than logged, because it is a sentence about what the player should do next.
        if (!HasABuildersHut())
        {
            Narrate($"{Capitalised(name)} is marked out, but nobody in the village builds — "
                + $"a builder's hut costs nothing but the ground it stands on, and until one "
                + $"is up and staffed, nothing will be raised. {Clock.SeasonAndYear()}.", LogCategory.Warning);
        }
    }

    /// <summary>
    /// Pull a building down. Some of its logs come back; whatever was inside does not.
    /// </summary>
    /// <remarks>
    /// <b>Contents are lost, and loudly.</b> That is the consequence D43 asked for — a
    /// demolished granary strands what was in it, the same lesson D34 taught about a
    /// dead family's larder. Losing it silently would be the worse sin: goods vanishing
    /// with no line in the log is exactly the untraceable outcome §1.1 forbids.
    /// </remarks>
    public void Demolish(StoreBuilding building)
    {
        ArgumentNullException.ThrowIfNull(building);

        // ⚠️ THE PILE AND THE CART REFUNDED HALF A MARKET, and that was a free-timber press:
        // both fell into a `_ => Market` arm, so pulling down a heap of cleared ground — or
        // the wagon the founders turned up in — paid back seventeen logs out of a building
        // that cost nothing. Found while reading this to make the pile instant (D96).
        //
        // The two buildings the player did not pay for return nothing, which is the honest
        // answer and the one the recipes already give: a pile's is (0, 0).
        // Named rather than defaulted (D108): the cart is the other building nobody paid for,
        // and a pile's recipe of (0, 0) is the right refund for both. An unknown store kind is
        // a bug rather than a pile.
        // ⛔ THE CART STAYS NAMED, AND IT IS THE EXEMPTION `buildings-catalog.md §2.3` RECORDS.
        // It is not a building — it is the wagon the founders arrive in — so no row claims it and
        // none should. It borrows the stockpile's recipe because that is the right refund for both
        // buildings nobody paid for: nothing.
        BuildingKind kind = building.Kind == StoreKind.Cart
            ? BuildingKind.Pile
            : BuildingKindOf(building)
                ?? throw new ArgumentOutOfRangeException(
                    nameof(building), building.Kind, "That kind of store has no refund.");

        int held = building.Store.Held;
        IReadOnlyList<MaterialCost> back = RefundFor(BuildingRecipe.For(kind, Config));

        StandingChanged();
        StoreBuildings.Remove(building);

        // Any workplace that is part of it goes too — the market's stall, the barn's herdsmen, the post's merchant: none
        // can outlive the building it is part of. ⚠️ This asked for the marketer by name until D598, so a barn or a
        // trading post pulled down since D590 left its workplace standing on nothing (found by the fence's guard).
        for (int i = Workplaces.Count - 1; i >= 0; i--)
        {
            if (Workplaces[i].Position == building.Position && Workplaces[i].Construction is null
                && Workplaces[i].Kind is JobKind.Marketer or JobKind.Herdsman or JobKind.Merchant)
            {
                RetireWorkplace(Workplaces[i]);
            }
        }

        // ANYWHERE THAT TAKES IT, not a warehouse by name (D132). Asking for the kind
        // meant a refund vanished in a village that has only a storage pile — silently,
        // because `warehouse` was simply null and the logs went nowhere.
        string recovered = ReturnToStore(building.Tile, back);

        Narrate(held > 0
            ? $"{building.Name} was pulled down — {recovered} recovered, and the {held} " +
              $"goods inside it were lost. {Clock.SeasonAndYear()}."
            : $"{building.Name} was pulled down — {recovered} recovered. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>
    /// Pull down a standing workplace — a hut the player has finished with.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The gap `professions.md §7` listed and nothing had filled</b>, found by Joe trying
    /// to use it: *"I can't cancel/demolish a building that is under construction. Demolish
    /// says 'nothing there to pull down'."* The demolish tool only ever searched
    /// <see cref="StoreBuildings"/>, so **no hut and no construction site in the game could
    /// be removed at all** — every workplace the player has ever placed was permanent.
    /// </para>
    /// <para>
    /// <b>Instant, like the marking that put it there.</b> A hut is not unbuilt by anybody;
    /// it simply stops being. Making its removal a job would put a demolition errand in front
    /// of a player whose reason for pulling it down is usually that they misplaced it.
    /// </para>
    /// <para>
    /// <b>Refunded on what it cost, which is nothing for the free ones.</b> Half the recipe,
    /// the same rule stores get — and a builder's hut and a pile have a recipe of zero logs,
    /// so pulling one down pays nothing back. That is D98's free-timber press staying shut
    /// without a special case for it.
    /// </para>
    /// </remarks>
    public void Demolish(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.Construction is not null)
        {
            CancelConstruction(workplace);
            return;
        }

        // ⚠️ A MARKET IS ONE BUILDING IN TWO LISTS (D36's seam), so pulling down its stall
        // and leaving its store standing would be half a demolition — a granary-sized hole
        // in the village that still holds goods and still shows on the map. The store's own
        // demolition already takes the stall with it, so that is the one to run.
        if (StoreAt(workplace.Tile) is StoreBuilding sameBuilding)
        {
            Demolish(sameBuilding);
            return;
        }

        BuildingKind kind = KindOf(workplace);
        IReadOnlyList<MaterialCost> back = RefundFor(BuildingRecipe.For(kind, Config));

        string name = workplace.Name;
        RetireWorkplace(workplace);

        // ANYWHERE THAT TAKES IT, not a warehouse by name (D132). Asking for the kind
        // meant a refund vanished in a village that has only a storage pile — silently,
        // because `warehouse` was simply null and the logs went nowhere.
        string recovered = ReturnToStore(workplace.Tile, back);

        Narrate(back.Count > 0
            ? $"{Capitalised(name)} was pulled down — {recovered} recovered. "
                + $"{Clock.SeasonAndYear()}."
            : $"{Capitalised(name)} was pulled down. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>Pull a well down and put a share of its materials back in store (D427).</summary>
    /// <remarks>
    /// The workplace's rule, not the library's: a library refunds nothing, which reads as an
    /// oversight rather than a decision, and a well is timber and stone like any hut.
    /// </remarks>
    public void Demolish(Well well)
    {
        ArgumentNullException.ThrowIfNull(well);

        StandingChanged();
        if (!Wells.Remove(well))
        {
            throw new ArgumentException($"{well.Name} is not standing.", nameof(well));
        }

        IReadOnlyList<MaterialCost> back = RefundFor(BuildingRecipe.For(well.Kind, Config));
        string recovered = ReturnToStore(well.Tile, back);

        Narrate(back.Count > 0
            ? $"{Capitalised(well.Name)} was pulled down — {recovered} recovered. "
                + $"{Clock.SeasonAndYear()}."
            : $"{Capitalised(well.Name)} was pulled down. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>What pulling a building down hands back — a share of every material (D213).</summary>
    /// <remarks>
    /// <b>Priced off the recipe rather than off what was delivered</b>, which is what demolition
    /// has always done: a standing building has no memory of its own site. The share is
    /// <c>demolition_returns_percent</c>, applied per material so that a building costing two
    /// things gives a little of each back rather than all of one.
    /// </remarks>
    private IReadOnlyList<MaterialCost> RefundFor(BuildingRecipe recipe)
    {
        var back = new List<MaterialCost>();
        for (int i = 0; i < recipe.Materials.Count; i++)
        {
            int share = recipe.Materials[i].Amount * Config.DemolitionReturnsPercent / 100;
            if (share > 0)
            {
                back.Add(new MaterialCost(recipe.Materials[i].Goods, share));
            }
        }

        return back;
    }

    /// <summary>
    /// Put a refund back wherever will take it, and say what actually landed.
    /// </summary>
    /// <remarks>
    /// <b>Each material asked about separately</b>, for D144's reason one path over: a store the
    /// player has filtered may take the timber and refuse the stone, and a refund that assumed
    /// one destination for a two-material building would quietly destroy half of it.
    /// </remarks>
    private string ReturnToStore(GridPos where, IReadOnlyList<MaterialCost> back)
    {
        var landed = new List<MaterialCost>();
        for (int i = 0; i < back.Count; i++)
        {
            Goods returning = back[i].Goods;
            StoreBuilding? store = NearestStoreAccepting(
                where, returning, place => place.HasRoomFor(returning));

            int took = store?.Put(returning, back[i].Amount) ?? 0;
            if (took > 0)
            {
                landed.Add(new MaterialCost(back[i].Goods, took));
            }
        }

        return landed.Count == 0
            ? "nothing"
            : new BuildingRecipe(0, landed.ToArray()).Describe(GoodsCatalog);
    }

    /// <summary>Which kind of building a standing workplace is, for pricing its refund.</summary>
    /// <remarks>
    /// Named rather than defaulted (D108). A workplace kind nobody has taught this about is a
    /// bug, not a woodcutter's hut — the default arm is exactly how six buildings came to be
    /// mis-priced and mis-named before anybody noticed.
    /// </remarks>
    // ⭐ Which building a trade staffs is `works_at` on the row now (D218). The throw stays:
    // a row may legally have no workplace — a laborer is "the villagers no job currently
    // wants" (D66) — and asking such a trade for its building is still a caller error.
    private BuildingKind KindOf(Workplace workplace) =>
        BuildingKindOf(workplace)
        ?? throw new ArgumentOutOfRangeException(
            nameof(workplace), workplace.Kind, "That kind of workplace has no building.");

    /// <summary>Abandon a site that has not been finished; its delivered logs come back.</summary>
    public void CancelConstruction(Workplace site)
    {
        ArgumentNullException.ThrowIfNull(site);

        if (site.Construction is null)
        {
            throw new ArgumentException($"{site.Name} is not a construction site.", nameof(site));
        }

        // ⚠️ Counted BEFORE it is abandoned — `Abandon` zeroes the work, and with it which tiles were laid (red-checked).
        int laid = site.Construction.TilesWorked;
        IReadOnlyList<MaterialCost> back = site.Construction.Abandon();

        // ⭐ A stretch of road (W9): its laid tiles stay laid and keep their stone; the stakes not laid come up with it.
        if (site.Construction.PavesTiles is not null)
        {
            back = TheUnlaidShare(site.Construction.PavesTiles.Count, laid, back);
            UnstakeTheUnlaid(site.Construction);
        }

        // A fence never raised unlocks its pasture, which stays painted (D598, `livestock.md §0.2.3` rule 6).
        if (site.Construction.FencesBarnId != 0 && !site.Construction.Demolishing
            && FindWorkplace(site.Construction.FencesBarnId) is Workplace unfenced)
        {
            UnlockThePasture(unfenced);
        }

        // A rebuild's family lives in the house it stood on, and keeps its plot (D721).
        if (BuildingKinds.IsDwelling(site.Construction.Kind) && !site.Construction.RebuildsHome)
        {
            // The plot was the family's from the marking (D386); the ground is free again, and
            // the fence that was never built is forgotten (D388).
            ReleasePlotOf(site.Construction.ForHouseholdId);
            if (FindHousehold(site.Construction.ForHouseholdId) is Household never)
            {
                never.FencedTiles = new List<GridPos>();
            }
        }

        RetireWorkplace(site);

        // ANYWHERE THAT TAKES IT, not a warehouse by name (D132). Asking for the kind
        // meant a refund vanished in a village that has only a storage pile — silently,
        // because `warehouse` was simply null and the logs went nowhere.
        string recovered = ReturnToStore(site.Tile, back);

        Narrate($"{site.Construction.Name} was abandoned before it was built — " +
            $"{recovered} went back to store. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>Turn a finished site into the building it was always going to be.</summary>
    internal void Complete(Workplace site)
    {
        ConstructionSite plan = site.Construction!;

        // ⭐ A STRETCH OF ROAD (W9) RAISES NOTHING: its tiles are laid, and the routes told.
        if (plan.PavesTiles is not null)
        {
            FinishAStretch(site, plan);
            return;
        }

        // ⭐⭐ A DEMOLITION FINISHES BY TAKING THE BUILDING AWAY. It is checked before everything
        // else because it is the one kind of site whose completion RAISES NOTHING — falling through
        // to the switch below would hand the player a second granary as a reward for pulling the
        // first one down.
        if (plan.Demolishing)
        {
            // A fence's take-down (D600) takes the fence, not whatever stands at its gate.
            if (plan.FencesBarnId != 0)
            {
                FinishTakingAFenceDown(site, plan);
                return;
            }

            RetireWorkplace(site);
            PullDownWhatStandsAt(site.Tile);
            return;
        }

        // ⭐ A REPAIR FINISHES BY MENDING WHAT STANDS THERE (`building-condition.md §4.3`, D555) — it raises nothing.
        if (plan.Repairing)
        {
            GridPos mended = site.Tile;
            RetireWorkplace(site);
            Mend(mended, plan.Name);
            return;
        }

        // ⭐ A HOUSE'S REBUILD TURNS THE HOUSE ON ITS TILES INTO THE NEW ROW (`house-tiers.md §4.5`, D721) — raising nothing.
        if (plan.RebuildsHome)
        {
            FinishARebuild(site, plan);
            return;
        }

        // ⭐ A BRIDGE'S SITE OPENS A DECK RATHER THAN RAISING A BUILDING (D546, `bridges.md §5`).
        if (plan.BridgeTo is not null)
        {
            FinishABridge(site, plan);
            return;
        }

        // ⭐ AND A FENCE'S WALLS ITS PASTURE (D598, `livestock.md §0.2.3` rule 5).
        if (plan.FencesBarnId != 0)
        {
            FinishAFence(site, plan);
            return;
        }

        // ⭐⭐ A RELOCATION MOVES WHAT ALREADY STANDS RATHER THAN RAISING ANYTHING NEW, which is
        // what keeps a moved building the SAME building — its name, its contents, its workers, its
        // records and its painted ground all travel with it because none of them are recreated.
        if (plan.MovingFrom is GridPos from)
        {
            RetireWorkplace(site);

            if (!MoveWhatStandsAt(from, site.Position, site.Facing))
            {
                // ⚠️ SAID OUT LOUD RATHER THAN SWALLOWED. The player can demolish the source while
                // the crew are still working, and a site that then raised a fresh building would
                // hand them a free one — a phantom nobody paid for.
                Narrate($"{plan.Name} was being moved, but there was nothing left to move. "
                    + $"{Clock.SeasonAndYear()}.", LogCategory.Warning);
                return;
            }

            Narrate($"{plan.Name} finished moving. {Clock.SeasonAndYear()}.", LogCategory.Building);
            return;
        }

        switch (plan.Kind)
        {
            // ⭐ A HOUSE IS FINISHED, AND THE FAMILY IT WAS BUILT FOR MOVES IN (D102).
            //
            // The household is named on the site rather than looked up now, so a family who
            // waited two years gets THAT house — not whichever roofless family happens to be
            // first in the list on the day it is done.
            case BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor:
                Household? family = FindHousehold(plan.ForHouseholdId);
                if (family is null)
                {
                    // Nobody left to move in. Not an error — a family can die out while its
                    // house is being raised, and an empty house is a house (HouseholdSystem
                    // hands it to the next family that needs one).
                    Narrate($"The house at {site.Position} was finished with nobody left to "
                        + $"live in it. {Clock.SeasonAndYear()}.", LogCategory.Warning);
                    ReleasePlotOf(plan.ForHouseholdId);
                    if (FindHousehold(plan.ForHouseholdId) is Household nobody)
                    {
                        nobody.FencedTiles = new List<GridPos>();
                    }

                    break;
                }

                StandingChanged();
                family.HomePosition = site.Position;
                family.HomeFacing = plan.Facing;
                family.HomeRaisedAtTick = Tick;
                family.HomeRepairedAtTick = 0;
                NeedsMoreResidentialLand = false;

                // The row it was marked as (D721) — a cabin for a village that never chose, which it already was.
                SetHomeKind(family, plan.Kind);

                // A house is the one building that does not go through `RaiseFinished`.
                RetireTheClearingMark(FootprintOf(BuildingKind.Home, site.Position, plan.Facing));

                // ⛔ NOBODY IS PUT AT THE NEW DOOR (D411). The family used to be stood outside it the
                // tick it was finished, wherever they were — and since fences are walls (D404) that
                // put a man through his own family's yard fence five tiles from where he rested
                // (`NoStepEverCrossesAWall`, seed 7, once D411 sited the Coopers across it). They
                // walk home like anyone else: their home is this house now, and the next errand home
                // goes through the gate.

                Narrate($"The {family.Name} household moved into the house they had raised at "
                    + $"{site.Position} — {Clock.SeasonAndYear()}.", LogCategory.Life);
                break;

            // ⭐⭐ AND EVERYTHING ELSE IS THE ROW (`buildings-catalog.md §2`). This was six more
            // arms, each hand-writing the same four lines with a different trade and a different
            // capacity, and between them they held the second copy of the building↔trade relation:
            // `JobRow.WorksAt` said forager → gatherer's hut and this said gatherer's hut →
            // forager, with nothing checking that they agreed. **One relation, one direction.**
            //
            // ⭐ A GATHERER'S HUT IS A FORAGER'S WORKPLACE WITH A RING, and a farm is a forester's
            // hut with a different verb (Joe, `forests-and-gathering.md`, `crops-and-orchards.md
            // §3`). `JobKind` is REUSED rather than added beside — the same argument D96 made for
            // renaming `Logger` to `Forester`: a second kind means a second quota arm, a second
            // slot in the allocator's scarcity order, a second plural, a second behaviour branch
            // and a rule somewhere to stop the village staffing both. **That those three were the
            // same four lines all along is exactly why they collapse.**
            //
            // ⭐ THE STORES WERE NAMED RATHER THAN DEFAULTED (D108), and the reason survives the
            // collapse: this used to be a `default:` arm two silent defaults deep — an unrecognised
            // kind fell through to `RaiseStore`, whose own two switches made it a market with a
            // market's capacity. **A building with no row now throws, and says which.**
            default:
                RaiseFinished(plan.Kind, site.Position, plan.Name, plan.Facing);
                break;
        }

        RetireWorkplace(site);

        Narrate($"{plan.Name} was finished. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>Put a store building into the world, with the capacity its kind derives.</summary>
    /// <remarks>
    /// <b>One place, because there are two ways a store can arrive now</b> — finished by a
    /// builder, or laid out instantly because it is a pile (D96). Two copies of the
    /// kind-to-capacity mapping is exactly how a store kind comes to have the wrong size in
    /// one of them and nobody notices for a phase; <c>StoreKind</c> has already taught this
    /// lesson five times (D76).
    /// </remarks>
    private StoreBuilding RaiseStore(
        BuildingKind kind, Point position, string name, Angle facing = default)
    {
        BuildingRow? row = BuildingsCatalog[kind];
        // ⭐ THE STORE KIND IS A COLUMN NOW. Both of these were switches that named the market
        // rather than defaulting to it (D108) — they were the second and third silent defaults on
        // the path from `Complete`, and between them they would have turned any building kind
        // nobody had taught this method about into a market with a market's capacity.
        StoreKind storeKind = BuildingsCatalog.StoresAs(kind)
            ?? throw new ArgumentOutOfRangeException(
                nameof(kind), kind, "That kind of building is not a store.");

        int capacity = CapacityOfTheStoreIn(kind);

        var building = new StoreBuilding
        {
            Catalog = GoodsCatalog,
            Id = NextStoreId(),
            Kind = storeKind,
            Name = name,
            Position = position,
            Store = new Stockpile(GoodsCatalog.Count) { Capacity = capacity },

            // ⭐ The row's extent and the player's facing reach the store too (D320), so a long
            // storehouse stands on the ground it actually occupies.
            Facing = facing,
            ExtentWidth = row?.ExtentWidth ?? 1,
            ExtentHeight = row?.ExtentHeight ?? 1,
            RaisedAs = kind,
            RaisedAtTick = Tick,
        };

        KnowItsGoods(building);
        StandingChanged();
        StoreBuildings.Add(building);

        // ⭐ THE CLOCK ON WRITING STARTS HERE (D32, §7a). The first granary is the first thing in
        // this village whose job is *counting*, and literacy is what a well-run count eventually
        // produces. Recorded on the first one only — a second granary does not restart the years.
        if (storeKind == StoreKind.Granary && FirstGranaryTick == 0)
        {
            FirstGranaryTick = Tick == 0 ? 1UL : Tick;
        }

        return building;
    }

    /// <summary>
    /// Put a building into the world once it stands — <b>whatever its row says it is</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE PLACE, BECAUSE THERE ARE TWO WAYS A BUILDING CAN ARRIVE</b> — finished by a
    /// builder, or laid out instantly because it costs nothing (D96, D108). Two copies of
    /// "what does this become?" is exactly how a kind comes to be born the wrong size in one of
    /// them and nobody notices for a phase; <c>StoreKind</c> has already taught this lesson five
    /// times (D76).
    /// </para>
    /// <para>
    /// <b>A row may be a store, a workplace, or both</b> — the market is deliberately both (D14,
    /// D36's seam). <b>A row that is neither is a building that does nothing</b>, refused at load
    /// by <c>SimConfig.ValidateBuildings</c> rather than silently raised here.
    /// </para>
    /// <para>
    /// ⚠️ <b>A home does not come through here.</b> Finishing one moves a family in — it is
    /// reasoning rather than a value, and `buildings-catalog.md §2.3` keeps it named in
    /// <see cref="Complete"/> for that reason.
    /// </para>
    /// </remarks>
    private void RaiseFinished(
        BuildingKind kind, Point position, string name, Angle facing = default)
    {
        BuildingRow row = BuildingsCatalog[kind]
            ?? throw new ArgumentOutOfRangeException(
                nameof(kind), kind, "That kind of building has no row, so it cannot be raised.");

        RetireTheClearingMark(FootprintOf(kind, position, facing));

        if (row.Stores is not null)
        {
            RaiseStore(kind, position, name, facing);
        }

        // ⭐ A library is a fourth thing a building can be (Phase 4 slice 2) — not a store, not a
        // workplace, not a home. It holds records, which is the only thing in this game that
        // outlives the person who made it.
        if (row.Shelves > 0)
        {
            StandingChanged();
            Libraries.Add(new Library
            {
                Position = position,
                Name = name,
                Kind = kind,
                Shelves = row.Shelves,
                RaisedAtTick = Tick,
                Facing = facing,
                ExtentWidth = row.ExtentWidth,
                ExtentHeight = row.ExtentHeight,
            });

            Narrate($"{Capitalised(name)} stands, with {row.Shelves} shelves waiting. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
            LearnTheSchool();
        }

        // ⭐ A civic building is a fifth thing (D252) — not a store, not a workplace, not a home,
        // not a library. The town hall is the only row that is one, and `CanBuildAt` has already
        // refused a second, so this assignment cannot quietly overwrite a standing hall.
        if (row.Civic)
        {
            StandingChanged();
            TownHall = new TownHall
            {
                Position = position,
                Name = name,
                RaisedAtTick = Tick,
                Facing = facing,
                ExtentWidth = row.ExtentWidth,
                ExtentHeight = row.ExtentHeight,
            };

            // ⭐ AND IT SAYS WHAT IT OPENS (Joe, D597: *"announce that trading post is now available — alert player.
            // same for barn"*). The hall is the permission for both (D587 call 1, D590), so its standing is the moment.
            RaiseMoment(
                "The town hall stands",
                $"{Capitalised(name)} stands. The founders' names are cut into the lintel, and the village has somewhere "
                + $"to keep what it has been. {Clock.SeasonAndYear()}."
                + Moment.ParagraphBreak
                + "Strangers will trade with a village that has a hall. Build a trading post on a river bank, and boats "
                + "will call every two or three years; build a barn and give it pasture, and a boat can bring cattle.");

        }

        // ⭐ A well is a sixth (D427) — somewhere households walk for water, and the far end of the
        // lane their feet wear. No water yet (Phase 6); the walk is the point.
        if (row.DrawsWater)
        {
            StandingChanged();
            Wells.Add(new Well
            {
                Position = position,
                Name = name,
                Kind = kind,
                RaisedAtTick = Tick,
                Facing = facing,
                ExtentWidth = row.ExtentWidth,
                ExtentHeight = row.ExtentHeight,
            });

            Narrate($"{Capitalised(name)} stands. The households near it will walk there for "
                + $"water. {Clock.SeasonAndYear()}.", LogCategory.Building);
        }

        if (BuildingsCatalog.EmployedBy(kind) is not JobKind trade)
        {
            return;
        }

        // A market with no seats is a store and nothing else — the gate was
        // `Config.MarketCapacity > 0` when this was a switch, and it means the same thing.
        int seats = SeatsIn(kind);
        if (seats <= 0)
        {
            return;
        }

        StandingChanged();
        Workplaces.Add(new Workplace
        {
            // ⭐ The farmhouse is the only building with a buffer of its own today
            // (`crops-and-orchards.md §3.2a`), and `int.MaxValue` is what every other workplace
            // store has always had — `Stockpile`'s own default.
            Store = new Stockpile(GoodsCatalog.Count)
            {
                Capacity = row.LocalStoreCap > 0 ? row.LocalStoreCap : int.MaxValue,
            },
            Id = NextWorkplaceId(),
            Kind = trade,
            RaisedAtTick = Tick,
            Name = name,
            Position = position,
            Capacity = seats,
            GatheringRadius = row.GatheringRadius,
            Facing = facing,

            // ⭐ THE ROW'S EXTENT REACHES THE BUILDING (gridless 2b, D319), which is what makes
            // `extent_width` real rather than a column nothing reads — D98's rule about a number
            // that is always zero. Every shipped row is 1×1, so this changes nothing today and
            // gives a modder a three-tile building the day they type one.
            ExtentWidth = row.ExtentWidth,
            ExtentHeight = row.ExtentHeight,

            // ⭐ A building that is not the trade's own says so (W14, D852): a marketer's seat in a stall is a stall.
            RaisedAs = JobsCatalog.WorksAt(trade) == kind ? null : kind,
        });

        // ⭐ A QUARRY OR A MINE TAKES THE SEAM IT STANDS BY (D613, Joe: "when the player places a mine or quarry near its ore
        // node, the building 'smart draws' ... around the nearest node") — claimed, not painted.
        ClaimTheSeam(Workplaces[^1]);

        // ⭐ The first herbalist's hut takes what is left of the founders' chest, and the founder who knows herbs (D990, call 16).
        TheFirstHutTakesTheChest(Workplaces[^1]);
    }

    /// <summary>
    /// How much a store of this kind holds — <b>the row's number, or the economy's</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE EXEMPTION `buildings-catalog.md §2.2` NAMES ON THE RECORD, AND IT IS PRINCIPLED
    /// RATHER THAN A SHORTCUT: a STATED capacity is data; a DERIVED one is the survival floor, and
    /// the survival floor is <see cref="VillageEconomy"/>'s business (D16).</b> A granary is a box
    /// of a stated size (D219), and so is a market since D416. A warehouse is <em>solved</em> — a horizon of households, the firewood
    /// they want, the logs to split it out of, a house's timber, floored at a granary — and typing
    /// that number into a row is exactly the move D16 exists to refuse.
    /// </para>
    /// <para>
    /// <b>⚠️ A modded building has no derivation to appeal to, so it must state a capacity</b>,
    /// which is the test of whether this exemption is honest: it covers what the game already
    /// solves for itself, never what a modder can reach. <c>SimConfig.ValidateBuildings</c> refuses
    /// a null capacity on any row but the three named here.
    /// </para>
    /// </remarks>
    private int CapacityOfTheStoreIn(BuildingKind kind)
    {
        if (BuildingsCatalog[kind]?.StoreCapacity is int stated)
        {
            return stated;
        }

        return kind switch
        {
            BuildingKind.Warehouse => VillageEconomy.WarehouseCapacity(Config),
            BuildingKind.Pile => VillageEconomy.PileCapacity(Config),
            BuildingKind.Barn => VillageEconomy.BarnHayRoom(Config),
            _ => throw new ArgumentOutOfRangeException(
                nameof(kind), kind, "That store states no capacity and the economy derives none."),
        };
    }

    /// <summary>
    /// How many work at a building of this kind — <b>the row's number, or the economy's</b>.
    /// </summary>
    /// <remarks>
    /// The other half of <see cref="CapacityOfTheStoreIn"/>'s exemption, and the same rule governs
    /// it: the woodcutter's hut, the farmhouse and the market <em>state</em> their seats; the
    /// gatherer's hut (its ring ÷ tiles per worker), the forester's hut (what the woodcutters can
    /// eat, plus a hand for building) and the builder's hut <em>solve</em> for them.
    /// </remarks>
    private int SeatsIn(BuildingKind kind)
    {
        if (BuildingsCatalog[kind]?.Seats is int stated)
        {
            return stated;
        }

        // ⚠️ The forester's arm went at D603 (its row states its seats now): every workplace row states them.
        throw new ArgumentOutOfRangeException(
            nameof(kind), kind, "That workplace states no seats and the economy derives none.");
    }

    /// <summary>
    /// Take a workplace out of the world: let its workers go, and give up any ground it
    /// had been painted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>One door, because there are three ways a workplace can end</b> — demolished with
    /// its building, cancelled mid-construction, and replaced when a site is finished — and
    /// each one used to write <c>ReleaseWorkers</c> then <c>Workplaces.Remove</c> by hand.
    /// D86 gives a workplace a second thing to release, and adding that line to three call
    /// sites is exactly how <c>StoreKind</c> reached five instalments (D76). <b>The next
    /// thing a workplace owns gets released here and nowhere else.</b>
    /// </para>
    /// <para>
    /// <b>Ground that is not given up is haunted:</b> land no other hut may be given,
    /// refused on behalf of a building that no longer exists, and the refusal cannot even
    /// name who holds it.
    /// </para>
    /// <para>
    /// ⚠️ <b>A finished construction site gets a NEW workplace id</b> (see
    /// <c>FinishConstruction</c>), so ground painted for the site does not follow the
    /// building it becomes. That is harmless today, because ground is only ever given to a
    /// standing building — and it is the first thing to check when the forester's hut lands.
    /// </para>
    /// </remarks>
    private void RetireWorkplace(Workplace workplace)
    {
        ReleaseWorkers(workplace);

        // A barn pulled down takes its fence with it — the walls, or the site (D598, `livestock.md §0.2.3` rule 8).
        if (workplace.Kind == JobKind.Herdsman)
        {
            DropTheFenceWith(workplace);
        }

        // ⛔⛔ AND WHATEVER WAS IN ITS OWN STORE GOES ON THE GROUND (D162). This method did
        // nothing about `Workplace.Store` for five phases and was right not to, because
        // **nothing in the sim had ever written to one** — and the farm's 100-unit buffer is
        // the moment that stopped being true. Pulling down a full farmhouse would have
        // destroyed up to `farm_store_cap` of food silently, which is D96 exactly (17,451 food
        // into a full granary and out of the world) and D144 one path over. Both were
        // invisible, and both were found by Joe playing rather than by the suite.
        //
        // On the ground rather than into a store, deliberately: D96's rule is that goods
        // nothing will take go down where they are and somebody carries them in, and a village
        // that has just demolished a full farm is exactly a village that may have nowhere to
        // put a hundred food. It is on the map, it can be fetched, and it counts in no total
        // until it is (`GroundStack`).
        int spilled = 0;
        for (int g = 0; g < GoodsCatalog.Count; g++)
        {
            var goods = (Goods)g;
            int held = workplace.Store[goods];
            if (held > 0 && workplace.Store.TryTake(goods, held))
            {
                SetDown(workplace.Tile, goods, held);
                spilled += held;
            }
        }

        if (spilled > 0)
        {
            Narrate($"{Capitalised(workplace.Name)} came down with {spilled} still in it — "
                + $"it is on the ground where it stood. {Clock.SeasonAndYear()}.", LogCategory.Building);
        }

        // ⭐ THE FIELD GOES WITH THE FARM (D350). Snapshotted before the release, because the
        // release is what forgets which tiles they were — and un-ploughed through the same door
        // the brush uses, so a demolished farmhouse cannot leave a field nobody can take back.
        var kept = new List<GridPos>();
        IReadOnlyList<int> groundHeld = Zones.WorkGroundOf(workplace.Id);
        for (int i = 0; i < groundHeld.Count; i++)
        {
            kept.Add(Zones.PositionOf(groundHeld[i]));
        }

        int freed = Zones.ReleaseWorkGround(workplace.Id);
        for (int i = 0; i < kept.Count; i++)
        {
            AfterTakingGround(workplace, kept[i]);
        }

        if (freed > 0)
        {
            Log(
                Logging.LogLevel.Info,
                "placement",
                $"{workplace.Name} is gone, and the {freed} tiles it kept are free again. "
                + $"{Clock.SeasonAndYear()}.");
        }

        BuildingGeneration++;
        StandingChanged();
        Workplaces.Remove(workplace);
    }

    /// <summary>
    /// Let a workplace's people go — <b>both halves of "who works here"</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>THE `WorkerIds.Clear()` WAS MISSING UNTIL 2026-09-01.</b> The doc on
    /// <c>RetireWorkplace</c> says *"the next thing a workplace owns gets released here and
    /// nowhere else"*, and <c>WorkerIds</c> is a thing it owns. It was safe only because the
    /// caller discards the whole object forty lines later — **between those two points the world
    /// genuinely disagreed with itself**, and an early return added anywhere in that stretch
    /// would leave a phantom that nothing but a three-yearly reshuffle can clear
    /// (<c>LabourAllocator.Release</c> carries the full argument).
    /// </remarks>
    /// <summary>
    /// What share of a working day survives the walk, at this travel cost.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE COPY OF THE ARITHMETIC, TWO SENTENCES.</b> The placement warning
    /// (<see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/>) and the commute note on a villager
    /// (<c>LabourAllocator.DescribeTheCommute</c>) are the same fact told at two moments — before
    /// you build, and about the person who ended up walking it. *Two copies of one calculation is
    /// how they come to disagree*, which is D139's and D195's recorded shape.
    /// </para>
    /// <para>
    /// ⚠️ <b><c>GatherTicks</c> is the yardstick for every trade, deliberately.</b> It is the one
    /// job whose round trip is entirely walk-plus-work, so it is the honest unit for *"how much of
    /// the day is road"*; using each trade's own work ticks would make the same distance report
    /// different costs and turn a warning into a puzzle.
    /// </para>
    /// </remarks>
    public int ShareOfTheDayThatIsWork(int travelCost)
    {
        int walking = TravelCost.TicksForCost(travelCost) * 2;
        int atTheDoor = Config.GatherTicks;
        int whole = walking + atTheDoor;

        return whole <= 0 ? 100 : atTheDoor * 100 / whole;
    }

    private void ReleaseWorkers(Workplace workplace)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].WorkplaceId == workplace.Id)
            {
                Villagers[i].WorkplaceId = 0;
                Villagers[i].JobReason = $"{workplace.Name} is gone.";
            }
        }

        workplace.WorkerIds.Clear();
    }

    private int NextWorkplaceId()
    {
        int max = _nextWorkplaceId;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Id >= max)
            {
                max = Workplaces[i].Id + 1;
            }
        }

        _nextWorkplaceId = max + 1;
        return max;
    }

    private int NextStoreId()
    {
        int max = 1;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Id >= max)
            {
                max = StoreBuildings[i].Id + 1;
            }
        }

        return max;
    }

    /// <summary>
    /// What to call the next building of a kind — <b>numbered, and unique for the run</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Joe's call (2026-08-10): <em>"name them numerically — gatherer's hut 1,
    /// gatherer's hut 2 — eventually we will let the user rename them."</em></b> Every
    /// building of a kind used to be called the same thing, so two gatherer's huts both
    /// reported as <em>"a gatherer's hut"</em> and no sentence in the game could tell them
    /// apart. That is D56's collision arriving from the other side: the generated places it
    /// fixed have retired, and the player-placed buildings that replaced them never had
    /// names of their own.
    /// </para>
    /// <para>
    /// <b>It overturns D56's "Forage Site 3 is a row in a table", and the difference is who
    /// chose the place.</b> A bearing gave identity to somewhere the generator dropped and
    /// the player had no relationship with. A building the player sited needs no help being
    /// remembered — and a bearing would collide again anyway, since there are eight of them,
    /// and would be wrong the moment renaming lands. <b>A number is the honest placeholder
    /// for a name somebody is going to type.</b>
    /// </para>
    /// <para>
    /// <b>⚠️ Counted per kind and never reused, which is the whole correctness of it.</b>
    /// Numbering from how many are currently standing looks simpler and is broken: pull down
    /// hut 2 of three, build another, and it would be christened <em>hut 3</em> alongside the
    /// hut 3 already there. A monotonic counter cannot do that, and the gap it leaves behind
    /// is the truth — hut 2 was pulled down, and the log still says so.
    /// </para>
    /// <para>
    /// Not hashed, like every other name: it is derived from the order the player marked
    /// things, which is hashed already through the buildings themselves.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Where a warm start puts its gatherer's hut — <b>in the wood, not in the clearing</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ MEASURED, AND THE FIXED OFFSET IT REPLACES BROKE 105 TESTS.</b> The obvious way
    /// to found a hut is at a configured offset from the village, the way every other founding
    /// building is placed. That puts it <b>inside the founding glade</b> — the clearing D112
    /// skips woodland over so the opening is not blocked by trees — and a gatherer's hut in a
    /// clearing is worth almost nothing: measured, a ring of 145 tiles yielding <b>3 food a
    /// trip against a full-woodland 51</b>. The village starved, and a hundred and five tests
    /// failed with things like <em>"nobody ever split a log"</em>, because nobody had eaten.
    /// </para>
    /// <para>
    /// <b>So it is sited the way a player would site it: where the trees are.</b> That is not
    /// a workaround, it is the mechanic — <em>less trees, less food</em> is the whole rule, and
    /// a warm start that ignored it would hand every test in the suite a village standing on a
    /// special case the game itself does not have.
    /// </para>
    /// <para>
    /// <b>Bounded by the economy's own budget, walked</b> (D471), so the hut cannot wander off to
    /// the finest wood in the valley — or sit across a river a ruler says is near — and leave the
    /// homes beyond the walk the food economy is derived against. Deterministic and draw-free: a full scan with ties broken by distance and then
    /// by position, so two runs of one seed cannot disagree (D15).
    /// </para>
    /// </remarks>
    private GridPos? WhereTheTreesAre(BuildingKind kind, GridPos origin, SimConfig config, bool clearOfOtherRings = false)
    {
        int reach = VillageEconomy.MaxHomeToWorkTiles(config);
        int ring = config.GathererHutRingTiles;

        GridPos? best = clearOfOtherRings ? null : origin;
        int bestTrees = -1;
        int bestDistance = int.MaxValue;

        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                var at = new GridPos(origin.X + dx, origin.Y + dy);
                int distance = origin.ManhattanDistanceTo(at);

                // ⚠️ MANHATTAN, NOT PER-AXIS, and the difference is the whole point of the
                // bound. Bounding dx and dy separately let the hut sit fourteen tiles from
                // the village on a budget of eight — which is the economy's assumption about
                // the walk to work being false before the first tick.
                // ⚠️ THE REACHABILITY QUESTION IS ASKED THE OTHER WAY ROUND, AND IT IS THE
                // DIFFERENCE BETWEEN ONE DIJKSTRA AND THREE HUNDRED. `TravelCost` caches a
                // flow field per DESTINATION, so `CanReach(origin, at)` builds a fresh field
                // for every candidate tile — 289 of them, on every world this suite
                // constructs. Asked as `CanReach(at, origin)` it builds one field to the
                // founding site and answers every candidate off it.
                //
                // Reachability is symmetric — passability is a property of the ground, not of
                // the direction — so this is the same question, and it is the trap
                // `building-placement.md` records `CanBuildAt` falling into at 22 seconds a
                // test. **Rank on the cheap question first.**
                if (distance > reach
                    || !Map.Contains(at)
                    || Map.TerrainAt(at) == Terrain.Water
                    || SomethingStandsAt(at)
                    || !TravelCost.CanReach(at, origin))
                {
                    continue;
                }

                // ⛔ AND BY WALKING, NOT WITH A RULER — THE FOURTH SITE OF D111's BUG (D471). A
                // ruler inside the budget said nothing about the river: on a valley whose river
                // runs a tile from the founding, a hut "nine tiles" off sat across the water, and
                // the families walked 25 round to it (`EveryValleyMeetsTheEconomysDistanceBudget`,
                // seed 24 under per-stage seeds). Open ground is four-neighbour at one base cost a
                // step, so on dry ground with nothing in the way the walk IS the Manhattan
                // distance and nothing moves; it refuses exactly the tiles the ruler lied about.
                // One flow field, to the founding site, answers every candidate. ⚠️ Its red check
                // scores ZERO since D472 keeps the founding off the bank: no valley of the guard's
                // thirty puts a hut across water now. Kept; the zero is written down (D326).
                distance = TravelCost.Cost(at, origin) / TravelCostField.BaseTileCost;
                if (distance > reach)
                {
                    continue;
                }

                // ⭐ A SECOND HUT MUST NOT SHARE THE FIRST'S TREES (D260). Rings are diamonds of
                // radius r, so two centres more than 2r apart cannot overlap at all.
                if (clearOfOtherRings && OverlapsAGatheringRing(at, ring))
                {
                    continue;
                }

                int trees = WoodedTilesWithin(at, ring, origin);
                if (trees < bestTrees || (trees == bestTrees && distance >= bestDistance))
                {
                    continue;
                }

                // ⛔ AND NOT WHERE IT WOULD WALL SOMETHING IN (D383) — asked only of a candidate
                // that would win, so it is a handful of sweeps and not three hundred. Seed 42's
                // forester's hut took the one land tile beside the forager's hut on its spit,
                // and a village whose only food tap nobody could reach had nowhere to build.
                if (WhatThisWouldWallOff(FootprintOf(kind, at)) is not null)
                {
                    continue;
                }

                {
                    best = at;
                    bestTrees = trees;
                    bestDistance = distance;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Give a warm start's forester's hut the wood around it to work.
    /// </summary>
    /// <remarks>
    /// <b>As much as its hands can actually keep, and no more</b> — the allowance D86 derives
    /// (`WorkGroundAllowanceFor`), so a founded village is never born already overstretched
    /// and carrying the warning that says so. Nearest wood first, in a fixed scan order, so
    /// two runs of a seed give the hut the same ground.
    /// </remarks>
    /// <summary>
    /// Whether a ring centred here would share trees with one already standing (D260).
    /// </summary>
    /// <remarks>
    /// <b>Rings are diamonds, so two centres more than twice the radius apart cannot share a
    /// tile.</b> ⚠️ It is a bound on the CENTRES, not a tile-by-tile test — the cheap question,
    /// asked of a candidate list, exactly as <see cref="WhereTheTreesAre"/>'s own comment insists
    /// for reachability.
    /// </remarks>
    private bool OverlapsAGatheringRing(GridPos centre, int radius)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace other = Workplaces[i];
            if (other.GatheringRadius <= 0)
            {
                continue;
            }

            // ⚠️ HALF A RING APART, NOT A WHOLE ONE, AND THAT IS FORCED BY THE COMMUTE.
            // `MaxHomeToWorkTiles` IS the ring (the economy is anchored on it), so two huts with
            // NO overlap would be 2r apart — twice as far as anybody may walk to work. **A hut
            // nobody can reach is not a second hut.** So the rule is separation, not disjointness:
            // far enough that most of each ring is its own, near enough to be worked.
            if (centre.ManhattanDistanceTo(other.Tile) <= radius)
            {
                return true;
            }
        }

        return false;
    }

    private void GiveItTheWoodAroundIt(Workplace hut, SimConfig config, GridPos origin)
    {
        // ⚠️ AGAINST THE SEATS, NOT AGAINST THE WORKERS. `WorkGroundAllowanceFor` prices
        // ground by the hands **actually assigned** (D86), and at the founding a hut has
        // none — so asking it here gave the forester **zero tiles**, and the measurement
        // said so: the valley kept all 2,662 of its trees while the village dwindled to
        // nothing for want of timber. It was not deforestation, it was a hut that had never
        // been given anything to fell.
        //
        // The ground a FULL hut could keep is what a player would hand it, and the
        // allowance check still applies from the next tick — so if the village never staffs
        // it, the overstretched warning fires and says exactly that.
        int allowance = hut.Capacity * config.WorkGroundTilesPerWorker;
        int given = 0;

        for (int radius = 1; radius <= config.GathererHutRingTiles && given < allowance; radius++)
        {
            for (int dy = -radius; dy <= radius && given < allowance; dy++)
            {
                for (int dx = -radius; dx <= radius && given < allowance; dx++)
                {
                    // Only the ring being added this pass, so nearer wood is always taken
                    // before further wood.
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    // ⛔ AND ONLY WOOD THE VILLAGE CAN WALK TO (D544) — D110's mistake, latent until D543's seams
                    // reshuffled the fixture's seed 7: every one of the 72 tiles it was given lay across the river, no
                    // log was ever felled, and the four founders froze in Year 1. Seven valleys in 64 were given some.
                    var tile = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                    if (Map.TerrainAt(tile) != Terrain.Forest
                        || Zones.WorkGroundOwner(tile) != 0
                        || !TravelCost.CanReach(tile, origin))
                    {
                        continue;
                    }

                    Zones.SetWorkGround(tile, hut.Id);
                    given++;
                }
            }
        }
    }

    /// <summary>
    /// Wooded tiles inside a radius of a point <b>that the village at <paramref name="origin"/> can walk to</b>. Counts
    /// the ground, not a cache.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>REACHABLE, SINCE D544 — D110's MISTAKE, FOUND IN THE WARM START.</b> It counted every tree inside the ring,
    /// so a warm-start hut ranked a spot by wood across the river as gladly as by wood beside it. Asked the cheap way
    /// round (<c>CanReach(tile, origin)</c>: one flow field, to the founding, answers every tile).
    /// </remarks>
    private int WoodedTilesWithin(GridPos centre, int radius, GridPos origin)
    {
        int count = 0;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if ((dx * dx) + (dy * dy) > radius * radius)
                {
                    continue;
                }

                var tile = new GridPos(centre.X + dx, centre.Y + dy);
                if (Map.Contains(tile) && Map.TerrainAt(tile) == Terrain.Forest && TravelCost.CanReach(tile, origin))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private string NameFor(BuildingKind kind)
    {
        // A HOUSE IS NOT NUMBERED, and that is not an oversight. Homes are identified by the
        // family in them — "the Thatcher household" — which is a better name than any number
        // and the one every sentence about a home already uses. "House 47" would be the row
        // in a table D56 objected to, in the one place the objection still holds.
        if (kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor)
        {
            return "a house";
        }

        int index = (int)kind;
        _buildingsNamed[index]++;

        // ⭐⭐ THE WORD COMES OFF THE ROW (`buildings-catalog.md §2`). It was a nine-arm switch, and
        // the arms are kept below as the record of what each one said and why — the labels are
        // `SimConfig.DefaultBuildings`' `Name` column now, word for word.
        //
        // ⚠️ "stockpile", not "storage pile" (Joe, D217), and it shares a word with the `Stockpile`
        // class without being the same thing: that is the goods container every store, larder,
        // workplace and pair of arms holds; this is the name of ONE kind of store building.
        //
        // ⚠️ And the arm that mattered most was the one that did not exist: the default called every
        // unrecognised building a woodcutter's hut — in the log, in the panel and in every placement
        // sentence (D108). A missing row is now a missing name and says so.
        string what = BuildingsCatalog[kind]?.Name
            ?? throw new ArgumentOutOfRangeException(
                nameof(kind), kind, "That kind of building has no row, so it has no name.");

        return $"{what} {_buildingsNamed[index]}";
    }

    /// <summary>How many of each kind have ever been named. Never decremented.</summary>
    /// <remarks>
    /// <b>⛔ SIZED FROM THE CATALOGUE, NOT FROM THE ENUM, AND THAT WAS A LIVE CEILING.</b> It read
    /// <c>Enum.GetValues&lt;BuildingKind&gt;().Length</c>, so <b>building eleven would have walked
    /// off the end of it</b> — an <c>IndexOutOfRangeException</c> the first time a modded building
    /// was named, in the middle of a run rather than at load. That is the same class of thing
    /// `goods-catalog.md` found twice by counting rather than by reasoning (<c>Stockpile.Kinds</c>
    /// at six, <c>AllowedGoods</c> at thirty), and it is why the ceilings get counted.
    /// </remarks>
    private readonly int[] _buildingsNamed;

    /// <summary>Any store of this kind, for naming things and for tests. Never for logic.</summary>
    /// <remarks>
    /// Deliberately awkward to call. If a piece of logic wants "the granary" it almost
    /// certainly wants either <see cref="FoodInGranaries"/> or
    /// <see cref="NearestStore"/>, and this is here so that the few places that really
    /// do just need a name have to say so.
    /// </remarks>
    public StoreBuilding AnyStoreOf(StoreKind kind) => FindStore(kind);

    /// <summary>Look up a household by id, or null if it has been dissolved.</summary>
    public Household? FindHousehold(int id)
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].Id == id)
            {
                return Households[i];
            }
        }

        return null;
    }

    private StoreBuilding FindStore(StoreKind kind)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Kind == kind)
            {
                return StoreBuildings[i];
            }
        }

        throw new InvalidOperationException($"The village has no {kind}.");
    }

    /// <summary>
    /// Walk every store in the world — homes, workplaces and buildings.
    /// </summary>
    /// <remarks>
    /// Goods live in several kinds of place now (D30), so "how much does the village
    /// have?" stopped being a loop over households. One place to ask it means a store
    /// added to a new kind of building is counted by everything that already asks,
    /// rather than being quietly missed by half of them.
    /// </remarks>
    public IEnumerable<Stockpile> AllStores()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            yield return Households[i].Stockpile;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            yield return Workplaces[i].Store;
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            yield return StoreBuildings[i].Store;
        }
    }

    /// <summary>
    /// Move up to <paramref name="upTo"/> of <b>anything edible</b> from one pile to another,
    /// returning how much moved.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>&#9940; THE FIFTH PLACE THAT NAMED <c>Goods.Produce</c> WHERE IT SHOULD HAVE ASKED.</b>
    /// D277 made <em>"what counts as food?"</em> one question with one answer; D283 taught the
    /// mouth; <b>this teaches the hands.</b> Joe found the gap by looking at a granary:
    /// <em>"do the villagers actually eat the fish? I don't see any fish in any home larders."</em>
    /// They could not — every errand that stocks a larder took <c>Goods.Produce</c> by name, so
    /// <b>2,325 fish were decoration</b> and a villager died beside them.
    /// </para>
    /// <para>
    /// ⚠️ <b>In catalogue order, deliberately.</b> What to carry is data rather than a rule
    /// written in here, and a village that has only ever seen one food moves byte-for-byte as it
    /// did before fish existed — the sparse-hash rule, which is what keeps the goldens still.
    /// </para>
    /// <para>
    /// ⭐ <b>It lives here rather than in <c>BehaviorSystem</c> because a second caller arrived</b>
    /// (2026-09-05): the marriage dowry moved <c>Goods.Produce</c> by name, so <b>a family living on
    /// meat sent its child away with nothing.</b> Two places wanting *"move up to N of anything
    /// edible"* is one place too many for a private helper — D145: a rule is safe while it is
    /// read at one chokepoint and at risk the moment there are two ways to do it.
    /// </para>
    /// </remarks>
    public int MoveFood(Stockpile from, Stockpile into, int upTo)
    {
        if (upTo <= 0)
        {
            return 0;
        }

        int moved = 0;

        // ⭐ A varied diet (D523): a fetch brings home a share of each food the store holds, so the
        // granary's wheat reaches the larders and not only its forage.
        List<(Goods Good, int Amount)> load = FoodToTake(from, upTo);
        for (int k = 0; k < load.Count; k++)
        {
            (Goods goods, int take) = load[k];
            if (from.TryTake(goods, take))
            {
                into.Receive(goods, take);
                moved += take;
            }
        }

        return moved;
    }

    /// <summary>Food held anywhere in the village — <b>every kind of it</b>.</summary>
    /// <remarks>
    /// ⛔ <b>THIS SUMMED <c>Goods.Produce</c> ALONE, AND IT IS WHAT JOE SAW.</b> The overview read
    /// *"Food 0"* from here while the stock-limits panel read 3,043 from
    /// <see cref="FoodTheVillageHolds"/> — <b>two panels on one screen disagreeing, and this
    /// was the wrong one.</b> Fish and meat were invisible to it, so `ClockSystem`'s season
    /// summary and `LabourQuota`'s ration check were both reading a village poorer than the one
    /// on screen. *D283's family: the totals were converted and the stragglers were not.*
    /// </remarks>
    public int TotalFood()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += FoodIn(store);
        }

        return total;
    }

    /// <summary>Logs held anywhere in the village, plus any in someone's arms.</summary>
    public int TotalLogs()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.Logs;
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            total += Villagers[i].CarriedLogs;
        }

        return total;
    }

    /// <summary>Firewood held anywhere in the village, plus any in someone's arms.</summary>
    public int TotalFirewood()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.Firewood;
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            total += Villagers[i].CarriedFirewood;
        }

        return total;
    }

    /// <summary>Logs ever felled — counted at the stump, the tick they leave the tree (D382).</summary>
    /// <remarks>
    /// <para>
    /// ⚠️ <b>Not <see cref="LifetimeLogsFelled"/>, which is not a felling count at all.</b> That sums
    /// every store's <c>Produced(Logs)</c>, and a store's produced counter rises on every
    /// <c>Add</c> — a log carried warehouse → woodyard counts twice, a log set down on the ground
    /// (D134) never counts, and a demolished store takes its count with it. The firewood
    /// conservation guard was written against it and passed on the fixture's slack for a year;
    /// D382's bigger stores changed the fixture's growth and the slack went. These two are the
    /// real numbers, and the guard reads them.
    /// </para>
    /// <para>
    /// Statistics, not state: nothing in the sim reads them, so they are not hashed. ⚠️ <b>Since D678 the workshop's
    /// flag is set from this one where it moves (<see cref="Felled"/>), and the flag is the state</b> — the gate reads
    /// <see cref="WorkshopLearned"/>, never this counter, so this stays a statistic (`workshop-and-the-carpenter.md
    /// §4.1a`, choice 2; the gap is written beside the flag in `StateHash.cs`).
    /// </para>
    /// </remarks>
    public int LogsEverFelled { get; internal set; }

    /// <summary>Logs ever taken from a yard to be split — counted at the block (D382).</summary>
    public int LogsEverSplit { get; internal set; }

    /// <summary>Stone ever dug out of a seam by hand — the whole tile's, carried or left (`quarry.md §3.2`).</summary>
    /// <remarks>
    /// ⛔ <b>State, not a statistic, and hashed</b> — unlike <see cref="LogsEverFelled"/> beside it:
    /// the quarry's unlock reads it (D434), so two villages that differ here differ in what the
    /// player may build. Sparsely, so a village that never dug stone hashes as it did.
    /// </remarks>
    public int StoneEverDug { get; internal set; }

    /// <summary>Iron ever dug out of a seam by hand — what the smithy gift counts (D395, D434).</summary>
    /// <remarks>Hashed sparsely, for <see cref="StoneEverDug"/>'s reason.</remarks>
    public int IronEverDug { get; internal set; }

    /// <summary>Tools ever forged at a smithy — counted at the anvil (D391). A statistic, not hashed.</summary>
    public int ToolsEverForged { get; internal set; }

    /// <summary>Iron tools ever forged — what the mine's unlock counts (D449, `iron-mine.md §3.4`).</summary>
    /// <remarks>
    /// ⛔ <b>State, and hashed sparsely</b> — unlike <see cref="ToolsEverForged"/> beside it: it decides
    /// what the player may build. A village that never forged iron hashes as it did.
    /// </remarks>
    public int IronToolsEverForged { get; internal set; }

    /// <summary>Wheat ever reaped from a field — what the mill's unlock counts (D522, `food-chain.md §7`).</summary>
    /// <remarks>
    /// ⛔ <b>State, and hashed sparsely</b>: it decides what the player may build. Only the reap counts —
    /// wheat that arrives in a cart or a gift is not wheat the village grew.
    /// </remarks>
    public int WheatEverReaped { get; internal set; }

    /// <summary>
    /// Leather the village has ever taken in — the hunt's hide and the cull's (`clothing.md §3.6`, D659). The
    /// tailor's shop is learned when it crosses <c>tailor_unlock_leather</c>.
    /// </summary>
    /// <remarks>⛔ <b>State, and hashed sparsely</b>: it decides what the player may build. ⚠️ It moves the Phase 5
    /// golden, whose posed lodge and herd make leather (`phase-5-golden.md §11`) — proved to move for this alone.</remarks>
    public int LeatherEverHeld { get; internal set; }

    /// <summary>
    /// Wool the village has ever taken in — shorn, off a cull, or left by a boat (W10, `warm-clothing.md §5.5`). The tailor sews
    /// wool coats from the day it reaches <c>wool_coat_unlock_wool</c>, and wool shows in the lists from its first fleece (§5.6).
    /// </summary>
    /// <remarks>⛔ State, and hashed sparsely (0xA5): it decides what the tailor may sew, as <see cref="LeatherEverHeld"/>.</remarks>
    public int WoolEverHeld { get; internal set; }

    /// <summary>Wool has come in — <paramref name="amount"/> fleeces shorn, off a cull, or off a boat (W10).</summary>
    internal void HeldWool(int amount)
    {
        if (amount > 0)
        {
            WoolEverHeld += amount;
        }
    }

    /// <summary>Coats ever sewn at a tailor's shop — a statistic, not hashed, as <see cref="FlourEverGround"/>.</summary>
    public int CoatsEverSewn { get; internal set; }

    /// <summary>
    /// A hide has come in — <paramref name="amount"/> leather off a hunt or a cull — and the tailor's shop is learned
    /// when the count crosses <c>tailor_unlock_leather</c> (D659): a stop like the mill's, paid for, no gift.
    /// </summary>
    internal void HeldLeather(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        bool knewHow = IsUnlocked(BuildingKind.TailorShop);
        LeatherEverHeld += amount;
        if (!knewHow && IsUnlocked(BuildingKind.TailorShop))
        {
            LearnedByDoing(
                "The village learned to sew",
                $"The village has handled {LeatherEverHeld} leather, and somebody has worked out how to cut and sew it "
                + "into a coat — a roof you wear, that keeps the open ground in winter as kind as a roof. Build a "
                + $"tailor's shop. {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// Flour ever ground at a mill — counted at the stones (D522). A statistic, not hashed, as
    /// <see cref="BreadEverBaked"/>: since D523 the bakery is learned with the mill, so nothing reads it.
    /// </summary>
    public int FlourEverGround { get; internal set; }

    /// <summary>Bread ever baked — counted at the oven (D522). A statistic, not hashed, as <see cref="ToolsEverForged"/>.</summary>
    public int BreadEverBaked { get; internal set; }

    /// <summary>
    /// A field has given up <paramref name="amount"/> of <paramref name="grain"/> — counted at the reap,
    /// and the mill and the bakery learned together when the wheat crosses <c>mill_unlock_wheat</c> (D523).
    /// </summary>
    internal void Reaped(Goods grain, int amount)
    {
        if (grain != Goods.Wheat || amount <= 0)
        {
            return;
        }

        bool knewHow = IsUnlocked(BuildingKind.Mill);
        WheatEverReaped += amount;
        if (!knewHow && IsUnlocked(BuildingKind.Mill))
        {
            // ⭐ A STOP, LIKE THE QUARRY'S (D442) — learned by doing, paid for, no gift.
            LearnedByDoing(
                "The village learned to mill and bake",
                $"The village has reaped {WheatEverReaped} wheat, and somebody has worked out what to do with "
                + "it: millstones to grind it into flour, and an oven to bake the flour into bread — which keeps "
                + "a villager full for longer than a meal of grain. Build a mill and a bakery. "
                + $"{Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// The smith has forged <paramref name="tools"/> of <paramref name="made"/> — counted at the anvil,
    /// and the mine learned on the first iron tool (D449, `iron-mine.md §3.4`).
    /// </summary>
    internal void Forged(Goods made, int tools)
    {
        ToolsEverForged += tools;
        if (made != Goods.IronTools)
        {
            return;
        }

        bool knewHow = IsUnlocked(BuildingKind.Mine);
        IronToolsEverForged += tools;
        if (!knewHow && IsUnlocked(BuildingKind.Mine))
        {
            // ⭐ A STOP, LIKE THE QUARRY'S (D442) — learned by doing, paid for, no gift.
            LearnedByDoing(
                "The village learned to mine",
                "The smith has worked iron, and the village knows good ore when it sees it. Build an "
                + "iron mine beside an iron seam and give it the seam — a mine's face never runs out. "
                + $"{Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>Tools ever taken out of a store into somebody's hands (D391). A statistic, not hashed.</summary>
    public int ToolsEverTaken { get; internal set; }

    /// <summary>
    /// Work actions ever begun, by trade — what <c>tool_uses</c> is measured against (D391,
    /// `tools-and-the-smith.md §6`). A statistic, not hashed; sized to the jobs catalogue.
    /// </summary>
    public int[] WorkActionsBegun { get; private set; } = System.Array.Empty<int>();

    /// <summary>Logs ever felled, wherever they ended up.</summary>
    public int LifetimeLogsFelled()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.LifetimeLogsFelled;
        }

        return total;
    }

    /// <summary>Firewood ever split, wherever it ended up.</summary>
    public int LifetimeFirewoodCut()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.LifetimeFirewoodCut;
        }

        return total;
    }

    /// <summary>Look up a workplace by id, or null.</summary>
    /// <summary>
    /// Tell the village how many hands to put on a workplace, or null to let it decide
    /// again (D51).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This sets a number, never a person</b>, and that distinction is the whole
    /// reason it is allowed to exist. D15 removed the API that named a villager and put
    /// them in a job, and that stays removed: proximity, household and catchment still
    /// choose who goes where, so every "why is Elias at the stand?" sentence remains
    /// true. The player shapes the field; they do not command anybody — §2.2's
    /// philosophy, and the same trade D42 made for housing.
    /// </para>
    /// <para>
    /// <b>Zero is meaningful and different from null.</b> Zero is "nobody works here,
    /// I mean it"; null is "I have no opinion, do what you think best". The market has
    /// shipped a switched-off setting since D36, so a workplace nobody staffs is a
    /// supported state rather than a broken one.
    /// </para>
    /// <para>
    /// The village does not re-plan on the spot: the change lands at the next labour
    /// pass, which is at worst a season away and immediately if a job has just fallen
    /// vacant (D47). Re-running the allocator from a UI click would make staffing the
    /// one decision in this game that stops the world.
    /// </para>
    /// </remarks>
    /// <summary>Keep this person on a trade, or hand them back to the village.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Joe, 2026-08-22, and overruled into existence 2026-08-28.</b> Raised against D182's
    /// finding that careers are discontinuous — Agnes held foraging 44% of her adult life against
    /// Mabel's 70% on trading. **His ruling on the discontinuity itself was that it is fine**
    /// (*"that is just the natural flow of life"*); what he wanted beside it was agency.
    /// </para>
    /// <para>
    /// <b>⛔ IT TAKES A TRADE AND NOT A WORKPLACE, WHICH IS WHY §2.2 SURVIVES IT.</b> The pattern
    /// that pillar deletes is naming a worker into a *building*;
    /// <c>LabourTests.NoPublicApiLetsACallerAssignAVillagerToAWorkplace</c> makes that
    /// unexpressible and **this signature does not trip it, deliberately.** The player says what
    /// Hattie does; **the sim still says which hut**, so every <c>JobReason</c> stays answerable.
    /// ⭐ *Joe offered to overrule that guard. It turned out not to need overruling — which is a
    /// better answer than taking him up on it.*
    /// </para>
    /// <para>
    /// <b>Null hands them back.</b> There is no separate "unpin" verb, for the reason D139 records
    /// about stock limits: a control with two ways to say *the player has no opinion* grows a
    /// state where neither is true.
    /// </para>
    /// <para>
    /// ⚠️ <b>Like <c>SetStaffing</c>, the village does not re-plan on the spot</b> — it lands at
    /// the next labour pass. Re-running the allocator from a UI click would make this the one
    /// decision in the game that stops the world.
    /// </para>
    /// </remarks>
    public void SetPinnedTrade(Villager villager, JobKind? trade)
    {
        ArgumentNullException.ThrowIfNull(villager);

        if (villager.PinnedTrade == trade)
        {
            return;
        }

        villager.PinnedTrade = trade;

        Narrate(
            trade is JobKind kept
                ? $"{villager.Name} is to stay on {JobsCatalog.NameOf(kept)} from now on. "
                    + $"{Clock.SeasonAndYear()}."
                : $"{villager.Name} goes back to whatever the village needs. "
                    + $"{Clock.SeasonAndYear()}.",
            LogCategory.Ordinary);
    }

    public void SetStaffing(Workplace workplace, int places)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (places < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(places), places, "A workplace cannot be staffed by fewer than nobody.");
        }

        if (workplace.StaffingOverride == places)
        {
            return;
        }

        workplace.StaffingOverride = places;

        Narrate($"{workplace.Name} is to be worked by {places} " +
            $"{(places == 1 ? "person" : "people")} from now on. {Clock.SeasonAndYear()}.", LogCategory.Building);

        // The same tick, for the same reason as `SetJobLimit` (D396). Still a ceiling, not a
        // summons (D146): the pass fills the seat only if the village wants a hand there.
        Systems.LabourAllocator.TakeUpSlack(this);
    }

    public Workplace? FindWorkplace(int id)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Id == id)
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>Seed this run was created with — shown in the UI so a run that
    /// produced an interesting life can be reproduced exactly.</summary>
    public ulong Seed { get; }

    /// <summary>
    /// What this village is called — <b>derived from the seed, never drawn from it</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A run you can quote by number is one thing; a run you can talk about is another, and
    /// <em>"Ashbourne died at sixty"</em> is the sentence this game is for (§1.4). So the
    /// valley gets a name, and it is a fact about the seed rather than a fact about the map.
    /// </para>
    /// <para>
    /// <b>⚠️ It takes no draw, and that is the whole care in it.</b> Draw order is the seed
    /// contract (<see cref="MapGenerator"/> §1) — a call to <c>Rng.Next</c> inserted anywhere
    /// shifts every subsequent value for every seed anybody has ever written down. Arithmetic
    /// on the seed is the same run every time and costs the stream nothing, so no golden
    /// moves and no valley changes shape for a label.
    /// </para>
    /// <para>
    /// Not hashed, for the same reason: it is a pure function of the seed, and the seed is
    /// already what identifies a run. Two worlds that hash alike cannot be called differently.
    /// </para>
    /// <para>
    /// ⭐ <b>Or the name the player typed on the new-game screen</b> (<c>village_name</c>, D477) — a
    /// label like a household's rename (D376), still never hashed: it changes nothing that happens.
    /// </para>
    /// </remarks>
    public string Name =>
        Config.VillageName?.Trim() is { Length: > 0 } typed
            ? typed
            : Config.TownNames[(int)(Seed % (ulong)Config.TownNames.Count)];

    private SimWorld(SimConfig config, ISimLogger logger, ulong seed, SaveReader? save = null)
    {
        Config = config;
        NomadsEnabled = config.NomadsEnabled;
        LettersEnabled = config.LettersEnabled;
        GoodsCatalog = new GoodsCatalog(config.GoodsCatalog);
        Crops = new CropsCatalog(config.Crops);
        JobsCatalog = new JobsCatalog(config.JobsCatalog);
        Batches = new BatchCatalog(config.BatchRows);

        // ⚠️ AFTER THE JOBS, AND IT MUST BE: the buildings catalogue indexes `JobRow.WorksAt`
        // backwards to answer "who works here?", because that relation is stated once
        // (`buildings-catalog.md §2.1`).
        BuildingsCatalog = new BuildingsCatalog(config.BuildingRows, JobsCatalog);
        _buildingsNamed = new int[BuildingsCatalog.Count];

        TechniquesCatalog = new TechniquesCatalog(config.Techniques, config.Skills);
        KnowledgeStates = new KnowledgeState[TechniquesCatalog.Count];
        LastKnowerIds = new int[TechniquesCatalog.Count];
        _saidThereIsNowhereFor = new bool[GoodsCatalog.Count];
        StockLimits = new StockLimits(GoodsCatalog.Count);
        TradeKeep = new StockLimits(GoodsCatalog.Count);
        TradeBuy = new StockLimits(GoodsCatalog.Count);
        NeighbourStocks = config.Neighbours.Select(_ => new NeighbourStock(GoodsCatalog.Count, config.Animals.Count)).ToArray();
        _onTheGround = new int[GoodsCatalog.Count];

        // ⭐ THE PLAYER'S STARTING LIMITS, HELD BY THE SIM FROM THE FIRST TICK (D409). They lived
        // in the view's panel, so every harness measured a game with no limits at all. Walked in
        // id order, not dictionary order — the order is the determinism contract, even here.
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog[id] is GoodRow row && config.StartingStockLimits.TryGetValue(row.Name, out int limit))
            {
                StockLimits.Set((Goods)id, limit);
            }
        }

        Logger = logger;
        Seed = seed;
        Rng = new DeterministicRandom(seed);
        Tick = 0UL;

        // THE WORLD IS GENERATED FIRST, from the run's seed (D18).
        //
        // ⭐ Each stage of the valley draws on a stream of its own, seeded from this seed
        // (D473, `MapGenerator.Stage`) — never on `Rng`, which is the founding's and the
        // village's. One number still reproduces the whole run, world included. (Before D473
        // the generator was handed `Rng` by value, so the sim's first draws were the river's.)
        // ⭐ Or read back, whole, from a save (`save-load.md §4`) — a loaded village is never re-generated.
        Map = save is null ? MapGenerator.Generate(config, seed) : GeneratedMap.FromSave(save.Object("map"));

        // The cost field needs the terrain, so it is built after the valley — a route
        // now goes ROUND the river rather than over it (D40), and catchment, market
        // errands and the economy's budget all get that for free because they have
        // always shared this one field (§2.6).
        TravelCost = new TravelCostField(config.TravelTicksPerUnit, Map);
        TravelCost.Obstacles(this);
        Zones = new ZoneMap(Map);
        Paths = new PathWear(Map);
        TravelCost.ReadWearFrom(
            Paths, config.PathWornAt, config.PathPackedAt, config.PathWornTileCost, config.PathPackedTileCost,
            config.PathHoldsFor, config.PathGravelTileCost, config.PathCobbleTileCost);
        TravelCost.ReadSlope(config.SlopeGentleAt, config.SlopeSteepAt, config.SlopeGentleCostPercent, config.SlopeSteepCostPercent);
        Paths.CapAt(config.PathWearCeiling);

        if (save is not null)
        {
            ReadTheVillage(save);
            return;
        }

        // Everything the village builds hangs off the founding site the generator
        // chose. The config keys that used to hold absolute coordinates are now
        // OFFSETS from it, so a valley can be generated anywhere inside the bounds and
        // the settlement still assembles itself correctly around the spot.
        GridPos origin = Map.FoundingSite;

        int nextWorkplaceId = 1;

        // ⭐ THE BERRY PATCHES AND THE TREE STANDS ARE GONE, AND WITH THEM THE LAST WORK IN
        // THIS GAME THAT NOBODY CHOSE (`forests-and-gathering.md` slice 5, Joe). Six forage
        // sites and two stands used to be added here as workplaces before a single building
        // existed — a village woke up on its first tick already owning eight jobs.
        //
        // **Every workplace in the valley is now a building somebody placed.** Food comes
        // from a gatherer's hut sited in woodland the player can see, timber from a
        // forester's hut on ground the player painted, and *both compete for the same
        // trees.* That is §2.3's escalating pressure arriving out of the food system rather
        // than being bolted on.
        //
        // `world.FoodSource` and `world.TreeStand` went with them: Phase 0's single berry
        // patch and single stand, kept alive long after the plural lists replaced them. The
        // classes themselves outlived even that and went in D159.

        // EVERYTHING FROM HERE IS A BUILDING, AND THE COLD START HAS NONE (D70).
        //
        // That distinction used to matter because the berry patches and the stands were
        // features of the valley and stayed either way. **There is nothing above any more**,
        // so a cold start now begins with no work of any kind — which is the whole of Joe's
        // *"no forest, no food"*. What follows — the hut, the granary, the warehouse, the market —
        // is what somebody had to raise, and in the cold start that somebody is the player.
        // The founding happens here rather than at the end of the constructor, and only
        // because there is nothing left to wait for: the reason it normally goes last is
        // that ChooseSite wants the stores to exist, and in a cold start there are none.
        if (!config.FoundingBuildings)
        {
            RaiseTheCart(config, origin);
            FoundVillage(config, origin);
            return;
        }

        // ⭐ THE BUILDER'S HUT, AND A WARM START HAS ONE (D108). Nothing is raised without
        // it, so a founding that ships with a granary, a warehouse and a market must ship with
        // the building that could have raised them — otherwise the fixture villages the
        // whole suite is written against could never build a house again.
        //
        // ⛔ ITS SEATS ARE STATED NOW (`builder_hut_seats`, Joe 2026-08-30), where they were
        // derived from the economy horizon until this morning — 21 hands in a village of ten.
        // Read through `SeatsIn` like every other founding building, so a warm start and a
        // player-raised hut cannot disagree about how many fit in one.
        StandingChanged();
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = nextWorkplaceId++,
            Kind = JobKind.Builder,
            Name = NameFor(BuildingKind.BuilderHut),
            Position = AnchorOn(BuildingKind.BuilderHut, FoundingSpotFor(BuildingKind.BuilderHut, Offset(origin, config.BuilderHutX, config.BuilderHutY))),
            Facing = FacingTheFoundingSite(BuildingKind.BuilderHut, AnchorOn(BuildingKind.BuilderHut, FoundingSpotFor(BuildingKind.BuilderHut, Offset(origin, config.BuilderHutX, config.BuilderHutY)))),
            ExtentWidth = ExtentOf(BuildingKind.BuilderHut).Width,
            ExtentHeight = ExtentOf(BuildingKind.BuilderHut).Height,
            Capacity = SeatsIn(BuildingKind.BuilderHut),
        });

        // ⭐⭐ AND THE SUPPLIES THEY ARRIVED WITH, WHICH A WARM START HAD BEEN THROWING AWAY
        // (D262). `RaiseTheCart` runs only when `!FoundingBuildings`, so a village founded WITH
        // buildings began with `cart_food` unspent and **zero food in any store** — its founders
        // survived purely because all four could forage on tick one.
        //
        // ⛔ SEVEN SEATS WERE HIDING IT, AND CAPPING THEM AT TWO IS WHAT MADE IT VISIBLE: two
        // founders starved on Day 10 of Year 1, at hunger 100 for twenty-five ticks, with no seat
        // at the only food tap in the valley. *The bug was always there; the cap only stopped the
        // village outrunning it.*
        //
        // ⚠️ INTO THE GRANARY RATHER THAN A CART. A warm start has somewhere to put things, so a
        // second store standing in the middle of it would be the wagon they arrived in *and* the
        // building they built — two answers to "where is the food?" on day one.
        // ⭐ A GATHERER'S HUT, BECAUSE A WARM START NOW HAS NO OTHER FOOD (slice 5). The
        // berry patches used to be laid down by the generator before any building existed,
        // so a warm start woke up able to eat. With them retired, a village founded with
        // buildings and no hut is a village with **nothing to gather anywhere** — and every
        // test in the suite that says "a village lives here" would have been asserting that
        // four people can starve gracefully.
        //
        // Sited where the wood is, not at an offset — see `WhereTheTreesAre` for the 105
        // tests that taught me the difference. The COLD start still has no hut at all, and
        // that is Joe's *"no forest, no food"*: the player sites the first one, in woodland
        // they picked, and it is the first real decision of a run.
        // ⭐ AND AS MANY AS `founding_gathering_huts` ASKS FOR, SITED SO THEIR RINGS DO NOT
        // OVERLAP (D260, D262). The shipped game asks for one and the player earns the rest;
        // a fixture asks for enough that a guard about firewood is not secretly a guard about
        // gathering. **Crowded huts would be buildings that feed nobody.**
        int huts = config.FoundingGatheringHuts < 1 ? 1 : config.FoundingGatheringHuts;
        for (int h = 0; h < huts; h++)
        {
            GridPos? spot = WhereTheTreesAre(BuildingKind.GathererHut, origin, config, clearOfOtherRings: h > 0);
            if (spot is null)
            {
                // ⚠️ Nowhere left that is wooded, reachable AND clear of the rings already
                // standing. Fewer huts than asked for is the honest answer — the valley simply
                // does not have that many separate copses within reach.
                break;
            }

            StandingChanged();
            Workplaces.Add(new Workplace
            {
                Store = NewStockpile(),
                Id = nextWorkplaceId++,
                Kind = JobKind.Forager,
                Name = NameFor(BuildingKind.GathererHut),
                Position = Point.CentreOf(spot.Value),
                Facing = FacingTheFoundingSite(BuildingKind.GathererHut, Point.CentreOf(spot.Value)),
                Capacity = config.GathererHutCapacity,
                GatheringRadius = config.GathererHutRingTiles,
            });
        }

        // ⭐ AND A FORESTER'S HUT WITH GROUND, WHICH IS THE OTHER HALF OF THE SAME HOLE.
        // Foresters worked the two generated tree stands; with those retired a warm start
        // had timber-workers and nowhere to fell, so no logs reached the woodcutter and the
        // suite reported *"nobody ever split a log"* — the fuel chain starved at its source
        // rather than in the middle.
        //
        // ⚠️ **A hut alone would not have been enough, and that is the mechanic rather than
        // an oversight.** A forester's hut fells the ground the player gives it (D86, D112);
        // with no ground it is a building nobody can work. So the warm start gives it some,
        // exactly as a player would — which is what makes this a village that already works
        // rather than one holding a building it does not understand.
        Point foresterAt = Point.CentreOf(WhereTheTreesAre(BuildingKind.ForesterHut, origin, config)!.Value);
        var forester = new Workplace
        {
            Store = NewStockpile(),
            Id = nextWorkplaceId++,
            Kind = JobKind.Forester,
            Name = NameFor(BuildingKind.ForesterHut),

            // ⚠️ Never null: only the clear-of-other-rings form can fail to find a spot, and a
            // forester does not compete for gathered food.
            Position = foresterAt,
            Facing = FacingTheFoundingSite(BuildingKind.ForesterHut, foresterAt),
            Capacity = config.ForesterHutCapacity,
        };

        StandingChanged();
        Workplaces.Add(forester);
        GiveItTheWoodAroundIt(forester, config, origin);

        // The first workplace that consumes an input rather than only producing one
        // (D29). Logs in, firewood out - and it can stand idle for want of logs,
        // which is a state no other workplace can be in.
        StandingChanged();
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = nextWorkplaceId++,
            Kind = JobKind.Woodcutter,
            Name = NameFor(BuildingKind.WoodcutterHut),
            Position = AnchorOn(BuildingKind.WoodcutterHut, FoundingSpotFor(BuildingKind.WoodcutterHut, Offset(origin, config.WoodcutterHutX, config.WoodcutterHutY))),
            Facing = FacingTheFoundingSite(BuildingKind.WoodcutterHut, AnchorOn(BuildingKind.WoodcutterHut, FoundingSpotFor(BuildingKind.WoodcutterHut, Offset(origin, config.WoodcutterHutX, config.WoodcutterHutY)))),
            ExtentWidth = ExtentOf(BuildingKind.WoodcutterHut).Width,
            ExtentHeight = ExtentOf(BuildingKind.WoodcutterHut).Height,
            Capacity = config.WoodcutterHutCapacity,
        });

        // Somewhere to put things (D30). Two buildings rather than one, because food
        // and materials are different problems - see StoreBuilding and D32.
        //
        // These two exist from the founding, so a village always has somewhere to put
        // things. Every one after them is placed by the player (D43), and WHERE the
        // granary goes is the first decision storage makes interesting.
        //
        // Both hold a DERIVED amount, not a chosen one (D16). The granary's is the
        // village's real ceiling: births are gated on it holding a share of what
        // everyone alive would want, so capping it caps the village. See
        // VillageEconomy.PopulationCeiling, and the spec's §12 for why that is the
        // shape the population curve needed.
        StandingChanged();
        StoreBuildings.Add(new StoreBuilding
        {
            Catalog = GoodsCatalog,
            Id = 1,
            Kind = StoreKind.Granary,
            Name = NameFor(BuildingKind.Granary),
            Position = AnchorOn(BuildingKind.Granary, FoundingSpotFor(BuildingKind.Granary, Offset(origin, config.GranaryX, config.GranaryY))),
            Facing = FacingTheFoundingSite(BuildingKind.Granary, AnchorOn(BuildingKind.Granary, FoundingSpotFor(BuildingKind.Granary, Offset(origin, config.GranaryX, config.GranaryY)))),
            ExtentWidth = ExtentOf(BuildingKind.Granary).Width,
            ExtentHeight = ExtentOf(BuildingKind.Granary).Height,
            Store = new Stockpile(GoodsCatalog.Count) { Capacity = VillageEconomy.GranaryCapacity(config) },
        });

        StandingChanged();
        StoreBuildings.Add(new StoreBuilding
        {
            Catalog = GoodsCatalog,
            Id = 2,
            Kind = StoreKind.Warehouse,
            Name = NameFor(BuildingKind.Warehouse),
            Position = AnchorOn(BuildingKind.Warehouse, FoundingSpotFor(BuildingKind.Warehouse, Offset(origin, config.StorageWarehouseX, config.StorageWarehouseY))),
            Facing = FacingTheFoundingSite(BuildingKind.Warehouse, AnchorOn(BuildingKind.Warehouse, FoundingSpotFor(BuildingKind.Warehouse, Offset(origin, config.StorageWarehouseX, config.StorageWarehouseY)))),
            ExtentWidth = ExtentOf(BuildingKind.Warehouse).Width,
            ExtentHeight = ExtentOf(BuildingKind.Warehouse).Height,
            Store = new Stockpile(GoodsCatalog.Count) { Capacity = VillageEconomy.WarehouseCapacity(config) },
        });

        // The market (D14) — the one store that is also a workplace, because its
        // contents arrive by somebody's work rather than by producers dropping things
        // off. Two entries at one position: a store, and a place to work.
        //
        // They are separate types today. Merging them into the single Building the
        // spec's §4 describes is the right end state and is not this slice's job; the
        // seam is recorded there rather than left to be rediscovered.
        var market = FoundingSpotFor(BuildingKind.Market, Offset(origin, config.MarketX, config.MarketY));

        // ⚠️ NAMED ONCE AND USED TWICE, because a market IS one building that happens to
        // live in two lists (D36's seam). Calling `NameFor` again below would christen the
        // store "market 1" and the workplace inside it "market 2", which is the seam telling
        // a lie about how many markets the village has.
        string marketName = NameFor(BuildingKind.Market);

        StandingChanged();
        StoreBuildings.Add(KnowItsGoods(new StoreBuilding
        {
            Catalog = GoodsCatalog,
            Id = 3,
            Kind = StoreKind.Market,
            Name = marketName,
            Position = AnchorOn(BuildingKind.Market, market),
            Facing = FacingTheFoundingSite(BuildingKind.Market, AnchorOn(BuildingKind.Market, market)),
            ExtentWidth = ExtentOf(BuildingKind.Market).Width,
            ExtentHeight = ExtentOf(BuildingKind.Market).Height,
            Store = new Stockpile(GoodsCatalog.Count) { Capacity = VillageEconomy.MarketCapacity(config) },
        }));

        // Capacity zero means no market at all rather than a market nobody can work
        // at, so that "switch the market off" is a state the village genuinely runs in
        // (spec §14.4) rather than one that merely produces a permanently empty
        // building for the allocator to keep considering.
        if (config.MarketCapacity > 0)
        {
            StandingChanged();
            Workplaces.Add(new Workplace
            {
                Store = NewStockpile(),
                Id = nextWorkplaceId++,
                Kind = JobKind.Marketer,
                Name = marketName,
                Position = AnchorOn(BuildingKind.Market, market),
            Facing = FacingTheFoundingSite(BuildingKind.Market, AnchorOn(BuildingKind.Market, market)),
                ExtentWidth = ExtentOf(BuildingKind.Market).Width,
                ExtentHeight = ExtentOf(BuildingKind.Market).Height,
                Capacity = config.MarketCapacity,
            });
        }

        // THE VILLAGE IS FOUNDED LAST, after the work and the stores exist.
        //
        // It used to come first, which meant the founding homes were dropped on a
        // spiral before there was anything to be near — so they could land in the
        // river, and their families could not take a step, forage, or eat. With water
        // impassable (D40) that is fatal in year one and traceable to no decision
        // anybody made.
        //
        // Founding homes now go through exactly the same rule as every home built
        // afterwards (Household.ChooseSite): near the work, near the store, and never
        // in the water. One rule for the whole village rather than one for the
        // founders and another for their children.
        //
        // And the exiles arrive having already decided where to live (D42), because a
        // village with nothing painted could not build a house at all.
        //
        // UNLESS THEY ARRIVE TO AN EMPTY VALLEY (D70). Then deciding where to live is the
        // player's first act rather than a thing the world did for them, so no zone is
        // painted and no home is raised — the founders stand at their cart, and the first
        // winter is thirty days away.
        if (config.FoundingBuildings)
        {
            PaintTheStarterZone(origin, config);
            StockTheFoundingStores(config);
        }

        FoundVillage(config, origin);
    }

    /// <summary>
    /// ⭐ Which way a founding building faces (D623, `doors.md §4.6`, Joe's call 3): its door toward the founding site.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The quarter turn whose front points most nearly at the site — the larger of the two distances decides; a tie
    /// takes the earlier of north, east, south, west, and a building on the site itself faces north.
    /// </para>
    /// <para>
    /// ⚠️ <b>A building that is not square turns only a half</b> (settled without asking, Joe's to overrule): the
    /// founding's layout is laid by hand for each building's tiles, and a 2×1 turned a quarter is a 1×2 that overlaps
    /// its neighbour and, anchored on a tile, covers a third row (D382's even extent). So it faces north or south,
    /// whichever is nearer the site — every founding building covers the tiles it always did, and only its door turns.
    /// </para>
    /// </remarks>
    private Angle FacingTheFoundingSite(BuildingKind kind, Point centre) =>
        FacingToward(kind, centre, Point.CentreOf(Map.FoundingSite));

    /// <summary>
    /// ⭐ Which way a building marked without a facing faces (D623, `doors.md §4.7`, Joe's call 4): its door toward the
    /// nearest store standing — by the straight line, as the player sees it — or toward the founding site while none
    /// does. The ghost's starting facing, asked by the view (commit 5) as well as by every caller that gives none.
    /// </summary>
    public Angle FacingTheNearestStore(BuildingKind kind, Point centre)
    {
        Point target = Point.CentreOf(Map.FoundingSite);
        Fixed nearest = Fixed.Zero;
        bool any = false;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            Point at = StoreBuildings[i].Footprint.Origin;
            Fixed distance = centre.DistanceTo(at);
            if (!any || distance < nearest)
            {
                any = true;
                nearest = distance;
                target = at;
            }
        }

        return FacingToward(kind, centre, target);
    }

    /// <summary>The quarter turn whose front points most nearly from <paramref name="centre"/> at <paramref name="target"/> — a half only, for a building that is not square.</summary>
    private Angle FacingToward(BuildingKind kind, Point centre, Point target)
    {
        Fixed dx = target.X - centre.X;
        Fixed dy = target.Y - centre.Y;
        Fixed across = dx < Fixed.Zero ? -dx : dx;
        Fixed down = dy < Fixed.Zero ? -dy : dy;
        (int width, int height) = ExtentOf(kind);

        Compass way;
        if (width != height || down > across)
        {
            way = dy > Fixed.Zero ? Compass.South : Compass.North;
        }
        else if (across > down)
        {
            way = dx > Fixed.Zero ? Compass.East : Compass.West;
        }
        else
        {
            // A tie: north before east before south before west.
            way = dy < Fixed.Zero || dx == Fixed.Zero ? Compass.North : dx > Fixed.Zero ? Compass.East : Compass.South;
        }

        return Angle.FromTurnFraction((int)way, 4);
    }

    /// <summary>
    /// Create the founding households and their adults.
    /// </summary>
    /// <remarks>
    /// Draw order is part of the seed contract: for each villager, <b>name then
    /// lifespan, always</b>, and households in id order. Reordering any of it shifts
    /// every subsequent value in the stream, silently invalidating saved seeds and
    /// every golden test.
    /// </remarks>
    /// <summary>
    /// A founding household's site — and if the starter zone has no room, the founders paint
    /// another ring of it and look again (D383).
    /// </summary>
    /// <remarks>
    /// ⚠️ A warm-start founding lays out six buildings at fixed offsets in the middle of its
    /// starter diamond. With D382's sizes they take a dozen of its tiles, and buildings being
    /// obstacles (D383) closes the odd pocket; on a cramped seed (seed 1's riverbank: twelve
    /// painted tiles) that left no site at all and the world threw at creation. The founders
    /// widen the paint by a ring rather than the fixture dying on a layout question — bounded,
    /// and only ever reached on a seed that would otherwise have no founding.
    /// </remarks>
    private HomeSite SiteAFoundersHome(SimConfig config, GridPos origin, int householdId)
    {
        var near = new GridPos(origin.X + config.HomeX, origin.Y + config.HomeY);
        for (int ring = 1; ; ring++)
        {
            try
            {
                return Household.ChooseSite(this, near, householdId);
            }
            catch (Household.NoRoomToBuildException) when (ring <= 3)
            {
                PaintTheStarterZone(origin, config.StartingResidentialRadius + ring);
            }
        }
    }

    /// <summary>
    /// Where a founding building goes: its offset from the founding site if it may stand there,
    /// else the nearest tile it may (D383).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The warm start laid six buildings out at fixed offsets and raised them blind — D110's
    /// shape one layer down. It held while every building was one tile; with D382's sizes and
    /// buildings as obstacles, seed 1's twelve-tile riverbank had the founders walled in by their
    /// own stores and nothing to paint, and the world threw at creation. Each spot is asked of
    /// <see cref="CanBuildAt(BuildingKind, GridPos, bool, Angle)"/> — overlap, water, reach and
    /// the wall-off sweep — and a refused offset walks outward in rings, nearest first, in a fixed
    /// order. ⭐ On every seed where the offsets already fit (the fixture's 12345 among them)
    /// nothing moves, which is what keeps the goldens where D382 left them.
    /// </para>
    /// <para>
    /// ⚠️ The woodcutter's hut offset feeds <c>FirewoodStintTicks</c>; a seed whose hut has
    /// to move is a seed whose fuel budget is a little off its derivation — a founding on a
    /// cramped bank, said out loud rather than a crash.
    /// </para>
    /// </remarks>
    private GridPos FoundingSpotFor(BuildingKind kind, GridPos wanted)
    {
        if (CanBuildAt(kind, wanted).Allowed)
        {
            return wanted;
        }

        for (int ring = 1; ring <= 8; ring++)
        {
            for (int dy = -ring; dy <= ring; dy++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring)
                    {
                        continue;
                    }

                    var at = new GridPos(wanted.X + dx, wanted.Y + dy);
                    if (CanBuildAt(kind, at).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new InvalidOperationException(
            $"No ground within eight tiles of {wanted} for the founding's {NameFor(kind)} — this valley cannot be founded here.");
    }

    /// <summary>
    /// Ticks founder <paramref name="id"/>'s hunger is held off before it starts to rise — their place on the
    /// meal's cycle (`skills-catalog.md §3.5a`, D529): the founders spaced evenly over one meal interval from a
    /// hashed start, so no two eat on the same tick for a reason nobody chose. Nought with the rhythm off,
    /// which is how the lockstep is posed.
    /// </summary>
    private int FoundersFirstHungerHeldFor(SimConfig config, int id)
    {
        if (!config.SeededRhythm || config.EatThreshold <= 0)
        {
            return 0;
        }

        int founders = config.StartingHouseholds * config.AdultsPerHousehold;
        int interval = VillageEconomy.MealIntervalTicks(config);
        int start = NameHash.MealPhase(Seed, 1, interval);
        return (start + ((id - 1) * interval / founders)) % interval;
    }

    private void FoundVillage(SimConfig config, GridPos origin)
    {
        int nextVillagerId = 1;

        for (int h = 0; h < config.StartingHouseholds; h++)
        {
            // The same rule the village will use for every home it ever builds: near
            // the work, near the store, never in the water.
            //
            // Or no home at all, if the founders arrived to an empty valley (D70). The
            // household still exists — it is a family, not a building — and it goes on
            // holding a name, a larder and its members. What it does not have is anywhere
            // to put them, which is the whole of the cold start.
            HomeSite? home = config.FoundingBuildings
                ? SiteAFoundersHome(config, origin, h + 1)
                : null;

            var household = new Household
            {
                Stockpile = NewLarder(),
                Id = h + 1,
                Surname = FoundingSurnameFor(h + 1),
                DayForAChild = NameHash.DayForAChild(Seed, h + 1, config.DaysPerSeason * 4),
                HomePosition = home is HomeSite site ? HomeAnchorOn(site.Front, site.Facing) : null,
                HomeFacing = home?.Facing ?? Angle.Zero,
                WhyHere = home?.WhyHere ?? "",

                // ⭐ A full jar (D780), so a new valley does not open with every family running for water; a household
                // formed later (a marriage, a band that knocks) starts empty and fetches its first at once.
                Water = config.WaterJar,
            };

            // The founders' plots are claimed and fenced as everyone else's are (D386, D388) —
            // one rule; theirs cost nothing because the founding raises them (D70's warm start).
            if (home is HomeSite founded)
            {
                PlotShape plot = PlotFor(founded.Front, founded.Facing, household.Id);
                household.FencedTiles = FencedTilesFor(plot);
                ClaimPlotFor(household.Id, household.FencedTiles, plot.Lane, plot.House);
            }

            // Added before its members are drawn, so the next founding household's
            // ChooseSite can see this one and does not build on top of it.
            StandingChanged();
            Households.Add(household);

            // The household's rhythm, drawn once when its first adult is — see below.
            int householdRhythm = 0;

            for (int a = 0; a < config.AdultsPerHousehold; a++)
            {
                // Named by a hash of the seed and their id, not a draw (D465) — so the stream
                // below starts at the lifespan.
                int id = nextVillagerId++;
                string name = NameFor(id);

                int lifespan = config.LifespanYearsBase;
                if (config.LifespanYearsVariance > 0)
                {
                    lifespan += Rng.NextInt(-config.LifespanYearsVariance, config.LifespanYearsVariance + 1);
                }

                // ⭐ AND THEIR RHYTHM (§3.5, D190): DRAWN ONCE A HOUSEHOLD, EACH ADULT A STEP ON
                // FROM IT. `HouseholdSystem.TryBirth` draws lifespan then rhythm in the same order.
                //
                // ⛔⛔ THE STEP IS THE GUARANTEE, AND THE OLD ROTATION WAS NOT ONE (D465). The
                // founding draws small-range numbers at a fixed stride at the very start of the
                // stream, and at that stride they correlate: until D465 the first four came out
                // **1, 1, 2, 2**, so both adults of a household drew alike. The fix then was
                // `(draw + a) % ticks_per_day` — which separates two adults only while their two
                // draws are EQUAL. **D465 took the name's draw out of the stride and the draws came
                // out one apart, so `(r + 0)` and `(r − 1 + 1)` handed household 1 one rhythm**
                // (`TwoAdultsOfOneHouseholdStopMovingInLockstep`: identical hunger 0 % → 50 %).
                //
                // ⚠️ THE RNG IS NOT AT FAULT AND THAT MATTERS. Forty raw `NextInt(0, 4)` draws
                // come out 9/11/8/12 — well distributed. *A generator can be sound and still be the
                // wrong tool for draws that must differ from each other.* So the draw supplies the
                // seeded part and the step supplies the guarantee, whatever the stream does: no two
                // adults of one household share a rhythm while it holds no more people than a day
                // holds ticks.
                int rhythm = 0;
                if (config.SeededRhythm && config.TicksPerDay > 1)
                {
                    if (a == 0)
                    {
                        householdRhythm = Rng.NextInt(0, config.TicksPerDay);
                    }

                    rhythm = (householdRhythm + a) % config.TicksPerDay;
                }

                var villager = new Villager
                {
                    Id = id,
                    Name = name,
                    Surname = household.Surname,
                    LifespanYears = lifespan,
                    Rhythm = rhythm,

                    // Sized from the run's catalogue like every other stockpile (D210) — so a
                    // good a mod adds can be picked up rather than only stored.
                    Carried = NewStockpile(),

                    // ⭐⭐ AND THEIR HUNGER STARTS APART, WHICH IS THE HALF THE STAGGER ALONE COULD
                    // NOT REACH (§3.5, D190). Measured with only the action stagger: two adults of
                    // one household still had **identical hunger 100% of ticks** — hunger is a pure
                    // function of ticks since the last meal, so two people who eat on the same tick
                    // stay in step for ever however differently they walk.
                    //
                    // ⛔⛔ AND IN THE RIGHT UNITS (§3.5a, D529). This was `Hunger = rhythm` — 0..3, a
                    // count of TICKS written as hunger POINTS, under one tick's worth (7): hunger
                    // stopped being identical and the meals still fell on one tick, so every founder
                    // stood still together for a meal on the road and Joe saw them all skip at once.
                    //
                    // ⭐ Now the founders' first meals are spread evenly over a meal's interval — by
                    // HOLDING hunger off, never by starting anybody hungrier. Measured both ways: a
                    // founder started up to 79 hungry starved in the openings with bare stores (a far
                    // farm brought in 98 % → 61 %, villager 0 died in a guard's five years); held off,
                    // every one of those came back. They ate from the cart before they set out, and
                    // the cart carries forage — which is what the card says (`FullNote`).
                    Hunger = 0,
                    FullFor = FoundersFirstHungerHeldFor(config, id),
                    FullFrom = Goods.Produce,

                    // Standing at their house, or at the cart they arrived in (D70). Not
                    // HomePoint — that reads the household, and this villager is not
                    // in it yet.
                    Position = household.HomePosition ?? Point.CentreOf(origin),
                    HouseholdId = household.Id,

                    // ⭐ A BIRTHDAY OF THEIR OWN (D468): `founder_age` years before the first
                    // tick and a hash further into the year before that, so every founder is
                    // `founder_age` on the first tick and turns a year older on their own day in
                    // Year 1 rather than all four together at New Year.
                    BirthTick = -((long)config.FounderAge * config.TicksPerYear)
                        - NameHash.BirthdayOffset(Seed, id, config.TicksPerYear),
                    AgeYears = config.FounderAge,
                    LifeStage = LifeStage.Adult,

                    // ⭐ THE ONLY PLACE THIS IS EVER SET (D252). Everybody else in the game's
                    // history is born here, and `HouseholdSystem` does not write it.
                    Founder = true,
                };

                household.AddMember(villager.Id);
                Villagers.Add(villager);
            }
        }

        GiveTheFoundersTheirTrades(config);
        PairFounders();

        // ⭐ The founders' remedy chest and the founder who knows herbs (W6, call 16, D990) — a cold start's cart only.
        if (TheCart is StoreBuilding cart)
        {
            PackTheFoundersChest(config, cart);
        }
    }

    /// <summary>
    /// ⭐⭐ The founders arrive as a <b>mix of tiers</b> — fixed shape, seeded trades
    /// (`skills-catalog.md §3.2c`, Joe's call 2026-08-23, D190).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, D175: *"Maybe the founders could be a mix of masters, mids — whatever that is —
    /// and novices? Could be a master woodcutter or gatherer or apprentice forester."*</b> It
    /// does three things at once: it makes the four founders **people at tick 0** rather than
    /// four identical units with different names; it gives the opening **a shape to read** — a
    /// party with a master woodcutter and nobody who can farm is a different opening from the
    /// reverse; and it **finishes the lockstep fix**, because founders at different tiers do
    /// different work in different numbers of ticks from the first day.
    /// </para>
    /// <para>
    /// <b>⛔ FIXED COMPOSITION, SEEDED TRADES, AND THE DISTINCTION IS THE WHOLE DESIGN.</b> Every
    /// seed gets the same *strength* of party and a different *speciality*. A fully seeded roll
    /// would make a seed handing you four novices and a seed handing you two masters **a bad run
    /// and a good one rather than two playthroughs** — and §0.1 is that the challenge is in the
    /// planning, never in the punishment. **You never lose before you press play.**
    /// </para>
    /// <para>
    /// <b>⚠️ MEASURED BEFORE IT WAS BUILT, because §11 named this as the unmeasured arm:</b>
    /// *does a master gatherer make the opening trivial?* **It does not — it changes nothing at
    /// all.** Food at the first winter is identical across three seeds with one master forager,
    /// two master foragers, or none, because **nobody forages during the opening**. A master
    /// forester moves it 13% and 9% on two seeds, and population at years 1 and 5 is unchanged
    /// in every arm.
    /// </para>
    /// <para>
    /// <b>Drawn after every founder exists</b>, so the trades are dealt from a settled roster in
    /// villager-id order — an unordered tie is a desync waiting to happen (D15).
    /// </para>
    /// </remarks>
    private void GiveTheFoundersTheirTrades(SimConfig config)
    {
        if (config.Skills.Count == 0 || Villagers.Count == 0)
        {
            return;
        }

        // The trades on offer, one draw each and never the same twice: a master and a
        // journeyman of the same trade is a narrower party than the shape asks for.
        //
        // ⛔ FROM THE STATED LIST, IN ITS ORDER — NOT FROM THE CATALOGUE (D392). This was
        // `new List<SkillRow>(config.Skills)`, so the draw's range was the catalogue's length and
        // a seventh skill row reshuffled every seed's founders (found D391 by adding one). The
        // list's order is the contract: `founding_trades` today's six in today's order is the
        // same draw to the byte.
        var available = new List<SkillRow>(config.FoundingSkills());

        int masters = config.FoundingMasters;
        int journeymen = config.FoundingJourneymen;

        for (int i = 0; i < Villagers.Count && available.Count > 0; i++)
        {
            SkillTier tier = i < masters ? SkillTier.Master
                : i < masters + journeymen ? SkillTier.Journeyman
                : SkillTier.Novice;

            if (tier == SkillTier.Novice)
            {
                // ⛔ A NOVICE IS TODAY'S VILLAGER, TO THE TICK (§3.2) — no entry at all, so
                // they hash exactly as a villager did before any of this existed.
                continue;
            }

            SkillRow trade = available[Rng.NextInt(0, available.Count)];
            available.Remove(trade);

            SkillProgress progress = Villagers[i].ProgressIn(trade.Id);

            if (tier == SkillTier.Master)
            {
                progress.Work = config.MasteryWorkFor(trade);
                progress.Ticks = config.MasteryYearsFor(trade) * config.TicksPerYear;
                progress.Mastered = true;
                continue;
            }

            // ⭐ THREE QUARTERS OF THE WAY, NOT THE MIDDLE OF THE BAND, AND THE REASON IS
            // MEASURED. The journeyman band starts at half of mastery, but the sim's one speed
            // step falls at about 70% (D187) — so a journeyman seeded at the band's midpoint
            // would read as *"Otto knows his trade"* and work at exactly a novice's pace.
            // **A tier the player can see and the sim cannot feel is the invisible number this
            // project keeps refusing**, so they are seeded past the step.
            progress.Work = config.MasteryWorkFor(trade) * 3 / 4;
            progress.Ticks = config.MasteryYearsFor(trade) * config.TicksPerYear * 3 / 4;
        }
    }

    /// <summary>
    /// Founding adults arrive as couples, two to a household.
    /// </summary>
    /// <remarks>
    /// Otherwise the founders are all unpaired and immediately walk out of their own
    /// homes looking for partners, which is a strange way to found a settlement.
    /// </remarks>
    private void PairFounders()
    {
        for (int h = 0; h < Households.Count; h++)
        {
            IReadOnlyList<int> members = Households[h].MemberIds;

            for (int i = 0; i + 1 < members.Count; i += 2)
            {
                Villager a = Villagers[members[i] - 1];
                Villager b = Villagers[members[i + 1] - 1];
                a.PartnerId = b.Id;
                b.PartnerId = a.Id;
            }
        }
    }

    /// <summary>
    /// The first name villager <paramref name="id"/> is given — one nobody living is using.
    /// </summary>
    /// <remarks>
    /// Two villagers called Bess is a small thing that undercuts a large one: this
    /// game is defined against fungible labour units (§1.4), and you cannot tell a
    /// story about someone whose name is not theirs.
    /// <para>
    /// ⛔ <b>A hash, never a draw</b> (D395, D465, <c>specs/names-and-birthdays.md §3</c>): attempt
    /// 0, 1, 2, … of <see cref="NameHash.FirstName"/> until one is free. Until D465 this took an
    /// index from the seeded RNG, so the length of a name list was part of every seed and naming
    /// spent a draw the economy's stream then lacked. If every attempt is taken, the first is
    /// reused rather than failing — a repeated name is a blemish, a crash is a bug.
    /// </para>
    /// </remarks>
    internal string NameFor(int id)
    {
        IReadOnlyList<string> prefixes = Config.FirstNamePrefixes;
        IReadOnlyList<string> suffixes = Config.FirstNameSuffixes;
        int attempts = prefixes.Count * suffixes.Count;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            string candidate = NameHash.FirstName(Seed, id, attempt, prefixes, suffixes);
            if (!IsNameInUse(candidate))
            {
                return candidate;
            }
        }

        return NameHash.FirstName(Seed, id, 0, prefixes, suffixes);
    }

    /// <summary>
    /// The day <paramref name="villager"/> was born, in words: <i>"Day 20, Fall, Year 10"</i> — or,
    /// for a founder born before the valley was, <i>"Day 12, Summer, 20 years before the founding"</i>
    /// (D468), so no negative year ever reaches the screen.
    /// </summary>
    public string BirthdayOf(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (villager.BirthTick >= 0)
        {
            return SimClock.FromTick((ulong)villager.BirthTick, Config).ToString();
        }

        long ticksPerYear = Config.TicksPerYear;
        long before = -villager.BirthTick;
        long years = before / ticksPerYear;
        SimClock day = SimClock.FromTick((ulong)((ticksPerYear - (before % ticksPerYear)) % ticksPerYear), Config);
        string ago = years == 1 ? "a year" : $"{years} years";
        return $"Day {day.DayOfSeason}, {day.Season}, {ago} before the founding";
    }

    /// <summary>
    /// The surname founding household <paramref name="householdId"/> carries — one no other
    /// household with anybody living in it already does (D467).
    /// </summary>
    /// <remarks>
    /// The founding is the only place a surname comes from the list; every later household is a
    /// couple and carries the older partner's (<c>HouseholdSystem</c>). Past every attempt the first
    /// is reused — a blemish, not a crash.
    /// </remarks>
    private string FoundingSurnameFor(int householdId)
    {
        IReadOnlyList<string> surnames = Config.HouseholdNames;

        for (int attempt = 0; attempt < surnames.Count * 4; attempt++)
        {
            string candidate = NameHash.Surname(Seed, householdId, attempt, surnames);
            if (!Households.Exists(h => LivingMembersOf(h) > 0 && h.Surname == candidate))
            {
                return candidate;
            }
        }

        return NameHash.Surname(Seed, householdId, 0, surnames);
    }

    private bool IsNameInUse(string name)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            // Only the living hold a name. The dead keep theirs in the log, but a
            // grandchild may carry it again - which is how families actually work.
            if (Villagers[i].Alive
                && string.Equals(Villagers[i].Name, name, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A place name from a direction, so the log reads as somewhere real.
    /// </summary>
    /// <remarks>
    /// "The western thicket" is a place; "Forage Site 3" is a row in a table. The
    /// same reason villagers are called Mabel (§1.4) applies to where they work — and
    /// it matters more here, because these names end up inside the sentence that
    /// explains why someone walks the way they do.
    /// </remarks>
    /// <summary>
    /// A building's spot, given as an offset from where the village was founded — moved
    /// to dry, reachable ground if the offset lands somewhere nobody can get to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The offsets are a village <em>layout</em>, drawn up without knowing what the
    /// valley looks like, so on a generated map any of them can land in the river.
    /// Measured on seed 1: the warehouse and the woodcutter's hut both came down in the
    /// water, so no logs could be stored and no firewood made, and all four founders
    /// froze in the first winter. Nothing in the log said "your warehouse is in the river" —
    /// it just said they were cold.
    /// </para>
    /// <para>
    /// <b>Reachable, not merely dry.</b> A building on the far bank is as useless as
    /// one under water, and the difference is invisible on the map. Reachability is
    /// asked against the founding site, and always in that direction, so the cost
    /// field builds one flow field and reuses it for every candidate rather than one
    /// per tile tried.
    /// </para>
    /// </remarks>
    private GridPos Offset(GridPos origin, int dx, int dy)
    {
        var wanted = new GridPos(origin.X + dx, origin.Y + dy);

        // Spiralling outward by Manhattan rings, scanned in a fixed order so two runs
        // never disagree about which equally-near spot the village chose.
        for (int radius = 0; radius < Config.MapWidth; radius++)
        {
            for (int ddy = -radius; ddy <= radius; ddy++)
            {
                for (int ddx = -radius; ddx <= radius; ddx++)
                {
                    if (Math.Abs(ddx) + Math.Abs(ddy) != radius)
                    {
                        continue;
                    }

                    var candidate = new GridPos(wanted.X + ddx, wanted.Y + ddy);
                    if (!Map.Contains(candidate)
                        || Map.TerrainAt(candidate) == Terrain.Water
                        || SomethingStandsAt(candidate))
                    {
                        continue;
                    }

                    if (TravelCost.Cost(candidate, origin) != TravelCostField.Unreachable)
                    {
                        return candidate;
                    }
                }
            }
        }

        throw new InvalidOperationException(
            $"No reachable ground anywhere near {wanted} to put a building on.");
    }

    /// <summary>
    /// Whether a building already occupies this tile.
    /// </summary>
    /// <remarks>
    /// Without this, two buildings whose offsets both landed in the river nudged to the
    /// same dry tile and stood on top of each other — and a granary drawn underneath a
    /// warehouse is a granary nobody can see, which makes "why is nobody fetching food?"
    /// unanswerable by looking.
    /// </remarks>
    /// <summary>
    /// ⭐⭐ Does any standing building share ground with this shape? — <b>the collision question</b>
    /// (D331).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The same five collections <see cref="SomethingStandsAt"/> walks, in the same order</b>, so
    /// the two cannot disagree about which building they mean — the rule D326 paid for twice. What
    /// differs is the question: this one asks whether two rectangles share space, where that one
    /// asks whether a building is filed under a tile.
    /// </para>
    /// <para>
    /// ⚠️ <b>Cheaper than what it replaces, not dearer</b>, which matters because the ghost calls
    /// <c>CanBuildAt</c> on every motion event. The old path ran <see cref="SomethingStandsAt"/>
    /// <em>once per covered tile</em>, and each of those walks five collections doing a rotation
    /// per building; this walks them once.
    /// </para>
    /// </remarks>
    internal bool SomethingOverlaps(Footprint shape, Footprint? except = null)
    {
        // ⭐ `except` is a moving building's own footprint (D947): the one shape a move may cover.
        bool Hits(Footprint standing) => standing != except && standing.Overlaps(shape);

        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is Footprint home && Hits(home))
            {
                return true;
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            // A bridge's site is not a shape on the ground (see `StandingShapes`); its ends refuse a
            // building through `SomethingStandsAt`.
            if (!IsABridgeSite(Workplaces[i]) && !StandsOnABuilding(Workplaces[i]) && !IsAPavingSite(Workplaces[i])
                && Hits(Workplaces[i].Footprint))
            {
                return true;
            }
        }

        for (int i = 0; i < Libraries.Count; i++)
        {
            if (Hits(Libraries[i].Footprint))
            {
                return true;
            }
        }

        if (TownHall is not null && Hits(TownHall.Footprint))
        {
            return true;
        }

        for (int i = 0; i < Wells.Count; i++)
        {
            if (Hits(Wells[i].Footprint))
            {
                return true;
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (Hits(StoreBuildings[i].Footprint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐⭐ Which building is DRAWN under this exact point, if any — <b>answered as the
    /// tile every other finder is keyed on</b> (D338).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: *"i should be able to click anywhere on the building to select it, but
    /// there are areas of a building in which clicking selects a non-building tile even though part
    /// of the building looks like it is in that spot."*</b> The click was quantised to a tile before
    /// anything was asked about buildings, so a rotated building's overhang — ground it is
    /// drawn over but whose centre it does not stand on (D319) — was unclickable.
    /// </para>
    /// <para>
    /// ⭐ <b>It returns the ANCHOR TILE, which is what makes this a two-line change at the call
    /// site.</b> <see cref="Footprint.Covers(GridPos)"/> is guaranteed true of a building's own
    /// anchor (D331), so every one of the dozen tile-keyed finders resolves the answer without
    /// knowing this method exists. **<c>BuildingClicked</c> stays an <c>Action&lt;GridPos&gt;</c>
    /// and the shell is untouched.**
    /// </para>
    /// <para>
    /// ⛔ <b>THE VIEW FALLS BACK TO THE ROUNDED TILE WHEN THIS ANSWERS NOTHING, AND THAT IS THE
    /// WHOLE SAFETY OF IT.</b> A true-rectangle test on its own would **lose D331's anchor
    /// forgiveness** — a small building turned 45° between tile centres is drawn away from
    /// the middle of its own anchor tile, and clicking that middle would stop selecting it. With the
    /// fallback the change can only ever *add* a hit.
    /// </para>
    /// <para>
    /// ⚠️ <b>The same five collections <see cref="SomethingOverlaps"/> walks, in the same
    /// order</b> — the third list of the five in this file, and the comment on
    /// <see cref="SomethingStandsAt"/> is a warning about exactly that: *"a new kind of building is
    /// a new line here or it can be built on top of."* **<c>EveryKindOfBuildingCanBeClickedOn</c>
    /// poses one of each and is what stops the three lists drifting apart.**
    /// </para>
    /// </remarks>
    public GridPos? WhatStandsUnder(Point at)
    {
        foreach ((Footprint shape, GridPos anchor) in StandingShapes())
        {
            if (shape.Covers(at))
            {
                return anchor;
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ The building a click on <b>no</b> building's drawing means, when the tile it rounds to is a building's: <b>the one
    /// drawn nearest the click</b>, not the one that owns the tile (D1022). Null on bare ground, so a bare tile is still a bare
    /// tile.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: <i>"i couldn't demolish the well by the smithy - it chose the smithy when i clicked on the well."</i></b>
    /// The smithy stood free-placed at (−3.64, 5.33), turned 92°, owning tiles (−4, 4) and (−4, 5) by D319's centre rule —
    /// whose ground runs to x = −3.0 — while its rectangle ends at −3.14 and its painting, at 0.8 of that, at −3.24. The well
    /// sat on (−3, 4), painted at 0.7, its left edge at −2.85. <b>A click in the gap between the two paintings was on neither
    /// rectangle, so the view rounded it to a tile, and the tile was the smithy's</b> — a building drawn further from the
    /// click than the well was. Measured on his own save (hollowmere-honey-harrow-82): the smithy's demolition order he never
    /// meant, and well 3 still standing.
    /// </para>
    /// <para>
    /// ⛔ <b>Only when the rounded tile is a building's</b> (<see cref="Footprint.Covers(GridPos)"/>, D331's forgiveness
    /// included). A click on bare ground beside a house still asks about the ground, as it always has; this only changes
    /// <i>which</i> building a click on a building's tile means. A building more than a tile from the click is never chosen.
    /// The first of equals wins, in <see cref="StandingShapes"/>' order — the order every other finder keeps.
    /// </para>
    /// </remarks>
    public GridPos? WhatStandsNearest(Point at, GridPos rounded)
    {
        bool onABuilding = false;
        GridPos? nearest = null;
        Fixed best = Fixed.One;
        foreach ((Footprint shape, GridPos anchor) in StandingShapes())
        {
            onABuilding |= shape.Covers(rounded);
            Fixed gap = shape.GapSquared(at);
            if (gap < best || (nearest is null && gap <= best))
            {
                best = gap;
                nearest = anchor;
            }
        }

        return onABuilding ? nearest : null;
    }

    /// <summary>
    /// ⭐ The shape of whatever stands on a tile — <b>so the view can outline the building
    /// rather than the tile</b> (D341).
    /// </summary>
    /// <remarks>
    /// <b>Joe, from play: *"clicking a rotated building selects it as expected, but it looks off
    /// visually, because the building's square is outlined, which doesn't align with the building
    /// itself."*</b> The selection highlight drew a one-tile square at the tile's centre, which is
    /// right for bare ground and wrong for anything turned or bigger than a tile or standing
    /// between four of them. ⚠️ Asked with <see cref="Footprint.Covers(GridPos)"/>, so it
    /// agrees with the finder that produced the selection — <b>including D331's anchor
    /// forgiveness</b>, which a rectangle test alone would not.
    /// </remarks>
    public Footprint? FootprintOn(GridPos tile)
    {
        foreach ((Footprint shape, GridPos _) in StandingShapes())
        {
            if (shape.Covers(tile))
            {
                return shape;
            }
        }

        return null;
    }

    // ---------------------------------------------------------------
    //  The occupancy index — what stands where, kept on a counter (D383)
    // ---------------------------------------------------------------

    /// <summary>
    /// Bumped every time a footprint appears, moves or goes — the cost field forgets its flow
    /// fields on it and the index below rebuilds on it (D383).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Call <see cref="StandingChanged"/> at every mutation, and the guard
    /// <c>TheOccupancyIndexAgreesWithTheShapes</c> is what catches the one you forgot.</b> A
    /// missed bump is a stale index: villagers walking through a new store, or round a ghost.
    /// Not hashed — bookkeeping about a cache, the `TerrainGeneration` shape.
    /// </remarks>
    public int StandingGeneration { get; private set; }

    int IObstacles.Generation => StandingGeneration;

    internal void StandingChanged() => StandingGeneration++;

    /// <summary>How many of <see cref="StandingGeneration"/>'s bumps were a trial house going up or coming down.</summary>
    private int _trialBumps;

    /// <summary>
    /// ⭐ <see cref="StandingGeneration"/> less the site chooser's trial houses (D622) — moves only when something really
    /// stands, moves or goes.
    /// </summary>
    /// <remarks>
    /// <see cref="DetourOfAHouseAt"/> stands a trial house and takes it down again for every plot it prices, and both
    /// bump the standing counter, as they must: the cost field has to forget flow fields priced round the trial. The
    /// world after a trial is the world before it, so an index that is only asked between trials keys on this instead
    /// and is not thrown away twice a candidate — the doors were, and a subset of the suite went from minutes to twenty
    /// (D622, Joe's rule). Not hashed: bookkeeping about a cache.
    /// </remarks>
    internal int SettledStandingGeneration => StandingGeneration - _trialBumps;

    private bool[]? _standing;
    private int[]? _standingOwner;
    private readonly List<GridPos[]> _standingFootprints = new();
    private int _standingBuiltAt = -1;

    /// <summary>
    /// Whether a building stands on this tile — read off the index, not off every building.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>This is the incrementally kept tile → building index CLAUDE.md said the occupancy
    /// scans would want "the day the suite's clock says so."</b> Six scans did
    /// `Footprint.Covers` over every building per ask; the cost field's sweep would ask ten
    /// thousand times a field. Rebuilt from <see cref="StandingShapes"/> when
    /// <see cref="StandingGeneration"/> moves — a few dozen footprints, a few hundred tiles.
    /// </remarks>
    public bool StandsOn(GridPos tile)
    {
        RebuildTheStandingIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && _standing![index];
    }

    /// <summary>The tiles of the building standing on this one — empty when nothing does.</summary>
    public IReadOnlyList<GridPos> FootprintCovering(GridPos tile)
    {
        RebuildTheStandingIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && _standing![index] ? _standingFootprints[_standingOwner![index]] : System.Array.Empty<GridPos>();
    }

    private int IndexOfTile(GridPos tile)
    {
        int x = tile.X - Map.MinX;
        int y = tile.Y - Map.MinY;
        return x < 0 || x >= Map.Width || y < 0 || y >= Map.Height ? -1 : (y * Map.Width) + x;
    }

    private void RebuildTheStandingIndexIfStale()
    {
        if (_standingBuiltAt == StandingGeneration && _standing is not null)
        {
            return;
        }

        int tiles = Map.Width * Map.Height;
        _standing ??= new bool[tiles];
        _standingOwner ??= new int[tiles];
        System.Array.Clear(_standing);
        _standingFootprints.Clear();

        foreach ((Footprint shape, GridPos _) in StandingShapes())
        {
            List<GridPos> covered = shape.CoveredTiles();
            int owner = _standingFootprints.Count;
            _standingFootprints.Add(covered.ToArray());
            for (int i = 0; i < covered.Count; i++)
            {
                int index = IndexOfTile(covered[i]);
                if (index >= 0)
                {
                    _standing[index] = true;
                    _standingOwner[index] = owner;
                }
            }
        }

        _standingBuiltAt = StandingGeneration;
    }

    /// <summary>
    /// ⛔⛔ Every standing building's rectangle and the tile it is filed under —
    /// <b>ONE list, because this file had grown three</b> (D341).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b><see cref="SomethingStandsAt"/>'s comment has been a standing warning about exactly this
    /// for two slices:</b> *"a new kind of building is a new line here or it can be built on top
    /// of."* By D339 the five collections were being walked by <see cref="SomethingStandsAt"/>,
    /// <see cref="SomethingOverlaps"/>, <see cref="WhatStandsUnder"/> and
    /// <see cref="WhatStandsAt"/> — **four chances to forget a kind, and D326 has already paid
    /// for that mistake once.** Adding a fifth for the selection outline was not on.
    /// </para>
    /// <para>
    /// ⚠️ <b>It does NOT absorb <see cref="SomethingOverlaps"/>, deliberately.</b> That
    /// one runs inside <c>CanBuildAt</c>, which the ghost calls on every motion event and the suite
    /// calls in loops — *the path whose horizon D329 watched go from 4m55s to 9m.* An iterator
    /// there is a change with a measurement attached, and this slice is not the place for it.
    /// **<c>EveryKindOfBuildingCanBeClickedOn</c> guards them against each other in the meantime.**
    /// </para>
    /// <para>
    /// ⚠️ <b>The order is <see cref="SomethingOverlaps"/>'s order</b>, so the two cannot
    /// disagree about which building they mean when two overlap.
    /// </para>
    /// </remarks>
    private IEnumerable<(Footprint Shape, GridPos Anchor)> StandingShapes()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is Footprint home)
            {
                yield return (home, home.Origin.ToTile());
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            // ⛔ A BRIDGE'S SITE STANDS ON THE BANK IT IS BUILT FROM, AND MUST NOT CLOSE IT (D546): the
            // near abutment stays walkable while it is raised, and while a wooden deck is rebuilt in stone.
            // ⭐ Nor a repair's site (D555): it stands on the building it mends, which is the obstacle already. Listed
            // too, it took over the tiles' owner in the index, and the opener then opened the site's shape instead of
            // the building's — a granary under repair was unreachable to everyone fetching food from it (found by
            // `TheMarketKeepsLardersFromRunningDry`: a 15-tick dry spell against a round trip of -2).
            // ⭐ Nor a stretch of road (W9): it lies along the path it paves, which stays open while it is laid.
            if (IsABridgeSite(Workplaces[i]) || StandsOnABuilding(Workplaces[i]) || IsAPavingSite(Workplaces[i]))
            {
                continue;
            }

            Footprint shape = Workplaces[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        for (int i = 0; i < Libraries.Count; i++)
        {
            Footprint shape = Libraries[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        if (TownHall is not null)
        {
            yield return (TownHall.Footprint, TownHall.Footprint.Origin.ToTile());
        }

        for (int i = 0; i < Wells.Count; i++)
        {
            Footprint shape = Wells[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            Footprint shape = StoreBuildings[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        if (_trialHome is Footprint trial)
        {
            yield return (trial, trial.Origin.ToTile());
        }
    }

    /// <summary>The free ground as it is, swept once per standing and wall generation (a derived index, never hashed).</summary>
    private bool[]? _freeGroundToday;
    private int _freeGroundTodayGeneration = -1;
    private int _freeGroundTodayWalls = -1;

    /// <summary>Today's free ground in pieces, for <see cref="TheVillagesPiece"/> — derived from the sweep above, never hashed.</summary>
    private int[]? _freeGroundTodayPieces;

    /// <summary>
    /// The free ground the village reaches today, by map-order index — swept once per standing and wall generation and
    /// shared by the wall-off check and the doors (D621).
    /// </summary>
    private bool[] FreeGroundToday()
    {
        RebuildTheStandingIndexIfStale();
        if (_freeGroundToday is null
            || _freeGroundTodayGeneration != StandingGeneration
            || _freeGroundTodayWalls != Zones.WallGeneration)
        {
            _freeGroundToday = SweepTheFreeGround(System.Array.Empty<GridPos>(), null);
            _freeGroundTodayPieces = null;
            _freeGroundTodayGeneration = StandingGeneration;
            _freeGroundTodayWalls = Zones.WallGeneration;
        }

        return _freeGroundToday;
    }

    /// <summary>
    /// What a building here would cut off from the village — a name, or null if nothing (D383).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two breadth-first sweeps of the free ground from the founding site — as it is (cached per
    /// standing and wall generation) and with this footprint closed as well. The founding site,
    /// every standing shape, and the new one must keep a reached free tile beside them; what had
    /// none before is not this proposal's doing. ~10,000 tiles a sweep, at a click, a site search
    /// or a hut's founding — and last in <c>CanBuildAt</c>, after every cheaper refusal.
    /// </para>
    /// <para>
    /// ⚠️ Reachability is asked of the FOUNDING SITE, as `EveryVillageCanReachItsOwnBuildings`
    /// asks it (D111): the village is where it landed, and a building that only the far bank
    /// can reach is walled off however much bank there is.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>AND THE SWEEP READS THE FENCES</b> (D404, `fences-as-walls.md §3.3`). A fence is a
    /// wall in the cost field, and a sweep that walked through one judged a hut on the lane tile
    /// outside a gate harmless — the yard behind it was "reached" across its own fence. Both
    /// sweeps refuse a step across a wall, and a shape counts as reached only from a side with no
    /// wall on it. <paramref name="fence"/> is a house's own fence, stood for this question only
    /// (<see cref="TrialFence"/>): the site-chooser asks it of every plot, so a plot whose fence
    /// would shut a neighbour in is refused before anybody sees it — and says so in those words.
    /// </para>
    /// </remarks>
    // ⭐ `except` is a moving building's own footprint (D947): it is leaving, so being shut in is not its trouble, and nor
    // is its own door. ⚠️ Its old ground stays closed in both sweeps — the cautious reading, since it stands there until
    // the builders finish.
    internal string? WhatThisWouldWallOff(Footprint proposed, IReadOnlyDictionary<GridPos, byte>? fence = null, Footprint? except = null)
    {
        List<GridPos> covered = proposed.CoveredTiles();
        return WhatWouldBeWalledOff(covered, fence, covered, except);
    }

    /// <summary>
    /// The same question for a fence alone (D598, a pasture's): nothing stands where it goes, and its gate's outside tile
    /// must still be reached.
    /// </summary>
    internal string? WhatAFenceWouldWallOff(IReadOnlyDictionary<GridPos, byte> fence, GridPos gateFront) =>
        WhatWouldBeWalledOff(new List<GridPos>(), fence, new List<GridPos> { gateFront });

    private string? WhatWouldBeWalledOff(List<GridPos> proposedTiles, IReadOnlyDictionary<GridPos, byte>? fence, List<GridPos> mustStayReached, Footprint? except = null)
    {
        // ⚠️ AGAINST TODAY, NOT AGAINST PERFECTION. A shape nothing reaches today — a hut the
        // generator put across the water (seed 42's forager's hut) — is not something this
        // proposal walls off, and refusing every building in the valley on its account is how
        // the founding stopped founding. Two sweeps: the free ground as it is, and as it would be.
        bool[] before = FreeGroundToday();
        bool[] after = TheFreeGroundAfter(before, proposedTiles, fence);

        // First, the village can still leave where it landed: the founding site keeps a reached
        // free tile beside it. Seed 11's founding is a one-tile spit with one land neighbour, and
        // the builder's hut, walked off its watery offset, sealed it — nothing could be founded
        // past that. Asked before the shapes, so a one-exit spit is told that, not the name of
        // whichever house happens to be first in the list.
        GridPos[] founding = { Map.FoundingSite };
        if (HasAReachedNeighbour(before, founding, null) && !HasAReachedNeighbour(after, founding, fence))
        {
            return "That would wall off the founding site — the village could not leave it.";
        }

        for (int i = 0; i < _standingFootprints.Count; i++)
        {
            if (except is Footprint leaving && leaving.Covers(_standingFootprints[i][0]))
            {
                continue;
            }

            if (HasAReachedNeighbour(before, _standingFootprints[i], null)
                && !HasAReachedNeighbour(after, _standingFootprints[i], fence))
            {
                // A house shut in by somebody's new fence is a family that cannot get home, and
                // the sentence says it that way (§3.3).
                if (fence is not null && HouseholdAt(_standingFootprints[i][0]) is Household shutIn)
                {
                    return $"{FencesSomebodyIn} the {shutIn.Name}s — nobody could reach their door.";
                }

                return $"That would wall off {NameOfWhatStandsAt(_standingFootprints[i][0])} — nobody could reach it.";
            }
        }

        // ⭐ AND NO DOOR IN USE IS SHUT (D622, `doors.md §4.5`): not covered, not fenced across, not left in a pocket —
        // though another side of the building would still be open. After the walled-off check, whose sentence is the
        // stronger truth when both hold.
        if (WhatDoorThisWouldShut(after, proposedTiles, fence, except) is string shutsADoor)
        {
            return shutsADoor;
        }

        if (!HasAReachedNeighbour(after, mustStayReached, fence))
        {
            return "Nobody could reach that spot — it is walled in.";
        }

        return null;
    }

    /// <summary>
    /// ⭐⭐ The free ground as it would be with this proposal closed — asked locally first, and swept
    /// across the whole valley only when the local answer cannot be trusted (D404).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>Joe's year-109 village read a 237.6 ms tick</b>, and it was the site-chooser: one sweep
    /// of the valley (~10,000 tiles) for every candidate plot, so a big painted neighbourhood paid
    /// hundreds of sweeps for one house — 147 ms on main over 441 painted tiles, 211 ms once the
    /// fences made the question per facing. *Nothing derivable incrementally may be rebuilt per
    /// candidate* is Joe's rule in another coat.
    /// </para>
    /// <para>
    /// ⭐ <b>The local answer, and why it is exact.</b> Closing the proposal can only cut a walk that
    /// went through it — through a closed tile or across a new wall. Every such walk enters and
    /// leaves the changed ground from a <em>boundary</em> tile: free, reached today, beside a closed
    /// tile or on a new wall. If all the boundary tiles still reach one another inside a small box
    /// round the proposal, every cut walk can be re-routed round it, so everything reached today is
    /// reached after — and the free ground after is today's, less the closed tiles. Only when the
    /// box cannot join them (or the proposal is near where the sweep starts) is the valley swept.
    /// <c>TheQuickWallOffAnswerIsTheSweepsAnswer</c> holds the two to the same answer.
    /// </para>
    /// </remarks>
    private bool[] TheFreeGroundAfter(bool[] before, List<GridPos> proposedTiles, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        if (AlwaysSweepTheWholeValley)
        {
            return TheVillagesPiece(before, SweepTheFreeGround(proposedTiles, fence), proposedTiles, fence);
        }

        var closed = new HashSet<int>();
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        void Grow(GridPos t)
        {
            minX = Math.Min(minX, t.X);
            minY = Math.Min(minY, t.Y);
            maxX = Math.Max(maxX, t.X);
            maxY = Math.Max(maxY, t.Y);
        }

        for (int i = 0; i < proposedTiles.Count; i++)
        {
            int index = IndexOfTile(proposedTiles[i]);
            if (index >= 0)
            {
                closed.Add(index);
            }

            Grow(proposedTiles[i]);
        }

        if (fence is not null)
        {
            foreach (GridPos t in fence.Keys)
            {
                Grow(t);
            }
        }

        const int Margin = 2;
        minX -= Margin;
        minY -= Margin;
        maxX += Margin;
        maxY += Margin;

        // Where the sweep starts is special (it seeds from the site and beside it, walls or not
        // at the seeding): near it, the whole sweep answers.
        GridPos site = Map.FoundingSite;
        if (site.X >= minX - 1 && site.X <= maxX + 1 && site.Y >= minY - 1 && site.Y <= maxY + 1)
        {
            return TheVillagesPiece(before, SweepTheFreeGround(proposedTiles, fence), proposedTiles, fence);
        }

        // The boundary: reached today, not closed, and beside a closed tile or on a new wall.
        var boundary = new List<GridPos>();
        void Consider(GridPos t)
        {
            int index = IndexOfTile(t);
            if (index >= 0 && before[index] && !closed.Contains(index) && !boundary.Contains(t))
            {
                boundary.Add(t);
            }
        }

        for (int i = 0; i < proposedTiles.Count; i++)
        {
            GridPos t = proposedTiles[i];
            Consider(new GridPos(t.X, t.Y - 1));
            Consider(new GridPos(t.X + 1, t.Y));
            Consider(new GridPos(t.X, t.Y + 1));
            Consider(new GridPos(t.X - 1, t.Y));
        }

        if (fence is not null)
        {
            foreach (GridPos t in fence.Keys)
            {
                Consider(t);
            }
        }

        if (boundary.Count > 1)
        {
            // Walk the after-ground inside the box from the first boundary tile.
            var seen = new HashSet<GridPos> { boundary[0] };
            var queue = new Queue<GridPos>();
            queue.Enqueue(boundary[0]);
            while (queue.Count > 0)
            {
                GridPos at = queue.Dequeue();
                byte walls = WallsForTheSweep(at, fence);
                Step(at, 0, -1, 1, walls);
                Step(at, 1, 0, 2, walls);
                Step(at, 0, 1, 4, walls);
                Step(at, -1, 0, 8, walls);
            }

            for (int i = 1; i < boundary.Count; i++)
            {
                if (!seen.Contains(boundary[i]))
                {
                    return TheVillagesPiece(before, SweepTheFreeGround(proposedTiles, fence), proposedTiles, fence);
                }
            }

            void Step(GridPos from, int dx, int dy, byte bit, byte walls)
            {
                if ((walls & bit) != 0)
                {
                    return;
                }

                var next = new GridPos(from.X + dx, from.Y + dy);
                if (next.X < minX || next.X > maxX || next.Y < minY || next.Y > maxY || seen.Contains(next))
                {
                    return;
                }

                int index = IndexOfTile(next);
                if (index < 0 || closed.Contains(index) || _standing![index]
                    || !IsWalkable(next))
                {
                    return;
                }

                seen.Add(next);
                queue.Enqueue(next);
            }
        }

        var after = (bool[])before.Clone();
        foreach (int index in closed)
        {
            after[index] = false;
        }

        return after;
    }

    /// <summary>
    /// Always sweep the whole valley in <see cref="TheFreeGroundAfter"/> — for the guard that holds
    /// the local answer to the sweep's, never for play.
    /// </summary>
    internal bool AlwaysSweepTheWholeValley { get; set; }

    /// <summary>
    /// How §3.3's sentence begins — one copy, so the chooser can count a plot refused for its
    /// fence apart from one cut off by its house (D404).
    /// </summary>
    internal const string FencesSomebodyIn = "That would fence in";

    /// <summary>
    /// A house's fence as wall bits, for the length of one question (D404) — the plot's own fence
    /// by <see cref="ZoneMap.FenceEdges"/>, the one rule the real fence goes up by.
    /// </summary>
    /// <remarks>
    /// Two consumers: the chooser's wall-off question (<see cref="WhatThisWouldWallOff"/>) and its
    /// detour trial (<see cref="DetourOfAHouseAt"/>). Built per candidate, never kept.
    /// </remarks>
    /// <summary>
    /// ⭐ Whether a plot's yard would have a gate that works (D404): one onto ground somebody can
    /// stand on, with every yard tile reachable from it inside the fence — or no yard at all.
    /// </summary>
    /// <remarks>
    /// ⛔ Found by <c>AGateIsTheOneWayIn</c> on its first two runs. The fixture's founding put the
    /// Thatchers' gate on a lane tile a founding building already stood on; moved, the Fletchers'
    /// yard lost the only tile that touched the lane to a building's clip and had no gate at all;
    /// and a yard the clip cuts in two has a half no gate reaches. The chooser asks this of every
    /// facing it keeps, beside the paint and the neighbours — a facing whose yard cannot be got
    /// into does not fit.
    /// </remarks>
    internal bool GateOpensAt(GridPos front, Angle facing, int householdId)
    {
        PlotShape plot = PlotFor(front, facing, householdId);
        List<GridPos> fenced = FencedTilesFor(plot);
        var yard = new HashSet<GridPos>(fenced);
        for (int h = 0; h < plot.House.Count; h++)
        {
            yard.Remove(plot.House[h]);
        }

        if (yard.Count == 0)
        {
            return true;
        }

        ZoneMap.FenceEdges(fenced, plot.Lane, plot.House, out (GridPos Yard, GridPos Lane)? gate);
        if (gate is not (GridPos inside, GridPos lane)
            || !Map.Contains(lane) || !TerrainRules.IsPassable(Map.TerrainAt(lane)) || SomethingStandsAt(lane))
        {
            return false;
        }

        // Every yard tile reached from the gate's, inside the fence.
        var reached = new HashSet<GridPos> { inside };
        var queue = new Queue<GridPos>();
        queue.Enqueue(inside);
        while (queue.Count > 0)
        {
            GridPos at = queue.Dequeue();
            foreach (GridPos next in new[]
            {
                new GridPos(at.X, at.Y - 1), new GridPos(at.X + 1, at.Y),
                new GridPos(at.X, at.Y + 1), new GridPos(at.X - 1, at.Y),
            })
            {
                if (yard.Contains(next) && reached.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return reached.Count == yard.Count;
    }

    internal Dictionary<GridPos, byte> TrialFence(GridPos front, Angle facing, int householdId)
    {
        PlotShape trial = PlotFor(front, facing, householdId);
        List<(GridPos From, GridPos To)> edges = ZoneMap.FenceEdges(FencedTilesFor(trial), trial.Lane, trial.House, out _);
        var walls = new Dictionary<GridPos, byte>(edges.Count * 2);
        for (int e = 0; e < edges.Count; e++)
        {
            (GridPos from, GridPos to) = edges[e];
            walls[from] = (byte)(walls.GetValueOrDefault(from) | ZoneMap.EdgeBit(to.X - from.X, to.Y - from.Y));
            walls[to] = (byte)(walls.GetValueOrDefault(to) | ZoneMap.EdgeBit(from.X - to.X, from.Y - to.Y));
        }

        return walls;
    }

    /// <summary>The walls on a tile for a sweep: the standing fences, and a proposed one if any.</summary>
    private byte WallsForTheSweep(GridPos tile, IReadOnlyDictionary<GridPos, byte>? fence) =>
        fence is not null && fence.TryGetValue(tile, out byte proposed)
            ? (byte)(Zones.WallsOn(tile) | proposed)
            : Zones.WallsOn(tile);

    /// <summary>
    /// The free ground reachable from the founding site — passable terrain with nothing standing
    /// on it and none of <paramref name="alsoClosed"/>, and no step across a wall — as a bitmap
    /// over the map (D383; walls D404).
    /// </summary>
    private bool[] SweepTheFreeGround(IReadOnlyList<GridPos> alsoClosed, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        int width = Map.Width;
        int height = Map.Height;
        int tiles = width * height;
        var closed = new bool[tiles];
        for (int i = 0; i < alsoClosed.Count; i++)
        {
            int index = IndexOfTile(alsoClosed[i]);
            if (index >= 0)
            {
                closed[index] = true;
            }
        }

        var reached = new bool[tiles];
        var queue = new int[tiles];
        int head = 0;
        int tail = 0;

        // Seeded with the founding site, the tiles beside it, and the tiles beside whatever
        // stands on it (the cart, a home). ⚠️ The site's own neighbours are seeded even when
        // the site is free: a proposal ON a free founding site closes the only seed otherwise,
        // and an empty sweep says everything is walled off.
        GridPos site = Map.FoundingSite;
        Seed(site);
        SeedBeside(site);
        IReadOnlyList<GridPos> underTheFounding = FootprintCovering(site);
        for (int i = 0; i < underTheFounding.Count; i++)
        {
            SeedBeside(underTheFounding[i]);
        }

        // ⭐ A step across a wall is not taken (D404) — N 1, E 2, S 4, W 8, read on the tile
        // being left, which `ZoneMap.Wall` keeps equal to the bit on the tile being entered.
        while (head < tail)
        {
            int at = queue[head++];
            int x = at % width;
            int y = at / width;
            byte walls = WallsForTheSweep(new GridPos(x + Map.MinX, y + Map.MinY), fence);
            if (x + 1 < width && (walls & 2) == 0) { Visit(at + 1); }
            if (x > 0 && (walls & 8) == 0) { Visit(at - 1); }
            if (y + 1 < height && (walls & 4) == 0) { Visit(at + width); }
            if (y > 0 && (walls & 1) == 0) { Visit(at - width); }
        }

        return reached;

        void SeedBeside(GridPos tile)
        {
            byte walls = WallsForTheSweep(tile, fence);
            if ((walls & 2) == 0) { Seed(new GridPos(tile.X + 1, tile.Y)); }
            if ((walls & 8) == 0) { Seed(new GridPos(tile.X - 1, tile.Y)); }
            if ((walls & 4) == 0) { Seed(new GridPos(tile.X, tile.Y + 1)); }
            if ((walls & 1) == 0) { Seed(new GridPos(tile.X, tile.Y - 1)); }
        }

        void Seed(GridPos tile)
        {
            int index = IndexOfTile(tile);
            if (index >= 0)
            {
                Visit(index);
            }
        }

        void Visit(int index)
        {
            if (reached[index] || closed[index] || _standing![index]
                || !IsWalkable(new GridPos((index % width) + Map.MinX, (index / width) + Map.MinY)))
            {
                return;
            }

            reached[index] = true;
            queue[tail++] = index;
        }
    }

    /// <summary>
    /// ⛔⛔ The free ground after a proposal, kept to the village's piece of it (D614) — where the proposal splits one piece of
    /// today's ground in two, the piece most of what stands touches is the village, and the rest is walled off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Established seed 18 froze for this.</b> <see cref="SweepTheFreeGround"/> starts beside the founding site — the
    /// site's own neighbours even when the site is free, and the tiles beside whatever stands on it. So a proposal ON the site,
    /// or beside what stands there, can close the only way into a pocket one of those seeds sits in, and the sweep starts
    /// inside the pocket: everything in it is "reached". In Spring, Year 29 a house went up on the free founding site and
    /// filled the two-tile gap that was the only way into twelve tiles of ground walled by the warehouse, the granary, two
    /// houses, the market, the builder's hut and three yards' fences — woodcutter's hut 1 touching nothing else. The sweep
    /// seeded beside the site on both sides of the new house and called the hut fine. Nobody reached it again: it fell in, its repair site was never served
    /// (<see cref="NextToBuild"/> skips what it cannot reach), and all 41 villagers froze in Year 43.
    /// </para>
    /// <para>
    /// ⭐ <b>The rule is the invariant, not a better seed:</b> ground that is one piece today must not become two that both hold
    /// something. Each piece of the after-ground lies inside one piece of today's (a proposal only closes ground), so per piece
    /// of today's the after-piece touched by the most shapes — what stands, the proposal itself and the founding site — is
    /// kept, ties to the first found, and the rest dropped. A shape left touching only a dropped piece is then walled off by
    /// the ordinary test, and named. Ground already in pieces today (a hut the generator put across the water) stays in them:
    /// <i>against today, not against perfection</i>.
    /// </para>
    /// <para>
    /// Only the full sweeps come through here: the quick local answer has already shown the proposal cuts nothing.
    /// </para>
    /// </remarks>
    private bool[] TheVillagesPiece(bool[] before, bool[] after, IReadOnlyList<GridPos> proposedTiles, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        int[] afterPieces = PiecesOf(after, fence, out int count);
        if (count <= 1)
        {
            return after;
        }

        int[] beforePieces;
        if (ReferenceEquals(before, _freeGroundToday))
        {
            _freeGroundTodayPieces ??= PiecesOf(before, null, out _);
            beforePieces = _freeGroundTodayPieces;
        }
        else
        {
            beforePieces = PiecesOf(before, null, out _);
        }

        // How many shapes touch each after-piece, across an edge with no wall on it.
        var touching = new int[count + 1];
        var counted = new HashSet<int>();
        for (int i = 0; i < _standingFootprints.Count; i++)
        {
            Score(_standingFootprints[i]);
        }

        if (proposedTiles.Count > 0)
        {
            Score(proposedTiles);
        }

        Score(new[] { Map.FoundingSite });

        // Per piece of today's ground, the after-piece most shapes touch; ties to the lowest, which was found first.
        var kept = new Dictionary<int, int>();
        for (int i = 0; i < afterPieces.Length; i++)
        {
            int piece = afterPieces[i];
            if (piece != 0 && (!kept.TryGetValue(beforePieces[i], out int best) || touching[piece] > touching[best]))
            {
                kept[beforePieces[i]] = piece;
            }
        }

        var village = new bool[after.Length];
        for (int i = 0; i < afterPieces.Length; i++)
        {
            village[i] = afterPieces[i] != 0 && kept[beforePieces[i]] == afterPieces[i];
        }

        return village;

        void Score(IReadOnlyList<GridPos> shape)
        {
            counted.Clear();
            for (int i = 0; i < shape.Count; i++)
            {
                GridPos t = shape[i];
                byte walls = WallsForTheSweep(t, fence);
                if ((walls & 1) == 0) { Touch(new GridPos(t.X, t.Y - 1)); }
                if ((walls & 2) == 0) { Touch(new GridPos(t.X + 1, t.Y)); }
                if ((walls & 4) == 0) { Touch(new GridPos(t.X, t.Y + 1)); }
                if ((walls & 8) == 0) { Touch(new GridPos(t.X - 1, t.Y)); }
            }
        }

        void Touch(GridPos tile)
        {
            int index = IndexOfTile(tile);
            if (index >= 0 && afterPieces[index] != 0 && counted.Add(afterPieces[index]))
            {
                touching[afterPieces[index]]++;
            }
        }
    }

    /// <summary>
    /// The reached tiles of a sweep in pieces — 1, 2, … in tile order, 0 off the reached ground — joined only across an edge
    /// with no wall on it (D614).
    /// </summary>
    private int[] PiecesOf(bool[] reached, IReadOnlyDictionary<GridPos, byte>? fence, out int count)
    {
        int width = Map.Width;
        int height = Map.Height;
        var pieces = new int[reached.Length];
        var queue = new int[reached.Length];
        int found = 0;
        for (int start = 0; start < reached.Length; start++)
        {
            if (!reached[start] || pieces[start] != 0)
            {
                continue;
            }

            found++;
            int head = 0;
            int tail = 0;
            pieces[start] = found;
            queue[tail++] = start;
            while (head < tail)
            {
                int at = queue[head++];
                int x = at % width;
                int y = at / width;
                byte walls = WallsForTheSweep(new GridPos(x + Map.MinX, y + Map.MinY), fence);
                if (x + 1 < width && (walls & 2) == 0) { Join(at + 1); }
                if (x > 0 && (walls & 8) == 0) { Join(at - 1); }
                if (y + 1 < height && (walls & 4) == 0) { Join(at + width); }
                if (y > 0 && (walls & 1) == 0) { Join(at - width); }
            }

            void Join(int index)
            {
                if (reached[index] && pieces[index] == 0)
                {
                    pieces[index] = found;
                    queue[tail++] = index;
                }
            }
        }

        count = found;
        return pieces;
    }

    /// <summary>Whether a shape has a reached tile beside it, across an edge with no wall on it (D383; walls D404).</summary>
    private bool HasAReachedNeighbour(bool[] reached, IReadOnlyList<GridPos> footprint, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        for (int i = 0; i < footprint.Count; i++)
        {
            GridPos t = footprint[i];
            byte walls = WallsForTheSweep(t, fence);
            if (((walls & 2) == 0 && Reached(new GridPos(t.X + 1, t.Y)))
                || ((walls & 8) == 0 && Reached(new GridPos(t.X - 1, t.Y)))
                || ((walls & 4) == 0 && Reached(new GridPos(t.X, t.Y + 1)))
                || ((walls & 1) == 0 && Reached(new GridPos(t.X, t.Y - 1))))
            {
                return true;
            }
        }

        return false;

        bool Reached(GridPos tile)
        {
            int index = IndexOfTile(tile);
            return index >= 0 && reached[index];
        }
    }

    /// <summary>A walk the village makes every day, what it costs today, and how many people walk it (D383).</summary>
    internal readonly record struct DailyWalk(GridPos From, GridPos To, int Cost, int Walkers);

    /// <summary>
    /// The walks the village makes every day — each workplace to its nearest storage, and each
    /// villager's home to their work — so a house is not sited on the road (D383).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Buildings are obstacles, and <c>ChooseSite</c> puts the founders' second house on the
    /// straight line from the forager's hut to the cart at tick 4 — the old walk went through it,
    /// the new one goes round (64 → 81), and a village that used to ride out its lean twentieth
    /// year starved instead.
    /// </para>
    /// <para>
    /// Priced as they are today, so <see cref="DetourOfAHouseAt"/> can say what a house would
    /// add to them.
    /// </para>
    /// </remarks>
    internal List<DailyWalk> TheDailyWalks()
    {
        var walks = new List<DailyWalk>();
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace place = Workplaces[i];
            StoreBuilding? store = NearestStore(place.Tile, StoreKind.Granary, static _ => true)
                ?? NearestStore(place.Tile, StoreKind.Warehouse, static _ => true)
                ?? (StoreBuildings.Count > 0 ? StoreBuildings[0] : null);
            if (store is null)
            {
                continue;
            }

            // Walked by everyone who holds a seat there — a haul two foragers make is two walks,
            // and a house that bends it costs the village twice what one commute would.
            Add(place.Tile, store.Tile, place.WorkerIds.Count < 1 ? 1 : place.WorkerIds.Count);
        }

        // And the commutes: each home to EVERY workplace, not only the ones its people hold
        // today. A house on a neighbour's way to work costs that neighbour every day (home → hut
        // 96 → 115 in the played opening, once the hauls alone were kept clear) — and the seats
        // change hands every season, so a house that only spared the walks of the moment
        // closed the founders' way to the hut the year their seats went to the new couple
        // (73 → 118 on the fixture). Walked by one, as a stand-in for whoever holds the seat.
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HomePosition is not Point home || LivingMembersOf(Households[i]) == 0)
            {
                continue;
            }

            for (int j = 0; j < Workplaces.Count; j++)
            {
                Add(home.ToTile(), Workplaces[j].Tile, 1);
            }
        }

        return walks;

        void Add(GridPos from, GridPos to, int walkers)
        {
            int cost = TravelCost.Cost(from, to);
            if (cost != TravelCostField.Unreachable)
            {
                walks.Add(new DailyWalk(from, to, cost, walkers));
            }
        }
    }

    /// <summary>A house stood for the length of one measurement (D383) — see <see cref="DetourOfAHouseAt"/>.</summary>
    private Footprint? _trialHome;

    /// <summary>
    /// What the village's daily walks would lengthen by, in tiles walked, if a house stood here
    /// — each walk by everyone who walks it — or <see cref="int.MaxValue"/> if one of them could
    /// not be walked at all (D383).
    /// </summary>
    /// <remarks>
    /// Measured, not guessed: the house is stood for the length of the question — a shape in the
    /// standing index, the fields forgotten and rebuilt against it — and every walk is priced
    /// again. A dozen fields per candidate, and <c>ChooseSite</c> asks it of its few best sites,
    /// once per house the village ever builds. The two cheap guesses that came first — the tiles
    /// of the one route the field returned, then the corridor of every route of that cost — both
    /// mis-sited the fixture's houses: the first missed the tile beside the warehouse that
    /// lengthened the haul 58 → 72, the second penalised every tile in the middle of the village
    /// for seven converging hauls and sent the founders' second house into a pocket 147 tiles
    /// from their work.
    /// </remarks>
    internal int DetourOfAHouseAt(List<DailyWalk> walks, GridPos front, Angle facing, int householdId)
    {
        _trialHome = HomeFootprintAt(front, facing);

        // ⭐ THE FENCE IS PART OF THE TRIAL (D404). Without it the chooser sites a house whose own
        // yard walls the lane it came down — measured: six shipped seeds built 14 houses in fifty
        // years against 33 before fences, and the villages stopped growing at two homes.
        _trialWalls = TrialFence(front, facing, householdId);
        StandingChanged();
        _trialBumps++;
        int detour = 0;
        try
        {
            for (int i = 0; i < walks.Count; i++)
            {
                int now = TravelCost.Cost(walks[i].From, walks[i].To);
                if (now == TravelCostField.Unreachable)
                {
                    return int.MaxValue;
                }

                detour += (now - walks[i].Cost) * walks[i].Walkers;
            }
        }
        finally
        {
            _trialHome = null;
            _trialWalls = null;
            StandingChanged();
            _trialBumps++;
        }

        return (detour + (TravelCostField.BaseTileCost / 2)) / TravelCostField.BaseTileCost;
    }

    internal bool SomethingStandsAt(GridPos position)
    {
        // ⭐ THE INDEX, SINCE D383 — one answer for placement, the cost field and the leg planner.
        // This walked households, workplaces, libraries, the hall and the stores doing
        // `Footprint.Covers` per ask (D321's own comment warned about two rules for "is this tile
        // free?"); the index is those same shapes, rebuilt when one of them changes.
        // ⭐ AND A BRIDGE'S ENDS AND DECK (D546): not an obstacle to a walker, but nothing else may be
        // built, sited or placed on them — a house on an abutment would close the crossing it stands on.
        return StandsOn(position) || BridgeLandsOn(position);
    }

    // ⭐ D56's PLACE-NAMING IS DELETED HERE, AND IT IS THE RIGHT KIND OF DELETION.
    // `NamePlaces`, `Bearing`, `Further` and `TilesApart` gave the generated forage sites and
    // tree stands distinct names — *"the south-western thicket"* — because a bearing has
    // eight values and the valley had eight places, so two of them shared a phrase and the
    // game could not say which it meant.
    //
    // **Both halves of that problem are gone.** The generated places retired in this slice,
    // and the player-placed buildings that replaced them are numbered (D124), which solves
    // the same collision in the one way that survives the player renaming them later.
    //
    // A hundred and fifty lines removed, and the argument they were written for is recorded
    // in D56 and D124 rather than in code nothing calls.

    /// <summary>
    /// What the tile at <paramref name="at"/> does for somebody standing on it in
    /// winter (D45).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A reader, not a flag</b> — the same discipline as D47's vacancy check. The
    /// answer is computed from the world every time it is asked, so there is nothing to
    /// hash, nothing that can be set and not cleared, and no way for it to drift out of
    /// step with where the buildings actually are. This project's recurring bug is code
    /// reading state from where it used to live.
    /// </para>
    /// <para>
    /// Homes are asked first and win, because a home is the only thing that can hold a
    /// fire. A hut, a market and a warehouse have roofs but no hearth; a berry patch and a
    /// tree stand have neither, which is what makes foraging and logging <em>outdoor
    /// work</em> — the asymmetry clothing later removes (D19/D39).
    /// </para>
    /// </remarks>
    public Shelter ShelterAt(GridPos at)
    {
        // A family with no house shelters nobody, anywhere — including themselves. That
        // is the whole tension of the founding (D70): until somebody raises a roof there
        // is no Shelter.Roof and no Shelter.Fire in the valley, so open ground is the
        // only state there is and winter is counted in days.
        //
        // ⚠️ THIS WAS A COMPONENT-WISE COMPARE, WHICH IS THE SAME DEFECT IN A DIFFERENT
        // SPELLING (D326) — grepping for `Position ==` would never have found it, and a
        // villager standing on the far end of a long building was out in the weather. It goes
        // through the shared finder now (D328) rather than through a fourth copy of the loop.
        if (HouseholdAt(at) is Household household)
        {
            // A house that has fallen in shelters nobody (`building-condition.md §4.5`, D555).
            if (household.HomeClosed)
            {
                return Shelter.Outdoors;
            }

            // An empty house has nobody to keep the fire in, whatever is on its shelf.
            return LivingMembersOf(household) > 0 && household.Stockpile.Firewood > 0
                ? Shelter.Fire
                : Shelter.Roof;
        }

        if (StoreAt(at) is not null)
        {
            return Shelter.Roof;
        }

        // ⛔ TWO COLLECTIONS ARE DELIBERATELY NOT ASKED, AND THE OMISSION IS RECORDED RATHER THAN
        // QUIETLY FIXED (D328). A library and a town hall have roofs, and standing in one ought to
        // count — but `ShelterAt` feeds the cold model, so adding them is a **behaviour** change
        // that would move goldens inside a commit whose whole claim is that none moved. *Measured
        // first, taken separately, or not at all — but not smuggled into a refactor.*
        if (WorkplaceCovering(at) is Workplace workplace)
        {
            // ⭐ A WARM SCHOOL (Joe, D764: "Warm, burns firewood"; `school-and-education.md §12.6`): a roof, and a fire while
            // a teacher is seated and its pile holds wood — the home's own test, one building over. D757 found it open
            // ground, and the teacher standing in the weather all winter.
            // ⭐ AND A WARM TAVERN (W3, `tavern.md §5.4b`: "warm inside, like the school") — the school's stove, one building
            // over: a fire while its keeper is seated and its pile holds wood, a roof otherwise.
            // ⭐ AND A WARM INFIRMARY (W6 piece 3, `health.md §7.4`): the sick lie ten days there in winter — the tavern's stove.
            if ((workplace.Kind is JobKind.Teacher or JobKind.TavernKeeper || IsAnInfirmary(workplace)) && !workplace.IsSite)
            {
                return workplace.WorkerIds.Count > 0 && workplace.Store.Firewood > 0 ? Shelter.Fire : Shelter.Roof;
            }

            if (IsUnderCover(workplace.Kind))
            {
                return Shelter.Roof;
            }
        }

        return Shelter.Outdoors;
    }

    /// <summary>Whether working at this kind of place puts a roof over you.</summary>
    /// <remarks>
    /// A woodcutter's hut and a market stall are buildings; a berry patch and a tree
    /// stand are weather. A building site is roofless by definition — it is the roof
    /// that is missing — which is a small cruelty that happens to be true, and it makes
    /// raising a granary in February a real cost rather than a free winter job.
    /// </remarks>
    private static bool IsUnderCover(JobKind kind) =>
        kind is JobKind.Woodcutter or JobKind.Marketer;

    /// <summary>Look up a villager by id, or null if there is no such person.</summary>
    public Villager? FindVillager(int id)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].Id == id)
            {
                return Villagers[i];
            }
        }

        return null;
    }

    /// <summary>The household a villager belongs to.</summary>
    public Household HouseholdOf(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);

        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].Id == villager.HouseholdId)
            {
                return Households[i];
            }
        }

        throw new InvalidOperationException(
            $"Villager {villager.Id} ({villager.Name}) belongs to household {villager.HouseholdId}, which does not exist.");
    }

    /// <summary>Living members of a household.</summary>
    public int LivingMembersOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);

        int count = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive && villager.HouseholdId == household.Id)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Food a household aims to have stored before it stops foraging and rests.
    /// </summary>
    /// <remarks>
    /// Scales with the number of mouths. A fixed target was tuned for Phase 0's
    /// single villager, and left a four-person household permanently one bad season
    /// from empty — perpetually foraging, never building a surplus, and therefore
    /// never having children. A household stores enough for <em>everyone in it</em>.
    /// </remarks>
    /// <remarks>
    /// ⭐ <b>CLAMPED BY THE HOUSE SINCE D399.</b> A larder has walls (<see cref="LarderCapacity"/>)
    /// and the hearth's share is reserved first, so a family bigger than their house can hold
    /// keeps less of a winter at home and walks to the granary more often — which is the house
    /// tiers' hook (D206) and a sentence the card can say. ⛔ Without the clamp the top-up loop
    /// (`BehaviorSystem.StillShort`) would chase a number the larder can never reach.
    /// </remarks>
    public int TargetFoodFor(Household household)
    {
        // ⭐ W8 (call 11): a larder that has taken a burnt-out family in feeds them too.
        int wanted = Config.StockpileTarget * Math.Max(1, LivingMembersOf(household) + LodgersAt(household));
        // The family's own house's walls and its own hearth's share (D719): a cottage keeps more food at home.
        int walls = LarderCapacityOf(household.HasHome ? household.HomeKind : BuildingKind.Home);
        int room = walls == int.MaxValue
            ? int.MaxValue
            : walls - FirewoodWantedFor(household);

        return wanted < room ? wanted : room;
    }

    /// <summary>
    /// Food the village wants in the granary — a winter's store for everyone.
    /// </summary>
    /// <remarks>
    /// <b>This is what makes a village store mean anything.</b> A forager who stops
    /// the moment their own larder is full produces no surplus, so the granary stays
    /// empty, so a household with nobody foraging has nothing to fetch and starves
    /// beside neighbours who are resting. That is what happened the first time this
    /// ran: the founding woodcutters starved in year one while the other house sat on
    /// three hundred food and its foragers put their feet up.
    /// <para>
    /// So there are two reasons to keep working: my family is short, or the village
    /// is. The second one is the entire argument for having a granary.
    /// </para>
    /// <para>
    /// <b>Deliberately unbounded, and that is what makes it a ceiling.</b> It is the
    /// birth gate's question — <em>could this village feed another mouth through a
    /// winter?</em> — so it has to keep asking for a winter's store for everyone alive,
    /// even once that is more than the granary could physically hold. When it exceeds
    /// what the building holds, the gate shuts and the village stops growing at the
    /// size its buildings support (<see cref="VillageEconomy.PopulationCeiling"/>).
    /// </para>
    /// <para>
    /// <b>Do not use it to decide whether anyone should go out and work.</b> That is a
    /// different question and it lives in <see cref="FoodTheVillageHasRoomFor"/>.
    /// Answering both with this one number killed the village outright: above the
    /// ceiling the target is unreachable by construction, so "does the village want
    /// more food?" was permanently yes, every hand stayed on the berry patches
    /// forever, nobody was ever spared for the woodcutter's hut, and a settlement of
    /// thirty froze to extinction in its twelfth decade with a full granary and a
    /// woodpile it never split. Two questions, one field — the same mistake D21 is a
    /// record of.
    /// </para>
    /// </remarks>
    public int TargetFoodForTheGranary() => Config.StockpileTarget * Population;

    /// <summary>What every living household's larder would hold if it were full (D399).</summary>
    /// <remarks>
    /// The households' own targets, summed — clamped by the house (<see cref="TargetFoodFor"/>),
    /// so a village of small houses produces for less. ⛔ Not a second demand on the same food:
    /// it is the part of the village's need that ends up in cupboards rather than on shelves, and
    /// it is counted here because <see cref="FoodTheVillageHolds"/> deliberately does not count it.
    /// </remarks>
    /// <summary>How much more food every living household's larder would take (D399).</summary>
    public int LarderRoomForFood()
    {
        int total = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            if (LivingMembersOf(Households[i]) > 0 && !IsTakenIn(Households[i]))
            {
                int room = TargetFoodFor(Households[i]) - FoodIn(Households[i].Stockpile);
                if (room > 0)
                {
                    total += room;
                }
            }
        }

        return total;
    }

    public int FoodTheLardersWant()
    {
        int total = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            if (LivingMembersOf(Households[i]) > 0)
            {
                total += TargetFoodFor(Households[i]);
            }
        }

        return total;
    }

    /// <summary>
    /// Food worth gathering for the village store — the target, or what will fit,
    /// whichever is less.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The work question, as against the birth question above. <b>A village cannot want
    /// more food than it has somewhere to put</b>, and a forager standing at a full
    /// store should go and do something else — which is exactly the pressure capacity
    /// was added to create (spec §4: "a full warehouse means a producer has somewhere to
    /// stop").
    /// </para>
    /// <para>
    /// <b>Asked by capability, not by kind, and this was the fifth site of D76's bug.</b>
    /// It used to read <see cref="GranaryCapacity"/> — granaries only — while the amount
    /// it was compared against, <see cref="FoodInGranaries"/>, counts every store that
    /// takes food. <b>One comparison, two different questions</b>, and the cold start is
    /// the world where they part company: a village with a pile and a cart and no granary
    /// scored zero room, so <em>"does the village want more food?"</em> answered <b>no,
    /// forever</b>. Measured on Joe's opening before the fix: the village-wide reason to
    /// work fired on <b>0.0%</b> of gatherable ticks, against 99.9% once asked this way,
    /// while a pile stood beside them with room for eleven hundred.
    /// </para>
    /// <para>
    /// <b>What that cost is the whole of D81.</b> With no village-wide reason to work,
    /// the only reason left is a household's own larder — so the family whose larder
    /// filled first rested for a century while their neighbours did the work, which is
    /// precisely the failure <see cref="TargetFoodForTheGranary"/>'s own remarks predict
    /// two methods above: <em>"the founding woodcutters starved in year one while the
    /// other house sat on three hundred food and its foragers put their feet up."</em>
    /// </para>
    /// <para>
    /// <b>Room, not raw capacity.</b> A pile packed with logs genuinely has nowhere to
    /// stack berries — <see cref="Stockpile.Capacity"/> is total across every kind of
    /// goods — so this asks what the village could <em>end up</em> holding: the food
    /// already stored, plus the space left beside it.
    /// </para>
    /// <para>
    /// <b>The birth gate is deliberately untouched.</b> <see cref="GranaryCapacity"/>
    /// still answers by kind, because <em>how big may this village get?</em> is answered
    /// per granary on purpose (D33, D39) — "build another one" is the intended reply, and
    /// widening it here would have moved the population ceiling while fixing a labour bug.
    /// Two questions, two readers.
    /// </para>
    /// </remarks>
    public int FoodTheVillageHasRoomFor()
    {
        // ⛔ D409: THERE IS NO FOOD TOTAL TO SET ANY MORE. The paragraphs below are D216's history;
        // D216's rule itself — *the player's number is what the producer works toward* — now lives
        // per good, in `WantsMoreOf`. This method answers the village's derived need.
        //
        // ⭐⭐ (D216, HISTORY) THE PLAYER'S NUMBER IF THEY HAVE GIVEN ONE, THE DERIVED TARGET IF NOT.
        //
        // **This read the derived target ONLY, so a food limit was invisible to the one person
        // who would produce toward it.** Joe, playing: *"if there are trees marked for harvest,
        // foragers will gather trees even though the food limit is not yet met [set to 2000]."*
        // Measured on his shape of village: **a limit of 2000 and no limit at all produced
        // byte-identical behaviour** — 959 forager ticks gathering and 871 clearing in both arms.
        // A control that changes nothing is D212's stone box, on the good the whole economy is
        // derived from.
        //
        // **This is exactly D62's *derived floor, player ceiling*** — and the floor half is
        // unaffected, because `TargetFoodForTheGranary` is what the BIRTH gate reads
        // (`HouseholdSystem`) and that deliberately stays derived (D153). The player's number
        // governs *work*; the derived number governs *children*. Two questions, two readers.
        //
        // ⚠️ A limit BELOW the derived floor is obeyed rather than argued with, which is D62's
        // own rule — `SetStockLimit` already warns at the moment it is set, because *a game that
        // refuses the player's number is arguing with them, and one that obeys it silently has
        // killed them without saying so.*
        // ⭐⭐ THE SHELVES AND THE CUPBOARDS, SINCE D399 — and leaving the cupboards out was what
        // made the household reason load-bearing without anybody noticing. `TargetFoodForTheGranary`
        // is *"a winter per head on the shelves"*, and it is also the bar the birth gate reads
        // (D153). While a forager also went out for their own larder, that second reason produced
        // the surplus that carried a village over the bar. Take it away (Joe, D399: *"only because
        // the village wants food"*) and the village produces exactly to a target that IS the bar,
        // eats it, and never crosses: measured at **93 alive → 1 over twelve seeds**, every village
        // stuck at its four founders for fifty years with produced ≈ eaten to within a meal.
        //
        // ⭐ So the village produces for what the village needs: the shelves' target **plus what
        // the households' cupboards hold**, because a larder is deliberately outside the number
        // the rules read (Joe's rule, D394: *"storage, in transit to storage and in markets"*) and
        // food that goes home is still food somebody had to bring in. ⛔ The player's limit still
        // caps the lot — it is a ceiling over everything, which is D62.
        // ⛔ NO LONGER THE PLAYER'S NUMBER (D409): there is no food total to set. Each food's own
        // row stops its own trade; what the village needs stays derived.
        int wanted = TargetFoodForTheGranary() + FoodTheLardersWant();

        // Across every store the village can actually put food in (D76, D79) — the
        // granaries it has built, the pile the player dropped on day one, and the cart
        // they arrived in.
        //
        // ⛔ STILL CAPPED BY ROOM, and that is not a hedge: *a village cannot want more food
        // than it has somewhere to put* (D33, D76). Asking for 2000 with granaries for 900 is a
        // request for granaries, and the forager who stops now says so out loud rather than
        // wandering off to fell a tree — see `BehaviorSystem`'s note where this is read.
        // ⭐⭐ AND A CUPBOARD IS SOMEWHERE TO PUT FOOD (D399). The room cap is D33/D76's rule —
        // *a village cannot want more food than it has somewhere to put* — and it reads the
        // SHELVES only. Measured when the household reason went: the shelves' room is choked by
        // logs and firewood most of the year (a mixed store keeps only half its room for food,
        // D361), so the village said it wanted no more food on **83 % of ticks while holding 119
        // of 616** — and with nobody foraging for their own cupboard any more, that was the
        // village. Larders are deliberately outside the number the rules read (D394) and they are
        // still a place a load can go, so the room they have left counts as room.
        int capacity = FoodInGranaries() + RoomLeftForFood() + LarderRoomForFood();
        return wanted < capacity ? wanted : capacity;
    }

    /// <summary>
    /// ⭐⭐ Whether the trade that brings in this food should go out for more — <b>D216's rule, one
    /// good at a time</b> (D409).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>With the player's limit on this good set, it is his number</b>: the trade works toward it
    /// and stops at it, whatever the other foods hold — D216's *"a limit of 2000 and no limit at all
    /// produced byte-identical behaviour"* is the reason the number is an ambition as well as a
    /// ceiling. <b>With none, it is the village's derived need</b>, <see cref="TheVillageWantsMoreFood"/>,
    /// unchanged — which keeps every village with no limits byte-identical.
    /// </para>
    /// <para>
    /// ⛔ <b>And never past the room there is</b> (D33, D76): a village cannot want food it has
    /// nowhere to put, limit or no limit.
    /// </para>
    /// </remarks>
    public bool WantsMoreOf(Goods food)
    {
        if (StockLimits.For(food) is not int limit)
        {
            return TheVillageWantsMoreFood();
        }

        return HeldAgainstItsLimit(food) < limit
            && RoomLeftForFood() + LarderRoomForFood() > 0;
    }

    /// <summary>Why the trade that brings in this food is not going out, or null while it is (D409).</summary>
    public string? WhyTheVillageWantsNoMoreOf(Goods food)
    {
        if (WantsMoreOf(food))
        {
            return null;
        }

        if (StockLimits.For(food) is int limit && HeldAgainstItsLimit(food) >= limit)
        {
            return $"you asked the village to keep {limit} {GoodsCatalog.NameOf(food)} and it has {HeldAgainstItsLimit(food)} stored";
        }

        return WhyTheVillageWantsNoMoreFood()
            ?? $"every store that takes food is full — {FoodInGranaries()} in the stores, and nowhere to put more";
    }

    /// <summary>
    /// ⭐ Whether a trade whose first good's row is met is kept working for its second (D708, D1004) — the hunter's hides: the
    /// first row set and met, the row's <c>also_limited_by</c> set and not met, and a store with room for the second good.
    /// </summary>
    /// <remarks>
    /// Joe, 2026-11-07: <i>"if meat limit is met, keep hunters there for leather. when leather and meat limits are met they
    /// can idle."</i> ⭐ And 2026-11-30 (D1004): <i>"they should still hunt for leather and discard the meat if the leather cap isn't reached"</i> — <b>no cap</b>: D714's
    /// <i>twice the meat row</i> is gone, because the meat of such a hunt no longer comes home (<see cref="LeaveACarcass"/>),
    /// so it cannot swell the lodge. The room asked is the hide's, for the same reason. Read by the hunter's plan, the kill
    /// and the quota, so the seat, the walk and the carcass agree.
    /// </remarks>
    public bool KeptWorkingForItsSecondGood(JobKind kind) =>
        JobsCatalog.LimitedBy(kind) is Goods first
        && LimitIsMet(first)
        && JobsCatalog.AlsoLimitedBy(kind) is Goods second
        && StockLimits.For(second) is int limit
        && HeldAgainstItsLimit(second) < limit
        && SomewhereToPut(second);

    /// <summary>
    /// ⭐ The lodge's card (D1004, call 8 — Joe's lodge card never said why the leather stopped): while its first row is met,
    /// whether its hands hunt on for the hides and leave the meat, or wait with both rows met — null otherwise, and for a
    /// trade with no second good.
    /// </summary>
    public string? SecondGoodCardNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (JobsCatalog.LimitedBy(workplace.Kind) is not Goods first || JobsCatalog.AlsoLimitedBy(workplace.Kind) is not Goods second
            || !LimitIsMet(first) || StockLimits.For(first) is not int firstLimit || StockLimits.For(second) is not int secondLimit)
        {
            return null;
        }

        string hands = JobsCatalog.PluralOf(workplace.Kind);
        if (KeptWorkingForItsSecondGood(workplace.Kind))
        {
            return $"The village has its {firstLimit.Grouped()} {GoodsCatalog.NameOf(first)} — the {hands} {JobsCatalog.DoingOf(workplace.Kind)} on "
                + $"for the {secondLimit.Grouped()} {GoodsCatalog.NameOf(second)} it asked for ({HeldAgainstItsLimit(second).Grouped()} held), "
                + $"and leave the {GoodsCatalog.NameOf(first)} in the woods.";
        }

        return HeldAgainstItsLimit(second) >= secondLimit
            ? $"The village has its {GoodsCatalog.NameOf(first)} and its {GoodsCatalog.NameOf(second)} — the {hands} wait."
            : null;
    }

    /// <summary>
    /// What a hunter out for the hides says (D708): <i>"the village has its 2,500 meat, but only 120 of the 200 leather it
    /// asked for — hunting for the hides"</i>.
    /// </summary>
    public string SecondGoodNote(JobKind kind)
    {
        Goods first = JobsCatalog.LimitedBy(kind) ?? throw new InvalidOperationException($"{JobsCatalog.NameOf(kind)} names no limited_by");
        Goods second = JobsCatalog.AlsoLimitedBy(kind) ?? throw new InvalidOperationException($"{JobsCatalog.NameOf(kind)} names no also_limited_by");
        string firstHeld = StockLimits.For(first) is int firstLimit ? firstLimit.Grouped() : HeldAgainstItsLimit(first).Grouped();
        int secondLimit = StockLimits.For(second) ?? 0;
        return $"the village has its {firstHeld} {GoodsCatalog.NameOf(first)}, but only {HeldAgainstItsLimit(second).Grouped()} of the "
            + $"{secondLimit.Grouped()} {GoodsCatalog.NameOf(second)} it asked for — {JobsCatalog.DoingOf(kind)} for the {GoodsCatalog.NameOf(second)}";
    }

    /// <summary>
    /// Why the village has stopped wanting food, or null while it still does.
    /// </summary>
    /// <remarks>
    /// <b>For the sentence, not the decision</b> (METHODOLOGY §4, D216). A forager who falls
    /// through to clearing painted ground looks exactly like a forager who has decided timber
    /// matters more than food — which is what Joe read off the screen — and the two have
    /// completely different answers: *raise the limit* against *build a granary*.
    /// </remarks>
    public string? WhyTheVillageWantsNoMoreFood()
    {
        int holds = FoodTheVillageHolds();
        if (TheVillageWantsMoreFood())
        {
            return null;
        }

        // ⭐ THE NUMBER SAYS WHERE IT IS (D394). Joe read *"it has 3092"* on a farm's card beside a
        // bar saying 245 and asked where the food was: the difference was a lodge nobody had
        // carried out. A quoted total that is more than the shelves names the huts.
        if (holds >= TargetFoodForTheGranary() && RoomLeftForFood() > 0)
        {
            return $"the village has the {TargetFoodForTheGranary()} food it needs — {holds} held{WhereTheFoodIs()}";
        }

        return $"every store that takes food is full — {FoodInGranaries()} in the stores, and nowhere to put more";
    }

    /// <summary>The clause after a quoted total: where it is, when any of it is off the shelves.</summary>
    private string WhereTheFoodIs()
    {
        int huts = FoodWaitingInHuts();
        return huts > 0
            ? $" — {FoodInGranaries()} on the shelves and {huts} still in the huts"
            : string.Empty;
    }

    /// <summary>
    /// Whether anybody should go out for food — <b>two questions, each asked of the right
    /// number</b> (D362).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>ONE COMPARISON WAS ASKING BOTH, AND IT STARVED A FISHER BESIDE AN EMPTY GRANARY.</b>
    /// *"Is there enough?"* is asked of everything the village holds, buffers included (D161 — a
    /// farm's buffer is the village's food). *"Is there ROOM?"* is a question about the stores'
    /// shelves, and only what is ON the shelves can fill them — but it was asked of the same
    /// number, so a fishing hut holding 560 fish beside a granary emptied to nothing read as
    /// *"every store that takes food is full — 632 held, and nowhere to put more"*, and the fisher
    /// stood down. Joe's village did the same one building over: a lodge of meat counted against
    /// the food limit, every producer stood down, and the granaries drained to zero.
    /// </para>
    /// <para>
    /// So: the village wants more food while it holds less than it wants (the player's number, or
    /// the derived target) AND its stores have room to put any. Buffers count toward the first and
    /// never toward the second.
    /// </para>
    /// </remarks>
    public bool TheVillageWantsMoreFood()
    {
        // ⭐⭐ THE SHELVES AND THE CUPBOARDS (D399), and leaving the cupboards out is what made
        // the household reason load-bearing without anybody noticing. `TargetFoodForTheGranary`
        // is a winter per head on the shelves — and it is also the bar the birth gate reads
        // (D153). While a forager ALSO went out for their own larder, that second reason produced
        // the surplus that carried a village over the bar; with it gone (Joe, D399) the village
        // produced exactly to a target that IS the bar, ate it, and never crossed — **93 alive
        // → 1 over twelve fixture seeds**, every village stuck at its four founders.
        //
        // ⛔ AND *SOMEWHERE TO PUT IT* INCLUDES A CUPBOARD. The room test is D33/D76's rule — a
        // village cannot want more food than it has somewhere to put — and it read the SHELVES
        // alone, whose room is choked by logs and firewood most of the year (a mixed store keeps
        // half its room for food, D361). Measured: the village said it wanted no more food on
        // **83 % of ticks while holding 119 of 616**. A larder is deliberately outside the number
        // the rules read (D394) and is still a place a load can go.
        // ⛔ NO LONGER THE PLAYER'S NUMBER (D409): there is no food total to set. Each food's own
        // row stops its own trade; what the village needs stays derived.
        int wanted = TargetFoodForTheGranary() + FoodTheLardersWant();
        // ⚠️ THE LEFT SIDE IS WHAT THE RULES READ — the shelves and the huts, never the cupboards
        // (D394, Joe's rule). Counting larders on both sides let a village fill its cupboards and
        // stop with half-empty shelves, and the birth gate reads the shelves (D153): measured, it
        // recovered the collapse only from 1 alive to 17 of a 93 baseline. The village produces
        // until the SHELVES hold what the shelves and the cupboards both want.
        return FoodTheVillageHolds() < wanted
            && RoomLeftForFood() + LarderRoomForFood() > 0;
    }

    /// <summary>Free space across every STORAGE building that would take food (D370: the market is a counter, and its room is not somewhere a producer can put a catch).</summary>
    private int RoomLeftForFood()
    {
        int room = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].IsStorage && AcceptsFood(StoreBuildings[i]))
            {
                room += StoreBuildings[i].Store.FreeSpace;
            }
        }

        return room;
    }

    /// <summary>
    /// Whether the works' cart is sleeping at this villager's door (`handcart.md §13.2b`, D700): they hold it, they are
    /// resting, and they stand where they rest. The card's sentence and the map's chip read this one copy; the sim itself
    /// asks nothing of it — a resting holder is two flags it already keeps.
    /// </summary>
    public bool TheWorksCartSleepsWith(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.CartForTheWorks
            && villager.PushingACart
            && villager.State == VillagerState.Resting
            && villager.Tile == RestingPlaceOf(villager);
    }

    /// <summary>
    /// Where a villager <b>lives</b> — their house, or the cart.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Every villager must always have somewhere to be</b>, or the founding is a crash
    /// rather than a hardship (`specs/cold-start.md §8`). Until a family has a roof, that
    /// somewhere is the cart they arrived with: it is where the food is, which keeps D10's
    /// promise that a meal is takeable where you stand, and it puts the founders in one place
    /// so the player can see them.
    /// </para>
    /// <para>
    /// <b>It is emphatically not shelter.</b> <see cref="ShelterAt"/> knows nothing about the
    /// cart, so standing at it is standing outdoors, and the cold counts accordingly. The two
    /// questions — <em>where do I go?</em> and <em>what does this tile cost me?</em> — are
    /// kept apart on purpose; conflating them is how a cart quietly becomes a hearth.
    /// </para>
    /// <para>
    /// <b>⛔ NOT WHERE THEY STOP — THAT IS <see cref="RestingPlaceOf"/>, AND THE TWO ARE DIFFERENT
    /// QUESTIONS (D511).</b> A farmhand stops at the steading through the working year and still
    /// lives here. <c>LabourAllocator</c> costs a job from this one (D15's nearest home wins): read
    /// from where they stop, a farmhand's cost to their own farm would be zero and no reshuffle
    /// would ever move them. One name for two questions is D148's finding.
    /// </para>
    /// </remarks>
    public GridPos HomePlaceOf(Villager villager) => HomePoint(villager).ToTile();

    /// <summary>
    /// The same place as a <see cref="Point"/> — the doorstep itself, the cart itself — so a
    /// villager going home stands ON it (gridless slice 3, D354).
    /// </summary>
    /// <summary>Their house; else the cart, else the founding site — no roof.</summary>
    public Point HomePoint(Villager villager)
    {
        // ⭐ W8 (call 11): a family burnt out of its house sleeps at the door of the household that took it in.
        Household household = HouseKeptBy(villager);
        return household.HomePosition
            ?? TheCart?.Position
            ?? Point.CentreOf(Map.FoundingSite);
    }

    /// <summary>
    /// Where a villager stops when there is nothing to do <b>right now</b> — home, except a
    /// farmhand in the working year, who stops at the steading (D511).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ DERIVED FROM <see cref="RestingPoint"/>, NEVER ANSWERED SEPARATELY.</b> <c>GoHome</c>
    /// walks to the Point and checks arrival against this tile; if the two ever disagreed a villager
    /// would walk to one and be told they had not reached the other — D385's flicker, or somebody
    /// who never gets in. One rule, one answer.
    /// </para>
    /// <para>
    /// <b>It changes where they stop, never whether.</b> Eating, warmth and every trade and chore
    /// are asked before anybody comes here to rest.
    /// </para>
    /// </remarks>
    public GridPos RestingPlaceOf(Villager villager) => RestingPoint(villager).ToTile();

    /// <summary>The same place as a <see cref="Point"/>, which is what a walk stands ON (D354).</summary>
    public Point RestingPoint(Villager villager) =>
        // ⭐ A bed at an infirmary is where a fevered person lies (W6 piece 3, `health.md §7.3`) — and where the sick are visited.
        InfirmaryBedOf(villager) is Workplace bed ? bed.Position
        : RestsAtTheSteading(villager, out Workplace? farm) ? farm!.Position : HomePoint(villager);

    /// <summary>
    /// Whether this villager stops at their farm rather than at home just now (D511,
    /// `specs/work-from-the-steading.md §3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A farmhand with ground to work, outside winter.</b> Somebody who can work, holds a job at a
    /// standing farm, and that farm has painted ground — a farm with none has nothing to stay out
    /// for, and its panel already tells the player to paint some.
    /// </para>
    /// <para>
    /// <b>⛔ WINTER SENDS EVERYBODY HOME, AND THAT IS WHAT KEEPS IT SAFE.</b> The steading has no
    /// hearth and <see cref="ShelterAt"/> knows nothing of it, so a farmhand staying out in winter
    /// would be standing in the cold D45 built to kill people. The cold only counts in winter
    /// (`HearthSystem.IsHeatingSeason`), so staying out in the other three seasons adds no way to die.
    /// </para>
    /// <para>
    /// Derived, so nothing is stored, hashed or saved: it is a fact about the villager's job, the
    /// farm's ground and the calendar, all of which already are.
    /// </para>
    /// </remarks>
    public bool RestsAtTheSteading(Villager villager) => RestsAtTheSteading(villager, out _);

    private bool RestsAtTheSteading(Villager villager, out Workplace? steading)
    {
        ArgumentNullException.ThrowIfNull(villager);
        steading = null;

        if (Clock.IsWinter || !villager.CanWork || !villager.HasJob)
        {
            return false;
        }

        Workplace? farm = FindWorkplace(villager.WorkplaceId);
        if (farm is null || farm.IsSite || farm.Kind != JobKind.Farmer || Zones.WorkGroundTiles(farm.Id) == 0)
        {
            return false;
        }

        steading = farm;
        return true;
    }

    /// <summary>
    /// A sown tile of this farm's own field for a summer farmhand to tend, or null when there is
    /// none they can walk to (D511, `specs/work-from-the-steading.md §5`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The forager's rule, one trade over</b> (<see cref="AGatheringTileFor"/>, D384): the
    /// candidates are the farm's sown tiles in the zone's own order, and the one taken is picked by
    /// a hash of the villager and the tick, so a farmhand moves about the field rather than standing
    /// on one row. ⛔ <b>Never an <c>Rng</c> draw</b>: tending is a look, and a look must not
    /// reshuffle every seed's history. A tile nobody can walk to is passed over for the next.
    /// </para>
    /// <para>
    /// Asked once a tend, over the farm's own ground only — the size of a field, not of the valley.
    /// </para>
    /// </remarks>
    public GridPos? ATendingTileFor(Workplace farm, Villager villager)
    {
        ArgumentNullException.ThrowIfNull(farm);
        ArgumentNullException.ThrowIfNull(villager);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        int sown = 0;
        for (int i = 0; i < owned.Count; i++)
        {
            if (Map.TerrainAt(Zones.PositionOf(owned[i])) == Terrain.Sown)
            {
                sown++;
            }
        }

        if (sown == 0)
        {
            return null;
        }

        uint mix = unchecked(((uint)villager.Id * 2654435761u) ^ ((uint)Tick * 2246822519u));
        mix ^= mix >> 15;
        mix = unchecked(mix * 2654435761u);
        mix ^= mix >> 13;
        int first = (int)(mix % (uint)sown);

        // The `first`-th sown tile, then onward in the zone's order round to the start, until one
        // can be walked to from the steading.
        for (int step = 0; step < sown; step++)
        {
            int wanted = (first + step) % sown;
            for (int i = 0, seen = 0; i < owned.Count; i++)
            {
                GridPos at = Zones.PositionOf(owned[i]);
                if (Map.TerrainAt(at) != Terrain.Sown)
                {
                    continue;
                }

                if (seen++ == wanted)
                {
                    if (TravelCost.CanReach(farm.Tile, at))
                    {
                        return at;
                    }

                    break;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Where "the village" is, for anything that needs one point to measure from.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first household that has actually got a roof — <b>not merely the first
    /// household</b>. At the founding they all exist and none of them are anywhere yet
    /// (D70), and <em>"where is the village?"</em> then has exactly one honest answer: where
    /// they landed.
    /// </para>
    /// <para>
    /// <b>One method because two callers wanted it</b> — reachability in
    /// <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> and the placement ring the map draws. They had the same
    /// three lines each, which is the shape D57 spent a session deleting: a rule written
    /// twice is a rule that gets corrected once.
    /// </para>
    /// </remarks>
    public GridPos FirstHomeOrFoundingSite()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HomeTile is GridPos standing)
            {
                return standing;
            }
        }

        return Map.FoundingSite;
    }

    /// <summary>
    /// Put down the wagon the founders arrived in — the only building of the cold start.
    /// </summary>
    /// <remarks>
    /// <b>It is what keeps D30 true through the founding:</b> goods live in buildings, and a
    /// valley with nothing raised would otherwise have nowhere for the supplies to be. What
    /// it holds is content and lives in config, because it is the difficulty dial for the
    /// opening (<c>specs/cold-start.md §7.2</c>) — the exposure rates are not, and must not
    /// be reached for instead (D53).
    /// </remarks>
    private void RaiseTheCart(SimConfig config, GridPos origin)
    {
        var cart = new StoreBuilding
        {
            Catalog = GoodsCatalog,

            // 1 at the founding, as it always was; a cart raised again for a re-founding (D567) takes the next free id.
            Id = StoreBuildings.Count == 0 ? 1 : NextStoreId(),
            Kind = StoreKind.Cart,
            Name = "the cart",
            Position = Point.CentreOf(origin),
            Store = new Stockpile(GoodsCatalog.Count) { Capacity = config.CartCapacity },
        };

        StandingChanged();
        StoreBuildings.Add(cart);
        // ⭐ And the founders' remedy chest (W6, `health.md §7.11`, D990) — packed once the founders exist (`FoundVillage`).
        // Food first, then the tools they carried — the order capacity binds in, stated
        // rather than implied by an argument list (Stockpile.Receive). Received rather than
        // added: the founders did not make any of it here.
        //
        // NO TIMBER, and it is a wagon that will not take any (D90 step 4). What the cart
        // holds is what you arrived in: your food and your tools.
        cart.Store.Receive(Goods.Produce, config.CartFood);
        cart.Store.Receive(Goods.Tools, config.CartTools);

        // ⛔ AND NOTHING ELSE (Joe, D215). Stone was added here for one commit and taken out
        // again: *"there should already be stone on the map for the user to ask the laborers to
        // harvest."* There is — four seams on a fourteen-tile ring — see `SimConfig`'s note where
        // `cart_stone` used to be for the misread unit that put it here.
    }


    /// <summary>The wagon the founders arrived in, while it still stands (D64).</summary>
    public StoreBuilding? TheCart
    {
        get
        {
            for (int i = 0; i < StoreBuildings.Count; i++)
            {
                if (StoreBuildings[i].Kind == StoreKind.Cart)
                {
                    return StoreBuildings[i];
                }
            }

            return null;
        }
    }

    /// <summary>Living villagers. Convenience for narration and the UI.</summary>
    public int Population
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                if (Villagers[i].Alive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    // ---------------------------------------------------------------
    //  Single-founder shorthand
    // ---------------------------------------------------------------
    // Phase 0 is not a special mode — it is the 1 household x 1 adult case. These
    // accessors let the Phase 0 tests keep saying what they mean without pretending
    // the world still holds one villager.

    /// <summary>The first villager. Meaningful when the village has exactly one.</summary>
    public Villager Villager => Villagers[0];

    /// <summary>The first household's store.</summary>
    public Stockpile Stockpile => Households[0].Stockpile;

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md`, D507)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ THE HASH IS NOT THE SAVE. `StateHash` is a fingerprint and was always allowed to skip what never
    // changes the future — and some of what it skips DOES (§5.2): a half-built site, last spring's path
    // prices, the next workplace id, the narration latches a loaded village would otherwise say twice.
    // So this is every field of the village, and `SaveLoadTests`' field guard holds it to that: a field
    // in no list fails, by name, the day it is added.
    //
    // ⛔ Not saved, and why (each is in the field guard's list): the catalogues and the config (rebuilt
    // from today's data, §4); every D335 index (`_onTheGround`, the `_standing*` arrays, the free-ground
    // sweep, the plot memo) and every generation counter, rebuilt on the first ask; `_trialWalls` /
    // `_trialHome`, which exist only inside one site-chooser call; `AlwaysSweepTheWholeValley`, a test's knob.

    /// <summary>The whole village, as the JSON a save holds under <c>"world"</c> (§6).</summary>
    internal JsonObject CaptureTheVillage()
    {
        static JsonArray All<T>(IEnumerable<T> items, Func<T, JsonNode> save)
        {
            var array = new JsonArray();
            foreach (T item in items)
            {
                array.Add(save(item));
            }

            return array;
        }

        var knowledge = new JsonArray();
        for (int i = 0; i < KnowledgeStates.Length; i++)
        {
            knowledge.Add(new JsonObject
            {
                ["state"] = SaveWriter.Enum(KnowledgeStates[i]),
                ["last_knower"] = LastKnowerIds[i],
            });
        }

        // Each food the village has ever produced, as [good, amount] in id order — the keys it holds, no more.
        var foodOf = new JsonArray();
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (_foodEverProducedOf.TryGetValue((Goods)id, out int amount))
            {
                foodOf.Add(SaveWriter.Ints(new[] { id, amount }));
            }
        }

        var atRisk = new List<(int Villager, int Skill)>(_saidKnowledgeIsAtRisk);
        atRisk.Sort();
        var waiting = new List<int>(_saidSiteIsWaiting);
        waiting.Sort();

        return new JsonObject
        {
            ["seed"] = SaveWriter.Hex(Seed),
            ["tick"] = SaveWriter.Hex(Tick),
            ["rng"] = new JsonObject { ["state"] = SaveWriter.Hex(Rng.State), ["inc"] = SaveWriter.Hex(Rng.Inc) },
            ["map"] = Map.ToSave(),
            ["paths"] = Paths.ToSave(),
            ["travel_cost"] = TravelCost.ToSave(),
            ["zones"] = Zones.ToSave(),
            ["stock_limits"] = StockLimits.ToSave(),
            ["job_limits"] = JobLimits.ToSave(),
            ["shares_out_work"] = VillageSharesOutWork,
            ["villagers"] = All(Villagers, v => v.ToSave()),
            ["households"] = All(Households, h => h.ToSave()),
            ["workplaces"] = All(Workplaces, w => w.ToSave()),
            ["stores"] = All(StoreBuildings, s => s.ToSave()),
            ["libraries"] = All(Libraries, l => l.ToSave()),
            ["town_hall"] = TownHall?.ToSave(),
            ["wells"] = All(Wells, w => w.ToSave()),
            ["bridges"] = All(Bridges, b => b.ToSave()),
            ["ground_stacks"] = All(GroundStacks, g => g.ToSave()),
            ["carcasses"] = Carcasses.Count > 0 ? All(Carcasses, c => c.ToSave()) : null,
            ["carcasses_left_this_season"] = CarcassesLeftThisSeason > 0 ? CarcassesLeftThisSeason : null,
            ["harvests_ripened"] = HarvestsRipened > 0 ? HarvestsRipened : null,
            ["next_dry_year"] = NextDryYear > 0 ? NextDryYear : null,
            ["dry_year_told_for"] = DryYearToldFor > 0 ? DryYearToldFor : null,
            ["withered_tiles"] = WitheredTiles.Count > 0 ? All(WitheredTiles, t => (JsonNode)new JsonArray(t.X, t.Y)) : null,
            ["next_blight_year"] = NextBlightYear > 0 ? NextBlightYear : null,
            ["blight_told_for"] = BlightToldFor > 0 ? BlightToldFor : null,
            ["blight_crop"] = BlightCrop > 0 ? BlightCrop : null,
            ["blighted_tiles"] = BlightedTiles.Count > 0 ? All(BlightedTiles, t => (JsonNode)new JsonArray(t.X, t.Y)) : null,
            ["fire_done_for"] = FireDoneFor > 0 ? FireDoneFor : null,
            ["fire_marks"] = FireMarks.Count > 0
                ? All(FireMarks, m => (JsonNode)new JsonArray(m.Site.X, m.Site.Y, (long)m.AtTick, m.Scorched))
                : null,
            ["taken_in"] = TakenIn.Count > 0 ? All(TakenIn.ToList(), t => (JsonNode)new JsonArray(t.Key, t.Value)) : null,
            ["buildings_waiting"] = All(_waitingOnTheGround, p => new JsonObject
            {
                ["at"] = SaveWriter.Point(p.Position),
                ["kind"] = SaveWriter.Enum(p.Kind),
                ["facing"] = SaveWriter.Angle(p.Facing),
            }),
            ["moments"] = All(Moments, m => m.ToSave()),
            ["knowledge"] = knowledge,
            ["first_granary_tick"] = SaveWriter.Hex(FirstGranaryTick),
            ["first_illness_tick"] = FirstIllnessTick is ulong ill ? SaveWriter.Hex(ill) : null,
            ["first_outbreak_tick"] = FirstOutbreakTick is ulong outbreak ? SaveWriter.Hex(outbreak) : null,
            ["first_fever_tick"] = FirstFeverTick is ulong fever ? SaveWriter.Hex(fever) : null,
            ["founders_healer"] = FoundersHealerId != 0 ? FoundersHealerId : null,
            ["food_produced_this_year"] = FoodProducedThisYear,
            ["food_produced_last_year"] = FoodProducedLastYear,
            ["food_ledger_years"] = FoodLedgerYears,
            ["food_eaten_this_year"] = FoodEatenThisYear,
            ["food_eaten_last_year"] = FoodEatenLastYear,
            ["food_ever_produced"] = FoodEverProduced,
            ["food_ever_brought_in"] = FoodEverBroughtIn,
            ["food_ever_produced_of"] = foodOf,
            ["food_ever_eaten"] = FoodEverEaten,
            ["a_free_library_is_owed"] = AFreeLibraryIsOwed,
            ["a_free_smithy_is_owed"] = AFreeSmithyIsOwed,
            ["great_library_learned"] = GreatLibraryLearned ? true : null,
            ["a_free_great_library_is_owed"] = AFreeGreatLibraryIsOwed ? true : null,
            ["burials_from"] = SaveWriter.Hex(BurialsFromTick),
            ["a_free_cemetery_is_owed"] = AFreeCemeteryIsOwed,
            ["a_first_path_has_worn"] = AFirstPathHasWorn,
            ["a_town_hall_is_owed"] = ATownHallIsOwed,
            ["said_the_founders_are_gone"] = SaidTheFoundersAreGone,
            ["said_they_can_write"] = SaidTheyCanWrite,
            ["shown_the_tech_tree"] = ShownTheTechTree,
            ["needs_more_residential_land"] = NeedsMoreResidentialLand,
            ["work_is_going_undone"] = WorkIsGoingUndone,
            ["work_seen_undone_once"] = WorkSeenUndoneOnce,
            ["said_there_is_nowhere_for"] = SaveWriter.Bools(_saidThereIsNowhereFor),
            ["said_knowledge_is_at_risk"] = All(atRisk, said => SaveWriter.Ints(new[] { said.Villager, said.Skill })),
            ["said_site_is_waiting"] = SaveWriter.Ints(waiting),
            ["next_workplace_id"] = _nextWorkplaceId,
            ["buildings_named"] = SaveWriter.Ints(_buildingsNamed),
            ["logs_ever_felled"] = LogsEverFelled,
            ["logs_ever_split"] = LogsEverSplit,
            ["stone_ever_dug"] = StoneEverDug,
            ["iron_ever_dug"] = IronEverDug,
            ["tools_ever_forged"] = ToolsEverForged,
            ["iron_tools_ever_forged"] = IronToolsEverForged,
            ["wheat_ever_reaped"] = WheatEverReaped,
            ["leather_ever_held"] = LeatherEverHeld,
            ["wool_ever_held"] = WoolEverHeld != 0 ? WoolEverHeld : null,
            ["coats_ever_sewn"] = CoatsEverSewn,
            ["handcarts_ever_made"] = HandcartsEverMade,
            ["workshop_learned"] = WorkshopLearned,

            // The long walk (W14) — each only when set, so a save of a village before it reads as one from before it existed.
            ["market_stall_learned"] = MarketStallLearned ? true : null,
            ["households_that_walked_far"] = HouseholdsThatWalkedFar > 0 ? HouseholdsThatWalkedFar : null,

            // Only when learned (W7), so a save of a village before it reads as one from before barley existed.
            ["barley_learned"] = BarleyLearned ? true : null,
            ["school_learned"] = SchoolLearned,
            ["schools_are_full"] = SchoolsAreFull,
            ["cottage_learned"] = CottageLearned,
            ["manor_learned"] = ManorLearned,
            ["homes_built_as"] = SaveWriter.Enum(HomesBuiltAs),

            // Only when off (D723) — so a save without it, every format-13 save before piece 5, reads the rebuilds on.
            ["rebuilds_older_homes"] = RebuildsOlderHomes ? null : false,
            ["bridge_crossings"] = BridgeCrossings,
            ["flour_ever_ground"] = FlourEverGround,
            ["bread_ever_baked"] = BreadEverBaked,
            ["tools_ever_taken"] = ToolsEverTaken,
            ["work_actions_begun"] = SaveWriter.Ints(WorkActionsBegun),
            ["bands_ever_knocked"] = BandsEverKnocked,
            ["crop_stands_until_day"] = CropStandsUntilDay,
            ["next_knock_year"] = NextKnockYear,
            ["refoundings"] = Refoundings,
            ["nomads_enabled"] = NomadsEnabled,
            ["letters_enabled"] = LettersEnabled ? null : false,
            ["region_awake_since"] = SaveWriter.Hex(RegionAwakeSince),
            ["trade_keep"] = TradeKeep.ToSave(),
            ["trade_buy"] = TradeBuy.ToSave(),
            ["boat"] = Boat is TradeBoat boat
                ? new JsonObject
                {
                    ["neighbour"] = boat.NeighbourId,
                    ["appears_at"] = SaveWriter.Hex(boat.AppearsAtTick),
                    ["docks_at"] = SaveWriter.Hex(boat.DocksAtTick),
                    ["leaves_at"] = SaveWriter.Hex(boat.LeavesAtTick),
                    ["head_left_aboard"] = boat.HeadLeftAboard is int[] aboard ? new JsonArray(aboard.Select(h => (JsonNode)h).ToArray()) : null,
                    ["goods_left_aboard"] = boat.GoodsLeftAboard is int[] goodsAboard ? new JsonArray(goodsAboard.Select(n => (JsonNode)n).ToArray()) : null,
                }
                : null,
            ["boats_ever_came"] = BoatsEverCame,
            ["trade_buy_head"] = TradeBuyHead,
            ["trade_buy_heads_after_cattle"] = TheOrdersAfterCattle(),
            ["neighbours"] = new JsonArray(NeighbourStocks
                .Select(n => (JsonNode)new JsonObject
                {
                    ["held"] = SaveWriter.Ints(n.Held),
                    ["animals"] = n.Animals,

                    // W10: the herds after cattle, always — its absence is how a load knows a save from before sheep.
                    ["herds"] = SaveWriter.Ints(n.Herds),
                })
                .ToArray()),
        };
    }

    /// <summary>
    /// The village a save holds, built whole on today's config (§4) — or a <see cref="SaveFormatException"/>
    /// and no world at all (§7: never half-loaded).
    /// </summary>
    internal static SimWorld Restore(SimConfig config, JsonObject village, ISimLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(village);
        config.Validate();

        var goods = new GoodsCatalog(config.GoodsCatalog);
        var save = new SaveReader(village, "world", goods.Count);
        var world = new SimWorld(config, logger ?? NullSimLogger.Instance, save.ULong("seed"), save);
        world.Log(LogLevel.Info, "sim", $"Village loaded from a save at tick {world.Tick} (seed={world.Seed}).");
        return world;
    }

    /// <summary>Everything but the map, the wear's wiring and the catalogues — those are the constructor's.</summary>
    private void ReadTheVillage(SaveReader save)
    {
        Tick = save.ULong("tick");
        SaveReader rng = save.Object("rng");
        Rng = DeterministicRandom.FromState(rng.ULong("state"), rng.ULong("inc"));

        Paths.ReadSave(save.Object("paths"));
        TravelCost.ReadSave(save.Object("travel_cost"));
        Zones.ReadSave(save.Object("zones"));
        StockLimits.ReadSave(save, "stock_limits");
        JobLimits.ReadSave(save.Object("job_limits"));
        VillageSharesOutWork = save.Bool("shares_out_work");

        foreach (SaveReader villager in save.Objects("villagers"))
        {
            Villagers.Add(Villager.FromSave(villager));
        }

        foreach (SaveReader household in save.Objects("households"))
        {
            Households.Add(Household.FromSave(household, Config.WaterJar));
        }

        foreach (SaveReader workplace in save.Objects("workplaces"))
        {
            Workplaces.Add(Workplace.FromSave(workplace));
        }

        // ⭐ A batch hand's words are derived from their trade's row (W1, D792) and put back here, after the workplaces —
        // the workshop's product names them. Never saved.
        foreach (Villager villager in Villagers)
        {
            if (villager.BatchTrade is JobKind trade && Batches.For(trade) is not null)
            {
                SetBatchOf(villager, trade);
            }
        }

        foreach (SaveReader store in save.Objects("stores"))
        {
            StoreBuildings.Add(KnowItsGoods(StoreBuilding.FromSave(store, GoodsCatalog)));
        }

        foreach (SaveReader library in save.Objects("libraries"))
        {
            Libraries.Add(Library.FromSave(library));
        }

        TownHall = save.NullableObject("town_hall") is SaveReader hall ? TownHall.FromSave(hall) : null;
        foreach (SaveReader well in save.Objects("wells"))
        {
            Wells.Add(Well.FromSave(well));
        }


        // ⭐ The deck index is derived from these and rebuilt on the next ask (D546) — never saved.
        foreach (SaveReader bridge in save.Objects("bridges"))
        {
            Bridges.Add(Bridge.FromSave(bridge));
        }

        // ⭐ The heaps' per-good totals are an index (D335) and are summed once here, never saved.
        foreach (SaveReader heap in save.Objects("ground_stacks"))
        {
            GroundStack stack = GroundStack.FromSave(heap);
            GroundStacks.Add(stack);
            _onTheGround[(int)stack.Goods] += stack.Amount;
        }

        // D1004: optional keys — a save from before has no carcass, and a format bump would refuse every save Joe has.
        if (save.HasValue("carcasses"))
        {
            foreach (SaveReader carcass in save.Objects("carcasses"))
            {
                Carcasses.Add(Carcass.FromSave(carcass));
            }
        }

        CarcassesLeftThisSeason = save.HasValue("carcasses_left_this_season") ? save.Int("carcasses_left_this_season") : 0;

        // W8 (D1011): optional keys, as the carcass's — a save from before has no drought, and its gate counts from the load.
        HarvestsRipened = save.HasValue("harvests_ripened") ? save.Int("harvests_ripened") : 0;
        NextDryYear = save.HasValue("next_dry_year") ? save.Int("next_dry_year") : 0;
        DryYearToldFor = save.HasValue("dry_year_told_for") ? save.Int("dry_year_told_for") : 0;
        if (save.HasValue("withered_tiles"))
        {
            foreach (JsonNode? pair in save.Array("withered_tiles"))
            {
                WitheredTiles.Add(new GridPos((int)pair![0]!, (int)pair[1]!));
            }
        }

        // W8 piece 2 (D1017): blight's, optional the same way — a save from before has none, and its gate opens from the load.
        NextBlightYear = save.HasValue("next_blight_year") ? save.Int("next_blight_year") : 0;
        BlightToldFor = save.HasValue("blight_told_for") ? save.Int("blight_told_for") : 0;
        BlightCrop = save.HasValue("blight_crop") ? save.Int("blight_crop") : 0;
        if (save.HasValue("blighted_tiles"))
        {
            foreach (JsonNode? pair in save.Array("blighted_tiles"))
            {
                BlightedTiles.Add(new GridPos((int)pair![0]!, (int)pair[1]!));
            }
        }

        // W8 piece 2, build B (D1021): fire's, optional the same way — a save from before has none.
        FireDoneFor = save.HasValue("fire_done_for") ? save.Int("fire_done_for") : 0;
        if (save.HasValue("fire_marks"))
        {
            foreach (JsonNode? mark in save.Array("fire_marks"))
            {
                FireMarks.Add(new FireMark(new GridPos((int)mark![0]!, (int)mark[1]!), (ulong)(long)mark[2]!, (bool)mark[3]!));
            }
        }

        if (save.HasValue("taken_in"))
        {
            foreach (JsonNode? pair in save.Array("taken_in"))
            {
                TakenIn[(int)pair![0]!] = (int)pair[1]!;
            }
        }

        foreach (SaveReader pending in save.Objects("buildings_waiting"))
        {
            _waitingOnTheGround.Add(new PendingBuilding(
                pending.Point("at"), pending.Enum<BuildingKind>("kind"), pending.Angle("facing")));
        }

        foreach (SaveReader moment in save.Objects("moments"))
        {
            Moments.Add(Moment.FromSave(moment));
        }

        // ⭐ Techniques are appended, never reordered (the row's id is its place), so a save from before one was added opens
        // with the newcomers unknown, as a new village has them (D933: W5 appended seven inside format 13, and until this every
        // save Joe had was refused). One that knows MORE than this data was written by data this game does not have.
        List<SaveReader> knowledge = save.Objects("knowledge").ToList();
        if (knowledge.Count > KnowledgeStates.Length)
        {
            throw new SaveDataException("a different list of techniques",
                $"{save.Path}.knowledge: {knowledge.Count} techniques where this game's data has {KnowledgeStates.Length}.");
        }

        for (int i = 0; i < knowledge.Count; i++)
        {
            KnowledgeStates[i] = knowledge[i].Enum<KnowledgeState>("state");
            LastKnowerIds[i] = knowledge[i].Int("last_knower");
        }

        FirstGranaryTick = save.ULong("first_granary_tick");
        FirstIllnessTick = save.HasValue("first_illness_tick") ? save.ULong("first_illness_tick") : null;
        FirstOutbreakTick = save.HasValue("first_outbreak_tick") ? save.ULong("first_outbreak_tick") : null;
        FirstFeverTick = save.HasValue("first_fever_tick") ? save.ULong("first_fever_tick") : null;

        // ⭐ A save from before D990 with a fever on its record has had its first fever (`health.md §7.11b`): past the gate, and shown.
        if (!save.HasValue("first_fever_tick") && Villagers.Exists(v => v.FeverYear > 0))
        {
            FirstFeverTick = Tick;
        }
        FoundersHealerId = save.HasValue("founders_healer") ? save.Int("founders_healer") : 0;
        FoodProducedThisYear = save.Int("food_produced_this_year");
        FoodProducedLastYear = save.Int("food_produced_last_year");
        FoodLedgerYears = save.Int("food_ledger_years");
        FoodEatenThisYear = save.Int("food_eaten_this_year");
        FoodEatenLastYear = save.Int("food_eaten_last_year");
        FoodEverProduced = save.Int("food_ever_produced");
        FoodEverBroughtIn = save.HasValue("food_ever_brought_in") ? save.Int("food_ever_brought_in") : 0;
        foreach ((int Good, int Amount) food in save.Pairs("food_ever_produced_of"))
        {
            if (food.Good < 0 || food.Good >= GoodsCatalog.Count)
            {
                throw new SaveDataException($"good {food.Good}", $"{save.Path}.food_ever_produced_of: good {food.Good}, which this game's data no longer has.");
            }

            _foodEverProducedOf[(Goods)food.Good] = food.Amount;
        }

        FoodEverEaten = save.Int("food_ever_eaten");
        AFreeLibraryIsOwed = save.Bool("a_free_library_is_owed");
        AFreeSmithyIsOwed = save.Bool("a_free_smithy_is_owed");
        GreatLibraryLearned = save.HasValue("great_library_learned") && save.Bool("great_library_learned");
        AFreeGreatLibraryIsOwed = save.HasValue("a_free_great_library_is_owed") && save.Bool("a_free_great_library_is_owed");
        // W4 (D905): a save from before has no mark, and every death in it is before its own tick — those dead are gone.
        BurialsFromTick = save.HasValue("burials_from") ? save.ULong("burials_from") : Tick;

        // An older save with dead in it is learned on load and owed the small one, with no moment (call 10, D906 — Joe: *"unlock
        // on load as recommended"*). It can hold no cemetery: there were none.
        RebuildTheDeathsEver();
        AFreeCemeteryIsOwed = save.HasValue("a_free_cemetery_is_owed") ? save.Bool("a_free_cemetery_is_owed") : DeathsEver > 0;
        AFirstPathHasWorn = save.Bool("a_first_path_has_worn");
        ATownHallIsOwed = save.Bool("a_town_hall_is_owed");
        SaidTheFoundersAreGone = save.Bool("said_the_founders_are_gone");
        SaidTheyCanWrite = save.Bool("said_they_can_write");
        ShownTheTechTree = save.Bool("shown_the_tech_tree");
        NeedsMoreResidentialLand = save.Bool("needs_more_residential_land");
        WorkIsGoingUndone = save.Bool("work_is_going_undone");
        WorkSeenUndoneOnce = save.Bool("work_seen_undone_once");
        save.GoodsBoolsInto("said_there_is_nowhere_for", _saidThereIsNowhereFor);
        foreach ((int Villager, int Skill) said in save.Pairs("said_knowledge_is_at_risk"))
        {
            _saidKnowledgeIsAtRisk.Add(said);
        }

        foreach (int site in save.Ints("said_site_is_waiting"))
        {
            _saidSiteIsWaiting.Add(site);
        }

        _nextWorkplaceId = save.Int("next_workplace_id");
        List<int> named = save.Ints("buildings_named");

        // ⭐ FEWER IS A SAVE FROM BEFORE A KIND WAS APPENDED (D598) — `BuildingKind` is appended to and never renumbered,
        // so the kinds it lacks are the newest, and nothing of theirs was ever named: their counters start at none. The
        // pasture fence (25) arrived inside format 8, and Joe's saves from that morning must still open. ⛔ More is a
        // save from data that had a kind this data has lost — still refused.
        if (named.Count > _buildingsNamed.Length)
        {
            throw new SaveDataException("a different list of buildings", $"{save.Path}.buildings_named: {named.Count} kinds of building where this game's data has {_buildingsNamed.Length}.");
        }

        named.CopyTo(_buildingsNamed);
        LogsEverFelled = save.Int("logs_ever_felled");
        LogsEverSplit = save.Int("logs_ever_split");
        StoneEverDug = save.Int("stone_ever_dug");
        IronEverDug = save.Int("iron_ever_dug");
        ToolsEverForged = save.Int("tools_ever_forged");
        IronToolsEverForged = save.Int("iron_tools_ever_forged");
        WheatEverReaped = save.Int("wheat_ever_reaped");
        LeatherEverHeld = save.Int("leather_ever_held");
        WoolEverHeld = save.HasValue("wool_ever_held") ? save.Int("wool_ever_held") : 0;
        CoatsEverSewn = save.Int("coats_ever_sewn");
        HandcartsEverMade = save.Int("handcarts_ever_made");
        WorkshopLearned = save.Bool("workshop_learned");
        MarketStallLearned = save.HasValue("market_stall_learned") && save.Bool("market_stall_learned");
        HouseholdsThatWalkedFar = save.HasValue("households_that_walked_far") ? save.Int("households_that_walked_far") : 0;
        BarleyLearned = save.HasValue("barley_learned") && save.Bool("barley_learned");

        // ⚠️ A save from before the school (D754) has no key, and may already have a library standing: the latch is the
        // library's, so it is set here from what stands rather than read as false (the knob-lowered load's shape, §4.1a).
        SchoolLearned = (save.HasValue("school_learned") && save.Bool("school_learned")) || save.Array("libraries").Count > 0;
        SchoolsAreFull = save.HasValue("schools_are_full") && save.Bool("schools_are_full");
        CottageLearned = save.Bool("cottage_learned");
        ManorLearned = save.Bool("manor_learned");
        HomesBuiltAs = save.Enum<BuildingKind>("homes_built_as");
        RebuildsOlderHomes = !save.HasValue("rebuilds_older_homes") || save.Bool("rebuilds_older_homes");
        BridgeCrossings = save.Int("bridge_crossings");
        FlourEverGround = save.Int("flour_ever_ground");
        BreadEverBaked = save.Int("bread_ever_baked");
        ToolsEverTaken = save.Int("tools_ever_taken");
        WorkActionsBegun = save.Ints("work_actions_begun").ToArray();
        BandsEverKnocked = save.Int("bands_ever_knocked");
        CropStandsUntilDay = save.Has("crop_stands_until_day") ? save.Int("crop_stands_until_day") : 0; // W5; older saves 0
        NextKnockYear = save.Int("next_knock_year");
        Refoundings = save.HasValue("refoundings") ? save.Int("refoundings") : 0;
        NomadsEnabled = save.Bool("nomads_enabled");
        LettersEnabled = !save.HasValue("letters_enabled") || save.Bool("letters_enabled");
        RegionAwakeSince = save.ULong("region_awake_since");

        // Trade and the herd (D590, format 8).
        TradeKeep.ReadSave(save, "trade_keep");
        TradeBuy.ReadSave(save, "trade_buy");
        if (save.NullableObject("boat") is SaveReader boat)
        {
            Boat = new TradeBoat
            {
                NeighbourId = boat.Int("neighbour"),
                AppearsAtTick = boat.ULong("appears_at"),
                DocksAtTick = boat.ULong("docks_at"),
                LeavesAtTick = boat.ULong("leaves_at"),
                HeadLeftAboard = boat.HasValue("head_left_aboard") ? boat.Ints("head_left_aboard").ToArray() : null,
                GoodsLeftAboard = boat.HasValue("goods_left_aboard") ? boat.Ints("goods_left_aboard").ToArray() : null,
            };
        }

        BoatsEverCame = save.Int("boats_ever_came");
        TradeBuyHead = save.NullableInt("trade_buy_head");
        ReadTheOrdersAfterCattle(save);
        List<SaveReader> neighbours = save.Objects("neighbours").ToList();
        if (neighbours.Count != NeighbourStocks.Count)
        {
            throw new SaveFormatException(
                $"The save knows {neighbours.Count} neighbours and today's data has {NeighbourStocks.Count}.");
        }

        for (int i = 0; i < neighbours.Count; i++)
        {
            // ⭐ A save from before a good was added (D827) holds fewer: those read, and the new good keeps what a fresh
            // neighbour holds of it (the lowlands' barley). More than the data's goods is a good gone, and refused.
            List<int> held = neighbours[i].Ints("held");
            if (held.Count > NeighbourStocks[i].Held.Length)
            {
                throw new SaveFormatException(
                    $"Neighbour {i} in the save holds {held.Count} goods and today's data has {NeighbourStocks[i].Held.Length}.");
            }

            held.CopyTo(NeighbourStocks[i].Held);
            NeighbourStocks[i].Animals = neighbours[i].Int("animals");

            // ⭐ W10: a save from before sheep holds none of the herds after cattle. Where the region is awake each neighbour
            // keeps them at its size — the hills have always kept their flock — so his old villages can ask for sheep at once.
            NeighbourStock stock = NeighbourStocks[i];
            List<int> herds = neighbours[i].HasValue("herds") ? neighbours[i].Ints("herds") : new List<int>();
            if (herds.Count > stock.Herds.Length)
            {
                throw new SaveFormatException(
                    $"Neighbour {i} in the save keeps {herds.Count} kinds of herd after cattle and today's data has {stock.Herds.Length}.");
            }

            for (int kind = 1; kind <= stock.Herds.Length; kind++)
            {
                stock.SetHeadOf(kind, kind - 1 < herds.Count
                    ? herds[kind - 1]
                    : neighbours[i].HasValue("herds") || RegionAwakeSince == 0UL ? 0 : Config.Neighbours[i].HeadMadeOf(kind));
            }
        }

        // The bridges came in after anything that might have asked: the deck index is rebuilt on the next ask.
        _bridgeIndexBuiltAt = -1;

        // ⭐ The pastures' fences (D598): their locks, and the walls of those that stand — derived from the barns' facts.
        RebuildThePastureFences();

        // W4: who lies unburied, who lies where, and who is being carried — derived from the villagers, read above.
        RebuildTheUnburied();
        RebuildTheGraves();
    }

    /// <summary>
    /// Create a world.
    /// </summary>
    /// <param name="config">Validated tunables.</param>
    /// <param name="logger">Where entries go. Defaults to discarding them.</param>
    /// <param name="seedOverride">
    /// Overrides <see cref="SimConfig.Seed"/>. Exists for tests and for
    /// "new game with a different seed" — the config file stays untouched.
    /// </param>
    public static SimWorld Create(SimConfig config, ISimLogger? logger = null, ulong? seedOverride = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.Validate();

        ulong seed = seedOverride ?? config.Seed;
        var world = new SimWorld(config, logger ?? NullSimLogger.Instance, seed);

        world.Log(LogLevel.Debug, "sim", $"World created (seed={seed}).");

        // ⭐ THE FOUNDING LINE SAYS WHAT THE STORES HOLD (`hud.md §14` step 9, D882; A207): it read "no food stored" while the
        // cart held 1,200 food — a hard-coded sentence the strip's food figure now contradicts. "No food stored" only when
        // there is none.
        string held = world.WhatTheFoundingHolds(out bool food);
        string when = world.Clock.SeasonAndYear() + (food ? "." : ", no food stored.");
        world.Narrate(
            world.Villagers.Count == 1
                ? $"{world.Villager.Name} begins{held}. {when}"
                : $"{world.Villagers.Count} exiles arrive in {world.Households.Count} households{held}. {when}",
            LogCategory.Life);

        return world;
    }

    /// <summary>
    /// What the founding's stores hold, as the founding line says it — <i>" with a cart: 1,200 food and 20 stone tools"</i>
    /// (the food first, as <see cref="FoodTheVillageHolds"/> counts it, then every other good held in the catalogue's
    /// order), or nothing when the stores are empty.
    /// </summary>
    internal string WhatTheFoundingHolds(out bool food)
    {
        var items = new List<string>();
        int edible = FoodTheVillageHolds();
        food = edible > 0;
        if (food)
        {
            items.Add($"{edible.Grouped()} food");
        }

        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            int held = GoodsCatalog.Edible(goods) ? 0 : InStores(goods);
            if (held > 0)
            {
                items.Add($"{held.Grouped()} {GoodsCatalog.NameOf(goods)}");
            }
        }

        if (items.Count == 0)
        {
            return string.Empty;
        }

        string list = items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1];
        return (TheCart is not null ? " with a cart: " : " with stores of ") + list;
    }

    /// <summary>
    /// Write a line of the villager's story.
    /// </summary>
    /// <remarks>
    /// The life log is not a separate system — it is the <c>INFO</c>-level view of
    /// sim events (spec §7). Same sink, same tick-stamping, same ordering, so the
    /// story a player reads and the log an engineer debugs from are the same
    /// artifact. Keep the wording plain and past-tense; this is the legibility
    /// deliverable, and it should read like a life rather than a changelog.
    /// </remarks>
    /// <remarks>
    /// <b>⭐ The category is decided HERE, by the system that knows what happened</b> (Joe,
    /// 2026-08-27, on the village log needing colour and filters: <i>"deaths, important events in
    /// colors, general info in white. optimize noise to signal ratio."</i>). The alternative was
    /// the view matching words in the sentence — a second place that knows what a death looks
    /// like, wrong the first time somebody rephrases an epitaph.
    /// <para>
    /// <b>It defaults to <see cref="LogCategory.Ordinary"/> and most callers leave it there</b>,
    /// which is correct rather than lazy: most of what a village says is ordinary, and a category
    /// on everything is a taxonomy nobody filters by.
    /// </para>
    /// </remarks>
    public void Narrate(string text, LogCategory category = LogCategory.Ordinary) =>
        Log(LogLevel.Info, "life", text, category);

    /// <summary>
    /// Log an entry stamped with the current tick.
    /// </summary>
    /// <remarks>
    /// Routing all sim logging through here is what guarantees METHODOLOGY.md §4's
    /// tick-stamping requirement — there is no way to emit an unstamped entry.
    /// </remarks>
    public void Log(
        LogLevel level,
        string subsystem,
        string message,
        LogCategory category = LogCategory.Ordinary) =>
        Logger.Log(Tick, level, subsystem, message, category);

    /// <summary>
    /// Whether anything is listening at this level.
    /// </summary>
    /// <remarks>
    /// <b>Guard every DEBUG line with this.</b> The audit log is detailed enough that
    /// building its messages unconditionally would cost real time in the 300-year
    /// acceptance runs, where the sink discards them all — string interpolation happens
    /// before the sink ever gets a say. This is the check that makes rich logging free
    /// when nobody is reading it.
    /// </remarks>
    public bool Logs(LogLevel level) => level >= Logger.MinimumLevel;

    /// <summary>
    /// Record something a particular villager did, for the audit log.
    /// </summary>
    /// <remarks>
    /// Named and numbered, always in the same shape, so a run can be filtered down to
    /// one person's whole life with a text search. That is what turns a log into
    /// something you can answer questions with rather than something you scroll.
    /// </remarks>
    public void LogVillager(LogLevel level, Villager villager, string subsystem, string message)
    {
        if (!Logs(level))
        {
            return;
        }

        Log(level, subsystem, $"{villager.Name} #{villager.Id}: {message}");
    }
}

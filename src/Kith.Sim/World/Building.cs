using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>Ground a building must stand near (`must_be_near`, D540): this terrain within this many tiles.</summary>
public sealed record NearRule
{
    /// <summary>The ground — rock for a quarry, an iron seam for a mine.</summary>
    [JsonPropertyName("terrain")]
    public required Terrain Terrain { get; init; }

    /// <summary>How far, in tiles (`|dx| + |dy|`), measured from the building's tile.</summary>
    [JsonPropertyName("tiles")]
    public required int Tiles { get; init; }
}

/// <summary>
/// One building — <b>a row in a data file, not a value in an enum</b>
/// (`specs/buildings-catalog.md`).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ THE FIFTH AND LAST APPLICATION OF D168's STANDING DISCIPLINE</b>, after
/// <see cref="SkillRow"/>, the crop id, <see cref="GoodRow"/> and <see cref="JobRow"/>.
/// `content-inventory.md` finding 8 is why this one is the gating half: the game has <b>ten</b>
/// building kinds and `TECH-EXAMPLE.md` names <b>forty-five</b>, and every knowledge-gated row in
/// `buildings-plan.md §4` is a building that does not exist.
/// </para>
/// <para>
/// <b>⛔ NOTHING IN THE SIM MAY SWITCH ON A BUILDING BY NAME</b>, with the exemptions
/// `buildings-catalog.md §2.2` and `§2.3` name on the record: the <em>derived</em> capacities,
/// which are the survival floor and therefore <see cref="VillageEconomy"/>'s business (D16);
/// <c>SimWorld.Complete</c>'s home arm, which moves a family in and is reasoning rather than a
/// value; and <c>Demolish</c>'s cart, which is not a building at all.
/// </para>
/// <para>
/// <b>⚠️ <see cref="Id"/> is appended, NEVER renumbered</b> — the rule <see cref="GoodRow"/>,
/// <see cref="JobRow"/>, <see cref="SkillRow"/> and <see cref="Terrain"/> all carry.
/// <b><see cref="BuildingKind"/> is not hashed today</b> — checked rather than assumed: `StateHash`
/// mixes a workplace's id, staffing, workers, queue rank, mode and store, and a store building's id
/// and store, and never either one's kind. That is what makes the catalogue a provable no-op. The
/// rule stands anyway, because the day a build queue or a save is serialised, an id is what it
/// carries.
/// </para>
/// <para>
/// <b>⛔ AND THE ROW DELIBERATELY DOES NOT CARRY A TRADE.</b> The building↔trade relation lives on
/// <see cref="JobRow.WorksAt"/>, which shipped first (D218) and is already what
/// <c>SimWorld.KindOf</c> reads. A trade column here would be the second source of truth this
/// catalogue exists to delete — so <see cref="BuildingsCatalog.EmployedBy(BuildingKind)"/> indexes that one
/// relation backwards instead.
/// </para>
/// </remarks>
public sealed record BuildingRow
{
    /// <summary>The id this building is known by. Appended, never renumbered.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// What the village calls it — <em>"granary"</em>, <em>"warehouse"</em>.
    /// </summary>
    /// <remarks>
    /// <b>The label, not the identity.</b> <c>SimWorld.NameFor</c> numbers it — <em>"granary 2"</em>
    /// — except for a home, which is named by the family in it and never numbered.
    /// </remarks>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// What it does, in one plain sentence a player reads — the build card's last line (`specs/build-cards.md §3.1`, D971).
    /// Empty for none.
    /// </summary>
    /// <remarks>
    /// <b>Content, not state</b>: never hashed, never saved — the catalogue is neither. Beside <see cref="Name"/> because a
    /// modder adds a building through its row, and says what it does there. ⛔ A shipped sentence holds no number
    /// (<c>BuildCardTests</c>): a number in prose goes false the day the data changes, and the card's rules carry the numbers.
    /// </remarks>
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    /// <summary>What it costs, as goods and amounts. Empty for a building that is free.</summary>
    /// <remarks>
    /// <para>
    /// Zeros are dropped and the list is put in good order by <see cref="BuildingRecipe"/>, so a
    /// row may state a cost of zero without having to remember not to.
    /// </para>
    /// <para>
    /// <b>⚠️ The built-in ten are priced from the config keys they have always been priced from</b>
    /// — <c>logs_per_house</c>, <c>granary_logs</c>, <c>hut_stone</c> and the rest — rather than
    /// having those numbers restated here. That is deliberate and it is recorded in
    /// `buildings-catalog.md §3`: <c>logs_per_house</c> is <b>an economy anchor the recipe happens
    /// to spend</b>, read by the warehouse's capacity, the stockpile's capacity and the timber quota, so
    /// folding it into a row is a re-derivation rather than a move. <b>A modded row states its own
    /// cost inline</b>, which is the whole point.
    /// </para>
    /// </remarks>
    [JsonPropertyName("materials")]
    public IReadOnlyList<MaterialCost> Materials { get; init; } = Array.Empty<MaterialCost>();

    /// <summary>Ticks of work owed once the materials are on site.</summary>
    /// <remarks>
    /// <b>No materials and no work means free and instant</b>, and that is asked of the recipe
    /// rather than of the kind (D108) — <c>SimWorld.Mark</c> has tested
    /// <c>recipe.TotalMaterials == 0 &amp;&amp; recipe.WorkTicks == 0</c> since the builder's hut
    /// arrived. <b>No column is needed for it</b>, which is worth noticing: the one surface somebody
    /// might have added a <c>Free</c> bool for was made data three decisions ago by asking what that
    /// branch was actually testing.
    /// </remarks>
    [JsonPropertyName("work_ticks")]
    public int WorkTicks { get; init; }

    /// <summary>The store it becomes when it stands, or null for a building that stores nothing.</summary>
    /// <remarks>
    /// <b><see cref="StoreKind.Cart"/> is not among them and cannot be</b>: the cart is the wagon
    /// the founders arrive in, not a building the player may place.
    /// </remarks>
    [JsonPropertyName("stores")]
    public StoreKind? Stores { get; init; }

    /// <summary>
    /// Ground this building must <b>touch</b> to stand — null for anything that may go anywhere.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ A FOURTH KIND OF PLACEMENT RULE, AND THE FIRST POSITIVE ONE.</b> Every refusal in
    /// <c>SimWorld.CanBuildAt</c> until now was an <em>impossibility</em> — under water, occupied,
    /// off the map, no route — or a <em>warn-and-allow</em>. `building-placement.md §7` puts it
    /// plainly: *"hard refusals stay hard … because those are not judgement calls, they are
    /// impossibilities."* **"It must touch water" is neither**: the ground is perfectly good, it is
    /// simply not the ground this building is for.
    /// </para>
    /// <para>
    /// ⭐ <b>A ROW, NEVER A `kind == BuildingKind.FishingHut` CHECK.</b> That rule is hard-won:
    /// comparing by kind fired on a modder's building holding the same id, and <c>CanBuildAt</c>
    /// already carries the warning. **A modder's tide-mill is in this rule the day it states the
    /// column**, which is what makes the row real rather than decorative.
    /// </para>
    /// <para>
    /// ⚠️ <b>Touching is orthogonal, and it is NOT the same question as reachable</b> — see
    /// <c>CanBuildAt</c>, where D110/D111 is the recorded case of confusing the two.
    /// </para>
    /// </remarks>
    [JsonPropertyName("must_touch")]
    public Terrain? MustTouch { get; init; }

    /// <summary>
    /// Ground this building must stand <b>near</b> — within <see cref="NearRule.Tiles"/> of a tile of
    /// <see cref="NearRule.Terrain"/> the village can walk to. Null for anything that may go anywhere.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b><see cref="MustTouch"/>'s family, not a third reach</b> (D540, `specs/seam-reach.md`). A quarry or a mine
    /// stands within four tiles of its seam (Joe: *"same way fishing hut is for water"*), and the same number holds
    /// the faces it may paint. It says where the building may stand, as the fishery's touch does; it is not a ring
    /// the building works or competes over, which is what <see cref="HuntingRadius"/>'s remark warns a third field
    /// would be.
    /// </para>
    /// <para>
    /// A row, never a kind check: a modder's building is in the rule the day it states the column.
    /// </para>
    /// </remarks>
    [JsonPropertyName("must_be_near")]
    public NearRule? MustBeNear { get; init; }

    /// <summary>
    /// How much that store holds, or <b>null to let the economy derive it</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ A STATED CAPACITY IS DATA; A DERIVED ONE IS THE SURVIVAL FLOOR</b>
    /// (`buildings-catalog.md §2.2`). The granary is a box of a stated size (D219). The warehouse and the
    /// stockpile are <em>solved</em> — a horizon of households, their firewood, the logs to split
    /// it, the stone the first huts cost — and typing those numbers in would be the exact move D16
    /// exists to refuse.
    /// </para>
    /// <para>
    /// <b>⚠️ A modded building has no derivation to appeal to and must state a capacity</b>, which
    /// is the test of whether this exemption is honest: it covers what the game already solves for
    /// itself, never what a modder can reach. Enforced at load.
    /// </para>
    /// </remarks>
    [JsonPropertyName("store_capacity")]
    public int? StoreCapacity { get; init; }

    /// <summary>
    /// How many people work there, or <b>null to let the economy derive it</b> — see
    /// <see cref="StoreCapacity"/>, which the same rule governs.
    /// </summary>
    /// <remarks>
    /// Stated for the woodcutter's hut, the farmhouse and the market; derived for the gatherer's
    /// hut (its ring ÷ tiles per worker), the forester's hut (what the woodcutters can eat, plus a
    /// hand for building) and the builder's hut.
    /// </remarks>
    [JsonPropertyName("seats")]
    public int? Seats { get; init; }

    /// <summary>The ring it gathers in, in tiles. <b>Zero for a workplace with no ring.</b></summary>
    [JsonPropertyName("gathering_radius")]
    public int GatheringRadius { get; init; }

    /// <summary>
    /// How far it hunts, in tiles. <b>Zero for a building that does not hunt.</b>
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>A SECOND REACH, AND IT IS SEPARATE FROM <see cref="GatheringRadius"/> ON
    /// PURPOSE.</b> <c>SharersOf</c> asks <c>GatheringRadius &gt; 0</c> and deliberately never
    /// asks <c>JobKind</c>, so that *"a modder's building is in the rule the day it exists"*
    /// (D260). That is right for a gathering ring — and it means <b>any building given one
    /// immediately starts competing for TREES.</b> <b>Game is not wood.</b> A lodge sharing a
    /// <c>GatheringRadius</c> would halve a forager's yield by standing near them, and nothing
    /// anywhere would say so.
    /// </para>
    /// <para>
    /// ⚠️ <b>THE HONEST COST, RECORDED WHERE THE THIRD ONE WOULD BE ADDED:</b> there are now
    /// two fields meaning *"how far this building reaches"*, and <b>a third would be a smell
    /// rather than a feature</b>. If a fourth harvesting building ever appears, the right move
    /// is to give a ring <b>the resource it competes for</b> and collapse both fields into it.
    /// *That refactor is cheap today and expensive later; it is not taken now only because two
    /// is not yet a pattern.* See `specs/hunting.md §3`.
    /// </para>
    /// </remarks>
    [JsonPropertyName("hunting_radius")]
    public int HuntingRadius { get; init; }

    /// <summary>
    /// Its own buffer, in goods. <b>Zero for a workplace that hauls everything away.</b>
    /// </summary>
    /// <remarks>
    /// The farmhouse is the only building with one today (`crops-and-orchards.md §3.2a`): reaping
    /// is bursty and the granary is across the village, so the buffer underfoot fills first and the
    /// walk lengthens once it is full.
    /// </remarks>
    [JsonPropertyName("local_store_cap")]
    public int LocalStoreCap { get; init; }

    /// <summary>
    /// How many techniques it can hold records of. <b>Zero for a building that keeps none.</b>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ A HARD CAP, AND `tech-tree.md §7c` IS EMPHATIC ABOUT WHY.</b> One record per node, no
    /// bundling: <em>"a library of N shelves holds N techniques, and choosing which N is the whole
    /// point. To hold more, build more libraries."</em> **A soft decay was considered and refused**
    /// — *"what is worth preserving?"* is a better question than *"is this record still legible?"*
    /// </para>
    /// <para>
    /// <b>⛔ AND IT IS CARRYING MORE WEIGHT THAN IT WAS DESIGNED TO.</b> `tech-tree.md §11`'s guard
    /// against *"the library is mandatory"* rested on three costs — the scriptorium's opportunity
    /// cost, this cap, and tacit nodes. **D204 deleted the first** by making recording automatic at
    /// mastery. *So a full library refusing a record, and saying so, is load-bearing rather than
    /// polish.*
    /// </para>
    /// <para>
    /// <b>⚠️ Shelves belong to the BUILDING, not to the village</b>, which is what makes *"build a
    /// second library"* an answer and — later — what makes copying a record into a second one
    /// survive a fire (§7c). Fire is not in this phase; the shape it needs is.
    /// </para>
    /// </remarks>
    [JsonPropertyName("shelves")]
    public int Shelves { get; init; }

    /// <summary>
    /// Whether this library holds a shelf for every technique there is — <b>the great library</b> (W5, D922). Validated at
    /// load: its <see cref="Shelves"/> are at least the catalogue's techniques, so a modder adding one is told to raise them.
    /// It is its own gift, never the first library's.
    /// </summary>
    [JsonPropertyName("holds_every_technique")]
    public bool HoldsEveryTechnique { get; init; }

    /// <summary>
    /// ⭐ Graves (W4, `cemetery.md §5.2`) — above zero, the row is a cemetery: learned at the village's first death, its
    /// dead laid in numbered places one a tile, so the validator holds it to the extent's width × height. The row with the
    /// fewest is the first death's gift (Joe, D906: <i>"first free"</i>).
    /// </summary>
    [JsonPropertyName("graves")]
    public int Graves { get; init; }

    /// <summary>
    /// How many souls live in it. <b>Zero for a building nobody lives in.</b>
    /// </summary>
    /// <remarks>
    /// <b>⭐ THIS IS THE SEAM D153 RESERVED IN SO MANY WORDS</b> — <em>"a second arm, beside a
    /// `BuildingKind` appended to the enum"</em>, for Joe's <em>"eventually an unlock/tech that
    /// allows for larger homes/denser population."</em> The house-upgrade ladder `DESIGN.md §5`
    /// specifies — Wooden Cabin, Stone Cottage, Insulated Manor — is <b>three rows with three
    /// capacities and three recipes, and no new mechanism at all.</b>
    /// </remarks>
    [JsonPropertyName("house_capacity")]
    public int HouseCapacity { get; init; }

    /// <summary>
    /// Whether the village keeps its own records here — <b>the fifth reason a building may exist</b>
    /// (`specs/town-hall.md`, D252).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE VALIDATOR ASKED FOR THIS BEFORE THE TOWN HALL DID, EXACTLY AS IT DID FOR SHELVES.</b>
    /// <c>SimConfig.ValidateBuildings</c> refuses a row that <em>"stores nothing, employs nobody,
    /// houses nobody and keeps no records"</em> — and a town hall does none of those four. It holds
    /// no goods, employs nobody, houses nobody and shelves no techniques; <b>its entire output is
    /// information about the village itself</b>. That is a reason to exist and it needed a column
    /// saying so. <em>The guard catching the second building it was not written for is the best
    /// argument for having written it.</em>
    /// </para>
    /// <para>
    /// ⛔ <b>Not the same thing as <see cref="Shelves"/>.</b> A library stores <em>techniques</em>,
    /// which the sim reads and applies. A civic building stores <em>what happened</em>, which
    /// nothing in the sim reads and nothing may ever grant a bonus for (`tech-tree.md §7f.1`) —
    /// the day a collections entry confers something, this becomes the ratchet §11 exists to
    /// prevent.
    /// </para>
    /// </remarks>
    [JsonPropertyName("civic")]
    public bool Civic { get; init; }

    /// <summary>
    /// Whether the village may only ever have one of these standing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ D38, AND `building-placement.md` HAS LISTED THE TOWN HALL AS *THE* EXAMPLE OF A
    /// BUILD-ONCE BUILDING SINCE LONG BEFORE ONE EXISTED</b> — <em>"most buildings are
    /// multi-instance; a few (a town hall) are singletons."</em> The town hall is the first, so
    /// the refusal sentence is genuinely new machinery rather than an existing rule applied.
    /// </para>
    /// <para>
    /// <b>A separate column from <see cref="Civic"/> on purpose.</b> They happen to coincide on
    /// the one row that has either today, and they are different claims: <em>what it is for</em>
    /// and <em>how many of it there may be</em>. Collapsing them would make the next singleton
    /// — a cathedral, a trading post — inherit a records screen it has no use for, which is
    /// D108's mistake in a new place.
    /// </para>
    /// </remarks>
    [JsonPropertyName("singleton")]
    public bool Singleton { get; init; }

    /// <summary>
    /// Whether households walk here for water — <b>the sixth reason a building may exist</b> (D427,
    /// `specs/organic-housing.md §9.12`).
    /// </summary>
    /// <remarks>
    /// A well stores nothing, employs nobody, houses nobody, keeps no records and shelves nothing,
    /// and <c>SimConfig.ValidateBuildings</c> refused it for that, as it refused the library and the
    /// town hall before their columns existed. <b>Its output is people walking to it</b> — the lane
    /// their feet wear, and the neighbourhood that gathers round. A meaning, never a name: a
    /// modder's pump states <c>draws_water</c> and is a well to the sim.
    /// </remarks>
    [JsonPropertyName("draws_water")]
    public bool DrawsWater { get; init; }

    /// <summary>
    /// ⭐ Where the village gathers at midsummer, and its middle (W12, `specs/gifts.md §5.1`, D1114) — the fountain. Validated to
    /// draw water too: it is a well first. While one stands, <c>Home</c> centres on it and adults within
    /// <c>midsummer_reach_tiles</c> walk to it in the midsummer days. Its first one is a gift (the fountain's checklist).
    /// </summary>
    [JsonPropertyName("midsummer")]
    public bool Midsummer { get; init; }

    /// <summary>
    /// ⭐ A walkable border, in tiles (W12, D1116; Joe, from play: *"for midsummer, its a little weird that they center on the fountain. they should gather around it - we may need to make the fountain "space" bigger than the building footprint to allow for a walkable border"*) — the outer ring of the
    /// footprint is the building's ground but no obstacle: people walk and stand on it, and nothing else may be built, sited or
    /// placed there (a bridge's ends' rule, D546). The fountain's paved square: a 2×2 basin in a 4×4 footprint. 0 for every other
    /// building; validated to a well's row, the one kind of building that reads it.
    /// </summary>
    [JsonPropertyName("walkable_border")]
    public int WalkableBorder { get; init; }

    /// <summary>
    /// ⭐ A monument (W12, §5.2) — an eighth thing a building can be: it stands and is named, and nobody works, lives, stores or
    /// draws water there. The Shining Rock. <b>Word of it travels</b>: while one stands the carter has a call to answer and bands
    /// come every <c>nomads_rock_years_between_floor</c> years. Its first one is a gift (the Rock's checklist).
    /// </summary>
    [JsonPropertyName("monument")]
    public bool Monument { get; init; }

    /// <summary>
    /// ⭐ A holding pen's head (`specs/holding-pen.md`, D1342): how many beasts of any kind it holds while they wait for a barn — 0 for every
    /// other row. A ninth thing a building can be: nobody works, lives or stores anything there.
    /// </summary>
    [JsonPropertyName("holds_head")]
    public int HoldsHead { get; init; }

    /// <summary>
    /// Whether a fire can take this building (W8, `fire-and-blight.md §5.2` call 10) — a timber roof. <b>False for a stone house</b>
    /// (the cottage and the manor: the house tier's third payoff), and for what has no roof to burn. A modder's row that omits it
    /// never burns.
    /// </summary>
    [JsonPropertyName("burns")]
    public bool Burns { get; init; }

    /// <summary>
    /// Whether a fire is kept here — where a fire can <em>start</em> in a dry summer (call 8): the wooden home, the smithy, the
    /// bakery, the brewery, the tavern, the school. A building that keeps no fire burns only by touching one that burns.
    /// </summary>
    [JsonPropertyName("keeps_a_fire")]
    public bool KeepsAFire { get; init; }

    /// <summary>
    /// Whether this is a bridge — <b>a deck laid over the water, bank to bank</b>, and the seventh
    /// reason a building may exist (D546, `specs/bridges.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A bridge stores nothing, employs nobody, houses nobody, keeps no records and draws no water;
    /// its output is the far bank. It is dragged from one bank to the other in a straight line at any
    /// angle (`SimWorld.BridgeLineFrom`, Joe D549), and is one tile wide.
    /// </para>
    /// <para>
    /// ⭐ <b>Priced per tile of its length</b>: <see cref="Materials"/> and <see cref="WorkTicks"/> are for
    /// one tile, end to end, so the narrows are worth looking for.
    /// </para>
    /// </remarks>
    [JsonPropertyName("spans_water")]
    public bool SpansWater { get; init; }

    /// <summary>
    /// A fence round a barn's pasture (D598, `livestock.md §0.2`): put up from the barn's card round the ground it was
    /// given, never placed by hand, and <b>priced per length of fence</b> — <see cref="Materials"/> and
    /// <see cref="WorkTicks"/> are for one edge, as a bridge's are for one tile.
    /// </summary>
    [JsonPropertyName("encloses_pasture")]
    public bool EnclosesPasture { get; init; }

    /// <summary>
    /// ⭐ A row no longer built (Joe, D1232, the medium cemetery: <i>"lets just do small and large"</i>): never on the bar, refused by
    /// the gate (<see cref="Core.SimWorld.WhyNotYet"/>) and so by <c>Mark</c>; the row kept so one standing in an older save still
    /// works as it did. A retired <i>id</i> with no row at all is the longhouse's way (D571), for a building nobody may keep.
    /// </summary>
    [JsonPropertyName("retired")]
    public bool Retired { get; init; }

    /// <summary>
    /// A road (W9, `specs/paving.md`): the grade of stone it lays over a worn path — 1 gravel, 2 cobble — or 0 for every other
    /// building. Staked out with the paving brush, never placed, and <b>priced per tile</b>: <see cref="Materials"/> and
    /// <see cref="WorkTicks"/> are for one, as a bridge's are.
    /// </summary>
    [JsonPropertyName("paves")]
    public int Paves { get; init; }

    /// <summary>
    /// For a bridge, what a step onto its deck costs in the shared cost field — grass is 10, a packed
    /// path 8 (`desire-paths.md §3`). Between 1 and 10, or Dial's bucket queue refuses it.
    /// </summary>
    [JsonPropertyName("deck_tile_cost")]
    public int DeckTileCost { get; init; }

    /// <summary>
    /// For a bridge, the kind of standing bridge this one may be rebuilt over in place — the stone
    /// bridge over the wooden one (`bridges.md §5.3`). Null for a bridge that is only ever new.
    /// </summary>
    [JsonPropertyName("rebuilds")]
    public BuildingKind? Rebuilds { get; init; }

    /// <summary>
    /// Years of mild weather before a building of this row is <em>worn</em> — drawn so, said on its card, and
    /// a repair queued for the builders (`specs/building-condition.md §4.2`, D552–D553). <b>0 = never
    /// wears</b>: the stone bridge, the town hall. A winter adds <c>winter_wear_extra_percent</c> of a season.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>A row, not a mechanism</b> (the house ladder's rule): a stone cottage that wears slower is a row with
    /// bigger numbers, and a modder's row that omits the three never wears, so an old `buildings` array loads as
    /// it did. The validator wants all three 0, or <c>0 &lt; wears &lt; fails &lt; ruined</c>.
    /// </remarks>
    [JsonPropertyName("wears_in_years")]
    public int WearsInYears { get; init; }

    /// <summary>
    /// Firewood a household burns in a winter in a dwelling of this row (`specs/house-tiers.md §4.2`, D716) — Joe's own
    /// unit (*"60–80 firewood per winter"*). Burned evenly over the winter's beats (<c>firewood_burn_interval_days</c>):
    /// on beat <i>k</i> of <i>B</i>, ⌊(k+1)·W/B⌋ − ⌊k·W/B⌋, so any number is reachable and D189's grid is gone.
    /// </summary>
    /// <remarks>
    /// ⭐ The shipped cabin's is DERIVED from the two keys it always was (⌈days ÷ interval⌉ × <c>firewood_per_winter_day</c>),
    /// so it is 3 on every beat as before, and every fixture that moves those keys moves the cabin with it. Zero on a
    /// dwelling row is a house nobody keeps a fire in; <c>firewood_per_winter_day</c> 0 still switches fuel off everywhere.
    /// </remarks>
    [JsonPropertyName("winter_firewood")]
    public int WinterFirewood { get; init; }

    /// <summary>
    /// Days a household is safe under this roof with no fire before the cold kills (`house-tiers.md §4.8`, *keeps its
    /// warmth*). <b>0 = <c>exposure_days_sheltered</c></b>, the cabin's and every other roof's.
    /// </summary>
    [JsonPropertyName("exposure_days_sheltered")]
    public int ExposureDaysSheltered { get; init; }

    /// <summary>
    /// What a house of this row is called after the family in it (`house-tiers.md §4.8`, <i>bears the family's name</i> —
    /// Joe, D718): <c>{family}</c> is the household's name, so <i>"the {family} cottage"</i> is <i>"the Ashford
    /// cottage"</i> and <i>"{family} Manor"</i> is <i>"Ashford Manor"</i>. Null for a house with no name — the cabin's.
    /// </summary>
    /// <remarks>Words, not a number: derived where it is said (<c>SimWorld.HouseNameOf</c>), never stored or hashed. Only a
    /// dwelling row may carry one, and it must name the family — both refused at load.</remarks>
    [JsonPropertyName("house_name")]
    public string? HouseName { get; init; }

    /// <summary>Years before it is <em>failing</em> — the card warns, and a wooden deck slows (§4.4).</summary>
    [JsonPropertyName("fails_in_years")]
    public int FailsInYears { get; init; }

    /// <summary>Years before it is a <em>ruin</em> — closed, and standing on the map until repaired or pulled down.</summary>
    [JsonPropertyName("ruined_in_years")]
    public int RuinedInYears { get; init; }

    /// <summary>
    /// How many tiles across this building stands, before it is turned. <b>One by default.</b>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ `specs/buildings-catalog.md §8` asked this question and deferred it in as many words</b>
    /// — *"does a building row need a footprint? Everything is one tile today … out of scope, named
    /// so it is not discovered mid-slice."* Gridless is the slice that needs it, so here it is, and
    /// **the deferral is closed rather than inherited.**
    /// </para>
    /// <para>
    /// ⭐⭐ <b>DEFAULT ONE, WHICH IS WHY THIS COLUMN MOVES NO GOLDEN.</b> Every building in the game
    /// is a single tile, and a 1×1 footprint covers exactly its own tile at *every* facing — so
    /// adding the column changes no coverage, no placement and no hash. *A village that has never
    /// built anything wider than a tile is, to the hash, a village from before footprints existed.*
    /// </para>
    /// <para>
    /// ⚠️ <b>And a modder gets multi-tile buildings with no code change</b>, which is D222's promise
    /// extended: a row stating <c>extent_width: 3</c> is three tiles wide the day it is typed.
    /// </para>
    /// </remarks>
    [JsonPropertyName("extent_width")]
    public int ExtentWidth { get; init; } = 1;

    /// <summary>How many tiles deep this building stands, before it is turned. One by default.</summary>
    [JsonPropertyName("extent_height")]
    public int ExtentHeight { get; init; } = 1;
}

/// <summary>
/// The buildings that exist, indexed by id — <b>the one place the sim asks what a building is</b>.
/// </summary>
/// <remarks>
/// Rows go <b>at their stated id</b> rather than in file order, so reordering the list in a config
/// file cannot silently reinterpret every golden — <c>id</c> is the contract, position is not.
/// ⛔ <b>That is not a hypothetical:</b> eight of nine guards in `jobs-catalog.md` slice 2 passed a
/// break they should have caught, because the fixture happened to list rows in id order and so
/// could not tell the two apart (D218, D157's finding for the third time).
/// </remarks>
public sealed class BuildingsCatalog
{
    private readonly BuildingRow[] _rows;
    private readonly JobKind?[] _employs;

    /// <summary>Build the catalogue from config rows, and index the job relation backwards.</summary>
    /// <param name="rows">The buildings, in any order; each goes at its stated id.</param>
    /// <param name="jobs">
    /// The trades, whose <see cref="JobRow.WorksAt"/> is the <b>one</b> source of the
    /// building↔trade relation. This constructor only reads it the other way round.
    /// </param>
    public BuildingsCatalog(IReadOnlyList<BuildingRow> rows, JobsCatalog jobs)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(jobs);

        int count = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            count = rows[i].Id + 1 > count ? rows[i].Id + 1 : count;
        }

        _rows = new BuildingRow[count];
        for (int i = 0; i < rows.Count; i++)
        {
            _rows[rows[i].Id] = rows[i];
        }

        // ⭐ THE REVERSE INDEX, BUILT ONCE AND IN ID ORDER (`buildings-catalog.md §2.1`). The
        // relation is stated once, on the job; a column here would be a second copy that has to
        // agree with the first and that nothing checks — which is D148's finding as a data model
        // rather than as a word.
        _employs = new JobKind?[count];
        for (int id = 0; id < jobs.Count; id++)
        {
            foreach (BuildingKind also in jobs[id].AlsoWorksAt)
            {
                if ((int)also >= 0 && (int)also < count)
                {
                    _employs[(int)also] = (JobKind)id;
                }
            }

            BuildingKind? worksAt = jobs[id].WorksAt;
            if (worksAt is BuildingKind at && (int)at >= 0 && (int)at < count)
            {
                _employs[(int)at] = (JobKind)id;
            }
        }
    }

    /// <summary>How many slots the catalogue has — one past the highest id. ⚠️ A slot can be empty (a retired id, D571): ask <see cref="Has"/>.</summary>
    public int Count => _rows.Length;

    /// <summary>Whether a row stands at <paramref name="id"/> — false past the end and at a retired id (D571).</summary>
    public bool Has(int id) => id >= 0 && id < _rows.Length && _rows[id] is not null;

    /// <summary>The row for one building.</summary>
    public BuildingRow this[BuildingKind kind] => _rows[(int)kind];

    /// <summary>The row for one building by id — for a building a mod added, which has no enum value.</summary>
    public BuildingRow this[int id] => _rows[id];

    /// <summary>What the village calls it.</summary>
    public string NameOf(BuildingKind kind) =>
        (_rows[(int)kind] ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "That building has no row, so it has no name.")).Name;

    /// <summary>What it costs to raise.</summary>
    public BuildingRecipe RecipeOf(BuildingKind kind) => RecipeOf((int)kind);

    /// <summary>
    /// What a building of <paramref name="kind"/> is called when it is raised: the row's word and a number — <i>"barn 2"</i> — or
    /// the word alone for a kind the village may have only one of (<see cref="BuildingRow.Singleton"/>): <i>"town hall"</i>.
    /// </summary>
    /// <remarks>
    /// ⭐ D1296, Joe (the screens review's finding 25): <i>"drop the "1" only for buildings a village can have just one of, like the
    /// town hall."</i> The rule reads the data's column, so a modder's singleton is named the same way. The number is still counted
    /// (<c>buildings_named</c>), so nothing about a save's counts changes.
    /// </remarks>
    public string NameFor(BuildingKind kind, int number) =>
        this[kind].Singleton ? this[kind].Name : $"{this[kind].Name} {number}";

    /// <summary>
    /// The name a save stored for a building of <paramref name="kind"/>, as it reads today: a singleton's number taken off the name
    /// it was born with before D1296 — <i>"town hall 1"</i>, or its site's <i>"town hall 1 (building)"</i> — and anything else kept
    /// word for word.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Only the born name is read here, never a player's.</b> A town hall, a great library, a fountain and the Shining Rock take
    /// no rename today; a site's own rename (<c>given_name</c>) is kept apart from its born name and is not passed through this. A
    /// name that is not exactly the row's word, a space and digits (with the site's suffix) is left alone, so a modder's or a
    /// player's name that happens to start with the word survives.
    /// </remarks>
    public string NameAsItReadsToday(BuildingKind kind, string saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        if (!Has((int)kind) || !this[kind].Singleton)
        {
            return saved;
        }

        const string site = " (building)";
        bool isSite = saved.EndsWith(site, StringComparison.Ordinal);
        string born = isSite ? saved[..^site.Length] : saved;
        string word = this[kind].Name;
        if (born.Length <= word.Length + 1 || !born.StartsWith(word + " ", StringComparison.Ordinal)
            || !born[(word.Length + 1)..].All(char.IsAsciiDigit))
        {
            return saved;
        }

        return isSite ? word + site : word;
    }

    /// <summary>What it costs to raise, by id.</summary>
    public BuildingRecipe RecipeOf(int id)
    {
        BuildingRow row = _rows[id]
            ?? throw new ArgumentOutOfRangeException(
                nameof(id), id, "That building has no row, so it has no recipe.");

        var materials = new MaterialCost[row.Materials.Count];
        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = row.Materials[i];
        }

        return new BuildingRecipe(row.WorkTicks, materials);
    }

    /// <summary>The store it becomes, or null.</summary>
    public StoreKind? StoresAs(BuildingKind kind) =>
        (_rows[(int)kind] ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "That building has no row, so it stores nothing.")).Stores;

    /// <summary>The trade worked there, or null for a building nobody staffs.</summary>
    /// <remarks>
    /// <b>Read off <see cref="JobRow.WorksAt"/>, never off a column of its own</b> — see the
    /// constructor.
    /// </remarks>
    public JobKind? EmployedBy(BuildingKind kind) => _employs[(int)kind];

    /// <summary>The trade worked at a building id, or null.</summary>
    public JobKind? EmployedBy(int id) => _employs[id];

    /// <summary>The building of a given store kind, or null if no row claims it.</summary>
    /// <remarks>
    /// ⚠️ <b><see cref="StoreKind.Cart"/> has no building and never will</b> — <c>Demolish</c> names
    /// it, on the record (`buildings-catalog.md §2.3`), because the founders' wagon is not something
    /// the player put up.
    /// </remarks>
    public BuildingKind? ThatStores(StoreKind store)
    {
        for (int id = 0; id < _rows.Length; id++)
        {
            if (_rows[id]?.Stores == store)
            {
                return (BuildingKind)id;
            }
        }

        return null;
    }
}

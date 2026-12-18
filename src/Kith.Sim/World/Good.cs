using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>
/// One good — <b>a row in a data file, not a value in an enum</b>
/// (`specs/goods-catalog.md`, D210).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ THE THIRD APPLICATION OF D168's STANDING DISCIPLINE</b>, after
/// <see cref="SkillRow"/> and the crop id. Joe: *"modders should be able to add buildings,
/// essentially add anything to the game."* `content-inventory.md` finding 8 is why this one
/// became urgent: the game has <b>six</b> goods and the content pass needs about <b>thirty-five</b>.
/// </para>
/// <para>
/// <b>⚠️ THE PROMISE HERE IS NARROWER THAN <see cref="SkillRow"/>'s, AND IT IS STATED RATHER THAN
/// GLOSSED.</b> Skills have no enum at all. <see cref="Goods"/> keeps one, because
/// <see cref="Stockpile"/> indexes by it and because the whole economy names food directly —
/// `TotalFood`, the birth gate, the quota, granary capacity. <b>The enum is an alias for the first
/// six ids, not a second source of truth</b>: the catalogue is what says how many goods there are
/// and what each one does.
/// </para>
/// <para>
/// <b>⛔ NOTHING IN THE SIM MAY SWITCH ON A GOOD BY NAME.</b> What a good is called, where it comes
/// from, what a tile of it yields and who will store it all come from the row — otherwise the row
/// is decoration over an enum that still exists, just spelled differently. That rule is
/// <see cref="SkillRow"/>'s, word for word, and it is the one that makes this real.
/// </para>
/// <para>
/// <b>⚠️ <see cref="Id"/> is hashed by position and appended, NEVER renumbered</b> — the rule
/// <see cref="JobKind.Forester"/> is pinned to 1 by, and <see cref="Terrain"/> too. Renumbering
/// silently reinterprets every golden, every saved stock limit and every seed.
/// </para>
/// <para>
/// <b>Id 0 IS a good here, unlike <see cref="SkillRow"/>.</b> That is deliberate and it is the one
/// place these two rows differ: a skill id of zero must never name anything, because a villager who
/// has done no work has no row and a default <c>int</c> would quietly mean *foraging*. A good id of
/// zero is <see cref="Goods.Produce"/>, which <see cref="Stockpile"/> has indexed from zero since D82
/// and which every golden is pinned to.
/// </para>
/// </remarks>
public sealed record GoodRow
{
    /// <summary>The id this good is stored and hashed under. Appended, never renumbered.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// What the village calls it — <b>the one place the word lives</b>.
    /// </summary>
    /// <remarks>
    /// <b>⛔ IT USED TO LIVE IN TWO PLACES, WITH THE SAME WORDS IN BOTH.</b>
    /// <c>Stockpile.Name</c> and <c>SimWorld</c> each carried
    /// <c>Goods.Produce =&gt; "produce" (now "forage", D409), Goods.Logs =&gt; "logs", Goods.Firewood =&gt; "firewood"</c>.
    /// That is D148's finding and D188's — <em>two vocabularies for one thing</em> — in code rather
    /// than in the view, and it is exactly the drift a row exists to stop.
    /// </remarks>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// What the ground it is taken from is called: <em>"woodland"</em>, <em>"a stone seam"</em>.
    /// </summary>
    /// <remarks>
    /// Empty for a good nothing harvests, in which case <see cref="Name"/> is used — which is what
    /// the switch this replaced did in its default arm.
    /// </remarks>
    [JsonPropertyName("source_name")]
    public string SourceName { get; init; } = string.Empty;

    /// <summary>
    /// ⭐ What the goods lists call it on screen, when that is not its <see cref="Name"/> (W10, call 10) — today's <i>"clothing"</i>
    /// is <i>"leather coats"</i> beside <i>"wool coats"</i>. Unset is the name. <b>Nothing keyed on the name changes</b>: a save, a
    /// stock limit's key and an icon's file still read <see cref="Name"/>.
    /// </summary>
    [JsonPropertyName("shown_as")]
    public string? ShownAs { get; init; }

    /// <summary>
    /// What one tile of its source gives up when cleared. <b>Zero for goods nothing harvests.</b>
    /// </summary>
    /// <remarks>
    /// <para>
    /// These were <c>logs_per_forest_tile</c>, <c>stone_per_rock_tile</c> and
    /// <c>iron_per_deposit_tile</c> — three loose config keys read by <b>exactly one switch and
    /// nothing else</b>, which is what made moving them safe. The comment beside that switch asked
    /// for precisely this: <em>"a new harvestable kind is a row… not a fifth place to remember."</em>
    /// </para>
    /// <para>
    /// <b>A tile of the source is a DEPOSIT and this is what is in it</b> (D84, D87) — take it and
    /// the ground is grass. That makes it a different quantity from <c>cut_yield</c>: a tree stand
    /// yields forever, and this yields once.
    /// </para>
    /// <para>
    /// <b>⚠️ Content today, DERIVED the moment the tree stand retires.</b>
    /// `building-placement.md §12.8` is explicit that per-tile yield is what the whole timber
    /// economy gets re-derived against — while stands still stand, the brush is an extra source
    /// rather than the only one, so nothing hangs off it yet.
    /// </para>
    /// <para>
    /// <b>Less iron per tile than stone, and fewer iron seams</b> — together those are what make
    /// iron worth walking for rather than merely further away.
    /// </para>
    /// </remarks>
    [JsonPropertyName("yield_per_tile")]
    public int YieldPerTile { get; init; }

    /// <summary>
    /// Which kinds of store will hold it — <b>a list in data, a bitmask in memory</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A list because that is what reads well in a config file a modder is editing; the mask is
    /// built once at load. This replaces <c>StoreBuilding.KindAccepts</c>, which was a switch over
    /// <see cref="StoreKind"/> naming goods on the right-hand side — so adding a good meant editing
    /// a method in the sim.
    /// </para>
    /// <para>
    /// <b>⛔ ~~The pile is deliberately absent from every row.~~ FALSE SINCE D220 — corrected
    /// 2026-08-28.</b> It is in <b>five</b> rows (logs, firewood, stone, tools, iron) and it does
    /// <em>not</em> take anything: <b>food is deliberately excluded</b>, which is what makes the
    /// opening a sequence rather than a pile of options. Nothing about the pile is "in code" any
    /// more — <c>StoreBuilding.KindAccepts</c> asks this catalogue like every other store.
    /// </para>
    /// <para>
    /// ⚠️ <b>This is D220's shape exactly: the pile was made a row, the comment on the other path
    /// was not updated, and the corrected version has been sitting in
    /// <c>StoreBuilding</c> ever since.</b> A comment that is true of one path is the hardest bug
    /// in this repo to see, and it does not stop being one when it is a comment about data.
    /// </para>
    /// <para>
    /// Parsed from strings by the global <c>JsonStringEnumConverter</c> on
    /// <c>SimConfigLoader.Options</c>, so a row reads <c>"stored_by": ["Warehouse", "Cart"]</c> rather
    /// than a list of integers a modder would have to look up.
    /// </para>
    /// </remarks>
    [JsonPropertyName("stored_by")]
    public IReadOnlyList<StoreKind> StoredBy { get; init; } = new List<StoreKind>();

    /// <summary>
    /// What one unit of it is worth to a hungry person — <b>0 for anything nobody can eat</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS IS THE CAPABILITY QUESTION `goods-catalog.md §2.2` SAID WOULD BE NEEDED, ARRIVING
    /// ON THE DAY IT PREDICTED.</b> That ruling kept fish, meat, wheat, cheese and apples as one
    /// good — *"varieties are flavour and unlock, not new goods"* — and wrote down its own expiry:
    /// *"when that lands, **every reader of 'how much food has the village got' has to ask a
    /// capability question instead of naming a good**."* Joe asked for fish and meat as real goods
    /// on 2026-09-02, so it landed.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>SINCE D522 A FOOD MAY BE WORTH MORE THAN ONE, AND THE FLOOR DID NOT MOVE.</b>
    /// `food-catalog.md` named the danger — *"it lands on a derivation, not on a blank page"* — and
    /// `food-chain.md §3.1` answers it: every number in `VillageEconomy` counts units and assumes each
    /// is worth a nutrition-1 share, the least an edible unit can be, so the floor holds for every diet
    /// and a better food is upside. A meal still costs <c>food_per_meal</c> units; what it is worth
    /// beyond a plain meal holds hunger off (<c>Villager.FullFor</c>).
    /// </para>
    /// <para>
    /// ⛔ <b>Every reader that counts food counts units</b> — the granary, larders, the birth gate, the
    /// hunger line, the limits — and so under-counts a better food and never over-counts it. A reader
    /// that converts units to meals or points must be checked for which way it errs: D48, D49 and D50
    /// were each a reader that over-counted, and a village that died against it.
    /// </para>
    /// </remarks>
    [JsonPropertyName("nutrition")]
    public int Nutrition { get; init; }

    /// <summary>
    /// What one unit is worth in barter, before a neighbour's plenty or need moves it (D594, `trade.md §4.3`): the rate
    /// between two goods starts from these and stays within half to double of them.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Provisional, and Joe's to tune</b> — he gave no worths, and barter needs some. Gathered goods 1; worked
    /// materials and processed food 2–3; tools as many units as the work and iron in them. Default 1.
    /// </remarks>
    [JsonPropertyName("trade_worth")]
    public int TradeWorth { get; init; } = 1;

    /// <summary>
    /// ⭐ <b>Kept on food's side of a shared roof</b> (W3, D838; Joe: <i>"ale stays in the granary but counts on the food side of
    /// that split, so granaries keep all their room for food"</i>) — a good nobody eats that a granary may still hold. It is not
    /// food (it feeds nobody and no food count reads it); it only does not make the store a mixed one, nor claim the half the
    /// D361/D409 split keeps for everything else.
    /// </summary>
    /// <remarks>
    /// ⛔ Without it, a granary that may hold ale is a shared roof, and its food may fill only half of it — in every village,
    /// brewing or not (nine goldens moved before this flag existed). Default false: every other good is as it was.
    /// </remarks>
    [JsonPropertyName("kept_with_food")]
    public bool KeptWithFood { get; init; }

    /// <summary>
    /// ⭐ Which of the five food groups it counts toward for a varied diet (W6, `health.md §5.1`; D357, Joe's fifth, D935:
    /// <i>"poultry is its own group"</i>) — <b>in the row, so a modder's new food lands in its group without code</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ Every edible good names one and nothing else may: refused at load either way. ⚠️ A group is not a worth —
    /// two foods of one group may carry different <see cref="Nutrition"/>.
    /// </remarks>
    [JsonPropertyName("food_group")]
    public FoodGroup FoodGroup { get; init; }

    /// <summary>Whether anybody can eat it. Derived, so there is one fact and not two.</summary>
    [JsonIgnore]
    public bool Edible => Nutrition > 0;

    /// <summary>
    /// Which heading it sits under in the stock limits (D409) — <b>in the row, so a modder's good
    /// lands in the right group without a line of view code</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe, 2026-09-26: *"group like categories together in the stock limits menu (food [forage,
    /// wheat, fish, meat, etc], resources [logs, stone, iron, etc.], etc)"*. The grouping is the
    /// panel's; <b>which group a good is in is a fact about the good</b>, so it lives here.
    /// </para>
    /// <para>
    /// ⛔ <b><see cref="GoodCategory.Unset"/> fails at load</b>, and an edible good must be
    /// <see cref="GoodCategory.Food"/>: the Food heading adds its rows up and compares the sum
    /// with what the village needs to grow, so an edible good filed elsewhere would be food the
    /// warning cannot see.
    /// </para>
    /// </remarks>
    [JsonPropertyName("category")]
    public GoodCategory Category { get; init; }

    /// <summary>
    /// ⭐ The group it is shown under — on a store's card, where the group's toggle takes or refuses the lot, in the Stores window, at
    /// the trading post and under <i>more ▾</i> (D1272). One of <c>SimConfig.GoodsGroups</c>, or the load refuses it. Finer than
    /// <see cref="Category"/>, which the stock limits' food warning still adds up by. Empty is shown under <c>Other</c>, last
    /// (<see cref="GoodsCatalog.GroupOf"/>), so a modder's good written before the groups still loads.
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// Work actions one of these lasts in a pair of hands — <b>0 for anything that is not a tool</b>
    /// (`tools-and-the-smith.md §9.2`, D434).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>A tool's numbers are columns on its good's row</b>, so a stone tool and an iron tool are
    /// two rows and a modder's bronze tool is a third, with nothing in the sim naming any of them.
    /// The built-in rows are priced from the config's keys (<c>SimConfig.DefaultGoods</c>) — the
    /// stone row from <c>tool_uses</c> and its two bonuses, which is why a stone tool is today's tool
    /// to the unit.
    /// </para>
    /// </remarks>
    [JsonPropertyName("tool_uses")]
    public int ToolUses { get; init; }

    /// <summary>What this tool takes off the ticks of the action it begins, as a percentage (§3.4).</summary>
    [JsonPropertyName("tool_speed_bonus_percent")]
    public int ToolSpeedBonusPercent { get; init; }

    /// <summary>What this tool adds to what the action brings in, as a percentage (§3.4).</summary>
    [JsonPropertyName("tool_yield_bonus_percent")]
    public int ToolYieldBonusPercent { get; init; }

    /// <summary>
    /// Winters a coat of this good lasts on a back — <b>0 for anything that is not a coat</b> (`clothing.md §3.3`,
    /// D659). A coat's numbers are columns on its row, as a tool's are: the leather coat is one row and a wool coat is
    /// another, with nothing in the sim naming either.
    /// </summary>
    [JsonPropertyName("coat_winters")]
    public int CoatWinters { get; init; }

    /// <summary>
    /// ⭐ How warm a coat of this good keeps its wearer (W10, `warm-clothing.md §5.5`, call 5): <b>1, a roof you wear</b> — the
    /// leather coat as it always was (D659: open ground chills at a fireless roof's rate); <b>2, keeps the cold out</b>
    /// (<see cref="KeepsTheColdOut"/>) — the wool coat: no chill outdoors and none under a fireless roof; a fire still thaws.
    /// Read only on a coat; unset is 1.
    /// </summary>
    [JsonPropertyName("coat_warmth")]
    public int CoatWarmth { get; init; } = 1;

    /// <summary>
    /// The age a villager first wears a coat of this good (W10, call 6) — unset is the config's <c>coat_from_age</c> (the leather
    /// coat, D767); the wool coat is cut for a grown body, from <c>adult_age</c>, so a household with children still needs its
    /// hearth (D723's reason, kept).
    /// </summary>
    [JsonPropertyName("worn_from_age")]
    public int? WornFromAge { get; init; }

    /// <summary>What one of this coat is called on a back — <i>"leather coat"</i>, <i>"wool coat"</i> (W10); unset is <i>"coat"</i>.</summary>
    [JsonPropertyName("coat_name")]
    public string? CoatName { get; init; }

    /// <summary>
    /// ⭐ What the tailor sews one of this coat from, when it is not the tailor's own row's coat (W10, `warm-clothing.md §5.5`) — the
    /// wool coat's three fleeces. <b>Empty for anything else</b>: the leather coat's recipe is the tailor's batch row's, as it always
    /// was. Sewn once the village has learned it (<c>wool_coat_unlock_wool</c>), and never a workshop's (<see cref="MadeFrom"/> is).
    /// </summary>
    [JsonPropertyName("sewn_from")]
    public IReadOnlyList<MaterialCost> SewnFrom { get; init; } = new List<MaterialCost>();

    /// <summary>
    /// ⭐ A drink (7C, `orchards-bees.md §5.5`): what a tavern pours of an evening — ale, cider, perry, mead, or a modder's. Never
    /// food. The tavern is open while it holds any drink, and an evening drinks one cup of the one it holds most of.
    /// </summary>
    [JsonPropertyName("drink")]
    public bool Drink { get; init; }

    /// <summary>
    /// ⭐ A kitchen garden's vegetable (7D, `fields-garden.md §5.2`; Joe's call 6, D1241): grown in a cottage's or a manor's yard, one a
    /// year in turn, every good marked so in id order. Food; unknown until the garden is learned.
    /// </summary>
    [JsonPropertyName("garden")]
    public bool Garden { get; init; }

    /// <summary>
    /// ⭐ The good whose stock-limit row this one is held against (7E, `wild-split.md §5.4`; decided under Joe's overnight word, call
    /// 3): venison, boar, rabbit and wildfowl against meat, nuts and roots against forage — one row, many goods, so the panel and a
    /// trade's stop read one number. Null for a good with a row of its own. Refused on a good that has a limit of its own, or counted
    /// as a good that is itself counted as another.
    /// </summary>
    [JsonPropertyName("counted_as")]
    public Goods? CountedAs { get; init; }

    /// <summary>
    /// ⭐ Where in the valley this good is taken (7E, §5.2, §5.3): the deep wood, the wood's edge, the riverbank or the fields — a
    /// hunted kind when it has no <see cref="ForagedIn"/>, a forager's when it has. <see cref="WildGround.None"/> for anything else.
    /// </summary>
    [JsonPropertyName("wild_ground")]
    public WildGround WildGround { get; init; }

    /// <summary>⭐ The season a forager takes this from its <see cref="WildGround"/> (7E, §5.3, call 4) — nuts and roots, autumn. Null: not forage.</summary>
    [JsonPropertyName("foraged_in")]
    public Season? ForagedIn { get; init; }

    /// <summary>
    /// ⭐ A hunt of this kind's worth before vigour and skill (7E, §5.2, call 2) — wildfowl's and rabbit's flat 300, which no felling
    /// thins. Null: <c>meat_yield</c> thinned by the range's wood, the deer's and the boar's, today's hunt.
    /// </summary>
    [JsonPropertyName("catch")]
    public int? Catch { get; init; }

    /// <summary>⭐ A hunt of this kind brings <c>leather_yield</c> hides too (7E, §5.2) — the deer and the boar; the fowl and the rabbit none.</summary>
    [JsonPropertyName("hides")]
    public bool Hides { get; init; }

    /// <summary>⭐ Hunted only while the village knows a technique that <c>traps</c> (7E, §0 call 5) — the rabbit.</summary>
    [JsonPropertyName("trapped")]
    public bool Trapped { get; init; }

    /// <summary>Whether a hunter takes this (7E): ground of its own and no forager's season.</summary>
    [JsonIgnore]
    public bool IsGame => WildGround != WildGround.None && ForagedIn is null;

    /// <summary>
    /// ⭐ What a brewery brews one batch of this drink from (7C, §5.5) — ale's barley, cider's apples, perry's pears, mead's honey.
    /// A batch has one input, so the first line is read. <b>Empty for anything not brewed</b>; only a drink may have one. The
    /// brewery's card lists every drink whose input the village knows of.
    /// </summary>
    [JsonPropertyName("brewed_from")]
    public IReadOnlyList<MaterialCost> BrewedFrom { get; init; } = new List<MaterialCost>();

    /// <summary>
    /// ⭐ What a smokehouse smokes into this good (7G, `kitchen.md §5.3`): smoked meat from a meat, smoked fish from fish — the foods a
    /// smokehouse's card may pick, a batch of any one of them coming out as this. <b>Empty for anything not smoked</b>; only food is
    /// smoked, and from food.
    /// </summary>
    [JsonPropertyName("smoked_from")]
    public IReadOnlyList<Goods> SmokedFrom { get; init; } = Array.Empty<Goods>();

    /// <summary>
    /// What one forge of it takes from a store — <b>empty for anything no smith makes</b> (§9.3).
    /// </summary>
    /// <remarks>
    /// A stone tool is two stone and a log, with no fire; an iron tool is iron and firewood, and
    /// so never the winter's firewood (§3.7). The recipe is the row's, so the forge reads it rather
    /// than a pair of config keys per kind.
    /// </remarks>
    [JsonPropertyName("forged_from")]
    public IReadOnlyList<MaterialCost> ForgedFrom { get; init; } = new List<MaterialCost>();

    /// <summary>
    /// ⭐ The forge's firewood fetched from the nearest woodpile, its other inputs from the nearest store holding them (`materials.md
    /// §13.4`, Joe's *"yes, forge does burn firewood"*) — the kiln's <c>firing_from_the_woodpile</c> one row over. False: the whole
    /// recipe from one store, as before. A row that says it must forge from firewood.
    /// </summary>
    [JsonPropertyName("firing_from_the_woodpile")]
    public bool FiringFromTheWoodpile { get; init; }

    /// <summary>
    /// What one make of it takes from a store at the workshop — <b>empty for anything no carpenter makes</b>
    /// (D678, `workshop-and-the-carpenter.md §4.3`).
    /// </summary>
    /// <remarks>
    /// <see cref="ForgedFrom"/>'s shape one building over (D446): <b>a good with a <c>made_from</c> is a workshop
    /// product</b>, and the card's <i>Makes:</i> dropdown lists every row that has one — handcarts today; planks and
    /// furniture later are a row and nothing else. A <c>Batch</c> has one input, so a recipe here has one line; the day a
    /// product wants two (a wheel with an iron rim) the batch grows a second input, and that is its own slice.
    /// </remarks>
    [JsonPropertyName("made_from")]
    public IReadOnlyList<MaterialCost> MadeFrom { get; init; } = new List<MaterialCost>();

    /// <summary>
    /// Ticks one dig at a worked face of this good's seam takes — <b>zero for anything no face
    /// trade digs</b> (`iron-mine.md §3.1`, D449).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>A face's pace is the good's, not the trade's</b>, the way a tool's numbers are: the
    /// built-in rows are priced from <c>quarry_dig_ticks</c> / <c>stone_per_dig</c> /
    /// <c>digs_per_stint</c> (stone) and <c>mine_dig_ticks</c> / <c>iron_per_dig</c> /
    /// <c>mine_digs_per_stint</c> (iron) in <c>SimConfig.DefaultGoods</c>, so a quarry and a mine
    /// are one code path and a modder's copper face is a row.
    /// </remarks>
    [JsonPropertyName("face_dig_ticks")]
    public int FaceDigTicks { get; init; }

    /// <summary>What one dig at a face brings in, before the tool and vigour (§3.2).</summary>
    [JsonPropertyName("face_per_dig")]
    public int FacePerDig { get; init; }

    /// <summary>The most digs a stint at a face makes before the load is carried (§3.2).</summary>
    [JsonPropertyName("face_digs_per_stint")]
    public int FaceDigsPerStint { get; init; }

    /// <summary>
    /// ⭐ The raw good a site the village raises by itself asks in this one's place while the village does not make it yet (7H,
    /// `materials.md §5.4`, call 6): planks are logs until a sawpit is known, cut stone, bricks and slate are stone. A building the player
    /// marks waits in the bar instead; this is the net under the homes, the rebuilds and a fire's mending, so none of them can wait on a
    /// good nobody can make. Null for a good every village can have.
    /// </summary>
    [JsonPropertyName("until_made")]
    public Goods? UntilMade { get; init; }

    /// <summary>
    /// ⭐ True for a good a roof is laid in (7H, `materials.md §5.5`, call 7): slate and roof tiles. A building that burns can be re-roofed
    /// in it from its card; what the roof does is <see cref="RoofNeverBurns"/> and <see cref="RoofLastsPercent"/> (§13.1).
    /// </summary>
    [JsonPropertyName("roof")]
    public bool Roof { get; init; }

    /// <summary>
    /// ⭐ A roof laid in this good never burns (`materials.md §13.1`): no fire starts there, none leaps to it, no dry summer marks it.
    /// Slate's.
    /// </summary>
    [JsonPropertyName("roof_never_burns")]
    public bool RoofNeverBurns { get; init; }

    /// <summary>
    /// ⭐ A roof laid in this good makes the building last this much longer (`materials.md §13.1`): its wear is counted at 100 / this,
    /// so 300 wears a third as fast. 100 (or 0, unset): no slower. Roof tiles'.
    /// </summary>
    [JsonPropertyName("roof_lasts_percent")]
    public int RoofLastsPercent { get; init; }

    /// <summary>Whether this is a tool a hand can hold. Derived, so there is one fact and not two.</summary>
    [JsonIgnore]
    public bool IsTool => ToolUses > 0;

    /// <summary>Whether this is a coat a back can wear (D659). Derived, like <see cref="IsTool"/>.</summary>
    [JsonIgnore]
    public bool IsCoat => CoatWinters > 0;

    /// <summary>The <see cref="CoatWarmth"/> that keeps the cold out entirely (W10, call 5): the wool coat's.</summary>
    public const int KeepsTheColdOut = 2;
}

/// <summary>
/// ⭐ The four grounds of the wild (7E, `wild-split.md §5.2`) — what a tile is to a hunter or a forager, read off the terrain.
/// </summary>
/// <remarks>⛔ Named in the data file (<c>wild_ground</c>): append, never rename.</remarks>
public enum WildGround
{
    /// <summary>No game and no forage kind lives here.</summary>
    None = 0,

    /// <summary>A wooded tile wooded all round — the deer's, and the autumn's nuts.</summary>
    DeepWood = 1,

    /// <summary>A wooded tile beside open ground — the boar's, and the autumn's roots.</summary>
    WoodsEdge = 2,

    /// <summary>Any walkable tile beside the water, wooded or not — the wildfowl's.</summary>
    Riverbank = 3,

    /// <summary>A field, or open ground beside one — the rabbits', once the hunters trap.</summary>
    Fields = 4,
}

/// <summary>The stock-limit headings, in the order the panel shows them (D409).</summary>
/// <remarks>
/// ⚠️ <b><see cref="Unset"/> is zero on purpose</b>: a row that forgets its category must fail at
/// load, not quietly become food.
/// </remarks>
public enum GoodCategory
{
    /// <summary>Not stated. Refused at load.</summary>
    Unset = 0,

    /// <summary>Anything anybody can eat — forage, wheat, fish, meat.</summary>
    Food = 1,

    /// <summary>What things are made from — logs, stone, iron, leather.</summary>
    Materials = 2,

    /// <summary>What is burned or used up — firewood, tools.</summary>
    FuelAndGoods = 3,
}

/// <summary>
/// ⭐ What a food counts as, for a varied diet (W6, `health.md §5.1`). Two foods of one group are one kind of food to a body.
/// </summary>
/// <remarks>⛔ <b>The number is the save's</b> (a season's plate is kept by group): append, never reorder.</remarks>
public enum FoodGroup
{
    /// <summary>Not food. Every edible good names a group, or the load refuses it.</summary>
    None = 0,

    /// <summary>Wheat, barley, bread.</summary>
    Grain = 1,

    /// <summary>The hunter's and the herd's meat.</summary>
    Meat = 2,

    /// <summary>Chickens, wildfowl — its own group (Joe, D935). Wildfowl the first (7E).</summary>
    Poultry = 3,

    /// <summary>The river's.</summary>
    Fish = 4,

    /// <summary>What a forager brings in: fruit, nuts, mushrooms, greens, herbs.</summary>
    Forage = 5,
}

/// <summary>The food groups, in their order — the one list a diet is read against.</summary>
public static class FoodGroups
{
    /// <summary>Every group a food may sit in (not <see cref="FoodGroup.None"/>).</summary>
    public static IReadOnlyList<FoodGroup> All { get; } =
        new[] { FoodGroup.Grain, FoodGroup.Meat, FoodGroup.Poultry, FoodGroup.Fish, FoodGroup.Forage };

    /// <summary>How many there are — the length of a plate kept by group.</summary>
    public static int Count => All.Count;

    /// <summary>A group's slot in a plate kept by group (0-based).</summary>
    public static int Slot(FoodGroup group) => (int)group - 1;

    /// <summary>The word a sentence uses.</summary>
    public static string Word(FoodGroup group) => group switch
    {
        FoodGroup.Grain => "grain",
        FoodGroup.Meat => "meat",
        FoodGroup.Poultry => "poultry",
        FoodGroup.Fish => "fish",
        FoodGroup.Forage => "forage",
        _ => "nothing",
    };
}

/// <summary>
/// The goods that exist, indexed by id — <b>the one place the sim asks what a good is</b>.
/// </summary>
/// <remarks>
/// <para>
/// Built once from <c>SimConfig.GoodsCatalog</c> and held on the world. <b>Every question the sim
/// used to answer with a <c>switch</c> over <see cref="Goods"/> is answered here instead</b>, which
/// is what makes <see cref="GoodRow"/> real rather than decorative.
/// </para>
/// <para>
/// <b>⚠️ <see cref="Count"/> is the source of truth for how many goods there are</b> — not
/// <c>Enum.GetValues&lt;Goods&gt;()</c>, which is what <see cref="Stockpile"/> and
/// <c>StockLimits</c> used to ask and which can only ever return six.
/// </para>
/// </remarks>
public sealed class GoodsCatalog
{
    private readonly GoodRow[] _rows;
    private readonly int[] _storedBy;

    /// <summary>The group a good with none is shown under, after every named group (D1272).</summary>
    public const string OtherGroup = "Other";

    /// <summary>The group a good is shown under (D1272): its row's, or <see cref="OtherGroup"/> when it names none.</summary>
    public string GroupOf(Goods goods) => _rows[(int)goods].Group is { Length: > 0 } group ? group : OtherGroup;

    /// <summary>
    /// ⭐ The goods in their groups, in the order every list shows them (D1272): <paramref name="groups"/> (the config's
    /// <c>goods_groups</c>) in order, then <see cref="OtherGroup"/> if any good names none; inside a group, id order. A group no good
    /// names is left out. Derived from the rows and the list; a view builds it once.
    /// </summary>
    public IReadOnlyList<(string Group, IReadOnlyList<Goods> Goods)> InGroups(IReadOnlyList<string> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var laid = new List<(string, IReadOnlyList<Goods>)>();
        foreach (string group in groups.Append(OtherGroup))
        {
            var members = new List<Goods>();
            for (int id = 0; id < _rows.Length; id++)
            {
                if (_rows[id] is not null && GroupOf((Goods)id) == group)
                {
                    members.Add((Goods)id);
                }
            }

            if (members.Count > 0)
            {
                laid.Add((group, members));
            }
        }

        return laid;
    }

    /// <summary>Build the catalogue from config rows, ordered and indexed by id.</summary>
    /// <remarks>
    /// Rows are placed <b>at their stated id</b> rather than in file order, so that reordering the
    /// list in a config file cannot silently reinterpret every golden — <c>id</c> is the contract,
    /// position in the file is not.
    /// </remarks>
    public GoodsCatalog(IReadOnlyList<GoodRow> rows)
    {
        int count = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            count = rows[i].Id + 1 > count ? rows[i].Id + 1 : count;
        }

        _rows = new GoodRow[count];
        _storedBy = new int[count];

        for (int i = 0; i < rows.Count; i++)
        {
            GoodRow row = rows[i];
            _rows[row.Id] = row;

            int mask = 0;
            for (int k = 0; k < row.StoredBy.Count; k++)
            {
                mask |= 1 << (int)row.StoredBy[k];
            }

            _storedBy[row.Id] = mask;
        }

        // ⭐ The edible list, built once. See `EdibleGoods` for why it is not walked per call
        // and why the order is the id order rather than the file order.
        var edible = new List<Goods>();
        for (int id = 0; id < _rows.Length; id++)
        {
            if (_rows[id] is { Edible: true })
            {
                edible.Add((Goods)id);
            }
        }

        // ⭐ THE BEST FOOD FIRST, THEN ID (`food-chain.md §3.3`, Joe's §9 call 4). A stable sort on
        // a list already in id order: while every food is worth the same this IS id order, so nothing
        // that ate before bread existed eats differently.
        edible = edible
            .Select((good, index) => (good, index))
            .OrderByDescending(pair => _rows[(int)pair.good].Nutrition)
            .ThenBy(pair => pair.index)
            .Select(pair => pair.good)
            .ToList();
        EdibleGoods = edible;

        // ⭐ The tools, best first, built once — see `ToolsBestFirst`.
        var tools = new List<Goods>();
        for (int id = 0; id < _rows.Length; id++)
        {
            if (_rows[id] is { IsTool: true })
            {
                tools.Add((Goods)id);
            }
        }

        tools.Sort((a, b) =>
        {
            GoodRow x = _rows[(int)a];
            GoodRow y = _rows[(int)b];
            int c = y.ToolSpeedBonusPercent.CompareTo(x.ToolSpeedBonusPercent);
            c = c != 0 ? c : y.ToolYieldBonusPercent.CompareTo(x.ToolYieldBonusPercent);
            c = c != 0 ? c : y.ToolUses.CompareTo(x.ToolUses);
            return c != 0 ? c : ((int)a).CompareTo((int)b);
        });
        ToolsBestFirst = tools;

        // ⭐ The coats, the warmest first and then the longest-lasting (D659; W10 call 5) — the wool coat, then the leather.
        var coats = new List<Goods>();
        for (int id = 0; id < _rows.Length; id++)
        {
            if (_rows[id] is { IsCoat: true })
            {
                coats.Add((Goods)id);
            }
        }

        coats.Sort((a, b) =>
        {
            int warmth = _rows[(int)b].CoatWarmth.CompareTo(_rows[(int)a].CoatWarmth);
            if (warmth != 0)
            {
                return warmth;
            }

            int winters = _rows[(int)b].CoatWinters.CompareTo(_rows[(int)a].CoatWinters);
            return winters != 0 ? winters : ((int)a).CompareTo((int)b);
        });
        CoatsBestFirst = coats;

        // ⭐ The drinks, in id order (7C) — ale first, so where only ale is held the tavern pours what it always did.
        var drinks = new List<Goods>();
        for (int id = 0; id < _rows.Length; id++)
        {
            if (_rows[id] is { Drink: true })
            {
                drinks.Add((Goods)id);
            }
        }

        Drinks = drinks;

        // ⭐ 7E (`wild-split.md §5.4`): each limit row's goods — the row's own and every good counted as it, in id order — and the
        // hunted kinds, built once. A good with no counted_as heads its own row; a counted one's row is its head's.
        _limitRow = new Goods[_rows.Length];
        var heldWith = new List<Goods>[_rows.Length];
        var game = new List<Goods>();
        var foraged = new List<Goods>();
        for (int id = 0; id < _rows.Length; id++)
        {
            _limitRow[id] = _rows[id]?.CountedAs ?? (Goods)id;
            if (_rows[id] is { IsGame: true })
            {
                game.Add((Goods)id);
            }

            if (_rows[id] is { ForagedIn: not null, WildGround: not WildGround.None })
            {
                foraged.Add((Goods)id);
            }
        }

        ForagedKinds = foraged;

        for (int id = 0; id < _rows.Length; id++)
        {
            int head = (int)_limitRow[id];
            if (head >= 0 && head < _rows.Length)
            {
                (heldWith[head] ??= new List<Goods>()).Add((Goods)id);
            }
        }

        _heldWith = new IReadOnlyList<Goods>[_rows.Length];
        for (int id = 0; id < _rows.Length; id++)
        {
            _heldWith[id] = heldWith[id] is { } list ? list : new[] { (Goods)id };
        }

        Game = game;
    }

    private readonly Goods[] _limitRow;
    private readonly IReadOnlyList<Goods>[] _heldWith;

    /// <summary>
    /// ⭐ The good whose stock-limit row this one is held against (7E, `wild-split.md §5.4`) — itself, or its <c>counted_as</c>.
    /// </summary>
    public Goods LimitRowOf(Goods goods) => (int)goods >= 0 && (int)goods < _limitRow.Length ? _limitRow[(int)goods] : goods;

    /// <summary>
    /// ⭐ Every good held against this row (7E, §5.4) — the row's own first, then each good counted as it, in id order; a good
    /// counted as another holds only itself. What <c>HeldAgainstItsLimit</c> sums.
    /// </summary>
    public IReadOnlyList<Goods> HeldWith(Goods row) =>
        (int)row >= 0 && (int)row < _heldWith.Length && _limitRow[(int)row] == row ? _heldWith[(int)row] : new[] { row };

    /// <summary>
    /// ⭐ A limit row's name, said with what it holds (7E, §5.4): <i>"meat and game"</i> where every good counted as it is hunted,
    /// <i>"forage, nuts and roots"</i> otherwise; the good's own name for a row that holds only itself. ⭐ 7F: a good
    /// <paramref name="shown"/> refuses is left out of the name — the farmyard's pork and chicken until the village has had one
    /// (<c>SimWorld.LimitRowNameOf</c>), so a village that never kept a pig is never told of one.
    /// </summary>
    public string LimitRowName(Goods row, Func<Goods, bool>? shown = null)
    {
        IReadOnlyList<Goods> held = shown is null ? HeldWith(row) : HeldWith(row).Where(g => g == row || shown(g)).ToList();
        if (held.Count <= 1)
        {
            return NameOf(row);
        }

        var others = held.Where(g => g != row).ToList();
        if (others.All(g => _rows[(int)g].IsGame))
        {
            return $"{NameOf(row)} and game";
        }

        // ⭐ 7F (`farmyard.md §5.7`): the hunted kinds said once as "game", the rest by name — "meat, game, pork and chicken".
        var names = new List<string> { NameOf(row) };
        if (others.Any(g => _rows[(int)g].IsGame))
        {
            names.Add("game");
        }

        names.AddRange(others.Where(g => !_rows[(int)g].IsGame).Select(NameOf));
        return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
    }

    /// <summary>⭐ The forager's kinds (7E, §5.3), in id order — every good with a wild ground and a season: nuts, roots.</summary>
    public IReadOnlyList<Goods> ForagedKinds { get; private set; } = new List<Goods>();

    /// <summary>⭐ The hunted kinds (7E, §5.2), in id order — every good with a wild ground and no forager's season.</summary>
    public IReadOnlyList<Goods> Game { get; private set; } = new List<Goods>();

    /// <summary>How many goods exist.</summary>
    public int Count => _rows.Length;

    /// <summary>The row for one good.</summary>
    public GoodRow this[Goods goods] => _rows[(int)goods];

    /// <summary>The row for one good, by id — for goods a mod added, which have no enum value.</summary>
    public GoodRow this[int id] => _rows[id];

    /// <summary>What the village calls it: <em>"forage"</em>, <em>"logs"</em>.</summary>
    public string NameOf(Goods goods) => _rows[(int)goods].Name;

    /// <summary>What the goods lists call a good on screen — its <c>shown_as</c>, or its name (W10, call 10).</summary>
    public string ShownNameOf(Goods goods) => _rows[(int)goods].ShownAs ?? _rows[(int)goods].Name;

    /// <summary>
    /// What the ground it comes from is called, falling back to the good's own name.
    /// </summary>
    /// <remarks>
    /// The fallback is what the switch this replaced did in its default arm
    /// (<c>goods.ToString().ToLowerInvariant()</c>), preserved so the sentence a brush writes is
    /// unchanged for every good that never named a source.
    /// </remarks>
    public string SourceNameOf(Goods goods)
    {
        GoodRow row = _rows[(int)goods];
        return string.IsNullOrEmpty(row.SourceName) ? row.Name : row.SourceName;
    }

    /// <summary>What one tile of its source gives up. Zero for goods nothing harvests.</summary>
    public int YieldPerTileOf(Goods goods) => _rows[(int)goods].YieldPerTile;

    /// <summary>Whether a kind of store will hold this good at all.</summary>
    public bool StoredBy(Goods goods, StoreKind kind) =>
        (_storedBy[(int)goods] & (1 << (int)kind)) != 0;

    /// <summary>Whether anybody can eat it.</summary>
    public bool Edible(Goods goods) => Edible((int)goods);

    /// <summary>Whether anybody can eat it — by id, for goods a mod added.</summary>
    public bool Edible(int id) => id >= 0 && id < _rows.Length && _rows[id].Edible;

    /// <summary>
    /// Whether it sits on food's side of a shared roof's split — food, or a good kept with it (<see cref="GoodRow.KeptWithFood"/>,
    /// D838). ⚠️ The store's room only: never a count of food.
    /// </summary>
    public bool FoodSideOfTheRoof(int id) => Edible(id) || (id >= 0 && id < _rows.Length && _rows[id].KeptWithFood);

    /// <summary>What one unit of it is worth to a hungry person. Zero if nobody can eat it.</summary>
    public int NutritionOf(Goods goods) => _rows[(int)goods].Nutrition;

    /// <summary>Which stock-limit heading it sits under (D409).</summary>
    public GoodCategory CategoryOf(Goods goods) => _rows[(int)goods].Category;

    /// <summary>Which food group it counts toward (W6, `health.md §5.1`); <see cref="FoodGroup.None"/> if nobody eats it.</summary>
    public FoodGroup FoodGroupOf(Goods goods) => _rows[(int)goods].FoodGroup;

    /// <summary>
    /// Every good anybody can eat, in id order — <b>the list that replaces naming
    /// <c>Goods.Produce</c></b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS IS THE ONE PLACE THE SIM ASKS "WHAT COUNTS AS FOOD?"</b>, and it exists because
    /// `goods-catalog.md §2.2` predicted the day it would be needed: *"every reader of 'how much
    /// food has the village got' has to ask a capability question instead of naming a good — D76's
    /// seam, on the one axis the whole economy is derived from."*
    /// </para>
    /// <para>
    /// ⛔ <b>BUILT ONCE, NOT WALKED PER CALL.</b> `FoodTheVillageHolds` is read by the birth gate,
    /// the forager quota, the farmer quota, the fetch errand and the market — several of them
    /// inside per-villager loops. A LINQ scan of the catalogue on every one of those would be a
    /// per-tick allocation in the hottest path in the sim, which is the shape D179 spent a session
    /// unpicking (an O(n²) Dijkstra doing 92 million iterations a flow field).
    /// </para>
    /// <para>
    /// ⚠️ <b>The best food first, then id order — and the order is load-bearing rather than tidy.</b>
    /// Anything that iterates goods and writes to the world — filling a larder, loading a market
    /// round, taking a meal — must do it in a fixed order or two runs of one seed diverge (§5's
    /// determinism rules). ⭐ <b>Best first</b> (`food-chain.md §3.3`): a meal takes bread before
    /// grain, so a larder with bread in it shows it; among foods of equal worth it is id order.
    /// </para>
    /// </remarks>
    public IReadOnlyList<Goods> EdibleGoods { get; }

    /// <summary>Whether a hand can hold it as a tool (`tools-and-the-smith.md §9.2`).</summary>
    public bool IsTool(Goods goods) => (int)goods >= 0 && (int)goods < _rows.Length && _rows[(int)goods] is { IsTool: true };

    /// <summary>
    /// Every tool, <b>best first</b> — the order a hand with empty hands looks for one in (§9.2).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Ordered by the row's numbers, never by its name:</b> speed, then yield, then uses (each
    /// higher first), then id. Iron comes before stone because its numbers are higher, and a
    /// modder's bronze tool lands wherever its numbers put it.
    /// </para>
    /// <para>
    /// Built once, like <see cref="EdibleGoods"/>, and in a fixed order for the same reason: the
    /// fetch walks it and writes to the world.
    /// </para>
    /// </remarks>
    public IReadOnlyList<Goods> ToolsBestFirst { get; }

    /// <summary>Every coat in the catalogue, the longest-lasting first (D659, `clothing.md §3.3`). Built once, in a fixed order, like <see cref="ToolsBestFirst"/>.</summary>
    public IReadOnlyList<Goods> CoatsBestFirst { get; }

    /// <summary>Every drink in the catalogue, in id order (7C, `orchards-bees.md §5.5`). Built once, like <see cref="CoatsBestFirst"/>.</summary>
    public IReadOnlyList<Goods> Drinks { get; }

    /// <summary>How much drink, of every kind, a stockpile holds — the tavern's one number (7C).</summary>
    public int DrinkIn(Stockpile store)
    {
        ArgumentNullException.ThrowIfNull(store);
        int held = 0;
        for (int i = 0; i < Drinks.Count; i++)
        {
            held += store[Drinks[i]];
        }

        return held;
    }

    /// <summary>
    /// The drink a stockpile holds most of, ties to the lower id — or null when it holds none (7C, §5.5): what an evening drinks and a
    /// keeper carries. Ale where only ale is held, so a village with no other drink pours as it always did.
    /// </summary>
    public Goods? DrinkMostHeldIn(Stockpile store)
    {
        ArgumentNullException.ThrowIfNull(store);
        Goods? most = null;
        int held = 0;
        for (int i = 0; i < Drinks.Count; i++)
        {
            if (store[Drinks[i]] > held)
            {
                held = store[Drinks[i]];
                most = Drinks[i];
            }
        }

        return most;
    }
}

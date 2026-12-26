using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A golden over the <b>seam</b> — a village that farms and clears ground at the same time.
/// </summary>
/// <remarks>
/// <para>
/// <b>D161's rule, taken literally: when two systems meet, the golden goes over the seam rather
/// than over either side.</b> `crops-and-orchards.md §9` names the case to write <em>with</em>
/// the feature: a laborer clearing painted harvest ground beside a ripe field — the crops ×
/// brush seam, which is the one that will silently eat a harvest.
/// </para>
/// <para>
/// <b>⛔ AND IT ALSO CLOSES D157'S OPEN HOLE, which is why it is worth more than one seam.</b>
/// Both fifty-year village goldens paint <b>zero</b> tiles across all 24,000 of their ticks —
/// <c>Zones.HarvestTiles</c> is 0 on every one of them — so <c>NearestHarvest</c> early-returns
/// and step C's central mechanic has had no drift guard at all since it shipped. D158 recorded
/// that as <em>"the first item on the other side"</em>. This is that item, arriving with the
/// slice that needed it anyway.
/// </para>
/// <para>
/// <b>⚠️ A GREEN GOLDEN CAN MEAN "NOT COVERED" RATHER THAN "NO-OP" (D157), so the coverage is
/// asserted rather than assumed.</b> That is the whole finding this file exists because of: the
/// two existing goldens did not move for step C, and the reason turned out to be that they never
/// reach the changed code. So <see cref="TheRunActuallyPaintsClearsSowsAndReaps"/> stands beside
/// the hash and fails if the scenario ever stops being the scenario — a hash over a village that
/// quietly stopped farming would be perfectly stable and perfectly worthless.
/// </para>
/// </remarks>
public sealed class FarmGoldenTests
{
    private readonly ITestOutputHelper _output;

    public FarmGoldenTests(ITestOutputHelper output) => _output = output;

    /// <summary>Years the scenario runs for.</summary>
    /// <remarks>
    /// <b>Twenty, not fifty.</b> Long enough for several full crop years and for the laborers to
    /// work through a real amount of painted ground, short enough that the guard costs seconds
    /// rather than minutes — the suite is already at eleven and D112 records what that costs.
    /// The two fifty-year goldens still watch the long arc; this one watches a mechanism.
    /// </remarks>
    private const int Years = 20;

    // ---------------------------------------------------------------
    //  The golden
    // ---------------------------------------------------------------
    //
    // ⭐ FIRST TAKEN with the farm (`specs/crops-and-orchards.md`, D161). There is no
    // "before" for this one: nothing could sow until this slice, so a run that farms has never
    // existed and this number describes a village the suite has never watched before.
    //
    // ⚠️ WHEN THIS MOVES, SAY WHY IN ONE SENTENCE AND WRITE IT HERE (D152). The two things that
    // will move it are the crop economy (`crop_yield_per_tile`, `sow_ticks`, `reap_ticks`,
    // `farm_store_cap`) and anything that changes what a laborer does with painted ground —
    // which is exactly the pair of systems it is watching.
    //
    // ⭐ RE-TAKEN FOR THE JITTER (D163), one commit after it was first taken, and **it moved for
    // a third reason neither of those** — which is worth recording rather than shrugging at. A
    // villager who came in to get warm now stays until they are warm, instead of being flipped
    // back out on the next tick with their arms still full. This run spans twenty years and
    // twenty winters, and everybody in it now spends ticks at a hearth they used to spend
    // walking, so the whole history downstream differs.
    //
    //   before the jitter was fixed: 7924144676203476477
    //
    // ⭐ RE-TAKEN AGAIN FOR THE HAUL (D165), and **it is the only golden in the suite that
    // moved** — which is the pattern working exactly as it should. `HaulTheHarvest` asked the
    // farm store `IsFull` rather than whether it had room for the load, so every reaped tile
    // made two long walks instead of one; a farmer now brings in thirteen tiles an autumn
    // against five. The two fifty-year village goldens and the map golden are all unmoved,
    // because **none of them has a farm in it** — silent about what they do not reach, loud
    // about what they do.
    //
    //   before "with room" meant room for the load: 12419260555584221460
    //
    // ⭐ RE-TAKEN FOR THE FETCH AND THE FARM (D166, D167) — three changes at once, and each
    // reaches this run: nobody walks to a store for a trivial amount, a fetch fills the armful,
    // and **a farm sows only what it can bring in while its reapers go back to the rows instead
    // of walking home between every tile.** The farm was throwing away seventy per cent of its
    // own crop every year; it brings in 93% now.
    //
    //   before the farm stopped rotting its crop: 12068547528605544516
    //
    // ⭐ RE-TAKEN FOR §3.2a — THE MARKET RUNS THE FARM'S BUFFER DRY (D171). `crops-and-orchards.md
    // §3.2` ruling 1 has said since the farm shipped that the buffer is free and *"running it dry
    // is the market's job"*, and nothing ever ran it dry: a trader could take from a farm to fill
    // a hungry larder and never to empty one. A third leg does it now, offered against every other
    // leg on travel cost, and gated on the derived condition that the buffer can no longer take a
    // whole armful.
    //
    // ⚠️ AND THE TWO FIFTY-YEAR GOLDENS DID NOT MOVE, WHICH IS THE CONTRACT HOLDING RATHER THAN A
    // SURPRISE: neither village ever places a farmhouse, so no workplace store in them ever holds
    // food and the new leg is never offered. Silent about what they do not reach (D157, D162).
    //
    //   before the market ran the buffer dry: 11489388314243111802
    //
    // ⭐ RE-TAKEN FOR PER-SITE YIELD (D178) — and this village moves for BOTH of its halves.
    // The soil under its field decides what a tile is worth (`CropYieldAt`), and the walk to
    // its store decides how much ground it commits in spring (`ReapableShareAt`). It is the
    // one golden in the suite that reaches a farm at all, so it is the one that can see them.
    //
    //   before ground was worth going to: 5832742735958199009
    //
    // ⭐⭐ RE-TAKEN FOR THE PROFICIENCY SUBSTRATE (D181) — and unlike every re-take above it,
    // **nobody in this village did anything differently.** Villagers now carry what they have
    // put into each trade; it is hashed; it grows from the first tick; and **no behaviour
    // anywhere reads it** until landing 2. The scenario staffs a farm and a harvest brush for
    // twenty years, so its people accrue and this number moves for that and nothing else.
    //
    //   before people got better at things: 4486163041401162495
    //
    // ⭐⭐ RE-TAKEN AGAIN, SAME DAY, FOR SKILL DECAY BEING DELETED (D183). Proficiency only ever
    // goes up now, and carries a second counter beside it. **`ComputeIgnoringSkills` below is
    // unchanged through both re-takes**, which is the whole licence for moving this twice.
    //
    //   before decay was deleted: 7911818851227652011
    //
    // ⭐⭐ RE-TAKEN FOR THE MARKETER THE VILLAGE NEVER ASKED FOR (D185), AND THIS ONE MOVED FOR
    // A REAL BEHAVIOUR CHANGE -- unlike the two skill re-takes above it. `MarketersWanted`
    // counted errands from HOUSEHOLDS and nothing else, so nobody was ever put on the market
    // because a farm needed emptying, and D171's buffer-clearing leg could not run. This is the
    // one village in the suite with a farm in it, so it is the one that can see the difference:
    // a trader works here now, and twenty years of that is a different twenty years.
    //
    // ⚠️ `SeamBeforeAnybodyGotBetter` MOVES TOO, and that is correct rather than alarming: it
    // fingerprints everything except skill, and what changed here is what people DO. A skill
    // re-take must leave it alone; this is not one.
    //
    //   before the market got staffed for farms: 4043003718136410697
    //
    // ⭐⭐ RE-TAKEN FOR MASTERY BITING (D187) — Phase 3 landing 2, and the moment the skill
    // pillar stopped being bookkeeping. **A master takes half the ticks over an action, rounded
    // up**, so this village's farmers sow and reap faster as their careers run on, and twenty
    // years of that is a different twenty years.
    //
    //   before mastery bit: 6737691834764729296
    //
    // ⭐⭐ RE-TAKEN FOR THE MIXED FOUNDING AND THE SEEDED RHYTHM (D190) -- landing 3, and the
    // commit that discharges D28.
    //
    //   before the founders were people: 9706055072185576047
    //
    // ⭐ RE-TAKEN FOR ELDERS EATING A DEPENDANT'S SHARE (D191).
    //
    //   before elders ate like children: 16167409353535345881
    //
    // ⭐ RE-TAKEN FOR A FIVE-DAY THAW (D192).
    //
    //   before the fire got warmer: 11509711031316440761
    //
    // ⭐⭐ RE-TAKEN BECAUSE THE FARM REMEMBERS WHAT IT BROUGHT IN (D194,
    // `per-site-yield.md §4.2a`). The sowing cap stopped predicting a distant farm's autumn and
    // started reading its own best one, so **this village commits different ground and therefore
    // has a different history**. It is the only village in the suite that plants a farmhouse,
    // which is why it is the only golden that moves — **the two fifty-year goldens are unmoved,
    // and that is the check that matters**: a farm's memory leaking into a village with no farm
    // in it would be a bug, not a re-base.
    //
    //   before the farm remembered: 12485177273367720852
    //
    // ⭐⭐ RE-TAKEN FOR THE STOCKED MARKET (D197) — see the note in `StockLimitTests`.
    //
    //   before the market was stocked: 3714993309705346931
    //   before the market stopped being a dumping ground (D199): 4712803508757490940
    //
    // ⭐⭐ RE-TAKEN BECAUSE A VILLAGER'S ARMS ARE HASHED BY INDEX (D211), and that is the whole
    // reason — measured rather than assumed. `MixVillager` mixed three named carried fields; it
    // mixes the whole carried stockpile now, like every other store in the game. **Restoring
    // those three lines and re-running makes all five moved goldens byte-identical again**,
    // which says the village itself did not move: nothing paints a seam in these runs, so
    // nobody clears one and the carry fix reaches nothing here.
    //
    //   before the arms were hashed by index: 11064751127156165011
    //   before the fixture ate what the game eats (D223): 5494657115974799914
    //   before the village knew things (D225): 4569067148687306339
    // ⭐⭐ RE-TAKEN BECAUSE THE VILLAGE CAN PUT ITS LOGS DOWN AGAIN (2026-08-27). Two changes,
    // both of which reach this village and only this village:
    //
    //   1. `StoreForTheLoad` asks `Accepts` before walking somewhere. It matched on KIND and
    //      fullness alone, so an armful was carried to a store that refuses it, set down at its
    //      door, picked up by the tidy errand — which DOES ask — and carried back to the same
    //      store, for ever.
    //   2. Clearing now outranks tidying (Joe: *"clearing first"*), so one stubborn heap can no
    //      longer consume every spare hand in the village.
    //
    // ⭐⭐ AND THE GOLDENS THAT DID **NOT** MOVE ARE THE RESULT HERE, NOT THE LEFTOVERS (D223).
    // **This is the only golden in the suite that moved.** The two fifty-year villages are
    // byte-identical, and they should be: nothing in them ever refuses a good, so neither change
    // can reach them. **This is the one village that paints a seam and clears it**, which is
    // exactly the village a hauling fix is supposed to touch. A move in the others would have
    // meant the change had leaked.
    //
    //   before a load could be put down where it was accepted: 5913960743801194628
    // ⭐⭐ RE-TAKEN FOR THE REST SPELL (D250, Joe: villagers should idle when they have no job).
    // A laborer with nothing to do now sits for `rest_ticks` before asking again, where they
    // used to re-ask every tick for their whole life. **Every village in the suite has spare
    // hands, so every village golden moves** — this is the widest deliberate re-take since the
    // arms were hashed by index.
    //
    //   before the village was allowed to rest: 1856781046300124051
    //   before the huts were capped at two (D262): 5824784480959670577
    //   before the fire got hungrier (2026-09-01): 6716701650818163431
    //   before winter cost 20 in the fixture too (2026-09-01): 3921975159594428461
    //   before job-holders rested in spells (2026-09-02): 7582696266582066515
    //   before fishing added a seventh good (2026-09-02): 864017416367517461
    
    // ⭐ MOVED 2026-09-03, ONE REASON FOR ALL FIVE GOLDENS IN THE SUITE: **the state hash
    // became sparse over goods.** `MixStore` and the household's lifetime-produced loop both
    // mixed a zero for every catalogue slot, so ADDING A GOOD CHANGED THE HASH OF EVERY VILLAGE
    // THAT HAD NEVER SEEN IT — `Meat` and `Leather` moved five goldens belonging to valleys with
    // no hunter in them. Both loops now mix (slot, amount) pairs for non-empty slots only, which
    // is the shape every other control in that file already used. **A catalogue can grow for
    // free from here**, which matters because Joe has asked for several kinds of game meat.
    // `AGoodNobodyHoldsDoesNotChangeTheHash` is the guard that says so.
    // Was 6423725063573751493.
    // RE-TAKEN (D344): the river is wider and the forest clumps are round rather than
    // Manhattan diamonds. Shapes only — both changes are draw-neutral, so every seed keeps
    // its founding site, soil and seams. See `MapGenerationTests.GoldenMapHash`.
    // RE-TAKEN (D348): the farm grows WHEAT now, a real good at slot 9, so every reap in this
    // run mixes slot 9 where it mixed slot 0. The village is the same village; what it holds
    // is called something else. The only golden that moves, because this is the only golden
    // run that farms.
    // RE-TAKEN (D354): a villager's position is a `Point` and hashes as raw fixed-point bits
    // where it hashed as two tile ints. Proved first with the tile still mixed: every guard
    // byte-identical, so the village did not move — the fingerprint's shape did.
    // RE-TAKEN (D356): villagers walk straight lines across the tile route now, so mid-walk positions
    // are off tile centres and the leg is hashed. The D211 proof is not available for this one — a
    // reader asking `Tile` mid-walk can see a different tile than the staircase gave — so the proof
    // is outcomes: population and food over sixty shipped years within noise, and the clock pins.
    // Was 7833527539066423309; before that 14564253939142116109.
    // RE-TAKEN (D358) — desire paths: worn ground is cheaper, a leg's ticks follow the ground, the
    // paths are hashed, and a trader's load stops at what the village needs of the market. Proof
    // is outcomes again: twenty fixture years, same 12 people, 6.8% less time walking, food within
    // 4%. Was 8730429600872646413.
    // RE-TAKEN (D360) — the wear's units and thresholds moved on Joe's play (a step is 3, decay 11,
    // worn 48, packed 150: "50% longer to fade, 25% longer to draw"). The sow order (whole tiles
    // before slivers, D360) alone leaves this byte-identical — checked. Was 6850653998199097325.
    // RE-TAKEN (D361) — clock B: a leg costs the distance it is; the farm probes one more field when
    // its autumn had room to spare (and steps back if it rots); a mixed store keeps half its room
    // for food. Proof is outcomes: twelve shipped seeds × fifty years, 281 people against 274.
    // Was 16810765702227238679.
    // RE-TAKEN (D362) — paths come sooner and hold longer (worn 30, packed 100, decay 6, a grace of
    // 24; the class is priced and drawn), and a food buffer is cleared at an armful by the spare
    // hands. Was 14905149421740555056.
    // RE-TAKEN (D363) — Joe: "foraging gives too much food now. drop it 40%." gather_yield 145 → 87,
    // the floor re-based to one dependant (the fixture derives its yield from it: 132 → 79).
    // Was 12974345592176735875.
    // RE-TAKEN (D365) — a winter costs 24 firewood a home (3 logs every 4 days; Joe: "+30%", the
    // grid's nearest under), and the hearth burns on the winter's own beat. Was 2122405801003300364.
    // RE-TAKEN (D370) — buffers are the producer's and the marketer's (laborers out), and "is there
    // room?" is asked of storage only, so a heap at a full store's door stays there until room
    // appears. Who carries what changes the walk. Was 9885818643046600781.
    // RE-TAKEN (D371) — a heap is fetched only for a good with a reachable shelf, one walker a
    // heap. Was 13712761850512267723.
    // RE-TAKEN (D372) — the market is a shop: no deliveries, a household fetches at half a larder
    // and tops up, one fetcher at a time, the counter first. Was 12678943017753365706.
    // RE-TAKEN (D373) — a villager stands on the hut for the tick they clear it, and the marketer
    // at the counter for the tick they stock it. Was 9482899366174648224.
    // RE-TAKEN (D391) — tools: fetched from the warehouse, worn a use an action, a quarter more on
    // every gather, fell and reaped tile with one. Was 14374936427997010783.
    // RE-TAKEN (D396) — footpaths fade slower: `path_wear_decay_per_season` 6 → 4, so the yearly
    // re-price hands the routes more worn tiles and the walks follow. Was 8862376988002807199.
    // RE-TAKEN (D399) — nobody produces food for their own larder (Joe's call), and the
    // village produces for its cupboards as well as its shelves; a larder has walls at 400. Was 5056644931275689688.
    // RE-TAKEN (D406) — fences are walls with one gate a plot (`fences-as-walls.md`); plots are 3 deep and spaced by neighbour; nothing is built or painted on a yard; a leg never grazes a fence post and ends where it ends (LineOfSight's corner overrun). Joe: "let longer walks be the price of fences." Was 14210363952345594970.
    // RE-TAKEN (D407) — firewood is split only for what the homes want (a limit counts the heaps), the last logs burn, loggers fell only what the stores lack, a fetch takes what the larder has room for, and a mixed armful's remainder goes on to a store that takes it (Joe: firewood was "a non-factor"). Was 10117165481261788478.
    // RE-TAKEN (D412) — homes are sited path-first at any angle (`organic-housing.md §9`, Joe: "organic housing, and NOT uniform rows of housing"): a house faces its path to the 1/64 turn, its yard is the turned house plus a hashed reach walled on tile edges, and the site is priced for its setback, its gap and the walk round its own yard; a finished house no longer teleports its family to the door; and an emptied store stays closed until the player opens it (D413). Was 6764057696688231654.
    // RE-TAKEN (D414) — walkers keep to the path the route takes (a shortcut may not put more feet on grass than the route it cuts) and wear stops at path_wear_ceiling 130 (`desire-paths.md §3.6`, Joe: "thinner walked paths"): the walks and the wear moved. Was 3520429905368766944.
    // RE-TAKEN (D417) — the market is stocked to 100 a household, not 40 (`market_stock_per_household`, Joe: "I want markets that visibly carry more stock"): the marketer's errands and the seats moved. Was 16478286618016232765.
    // RE-TAKEN (D422) — a top-up ends with the trip that fills the larder, a fetch takes no more food than the larder's room, and a load a housemate is carrying home counts as held (`storage-and-distribution.md §14.15`, Joe's larder loop: "ship all three parts"). Was 836586678125485000.
    // RE-TAKEN (D424) — a step treads every tile it passes over, not only the one it lands on (`desire-paths.md §3.1`, Joe's broken lane: "can they be a smooth path?"). Was 14628176752370550354.
    // RE-TAKEN (D429) — a tool takes a third off the action it begins, multiplied with mastery and rounded once, beside the quarter on yield it already added (`tools-and-the-smith.md §3.4`, Joe: "tool bonus on ticks"; measured, ticks alone was half of yield alone, so both ship). Was 10018167588382916202.
    // RE-TAKEN (D434) — the quarry's seams (`quarry.md §3.1`, D434): eight more stone seams and two more iron seams placed by hash, never nearer the village than their ring, and every iron seam grown until it holds 50 — no draw added, the woods and the soil unmoved (`TheQuarrysSeamsMovedNoForest`). Was 16882118816047759725.
    // RE-TAKEN (D463) — steady pace, the stutter (`gridless.md §8` slice 6, Joe: "A: steady pace"): a walker spends one tick of a leg's unrounded cost a tick and carries the rest into the next leg, the last leg ends on the place they will stand, a leg is priced by its own route tiles' entry costs (the step off a building had cost nothing), and one tick's walk is shared by every journey begun in it. Was 16212385272777087401.
    // RE-TAKEN (D466) — naming stopped taking a draw (`names-and-birthdays.md §3`, D465): a first name is hashed from the seed and the villager's id, so every founder's and every child's lifespan and rhythm come from a different place in the stream, and a founding household's rhythm is drawn once and stepped per adult. ⭐ PROVEN TO BE THE ONLY REASON: with the name's draw and the old per-adult rhythm put back, the old value passes. Was 8602382882784936742.
    // RE-TAKEN (D468) — birthdays (`names-and-birthdays.md §5`, D468): a villager is a year older on their own birthday, not at New Year — founders born at a hashed point in the year before the founding, so they come of age, slow and die of old age on their own days — and the fingerprint mixes the birth tick and no longer the age it is derived from. ⭐ PROVEN TO BE THE ONLY REASON: with New-Year ageing, no founder offset and the old (age, birth year) mix put back, the old value passes. Was 14240505925748272487.
    // RE-TAKEN (D469) — each household tries for a child on a day of its own (`names-and-birthdays.md §5`, D469, Joe: "spread births through the year - each household has its own day"), so the village's children arrive across the year rather than all at its turn. ⭐ PROVEN TO BE THE ONLY REASON: with every household asked at New Year again, the old value passes. Was 5674066082552419964.
    // RE-TAKEN (D470) — ground quality removed (D395, Joe: "remove the 'ground' quality functionality from the game entirely"): a tile of crop reaps `crop_yield_per_tile` everywhere, the soil under a field no longer scales it. The only golden in the suite that reaches a farm, so the only one that moved. ⭐ PROVEN TO BE THE ONLY REASON: with the soil term put back at the reap, the old value passes. Was 7465599573486248760.
    // RE-TAKEN (D473) — per-stage seeds (`seeded-map-generation.md §13`, D473): each stage of the valley draws on a stream of its own, seeded from the run's seed through splitmix64, so every valley is generated anew — and the soil is no longer drawn or hashed (D470). Was 2163965788719030807.
    // RE-TAKEN (D475) — the seams are found, not placed (D475, Joe: "stone and iron nodes look planned and symmetrical"): each seam drawn into a sector of its ring with a drawn phase, angle, reach and size, painted as an outcrop, not a diamond — the stone and iron stages only, and the woods that grow round them. Was 13124465361264696566.
    // RE-TAKEN (D511) — farmhands rest at the steading in spring, summer and autumn, tend their sown tiles in summer, and go home in winter (`work-from-the-steading.md`, Joe: "workers actually working at their place of work"). ⭐ PROVEN TO BE THE ONLY REASON: with `RestsAtTheSteading` answering false for everybody, the old value passes. Was 6162009344269948841.
    // RE-TAKEN (D522) — the food chain (`food-chain.md §7`): the wheat a field gives up is counted (`WheatEverReaped`, hashed — the mill's unlock reads it) and this village reaps past `mill_unlock_wheat`, so it learns the mill and the moment shows it the tree. No mill is built and nobody eats bread. ⭐ PROVEN TO BE THE ONLY REASON: with the counter unhashed and the mill's unlock out of reach, the old value passes. Was 4704120055719651414.
    // RE-TAKEN (D523) — a varied diet (Joe: "eat a varied diet"): among foods worth the same, a meal and a fetch take a share of each in proportion to what the pile holds, not forage first — this village eats its wheat. ⭐ PROVEN TO BE THE ONLY REASON: with the share taken greedily in id order again, the old value passes. Was 10120269350165060630.
    // RE-TAKEN (D529) — the meal's phase (`skills-catalog.md §3.5a`, Joe: "stop and go - they were eating" / "Yes"): a founder's first hunger is held off for their place on one meal interval instead of starting at the rhythm (ticks written as hunger points, under one tick's worth), and a child starts at a hashed place on the cycle — so the founders no longer eat, and stand still for it, on the same tick. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (3b675ec) holds the old value and this is its only sim change. Was 8728969007328010656.
    // RE-TAKEN (D537) — the armful and the meal (`armful-and-meals.md`, Joe: "armful 80", "6", "everyone", "proceed with every 4¼ days at 6 a meal"): `carry_capacity` 40 → 80, `hunger_per_tick` 7 → 5, `eat_threshold` and `eat_reduces_hunger` 80 → 85 and `food_per_meal` 4 → 6 (a meal every 17 ticks), the village fixture following the game. Proven the only reason: the parent commit (f3decb0) holds the old value with the suite green, and this commit's sim-facing change is those numbers. Was 4635216801340531294.
    // RE-TAKEN (D543) — stone and iron across the whole valley (`seams-revisited.md`, Joe: "more variety, more frequency across the whole valley", "wider range", shapes "all of the above", iron "a little closer"): the near seams draw a shape and heading each (so the rings' later seams lie elsewhere), the iron ring comes in 26 -> 22, and valley-wide seams are laid after them on the same stages. Water is unchanged in every valley. Proven by the parent (c4c772b + b4db88c, docs only) holding the old value with the suite green. Was 7137397597790898232.
    // RE-TAKEN (D554) — building condition (`building-condition.md §4.1`, D552–D553, Joe: "yes to all"): every standing thing is stamped with the tick it was raised and last mended, and both stamps are hashed — nothing reads them yet. ⭐ PROVEN TO BE THE ONLY REASON: with the thirteen new mix lines switched off, the old value passes (22 of 22 golden guards green). Was 12182673311767804666.
    // RE-TAKEN (D555) — building condition, commit 2 (`building-condition.md §4.3–4.5`): at each season's turn the village raises a repair site for what is worn and closes what has fallen in, and the builders mend — the first repairs land at Year ~7. ⭐ PROVEN TO BE THE ONLY REASON: with the season's walk short-circuited, the old value passes (65 of 65 golden and determinism guards green). Was 15797634979579032686.
    // RE-TAKEN (D565) — the nomads (`nomads.md §4.1`): a band knocks in a spring of Year 8–12 by the seed's hash, waits unanswered through the summer and moves on at the autumn turn; the count of bands and the waiting band are hashed. ⚠️ This line was not written when the value was re-taken (4004a49); added at D572 from `git show 4004a49^`. Was 2492211130328241921.
    // RE-TAKEN (D572) — the switch is the permission (Joe, D572: *"if nomads are on, that is the permission"*): a band that knocks settles that tick, so this village gains a family in Year 8–12 and the waiting band is no longer hashed (0x6F retired). ⭐ PROVEN TO BE THE ONLY REASON: with `nomads_first_year_floor` 0 in the fixture and the shipped file, every one of these reads its pre-D565 value — the sim with no nomads at all is byte for byte what it was before D565, across D565–D572. Was 16789275088886274794.
    // RE-TAKEN (D601) — the market stocks its emptiest shelf first (Joe, D601: the good furthest below its counter limit as a share, ties to the nearest store — cost-first let the nearest good win every trip). ⭐ PROVEN TO BE THE ONLY REASON: with that one comparison put back to cost-first, the old value passes (73 of 73 golden and determinism guards green). Was 3047690971634059098.
    // RE-TAKEN (D602) — builders spread across the queue (Joe, D602: each takes the first site nobody else serves, surplus only behind the head; `Villager.ServingSiteId` hashed sparsely). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (0b91211, D601) holds the old value with the suite green, and this is its only sim change. Was 6173447274466564153.
    // RE-TAKEN (D603) — Joe's seat defaults (D603: forester 2, now stated; forager 3; farmhouse 3). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (9aea43a, D602) holds the old value with the suite green, and this is its only sim change. Was 15516440239506033514.
    // RE-TAKEN (D612) — the market holds 8,000 and keeps 1,000 of each good it knows, its limits its split (D612, Joe's D607 notes: no longer 100 a household, and the half-for-food rule gone at a market), so the marketer's loads and the households' fetches land differently. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (de2b491, D611) holds the old value with the suite green, and this commit's only sim change is the market's. Was 17250329924685123549.
    // RE-TAKEN (D625) — doors, the behaviour commit (D622–D625, `doors.md §11`), folded at Joe's word (D623: *"fold commits 2, 3 and 4's sim changes into one behaviour commit … goldens re-taken once"*): doorsteps kept clear, walks and catchment through the door, the founding's and an unmarked building's facings, a farmhouse, a barn and the cart with no door, the door priced into the economy (`DoorTiles`, `gather_yield` 123 → 135), the hay put out nearest the barn, a tend that would outlast summer not begun, and the three bugs the change surfaced (an emergency sent a villager whose arms were full, the re-founders' cart food was never counted in, a door opened into a pocket beside the founding site). ⭐ PROVEN: the parent commit (b10667c, D621) holds the old value with the suite green (1837 / 0 / 5), and every value here was read twice, identical. Was 335095228686958537.
    // RE-TAKEN (D678) — the workshop is learned by felling wood (`workshop-and-the-carpenter.md §4.1a`, Joe's 2,500): this scenario clears a wood with the harvest brush and fells **3,180 logs in twenty years**, so in it the village learns the workshop — `WorkshopLearned` (a tag byte) and `ShownTheTechTree` flip and the moment is raised. The spec's §4.1b had not probed this runner (private) and expected it not to cross; it does, and that is a finding written there, not a re-pin by habit. The fifty-year goldens (1,602–1,770 felled) hold. ⭐ PROVEN TO BE THE ONLY REASON: with the crossing alone switched off (`&& false` on `SimWorld.Felled`'s test) the old value passes; the parent (5b548ad, D677) holds it with the suite green. Was 12490923102850685382.
    // RE-TAKEN (D779) — every household walks for its water — with no well nearer, to the river bank (`water-need.md §5` step 3) — at Joe's jar of 120. ⭐ PROVEN BY ABLATION: with the bank never offered (`TryDrawWater` reading no `NearestBank`) the old value passes. Was 1511204165858373425.
    // RE-TAKEN (D782) — a jar is low at five days' drink (`water_low_days`), not "less than a day's" (which at a jar of 120 was only ever empty), and the trip is asked whenever an adult stands at their door, not only where a rest began (Joe: "any time at home"). ⭐ PROVEN BY ABLATION: with D781's rule put back (no ask at home, "less than", one day) the old value passes; the D782 commit's other sim change, the unhoused sentences, changes no state. Was 1442264922084308000.
    // RE-TAKEN (D804) — contentment is hashed (W2 step 4: its tallies, causes and seasons unsettled, sparsely), now the births gate reads it. ⭐ PROVEN BY ABLATION: with those fields unmixed the old value passes, and with the longer wait off (`contentment_birth_interval_percent` 100) the new one is unchanged — the hash moved, the village did not. Was 5473338158645883485.
    // RE-TAKEN (D825) — barley is learned when the foragers have gathered `barley_unlock_forage` (5,000), a tag byte in the hash and Lore introduced (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate set out of reach (`barley_unlock_forage` 2147483647) the old value passes. Was 2474953652485391675.
    // RE-TAKEN (D908) — the cemetery's gift is owed at a village's first death (W4, `cemetery.md §5.1`), a tag byte in the hash. ⭐ PROVEN BY ABLATION: with that one line unmixed the old value passed; nothing else in steps 1–3 moved it.
    // RE-TAKEN (D910) — W4's two contentment causes (`cemetery.md §7`): this unattended village never builds a cemetery, so a family with a death minds it until somebody buries them, which is never. ⭐ PROVEN BY ABLATION: with the two rows taken out of the data and the code's defaults, the old value passed.
    // RE-TAKEN (D1188) — food reaches the table (`food-reaches-the-table.md §3–§4`): this farming village's households walk a little further for a group they lack and eat it first (the meal rule, health on), and a laborer carries a swollen buffer nobody is walking to. ⭐ PROVEN BY ABLATION: with `VarietyIsAsked` false and the laborer's carry taken out of `Decide`, the old value passes; either alone does not. Was 13166882718447112165.
    // RE-TAKEN (D1189) — a child's errand no longer keeps an able adult home (`storage-and-distribution.md §14.9.1`, Joe's "fix it here"). ⭐ PROVEN BY ABLATION: with the child holding the claim again, the old value passes; the over-room carriers (D1189's other rule) move nothing here. Was 5006172615010035240.
    private const ulong SeamGoldenHash = 6095706225891742931UL; // 1051816436900835106 until a new house stood only where it keeps a yard and reaches over nobody's (D1398, Joe's *"Yes, fix it"*; proved by ablation: the smallest yard at 0 and the reach left to the seams give this back exactly); 14676286542920106628 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 17672861588121021509 until work paint cleared the home paint under it (D1365, Joe: "Yes, clear it"; proved by ablation: the clearing off gives this number back). 5053130542374612889 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 13727821929191655814 until the sawpit was learned (7H, D1255, `materials.md §0` call 4): this village clears a wood and fells past 3,000 logs, so it learns the sawpit — its latch (`0xD1`) and the planks' starting limit are hashed — ⭐ PROVEN BY ABLATION: with the sawpit's latch never set, both values pass, and the mason's yard's and the kiln's latches alone move nothing here; 9566149712026421691 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`): a forager's autumn trip on the deep wood or its edge brings nuts or roots, held as their own goods — proven by ablation, the forage piece alone moves it and the hunt's kinds and trapping alone move nothing; 6290616117808035394 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 7025505574163200821 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 11763870552134913866 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns

    /// <summary>
    /// ⭐ The village underneath the counters — <b>unmoved by anybody getting better at
    /// anything</b> (D181).
    /// </summary>
    /// <remarks>
    /// <b>⭐⭐ AND IT HAS NOW MOVED, WHICH IS THE WHOLE POINT OF IT (D187).</b> This fingerprints
    /// everything except the skill counters, so through landing 1 it was **byte-identical**
    /// while proficiency accrued and did nothing — and the note here said in as many words that
    /// *"when landing 2 makes mastery bite, this number must move too."* **It did.** A skill
    /// system that changes nothing is D56's clothing, and this is the number that can tell the
    /// difference.
    /// <para>
    /// ⚠️ The claim that the *substrate alone* changes nothing is still alive and still
    /// checkable — <c>SkillTests.FiftyYearsOfVillageAndOnlyTheCountersMoved</c> poses a village
    /// with the speed bonus at zero and asserts the pre-skill goldens byte for byte.
    /// </para>
    /// <para>
    /// <b>⚠️ AND IT MOVES FOR ANYTHING THAT IS NOT A SKILL, WHICH IS THE OTHER HALF OF ITS JOB.</b>
    /// D194 gave the farm a memory of what it brought in, so this village commits different ground
    /// — a real behaviour change, and it belongs in this number as much as in the one above.
    /// *"Unmoved by anybody getting better"* is a claim about proficiency, not a claim that the
    /// village never changes.
    /// </para>
    /// </remarks>
    //   before the arms were hashed by index (D211): 4480535409214959852
    //   before the fixture ate what the game eats (D223): 12276508385911985440
    //   before the village knew things (D225): 13041738680192547203
    //   before the founding master had to earn it here (D227): 267111501083800924
    //   before a load could be put down where it was accepted (2026-08-27): 2112570384239951269
    //   before the village was allowed to rest (D250): 15700858930161795428
    //   before the huts were capped at two (D262): 2038884662017358556
    //   before the fire got hungrier (2026-09-01): 2945337393414434771
    //   before winter cost 20 in the fixture too (2026-09-01): 12024391942491487759
    //   before job-holders rested in spells (2026-09-02): 12765428660570679341
    //   before fishing added a seventh good (2026-09-02): 3898924203131512042
    // Was 9165233745633703210; moved with the rest for the sparse-hash reason above.
    // RE-TAKEN (D354) with `SeamGoldenHash` above, for the same reason. Was 5599416537105166058.
    // RE-TAKEN (D356) with it again — straight-line walks. Was 11856395796552874154.
    // RE-TAKEN (D358) with it again — desire paths. Was 11205762516947333005.
    // RE-TAKEN (D360) with it again — the wear's units. Was 12842231052626848622.
    // RE-TAKEN (D361) with it again — clock B. Was 11891405305821433080.
    // RE-TAKEN (D362) with it again — paths and buffers. Was 3581667183433317301.
    // RE-TAKEN (D363) with it again — foraging cut 40%. Was 16745167020588601942.
    // RE-TAKEN (D365) with it again — the winter's burn. Was 2989669966483791210.
    // RE-TAKEN (D370) with it again — who carries a buffer, and when a heap is fetched.
    // Was 16262613081575096836.
    // RE-TAKEN (D371) with it again — heaps. Was 2251906780837338661.
    // RE-TAKEN (D372) with it again — the shop. Was 16396613229820389487.
    // RE-TAKEN (D373) with it again — the stand. Was 4275989670500860885.
    // RE-TAKEN (D391) with it again — tools. Was 7046811770416837128.
    // RE-TAKEN (D396) with it again — paths fade slower. Was 6316944139986529022.
    // RE-TAKEN (D399) with it again. Was 9257962022883154738.
    // RE-TAKEN (D406) with it again — fences as walls. Was 9162761230975367702.
    // RE-TAKEN (D407) with it again — firewood a factor. Was 15289892284834333155.
    // RE-TAKEN (D412) with it again: homes sited path-first at any angle; emptied stores stay closed (D413). Was 7359344035547708990.
    // RE-TAKEN (D414) with it again: walkers keep to the paths, wear has a ceiling. Was 1600556099512445086.
    // RE-TAKEN (D417) with it again: the market is stocked to 100 a household, not 40. Was 13071203690319198168.
    // RE-TAKEN (D422) with it again: a top-up ends with the trip that fills the larder, food reads the larder's room, a housemate's load on its way home counts. Was 9971580707305620644.
    // RE-TAKEN (D424) with it again: a step treads every tile it passes over. Was 13124005613803505895.
    // RE-TAKEN (D429) with it again: a tool takes a third off the action it begins, beside its quarter on yield. Was 17666849110764019097.
    // RE-TAKEN (D434) — the quarry's seams (`quarry.md §3.1`): the valley has more rock and iron; no draw added. Was 2012008122364773033.
    // RE-TAKEN (D463) with it again: steady pace — a walk spends one tick of an unrounded leg a tick, ends on the place it stands, and prices the step off a building. Was 3968343926408457749.
    // RE-TAKEN (D466) with it again: naming takes no draw, so the founders' lifespans and rhythms come from elsewhere in the stream. Was 17889511511956252039.
    // RE-TAKEN (D468) with it again: a year older on one's own birthday, and the birth tick hashed in the age's place. Was 11896695966416757587.
    // RE-TAKEN (D469) with it again: each household tries for a child on a day of its own. Was 4735495286403371521.
    // RE-TAKEN (D470) — ground quality removed (D395): a tile of crop reaps `crop_yield_per_tile` everywhere. The same village as `SeamGoldenHash`, so it moved with it. ⭐ PROVEN: with the soil term put back at the reap, the old value passes. Was 4462969067628441091.
    // RE-TAKEN (D473) — per-stage seeds (`seeded-map-generation.md §13`, D473): every valley generated anew, and the soil no longer drawn or hashed (D470). The same village as `SeamGoldenHash`. Was 4805834385522930014.
    // RE-TAKEN (D475) — the seams found, not placed (Joe: "stone and iron nodes look planned and symmetrical"): the same village as `SeamGoldenHash`. Was 2806896355272201745.
    // RE-TAKEN (D511) with it again: farmhands rest at the steading and tend in summer. ⭐ PROVEN: with `RestsAtTheSteading` false for everybody, the old value passes. Was 8900799605716253735.
    // RE-TAKEN (D522) with it, for the same reason. Was 18386648076548936173.
    // RE-TAKEN (D523) with it, for the same reason. Was 16656143455684160865.
    // RE-TAKEN (D529) with it, for the same reason: the founders' first meals spread over one meal interval. ⭐ PROVEN: the parent commit (3b675ec) holds the old value and this is its only sim change. Was 3902667481052543839.
    // RE-TAKEN (D537) with it, for the same reason: the armful of 80 and a meal of 6 every 17 ticks. Proven by the parent commit (f3decb0), which holds the old value with the suite green. ⚠️ Found only on the second run: it is asserted after `SeamGoldenHash`, so it could not redden until that one passed. Was 17597176157332866743.
    // RE-TAKEN (D543) with it, for the same reason: the seams across the whole valley. Asserted after `SeamGoldenHash`, so it surfaced on the second run, as D537's did. Was 3928392852916589393.
    // RE-TAKEN (D554) with it, for the same reason: every standing thing's raise and repair stamps are hashed. ⭐ PROVEN: with the thirteen new mix lines switched off, the old value passes. Asserted after `SeamGoldenHash`, so it surfaced on the second run, as D537's and D543's did. Was 8164107751542196257.
    // RE-TAKEN (D555) with it, for the same reason: the season's walk raises repair sites and the builders mend. ⭐ PROVEN: with the walk short-circuited, the old value passes. Asserted after `SeamGoldenHash`, so it surfaced on the second run. Was 11179517447590911109.
    // RE-TAKEN (D565) with it: a band knocks, waits and moves on; the count and the waiting band hashed. ⚠️ The line was not written at the re-take (4004a49); added at D572 from `git show 4004a49^`. Was 17671588798209576222.
    // RE-TAKEN (D572) with it, for the same reason: a band settles the tick it knocks. ⭐ PROVEN: with the floor at 0 the pre-D565 value passes. Asserted after `SeamGoldenHash`, so it surfaced on the second run, as D537's, D543's, D554's and D555's did. Was 11657496301399793127.
    // RE-TAKEN (D601) with it, for the same reason: the market stocks its emptiest shelf first. ⭐ PROVEN: with that one comparison put back to cost-first, the old value passes (the 73-of-73 run, which asserts it after `SeamGoldenHash`'s old value). Asserted after `SeamGoldenHash`, so it surfaced on the second run, as D537's and D543's did. Was 7686462258561762435.
    // RE-TAKEN (D602) with it, for the same reason: builders spread across the queue. ⭐ PROVEN: the parent commit (0b91211, D601) holds the old value with the suite green, and this is its only sim change. Asserted after `SeamGoldenHash`, so it surfaced on the second run. Was 16045020298154782036.
    // RE-TAKEN (D603) with it, for the same reason: Joe's seat defaults. PROVEN: the parent commit (9aea43a, D602) holds the old value with the suite green, and this is its only sim change. Asserted after `SeamGoldenHash`, so it surfaced on the second run. Was 10584260321345854200.
    // RE-TAKEN (D612) with it, for the same reason: the market holds 8,000 and keeps 1,000 of each good it knows. Proven by the parent commit (de2b491), which holds the old value with the suite green. Asserted after `SeamGoldenHash`, so it surfaced on the second run, as D537's did. Was 7581925007179817567.
    // RE-TAKEN (D625) — doors, the same folded behaviour commit as `SeamGoldenHash` above, with mastery off: it sat behind
    // that golden in the one test and surfaced only once it passed (D537's trap). Proven: the parent commit (b10667c, D621)
    // holds the old value with the suite green; read three times, identical. Was 7837485714083851781.
    // RE-TAKEN (D678) — the workshop learned in this scenario at 3,180 logs felled, as `SeamGoldenHash` above; the same
    // proof (the crossing switched off, the old value passes). Was 10861144845569800999.
    // Was 15219620512651737054 before D779 (the river bank, as above) — ⚠️ hidden behind the first assert until it was re-taken (D735's trap).
    // RE-TAKEN (D782), with its golden above, for the same reason and the same ablation: D781's water rule put back, the old value passes. Was 1039095688598838064.
    // RE-TAKEN (D804) — contentment is hashed (W2 step 4: its tallies, causes and seasons unsettled, sparsely), now the births gate reads it. ⭐ PROVEN BY ABLATION: with those fields unmixed the old value passes, and with the longer wait off (`contentment_birth_interval_percent` 100) the new one is unchanged — the hash moved, the village did not. Was 3501960786095513977.
    // RE-TAKEN (D825) — barley is learned when the foragers have gathered `barley_unlock_forage` (5,000), a tag byte in the hash and Lore introduced (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate set out of reach (`barley_unlock_forage` 2147483647) the old value passes. Was 16040484506301769577.
    // RE-TAKEN (D908) — the cemetery's gift is owed at a village's first death (W4, `cemetery.md §5.1`), a tag byte in the hash. ⭐ PROVEN BY ABLATION: with that one line unmixed the old value passed; nothing else in steps 1–3 moved it.
    // RE-TAKEN (D910) — W4's two contentment causes (`cemetery.md §7`): this unattended village never builds a cemetery, so a family with a death minds it until somebody buries them, which is never. ⭐ PROVEN BY ABLATION: with the two rows taken out of the data and the code's defaults, the old value passed.
    // RE-TAKEN (D1188), with its golden above, for the same reasons and the same ablation (the variety rule and the carry out, the old value passes). Was 14882723931304922331.
    // RE-TAKEN (D1189) with its main, the same cause; with the child holding the claim again the old value passes. Was 15844007325677671927.
    private const ulong SeamBeforeAnybodyGotBetter = 6319052367904017231UL; // 4522894750393916151 until a new house stood only where it keeps a yard and reaches over nobody's (D1398, Joe's *"Yes, fix it"*; proved by ablation: the smallest yard at 0 and the reach left to the seams give this back exactly); 5218044891874144701 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 8618229621569443830 until work paint cleared the home paint under it (D1365, Joe: "Yes, clear it"; proved by ablation: the clearing off gives this number back). 5932661108150746045 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 1961332901067179634 until the sawpit was learned (7H, D1255; with its golden above, the same ablation — hidden behind it until it was re-taken); 15945998372527069622 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 2406824143644907462 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 10751674711408514823 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 8674998302724048712 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns

    /// <summary>The seam, in one number.</summary>
    [Fact]
    public void AVillageThatFarmsAndClearsAtOnceRunsTheSameWayEveryTime()
    {
        SimWorld world = RunTheScenario(out _);

        ulong actual = StateHash.Compute(world);
        ulong withoutSkills = StateHash.ComputeIgnoringSkills(world);
        _output.WriteLine(
            $"crops × harvest brush, {Years}y: {actual} (without skills {withoutSkills}); "
            + $"{world.LogsEverFelled} logs felled, the workshop {(world.WorkshopLearned ? "learned" : "not learned")} (D678)");

        Assert.Equal(SeamGoldenHash, actual);
        Assert.Equal(SeamBeforeAnybodyGotBetter, withoutSkills);
        Assert.NotEqual(withoutSkills, actual);
    }

    /// <summary>
    /// ⭐ The scenario is actually the scenario — <b>the anti-vacuity half, and the point</b>.
    /// </summary>
    /// <remarks>
    /// <b>D157's lesson in a guard.</b> Both fifty-year goldens were expected to move for step C
    /// and did not, and the reason was measured rather than assumed: they paint zero tiles, so
    /// the changed code is never reached. A hash is only evidence about the code it executes,
    /// and the only way to know it executes any is to count.
    /// </remarks>
    [Fact]
    public void TheRunActuallyPaintsClearsSowsAndReaps()
    {
        RunTheScenario(out Coverage seen);

        _output.WriteLine(
            $"over {Years} years: {seen.PaintedAtMost} tiles still painted, "
            + $"{seen.Cleared} ticks spent clearing, {seen.SownAtMost} sown at once, "
            + $"{seen.ReapedTotal} reaped, {seen.FoodBuffered} food buffered at the farm");

        Assert.True(seen.PaintedAtMost > 0, "Nothing was ever painted for harvest.");
        Assert.True(seen.Cleared > 0, "No painted tile was ever cleared — D157's hole is still open.");
        Assert.True(seen.SownAtMost > 0, "Nothing was ever sown, so the golden watches no crop.");
        Assert.True(seen.ReapedTotal > 0, "Nothing was ever reaped.");
        Assert.True(
            seen.FoodBuffered > 0,
            "Nothing ever reached the farm's own store, so the run does not cover it.");
    }

    /// <summary>
    /// ⛔⛔ And the laborers never once took a tile of the farm.
    /// </summary>
    /// <remarks>
    /// <b>The seam itself, asserted over a live run rather than at the predicate.</b> D144's
    /// finding is that a rule tested only where it is decided is a rule nobody has tested — five
    /// guards asked <c>Accepts</c> and not one made a villager put anything down. So this counts
    /// the standing crop through twenty years of a village whose laborers are clearing ground
    /// all around it: if a field ever vanishes on a tick when no farmer reaped it, the brush has
    /// eaten the harvest.
    /// </remarks>
    [Fact]
    public void NoLaborerEverClearedAStandingCrop()
    {
        RunTheScenario(out Coverage seen);

        _output.WriteLine(
            $"{seen.ReapedTotal} tiles reaped by farmers, {seen.RottedOrTaken} lost to winter, "
            + $"{seen.VanishedUnexplained} vanished with nobody reaping and no winter");

        Assert.Equal(0, seen.VanishedUnexplained);
    }

    // ---------------------------------------------------------------

    private sealed class Coverage
    {
        internal int PaintedAtMost;
        internal int Cleared;
        internal int SownAtMost;
        internal int ReapedTotal;
        internal int RottedOrTaken;
        internal int VanishedUnexplained;
        internal int FoodBuffered;
    }

    /// <summary>
    /// A village with a farm, a field, and a wood painted for harvest right beside it.
    /// </summary>
    /// <remarks>
    /// <b>The fixture village, not the shipped cold start.</b> D143 rules that an unattended
    /// founding is supposed to die out, so a twenty-year scenario begun in an empty valley would
    /// be watching a settlement fail rather than watching two systems meet. The player's part
    /// here — a farmhouse, its ground, and a painted wood — is done once at the start and never
    /// reacted to, which is `PlayTheOpening`'s shape and is what keeps the run reproducible.
    /// </remarks>
    private static SimWorld RunTheScenario(out Coverage seen)
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        var coverage = new Coverage();

        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, reach: 2);

        // The wood beside the field, painted for harvest — the other half of the seam. Painted
        // in a ring OUTSIDE the farm's ground so the two layers are adjacent rather than
        // overlapping: work ground and harvest paint are different zones (D87) and a tile can
        // carry both, but the case that eats a harvest is the laborer walking past the field on
        // the way to a tree, which wants them to be neighbours.
        for (int dy = -6; dy <= 6; dy++)
        {
            for (int dx = -6; dx <= 6; dx++)
            {
                var at = new GridPos(farm.Tile.X + dx, farm.Tile.Y + dy);
                if (world.Map.Contains(at) && world.Zones.WorkGroundOwner(at) == 0)
                {
                    world.PaintHarvest(at);
                }
            }
        }

        int standing = StandingCrop(world, farm);

        // ⚠️ THE SEASON THE SYSTEMS ARE ABOUT TO RUN ON, SAMPLED BEFORE THE STEP — and this is
        // the harness bug that reads exactly like a broken feature. `SimLoop.StepOnce` runs the
        // systems and *then* advances the tick, so reading `Clock.Season` afterwards gives the
        // season of the tick that has not happened yet. Attributing the winter rot off that
        // reading reported **0 lost to winter and 344 vanished unexplained** — a harvest
        // apparently being eaten by the harvest brush, when what had actually happened is that
        // the guard was looking one tick to the right of the event.
        Season runningOn = world.Clock.Season;
        Season ranOnBefore = runningOn;

        for (int tick = 0; tick < config.TicksPerYear * Years; tick++)
        {
            int inTheFarmBefore = farm.Store[Goods.Wheat];
            loop.StepOnce();

            int sown = Sown(world, farm);
            if (sown > coverage.SownAtMost)
            {
                coverage.SownAtMost = sown;
            }

            if (farm.Store[Goods.Wheat] > coverage.FoodBuffered)
            {
                coverage.FoodBuffered = farm.Store[Goods.Wheat];
            }

            // A laborer taking a painted tile is what step C is for, and D157 records that
            // neither existing golden ever reaches that code. Counted from the villagers
            // rather than from the paint, because D127 made the paint a STANDING instruction
            // whose wood grows back — so the painted count is flat while the clearing happens.
            for (int i = 0; i < world.Villagers.Count; i++)
            {
                if (world.Villagers[i].State == VillagerState.Clearing)
                {
                    coverage.Cleared++;
                    break;
                }
            }

            // A tile of standing crop that went away this tick was either reaped by a farmer
            // (somebody is carrying it), taken by winter (`CropSystem` on the season turn), or
            // it is the seam this whole file is about.
            int now = StandingCrop(world, farm);
            if (now < standing)
            {
                int lost = standing - now;
                if (runningOn == Season.Winter && ranOnBefore == Season.Fall)
                {
                    coverage.RottedOrTaken += lost;
                }
                else if (SomebodyIsReaping(world, farm) || farm.Store[Goods.Wheat] > inTheFarmBefore)
                {
                    // ⚠️ Or the grain is already IN the farm: a tile beside the farmhouse is
                    // reaped and hauled in within one tick under clock B, and a farmer pre-empted
                    // the same tick (a hungry village fetches, D363) is fetching with empty arms.
                    coverage.ReapedTotal += lost;
                }
                else
                {
                    coverage.VanishedUnexplained += lost;
                }
            }

            standing = now;
            ranOnBefore = runningOn;
            runningOn = world.Clock.Season;
        }

        coverage.PaintedAtMost = world.Zones.HarvestTiles;
        seen = coverage;
        return world;
    }

    private static int StandingCrop(SimWorld world, Workplace farm)
    {
        IReadOnlyList<int> owned = world.Zones.WorkGroundOf(farm.Id);
        int standing = 0;

        for (int i = 0; i < owned.Count; i++)
        {
            if (SimWorld.IsStandingCrop(world.Map.TerrainAt(world.Zones.PositionOf(owned[i]))))
            {
                standing++;
            }
        }

        return standing;
    }

    private static int Sown(SimWorld world, Workplace farm)
    {
        IReadOnlyList<int> owned = world.Zones.WorkGroundOf(farm.Id);
        int sown = 0;

        for (int i = 0; i < owned.Count; i++)
        {
            if (world.Map.TerrainAt(world.Zones.PositionOf(owned[i])) == Terrain.Sown)
            {
                sown++;
            }
        }

        return sown;
    }

    /// <summary>Whether anybody at this farm is mid-reap or carrying a harvest home.</summary>
    /// <remarks>
    /// ⚠️ <b>Or carrying the grain in ANY state.</b> A farmer who finishes a reap and is pre-empted
    /// the same tick — the household nearly out of something, so `TryEmergencyRestock` sends them
    /// <c>FetchingFromStore</c> with the harvest still in their arms — is still the one who reaped
    /// it. Twenty years of the fixture never produced that tick until desire paths moved the
    /// walk's clock (D358), and the guard read a farmer's reap as the brush eating a crop.
    /// </remarks>
    private static bool SomebodyIsReaping(SimWorld world, Workplace farm)
    {
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];

            // ⚠️ Anybody carrying the grain, whichever seat they hold now (D385): the seasonal
            // pass can re-seat a farmer in the tick their tile came down (trap 23), and the
            // reaped tile then read as vanished while its wheat was in the arms of somebody who
            // had just stopped being a farmer.
            if (villager.Alive && villager.Carried[Goods.Wheat] > 0)
            {
                return true;
            }

            if (villager.WorkplaceId != farm.Id)
            {
                continue;
            }

            if (villager.State is VillagerState.Reaping or VillagerState.HaulingToFarm
                or VillagerState.HaulingToStore or VillagerState.TravelingToField
                or VillagerState.TravelingHome)
            {
                return true;
            }

            // ⚠️ Or a farmer standing in their own field with nothing in their arms (D385): a
            // reaper can be pre-empted the same tick by a fetch (the village fetches before it works). The seam this file is about leaves
            // a LABORER in `Clearing`, which is counted separately; a farmer beside their rows is
            // not it.
            if (villager.Alive && villager.Tile.ManhattanDistanceTo(farm.Tile) <= 4)
            {
                return true;
            }

        }

        return false;
    }
}

using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// The player says how much — <c>specs/stock-limits-and-laborers.md</c> (D62).
/// </summary>
/// <remarks>
/// The guard that matters most here is <see cref="AVillagePlayedWithoutLimitsIsTheVillageThatCameBefore"/>:
/// the whole control has to be a no-op until somebody uses it, or every number the economy
/// has been derived and measured against moves for a feature nobody switched on.
/// </remarks>
public sealed class StockLimitTests
{
    private readonly ITestOutputHelper _output;

    public StockLimitTests(ITestOutputHelper output) => _output = output;

    // Captured from the tree at 12a4e46, BEFORE stock limits existed — which is the only
    // moment those numbers could honestly be taken. A golden is worthless if it is recorded
    // from the code it is meant to be guarding.
    //
    // RE-TAKEN ONCE, DELIBERATELY (D77). The emergency restock changes what villagers do,
    // so it changes the history — that is the point of it, not a regression, and a golden
    // that survived a real behaviour change would be measuring nothing. Re-taken here in
    // its own commit, with the old values kept below so the move is visible rather than
    // silent. This is the ONLY sanctioned reason to touch these: if a change moves them
    // and cannot say why in one sentence, the change is wrong, not the golden.
    //
    //   before the restock (D77): fixture 6240348392465688561, shipped 7734052055491107200
    //   before the supply fix (D79): fixture 13156470216450962100, shipped 13143121898114073713
    //   before the room fix (D81): fixture 14798520869458526773, shipped 3491502518393071633
    //   before stone and tools (D82): fixture 11013974864926656020, shipped 3491502518393071633
    //
    // D79 moved them a second time and for a bigger reason: the fuel quota had been reading
    // firewood in WAREHOUSES, so a village whose fuel sat in a cart or a pile believed it had
    // none and put every spare hand on the chain forever. Correcting what the village can
    // see changes what it does, which changes its history. That is the golden working.
    //
    // D81 MOVED THE FIXTURE ONE AND NOT THE SHIPPED ONE, and the asymmetry is measured
    // rather than lucky. "Is there anywhere to put more food?" now asks every store that
    // takes food instead of only the granaries, so the two answers can only differ once a
    // village's food target climbs past its granary capacity — before that, both bars are
    // the target. Over fifty years the two answers differ on 681 of 24,000 fixture ticks
    // (2.8%, and the whole of the gap is the market's 95 spare units: bar 2945 against
    // 2850) and on 0 of 24,000 shipped ticks. So the shipped hash below is unchanged
    // because nothing about that run changed, not because it went unchecked.
    // D82 MOVED BOTH, and for a reason that is not a behaviour change at all: the state
    // hash now mixes EVERY good rather than three named ones, so two more numbers enter it
    // per store and per household the moment stone and tools exist — even where both are
    // zero. That is deliberate and it is the whole safety property: a good that is not
    // hashed is a good two different worlds can disagree about while reading identical
    // (D51). The founders' twenty tools are in there too.
    //
    // The refactor that preceded it — Stockpile becoming an indexed array — moved NOTHING,
    // which is what made it safe to do this on top.
    // D91 MOVED BOTH AGAIN, and for the plainest reason yet: the valley has stone and
    // iron in it now, terrain is in the state hash, so every village's fingerprint
    // changes on the first tick. Nothing about behaviour moved — nothing yet mines,
    // clears or spends either, and the seams are laid only over open grass so not one
    // tree or tile of water differs (SeamsTests.SeamsAreLaidOnlyOverOpenGround).
    //
    //   before the seams (D91): fixture 4673658241522176988, shipped 12610424914054256081
    //
    // ⭐ D96 MOVED BOTH, AND IT IS THE LARGEST BEHAVIOUR CHANGE ANY OF THESE HAS RECORDED —
    // because it is a conservation leak being closed rather than a rule being adjusted.
    // ArriveAt deposited a load into a store and zeroed the villager's arms without reading
    // what Stockpile.Add had ACTUALLY taken, so anything a full store refused ceased to exist.
    // Measured over these very fifty years: 17,451 food went into the granary's doorstep and
    // out of the world on the shipped config, 22,317 on the fixture.
    //
    // The consequence is a bigger, richer village, and it is measured rather than assumed:
    // food in stores 2,164 -> 3,640, population 29 -> 36, on firewood production that did not
    // move (6,654 ever cut -> 6,548) and with nobody frozen in either. It also required the
    // one change in StoreForTheLoad's ordering — room now outranks kind once the preferred
    // kind is full — without which a forager was still sent to a granary that could not take
    // the load. See specs/goods-on-the-ground.md §3.
    //
    // The goods now on the ground are hashed, but that is NOT what moved these: a village
    // that sets nothing down mixes nothing at all (GoodsOnTheGroundTests
    // .AVillageThatDroppedNothingIsHashedAsThoughTheGroundDidNotExist). What moved them is
    // that fifty years of history is genuinely different.
    //
    // ⭐ D102 MOVED BOTH AGAIN, and this one is the plainest of the lot: A HOUSE IS A
    // CONSTRUCTION SITE NOW. It used to take its timber straight out of the stores and set
    // HomePosition in the same tick; it is marked out, hauled to and worked on like every
    // other building, so a village fifty years old has built its houses on different ticks,
    // in a different order, with different hands. `specs/cold-start.md §7.1b` has carried
    // that inconsistency as open since Joe watched it, and this closes it.
    //
    // Also in here, and measured rather than assumed: builders now prefer what the PLAYER
    // marked over a house the village marked for itself (LabourAllocator.RankOf). Without it
    // the founding died — two house sites went in front of the woodcutter's hut, its timber
    // arrived at t364 against a winter starting at t360, and the shipped guard read 2 alive
    // and 2 frozen. With it the hut is back to t129/t172/t249, exactly where it was.
    //
    // ⭐ D108 MOVED BOTH AGAIN, and in one sentence: THE VILLAGE HAS A BUILDER'S HUT, AND A
    // CONSTRUCTION SITE IS AN ERRAND ITS CREW WALKS OUT TO RATHER THAN A PLACE ANYBODY IS
    // POSTED. Three things in that change the state hash, and all three are the point of it:
    // the founding gains a workplace, every site carries no seats and no workers, and builder
    // demand is the hut's seats rather than the sum of the sites'. Fifty years of a village
    // that builds that way is genuinely different history — which is these goldens working.
    //
    // Measured on the way in, because the cold start is the knife edge everything here dies
    // on: builders funded t121, hut logs t130, hut standing t173, staffed t241, first
    // firewood t251, against a winter at t360 — the same five ticks as before to within one.
    //
    //   before houses were built (D102): fixture 16616051083588314705,
    //                                    shipped 10176218336442890909
    // ⭐ AND THE VALLEY IS WOODED NOW (`forests-and-gathering.md` slice 1), which is the
    // plainest golden move of the lot: about 28% of the map is forest against the two stands
    // and fifty-odd tiles it had before. Homes are sited differently, laborers have vastly more
    // ground they could be asked to clear, and a village fifty years old has lived in a
    // different place. **The founding site keeps a four-tile glade** — measured, because
    // without it the pile stood at t67 instead of t1 and all four founders froze.
    //
    //   before houses were built (D102): fixture 16616051083588314705,
    //                                    shipped 10176218336442890909
    //   before the builder's hut (D108): fixture 16059676616951633422,
    //                                    shipped 15383236497282309390
    //   before the valley was wooded:    fixture 8100668875656351515,
    //                                    shipped 10300327615504873654
    //   before catchment was deleted:    fixture 7753167381277072647,
    //                                    shipped 3051795578767497062
    //
    // ⭐ RE-TAKEN FOR THE FENCE COMING DOWN (`forests-and-gathering.md §3`, D120), and the
    // one-sentence reason is: **a villager may now hold a job the ten-tile catchment used to
    // forbid, so who works where changes and everything downstream of it follows.**
    //
    // ⚠️ Worth recording because it is not what I expected: **the furthest commute anybody
    // actually holds is three tiles**, so no surviving villager is walking further than the
    // fence allowed. The hash moves anyway, because the fence also removed candidates during
    // matching — somebody previously left idle now takes a distant job, and fifty years of
    // that is a different village. A golden that moves for a reason you cannot state is a
    // wrong change; this one moved for a reason that took measuring to state correctly.
    // ⭐ RE-TAKEN FOR STEP C AND FOR TWO BUGS FOUND INSIDE IT (D152). These were already red
    // when this session opened — they carry everything step C did to the economy (D124–D141:
    // the sites retiring, regrowth, persistent harvest paint, the warehouse ceiling, the log
    // ambition) — and two more landed on top, both of which change every village whether or
    // not anybody sets a limit:
    //
    //   D142 — **every fell in the village was billing three times its own price.** The
    //          action's duration asked the mode rather than the errand, so from D137 a
    //          forester who walked to a tree and came home with logs was charged `PlantTicks`:
    //          12 ticks against a `cut_ticks` of 4. Fifty years of felling at the right speed
    //          is a different village.
    //   D144 — **firewood was destroyed once the woodyard filled.** `Add`'s return value was
    //          discarded, so every batch after a store filled ceased to exist. It goes on the
    //          ground now (D96's rule, which every other producer already had).
    //
    // D143, D145, D146, D148, D150 and D151 are NOT in these numbers, and it is worth saying
    // why: three were test-only, and the other three are controls that do nothing until the
    // player uses one — a met log limit, a felling toggle, a store filter — which is precisely
    // the no-op contract this guard exists to hold them to. **It held.**
    //
    //   before the sites retired: fixture 8652554140921204871,
    //                             shipped 2151271050042369210
    // ⭐ RE-TAKEN FOR THE BIRTH GATE (D153), and the one sentence is: **a house holds five
    // people instead of seven, and births no longer ask a family's own larder or its own
    // firewood.** Fifty years of a village that breeds on those terms is a different village.
    //
    // Measured before the change rather than after, which is what made it a decision: the two
    // deleted terms refused 6-10% and 0-1% of household-years against the granary term's
    // 42-70%, and **nobody starved or froze in any arm, before or after.** The cap moving 7 -> 5
    // is the part that does the work — it takes the shipped village from **dying out entirely
    // over 300 unattended years (final 0) to ending at 20**, still with nobody starving.
    //
    //   before the birth gate lost its household terms: fixture 15720299932978060475,
    //                                                   shipped 9131366701299548068
    // ⭐ RE-TAKEN AGAIN FOR THE FOOD GATE (D155): `birth_food_percent` 80 -> 60, so the village
    // has children sooner and fifty years of it is a different history.
    //
    // ⚠️ AND ONLY THE SHIPPED ONE MOVED, WHICH IS WORTH RECORDING RATHER THAN SHRUGGING AT.
    // The fixture's fifty years are byte-identical: it starts with buildings and a stocked
    // cart, so its granary clears the old 80% bar early anyway and lowering the bar changes
    // nothing it does in that window. The shipped file is a cold start — it spends those fifty
    // years near the bar, which is exactly the state Joe was playing when he asked why nobody
    // was having children.
    //
    //   before the food gate was loosened: shipped 16713992210504644002
    // ⭐ RE-TAKEN FOR THE WORKING AGE (D156): `adult_age` 15 -> 12, so an uneducated child takes
    // work three years earlier — and eats a full meal three years earlier too. Both arms move,
    // because that changes who is available for every job in every one of the fifty years.
    //
    //   before children worked at twelve: fixture 13172587746925380233,
    //                                     shipped 1066427617710206388
    //
    // ⭐ NOT RE-TAKEN FOR THE FARM (D162), AND THE REASON IS THE INTERESTING PART. The handoff
    // for that slice said in terms that **the goldens are supposed to move once a farmer sows**
    // — every crop step before it had been provably invisible, and that was expected to end. It
    // did not, and the explanation was measured rather than shrugged at: **neither of these
    // villages ever places a farmhouse**, so nothing sows, no `Workplace.Store` is ever written
    // to, and `LabourQuota`'s new arm takes zero hands because `FarmerSeatsWithGroundToWork` is
    // zero with no farm in the world.
    //
    // ⚠️ SO THEY ARE UNMOVED BECAUSE THEY DO NOT COVER IT, NOT BECAUSE IT IS A NO-OP — which is
    // D157's finding, restated by the very next slice. **A green golden can mean "not
    // covered".** What covers the farm is `FarmGoldenTests`, which paints, clears, sows and
    // reaps in one run and is the first guard in this suite ever to reach `NearestHarvest`.
    //
    // ⭐⭐ RE-TAKEN FOR THE JITTER (D163), AND THIS IS THE KIND OF MOVE THE GUARD EXISTS FOR.
    // **A villager who came in to get warm now stays until they are warm.** Since D45 anyone
    // reaching a hearth still carrying logs was flipped straight back to `HaulingToStore` and
    // walked out on the next tick — one tick at the fire, every time, for the whole of every
    // winter — so nobody with their arms full ever thawed at all. Fifty years of villages that
    // warm up properly is a different fifty years: they spend ticks indoors they used to spend
    // walking, their loads arrive later, and every downstream decision follows.
    //
    // **⭐ It is also the answer to the question the farm slice left hanging.** D162 recorded
    // these two as *unmoved because they do not cover the farm* — and one commit later they
    // moved for a change that touches every villager in every winter, which is the same guard
    // saying the opposite thing correctly both times. That is what a golden is for: it is
    // silent about what it does not reach and loud about what it does.
    //
    //   before the jitter was fixed: fixture 11001298307494045081,
    //                                shipped 10000897820648583606
    //
    // ⭐ RE-TAKEN FOR THE FETCH (D166), and the one sentence is: **nobody walks to a store for a
    // trivial amount any more, and a fetch fills the armful instead of coming back for the
    // firewood.** Both reach every household in every village, which is why these two moved and
    // why the fix was worth making — measured over thirty years, fetch legs fall 153 → 81 and
    // tile flips 211 → 143, with the population identical and nobody starving or freezing.
    //
    //   before "worth the trip": fixture 17969363278213194222,
    //                            shipped 17964703903020390741
    //
    // ⭐⭐ RE-TAKEN FOR PER-SITE YIELD (D178) — AND THE REASON IS NOT THE ONE THE SPEC EXPECTED,
    // WHICH IS WORTH THE THREE LINES. `per-site-yield.md §6` predicted these two would NOT move:
    // **neither village ever places a farmhouse** (D162), so nothing here reaches the crop yield
    // or the sowing cap. That reasoning was right and it was not the whole story.
    //
    // **They move because soil does.** `StateHash` mixes the map into every village hash, so a
    // change to the ground moves every history in the game whether or not anybody farms it. The
    // spec asked the question in advance and said *"if they do, that is a finding, not a
    // nuisance"* — this is the finding, and it is D157's rule from the other side: **a golden is
    // silent about what it does not reach and loud about what it does**, and what these two
    // reach is the valley itself.
    //
    //   before ground was worth going to: fixture 13985157942708541633,
    //                                     shipped 17566836300829537614
    //
    // ⭐⭐ RE-TAKEN FOR THE PROFICIENCY SUBSTRATE (D181), AND THIS ONE MOVED WITHOUT ANYBODY
    // DOING ANYTHING DIFFERENTLY — which is the opposite of every re-take above it and is worth
    // the paragraph. Villagers now carry what they have put into each trade, it is hashed, and
    // it grows from the first tick. **Nothing reads it**: no behaviour anywhere consults skill
    // until landing 2. So these two moved for the counters alone.
    //
    // **That is asserted rather than claimed** — `SkillTests.FiftyYearsOfVillageAndOnlyThe-
    // CountersMoved` recomputes these same two runs with `StateHash.ComputeIgnoringSkills` and
    // gets the two numbers directly below, byte for byte. If a future change to the substrate
    // makes somebody walk somewhere different, that guard goes red and this one stays green,
    // which is the whole point of having both.
    //
    // ⛔ AND IT IS WHY `skills-catalog.md §11.2.1`'s *"provable no-op: goldens unmoved"* was
    // corrected rather than the guard weakened. Hashing new state that grows and keeping a
    // state-hash golden byte-identical are mutually exclusive; the spec had reasoned by analogy
    // from `crops-and-orchards.md`, where the generator never produces the new terrain values.
    //
    //   before people got better at things: fixture 18149215200660116896,
    //                                       shipped 2960234095731849111
    //
    // ⭐⭐ RE-TAKEN AGAIN, SAME DAY, FOR SKILL DECAY BEING DELETED (D183, Joe: *"let's give to
    // the player, not punish or decay"*). Proficiency now only ever goes up, and it carries a
    // second counter — the honest calendar ticks the panel quotes, beside the weighted work
    // mastery reads, because a tick out on the job is worth more than a tick waiting for one.
    //
    // **Still nobody doing anything differently.** `ComputeIgnoringSkills` returns the same two
    // numbers it did before ANY of this landed — 18149215200660116896 and 2960234095731849111 —
    // so both re-takes today moved these for the counters and for nothing else.
    //
    //   before decay was deleted: fixture 4887770829745874605,
    //                             shipped 5305142457694342096
    //
    // ⭐⭐ RE-TAKEN FOR MASTERY BITING (D187) -- and this is the FIRST skill re-take that is a
    // real behaviour change. Landings 1 and 2's earlier moves were counters; this one is people
    // working faster. A master takes half the ticks over an action, rounded up, so fifty years
    // of a village whose founders got good at things is a genuinely different fifty years --
    // measured at 23 alive against 29 on the shipped seed at a century.
    //
    // ⚠️ `SkillTests.FiftyYearsOfVillageAndOnlyTheCountersMoved` still asserts the OLD values
    // through `ComputeIgnoringSkills`, posed with the bonus at zero -- so the claim that the
    // substrate alone changes nothing is still standing, and still checkable, beside this.
    //
    //   before mastery bit: fixture 17883694128790877833,
    //                       shipped 15628752506897642520
    //
    // ⭐⭐ RE-TAKEN BECAUSE THE MARKETER STOCKS THE MARKET (D197,
    // `storage-and-distribution.md §14.8`). A marketer now carries goods to the market's own
    // store in slack time, so goods sit in a different building and every history downstream
    // differs.
    //
    // ⚠️ THIS MOVED **EVERY** VILLAGE GOLDEN, NOT JUST THE FARM'S — unlike D194 the day before,
    // which moved only the seam. The reason is worth keeping: **every village in the suite has a
    // market in it**, where only one of them plants a farmhouse. *Silent about what they do not
    // reach, loud about what they do* (D157, D162) — and this one they all reach.
    //
    //   before the market was stocked: 11057161405161342300
    //
    //   before the market stopped being a dumping ground (D199): 5407508656652631583
    //
    // ⭐⭐ RE-TAKEN BECAUSE A VILLAGER'S ARMS ARE HASHED BY INDEX (D211) — the arms were the one
    // stockpile in the game D82 never reached, and `MixVillager` named three carried goods where
    // it now mixes the whole load. **Measured: restore the three lines and every moved golden is
    // byte-identical again**, so this pair moved for the hash's shape and not for the village.
    // An unattended fifty years paints no seam, so nothing here ever clears one.
    //
    //   before the arms were hashed by index: 10819177739606102446
    //   before the fixture ate what the game eats (D223): 14143951607031863889
    //   before the village knew things (D225): 9257222241184385915
    //   before the founding master had to earn it here (D227): 4920274858378762864
    //   before the village was allowed to rest (D250): 12773056701491009975
    //   before the founders were mourned (D252): 12629455119177359054
    //   before the huts were capped at two (D262): 5042347838377458292
    //   before the builder's hut was capped at three (2026-08-30): 8070719233468439432
    //   before the fire got hungrier (2026-09-01): 15019749670195753039
    //   before winter cost 20 in the fixture too (2026-09-01): 3963224460235965406
    //   before job-holders rested in spells (2026-09-02): 3512506285116327781
    //   before fishing added a seventh good (2026-09-02): 18088862711615675308
    
    // ⭐ MOVED 2026-09-03, ONE REASON FOR ALL FIVE GOLDENS IN THE SUITE: **the state hash
    // became sparse over goods.** `MixStore` and the household's lifetime-produced loop both
    // mixed a zero for every catalogue slot, so ADDING A GOOD CHANGED THE HASH OF EVERY VILLAGE
    // THAT HAD NEVER SEEN IT — `Meat` and `Leather` moved five goldens belonging to valleys with
    // no hunter in them. Both loops now mix (slot, amount) pairs for non-empty slots only, which
    // is the shape every other control in that file already used. **A catalogue can grow for
    // free from here**, which matters because Joe has asked for several kinds of game meat.
    // `AGoodNobodyHoldsDoesNotChangeTheHash` is the guard that says so.
    // Were 5305272553712677516 (fixture) and 3152227146507966874 (shipped).
    // RE-TAKEN (D344): the river is wider and the forest clumps are round rather than
    // Manhattan diamonds. Shapes only — both changes are draw-neutral, so every seed keeps
    // its founding site, soil and seams. See `MapGenerationTests.GoldenMapHash`.
    // RE-TAKEN (D354): a villager's position is a `Point` and hashes as raw fixed-point bits
    // where it hashed as two tile ints. Proved first with the tile still mixed: every guard
    // byte-identical, so the village did not move — the fingerprint's shape did.
    // RE-TAKEN (D356): villagers walk straight lines across the tile route now, so mid-walk positions
    // are off tile centres and the leg is hashed. The D211 proof is not available for this one — a
    // reader asking `Tile` mid-walk can see a different tile than the staircase gave — so the proof
    // is outcomes: population and food over sixty shipped years within noise, and the clock pins.
    // Was 12530049132124308337; before D354, 111552278507413873.
    // RE-TAKEN (D358) — desire paths. Was 3707818765402790126.
    // RE-TAKEN (D360) — the wear's units and thresholds. Was 8696606774546397412.
    // RE-TAKEN (D361) — clock B. Was 2446761918259013976.
    // RE-TAKEN (D362) — paths and buffers. Was 6620710744463477554.
    // RE-TAKEN (D363) — foraging cut 40%; the fixture's derived yield 132 → 79. Was 6175824268791431883.
    // RE-TAKEN (D365) — a winter costs 24 a home, burned on the winter's beat. Was 11758015511369690769.
    // RE-TAKEN (D371) — a heap is fetched only for a good with a reachable shelf, one walker a heap. Was 13283593437676098010.
    // RE-TAKEN (D372) — the market is a shop: no deliveries, half a larder then back to target, one fetcher at a time, the counter first. Was 4452624815348043747.
    // RE-TAKEN (D373) — a villager stands on the hut for the tick they clear it. Was 6063056430692497952.
    // RE-TAKEN (D391) — tools: the founders' twenty in the warehouse, fetched and worn, a quarter
    // more on every gather with one; twelve fixture seeds × fifty years 201 / 222 / 0 → 218 / 238 / 0.
    // Was 9897404666935308282.
    // RE-TAKEN (D396) — footpaths fade slower (decay 6 → 4); six fixture seeds × fifty years hold
    // 424 path tiles against 366, alive 48 → 45 and starved 10 → 16 (two marginal seeds flipping,
    // D360's noise). Was 1405808184657301407.
    // RE-TAKEN (D399) — nobody produces food for their own larder (Joe's call), and the
    // village produces for its cupboards as well as its shelves; a larder has walls at 400. Was 9533260203811408204.
    // RE-TAKEN (D406) — fences are walls with one gate a plot (`fences-as-walls.md`); plots are 3 deep and spaced by neighbour; nothing is built or painted on a yard; a leg never grazes a fence post and ends where it ends (LineOfSight's corner overrun). Joe: "let longer walks be the price of fences." Was 7985778814479655621.
    // RE-TAKEN (D407) — firewood is split only for what the homes want (a limit counts the heaps), the last logs burn, loggers fell only what the stores lack, a fetch takes what the larder has room for, and a mixed armful's remainder goes on to a store that takes it (Joe: firewood was "a non-factor"). Was 4610569127384925856.
    // RE-TAKEN (D412) — homes are sited path-first at any angle (`organic-housing.md §9`, Joe: "organic housing, and NOT uniform rows of housing"): a house faces its path to the 1/64 turn, its yard is the turned house plus a hashed reach walled on tile edges, and the site is priced for its setback, its gap and the walk round its own yard; a finished house no longer teleports its family to the door; and an emptied store stays closed until the player opens it (D413). Was 12200356494293742937.
    // RE-TAKEN (D414) — walkers keep to the path the route takes (a shortcut may not put more feet on grass than the route it cuts) and wear stops at path_wear_ceiling 130 (`desire-paths.md §3.6`, Joe: "thinner walked paths"): the walks and the wear moved. Was 3459576586681051924.
    // RE-TAKEN (D417) — the market is stocked to 100 a household, not 40 (`market_stock_per_household`, Joe: "I want markets that visibly carry more stock"): the marketer's errands and the seats moved. Was 11240235022264512335.
    // RE-TAKEN (D422) — a top-up ends with the trip that fills the larder, a fetch takes no more food than the larder's room, and a load a housemate is carrying home counts as held (`storage-and-distribution.md §14.15`, Joe's larder loop: "ship all three parts"). Was 14044782459210154740.
    // RE-TAKEN (D424) — a step treads every tile it passes over, not only the one it lands on (`desire-paths.md §3.1`, Joe's broken lane: "can they be a smooth path?"). Was 16869094493736697901.
    // RE-TAKEN (D429) — a tool takes a third off the action it begins, multiplied with mastery and rounded once, beside the quarter on yield it already added (`tools-and-the-smith.md §3.4`, Joe: "tool bonus on ticks"; measured, ticks alone was half of yield alone, so both ship). Was 5415604316536691191.
    // RE-TAKEN (D434) — the quarry's seams (`quarry.md §3.1`, D434): eight more stone seams and two more iron seams placed by hash, never nearer the village than their ring, and every iron seam grown until it holds 50 — no draw added, the woods and the soil unmoved (`TheQuarrysSeamsMovedNoForest`). Was 10566009934355736869.
    // RE-TAKEN (D463) — steady pace, the stutter (`gridless.md §8` slice 6, Joe: "A: steady pace"): a walker spends one tick of a leg's unrounded cost a tick and carries the rest into the next leg, the last leg ends on the place they will stand, a leg is priced by its own route tiles' entry costs (the step off a building had cost nothing), and one tick's walk is shared by every journey begun in it. Was 12867089049702086509.
    // RE-TAKEN (D466) — naming stopped taking a draw (`names-and-birthdays.md §3`, D465): a first name is hashed from the seed and the villager's id, so every founder's and every child's lifespan and rhythm come from a different place in the stream, and a founding household's rhythm is drawn once and stepped per adult. ⭐ PROVEN TO BE THE ONLY REASON: with the name's draw and the old per-adult rhythm put back, the old value passes. Was 15302089214904952785.
    // RE-TAKEN (D468) — birthdays (`names-and-birthdays.md §5`, D468): a villager is a year older on their own birthday, not at New Year — founders born at a hashed point in the year before the founding, so they come of age, slow and die of old age on their own days — and the fingerprint mixes the birth tick and no longer the age it is derived from. ⭐ PROVEN TO BE THE ONLY REASON: with New-Year ageing, no founder offset and the old (age, birth year) mix put back, the old value passes. Was 4226460949732486368.
    // RE-TAKEN (D469) — each household tries for a child on a day of its own (`names-and-birthdays.md §5`, D469, Joe: "spread births through the year - each household has its own day"), so the village's children arrive across the year rather than all at its turn. ⭐ PROVEN TO BE THE ONLY REASON: with every household asked at New Year again, the old value passes. Was 17228729670400968405.
    // RE-TAKEN (D473) — per-stage seeds (`seeded-map-generation.md §13`, D473): each stage of the valley draws on a stream of its own, seeded from the run's seed through splitmix64, so every valley is generated anew — and the soil is no longer drawn or hashed (D470). Was 15384670967182429752.
    // RE-TAKEN (D475) — the seams are found, not placed (D475, Joe: "stone and iron nodes look planned and symmetrical"): each seam drawn into a sector of its ring with a drawn phase, angle, reach and size, painted as an outcrop, not a diamond — the stone and iron stages only, and the woods that grow round them. Was 6756984149169340031.
    // RE-TAKEN (D498) — every tile a building covers is cleared and waited on, not the one it is filed under, and a house is never sited on a stone or iron seam (`footprints.md §7`, `organic-housing.md §3.3`, Joe: "yes" / "houses go round seams the way farms now do"): the far half of every house fells its tree before work goes in. Was 8205114029936109547.
    // RE-TAKEN (D529) — the meal's phase (`skills-catalog.md §3.5a`, Joe: "stop and go - they were eating" / "Yes"): a founder's first hunger is held off for their place on one meal interval instead of starting at the rhythm (ticks written as hunger points, under one tick's worth), and a child starts at a hashed place on the cycle — so the founders no longer eat, and stand still for it, on the same tick. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (3b675ec) holds the old value and this is its only sim change. Was 8954345765606684111.
    // RE-TAKEN (D537) — the armful and the meal (`armful-and-meals.md`, Joe: "armful 80", "6", "everyone", "proceed with every 4¼ days at 6 a meal"): `carry_capacity` 40 → 80, `hunger_per_tick` 7 → 5, `eat_threshold` and `eat_reduces_hunger` 80 → 85 and `food_per_meal` 4 → 6 (a meal every 17 ticks), the village fixture following the game. Proven the only reason: the parent commit (f3decb0) holds the old value with the suite green, and this commit's sim-facing change is those numbers. Was 11828556488198516637.
    // RE-TAKEN (D543) — stone and iron across the whole valley (`seams-revisited.md`, Joe: "more variety, more frequency across the whole valley", "wider range", shapes "all of the above", iron "a little closer"): the near seams draw a shape and heading each (so the rings' later seams lie elsewhere), the iron ring comes in 26 -> 22, and valley-wide seams are laid after them on the same stages. Water is unchanged in every valley. Proven by the parent (c4c772b + b4db88c, docs only) holding the old value with the suite green. Was 686603967521758927.
    // RE-TAKEN (D554) — building condition (`building-condition.md §4.1`, D552–D553, Joe: "yes to all"): every standing thing is stamped with the tick it was raised and last mended, and both stamps are hashed — nothing reads them yet. ⭐ PROVEN TO BE THE ONLY REASON: with the thirteen new mix lines switched off, the old value passes (22 of 22 golden guards green). Was 13092297679144213687.
    // RE-TAKEN (D555) — building condition, commit 2 (`building-condition.md §4.3–4.5`): at each season's turn the village raises a repair site for what is worn and closes what has fallen in, and the builders mend — the first repairs land at Year ~7. ⭐ PROVEN TO BE THE ONLY REASON: with the season's walk short-circuited, the old value passes (65 of 65 golden and determinism guards green). Was 5345712685538059206.
    // RE-TAKEN (D565) — the nomads (`nomads.md §4.1`): a band knocks in a spring of Year 8–12 by the seed's hash, waits unanswered through the summer and moves on at the autumn turn; the count of bands and the waiting band are hashed. ⚠️ This line was not written when the value was re-taken (4004a49); added at D572 from `git show 4004a49^`. Was 16819246238167576602.
    // RE-TAKEN (D572) — the switch is the permission (Joe, D572: *"if nomads are on, that is the permission"*): a band that knocks settles that tick, so this village gains a family in Year 8–12 and the waiting band is no longer hashed (0x6F retired). ⭐ PROVEN TO BE THE ONLY REASON: with `nomads_first_year_floor` 0 in the fixture and the shipped file, every one of these reads its pre-D565 value — the sim with no nomads at all is byte for byte what it was before D565, across D565–D572. Was 12236070833949449948.
    // RE-TAKEN (D601) — the market stocks its emptiest shelf first (Joe, D601: the good furthest below its counter limit as a share, ties to the nearest store — cost-first let the nearest good win every trip). ⭐ PROVEN TO BE THE ONLY REASON: with that one comparison put back to cost-first, the old value passes (73 of 73 golden and determinism guards green). Was 18077535368486915593.
    // RE-TAKEN (D602) — builders spread across the queue (Joe, D602: each takes the first site nobody else serves, surplus only behind the head; `Villager.ServingSiteId` hashed sparsely). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (0b91211, D601) holds the old value with the suite green, and this is its only sim change. Was 15494584510038838764.
    // RE-TAKEN (D603) — Joe's seat defaults (D603: forester 2, now stated; forager 3; farmhouse 3). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (9aea43a, D602) holds the old value with the suite green, and this is its only sim change. Was 11303534331429093217.
    // RE-TAKEN (D612) — the market holds 8,000 and keeps 1,000 of each good it knows, its limits its split (D612, Joe's D607 notes: no longer 100 a household, and the half-for-food rule gone at a market), so the marketer's loads and the households' fetches land differently. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (de2b491, D611) holds the old value with the suite green, and this commit's only sim change is the market's. Was 13986730816975584371.
    // RE-TAKEN (D625) — doors, the behaviour commit (D622–D625, `doors.md §11`), folded at Joe's word (D623: *"fold commits 2, 3 and 4's sim changes into one behaviour commit … goldens re-taken once"*): doorsteps kept clear, walks and catchment through the door, the founding's and an unmarked building's facings, a farmhouse, a barn and the cart with no door, the door priced into the economy (`DoorTiles`, `gather_yield` 123 → 135), the hay put out nearest the barn, a tend that would outlast summer not begun, and the three bugs the change surfaced (an emergency sent a villager whose arms were full, the re-founders' cart food was never counted in, a door opened into a pocket beside the founding site). ⭐ PROVEN: the parent commit (b10667c, D621) holds the old value with the suite green (1837 / 0 / 5), and every value here was read twice, identical. Was 10707258848844381306.
    // RE-TAKEN (D682) — `workshop_unlock_logs` 2,500 → 1,500 (Joe, after playing Slice W, 2026-11-04: *"it took me too long for
    // the workshop. bring it down to 1500"*): this village fells 1,251 logs by Year 40 and 1,701 by Year 50
    // (`workshop-and-the-carpenter.md §4.1b`), so it now learns the workshop around Year 45 — the hashed flag `WorkshopLearned`
    // and `LearnedByDoing`'s stop. ⭐ PROVEN TO BE THE ONLY REASON: with the crossing alone switched off in `SimWorld.Felled`
    // (`&& Tick == ulong.MaxValue`), the old value passes. Was 17390278967619327199.
    // RE-TAKEN (D721) — the stone cottage is learned on the family tree (`house-tiers.md §4.4`, D721: the 3rd generation
    // born + 20 people held); this village crosses it in Year 30 (25 alive at the peak by then), and `CottageLearned` is
    // hashed (a tag byte). ⭐ PROVEN TO BE THE ONLY REASON, AND THE BYTE ALONE: with the crossing switched off (`&& Tick ==
    // ulong.MaxValue` on the latch's `if`) the old value passes — and so it does with the crossing on, its moment raised,
    // and only the two tag bytes unmixed: the earlier `LearnedByDoing` sets `ShownTheTechTree` years before the workshop
    // would have, and by Year 50 it is set either way; nothing the village does changes (Build homes as stays Cabin). Was
    // 2460416229105199918.
    // RE-TAKEN (D779) — every household walks for its water — with no well nearer, to the river bank (`water-need.md §5` step 3) — at Joe's jar of 120. ⭐ PROVEN BY ABLATION: with the bank never offered (`TryDrawWater` reading no `NearestBank`) the old value passes. Was 2939480164378330515.
    // RE-TAKEN (D780) — the founders start with a full jar (`water-need.md §5` step 4), so their first trips come forty days later. ⭐ PROVEN BY ABLATION: with the founding's jars started empty the old value passes; the dry sentence changes no state. Was 5505396747410913982.
    // RE-TAKEN (D782) — a jar is low at five days' drink (`water_low_days`), not "less than a day's" (which at a jar of 120 was only ever empty), and the trip is asked whenever an adult stands at their door, not only where a rest began (Joe: "any time at home"). ⭐ PROVEN BY ABLATION: with D781's rule put back (no ask at home, "less than", one day) the old value passes; the D782 commit's other sim change, the unhoused sentences, changes no state. Was 5003805206828685583.
    // RE-TAKEN (D804) — contentment is hashed (W2 step 4: its tallies, causes and seasons unsettled, sparsely), now the births gate reads it. ⭐ PROVEN BY ABLATION: with those fields unmixed the old value passes, and with the longer wait off (`contentment_birth_interval_percent` 100) the new one is unchanged — the hash moved, the village did not. Was 5890220585761650289.
    // RE-TAKEN (D825) — barley is learned when the foragers have gathered `barley_unlock_forage` (5,000), a tag byte in the hash and Lore introduced (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate set out of reach (`barley_unlock_forage` 2147483647) the old value passes. Was 248758319083502010.
    // RE-TAKEN (D908) — the cemetery's gift is owed at a village's first death (W4, `cemetery.md §5.1`), a tag byte in the hash. ⭐ PROVEN BY ABLATION: with that one line unmixed the old value passed; nothing else in steps 1–3 moved it.
    // RE-TAKEN (D910) — W4's two contentment causes (`cemetery.md §7`): this unattended village never builds a cemetery, so a family with a death minds it until somebody buries them, which is never. ⭐ PROVEN BY ABLATION: with the two rows taken out of the data and the code's defaults, the old value passed.
    // RE-TAKEN (D1189): a child's errand no longer keeps an able adult home (`storage-and-distribution.md §14.9.1`); ⭐ proven by ablation, the child holding the claim again puts the old value back. Was 15826136728274773994.
    private const ulong FixtureFiftyYearHash = 2632743174554404785UL; // 10876836067416135372 until a new house stood only where it keeps a yard and reaches over nobody's (D1398, Joe's *"Yes, fix it"*; proved by ablation: the smallest yard at 0 and the reach left to the seams give this back exactly); 8869265183915032138 until the orchard was learned at 25,000 gathered, not 20,000 (D1382, Joe's *"year 30"*; proved by ablation: the number set back gives this back exactly); 12308076749552498492 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 4294133935559302235 until the widowed paired again and orphans taken in (D1372, proved by ablation: both off give this back exactly); 5759616423549024221 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 3225887510140813837 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): A (a builder's load goes to the site first) and B (a second builder fetches only what is still owed) each move it alone, D and E move nothing — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly; 14732692976119019478 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 12269231814030065059 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 14980359564159396464 until the place a technique was first worked out was hashed (D1179, `building-history.md §8.3`, piece 2 of Joe's Willowdale note 14, his *"Start part 2"*): this village works a technique out at a workplace, and Remove now reads where — ⭐ PROVEN BY ABLATION: with the `0xBB` mix out every hash this piece moved gives back exactly its value before; 5370720043379289171 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 10417742755263607721 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns ⭐ RE-TAKEN (D1236, 7C, `orchards-bees.md §7`): this village gathers 20,000 from the wild and learns the orchard — the latch's `0xCA` byte and the seven starting limits enter the hash. PROVEN BY ABLATION, TWICE: the learning switched off gives the old value back; the learning on with only the byte and the limits unmixed gives it back again — nobody does anything differently. Was 3748477478499953182.
    //
    // ⭐ THE SHIPPED ONE ALONE MOVES FOR THE CONSUMPTION CHANGE (D189, Joe): food_per_meal
    // 5 -> 4 and firewood_burn_interval_days 4 -> 3. The FIXTURE hash above is untouched,
    // correctly -- `VillageFixtures.Village` derives its own economy and never reads the
    // shipped file's two numbers, so this pair moving apart is the two configs being two
    // configs rather than drift.
    //
    //   before eating less and burning more: shipped 16062803390206118870
    //
    // ⭐⭐ RE-TAKEN FOR THE MIXED FOUNDING AND THE SEEDED RHYTHM (D190) — Phase 3 landing 3, and
    // the commit that discharges D28. The founders arrive as a master, a journeyman and two
    // novices with seeded trades, and every villager is drawn a personal rhythm at birth that
    // sets their first step and their first hunger a little apart from everybody else's.
    // **No two founders run the same program from tick 0**, so fifty years of village is a
    // different fifty years from the first tick onward.
    //
    //   before the founders were people: fixture 5402933120067190351,
    //                                    shipped 16150256378240105365
    //
    // ⭐ RE-TAKEN FOR ELDERS EATING A DEPENDANT'S SHARE (D191, Joe). An elder used to eat a
    // full adult portion while producing at vigour_min_percent -- not as a ruling about
    // ageing, but because MealCostFor had one branch and it tested for Child. Fifty years of
    // a village whose old people eat half is a different fifty years.
    //
    //   before elders ate like children: fixture 2925726946142789484,
    //                                    shipped 9133620442171355746
    //
    // ⭐ RE-TAKEN FOR A FIVE-DAY THAW (D192, Joe: "fire warm up should be much faster"). A
    // hearth used to give back exactly what open ground took, so coming back from the brink
    // was fifteen days -- half a winter spent thawing. It is five now, so villagers spend
    // materially more of every winter working and fifty years of that is a different fifty.
    //
    //   before the fire got warmer: fixture 18174430941982640321,
    //                               shipped 7791088175599810974
    //   before the market was stocked: 15960035659211257615
    //   before the market stopped being a dumping ground (D199): 14089077723027009078
    //
    //   before the village obeyed sooner (D200): 6025855613246143038
    //   before the village taught its young (D202): 9543702176106421225
    //   before the arms were hashed by index (D211): 8020065647695876691
    //   before the village knew things (D225): 7401438735914669492
    //   before the founding master had to earn it here (D227): 2484458184593448340
    //   before the village was allowed to rest (D250): 6906044992716880690
    //   before the huts were capped at two (D262): 2864896199077825277
    //   before the builder's hut was capped at three (2026-08-30): 778583940525783184
    //   before the fire got hungrier (2026-09-01): 7526008860437144418
    //   before job-holders rested in spells (2026-09-02): 13822301328619150389
    //   before fishing added a seventh good (2026-09-02): 801842139213225914
    //   before a villager held a Point (D354): 5668752618904500719
    //   before villagers walked straight lines (D356): 7968212936318456319
    //   before the ground remembered where people walk (D358): 16668249421764494515
    //     — worn tiles are cheaper and a leg's ticks follow them (Joe: "paths should be cheaper /
    //     should increase speed"), the wear is hashed, `fish_yield` 300 → 400 by D288's method, and
    //     a trader's load stops at what the village needs of the market. Proof is outcomes: twenty
    //     fixture years, the same 12 people, 6.8% less time walking, food within 4%.
    //   before the paths faded slower and drew slower (D360): 7055419018953299020
    //     — Joe, playing: "paths fade too quickly … 50% longer to fade and 25% longer to draw". A
    //     step is 3 wear now, decay 11 a season, worn at 48, packed at 150; the wear is hashed. The
    //     valley clock pin did not move.
    //   before clock B (D361): 4233992956325905852
    //     — Joe: "clock b". A leg costs the distance it actually is (straight length × the route's
    //     average cost), so a diagonal is shorter than its staircase; the Phase 0 pins hold by
    //     geometry and the valley pin moved (the first gathering trip at 15, not 17). Proof is
    //     outcomes: twelve shipped seeds over fifty years, 281 people against 274, food +2%.
    //   before paths came sooner and the spare hands emptied the huts (D362): 14154869473835624746
    //     — Joe's play of clock B: worn at 30, packed at 100, decay 6, a grace of 24 under the line
    //     (path_holds_for), the class priced and drawn; a buffer holding an armful of food is worth
    //     clearing whenever a store has room and the spare hands carry it (ClearingABuffer, a new
    //     state — the enum grew, so every villager's state hashes one further along).
    //   before foraging fed a couple instead of a family (D363): 14453852414769362964
    //     — Joe: "foraging gives too much food now. drop it 40%." gather_yield 145 → 87; the
    //     economy's floor re-based from three dependants to one, by his call. Six shipped seeds
    //     over fifty years: 145 people → 95.
    //   before a winter cost 24 firewood a home (D365): 10566152339382430818
    //     — Joe: "increase the amount of firewood each home consumes per winter by 30%". Three
    //     logs every four days (24, +20% — the grid's nearest under his number), and the hearth
    //     now burns on the winter's first day and every interval after, as the economy counts.
    //   before a heap was fetched only for a good with a reachable shelf, one walker a heap
    //     (D371): 3633342692540801636 — Joe's year-41 log had eight villagers cycling at a full
    //     granary's door for a heap of fish beside a heap of leather, nobody picking anything up.
    //   before the market was a shop (D372): 16905550498648611272 — no home deliveries, a
    //     household fetches at half a larder and tops up to target, one fetcher at a time, and a
    //     villager carrying the firewood home is not sent back for more.
    //   before a villager stood on the hut for the tick they cleared it (D373): 7258003421251289401.
    //   before tools wore and the smith existed (D391): 12408667623076758325 — the cart's twenty
    //     are taken into hands, wear one use an action, and add a quarter to what an action
    //     brings in; the shipped opening read 78 / 116 / 31 without tools and 98 / 133 / 19 with.
    //   before footpaths faded slower (D396): 7275135838661862946 — decay 6 → 4, Joe's number
    //     from his QA pass; the yearly re-price keeps more of the lanes.
    //   before nobody produced for their own larder (D399): 18023434392071687963 — and the
    //     village began producing for its cupboards as well as its shelves; a larder has walls.
    //   before fences became walls (D406): 1017578343772418148 — fences are walls with one gate a plot (`fences-as-walls.md`); plots are 3 deep and spaced by neighbour; nothing is built or painted on a yard; a leg never grazes a fence post and ends where it ends (LineOfSight's corner overrun). Joe: "let longer walks be the price of fences."
    //   before firewood became a factor (D407): 4997044733819871548 — firewood is split only for what the homes want (a limit counts the heaps), the last logs burn, loggers fell only what the stores lack, a fetch takes what the larder has room for, and a mixed armful's remainder goes on to a store that takes it (Joe: firewood was "a non-factor").
    //   before homes were sited path-first at any angle (D412): 13929426755288217303 — homes are sited path-first at any angle (`organic-housing.md §9`, Joe: "organic housing, and NOT uniform rows of housing"): a house faces its path to the 1/64 turn, its yard is the turned house plus a hashed reach walled on tile edges, and the site is priced for its setback, its gap and the walk round its own yard; a finished house no longer teleports its family to the door; and an emptied store stays closed until the player opens it (D413).
    //   before walkers kept to the paths and wear had a ceiling (D414): 15592398038866525312 — walkers keep to the path the route takes (a shortcut may not put more feet on grass than the route it cuts) and wear stops at path_wear_ceiling 130 (`desire-paths.md §3.6`, Joe: "thinner walked paths"): the walks and the wear moved.
    //   before the market was stocked to 100 a household (D417): 2961155205934716277 — it was 40 (`market_stock_per_household`, Joe: "I want markets that visibly carry more stock"): the marketer's errands and the seats moved.
    //   before a top-up ended with the trip that fills the larder (D422): 11395883105451251724 — a top-up ends with the trip that fills the larder, a fetch takes no more food than the larder's room, and a load a housemate is carrying home counts as held (`storage-and-distribution.md §14.15`, Joe's larder loop: "ship all three parts").
    //   before a step trod every tile it passed over (D424): 16636840873697647225 — a step treads every tile it passes over, not only the one it lands on (`desire-paths.md §3.1`, Joe's broken lane: "can they be a smooth path?").
    //   before tools went on ticks (D429): 5914827746782470837 — a tool takes a third off the action it begins, multiplied with mastery and rounded once, beside the quarter on yield it already added (`tools-and-the-smith.md §3.4`, Joe: "tool bonus on ticks"; measured, ticks alone was half of yield alone, so both ship).
    //   before the quarry's seams (D434): 1000118158579920504 — the quarry's seams (`quarry.md §3.1`, D434): eight more stone seams and two more iron seams placed by hash, never nearer the village than their ring, and every iron seam grown until it holds 50 — no draw added, the woods and the soil unmoved (`TheQuarrysSeamsMovedNoForest`).
    //   before steady pace (D463): 2671496196542856502 — steady pace, the stutter (`gridless.md §8` slice 6, Joe: "A: steady pace"): a walker spends one tick of a leg's unrounded cost a tick and carries the rest into the next leg, the last leg ends on the place they will stand, a leg is priced by its own route tiles' entry costs (the step off a building had cost nothing), and one tick's walk is shared by every journey begun in it.
    //   before naming stopped taking a draw (D466): 278741809528563068 — naming stopped taking a draw (`names-and-birthdays.md §3`, D465): a first name is hashed from the seed and the villager's id, so every founder's and every child's lifespan and rhythm come from a different place in the stream, and a founding household's rhythm is drawn once and stepped per adult. ⭐ PROVEN TO BE THE ONLY REASON: with the name's draw and the old per-adult rhythm put back, the old value passes.
    //   before birthdays (D468): 876533963824228445 — birthdays (`names-and-birthdays.md §5`, D468): a villager is a year older on their own birthday, not at New Year — founders born at a hashed point in the year before the founding, so they come of age, slow and die of old age on their own days — and the fingerprint mixes the birth tick and no longer the age it is derived from. ⭐ PROVEN TO BE THE ONLY REASON: with New-Year ageing, no founder offset and the old (age, birth year) mix put back, the old value passes.
    //   before births spread through the year (D469): 7515754048192480943 — each household tries for a child on a day of its own (`names-and-birthdays.md §5`, D469, Joe: "spread births through the year - each household has its own day"), so the village's children arrive across the year rather than all at its turn. ⭐ PROVEN TO BE THE ONLY REASON: with every household asked at New Year again, the old value passes.
    // RE-TAKEN (D473) — per-stage seeds (`seeded-map-generation.md §13`, D473): each stage of the valley draws on a stream of its own, seeded from the run's seed through splitmix64, so every valley is generated anew — and the soil is no longer drawn or hashed (D470). Was 6805272437520323772.
    // RE-TAKEN (D475) — the seams are found, not placed (D475, Joe: "stone and iron nodes look planned and symmetrical"): each seam drawn into a sector of its ring with a drawn phase, angle, reach and size, painted as an outcrop, not a diamond — the stone and iron stages only, and the woods that grow round them. Was 1113605318073682364.
    // RE-TAKEN (D498) — every tile a building covers is cleared and waited on, not the one it is filed under, and a house is never sited on a stone or iron seam (`footprints.md §7`, `organic-housing.md §3.3`, Joe: "yes" / "houses go round seams the way farms now do"): the far half of every house fells its tree before work goes in. Was 1021202375279885574.
    // RE-TAKEN (D529) — the meal's phase (`skills-catalog.md §3.5a`, Joe: "stop and go - they were eating" / "Yes"): a founder's first hunger is held off for their place on one meal interval instead of starting at the rhythm (ticks written as hunger points, under one tick's worth), and a child starts at a hashed place on the cycle — so the founders no longer eat, and stand still for it, on the same tick. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (3b675ec) holds the old value and this is its only sim change. Was 3584174389802385215.
    // RE-TAKEN (D537) — the armful and the meal (`armful-and-meals.md`, Joe: "armful 80", "6", "everyone", "proceed with every 4¼ days at 6 a meal"): `carry_capacity` 40 → 80, `hunger_per_tick` 7 → 5, `eat_threshold` and `eat_reduces_hunger` 80 → 85 and `food_per_meal` 4 → 6 (a meal every 17 ticks), the village fixture following the game. Proven the only reason: the parent commit (f3decb0) holds the old value with the suite green, and this commit's sim-facing change is those numbers. Was 18211395129735087795.
    // RE-TAKEN (D543) — stone and iron across the whole valley (`seams-revisited.md`, Joe: "more variety, more frequency across the whole valley", "wider range", shapes "all of the above", iron "a little closer"): the near seams draw a shape and heading each (so the rings' later seams lie elsewhere), the iron ring comes in 26 -> 22, and valley-wide seams are laid after them on the same stages. Water is unchanged in every valley. Proven by the parent (c4c772b + b4db88c, docs only) holding the old value with the suite green. Was 15656478682750353969.
    // RE-TAKEN (D554) — building condition (`building-condition.md §4.1`, D552–D553, Joe: "yes to all"): every standing thing is stamped with the tick it was raised and last mended, and both stamps are hashed — nothing reads them yet. ⭐ PROVEN TO BE THE ONLY REASON: with the thirteen new mix lines switched off, the old value passes (22 of 22 golden guards green). Was 12397874138769020261.
    // RE-TAKEN (D555) — building condition, commit 2 (`building-condition.md §4.3–4.5`): at each season's turn the village raises a repair site for what is worn and closes what has fallen in, and the builders mend — the first repairs land at Year ~7. ⭐ PROVEN TO BE THE ONLY REASON: with the season's walk short-circuited, the old value passes (65 of 65 golden and determinism guards green). Was 15074371193917247957.
    // RE-TAKEN (D565) — the nomads (`nomads.md §4.1`): a band knocks in a spring of Year 8–12 by the seed's hash, waits unanswered through the summer and moves on at the autumn turn; the count of bands and the waiting band are hashed. ⚠️ This line was not written when the value was re-taken (4004a49); added at D572 from `git show 4004a49^`. Was 11273171884436206452.
    // RE-TAKEN (D572) — the switch is the permission (Joe, D572: *"if nomads are on, that is the permission"*): a band that knocks settles that tick, so this village gains a family in Year 8–12 and the waiting band is no longer hashed (0x6F retired). ⭐ PROVEN TO BE THE ONLY REASON: with `nomads_first_year_floor` 0 in the fixture and the shipped file, every one of these reads its pre-D565 value — the sim with no nomads at all is byte for byte what it was before D565, across D565–D572. Was 9641066101567809358.
    // RE-TAKEN (D601) — the market stocks its emptiest shelf first (Joe, D601: the good furthest below its counter limit as a share, ties to the nearest store — cost-first let the nearest good win every trip). ⭐ PROVEN TO BE THE ONLY REASON: with that one comparison put back to cost-first, the old value passes (73 of 73 golden and determinism guards green). Was 10848813117593108683.
    // RE-TAKEN (D602) — builders spread across the queue (Joe, D602: each takes the first site nobody else serves, surplus only behind the head; `Villager.ServingSiteId` hashed sparsely). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (0b91211, D601) holds the old value with the suite green, and this is its only sim change. Was 17115696696510155642.
    // RE-TAKEN (D603) — Joe's seat defaults (D603: forester 2, now stated; forager 3; farmhouse 3). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (9aea43a, D602) holds the old value with the suite green, and this is its only sim change. Was 1409568693810175691.
    // RE-TAKEN (D612) — the market holds 8,000 and keeps 1,000 of each good it knows, its limits its split (D612, Joe's D607 notes: no longer 100 a household, and the half-for-food rule gone at a market), so the marketer's loads and the households' fetches land differently. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (de2b491, D611) holds the old value with the suite green, and this commit's only sim change is the market's. Was 6485759654357553653.
    // RE-TAKEN (D625) — doors, the behaviour commit (D622–D625, `doors.md §11`), folded at Joe's word (D623: *"fold commits 2, 3 and 4's sim changes into one behaviour commit … goldens re-taken once"*): doorsteps kept clear, walks and catchment through the door, the founding's and an unmarked building's facings, a farmhouse, a barn and the cart with no door, the door priced into the economy (`DoorTiles`, `gather_yield` 123 → 135), the hay put out nearest the barn, a tend that would outlast summer not begun, and the three bugs the change surfaced (an emergency sent a villager whose arms were full, the re-founders' cart food was never counted in, a door opened into a pocket beside the founding site). ⭐ PROVEN: the parent commit (b10667c, D621) holds the old value with the suite green (1837 / 0 / 5), and every value here was read twice, identical. Was 17458720737706957369.
    // RE-TAKEN (D682) — `workshop_unlock_logs` 2,500 → 1,500 (Joe, 2026-11-04: *"it took me too long for the workshop. bring it
    // down to 1500"*): the shipped village fells 1,194 logs by Year 40 and 1,602 by Year 50 (`workshop-and-the-carpenter.md
    // §4.1b`), so it learns the workshop around Year 47. ⭐ PROVEN TO BE THE ONLY REASON: with the crossing alone switched off
    // in `SimWorld.Felled` (`&& Tick == ulong.MaxValue`), the old value passes. Was 12295009579609975522.
    // RE-TAKEN (D721) — the stone cottage is learned on the family tree (`house-tiers.md §4.4`, D721: the 3rd generation
    // born + 20 people held); this village crosses it in Year 26 (31 alive at the peak by then), and `CottageLearned` is
    // hashed (a tag byte). ⭐ PROVEN TO BE THE ONLY REASON, AND THE BYTE ALONE: with the crossing switched off (`&& Tick ==
    // ulong.MaxValue` on the latch's `if`) the old value passes — and so it does with the crossing on, its moment raised,
    // and only the two tag bytes unmixed: the earlier `LearnedByDoing` sets `ShownTheTechTree` years before the workshop
    // would have, and by Year 50 it is set either way; nothing the village does changes (Build homes as stays Cabin). Was
    // 6661378206269367323.
    // RE-TAKEN (D735) — real heights (`heights.md §7`): the shipped valley has hills and every walk is re-priced.
    // ⭐ PROVEN BY ABLATION: with `height_levels` 1 in the shipped data (every valley flat, so no slope and no height mixed) the old value passes. The fixture's did not move. Was 1984555868935464164.
    // RE-TAKEN (D736) — the hills smoothed (Joe, playing Hilly: "things look a little weird"): 256 fine levels in place of 16, the ground smoothed before rounding, steepness counted land to land. The flat valley's path is untouched (`height_levels` 1 returns before any of it), so the ablation above still stands. Was 17224396567075353750.
    // RE-TAKEN (D779) — every household walks for its water — with no well nearer, to the river bank (`water-need.md §5` step 3) — at Joe's jar of 120. ⭐ PROVEN BY ABLATION: with the bank never offered (`TryDrawWater` reading no `NearestBank`) the old value passes. Was 17613434144534984246.
    // RE-TAKEN (D780) — the founders start with a full jar (`water-need.md §5` step 4), so their first trips come forty days later. ⭐ PROVEN BY ABLATION: with the founding's jars started empty the old value passes; the dry sentence changes no state. Was 720234075894929209.
    // RE-TAKEN (D782) — a jar is low at five days' drink (`water_low_days`), not "less than a day's" (which at a jar of 120 was only ever empty), and the trip is asked whenever an adult stands at their door, not only where a rest began (Joe: "any time at home"). ⭐ PROVEN BY ABLATION: with D781's rule put back (no ask at home, "less than", one day) the old value passes; the D782 commit's other sim change, the unhoused sentences, changes no state. Was 1516272682464998280.
    // RE-TAKEN (D804) — contentment is hashed (W2 step 4: its tallies, causes and seasons unsettled, sparsely), now the births gate reads it. ⭐ PROVEN BY ABLATION: with those fields unmixed the old value passes, and with the longer wait off (`contentment_birth_interval_percent` 100) the new one is unchanged — the hash moved, the village did not. Was 17238108172460108976.
    // RE-TAKEN (D825) — barley is learned (the gate, 5,000 forage) (W7, `barley.md §11`) — this run plays with no limits, so barley's limit is not what moved it. ⭐ PROVEN BY ABLATION: with the gate out of reach the old value passes. Was 11043638631107314449.
    // RE-TAKEN (D908) — the cemetery's gift is owed at a village's first death (W4, `cemetery.md §5.1`), a tag byte in the hash. ⭐ PROVEN BY ABLATION: with that one line unmixed the old value passed; nothing else in steps 1–3 moved it.
    // RE-TAKEN (D910) — W4's two contentment causes (`cemetery.md §7`): this unattended village never builds a cemetery, so a family with a death minds it until somebody buries them, which is never. ⭐ PROVEN BY ABLATION: with the two rows taken out of the data and the code's defaults, the old value passed.
    private const ulong ShippedFiftyYearHash = 10443744090976703537UL; // 6672434444652735518 until a new house stood only where it keeps a yard and reaches over nobody's (D1398, Joe's *"Yes, fix it"*; proved by ablation: the smallest yard at 0 and the reach left to the seams give this back exactly); 16524602404464093341 until the orchard was learned at 25,000 gathered, not 20,000 (D1382, Joe's *"year 30"*; proved by ablation: the number set back gives this back exactly); 17579026371059393366 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 1593874823088211743 until the widowed paired again and orphans taken in (D1372, proved by ablation: both off give this back exactly); 5932443517109176694 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 978048240433165458 until Tobin no sooner than Year 25 (D1353; proved by ablation: carter_first_year 1 gives the old number).  10648931558397882208 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames alone unmixed the old value passes, so nothing is played differently. Before that 4913073092140489156 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): B (a second builder fetches only what is still owed) alone moves it, and A, D and E move nothing — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly; 3804887851174204602 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 6692016782103882218 until a site called off gave back its clearing, and barley waited for 14,000 forage (D1223, `gifts.md §15`, `barley.md §11.7`; ablated: both off, it returns); 10103403818281024210 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 12354346985690198089 until setting cobbles became a builder's technique (D1211, `paving.md §11`, Joe's Willowdale note 5, *"Yes, library keeps it"*): this village grows a master builder of its own, works the technique out and shelves it — ⭐ PROVEN BY ABLATION: with the row taken out of the catalogue it gives back exactly its value before; 2967094533801173057 until the place a technique was first worked out was hashed (D1179, `building-history.md §8.3`, piece 2 of Joe's Willowdale note 14, his *"Start part 2"*): this village works a technique out at a workplace, and Remove now reads where — ⭐ PROVEN BY ABLATION: with the `0xBB` mix out every hash this piece moved gives back exactly its value before; 17747607690985857237 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 18433927105230583025 until every cabin after the founders' own cost 6 stone (D1134, Joe: *"Founders' two homes free, every later cabin 6"*): this shipped village's later houses waited on rock — with `home_stone` 0 alone it gives back its value; ⭐ PROVEN BY ABLATION: with the hut at 9, the cabins at 0 and the pass on its cadence alone, every hash D1134 moved gives back exactly its value before; 2596060365513331893 until the Shining Rock's hall box and the carter's record hashed by kind (W12, D1115): the carter's record of what stands is as long as `BuildingKind`, and two kinds appended lengthened it with nothing in the village changed; it is mixed sparsely by kind now, so the next kind appended moves nothing — ⭐ PROVEN BY ABLATION: with the dense mix cut to the 42 kinds before W12 it gives back exactly its value before; no gift's box ticks in this village; 11418345960925889448 until the wandering carter (W11, D1106, Joe: *"he comes once in a blue moon or when certain conditions are met"*): his visit, his road and his record are hashed in this village's run — ⭐ PROVEN BY ABLATION: with `carter_comes` false in the data it gives back exactly the value before; 17868701756380558442 until the band walking in and waiting to be greeted (D1101, Joe: *"i want them to walk to the center and wave … until the player acknowledges their arrival"*): this village's bands walk in from the edge and, ungreeted, settle at the season's turn — ⭐ PROVEN BY ABLATION: with `nomads_walk_in` false in the data it gives back exactly the value before; 3089369914144952179 until the gate at fifteen people (D993) — ablated (`founders_remedies` 0, `fever_arrives_people` 0) it gives back the value before D990 exactly; 3816509270470102938 until fever from outside and the founders' chest (D990) — ablated (`founders_remedies` 0 and `fever_arrives_people` 0 in the data) it gives this one back exactly; 9438867317495340112 until W6 piece 3's first outbreak (D984): `FirstOutbreakTick` is hashed — ablated (`infirmary_outbreak_at` 0 in the data and the default) it gives this one back exactly; 17010521349948990106 until W6 piece 2 (D955): fever — ablated (fever off where it is read, `SimConfig.FeverOn`), it returns; 5182321886500525766 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns ⭐ RE-TAKEN (D1236, 7C, `orchards-bees.md §7`): this village gathers 20,000 from the wild and learns the orchard — the latch's `0xCA` byte and the seven starting limits enter the hash. PROVEN BY ABLATION, TWICE: the learning switched off gives the old value back; the learning on with only the byte and the limits unmixed gives it back again — nobody does anything differently. Was 6574147852749157098.

    // ---------------------------------------------------------------
    //  The default is a no-op, and this is the whole slice's licence
    // ---------------------------------------------------------------

    /// <summary>
    /// With nothing set, the run is byte-identical to the one before this feature existed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Stated in hashes rather than in prose, because prose does not fail a build.</b>
    /// Every derived number in <see cref="VillageEconomy"/>, every acceptance band in
    /// <c>ShippedConfigTests</c>, and the 86%-idle winter baseline the next guard is written
    /// against were all measured on a village with no limits. If adding the control moves
    /// any of that, the measurements stop describing the game and nobody finds out for a
    /// phase.
    /// </para>
    /// <para>
    /// It is also what makes the null default (see <see cref="StockLimits.For"/>) load-bearing
    /// rather than merely tidy: null is not "zero on a nicer screen", it is the absence of an
    /// opinion, and the absence of an opinion has to be indistinguishable from the absence of
    /// the feature.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData(false, FixtureFiftyYearHash)]
    [InlineData(true, ShippedFiftyYearHash)]
    public void AVillagePlayedWithoutLimitsIsTheVillageThatCameBefore(bool shipped, ulong expected)
    {
        // The established village either way: this golden is about stock limits being a
        // no-op, and it was captured before the cold start existed. ColdStartTests owns the
        // founding.
        // ⚠️ WITH NO LIMITS SET (D409), which is what the name has always said: the shipped file now
        // starts every game with the player's limits, and this guard is the no-op's licence.
        SimConfig config = shipped ? ShippedConfig.EstablishedWithNoLimitsSet() : VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());

        loop.Step(config.TicksPerYear * 50);

        ulong actual = StateHash.Compute(loop.World);
        _output.WriteLine($"{(shipped ? "shipped" : "fixture")}: 50y hash {actual}");

        Assert.Equal(expected, actual);
    }

    // ---------------------------------------------------------------
    //  Null is not zero
    // ---------------------------------------------------------------

    /// <summary>
    /// <em>"No opinion"</em> and <em>"stop, I mean it"</em> are different worlds.
    /// </summary>
    /// <remarks>
    /// D51 records this trap one control over: two states that read alike to the hash let a
    /// determinism test pass across a real divergence. Here it would be worse than a false
    /// pass — a village told to stop cutting wood and a village never asked would be the same
    /// run, so the control would appear to work while doing nothing.
    /// </remarks>
    [Fact]
    public void NoOpinionAndAnExplicitZeroAreDifferentStates()
    {
        SimConfig config = VillageFixtures.Village;

        SimWorld noOpinion = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;

        SimWorld explicitZero = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
        explicitZero.StockLimits.Set(Goods.Logs, 0);

        Assert.Null(noOpinion.StockLimits.For(Goods.Logs));
        Assert.Equal(0, explicitZero.StockLimits.For(Goods.Logs));
        Assert.NotEqual(StateHash.Compute(noOpinion), StateHash.Compute(explicitZero));
    }

    /// <summary>Clearing an opinion puts the world back exactly where it was.</summary>
    /// <remarks>
    /// The other half of the above: if null were merely "some other number", setting and then
    /// clearing a limit would leave a fingerprint behind, and a player who changed their mind
    /// would be playing a subtly different village from one who never touched it.
    /// </remarks>
    [Fact]
    public void ClearingALimitLeavesNoTrace()
    {
        SimConfig config = VillageFixtures.Village;
        SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;

        ulong before = StateHash.Compute(world);

        world.StockLimits.Set(Goods.Firewood, 240);
        Assert.NotEqual(before, StateHash.Compute(world));

        world.StockLimits.Set(Goods.Firewood, null);
        Assert.Equal(before, StateHash.Compute(world));
    }

    // ---------------------------------------------------------------
    //  The control itself
    // ---------------------------------------------------------------

    /// <summary>Every good the game has can be limited, so adding one cannot forget to.</summary>
    /// <remarks>
    /// <para>
    /// <b>This used to guard a hand-written list and it fired exactly once</b> — when stone
    /// and tools landed (D82), which is the moment it was written for. The list reads the
    /// enum now, so the containment half is true by construction and would be a tautology
    /// dressed as a test.
    /// </para>
    /// <para>
    /// What is left is not: a limit has to be <em>settable and readable back</em> for every
    /// good, which is what catches the array behind <see cref="StockLimits.Kinds"/> being
    /// sized or indexed against a stale count — an <c>IndexOutOfRangeException</c> in the
    /// middle of a run, or worse, two goods sharing a slot.
    /// </para>
    /// </remarks>
    [Fact]
    public void EveryGoodTheGameHasCanBeLimited()
    {
        var limits = new StockLimits(Stockpile.Kinds);
        Goods[] all = Enum.GetValues<Goods>();

        Assert.Equal(all.Length, StockLimits.Kinds.Count);
        Assert.Equal(all.Length, Stockpile.Kinds);

        // A distinct limit per good, then read every one of them back: two goods sharing a
        // slot would pass a set-and-read of one good and fail here.
        for (int i = 0; i < all.Length; i++)
        {
            limits.Set(all[i], 100 + i);
        }

        for (int i = 0; i < all.Length; i++)
        {
            Assert.Equal(100 + i, limits.For(all[i]));
        }
    }

    /// <summary>Two villages differing only in one good must not hash alike.</summary>
    /// <remarks>
    /// <b>The property that justifies D82 moving both goldens.</b> The state hash mixed
    /// three named goods, so a world holding stone and a world holding none read as the same
    /// run — D51's trap, where two different states are indistinguishable to the one test
    /// that exists to tell states apart. It mixes every good by index now, and this is what
    /// says so for goods that nothing yet produces.
    /// </remarks>
    [Theory]
    [InlineData(Goods.Stone)]
    [InlineData(Goods.Tools)]
    public void AGoodNothingProducesIsStillPartOfTheWorld(Goods goods)
    {
        SimConfig config = VillageFixtures.Village;

        SimWorld without = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
        SimWorld with = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;

        StoreBuilding warehouse = with.AnyStoreOf(StoreKind.Warehouse);
        Assert.True(warehouse.Accepts(goods), $"A warehouse must hold {goods} — it is a material.");
        Assert.Equal(7, warehouse.Store.Receive(goods, 7));

        Assert.NotEqual(StateHash.Compute(without), StateHash.Compute(with));
    }

    /// <summary>A limit is met when the village holds at least that much.</summary>
    [Fact]
    public void ALimitIsMetAtTheNumberAndNotBefore()
    {
        var limits = new StockLimits(Stockpile.Kinds);

        Assert.False(limits.IsMet(Goods.Logs, 1_000_000));

        limits.Set(Goods.Logs, 200);

        Assert.False(limits.IsMet(Goods.Logs, 199));
        Assert.True(limits.IsMet(Goods.Logs, 200));
        Assert.True(limits.IsMet(Goods.Logs, 201));
    }

    /// <summary>A negative limit is a badly typed zero, not an error to argue about.</summary>
    [Fact]
    public void ANegativeLimitIsReadAsStopMakingThis()
    {
        var limits = new StockLimits(Stockpile.Kinds);
        limits.Set(Goods.Produce, -20);

        Assert.Equal(0, limits.For(Goods.Produce));
    }

    // ---------------------------------------------------------------
    //  Laborers — who they are, since it turns out not to be what they do
    // ---------------------------------------------------------------

    /// <summary>A laborer is an able adult no workplace wants — and a child never is.</summary>
    /// <remarks>
    /// <para>
    /// The whole of what a laborer is today. Spec §5.2 measured both errands this slice meant
    /// to give them at <b>0.0% of ticks</b> — producers carry their own output and builders
    /// fetch their own materials — so inventing hauling for them would have been D52's
    /// make-work with a new name. They get work in slice B, when there is something on the
    /// map to gather.
    /// </para>
    /// <para>
    /// Guarded as a <em>reader</em>: it must agree with the roster at every moment, because
    /// the alternative — a stored flag — is the bookkeeping-that-drifts shape this project
    /// keeps paying for.
    /// </para>
    /// </remarks>
    [Fact]
    public void ALaborerIsAnAbleAdultNobodyHasWorkFor()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        loop.Step(config.TicksPerYear * 30);

        int laborers = 0;
        foreach (Villager villager in world.Villagers)
        {
            if (!villager.Alive)
            {
                continue;
            }

            Assert.Equal(villager.CanWork && !villager.HasJob, villager.IsLaborer);

            if (villager.IsLaborer)
            {
                laborers++;
                Assert.NotEqual(LifeStage.Child, villager.LifeStage);
            }
        }

        _output.WriteLine($"{laborers} laborers of {world.Population} alive after 30 years");
    }

    // ---------------------------------------------------------------
    //  It binds
    // ---------------------------------------------------------------

    /// <summary>A limit stops the work, and the village settles at the number asked for.</summary>
    /// <remarks>
    /// <para>
    /// The behavioural claim of the whole slice. Asserted as <em>the stock stops climbing</em>
    /// rather than as <em>the quota reads zero</em>, because a quota is a statement about what
    /// the village wants and the player asked about the warehouse.
    /// </para>
    /// <para>
    /// The band is generous on purpose. Work already in flight lands after the limit is met —
    /// a woodcutter mid-batch finishes it — so the stock overshoots a little and then holds.
    /// Asserting an exact number would be asserting that nobody was carrying anything at the
    /// moment the limit bit, which is a property of the tick it was read on rather than of
    /// the control.
    /// </para>
    /// </remarks>
    [Fact]
    public void AFirewoodLimitStopsTheWoodcutters()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        // Let the village get on its feet first, then ask it to stop well below where it
        // would otherwise settle.
        loop.Step(config.TicksPerYear * 20);
        int unlimited = world.FirewoodInWarehouses();

        world.SetStockLimit(Goods.Firewood, 40);

        // ⚠️ THE LIMIT, ASKED DIRECTLY (D407). This compared the capped village with the uncapped
        // one ("less than half"), which was a claim about an uncapped village that split whenever it
        // had logs — hundreds. Uncapped now splits what its homes want (90 here) and a stint is four
        // splits, so the two can sit within a stint of each other and prove nothing. What a limit
        // means is that no split STARTS once the village holds it. A split starts in two places:
        // a woodcutter stepping up to the block, and a stint carrying on after a split finishes —
        // both watched here, with the village's firewood read as it stands at that moment (a
        // hauler can carry a heap in while a split is under way, so reading it at the finish
        // would blame a split that began below the limit).
        int splitsPastTheLimit = 0;
        var was = new Dictionary<Villager, (VillagerState State, int Left)>();
        for (int tick = 0; tick < config.TicksPerYear * 20; tick++)
        {
            foreach (Villager villager in world.Villagers)
            {
                was[villager] = (villager.State, villager.ActionTicksRemaining);
            }

            // Read before the tick: villagers act one after another, and a hauler later in the
            // same tick can carry a heap in after a woodcutter has already, rightly, stepped up.
            bool heldTheLimit = world.FirewoodTheVillageHas() >= 40;
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive || villager.State != VillagerState.MakingFirewood || !heldTheLimit)
                {
                    continue;
                }

                (VillagerState before, int left) = was.GetValueOrDefault(villager);
                bool steppedUp = before != VillagerState.MakingFirewood;

                // Their own split timer wound back up: THIS woodcutter began another split — not
                // somebody else at the next block finishing theirs on the same tick.
                bool carriedOn = !steppedUp && villager.ActionTicksRemaining > left;
                if (steppedUp || carriedOn)
                {
                    splitsPastTheLimit++;
                    _output.WriteLine(
                        $"tick {world.Tick}: {villager.Name} began a split ({before} → {villager.State}) with the limit of 40 already held");
                }
            }
        }

        int limited = world.FirewoodInWarehouses();
        _output.WriteLine($"firewood in warehouses: {unlimited} unlimited, {limited} capped at 40; splits begun past the limit: {splitsPastTheLimit}");

        int settled = world.FirewoodInWarehouses();
        loop.Step(config.TicksPerYear * 20);
        int stillSettled = world.FirewoodInWarehouses();

        int frozen = world.Villagers.Count(v => !v.Alive && v.CauseOfDeath == CauseOfDeath.Cold);
        _output.WriteLine(
            $"twenty years later: {stillSettled} firewood, population {world.Population}, "
            + $"{frozen} ever frozen");

        Assert.Equal(0, splitsPastTheLimit);

        // ⛔⛔ THE OLD ASSERTION HERE READ ZERO FOR A REASON IT DID NOT KNOW (D370). It asked
        // that the stock not move over twenty years and read 0 → 0 — the warehouse is full of
        // logs, so every lot the woodcutter split when a fetch dipped the count under the line
        // ended up as a heap at its door (and, until D370, bouncing between that door and a spare
        // hand's arms for ever). A draft of D370 that set loads down where the carrier stood put
        // those lots INTO the warehouse as log room appeared and read 44 → 99 — the limit plus
        // what was in flight when it bit. What the limit promises is that production STOPS at
        // the line, so the honest bound is limit + a lot per woodcutter seat, and 0 → 0 sits
        // inside it as it always did.
        int ceiling = 40 + (LabourQuota.TotalCapacityFor(world, JobKind.Woodcutter) * config.FirewoodPerSplit);
        Assert.True(
            settled <= ceiling && stillSettled <= ceiling,
            $"Firewood went {settled} → {stillSettled} over twenty years under a limit of 40 against a ceiling of "
            + $"{ceiling} (the limit plus a lot per seat). Production did not stop, it merely slowed — which is the "
            + "bug D139 records one job over, where a forester the player posted keeps felling past the number in "
            + "the box.");

        // ⭐⭐ AND NOBODY FROZE FOR IT, WHICH IS THE HALF WORTH ASSERTING MOST. A stock limit is
        // the player saying *stop*, and D62's whole claim is that the player sets a ceiling
        // while the village goes on keeping itself alive. **The warehouses do drain to nothing here**
        // — households hold their own fuel, and forty in a warehouse was never what kept anyone warm
        // — so a guard that only watched the warehouse would read this as a catastrophe. It is not:
        // thirty people, forty years, nobody cold.
        Assert.Equal(0, frozen);
        Assert.True(
            world.Population >= config.StartingPopulation,
            $"The village fell to {world.Population} under a firewood limit. A ceiling the "
            + "player sets must not be a way to kill them.");
    }

    /// <summary>
    /// Anti-vacuity (D7): the village must actually want to pass the limit it is held under.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A cap that binds nothing proves nothing. If an unlimited village never reached 40
    /// firewood anyway, the test above would pass on a village that simply never got going —
    /// which is D52's lesson exactly: a comparative test has two villages and either can be
    /// the broken one.
    /// </para>
    /// <para>
    /// <b>⚠️ THE PEAK, NOT THE STOCK AT ONE INSTANT, AND D96 IS WHY.</b> This read
    /// <c>FirewoodInWarehouses()</c> after exactly forty years — which is tick 19,200, which is the
    /// first tick of spring, which is the annual <em>trough</em>: the village has just burned
    /// a winter's fuel. Closing the conservation leak (D96) left the village with 40% more
    /// food, so it grew from 29 people to 36 on the same firewood production — 6,548 ever cut
    /// against 6,654 — and a bigger village ends winter on a thinner stock. It read 20.
    /// </para>
    /// <para>
    /// <b>The old number was luck and the new one is not a fuel failure:</b> nobody freezes in
    /// either village across fifty years. The word this guard needs is <em>passed</em>, and a
    /// maximum is what "passed" means — so it now measures the thing it always claimed to.
    /// A guard whose answer depends on which tick of the year it stops on was never asserting
    /// what its name says.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheUnlimitedVillageReallyWouldHavePassedThatLimit()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());

        int peak = 0;
        for (int tick = 0; tick < config.TicksPerYear * 40; tick++)
        {
            loop.StepOnce();
            int held = loop.World.FirewoodInWarehouses();
            if (held > peak)
            {
                peak = held;
            }
        }

        _output.WriteLine(
            $"unlimited village peaked at {peak} firewood in forty years, and holds "
            + $"{loop.World.FirewoodInWarehouses()} at the end of the fortieth winter");

        Assert.True(peak > 40, $"Only ever {peak} firewood, so a limit of 40 binds nothing.");
    }

    // ---------------------------------------------------------------
    //  Obeyed, and said out loud
    // ---------------------------------------------------------------

    /// <summary>A limit under the survival floor is accepted, and the player is told.</summary>
    /// <remarks>
    /// Both halves matter and they are asserted together on purpose. Accepting silently is
    /// the failure mode §7 of the spec names first; refusing is the game arguing with the
    /// player. The verdict type is the same one placement uses (D43), so the two read alike.
    /// </remarks>
    [Fact]
    public void ALimitBelowWhatTheVillageNeedsIsObeyedAndSaidOutLoud()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        loop.Step(config.TicksPerYear * 10);

        PlacementVerdict verdict = world.SetStockLimit(Goods.Produce, 5);

        Assert.True(verdict.Allowed, "The village must do as it is told.");
        Assert.False(string.IsNullOrWhiteSpace(verdict.Warning), "It must also say something.");
        Assert.Equal(5, world.StockLimits.For(Goods.Produce));
        _output.WriteLine(verdict.Warning);
    }

    /// <summary>A sensible limit is not nagged about.</summary>
    /// <remarks>
    /// The anti-vacuity half of the warning: if every limit warned, the warning would carry
    /// no information and the player would learn to ignore the one that matters.
    /// </remarks>
    [Fact]
    public void AGenerousLimitPassesWithoutComment()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        loop.Step(config.TicksPerYear * 10);

        int floor = VillageEconomy.SurvivalFloorFor(
            config, Goods.Produce, world.Population, world.Households.Count);

        PlacementVerdict verdict = world.SetStockLimit(Goods.Produce, floor * 4);

        Assert.True(verdict.Allowed);
        Assert.True(
            string.IsNullOrWhiteSpace(verdict.Warning),
            $"A generous limit said: {verdict.Warning}");
    }

    /// <summary>
    /// A log limit set above what the village spends makes it want timber it is not spending.
    /// </summary>
    /// <remarks>
    /// <para>
    /// D130, and Joe's words for it: <i>"the village should want timber it isn't spending if
    /// the user sets a limit above what the village uses — that is a stockpile/growth play
    /// tool for the user."</i> Every other limit in this file is a <b>ceiling</b>; this is the
    /// same number read as a <b>target</b>, and it is the only control in the game that asks
    /// the village to do more work rather than less.
    /// </para>
    /// <para>
    /// <b>It exists because a cheaper habit is not a woodpile.</b> Foresters were wanted only
    /// to feed the fuel chain and the houses already marked, so the village cut exactly what
    /// it was about to burn and never accumulated. Joe hit the wall this leaves — a forester's
    /// hut stuck at 21 of its 25 logs, so no seats, so no foresters, so no logs. Making fuel
    /// cheaper made it <em>worse</em>: quadrupling <c>firewood_per_split</c> cut fuel from 60%
    /// of all timber to 41% and dropped total production 365 → 174, because the fuel chain was
    /// the only thing employing foresters at all.
    /// </para>
    /// <para>
    /// <b>⚠️ THE POPULATION ASSERT IS NOT DECORATION.</b> Taken uncapped the ambition filled
    /// every forester seat, and the hands it drank were never idle — they are the labourers
    /// who carry food to the larders and firewood to the homes. The woodpile worked and the
    /// village halved, ten alive down to four. So the ambition is capped at half the hands
    /// left, the same margin building uses, and this guard fails if that cap is ever lifted.
    /// </para>
    /// </remarks>
    [Fact]
    public void ALogLimitAboveWhatTheVillageSpendsIsAnAmbitionAndNotAceiling()
    {
        // ⚠️ THREE SEEDS SUMMED, NOT ONE (D407, D360's lesson). The "stockpiling must not cost
        // lives" half read 8 against 10 on the fixture seed once firewood stopped being split
        // without asking — two people in a village of ten over twelve years, which is when a
        // child happens to be born, not a price. The sum can tell noise from a cost.
        // ⚠️ SIX SEEDS AND A COUPLE'S SLACK PER THREE SINCE D417 (Joe: *"accept"*). Stocking the market
        // to 100 a household read 26 against 30 on three — two seeds a couple down each. Measured on
        // these six at 40 / 99 / 100 / 101 the ambitious arm ran +2 / 0 / −4 / +2 against the content
        // one: a couple either way, whichever seeds it lands on. The failure this guards was a village
        // halved (ten alive down to four), which four of sixty still catches with room to spare.
        // SEED 7 AGAIN SINCE D544. D543's seams reshuffled the fixture's seed-7 valley and its warm-start forester was given 72 wooded tiles all across the river, so the founders froze in Year 1 and this moved to seed 11 for one commit. D544 gives a warm-start forester only wood the village can walk to (`WarmStartWoodTests`), and seed 7 lives again.
        int heldWith = 0, heldWithout = 0, aliveWith = 0, aliveWithout = 0;
        foreach (ulong seed in new ulong[] { 12345UL, 2UL, 7UL, 1UL, 3UL, 5UL })
        {
            SimConfig config = VillageFixtures.Village with { Seed = seed };
            int years = config.TicksPerYear * 12;

            SimLoop content = SimFactory.CreatePhase0(config, new InMemoryLogSink());
            content.Step(years);
            int without = content.World.LogsInWarehouses();

            // ⚠️ ABOVE WHAT THIS VILLAGE KEEPS, MEASURED, NOT A FIXED 200 (D406). The claim is about a
            // limit ABOVE what the village would hold anyway; 200 was that while it kept 84, and with
            // fences as walls the same village kept 219 on its own. Two hundred more than it keeps.
            int asked = without + 200;
            SimLoop ambitious = SimFactory.CreatePhase0(config, new InMemoryLogSink());
            ambitious.World.SetStockLimit(Goods.Logs, asked);
            ambitious.Step(years);

            int with = ambitious.World.LogsInWarehouses();
            _output.WriteLine(
                $"seed {seed}: logs held after 12 years: {without} with no opinion, {with} asked for {asked}. "
                + $"alive: {content.World.Population} and {ambitious.World.Population}.");

            Assert.True(
                with > without,
                $"Seed {seed}: a village asked for {asked} logs held {with}, no better than the {without} it "
                + "would have kept anyway. The limit is still only a ceiling.");

            heldWith += with;
            heldWithout += without;
            aliveWith += ambitious.World.Population;
            aliveWithout += content.World.Population;
        }

        // And the stockpile is a want, not a need: it must not be built out of the hands
        // that keep everybody fed — asked of the six together, with a couple's slack per three.
        Assert.True(
            aliveWith + 4 >= aliveWithout,
            $"Stockpiling cost lives: {aliveWith} alive against {aliveWithout} in the same villages that never bothered.");
    }

    // ---------------------------------------------------------------
    //  ⭐ A limit the player set outranks a hut the player staffed (D145)
    // ---------------------------------------------------------------

    /// <summary>
    /// Post somebody at every workplace of a kind, the way the player does, and hand back
    /// how many seats were filled.
    /// </summary>
    /// <remarks>
    /// <b>This is the half the quota cannot reach, and it is where these bugs live.</b>
    /// <c>LabourQuota</c> decides how many of a job the village <em>asks for</em>; since D109
    /// the player's own number is what staffs the building. So every guard that runs an
    /// unattended village is testing the planner, and the player is testing the doer.
    /// </remarks>
    private static int StaffEvery(SimWorld world, JobKind kind)
    {
        int seats = 0;
        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Kind == kind && !workplace.IsSite)
            {
                world.SetStaffing(workplace, workplace.Capacity);
                seats += workplace.Capacity;
            }
        }

        return seats;
    }

    /// <summary>⭐ A met log limit stops a forester the player posted.</summary>
    /// <remarks>
    /// <b>D139's bug, one job over</b> — found by sweeping the controls after D144 rather than
    /// by Joe hitting it. The check D139 added lives in the woodcutter's branch and nowhere
    /// else, while <c>LabourQuota.StoppedByAStockLimit</c> has arms for <em>both</em> timber
    /// jobs. So the planner obeys a Logs limit and the doer never heard of it, and a forester
    /// the player staffed fells for ever past the number in the box.
    /// </remarks>
    [Fact]
    public void ALogLimitStopsAForesterThePlayerPosted()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        loop.Step(config.TicksPerYear * 20);
        Assert.True(StaffEvery(world, JobKind.Forester) > 0, "Nowhere to post a forester.");

        int atTheLimit = world.LogsInWarehouses();
        world.SetStockLimit(Goods.Logs, atTheLimit + 20);
        loop.Step(config.TicksPerYear * 15);

        int held = world.LogsInWarehouses();
        _output.WriteLine(
            $"logs in store: {atTheLimit} when the limit of {atTheLimit + 20} was set, "
            + $"{held} fifteen years later.");

        // Generous, for the reason AFirewoodLimitStopsTheWoodcutters gives: work in flight
        // lands after the limit bites, so the stock overshoots a little and then holds.
        Assert.True(held <= atTheLimit + 20 + (config.CutYield * 4),
            $"Logs settled at {held} against a limit of {atTheLimit + 20}. A forester the "
            + "player posted is still felling past the number in the box (D139, one job over).");
    }

    /// <summary>⭐ And a met food limit stops a gatherer the player posted.</summary>
    /// <remarks>
    /// <para>
    /// The same gap on the third good. <c>LabourQuota</c> zeroes foragers outright when
    /// <c>IsMet(Food, FoodInGranaries())</c>, so the intent that a food limit stops the
    /// gathering is already the design — it simply never reached the branch where gathering
    /// actually happens.
    /// </para>
    /// <para>
    /// <b>⚠️ And it is the one that can cost lives, so it is obeyed rather than argued with
    /// (D42).</b> The saying-so happens once, when the limit is set — <c>SetStockLimit</c>
    /// warns about a number below the survival floor and then does as it is told. A control
    /// that quietly declines to work on the one good that matters is worse than one that
    /// obeys: the player would have no way to tell it apart from a bug.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// <b>⚠️ TWO ARMS, BECAUSE THIS ONE CAN PASS VACUOUSLY AND ALMOST DID.</b> Gathering is
    /// gated on <c>needsFood</c> — my larder is short, <em>or</em> the granary is below what
    /// the village has ROOM for — so a granary near its capacity stops the gatherers whatever
    /// the player asked for. A one-armed version of this guard was green before the fix, and
    /// it was green because <c>FoodTheVillageHasRoomFor</c> was already binding. **The control
    /// arm is what makes the number mean the limit rather than the ceiling** — the same shape
    /// as <c>TheUnlimitedVillageReallyWouldHavePassedThatLimit</c>, and D52's lesson that a
    /// comparative test has two villages and either can be the broken one.
    /// </remarks>
    [Fact]
    public void AFoodLimitStopsAGathererThePlayerPosted()
    {
        // ⚠️ POSED WITHOUT THE FOUNDERS' TOOLS (D391): with a quarter more on every gather the
        // uncapped village sits at the granary's brim (2,698 against a limit set at 2,700), so
        // the limit binds nothing and the guard's own anti-vacuity fires. The claim is the
        // limit's, not the tool's — the tools stay in the cart here.
        SimConfig config = VillageFixtures.Village with { CartTools = 0 };
        int settle = config.TicksPerYear * 20;
        int after = config.TicksPerYear * 10;

        SimLoop capped = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        capped.Step(settle);
        Assert.True(StaffEvery(capped.World, JobKind.Forager) > 0, "Nowhere to post a gatherer.");

        int start = capped.World.FoodInGranaries();
        int limit = start + 100;
        capped.World.SetStockLimit(Goods.Produce, limit);
        capped.Step(after);

        SimLoop free = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        free.Step(settle);
        StaffEvery(free.World, JobKind.Forager);

        int freePeak = 0;
        for (int tick = 0; tick < after; tick++)
        {
            free.StepOnce();
            freePeak = System.Math.Max(freePeak, free.World.FoodInGranaries());
        }

        _output.WriteLine(
            $"food in granaries: {start} when the limit of {limit} was set, "
            + $"{capped.World.FoodInGranaries()} ten years later; "
            + $"the same village uncapped peaked at {freePeak}.");

        Assert.True(freePeak > limit,
            $"An uncapped village never got past {freePeak} against a limit of {limit}, so the "
            + "limit bound nothing and this guard proves nothing (D7). The granary's own "
            + "capacity is the thing to suspect — gathering is gated on room, not on the limit.");

        Assert.True(capped.World.FoodInGranaries() <= limit + (config.GatherYield * 4),
            $"Food settled at {capped.World.FoodInGranaries()} against a limit of {limit}.");
    }
}

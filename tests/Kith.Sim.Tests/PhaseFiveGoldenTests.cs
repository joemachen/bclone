using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The golden over Phase 5's chains — a posed village with every production building in it, on the shipped data.
/// </summary>
/// <remarks>
/// <para>
/// <b>Phase 5's exit gate, item 2</b> (`specs/phase-5-golden.md`). D642's audit found that no pinned golden reached the
/// smithy, the quarry, the mine, the mill, the bakery, the well, a bridge, the trading post and its boat, or the barn and
/// its herd. Nothing unattended ever builds them, so they are posed — the unlock gates skipped, each unlock keeps its own
/// tests — and **this golden pins the chains, not the unlocks.**
/// </para>
/// <para>
/// <b>⚠️ The pose plays like a player, and that is measured, not assumed (D648, §11).</b> A farm handed over finished at
/// tick 0 took two of four founders off the wood all year and froze them; the farm is <em>marked</em> here instead, and
/// its ground painted the tick it stands. The bridge waits for the village to have held 10 (its unlock is the villagers'
/// own history and cannot be posed), and the herd comes by boat on an order rather than standing at tick 0 (D643).
/// </para>
/// <para>
/// <b>⛔ A GREEN GOLDEN CAN MEAN "NOT COVERED" (D157)</b>, so <see cref="EveryPhaseFiveChainTurnsOver"/> stands beside the
/// hash in the same run and fails if any chain stops turning over — exactly the state D642 found every golden in.
/// </para>
/// </remarks>
public sealed class PhaseFiveGoldenTests
{
    private readonly ITestOutputHelper _output;

    public PhaseFiveGoldenTests(ITestOutputHelper output) => _output = output;

    /// <summary>Years the pose runs for.</summary>
    /// <remarks>
    /// <b>Twenty, measured (§11.1).</b> Every chain has turned over by year 18 — the herd lands in year 11, the first cull
    /// comes in year 16, tools in years 15 and 18 — and nobody dies before year 29, so the pinned village is one that lives.
    /// </remarks>
    private const int Years = 20;

    // ⭐ FIRST TAKEN with the pose (D648). ⚠️ WHEN THIS MOVES, SAY WHY IN ONE SENTENCE AND WRITE IT HERE (D152): any change
    // to a Phase 5 chain will move it, which is the point of it (§5.6).
    // RE-TAKEN (D661) — the tailor: the posed lodge's and herd's leather is counted (`LeatherEverHeld`, hashed), crosses
    // fifty and learns the tailor's shop, which is this village's first learned-by-doing moment (`ShownTheTechTree`,
    // hashed); and the overland neighbour makes clothing (a stock slot, hashed). Proved to move for those three alone:
    // with the counter unmixed, the neighbour rows gone and the unlock out of reach, both old constants pass.
    // Was 9279994292569338767.
    // RE-TAKEN (D678) — the workshop: the overland neighbour makes handcarts (a stock slot, hashed — D587's rule that the
    // three make every good the game has, `TradeRowsTests`), the same cause as D661's third. This village fells 1,050 logs
    // in its twenty years and does not learn the workshop (2,500 then; 1,500 since D682, still out of reach). ⭐ PROVEN TO BE THE ONLY REASON: with that one
    // neighbour line switched off, both old constants pass; the first full run, before the line existed, held them.
    // Was 2244450603637359139.
    // RE-TAKEN (D697), BOTH — clothing and handcarts start at a limit of 50 (Joe, 2026-11-06: "unlocked items should start at 50 by
    // default"); a set limit is hashed. ⭐ PROVEN BY ABLATION: with the two keys removed from `starting_stock_limits` and D696's first
    // leg kept, both old constants pass — the leg moved nothing, the limits moved everything. Was 1335932601571545014.
    // RE-TAKEN (D711), BOTH — hay starts at a limit of 2,000 (Joe, 2026-11-07: "Hay at 2,000"); a set limit is hashed. ⭐ PROVEN NOT
    // TO PLAY DIFFERENTLY: a probe over the same twenty years read at most 498 hay held and 5 head, so the 2,000 row never binds.
    // Was 4787056045438129767.
    // RE-TAKEN (D728), BOTH — a forester plants nothing in winter (Joe, 2026-11-11: "should a forester plant trees in the
    // winter? seems weird"). This village's foresters plant, so its winters play differently. ⭐ PROVEN BY ABLATION: with
    // `SeasonRules.IsPlanting` true in every season (which switches the door, the tile-picker, the arrival, the seats and the
    // notes off at once) both old constants pass. Was 12846455207324797399.
    // RE-TAKEN (D735), THE POSED ONE — real heights (Joe: "Uphill is slower", "Any slope and as you recommend"): the shipped
    // valley has hills, a slope raises a tile's price in the one cost field, so every walk is re-priced, and the heights are
    // hashed. ⭐ PROVEN BY ABLATION: with `height_levels` 1 in the shipped data (every valley flat, so no slope and no height mixed) both old values pass. Was 2488598668680717856.
    // RE-TAKEN (D736) — the hills smoothed (Joe, playing Hilly: "things look a little weird"): 256 fine levels in place of 16, the ground smoothed before rounding, steepness counted land to land. The flat valley's path is untouched (`height_levels` 1 returns before any of it), so the ablation above still stands. Was 3617843879071782529.
    // RE-TAKEN (D778), BOTH — water at home (`water-need.md §2b`): this village has a well, and its households now go when their
    // jar runs low (every 40/n days for n living) instead of every 20, and the jar is hashed in place of the day; and the pose
    // keeps 100 firewood, not 300, because at 300 the herd hung on one boat (the keep line says how it was measured). Those are
    // the commit's two changes to what this village runs; nothing else in it touches the sim. Was 1863475448240955389.
    // RE-TAKEN (D779), BOTH — the river bank (`water-need.md §5` step 3) and Joe's jar of 120: this village has a well, so its
    // households near the river go to the bank and the rest go a third as often. ⭐ PROVEN BY ABLATION: with the bank never offered
    // and `water_jar` back at 40 in the data, both old values pass. Was 2969974743799576693.
    // RE-TAKEN (D782) — a jar is low at five days' drink (`water_low_days`), not "less than a day's" (which at a jar of 120 was only ever empty), and the trip is asked whenever an adult stands at their door, not only where a rest began (Joe: "any time at home"). ⭐ PROVEN BY ABLATION: with D781's rule put back (no ask at home, "less than", one day) the old value passes; the D782 commit's other sim change, the unhoused sentences, changes no state. Was 11880347252707744900.
    // RE-TAKEN (D804), BOTH — contentment is hashed AND an unsettled couple waits twice the interval (W2 step 4): this posed village has unsettled parents, so a child comes later. ⭐ PROVEN BY ABLATION: with the fields unmixed it still moves (18337630040874823943 — the births changed), and with the wait off as well the old value passes. Was 8844724117288582951.
    // RE-TAKEN (D825) — barley is learned (the gate), the shipped config carries barley's limit, and the neighbours trade it as they do wheat — the lowlands grow 500, the hills and the grazing country want 500 (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate out of reach and the limit out, the value still moves; with the neighbours' barley taken out as well, the old value passes. Was 445368129225179064.
    // RE-TAKEN (D836) — ale's starting limit (50, hashed) and the neighbours trade it — the lowlands brew 25, the hills want 25 (W3, `tavern.md §5.3`). ⭐ PROVEN BY ABLATION: with the limit out and the neighbours' ale in, the value still moves (15036542233002265202); with the neighbours' ale out as well, the old value passes. The rest of W3 moves nothing here: the whole tree reads the same as the slice's step 2 alone. Was 7531960130798403897.
    // RE-TAKEN (D1188) — food reaches the table (`food-reaches-the-table.md §3–§4`): the meal rule and its fetch, the laborer's carry, and the barn's buffer given room (`barn_store_cap`). ⭐ PROVEN BY ABLATION: with `VarietyIsAsked` false, the carry taken out of `Decide` and the barn's row back to no room, the old value passes; any two of the three do not. Was 12868915534037314311.
    // RE-TAKEN (D1189) — a child's errand no longer keeps an able adult home (`storage-and-distribution.md §14.9.1`, Joe's "fix it here"). ⭐ PROVEN BY ABLATION: with the child holding the claim again, the old value passes; the over-room carriers move nothing here. Was 11083416361283803331.
    private const ulong PhaseFiveGoldenHash = 5912736943795940182UL; // 12016533901989141128 until a new bridge kept a tile off every home's yard (D1391): this posed village marks the first crossing it may, and that one ran beside a yard, so its bridge is the next one along (proved by ablation: the refusal off gives this number back; the yards' own ring moves nothing). Before that, 9584944219901891953 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 12021292236405317108 until work paint cleared the home paint under it (D1365, Joe: "Yes, clear it"; proved by ablation: the clearing off gives this number back). 8948186609858995422 until the post's number made what it holds, and the Phase 5 pose holding 400 there, measured (D1361; proved by ablation: the merchant's two files at cee73fa0 and the pose at 100 give the old number). 5380103909857767995 until Joe's scale of trade values (D1360; proved by ablation: HEAD's values on the step's tree give the old number). 10178094319193646781 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 15347880703562449229 until Tobin no sooner than Year 25 (D1353; proved by ablation: carter_first_year 1 gives the old number).  13998921675121543300 until the drove (D1345): the four cattle the post orders walk from the post to the barn now, a tile a tick, so the herd lands days later than it did (`holding-pen.md §5.8`). ⭐ PROVEN BY ABLATION: with the drove landing at once and taking no id, the old value passes. Before that, 3371814072976092766 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames alone unmixed the old value passes, so nothing is played differently. Before that 17231288995233060474 until bad years came rarer (D1314, `drought.md §5.1`, Joe: *"they should be rarer"*): dry years 12–20 apart, blights 16–24, four years between any two, and this village's dry years were 6, 14 and 20, now 6 alone — ⭐ PROVEN BY ABLATION: with the old spacing (6–10, 8–12, never the same year) the old values pass, this pose's two and the other's; 1915345998125324614 until the way onto a bridge was kept clear (D1312, `bridges.md §4.2`, Joe: *"how can we prevent houses from being built in front of bridges"*): this posed village raises a bridge and builds beside it — ⭐ PROVEN BY ABLATION: with the approach kept at no tiles the old values pass, this pose's two and the other's; 2268492657792378054 until the economy review's C1 (D1292, `economy-review.md`): a shipped game founds with handcarts' limit at 10 and the drinks' at 150, and the limits are hashed (D697) — ⭐ PROVEN BY ABLATION: with the starting limits back (handcarts 50, ale, cider, perry and mead 50, planks 300, roof tiles 200) the old value passes, the tavern's stock, the honey and the milk's cap left in; 4459222669918018503 until a hut emptied only as far as the stores have room, and a fisher's or hunter's food with nowhere to go back into the hut (D1280, `food-in-the-huts.md §5a`, Joe: *"Build (A)"*): this posed village's huts clear their buffers into storage — ⭐ PROVEN BY ABLATION: with both switched off (the cap's room lifted, `TookItBackToTheHut` refusing) both old values pass; 7473354873040413338 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): each of A (a builder's load goes to the site first), B (a second builder fetches only what is still owed), D (the yard learned at 1,000 stone laid, not a quarry in spring) and E (cut stone and slate limits 40 and 20) moves it alone — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly; 2547158204637598472 until the mason's yard and the kiln were learned (7H, D1255, `materials.md §0` call 4): this posed village has a quarry standing in spring and has baked 2,000 bread, so it learns both — their latches and the starting limits of cut stone, slate, clay, bricks and roof tiles are hashed — ⭐ PROVEN BY ABLATION: with both latches never set, both values pass; either alone set moves them; the sawpit's moves nothing here; 4750433729404624341 until the creamery was learned (7G, D1253, `kitchen.md §0` call 6): this posed village keeps cattle with a herdsman, so a spring teaches it the creamery — its latch (`0xCE`) and the starting limits of milk and cheese are hashed — ⭐ PROVEN BY ABLATION: with the creamery's latch never set, both values here pass, and the smokehouse's latch alone moves nothing here; 6258718123770926718 until the neighbours kept pigs, hens and goats (7F, D1249, `farmyard.md §0` call 7): a woken region hashes a neighbour's herds where not nought and the boats ask after each kind — proven by ablation, the neighbours' new herds alone move it (with them out, the old value passes; with them in and selective breeding gone, it moves); 2242766264441716134 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`): a forager's autumn trip on the deep wood or its edge brings nuts or roots, held as their own goods — proven by ablation, the forage piece alone moves it and the hunt's kinds and trapping alone move nothing; 10921967014461768937 until rye was learned at the first dry year's warning (D1242, `fields-garden.md §7`): this village is told a dry year, so it remembers rye — the latch (`0xCB`) and rye's starting limit (2,000) are hashed — ⭐ PROVEN BY ABLATION: with the tag out alone it still moves; with the tag and the limit out, the old value passes; 15261793503358980787 until barley waited for 14,000 forage (D1223, `barley.md §11.7`; ablated: 8,000 back, it returns); 16502485196087387248 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 16278061635152804160 until the place a technique was first worked out was hashed (D1179, `building-history.md §8.3`, piece 2 of Joe's Willowdale note 14, his *"Start part 2"*): this village works a technique out at a workplace, and Remove now reads where — ⭐ PROVEN BY ABLATION: with the `0xBB` mix out every hash this piece moved gives back exactly its value before; 4003011405424396946 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 16918423107415108998 until the woodcutter's hut paid no stone and a building that stands was worked the same day (D1134, Joe: *"1&2"*) — each alone moves it; ⭐ PROVEN BY ABLATION: with the hut at 9, the cabins at 0 and the pass on its cadence alone, every hash D1134 moved gives back exactly its value before; 12830024350984046900 until no forester planted under a building (D1126, Joe: *"yes stop saplings from growing under buildings"*): this village's foresters had planted the grass under a roof — ⭐ PROVEN BY ABLATION: with the planting refused on the fountain's square alone (D1116's rule) both hashes give back exactly their values before; 10586131403961844489 until the Shining Rock's hall box and the carter's record hashed by kind (W12, D1115): this village's posed hall ticks the Rock's hall box at a season's turn (iron 216 of 500, no fountain box), and its carter's record is mixed by kind — the record's length alone would have moved it too — ⭐ PROVEN BY ABLATION: with the dense mix cut to the 42 kinds before W12 and the season's ask of the boxes out, both hashes give back exactly their values before; 5993187876070194901 until the wandering carter (W11, D1106, Joe: *"he comes once in a blue moon or when certain conditions are met"*): his visit, his road and his record are hashed in this village's run — ⭐ PROVEN BY ABLATION: with `carter_comes` false in the data both hashes give back exactly 5993187876070194901 and 9057718153241306293; 11713061401762656033 until coats and handcarts rode the river (W11, D1106, `caravan.md §5.7`): the upriver town's boats now carry them — ⭐ PROVEN BY ABLATION: at `71196257`, the commit before the rows moved (nothing else in the sim differs), both hashes give back exactly their values before; 9831104235791768763 until the band walking in and waiting to be greeted (D1101, Joe: *"i want them to walk to the center and wave … until the player acknowledges their arrival"*): this village's bands walk in from the edge and, ungreeted, settle at the season's turn — ⭐ PROVEN BY ABLATION: with `nomads_walk_in` false in the data both hashes give back exactly their values before; 17379223600806464236 until barley waited for 8,000 forage (D1100, Joe: barley "should unlock a few years later"): this village learns barley later — ⭐ PROVEN BY ABLATION: with `barley_unlock_forage` 5,000 in the data and the default both hashes give back exactly their values before; 2200298219048707742 until the well's dry-year reach went from 6 to 12 tiles, the homes' own (D1099, Joe: *"the well should cover a radius of 12 tiles, same as homes"*): this village's dry years keep more of its fields whole and put out a fire they would have lost — ⭐ PROVEN BY ABLATION: with `drought_well_reach_tiles` 6 in the data and the default both hashes give back exactly their values before; 8616464036933709192 until a tend that picked a beast he cannot reach went on to the next (D1066): this village's herdsman, whose pick fell on ground he cannot work, walked home and now goes on to the next head of his cattle — ⭐ PROVEN BY ABLATION: with the next-head pick out of `TrySetOutToTend` both hashes give back exactly their values before; the shearing's errand hold and the drawn count move nothing here (cattle are not shorn; the view is not hashed); 1519100662202420775 until the herdsman stayed out with his herd (D1065, Joe: *"stay out with the flock"*): this village's herdsman, the herd's work done, goes beast to beast among his cattle, and back to them after a haul, rather than home — ⭐ PROVEN BY ABLATION: with `herd_stays_out` false in the shipped data both hashes give back exactly their values before; the fold (D1064) moves nothing here (cattle are not shorn); 4356832195687574466 until the herdsman tended his herd (D1060, Joe's call 14): this village's herdsman, the herd's work done, walks out from a rest at home to stand among his cattle, spring to autumn — where he stands, and when he is home, are hashed — ⭐ PROVEN BY ABLATION: with `herd_tend_ticks` 0 in the shipped data both hashes give back exactly their values before; the shearing in the field (D1059) and the tailor's coat (D1058) move nothing here, as that ablation shows; 7165163151112381202 until the lowlands kept a flock (D1046, Joe: sheep by chance on any trade boat): the lowlands' 8 sheep are a neighbour's flock, hashed — ⭐ PROVEN BY ABLATION: with their `MakesHerds` out of `SimConfig` both hashes give back exactly their values before; the chance itself moves nothing here (cattle at 100 skip the roll, and this village orders no sheep); 16347365588037750004 until W10's herdsman carrying his own barn (D1044): this village's herdsman now carries the barn's buffer (the cull's meat and hides) to a store himself, where before only a spare marketer did — ⭐ PROVEN BY ABLATION: with the carry out of `TryKeepTheHerd` both hashes give back exactly their values before; 274728399760817377 until W10's wool coat (D1042): the hills make 25 wool coats and the wool coat starts at a limit of 50, both hashed — ⭐ PROVEN BY ABLATION: with both out it gives this one back exactly (the limit alone does not: this village's region wakes); 5720311571204459504 until W10's wool (D1041): the hills make 25 wool and wool starts at a limit of 50, both hashed — ⭐ PROVEN BY ABLATION: with wool's limit out alone it still moves; with the hills' wool out as well both hashes give back exactly their values before; 5961215699662939363 until W10's sheep (D1040): the hills keep 8 sheep from the season the region wakes, and a neighbour's flock is hashed — ⭐ PROVEN BY ABLATION: with the hills' `MakesHerds` empty in `SimConfig` the old value passes exactly (this village's barn is never picked, so it asks the boats for nothing); 3789543572036392076 until fire (D1021): this village's dry summers come with a builder at work, so a fire comes in each and its state is hashed — ⭐ PROVEN BY ABLATION: with `fire_in_dry_summers` false in the shipped data both hashes give back exactly their values before; 16722861818491377789 until blight (D1017): this village learns barley and its fields ripen seventeen autumns, so blight's gate opens and its state is hashed and its blight years blacken the struck crop — ⭐ PROVEN BY ABLATION: with `blight_after_harvests` 0 in the shipped data both hashes give back exactly their values before; 6524731176522561939 until drought (D1011): the posed farm ripens seventeen autumns and meets three dry years in twenty (W8's state is hashed, the withered tiles bring in nothing) — ⭐ PROVEN BY ABLATION: with `drought_after_harvests` 0 both hashes give back exactly their values before; 7276134565913770882 until the reap re-asked on arrival (D1004): a farmer of this village walking out to a ripe field when its wheat row was met reaped it, and now turns back — ablated (the re-check out of `ArriveInTheField`) it gives this one back exactly; the farm memory's held crop (D1004) and the hunter's carcass move nothing here; 4462165889080464177 until the gate at fifteen people (D993) — ablated (`founders_remedies` 0, `fever_arrives_people` 0) it gives back the value before D990 exactly; 13483925512609467079 until fever from outside and the founders' chest (D990) — ablated (`founders_remedies` 0 and `fever_arrives_people` 0 in the data) it gives this one back exactly; 11285434342565806978 until the infirmary's floor (Joe's call 13(a), D987): this village's first outbreak came within two years of its first illness, and is learned later now — ablated (`infirmary_outbreak_at` 0 in the data and the default) it gives 7766312145154960738 back exactly, the value before D984; 7766312145154960738 until W6 piece 3's first outbreak (D984): `FirstOutbreakTick` is hashed — ablated (`infirmary_outbreak_at` 0 in the data and the default) it gives this one back exactly; 4028008236948000443 until W6 piece 2's herbs and remedy (D957): their starting limits (20, 10) are hashed — ablated (the two rows out of the shipped data), it returns; 11118347917874621000 until W6 piece 2 (D955): fever — ablated (fever off where it is read, `SimConfig.FeverOn`), it returns; 16649130321103376322 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns; 17547705163985531949 until W5 (D928): the new trades grow skill — ablated, it returns

    // Was 6069163189267979265 before D661; 9357705984530611765 before D678 (the neighbour's handcarts, as above).
    // Was 16129168920486327744 before D697 (the two starting limits, as above); 9909556109334633121 before D711 (hay's limit, as above).
    // Was 14087957849486892753 before D728 (planting waits for spring, as above).
    // Was 7275266205845974493 before D735 (real heights, as above). ⚠️ First read as unmoved: the test stops at its first
    // failed assert, and the posed hash above failed first, hiding this one until it was re-taken.
    // Was 11978217067257029817 before D736 (the hills smoothed, as above) — caught on the re-run this time.
    // Was 4967655042257212333 before D778 (water at home and the keep of 100, as above) — read off the same run as the posed one.
    // Was 1205823903075181310 before D779 (the river bank and the jar of 120, as above).
    // RE-TAKEN (D782), with its golden above, for the same reason and the same ablation: D781's water rule put back, the old value passes. Was 13179634247122399127.
    // RE-TAKEN (D804), BOTH — contentment is hashed AND an unsettled couple waits twice the interval (W2 step 4): this posed village has unsettled parents, so a child comes later. ⭐ PROVEN BY ABLATION: with the fields unmixed it still moves (18337630040874823943 — the births changed), and with the wait off as well the old value passes. Was 6070121895935123193.
    // RE-TAKEN (D825) — barley is learned (the gate), the shipped config carries barley's limit, and the neighbours trade it as they do wheat — the lowlands grow 500, the hills and the grazing country want 500 (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate out of reach and the limit out, the value still moves; with the neighbours' barley taken out as well, the old value passes. Was 15333510983062186004.
    // RE-TAKEN (D836), with its golden above, for the same reasons and the same ablation (with the limit out alone, 6964392450488988208). Was 7492117756545715779.
    // RE-TAKEN (D1188), with its golden above, for the same reasons and the same ablation (the variety rule, the carry and the barn's room out, the old value passes). Was 7725879074390793158.
    // RE-TAKEN (D1189) with its main, the same cause; with the child holding the claim again the old value passes. Was 7438627933383713035.
    private const ulong PhaseFiveBeforeAnybodyGotBetter = 18203205058516784260UL; // 12494377056993581400 until a new bridge kept a tile off every home's yard (D1391): this posed village marks the first crossing it may, and that one ran beside a yard, so its bridge is the next one along (proved by ablation: the refusal off gives this number back; the yards' own ring moves nothing). Before that, 8915386948369714982 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 3549786401763538431 until work paint cleared the home paint under it (D1365, Joe: "Yes, clear it"; proved by ablation: the clearing off gives this number back). 9880659707049478036 until the post's number made what it holds, and the Phase 5 pose holding 400 there, measured (D1361; proved by ablation: the merchant's two files at cee73fa0 and the pose at 100 give the old number). 7052515331657459329 until Joe's scale of trade values (D1360; proved by ablation: HEAD's values on the step's tree give the old number). 18165638942746595079 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 12645862875176052572 until Tobin no sooner than Year 25 (D1353; the same ablation passed it).  10939754611108380152 until the drove (D1345): the four cattle the post orders walk from the post to the barn now, a tile a tick, so the herd lands days later than it did (`holding-pen.md §5.8`). ⭐ PROVEN BY ABLATION: with the drove landing at once and taking no id, the old value passes. Before that, 16504106189257707330 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames alone unmixed the old value passes, so nothing is played differently. Before that 14979710434962802366 until bad years came rarer (D1314, `drought.md §5.1`, Joe: *"they should be rarer"*): dry years 12–20 apart, blights 16–24, four years between any two — the same ablation; 9024269115317131014 until the way onto a bridge was kept clear (D1312, `bridges.md §4.2`, Joe: *"how can we prevent houses from being built in front of bridges"*): this posed village raises a bridge and builds beside it — ⭐ PROVEN BY ABLATION: with the approach kept at no tiles the old values pass, this pose's two and the other's; 17421406055066016902 until the economy review's C1 (D1292, `economy-review.md`) — the same ablation: with the starting limits back (handcarts 50, the drinks 50, planks 300, roof tiles 200) the old value passes; 11016245216422781069 until the §5a carry (D1280, `food-in-the-huts.md §5a`) — the same ablation: with the cap's room lifted and `TookItBackToTheHut` refusing, both old values pass; 7860403329587910977 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): each of A (a builder's load goes to the site first), B (a second builder fetches only what is still owed), D (the yard learned at 1,000 stone laid, not a quarry in spring) and E (cut stone and slate limits 40 and 20) moves it alone — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly (hidden behind the golden above until it was re-taken); 17517388277651271421 until the mason's yard and the kiln were learned (7H, D1255; with its golden above, the same ablation — hidden behind it until it was re-taken); 13866428771578871472 until the creamery was learned (7G, D1253; with its golden above, the same ablation: the creamery's latch never set, it returns); 13469962751154233829 until the neighbours kept pigs, hens and goats (7F, D1249; ablated: with the neighbours' new herds out it returns, and with selective breeding's row out it does not move); 10474916422535505583 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 1240990310136783130 until rye was learned at the first dry year's warning (D1242, with its golden above, the same ablation: the tag and rye's limit out, the old value passes); 3661076352587950791 until barley waited for 14,000 forage (D1223, `barley.md §11.7`; ablated: 8,000 back, it returns); 3089187015333505638 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 15341235265632140295 until the place a technique was first worked out was hashed (D1179, `building-history.md §8.3`, piece 2 of Joe's Willowdale note 14, his *"Start part 2"*): this village works a technique out at a workplace, and Remove now reads where — ⭐ PROVEN BY ABLATION: with the `0xBB` mix out every hash this piece moved gives back exactly its value before; 14722203755264835511 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 6475853733215985588 until the woodcutter's hut paid no stone and a building that stands was worked the same day (D1134), as the hash above — the same ablation gives it back exactly; 12994270772567710419 until no forester planted under a building (D1126), as the hash above — the same ablation gives it back exactly; 11894496250345266492 until the Rock's hall box and the record by kind (D1115), as the hash above — the same ablation gives it back exactly; 9057718153241306293 until the wandering carter (D1106), as the hash above — the same ablation gives it back exactly; 5083358356556747905 until coats and handcarts rode the river (D1106), as the hash above — the same ablation gives it back exactly; 6536952856621203210 until the band walked in (D1101), as the hash above — the same ablation gives it back exactly; 17162032204747864816 until barley waited for 8,000 (D1100), as the hash above — the same ablation gives it back exactly; 10606020098016170439 until the well's reach went to 12 (D1099), as the hash above — the same ablation gives it back exactly; 2650561006314771144 until a tend that picked a beast he cannot reach went on to the next (D1066), as the hash above — the same ablation gives it back exactly; 6726233448166566798 until the herdsman stayed out with his herd (D1065), as the hash above — the same ablation gives it back exactly; 11272494310264757366 until the herdsman tended his herd (D1060), as the hash above — the same ablation gives it back exactly; 14417010049120694894 until the lowlands kept a flock (D1046), as the hash above — the same ablation gives it back exactly; 8743331331680857849 until W10's herdsman carrying his own barn (D1044), as the hash above — the same ablation gives it back exactly; 11721804962988701010 until W10's wool coat (D1042), as the hash above — the same ablation gives it back exactly; 15128429344022848909 until W10's wool (D1041), as the hash above — the same ablation gives it back exactly; 17199353009406226036 until W10's sheep (D1040), as the hash above — the same ablation gives it back exactly; 1946110886552965685 until fire (D1021), as the hash above — the same ablation gives it back exactly; 13551140520354188706 until blight (D1017), as the hash above — the same ablation gives it back exactly; 7939404806667352038 until drought (D1011), as the hash above — the same ablation gives it back exactly; 6531550462821520717 until the reap re-asked on arrival (D1004), as the hash above — the same ablation gives this one back exactly; 18422406275595678511 until the gate at fifteen people (D993) — ablated it gives back the value before D990; 14431308527052686018 until fever from outside and the founders' chest (D990) — ablated it gives this one back exactly; 17738976010996803167 until the infirmary's floor (D987), as the hash above — ablated it gives 14854805685261856809 back exactly, the value before D984; 14854805685261856809 until W6 piece 3's first outbreak (D984): `FirstOutbreakTick` is hashed — ablated (`infirmary_outbreak_at` 0 in the data and the default) it gives this one back exactly; 5194291615902493410 until W6 piece 2's herbs and remedy (D957): their starting limits (20, 10) are hashed — ablated (the two rows out of the shipped data), it returns; 822619860984788990 until W6 piece 2 (D955): fever — the same ablation returns it (⚠️ hidden behind the posed hash on the first read, as D735 warns); 9256311339531262200 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns; 15668389185294869277 until W5 (D928): the new trades work faster as they master — the same ablation returns it

    // One run for both facts: twenty posed years are the dearest thing in this file, and determinism makes sharing them safe.
    private static readonly Lazy<(ulong Hash, ulong WithoutSkills, Coverage Seen)> Run = new(PoseAndStep);

    [Fact]
    public void ThePosedPhaseFiveVillageRunsTheSameWayEveryTime()
    {
        (ulong actual, ulong withoutSkills, _) = Run.Value;

        _output.WriteLine($"hash after {Years} years: {actual}; ignoring skills: {withoutSkills}");

        Assert.Equal(PhaseFiveGoldenHash, actual);
        Assert.Equal(PhaseFiveBeforeAnybodyGotBetter, withoutSkills);
    }

    [Fact]
    public void EveryPhaseFiveChainTurnsOver()
    {
        Coverage seen = Run.Value.Seen;

        _output.WriteLine(
            $"over {Years} years: wheat {seen.Wheat}, flour {seen.Flour}, bread {seen.Bread}, stone quarried {seen.Stone}, "
            + $"iron mined {seen.Iron}, tools forged {seen.Tools}, water-drawing ticks {seen.WaterTicks}, crossings {seen.Crossings}, "
            + $"days a boat was docked {seen.DockedDays}, cattle landed {seen.Landed}, calves born {seen.Born}, leather {seen.Leather}; "
            + $"alive {seen.Alive} of {seen.People}");

        Assert.True(seen.Wheat > 0, "Nothing was reaped: the marked farm never farmed.");
        Assert.True(seen.Flour > 0, "Nothing was ground at the mill.");
        Assert.True(seen.Bread > 0, "Nothing was baked at the bakery.");
        Assert.True(seen.Stone > 0, "The quarry dug nothing.");
        Assert.True(seen.Iron > 0, "The mine dug nothing.");
        Assert.True(seen.Tools > 0, "The smithy forged nothing.");
        Assert.True(seen.WaterTicks > 0, "Nobody ever drew water at the well.");
        Assert.True(seen.Crossings > 0, "Nobody crossed the bridge.");
        Assert.True(seen.DockedDays > 0, "No boat ever docked at the post.");
        Assert.True(seen.Landed > 0, "No boat ever landed cattle, so the trade bought nothing.");
        Assert.True(seen.Born > 0, "No calf was ever born in the barn.");
        Assert.True(seen.Leather > 0, "No beast was ever culled into leather.");
    }

    // ---------------------------------------------------------------

    private sealed class Coverage
    {
        internal int Wheat;
        internal int Flour;
        internal int Bread;
        internal int Stone;
        internal int Iron;
        internal int Tools;
        internal int WaterTicks;
        internal int Crossings;
        internal int DockedDays;
        internal int Landed;
        internal int Born;
        internal int Leather;
        internal int Alive;
        internal int People;
    }

    /// <summary>§11.1's pose, stepped <see cref="Years"/> years, with what each chain did along the way.</summary>
    private static (ulong, ulong, Coverage) PoseAndStep()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        var seen = new Coverage();

        // Marked, as a player marks one (D648): a finished farm at tick 0 outranks the founders' firewood all year.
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
        // ⚠️ KEEP 100, NOT 300 (D778) — measured. At 300 the herd hung on one boat: Larkspur's in the fall of Year 14 bought
        // two cattle only if the post held enough firewood to pay, and that was true at a water trip every 20 or 21 days and
        // false at 15, 19 and 25 (and at every jar from 40 to 80 once water moved home). At 200, 100 and 0 cattle landed,
        // calves were born and leather was culled in all 27 arms — 4 trip intervals on the old code, 5 jars on the new —
        // so 100 is the middle of a band, not the edge of one. The pose is a player's order either way.
        // ⚠️ HOLD 400 AT THE POST SINCE D1361 — measured. Until D1361 this was "keep 100", and everything above it went down; now the
        // number is what the post holds, and 100 firewood no longer buys a cow at Joe's 1,000 (D1360): no cattle landed. Held at
        // 100 nothing landed; at 200, 300, 400, 500, 600, 700 and 800 two cattle landed, 10–13 calves were born and 70–110 leather
        // culled in every arm, so 400 sits in the band, not at its edge.
        world.TradeKeep.Set(Goods.Firewood, 400);
        world.TradeBuy.Set(Goods.Stone, 50);
        Assert.True(world.SetTradeBuyHead(4).Allowed);

        Workplace? farm = null;
        Bridge? bridge = null;
        int lastLeather = 0, lastHead = 0;
        var carried = new Dictionary<int, int>();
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

            // A dig goes into the digger's arms and is hauled to the nearest store, never the face's own (D385), so it is
            // counted where it happens: stone or iron arriving in the arms of whoever is seated at the quarry or the mine.
            foreach (Villager v in world.Villagers)
            {
                Goods? dug = v.WorkplaceId == quarry.Id ? Goods.Stone : v.WorkplaceId == mine.Id ? Goods.Iron : null;
                int now = dug is Goods g ? v.Carried[g] : 0;
                int rise = now - carried.GetValueOrDefault(v.Id);
                if (rise > 0 && dug == Goods.Stone)
                {
                    seen.Stone += rise;
                }
                else if (rise > 0)
                {
                    seen.Iron += rise;
                }

                carried[v.Id] = now;
            }

            seen.Leather += Math.Max(0, barn.Store[Goods.Leather] - lastLeather);
            lastLeather = barn.Store[Goods.Leather];

            // A head more while a boat is docked was landed by it; a head more on any other tick was born.
            if (barn.HerdHead > lastHead)
            {
                if (world.BoatIsDocked)
                {
                    seen.Landed += barn.HerdHead - lastHead;
                }
                else
                {
                    seen.Born += barn.HerdHead - lastHead;
                }
            }

            lastHead = barn.HerdHead;
            seen.WaterTicks += world.Villagers.Count(v => v.Alive && v.State == VillagerState.DrawingWater);
            if (world.BoatIsDocked && world.Tick % (ulong)config.TicksPerDay == 0)
            {
                seen.DockedDays++;
            }
        }

        seen.Wheat = world.WheatEverReaped;
        seen.Flour = world.FlourEverGround;
        seen.Bread = world.BreadEverBaked;
        seen.Tools = world.ToolsEverForged;
        seen.Crossings = world.BridgeCrossings;
        seen.Alive = world.Villagers.Count(v => v.Alive);
        seen.People = world.Villagers.Count;

        return (StateHash.Compute(world), StateHash.ComputeIgnoringSkills(world), seen);
    }
}

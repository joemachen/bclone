using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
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
    private IdleReason? FarmIdleReason(Workplace farm)
    {
        if (Zones.WorkGroundTiles(farm.Id) == 0)
        {
            return new IdleReason(IdleKind.NoGround, $"{farm.Name} has no ground to work — paint some for it.");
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
            return new IdleReason(IdleKind.EnoughAlready, $"{farm.Name} has stopped reaping — you asked the village to keep "
                + $"{StockLimits.For(grown)?.Grouped()} {GoodsCatalog.NameOf(grown)} and it has {HeldAgainstItsLimit(grown).Grouped()} stored. "
                + "The crop stands until the village eats into it, and winter takes the rest.");
        }

        // ⚠️ A HARVEST STANDING IN AUTUMN WITH NOBODY TAKING IT. The one sentence in this
        // method that is about a loss rather than about idleness, and it is the reason the
        // method is worth having: winter takes what is left, and this is the last window in
        // which the player can do anything about it.
        if (MayReapToday() && StandingCropSixteenths(farm) > 0)
        {
            return new IdleReason(IdleKind.HarvestStanding, $"{farm.Name} has a crop standing and nobody reaping it — winter will "
                + "take what is left.");
        }

        // ⭐ An orchard's trees in fruit with nobody picking (7C): the fruit falls at winter; the trees stand.
        if (MayReapToday() && IsOrchard(farm) && TreesInFruitOn(farm) > 0)
        {
            return new IdleReason(IdleKind.HarvestStanding, $"{farm.Name} has fruit on its trees and nobody picking it — winter will drop what is left.");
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

        // An orchard sows nothing to learn from (7C): its trees are planted once.
        if (farm.Kind != JobKind.Farmer || farm.IsSite || IsOrchard(farm))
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
    /// <para>
    /// ⭐ <b>An orchard's ground is never tilled</b> (Joe, playing 7C: <i>"is 'tilled soil' look the intention?"</i> — no; asked,
    /// he chose <i>"Leave it grass"</i>, D1237): the trees go into turf, so a seedling there is pulled up to grass and grass stays
    /// grass. The orchard is a farmer's workplace, so every door that ploughs a farm's ground comes through here and asks.
    /// </para>
    /// </remarks>
    public bool Plough(GridPos tile)
    {
        if (Zones.WorkGroundOwner(tile) is int owner and not 0 && FindWorkplace(owner) is Workplace orchard && IsOrchard(orchard))
        {
            return Map.TerrainAt(tile) == Terrain.Sapling && SetTerrain(tile, Terrain.Grass);
        }

        return Map.TerrainAt(tile) is Terrain.Grass or Terrain.Sapling && SetTerrain(tile, Terrain.Field);
    }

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
            if (IsReapable(Map.TerrainAt(at)) && !limits.May(Map.CropAt(at)))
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
                // ⭐ And a tree in fruit (7C): an orchard asks for its hands to plant and to pick, and none in the years between.
                if ((sowing && IsSowable(here))
                    || ((IsStandingCrop(here) || here == Terrain.Fruiting) && limits.May(Map.CropAt(Zones.PositionOf(owned[t])))))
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

        // ⭐ AN ORCHARD PLANTS ITS GROUND ONCE AND PICKS ITS TREES (7C, `orchards-bees.md §5.2`) — its own walk, no sowing cap.
        if (IsOrchard(farm))
        {
            return NextTreeToWork(from, owned);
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
        // ⛔ AND NOT WHERE ANYTHING STANDS (D1126, Joe: *"yes stop saplings from growing under buildings"*). A forester's ground
        // can be painted under a building, and he planted there unseen — the saplings grew into trees under the roof. D1116
        // refused the fountain's square alone; this is the question regrowth asks (`RegrowthSystem`): a building, a bridge's
        // ends and deck, the fountain's ring.
        if (!SeasonRules.IsPlanting(Clock.Season)
            || !IsGroundToPlant(Map.TerrainAt(tile))
            || SomethingStandsAt(tile)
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
}

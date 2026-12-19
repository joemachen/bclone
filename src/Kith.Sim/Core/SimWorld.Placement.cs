using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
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

        // ⛔ AND A FOUNTAIN'S SQUARE KEEPS A TILE OF OPEN GROUND FROM ANY YARD (D1117; Joe, of the fountain set down against the
        // Bakers' yard: "it shouldn't be able to overlap with the home's fence"). A yard marked after it already keeps off —
        // `BesideAWell` asks the whole footprint (D604) — so this is the same ring asked the other way round: the square was set
        // down flush with a yard, the fence ran along its kerb and was drawn under it. Asked of the eight round every tile of the
        // footprint; a plain well is left as it was (a well beside a fence is no overlap).
        if (BuildingsCatalog[kind] is { WalkableBorder: > 0 } && YardBeside(onTheGround) is string besideYard)
        {
            return PlacementVerdict.No($"That is against {besideYard} yard — the square needs a tile of open ground round it.");
        }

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

            // ⛔ NOR ON THE WAY ONTO ONE (D1312, `bridges.md §4.2`; Joe: "how can we prevent houses from being built in front of
            // bridges"). The player's own placing keeps off it too, as it keeps off a doorstep and the lane at a gate.
            if (OnABridgesApproach(onTheGround[i]))
            {
                return PlacementVerdict.No($"That is the way onto {NameOfTheBridgeLedOntoAt(onTheGround[i])} — it would stand in front of it.");
            }

            // ⛔ NOR ON THE LANE IN FRONT OF A GATE (Joe, D448 — `fences-as-walls.md §9.3`). It was
            // allowed and shut the yard behind it; nothing entered a yard then, and the kitchen
            // garden will. One more lane tile the player may not build on, said in words.
            if (Zones.GateOwnerFacing(onTheGround[i]) is int gated and not 0)
            {
                string whose = FindHousehold(gated) is Household family ? FamilyWords.TheFamilys(family.Name) : "a family's";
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

        // ⛔ AND ITS DRAWN EDGE NOT OVER A YARD EITHER (D1163, Joe's Willowdale note 3). A building claims the tiles its centre-rule
        // covers and is drawn to its rectangle's edge: set off the grid, its wall can reach a third of a tile into the yard beside
        // it, and the fence is drawn under it. Asked of every tile the rectangle reaches into; the yard keeps off it the other way
        // round when it is marked (`FencedTilesFor`).
        List<GridPos> reached = FootprintOf(kind, where, facing).ReachedTiles();
        for (int i = 0; i < reached.Count; i++)
        {
            if (WhoseYard(reached[i]) is string yard)
            {
                return PlacementVerdict.No($"Its wall would stand over {yard} fence.");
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

            // ⭐ 7C: a tree is twenty years — the warning says so before the stroke (`orchards-bees.md §9`).
            Terrain.Orchard or Terrain.Fruiting =>
                $"A fruit tree stands there, planted in Year {Map.PlantedYearAt(position)} — building here grubs it up.",
            _ => null,
        };
}

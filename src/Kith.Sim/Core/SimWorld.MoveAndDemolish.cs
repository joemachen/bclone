using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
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
        ChangedOutsideTheTick();
        PlacementVerdict verdict = CanMoveTo(from, to, facing);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        BuildingKind kind = WhatStandsAt(from)!.Value;
        BuildingRecipe recipe = BuildingsCatalog.RecipeOf(kind);

        // ⭐ AND ITS NEW GROUND IS ASKED FOR, AS A MARK'S IS (B5, D497). Nothing was painted here, so
        // a move onto wood waited on the builder alone (D138), one tile at a time.
        AskForTheGroundUnder(FootprintOf(kind, to, facing), out IReadOnlyList<GridPos> asked);

        // A building on the move takes its stamps with it; its repair, if one was queued, is re-asked for
        // next season where it lands (`building-condition.md §7`).
        if (RepairSiteAt(from) is Workplace mending)
        {
            CancelConstruction(mending);
        }

        // A chapel on the move leaves its church rebuild behind: called off, what was delivered going back (7B).
        if (ChurchRebuildOn(from) is Workplace raising)
        {
            CancelConstruction(raising);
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
            facing: facing).ClearingAsked = asked;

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

        // ⛔ NOR ONE COMING DOWN (D1388): the pull-down stood on the old ground after the building had gone from it.
        if (WorkOn(from) is { Construction.Demolishing: true })
        {
            return $"{Capitalised(NameOfWhatStandsAt(from))} is being pulled down.";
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
    /// What the builders are doing to the building standing on this tile — a mend, a roofing, a hearth, a church's rebuild, a pull-down —
    /// or null (D1388). Matched by the building's footprint, as <see cref="MoveUnderWay"/> is.
    /// </summary>
    private Workplace? WorkOn(GridPos tile)
    {
        if (WhatStandsAt(tile) is null || FootprintOn(tile) is not Footprint standing)
        {
            return null;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { FencesBarnId: 0 } plan && (plan.Repairing || plan.RebuildsChapel || plan.Demolishing)
                && standing.Covers(Workplaces[i].Tile))
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ Finish a move (`Complete`, D229): the building on the site's <c>MovingFrom</c> stands on the site's ground, and everything filed
    /// under the ground it left comes too (D1388, `move-revamp.md §6`) — its roof, fire's mark on it, and whoever was on the way to it.
    /// </summary>
    private void FinishAMove(Workplace site, ConstructionSite plan, GridPos from)
    {
        RetireWorkplace(site);

        // Anything asked of it since the move was marked stands on the old ground: called off, as the mark calls off what was asked before.
        while (WorkOn(from) is Workplace work)
        {
            CancelConstruction(work);
        }

        // ⚠️ A roof and a fire's mark are filed under the building's own tile; `from` is whichever of its tiles was pointed at.
        GridPos stood = StandingPlaceAt(from)?.ToTile() ?? from;
        bool theCartersStop = Carter is { Leaving: false, Arrived: false } coming && CarterStand(out _) == coming.Stand;
        if (!MoveWhatStandsAt(from, site))
        {
            // ⚠️ SAID OUT LOUD RATHER THAN SWALLOWED. The player can demolish the source while
            // the crew are still working, and a site that then raised a fresh building would
            // hand them a free one — a phantom nobody paid for.
            Narrate($"{plan.Name} was being moved, but there was nothing left to move. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Warning);
            return;
        }

        CarryTheRoof(stood, site.Position.ToTile()); // 7H: a moved building is the same building, its roof with it
        CarryTheFireMark(stood, site.Position.ToTile());
        TurnWhoeverIsOnTheWay(theCartersStop);
        Narrate($"{plan.Name} finished moving. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>
    /// ⭐ Beasts, the carter and the minstrel take their road once, when they set out: after a move, whoever was making for the moved
    /// building turns, from the tile they have reached, to where it stands now (D1388). Whoever already stands at the old spot stays there.
    /// </summary>
    private void TurnWhoeverIsOnTheWay(bool theCartersStop)
    {
        for (int i = 0; i < Droves.Count; i++)
        {
            Drove drove = Droves[i];
            GridPos? to = drove.Goal switch
            {
                DroveGoal.Barn => FindWorkplace(drove.GoalId) is Workplace barn ? GateOf(barn) : null,
                DroveGoal.Pen => FindPen(drove.GoalId)?.Tile,
                _ => null,
            };
            if (to is GridPos goal && goal != drove.Route[^1])
            {
                RouteTheDrove(drove, drove.Standing, goal);
            }
        }

        if (theCartersStop && Carter is CarterVisit carter && CarterStand(out _) is GridPos stand && stand != carter.Stand)
        {
            carter.Stand = stand;
            (carter.Route, carter.ReachedAt) = TheRoadTurnedTo(stand, carter.Route, carter.ReachedAt);
        }

        if (Minstrel?.Visit is { Leaving: false, Arrived: false } visit && FindWorkplace(visit.Tavern) is Workplace tavern
            && (DoorOf(tavern)?.Doorstep ?? tavern.Tile) is GridPos doorstep && doorstep != visit.Stand)
        {
            visit.Stand = doorstep;
            (visit.Route, visit.ReachedAt) = TheRoadTurnedTo(doorstep, visit.Route, visit.ReachedAt);
        }
    }

    /// <summary>A road as far as it has been walked, and from there to <paramref name="to"/>.</summary>
    private (List<GridPos> Route, List<ulong> ReachedAt) TheRoadTurnedTo(GridPos to, IReadOnlyList<GridPos> route, IReadOnlyList<ulong> reachedAt)
    {
        int walked = 1;
        while (walked < route.Count && reachedAt[walked] <= Tick)
        {
            walked++;
        }

        (List<GridPos> on, List<ulong> ticks) = TheRoadBetween(route[walked - 1], to);
        return (route.Take(walked).Concat(on.Skip(1)).ToList(), reachedAt.Take(walked).Concat(ticks.Skip(1)).ToList());
    }

    /// <summary>
    /// ⭐ Call off the move of the building on this tile (call 11, the card's <i>Call off the move</i>): its site goes,
    /// and it stays where it stands. False if it was not being moved.
    /// </summary>
    /// <remarks>Nothing is lost: a move's site owes work and no materials, so there is nothing to give back.</remarks>
    public bool CallOffTheMove(GridPos from)
    {
        ChangedOutsideTheTick();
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
    private bool MoveWhatStandsAt(GridPos from, Workplace site)
    {
        (Point to, Angle facing, int siteId, DoorPlace? doorAsRaised) = (site.Position, site.Facing, site.Id, site.DoorAsRaised);
        if (StoreAt(from) is StoreBuilding store)
        {
            // ⭐ BOTH HALVES OF IT (D1388, `move-revamp.md §6`): a barn, a market, a stall and a trading post are a workplace as well,
            // asked for before the store has moved away from it.
            Workplace? works = TheWorkplaceIn(store);
            store.MoveTo(to, facing);
            store.RaisedFromSiteId = siteId; // ⭐ it stands as its frame went up, at the move's end of the plot (D1387)
            store.DoorAsRaised = doorAsRaised; // and by the door the move was marked with (D1392)
            if (works is not null)
            {
                works.MoveTo(to, facing);
                works.RaisedFromSiteId = siteId;
                works.DoorAsRaised = doorAsRaised;
            }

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
            library.DoorAsRaised = doorAsRaised;
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        // ⭐ MOVING IT IS THE ANSWER TO PUTTING IT IN THE WRONG PLACE, and it is why demolishing it
        // does not re-offer the gift (`specs/town-hall.md §4`). *The founders only die once.*
        if (TownHall is { } hall && TownHallCovers(from))
        {
            hall.MoveTo(to, facing);
            hall.DoorAsRaised = doorAsRaised;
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

        if (MonumentCovering(from) is Monument monument)
        {
            monument.MoveTo(to, facing);
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        if (PenCovering(from) is Pen pen)
        {
            pen.MoveTo(to, facing); // its beasts and its feed go with it
            StandingChanged();
            TravelCost.Forget();
            return true;
        }

        if (StandingWorkplaceCovering(from) is Workplace workplace)
        {
            workplace.MoveTo(to, facing);
            workplace.RaisedFromSiteId = siteId; // as the store's (D1387)
            workplace.DoorAsRaised = doorAsRaised;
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

        ChangedOutsideTheTick();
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
            // ⭐ Its cargo, never the founders' chest (D1256): no store keeps remedies, so "empty it first" could never be done.
            if (cart.Cargo > 0)
            {
                return PlacementVerdict.No(
                    $"There are {cart.Cargo} goods in {cart.Name}. Empty it first, or they "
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

        // ⛔ NOR A BUILDING WHERE A TECHNIQUE WAS FIRST WORKED OUT (`building-history.md §8.2`, D1179, Joe: *"first worked out here"
        // only — Remove refuses it and says why*). A move keeps it; a fire takes it; age leaves it be.
        if (StandingWorkplaceCovering(tile) is Workplace kept && WhyItIsKept(kept) is string why)
        {
            return PlacementVerdict.No(why);
        }

        string name = NameOfWhatStandsAt(tile);

        // ⭐ THE STANDING BUILDING'S TRUE ANGLE, ASKED BEFORE IT IS GONE (D325, Joe). D324 left
        // this deliberately unset and said so — nothing recorded which way a building was turned
        // once it became a demolition site, so the site drew the right SHAPE at the wrong ANGLE.
        // *The fix is to ask while the building is still there rather than to guess afterwards.*
        Angle facing = FacingOfWhatStandsAt(tile);

        int work = BuildingsCatalog.RecipeOf(houseHere?.HomeKind ?? kind.Value).WorkTicks
            * Config.DemolitionWorkPercent / 100;

        // A building coming down is not going anywhere (D1388): its move is called off, as its mend is below.
        if (MoveUnderWay(tile) is Workplace moving)
        {
            CancelConstruction(moving);
        }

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

        // And a chapel coming down, nothing to rebuild as a church (7B).
        if (ChurchRebuildOn(tile) is Workplace raising)
        {
            CancelConstruction(raising);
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

        if (MonumentCovering(tile) is Monument monument)
        {
            return monument.Facing;
        }

        if (PenCovering(tile) is Pen pen)
        {
            return pen.Facing;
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

        ChangedOutsideTheTick();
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
            family.BrickHearth = false; // §13.2: the hearth comes down with the house
            family.WhyHere = "";
            BuildingKind was = family.HomeKind;
            ForgetTheRoofAt(tile); // 7H: the roof comes down with the house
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

        // ⛔ A monument pulled down is not given again (W12, `specs/gifts.md §5.2`): the Rock is found once.
        if (MonumentCovering(tile) is Monument monument)
        {
            StandingChanged();
            Monuments.Remove(monument);
            Narrate($"{Capitalised(monument.Name)} was pulled down. It will not be found again. {Clock.SeasonAndYear()}.",
                LogCategory.Building);
            return;
        }

        if (PenCovering(tile) is Pen pen)
        {
            Demolish(pen);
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
        ChangedOutsideTheTick();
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
        ForgetTheRoofAt(building.Position.ToTile()); // 7H: the roof comes down with it

        // Any workplace that is part of it goes too — the market's stall, the barn's herdsmen, the post's merchant: none
        // can outlive the building it is part of. ⚠️ This asked for the marketer by name until D598, so a barn or a
        // trading post pulled down since D590 left its workplace standing on nothing (found by the fence's guard).
        if (TheWorkplaceIn(building) is Workplace works)
        {
            RetireWorkplace(works);
        }

        // ANYWHERE THAT TAKES IT, not a warehouse by name (D132). Asking for the kind
        // meant a refund vanished in a village that has only a storage pile — silently,
        // because `warehouse` was simply null and the logs went nowhere.
        string recovered = ReturnToStore(building.Tile, back);

        // ⭐ The founders' chest goes home with the founder who knows herbs, and the one line says so (D1385; it was lost with the cart
        // from D1256, and taught the hut from D1384).
        int chest = building.Kind == StoreKind.Cart ? building.Store[Goods.Remedy] : 0;
        if (chest > 0)
        {
            Narrate($"{Capitalised(building.Name)} was pulled down, {TheChestLeavesTheCart(chest)}. {Clock.SeasonAndYear()}.", LogCategory.Building);
            return;
        }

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
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.Construction is not null)
        {
            CancelConstruction(workplace);
            return;
        }

        // A chapel pulled down has nothing to rebuild as a church (7B): its rebuild is called off, what was delivered going back.
        if (ChurchRebuildOn(workplace.Tile) is Workplace raising)
        {
            CancelConstruction(raising);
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
        ForgetTheRoofAt(workplace.Tile); // 7H: the roof comes down with it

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
        ChangedOutsideTheTick();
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

            // ⛔⛔ AND ITS HERD GOES SOMEWHERE, AND SAYS SO (`holding-pen.md §5.5`, D1342): until the pen this dropped the herd with the
            // workplace, and the log named only the logs.
            SendTheHerdAway(workplace);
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
}

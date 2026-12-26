using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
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
        // nothing and owes no work is the whole of it. No site either, so no site's number (D1387).
        RaiseFinished(kind, position, name, facing, siteId: 0);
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
    private ConstructionSite RaiseSiteFor(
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
        bool rebuildsHome = false,
        bool rebuildsChapel = false)
    {
        BuildingGeneration++;
        StandingChanged();
        var site = new ConstructionSite(recipe)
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
            RebuildsChapel = rebuildsChapel,
        };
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
            Construction = site,
        });
        KeepTheDoorsAsRaised(); // D1392: the frame goes up by the door it is marked with, whatever its door does meanwhile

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

        return site;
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
        ChangedOutsideTheTick();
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

        // ⭐ AND WHAT IT ASKED FOR AND WHAT IT SPENT COME BACK (D1223, Joe's walk). The trees it had marked for clearing are
        // unmarked — the village asked for that ground for a building that is no longer coming, and a mark left behind was an
        // outline on the map and a patch of wood felled for nothing, for ever (D127 makes a mark a standing order). And a gift
        // spent on it is owed again: the timber and stone the village gathered are still gathered.
        for (int i = 0; i < site.Construction.ClearingAsked.Count; i++)
        {
            Zones.SetHarvest(site.Construction.ClearingAsked[i], false);
        }

        // ANYWHERE THAT TAKES IT, not a warehouse by name (D132). Asking for the kind
        // meant a refund vanished in a village that has only a storage pile — silently,
        // because `warehouse` was simply null and the logs went nowhere.
        string recovered = ReturnToStore(site.Tile, back);

        Narrate($"{site.Construction.Name} was abandoned before it was built — " +
            $"{recovered} went back to store. {Clock.SeasonAndYear()}.", LogCategory.Building);
        GiveBackTheGift(site.Construction);
    }

    /// <summary>A gift spent on a site that is called off, owed again (D1223) — and said, so the build bar's gold is explained.</summary>
    private void GiveBackTheGift(ConstructionSite plan)
    {
        switch (plan.Gift)
        {
            case BuildingGift.None:
                return;
            case BuildingGift.Library:
                AFreeLibraryIsOwed = true;
                break;
            case BuildingGift.GreatLibrary:
                AFreeGreatLibraryIsOwed = true;
                break;
            case BuildingGift.Smithy:
                AFreeSmithyIsOwed = true;
                break;
            case BuildingGift.Cemetery:
                AFreeCemeteryIsOwed = true;
                break;
            case BuildingGift.TownHall:
                ATownHallIsOwed = true;
                break;
            case BuildingGift.Fountain:
                AFreeFountainIsOwed = true;
                break;
            case BuildingGift.ShiningRock:
                AFreeShiningRockIsOwed = true;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(plan), plan.Gift, "A gift nobody taught this about.");
        }

        Narrate($"What the village gathered for {plan.Name} is kept for the next one marked. {Clock.SeasonAndYear()}.",
            LogCategory.Discovery);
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

        // ⭐ THE STONE LAID IN IT IS COUNTED (D1266, `materials.md §5.2`): what teaches the mason's yard. Every site that stands — a
        // repair, a rebuild, a bridge — but not a road's stretch or a pulling-down, above, which lay no building.
        StoneWasLaid(plan.Delivered(Goods.Stone) + plan.Delivered(Goods.CutStone) + plan.Delivered(Goods.Slate));

        // ⭐ A REPAIR FINISHES BY MENDING WHAT STANDS THERE (`building-condition.md §4.3`, D555) — it raises nothing.
        if (plan.Repairing)
        {
            GridPos mended = site.Tile;
            RetireWorkplace(site);
            LayTheRoof(mended, plan); // 7H (`materials.md §5.5`): a re-roofing's roof, laid as it mends
            BuildTheHearth(mended, plan); // §13.2: a brick hearth, built as it mends
            Mend(mended, plan.Name);
            return;
        }

        // ⭐ AND A CHAPEL'S TURNS THE CHAPEL ON ITS TILES INTO A CHURCH (7B, `faith-chapel.md §5.6`) — raising nothing.
        if (plan.RebuildsChapel)
        {
            ForgetTheRoofAt(site.Tile); // 7H (`materials.md §5.5`): the chapel's roof goes with the chapel; a church never burns
            FinishAChurch(site, plan);
            return;
        }

        // ⭐ A HOUSE'S REBUILD TURNS THE HOUSE ON ITS TILES INTO THE NEW ROW (`house-tiers.md §4.5`, D721) — raising nothing.
        if (plan.RebuildsHome)
        {
            // 7H (`materials.md §5.5`): the old house's roof goes with it — a cottage or a manor never burns.
            if (FindHousehold(plan.ForHouseholdId) is Household rehoused && FireSiteOf(rehoused) is GridPos roofed)
            {
                ForgetTheRoofAt(roofed);
            }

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
            FinishAMove(site, plan, from);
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
                family.BrickHearth = false; // a new house, an open fire (§13.2)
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
                RaiseFinished(plan.Kind, site.Position, plan.Name, plan.Facing, site.Id);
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
        BuildingKind kind, Point position, string name, Angle facing, int siteId, DoorPlace? doorAsRaised)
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
            RaisedFromSiteId = siteId,
            DoorAsRaised = doorAsRaised,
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
        BuildingKind kind, Point position, string name, Angle facing, int siteId)
    {
        BuildingRow row = BuildingsCatalog[kind]
            ?? throw new ArgumentOutOfRangeException(
                nameof(kind), kind, "That kind of building has no row, so it cannot be raised.");

        RetireTheClearingMark(FootprintOf(kind, position, facing));

        // ⭐ It stands as its frame went up, by the door the site was marked with (D1392); one laid out free by the door it has.
        DoorPlace? doorAsRaised = siteId == 0 ? null : FindWorkplace(siteId)?.DoorAsRaised;
        RaiseWhatItsRowSays(row, kind, position, name, facing, siteId, doorAsRaised);
        KeepTheDoorsAsRaised();
        ThePotIsToldAtItsTavern();
    }

    /// <summary>The building itself, whatever its row makes of it — a store, a workplace, both, or one of the rest.</summary>
    private void RaiseWhatItsRowSays(BuildingRow row, BuildingKind kind, Point position, string name, Angle facing, int siteId, DoorPlace? doorAsRaised)
    {
        if (row.Stores is not null)
        {
            RaiseStore(kind, position, name, facing, siteId, doorAsRaised);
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
                DoorAsRaised = doorAsRaised,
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
                DoorAsRaised = doorAsRaised,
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
                Border = row.WalkableBorder,
            });

            Narrate($"{Capitalised(name)} stands. The households near it will walk there for "
                + $"water. {Clock.SeasonAndYear()}.", LogCategory.Building);

            // ⭐ The fountain (W12): the village's middle, and where it gathers at midsummer.
            if (row.Midsummer)
            {
                Narrate($"Every midsummer, the families within {Config.MidsummerReachTiles} tiles of {name} will gather round it "
                    + "for a day.", LogCategory.Discovery);
            }
        }

        // ⭐ A monument is an eighth thing (W12, `specs/gifts.md §5.2`) — it stands and is named, and word of it travels.
        if (row.Monument)
        {
            StandingChanged();
            Monuments.Add(new Monument
            {
                Position = position,
                Name = name,
                Kind = kind,
                RaisedAtTick = Tick,
                Facing = facing,
                ExtentWidth = row.ExtentWidth,
                ExtentHeight = row.ExtentHeight,
            });

            string finder = ShiningRockFinderId is int id && FindVillager(id) is { } who ? $", {who.Name}'s name cut into it" : string.Empty;
            Narrate($"{Capitalised(name)} stands{finder}. Word of it will travel the roads. {Clock.SeasonAndYear()}.",
                LogCategory.Discovery);
        }

        // ⭐ A holding pen is a ninth thing (`specs/holding-pen.md`, D1342) — beasts with no barn wait in it.
        if (row.HoldsHead > 0)
        {
            RaiseAPen(row, kind, position, name, facing);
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
            RaisedFromSiteId = siteId, // ⭐ a barn's two halves both have it (D1387)
            DoorAsRaised = doorAsRaised,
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

            // ⭐ An orchard plants the first fruit (7C, `orchards-bees.md §5.1`) — apples, until its card says otherwise.
            Grows = kind == BuildingKind.Orchard ? FirstTreeCrop() : Workplace.DefaultGrows,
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
        if (BuildingsCatalog[kind] is null)
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "That kind of building has no row, so it has no name.");
        }

        // ⭐ A kind the village may have one of is named without its number (D1296, Joe: "drop the "1" only for buildings a
        // village can have just one of") — still counted above, so the save's counts are unchanged.
        return BuildingsCatalog.NameFor(kind, _buildingsNamed[index]);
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
}

using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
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
    /// <param name="footprint">The building's ground.</param>
    /// <param name="asked">⭐ The tiles marked here that bore no mark before (D1223) — the site keeps them, and takes them off
    /// again if it is called off. A tile the player had painted, even in part, is theirs and is not among them.</param>
    private bool AskForTheGroundUnder(Footprint footprint, out IReadOnlyList<GridPos> asked)
    {
        bool anything = false;
        var found = new List<GridPos>();
        List<GridPos> covered = footprint.CoveredTiles();
        for (int i = 0; i < covered.Count; i++)
        {
            if (HasSomethingToHarvest(covered[i]))
            {
                if (Zones.HarvestSubTilesOn(covered[i]) == 0)
                {
                    found.Add(covered[i]);
                }

                Zones.SetHarvest(covered[i], true);
                anything = true;
            }
        }

        // Empty as a save loads it, so a site that asked for nothing comes back from a save exactly as it went in.
        asked = found.Count == 0 ? Array.Empty<GridPos>() : found;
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
    public GridPos? NearestHarvest(GridPos from, out Goods? heldBackBy) => NearestHarvest(from, out heldBackBy, asking: null);

    /// <summary>
    /// <see cref="NearestHarvest(GridPos, out Goods?)"/> for one villager: ⭐ <b>nobody sets out for a tile already spoken for</b>
    /// (D1216, `laborers-day.md §3`, Joe: <i>"a, b, c and S1"</i>) — and the asker's own errand is never counted against them.
    /// </summary>
    public GridPos? NearestHarvest(GridPos from, out Goods? heldBackBy, Villager? asking)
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
        // ⭐⭐ ONE HAND A TILE (D1216, `laborers-day.md §3.1`) — D370's positional claim, two errands over. No painted tile was ever
        // spoken for: in Joe's Willowdale a mean of 9.5 laborers, and up to 36, set out for the same nearest tile whenever logs
        // dipped under his limit; one felled it and the rest walked home from a stump — 86–90 trips a year for 7–8 tiles. Read once
        // a choice from what is hashed already (a state and an errand), never per tile.
        HashSet<GridPos>? spokenFor = SpokenForTiles(asking);

        GridPos? blocked = NextFootprintToClear(from, spokenFor);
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
        //
        // ⭐ AND EVERY HAND OUT FELLING HOLDS AN ARMFUL'S ROOM UNDER IT (D1216, `laborers-day.md §3.2`) — `carry_capacity`, until
        // they are back. Without it one hand a tile overshot Willowdale's 800 logs to 1,027–1,201. ⚠️ An armful, not the tile's
        // `yield_per_tile` (12 logs): measured on 24 opening valleys, the armful left 10.0 alive at thirty years, the tile's yield
        // 6.5 and nothing 4.9, against 7.8 before — the armful also keeps a small village from sending every hand to clear at once.
        bool[]? enoughOf = null;
        if (StockLimits.AnySet)
        {
            enoughOf = new bool[GoodsCatalog.Count];
            int[]? handsOut = HandsOutFelling(spokenFor);
            // ⭐ One sweep for every good, and a good with no limit never met (D1284, the code review's finding 7).
            int[] heldOfEach = HeldOfEveryGood();
            for (int g = 0; g < enoughOf.Length; g++)
            {
                enoughOf[g] = StockLimits.For((Goods)g) is not null
                    && StockLimits.IsMet((Goods)g, HeldAgainstItsLimitFrom((Goods)g, heldOfEach) + ((handsOut?[g] ?? 0) * Config.CarryCapacity));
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
            if (spokenFor is not null && spokenFor.Contains(at))
            {
                continue;
            }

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

    /// <summary>
    /// ⭐ The painted tiles somebody other than <paramref name="asking"/> is walking to or felling (D1216, `laborers-day.md §3.1`):
    /// every living villager <c>Clearing</c>, at their errand's tile — the walk and the felling are one state. Null when nobody is.
    /// </summary>
    private HashSet<GridPos>? SpokenForTiles(Villager? asking)
    {
        HashSet<GridPos>? spoken = null;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive && villager.State == VillagerState.Clearing && villager != asking)
            {
                spoken ??= new HashSet<GridPos>();
                spoken.Add(new GridPos(villager.ErrandX, villager.ErrandY));
            }
        }

        return spoken;
    }

    /// <summary>
    /// The hands out felling, by the good their tile yields — one a spoken-for tile; a red mark yields nothing (D493). Null when
    /// nobody is out (D1216, `laborers-day.md §3.2`).
    /// </summary>
    private int[]? HandsOutFelling(HashSet<GridPos>? spokenFor)
    {
        if (spokenFor is null)
        {
            return null;
        }

        int[] hands = new int[GoodsCatalog.Count];
        foreach (GridPos tile in spokenFor)
        {
            if (!Zones.IsDestroy(tile) && TerrainRules.Yields(Map.TerrainAt(tile)) is Goods good)
            {
                hands[(int)good]++;
            }
        }

        return hands;
    }

    /// <summary>How many but <paramref name="asking"/> are out felling for a good — the note's <i>"with 3 laborers out felling"</i>.</summary>
    internal int HandsOutFelling(Goods goods, Villager? asking) => HandsOutFelling(SpokenForTiles(asking))?[(int)goods] ?? 0;

    /// <summary>
    /// A laborer's note when a limit leaves the painted ground standing (D212) — ⭐ and who is out when anyone is (D1216,
    /// `laborers-day.md §3.3`): <i>"… and it has 760, with 3 laborers out felling, so …"</i>, or the limit would read as unmet.
    /// </summary>
    internal string NothingLeftToClear(Goods enough, Villager? asking)
    {
        int hands = HandsOutFelling(enough, asking);
        string onTheWay = hands switch { 0 => string.Empty, 1 => ", with a laborer out felling", _ => $", with {hands} laborers out felling" };
        return $"Nothing left to clear — you asked the village to keep {StockLimits.For(enough)?.Grouped()} {GoodsCatalog.NameOf(enough)} "
            + $"and it has {HeldAgainstItsLimit(enough).Grouped()}{onTheWay}, so the ground it has painted for that is left standing.";
    }

    private GridPos? NextFootprintToClear(GridPos from, HashSet<GridPos>? spokenFor)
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
            // ⭐ ONE HAND A FOOTPRINT (D1216, `laborers-day.md §3.1`): a building's ground somebody is already clearing is passed
            // over whole, and the next hand goes to the next site in the queue or to painted ground. ⚠️ Measured against one hand a
            // TILE: that sent every free hand in a small village to four marked sites at once — the stall guard's five valleys
            // peaked at 90 marked against 96 unmarked (`ShippedConfigTests`, bar −4) — where one a footprint reads 91 against 90,
            // and the 24 opening valleys 10.5 alive at thirty years against 10.0.
            if (spokenFor is not null)
            {
                for (int t = 0; t < tiles.Count; t++)
                {
                    if (spokenFor.Contains(tiles[t]))
                    {
                        return null;
                    }
                }
            }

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
            NoteIronDug(amount, atTheMine: null); // the Rock's count (W12): out of the ground, by hand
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

        // ⚠️ And ground that stops holding a fruit tree forgets the year it was planted (7C) — grubbed up, built over or
        // burnt — through the same door, so the year cannot be left for whatever stands there next.
        if (terrain is not (Terrain.Orchard or Terrain.Fruiting))
        {
            Map.SetPlantedYear(position, 0);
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
        // (`ValleyTexture` bakes the valley into a texture rather than repainting it every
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
}

using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// Walk to a thing that stands at a <see cref="Point"/> — a building, a door — and stand ON
    /// it when you get there (gridless slice 3, D354).
    /// </summary>
    private static void Travel(SimWorld world, Villager villager, Point destination, VillagerState onArrival) =>
        Travel(world, villager, destination.ToTile(), onArrival, destination);

    /// <summary>Walk one tick's worth, and switch to <paramref name="onArrival"/> if that
    /// completes the journey.</summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ <b>THE WALK IS A STRAIGHT LINE ACROSS THE TILE ROUTE</b> (gridless slice 4, D356). The
    /// route is still the cost field's staircase — one shared cost field, never two (`CLAUDE.md`) —
    /// and the string is pulled taut over it: a <em>leg</em> runs from where the villager is to the
    /// furthest route tile visible in a straight line (<see cref="LineOfSight"/>, conservative at
    /// corners), and costs its length times the ground's price (clock B, D361).
    /// </para>
    /// <para>
    /// ⭐⭐ <b>STEADY PACE (D463, the stutter).</b> A walker spends exactly one tick of
    /// <see cref="Villager.LegTicks"/> a tick, and a leg that ends inside the tick hands what is left
    /// to the next one, planned there and then — so every walking tick covers the ground's own
    /// stride (1, 1.11 or 1.25 tiles), turning at a waypoint where it falls. ⛔ Until D463 a leg took
    /// <c>round(length × price)</c> whole ticks, never fewer than one: measured on the shipped
    /// village, <b>17–21 % of walking ticks strode further than √2 tiles</b> — anything from 0.55 to
    /// 2.8 where the ground allows 1.25 — and the view, which treats a stride that long as a
    /// teleport, drew every one as a hop and a freeze. That was Joe's skip (D395, D403, D448).
    /// </para>
    /// <para>
    /// ⭐ The last leg ends on the place they will stand (<see cref="PlaceToStand"/>), so arrival
    /// moves nobody — it only changes what they do. ⛔ It used to put them there in one jump, on top
    /// of the last step: <i>"villagers appear at the market."</i>
    /// </para>
    /// <para>
    /// A leg is planned when none is in progress or when the journey's target changes — a villager
    /// sent home mid-walk must not finish walking the wrong way first.
    /// </para>
    /// <para>
    /// ⚠️ <c>travel_ticks_per_unit &gt; 1</c> keeps its old shape — a tick's walk, then the wait,
    /// and arrival on the call after — so a slower pace arrives on the tick it always did.
    /// </para>
    /// </remarks>
    private static void Travel(
        SimWorld world, Villager villager, GridPos target, VillagerState onArrival, Point? standAt = null)
    {
        int extraTicks = world.Config.TravelTicksPerUnit - 1;
        if (villager.PacedOnTick != world.Tick)
        {
            villager.Turns?.Clear();
        }

        // ⭐ A tick of walking a tick — or two of them, while the minstrel's songs put a spring in their step (D1331): the pace and never the price.
        Fixed pace = villager.PacedOnTick == world.Tick ? villager.PaceLeft : Fixed.FromInt(world.WalkingPace);
        bool moved = false;

        for (int legs = 0; ; legs++)
        {
            if ((villager.LegTicks == Fixed.Zero || villager.LegTarget != target) && villager.Tile == target)
            {
                Point place = PlaceToStand(world, target, standAt);
                if (villager.Position == place)
                {
                    villager.LegTicks = Fixed.Zero;
                    villager.LegWalked = Fixed.Zero;
                    if (!moved || extraTicks <= 0)
                    {
                        // What is left of the tick goes with them into whatever they do next.
                        Pace(world, villager, pace);
                        ArriveAt(world, villager, onArrival);
                    }

                    break;
                }

                if (pace == Fixed.Zero)
                {
                    break;
                }

                // Already on the tile and not yet on the thing: the last fraction of a tile is walked
                // like any other leg, at the tile's own price — and a cart's price on grass (`handcart.md §6`).
                int entry = world.TravelCost.CostToEnter(target);
                if (villager.PushingACart && world.TravelCost.IsUnworn(target))
                {
                    entry = entry * world.Config.CartOffPathSlowPercent / 100;
                }

                villager.LegFrom = villager.Position;
                villager.LegTo = place;
                villager.LegTarget = target;
                villager.LegTicks = AtLeastARaw(
                    villager.Position.DistanceTo(place)
                    * Fixed.FromRatio(entry, TravelCostField.BaseTileCost));
                villager.LegWalked = Fixed.Zero;
            }
            else if (pace == Fixed.Zero)
            {
                break;
            }
            else if (villager.LegTicks == Fixed.Zero || villager.LegTarget != target)
            {
                // ⭐ A CHANGE OF MIND RE-PLANS FROM WHERE THEY ACTUALLY STAND (clock B, D361) — every
                // tile under a leg is passable by construction (`LineOfSight`).
                if (!PlanLeg(world, villager, villager.Tile, target, standAt))
                {
                    villager.LegTicks = Fixed.Zero;
                    villager.LegWalked = Fixed.Zero;

                    // A route that vanished under their feet mid-tick is asked about again next tick,
                    // from where they now stand — never a second tick's walk inside this one.
                    if (moved)
                    {
                        break;
                    }

                    // Nowhere to go: the target is across water with no way round. Not an
                    // error — a real state a village can be in before it can build bridges —
                    // so they go home rather than pressing against the bank forever.
                    //
                    // ⛔ AND IF HOME IS WHERE THEY CANNOT GET TO, THEY STAND WHERE THEY ARE (D383).
                    // Buildings are obstacles, so a villager can now be somewhere with no route
                    // home — and `GoHome` → `Travel` → no route → `GoHome` overflowed the stack the
                    // first time the suite met one. A stranded villager is a real state; they wait,
                    // and the next tick's `Decide` asks again with whatever has changed.
                    // ⚠️ Either answer to "where do they rest" (D511): `GoHome` walks a load to the house
                    // and empty arms to the steading, and both must stand still here or recurse.
                    if (onArrival == VillagerState.Idle
                        && (target == world.RestingPlaceOf(villager) || target == world.HomePlaceOf(villager)))
                    {
                        villager.State = VillagerState.Idle;
                        villager.WorkNote = "cannot get home from here";
                        return;
                    }

                    GoHome(world, villager);
                    return;
                }
            }

            // ⛔ Every leg but a journey's first and last costs most of a tile, so a tick passes two or
            // three waypoints at most; one that passes this many is a leg that costs nothing,
            // re-planned for ever. Fail loudly rather than spin.
            if (legs >= MostLegsInATick * world.WalkingPace)
            {
                throw new InvalidOperationException(
                    $"{villager.Name} (#{villager.Id}) planned {legs} legs in one tick toward {target} from "
                    + $"{villager.Position} — a leg that costs nothing is being walked again and again.");
            }

            Point stepFrom = villager.Position;
            Fixed left = villager.LegTicks - villager.LegWalked;
            if (pace < left)
            {
                villager.LegWalked += pace;
                villager.WalkTo(AlongTheLeg(villager.LegFrom, villager.LegTo, villager.LegWalked, villager.LegTicks));
                pace = Fixed.Zero;
            }
            else
            {
                // ⭐ The leg lands EXACTLY on its waypoint — assigned, not computed, so no rounding
                // crumb can leave anybody a hair short of where they were going.
                pace -= left;
                villager.WalkTo(villager.LegTo);
                if (pace > Fixed.Zero && world.WalkingPace > 1)
                {
                    (villager.Turns ??= new List<Point>()).Add(villager.LegTo);
                }

                villager.LegTicks = Fixed.Zero;
                villager.LegWalked = Fixed.Zero;
            }

            moved = true;
            Pace(world, villager, pace);

            // ⭐ EVERY STEP TREADS THE GROUND IT PASSES OVER (§2.6, D358; D424) — the tiles under each
            // straight segment walked, so a trail is worn where people actually walk, not along the
            // staircase they no longer take. ⛔ It trod only the tile it LANDED on until D424, and the
            // lane wore into dashes (Joe's broken lane). `LineOfSight.Footprints` has the whole story.
            int wearPerStep = world.Config.PathWearPerStep;
            // ⭐ ONE PASS BY A CART MAKES A PATH (D587 call 8, Joe; `handcart.md §7`, Slice H): under a handcart every
            // tile the wheels cross is trodden to `path_worn_at` at once — a tile already past it takes the footstep
            // as any walker's. Drawn at the next season's sweep like every path, priced at the next spring (D358),
            // ⛔ never a re-price per pass: every cost change clears every flow field, and carts drive daily.
            bool cartPass = villager.PushingACart;
            int wornAt = world.Config.PathWornAt;
            // ⭐ A BRIDGE'S DECK TAKES NO WEAR, AND A STEP ONTO IT FROM A BANK IS A CROSSING (D546): the
            // deck is a road already, and the crossings are what teach the village to build it in stone.
            GridPos was = stepFrom.ToTile();
            LineOfSight.Footprints(stepFrom, villager.Position, tile =>
            {
                if (world.DeckOn(tile) == 0)
                {
                    int amount = wearPerStep;
                    if (cartPass)
                    {
                        int short_ = wornAt - world.Paths.At(tile);
                        amount = short_ > amount ? short_ : amount;
                    }

                    world.Paths.Tread(tile, amount);
                }
                else if (world.DeckOn(was) == 0)
                {
                    world.CrossedOnto(tile);
                }

                was = tile;
            });

            // travel_ticks_per_unit > 1 means each tick's walk costs extra ticks; the walk is
            // already applied, so the remainder is the extra waiting.
            if (extraTicks > 0)
            {
                villager.ActionTicksRemaining = extraTicks;
                pace = Fixed.Zero;
                Pace(world, villager, pace);
            }
        }
    }

    /// <summary>Write down what is left of this tick's walk (D463) — see <see cref="Villager.PacedOnTick"/>.</summary>
    private static void Pace(SimWorld world, Villager villager, Fixed left)
    {
        villager.PacedOnTick = world.Tick;
        villager.PaceLeft = left;
    }

    /// <summary>How many legs one tick may pass before it is a bug (D463).</summary>
    private const int MostLegsInATick = 8;

    /// <summary>A leg's cost, never zero — zero means "no leg" (D463).</summary>
    private static Fixed AtLeastARaw(Fixed ticks) =>
        ticks > Fixed.Zero ? ticks : Fixed.FromRawBits(1);

    /// <summary>
    /// Where a villager arriving on <paramref name="target"/> stands: the thing they walked to by
    /// reference, else whatever stands on the tile, else its centre.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A caller who walked to a building by reference says where to stand; a caller who walked to
    /// an errand TILE (a site to build, a home to deliver to, a store to collect from — `ErrandX/Y`
    /// are tile ints) is answered by <see cref="SimWorld.StandingPlaceAt"/>. Asked when the last leg
    /// is planned and again on the tile — a couple of times a journey, never per tick of a walk.
    /// </para>
    /// <para>
    /// ⚠️ <b>Only ever within the target tile.</b> A place on another tile would let the walk end
    /// somewhere the cost field never charged for, so it is checked rather than trusted; the guard
    /// `AVillagerStandsOnTheBuildingTheyArriveAt` is what says so.
    /// </para>
    /// </remarks>
    private static Point PlaceToStand(SimWorld world, GridPos target, Point? standAt)
    {
        Point? place = standAt ?? world.StandingPlaceAt(target);
        return place is Point exactly && exactly.ToTile() == target ? exactly : Point.CentreOf(target);
    }

    /// <summary>
    /// Plan the next leg toward <paramref name="target"/>, charged from <paramref name="from"/>: the furthest route tile the villager
    /// can see in a straight line from where they stand. False if there is no route at all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Greedy along the route: extend while the line stays clear, stop at the first tile it does
    /// not. Once per leg, never per tick — O(route × segment) at worst, and a route is a few dozen
    /// tiles. The adjacent tile is always visible (both passable, sharing an edge), so a planned
    /// leg is never shorter than one step and the walk cannot stall.
    /// </para>
    /// <para>
    /// ⚠️ Planned from the villager's <em>point</em>, not their tile's centre — a re-plan after a
    /// change of mind starts off-centre, and the line-of-sight test takes any point.
    /// </para>
    /// </remarks>
    private static bool PlanLeg(SimWorld world, Villager villager, GridPos from, GridPos target, Point? standAt)
    {
        List<GridPos> route = world.TravelCost.RouteFrom(from, target);
        if (route.Count == 0)
        {
            return false;
        }

        // ⛔ A LEG MAY CROSS THE BUILDING IT LEAVES AND THE ONE IT ARRIVES AT, AND NO OTHER
        // (D383): the route already goes round; the straight line is only allowed to cut the
        // corners the route cut.
        IReadOnlyList<GridPos> leaving = world.FootprintCovering(from);
        IReadOnlyList<GridPos> arriving = world.FootprintCovering(target);
        int furthest = 0;
        Point? deckEnd = null;
        int routeGrass = world.TravelCost.IsUnworn(route[0]) ? 1 : 0;
        for (int i = 1; i < route.Count; i++)
        {
            // ⭐ AND OVER THE WATER OF A BRIDGE DRAGGED PAST ITS BANKS, EVERY LEG IS AIMED (D1009): there a straight line to a
            // deck tile's centre can be clear and still not the bridge's line — it crosses held dry tiles and the deck at its own
            // angle, half a tile off the drawn deck — so the aim is asked at the first water tile, clear or not, and at once by a
            // walker re-planning over the water (turned back for shelter, say). A bridge whose ends meet the water is walked as
            // D705 and D858 left it.
            if (OverTheWaterPastItsBanks(world, route[i])
                || (i == 1 && OverTheWaterPastItsBanks(world, villager.Tile))
                || !LineOfSight.Clear(world.Map, world, villager.Position, Point.CentreOf(route[i]), leaving, arriving))
            {
                // ⭐⭐ A LEG ACROSS A DECK RUNS END TO END (Joe, 2026-11-07: *"they clearly walk in a 'staircase'
                // pattern"*). A slanted deck is a one-wide edge-joined staircase of water tiles made walkable, and the
                // line from here to a deck TILE'S CENTRE has a different slope from the bridge's own line, so it grazes
                // the water beside the deck and is refused — leg after leg, each one axis-aligned, which is the
                // staircase Joe saw. The line between the bridge's two END POINTS is the deck by construction
                // (`Bridge.TilesUnder` is `LineOfSight.TilesCrossed` of that very segment), so aim at those instead.
                deckEnd = AimAlongTheDeck(world, villager, route, i, leaving, arriving, ref furthest);
                break;
            }

            // ⭐⭐ AND A SHORTCUT MAY NOT PUT MORE FEET ON GRASS THAN THE ROUTE IT CUTS (D414). The
            // route already bends onto a worn lane — on grass every staircase costs the same, so any
            // path tile inside the walk's rectangle is cheaper and the field takes it — and the
            // string-pulling above then threw that bend away: on open ground the line sees straight
            // past the lane, and every walker cut their own chord across the grass beside it. That
            // fan was Joe's blobs (*"i want them to look more like thinner walked paths"*). On bare
            // grass nothing changes — a straight line treads no more tiles than the staircase it
            // replaces — so the walk's clock and the Phase 0 pins are untouched by construction.
            if (world.TravelCost.IsUnworn(route[i]))
            {
                routeGrass++;
            }

            if (GrassUnder(world, villager.Position, Point.CentreOf(route[i])) > routeGrass + world.Config.PathShortcutGrassAllowance)
            {
                break;
            }

            furthest = i;
        }

        // ⛔⛔ THE FIRST TILE IS NOT ALWAYS IN SIGHT (D404). "The adjacent tile is always visible"
        // is true of a villager standing on open ground — but a route out of a building steps off
        // whichever of its tiles is cheapest (`TravelCostField.StepOff`), not the one the villager
        // is standing on, and the straight line from a granary's far corner to that tile cut
        // across the builder's hut beside it and the Fletchers' fence round both. Found by
        // `NoStepEverCrossesAWall`. The villager walks through the building they are leaving to the
        // tile the route steps off from, and plans again from there.
        if (deckEnd is null
            && furthest == 0
            && !LineOfSight.Clear(world.Map, world, villager.Position, Point.CentreOf(route[0]), leaving, arriving)
            && ExitToward(world, leaving, route[0]) is GridPos exit
            && exit != villager.Tile)
        {
            villager.LegFrom = villager.Position;
            villager.LegTo = Point.CentreOf(exit);
            villager.LegTarget = target;
            villager.LegTicks = AtLeastARaw(villager.Position.DistanceTo(villager.LegTo));
            villager.LegWalked = Fixed.Zero;
            return true;
        }

        villager.LegFrom = villager.Position;
        villager.LegTo = deckEnd ?? Point.CentreOf(route[furthest]);
        villager.LegTarget = target;

        // What the leg's route tiles cost to enter, and how many are grass — the price the clock below
        // charges, and the lane the last leg must keep to.
        // ⛔ THE ENTRY COSTS OF THE ROUTE TILES THEMSELVES, NOT THE FIELD'S DIFFERENCE (D463). It was
        // `cost[from] − cost[waypoint]`, which is the same sum everywhere but on a building: the
        // field prices a footprint tile as the cheapest tile beside it (`StepOff`, D383), so the
        // first step out of a door cost nothing and a leg out of a house strode two tiles in a tick
        // — hidden for as long as a leg was rounded up to a whole tick.
        int routeSteps = furthest + 1;
        (int walked, int grassToFurthest) = WalkedOver(world, route, furthest, villager.PushingACart);

        // ⭐ THE LAST LEG ENDS WHERE THEY WILL STAND (D463), so arrival is walked, not jumped — if the
        // place is in sight and the line to it keeps to the lane as the line to the centre did
        // (D414). From the target tile's centre it always is, so otherwise the place is reached by a
        // short leg from the centre instead (`Travel`).
        // A leg aimed at a deck's end point already ends on a place to stand inside its tile; the centre would be a
        // different line, and the whole point was to keep to the bridge's own.
        if (deckEnd is null
            && route[furthest] == target
            && PlaceToStand(world, target, standAt) is Point place
            && LineOfSight.Clear(world.Map, world, villager.Position, place, leaving, arriving)
            && GrassUnder(world, villager.Position, place) <= grassToFurthest + world.Config.PathShortcutGrassAllowance)
        {
            villager.LegTo = place;
        }

        // ⭐⭐ CLOCK B — A LEG COSTS THE DISTANCE IT ACTUALLY IS (D361, Joe: "clock b"; `gridless.md
        // §8` slice 5): ticks = straight length × (the route's average entry cost ⁄ BaseTileCost).
        // The second factor is desire paths' (D358), so a worn lane is still quicker than grass
        // under B. On grass it is exactly 1, so a row leg costs its tiles (the Phase 0 pins, 20 and
        // 41, hold by geometry) and a k-tile diagonal costs k√2 in place of the staircase's 2k. ⛔
        // Clock A — charging the route's steps — was the accident this replaces on purpose, and
        // `TheValleyWalksOnThePinnedClock` is where it shows. ⭐ UNROUNDED since D463: the walk
        // spends it a tick at a time and carries the rest into the next leg, so a short leg no
        // longer strides two tiles or crawls half of one.
        Fixed length = villager.Position.DistanceTo(villager.LegTo);
        villager.LegTicks = AtLeastARaw(length * Fixed.FromRatio(walked, routeSteps * TravelCostField.BaseTileCost));
        villager.LegWalked = Fixed.Zero;
        return true;
    }

    /// <summary>
    /// ⭐⭐ Where a leg that the greedy string-pull stopped <em>on a bridge</em> should aim instead — one of the bridge's two
    /// end points — or null to keep the ordinary waypoint (Joe, 2026-11-07, `bridges.md §3.1`, `gridless.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Asked only when the line to <c>route[blockedAt]</c>'s centre was refused and the route came onto that tile along
    /// the bridge (the tile before it is the bridge's too — an end or a deck tile). Two cases, one rule:
    /// </para>
    /// <list type="bullet">
    /// <item><b>Standing exactly on one end</b>: the leg runs to the other end, exactly, where the route reaches its
    /// tile — the segment between the two points IS the deck (<see cref="Bridge.TilesUnder"/>), so
    /// <c>LineOfSight.Clear</c> holds for it by construction; it is asked anyway, and a refusal (a fence laid
    /// across an abutment, say) keeps today's leg.</item>
    /// <item><b>Otherwise</b>: the leg runs to the end the route passed last — the point, not its tile's centre — so the
    /// walker stands exactly on the end and plans again from there, where the first case applies.</item>
    /// </list>
    /// <para>
    /// ⭐ <b>The ends are the LANDINGS</b> (D1009, <see cref="SimWorld.LandingsOf"/>): the end points themselves on a bridge
    /// whose end tiles meet the water, otherwise where its line leaves the bank — and on such a bridge two more cases: a walker
    /// in a landing's tile steps to its point, and one re-planning over the water walks to the landing the route reaches next.
    /// </para>
    /// <para>
    /// A re-plan from mid-deck fits neither and keeps today's behaviour. <c>WalkedOver</c> and clock B read
    /// <paramref name="furthest"/> unchanged; the deck still takes no wear; <c>CrossedOnto</c> still fires once, at the
    /// step from land onto the deck. Once per leg, never per tick; <see cref="SimWorld.BridgeAt"/> walks a few bridges'
    /// dozen tiles.
    /// </para>
    /// </remarks>
    private static Point? AimAlongTheDeck(
        SimWorld world, Villager villager, IReadOnlyList<GridPos> route, int blockedAt,
        IReadOnlyList<GridPos> leaving, IReadOnlyList<GridPos> arriving, ref int furthest)
    {
        if (blockedAt < 1
            || world.BridgeAt(route[blockedAt]) is not Bridge bridge
            || !bridge.Holds(route[blockedAt - 1]))
        {
            return null;
        }

        // ⭐ THE ENDS ARE THE LANDINGS (D1009): where the line leaves the bank, which is the end point itself unless the bridge
        // was dragged past its banks — Joe's Ashbourne stone bridge holds two dry tiles inland of the water at each end, walkers
        // came onto those from beside them, passed neither end point, and this aim never fired.
        (Point nearEnd, Point farEnd) = world.LandingsOf(bridge);
        GridPos nearTile = nearEnd.ToTile();
        GridPos farTile = farEnd.ToTile();

        // On one end exactly: straight to the other, where the route reaches it.
        Point? across = villager.Position == nearEnd ? farEnd
            : villager.Position == farEnd ? nearEnd
            : null;
        if (across is Point otherEnd)
        {
            GridPos otherTile = otherEnd.ToTile();
            for (int k = blockedAt; k < route.Count; k++)
            {
                if (route[k] == otherTile)
                {
                    if (!LineOfSight.Clear(world.Map, world, villager.Position, otherEnd, leaving, arriving))
                    {
                        return null;
                    }

                    furthest = k;
                    return otherEnd;
                }
            }

            return null;
        }

        // Otherwise to the end the route passed last — exactly, so the next plan starts on it.
        for (int j = blockedAt - 1; j >= 0; j--)
        {
            if (route[j] == nearTile || route[j] == farTile)
            {
                Point end = route[j] == nearTile ? nearEnd : farEnd;
                if (!LineOfSight.Clear(world.Map, world, villager.Position, end, leaving, arriving))
                {
                    return null;
                }

                furthest = j;
                return end;
            }
        }

        // ⭐ D1009, for a bridge dragged past its banks only (its landings are not its ends): a walker standing in a landing's
        // tile but not on its point — the last leg off the bank ended at the tile's centre — steps to the point first; and one
        // re-planning over the water walks to the landing the route reaches next, on the line, rather than tile by tile.
        if ((nearEnd, farEnd) == (bridge.Near, bridge.Far))
        {
            return null;
        }

        if (villager.Tile == nearTile || villager.Tile == farTile)
        {
            Point end = villager.Tile == nearTile ? nearEnd : farEnd;
            if (!LineOfSight.Clear(world.Map, world, villager.Position, end, leaving, arriving))
            {
                return null;
            }

            furthest = 0;
            return end;
        }

        if (world.Map.TerrainAt(villager.Tile) == Terrain.Water && bridge.Holds(villager.Tile))
        {
            for (int k = blockedAt; k < route.Count; k++)
            {
                if (route[k] == nearTile || route[k] == farTile)
                {
                    Point end = route[k] == nearTile ? nearEnd : farEnd;
                    if (!LineOfSight.Clear(world.Map, world, villager.Position, end, leaving, arriving))
                    {
                        return null;
                    }

                    furthest = k;
                    return end;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Whether this route tile is water under a finished bridge whose landings are not its two ends (D1009) — where a clear line
    /// to the tile's centre is still not the deck's line. O(1) off every deck; a few dozen held tiles on one.
    /// </summary>
    private static bool OverTheWaterPastItsBanks(SimWorld world, GridPos tile) =>
        world.DeckOn(tile) != 0
        && world.Map.TerrainAt(tile) == Terrain.Water
        && world.BridgeAt(tile) is Bridge bridge
        && world.LandingsOf(bridge) != (bridge.Near, bridge.Far);

    /// <summary>
    /// What a leg's route tiles cost to enter, summed to <paramref name="furthest"/>, and how many of them are grass —
    /// the price clock B charges (D361, D463).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>A FAILING DECK SLOWS THE WALK, NOT THE ROUTE</b> (`building-condition.md §4.4`, D546 call 6, D555). The deck
    /// byte is already the dial's maximum, so the slow is charged here, on the leg's ticks: nobody re-routes round a
    /// bridge they can still cross, and the walker is visibly slower on it. Grass is counted before the slow, so a
    /// slowed deck is not mistaken for grass by the lane rule.
    /// </para>
    /// <para>
    /// ⭐ <b>AND A HANDCART IS SLOW ON GRASS, QUICK ON THE PATH</b> (`handcart.md §6`, Slice H; Joe, D672 call 5) — the
    /// same shape one cause over: with <paramref name="pushing"/> a grass tile (one the field charges full price for)
    /// costs <c>cart_off_path_slow_percent</c> of its ticks, a worn or packed tile what it always did. The route is the
    /// walker's route; the cost field stays one (`DESIGN.md §2.6`, CLAUDE.md: never two).
    /// </para>
    /// </remarks>
    internal static (int Walked, int Grass) WalkedOver(SimWorld world, IReadOnlyList<GridPos> route, int furthest, bool pushing = false)
    {
        int walked = 0;
        int grass = 0;
        for (int i = 0; i <= furthest; i++)
        {
            int cost = world.TravelCost.CostToEnter(route[i]);
            bool onGrass = world.TravelCost.IsUnworn(route[i]);
            grass += onGrass ? 1 : 0;
            if (world.DeckIsSlow(route[i]))
            {
                cost = cost * world.Config.FailingDeckSlowPercent / 100;
            }

            if (pushing && onGrass)
            {
                cost = cost * world.Config.CartOffPathSlowPercent / 100;
            }

            walked += cost;
        }

        return (walked, grass);
    }

    /// <summary>
    /// How many of the tiles a straight walk from <paramref name="from"/> to <paramref name="to"/>
    /// would tread are grass — the footprints <c>Travel</c> leaves (D414; D424).
    /// </summary>
    /// <remarks>
    /// ⚠️ The footprints, not the tiles the line touches: <see cref="LineOfSight.TilesCrossed"/> is
    /// conservative at corners and lists both tiles beside every corner a diagonal passes through,
    /// so a 45° walk "crosses" three tiles a step and would lose to its own staircase on bare grass.
    /// <see cref="LineOfSight.Footprints"/> steps through a corner diagonally — and since D424 it is
    /// what <c>Travel</c> treads, so this counts exactly the grass a walk would wear (it sampled one
    /// point a step until then, which undercounted a chord and flattered a shortcut). A generic line
    /// enters |dx| + |dy| tiles, the staircase route's own count, so on bare grass a straight walk
    /// still never loses to the route it replaces. Grass is what the cost field charges full price
    /// for, so a paved road later counts as off the grass for free. Once per candidate waypoint per
    /// leg, never per tick.
    /// </remarks>
    internal static int GrassUnder(SimWorld world, Point from, Point to)
    {
        int grass = 0;
        LineOfSight.Footprints(from, to, tile =>
        {
            if (world.TravelCost.IsUnworn(tile))
            {
                grass++;
            }
        });

        return grass;
    }

    /// <summary>
    /// The tile of the building being left that a route's first step goes out from — beside it,
    /// with no wall between (D404) — or null if none is.
    /// </summary>
    private static GridPos? ExitToward(SimWorld world, IReadOnlyList<GridPos> leaving, GridPos firstStep)
    {
        // ⭐ Out of a doored building by its door (D623): the door tile, and only toward the doorstep.
        if (leaving.Count > 0 && world.DoorCovering(leaving[0]) is Door door)
        {
            return firstStep == door.Doorstep ? door.Tile : null;
        }

        for (int i = 0; i < leaving.Count; i++)
        {
            GridPos tile = leaving[i];
            byte crossing = ZoneMap.EdgeBit(firstStep.X - tile.X, firstStep.Y - tile.Y);
            if (crossing != 0 && (world.WallsOn(tile) & crossing) == 0)
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>
    /// Where along a leg <paramref name="walked"/> of its <paramref name="ticks"/> lands.
    /// </summary>
    /// <remarks>
    /// <c>from + (to − from) × walked ⁄ ticks</c>, the ratio taken ONCE over the raw difference
    /// (the first draft of D356 multiplied by a ratio and put every villager 2⁻³² off centre), in
    /// <see cref="Int128"/> because a raw distance times a raw tick count does not fit a long, and
    /// floored rather than truncated so a negative delta rounds the way a positive one does (D317's
    /// rule for `Fixed`). Only ever asked mid-leg: the tick that finishes a leg puts the villager on
    /// <see cref="Villager.LegTo"/> outright.
    /// </remarks>
    private static Point AlongTheLeg(Point from, Point to, Fixed walked, Fixed ticks)
    {
        return new Point(
            Fixed.FromRawBits(from.X.RawBits + Share(to.X.RawBits - from.X.RawBits)),
            Fixed.FromRawBits(from.Y.RawBits + Share(to.Y.RawBits - from.Y.RawBits)));

        long Share(long delta)
        {
            Int128 scaled = (Int128)delta * walked.RawBits;
            Int128 quotient = scaled / ticks.RawBits;
            return (long)(scaled % ticks.RawBits != 0 && scaled < 0 ? quotient - 1 : quotient);
        }
    }
}

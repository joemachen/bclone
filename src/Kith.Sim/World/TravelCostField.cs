using System.Text.Json.Nodes;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>
/// The single source of truth for "how far is that, really".
/// </summary>
/// <remarks>
/// <para>
/// <b>There must only ever be one of these.</b> <c>DESIGN.md §2.6</c> calls this out
/// explicitly: labour catchment (§2.2) and desire-path roads (§2.6) have to read the
/// same cost field or they will fight. A warehouse beside a well-worn trail
/// effectively has a larger catchment — that is a feature, and it only works if both
/// systems agree on what "cost" means.
/// </para>
/// <para>
/// Phase 1 ships the uniform version: every tile costs the same. The structure is
/// what matters — a per-tile multiplier that Phase 3 lowers where feet have worn a
/// path, without catchment needing to know anything changed.
/// </para>
/// <para>
/// Integer costs only, per decision D2. This feeds job assignment, which decides who
/// eats.
/// </para>
/// </remarks>
public sealed class TravelCostField
{
    /// <summary>Cost of crossing one tile of unmodified ground.</summary>
    public const int BaseTileCost = 10;

    private readonly int _ticksPerBaseTile;
    private readonly GeneratedMap? _map;

    /// <summary>
    /// One flow field per destination, built on first ask and kept forever.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Terrain can change now, so this has an invalidation path</b> — see
    /// <see cref="Forget"/>. It said *"cached without any invalidation protocol, because
    /// terrain never changes"* for two phases and named the day it would stop being true
    /// (D41); a felled stand is that day.
    /// </para>
    /// <para>
    /// <b>Dropped on a change of passability, not on a change of terrain</b>, and the
    /// distinction is the whole performance argument: each field is a full Dijkstra over the
    /// valley, one per destination, and felling happens several times a year per logger.
    /// Grass and forest cost the same to cross, so felling moves no route
    /// (`specs/mutable-terrain.md §4.2`) — but that is now a <em>stated rule</em> that a
    /// test holds down, rather than a coincidence the cache was relying on.
    /// </para>
    /// </remarks>
    private readonly Dictionary<GridPos, TerrainCostField> _fields = new();

    /// <summary>What stands on the ground, and the generation the fields were built against (D383).</summary>
    private IObstacles? _obstacles;
    private int _builtAtObstacleGeneration = -1;
    private int _builtAtWallGeneration = -1;

    /// <summary>
    /// Tell the field what stands where. <b>A tile a building stands on cannot be walked
    /// through, only to</b> (D383, `specs/buildings-as-obstacles.md`): every flow field treats
    /// standing tiles as it treats water, except the field whose destination that building is,
    /// which opens the building's whole footprint. Every field is forgotten when the standing
    /// set changes.
    /// </summary>
    public void Obstacles(IObstacles obstacles)
    {
        ArgumentNullException.ThrowIfNull(obstacles);
        _obstacles = obstacles;
        _builtAtObstacleGeneration = -1;
        _builtAtWallGeneration = -1;
        Forget();
    }

    // ---------------------------------------------------------------
    //  Worn ground (§2.6, D358)
    // ---------------------------------------------------------------

    private PathWear? _wear;
    private int _wornCost;
    private int _packedCost;
    private int _gravelCost;
    private int _cobbleCost;
    private int _builtAtWearGeneration = -1;

    /// <summary>Whether any tile was worn enough to cost less than grass when the fields were last rebuilt — if not, the sweep is exact. Derived once per generation, never per field.</summary>
    private bool _anythingWorn;

    /// <summary>The price of stepping onto each tile, by map-order index, as of the last hand-over.</summary>
    private byte[]? _entryCost;

    /// <summary>Reused rebuild buffers — one per world, never shared (determinism).</summary>
    private TerrainCostField.Scratch? _scratch;

    /// <summary>
    /// ⭐ Let the field read the desire paths: a trodden tile is cheaper to cross, and every cached
    /// route is forgotten when the season hands new wear over.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This is §2.6's "critical integration" in one method</b>: movement and labour catchment
    /// read the SAME field, so a warehouse beside a worn lane has a bigger reach — a feature,
    /// because both systems agree it does. Nothing else in the sim learns about paths.
    /// </para>
    /// <para>
    /// ⛔ Costs are read from the wear <em>as of the last season turn</em>: <see cref="FieldTo"/>
    /// drops every cached field when <see cref="PathWear.Generation"/> has moved, and
    /// <c>Generation</c> moves only in <see cref="PathWear.Decay"/>. A footstep never rebuilds a
    /// field. Uniform ground (nothing worn yet) still takes D179's breadth-first sweep.
    /// </para>
    /// </remarks>
    public void ReadWearFrom(
        PathWear wear, int wornAt, int packedAt, int wornCost, int packedCost, int holdsFor = 0, int gravelCost = 0, int cobbleCost = 0)
    {
        ArgumentNullException.ThrowIfNull(wear);
        if (wornCost < 1 || packedCost < 1 || packedCost > wornCost || wornCost > BaseTileCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(wornCost),
                $"Path costs must run packed ≤ worn ≤ {BaseTileCost} and stay positive (got worn {wornCost}, packed {packedCost}).");
        }

        // ⭐ W9: the stone's two prices, cheaper still than packed earth (`paving.md §4.2`) — 0 for "as packed", which is what a
        // caller that predates paving gets.
        gravelCost = gravelCost == 0 ? packedCost : gravelCost;
        cobbleCost = cobbleCost == 0 ? gravelCost : cobbleCost;
        if (cobbleCost < 1 || gravelCost < cobbleCost || packedCost < gravelCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(gravelCost),
                $"Paved costs must run 1 ≤ cobble ≤ gravel ≤ packed (got gravel {gravelCost}, cobble {cobbleCost}, packed {packedCost}).");
        }

        _gravelCost = gravelCost;
        _cobbleCost = cobbleCost;

        if (wornAt < 1 || packedAt < wornAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(wornAt), $"Path thresholds must run 1 ≤ worn ≤ packed (got {wornAt}, {packedAt}).");
        }

        _wear = wear;
        _wornCost = wornCost;
        _packedCost = packedCost;
        wear.PriceAt(wornAt, packedAt, holdsFor);
        Forget();
    }

    /// <summary>What it costs to step onto this tile — a bridge's deck, grass, a worn path, or a packed one, on its slope.</summary>
    /// <remarks>
    /// ⭐ A deck first (D546): it takes no wear, so a bridge costs what it is made of — planks or stone —
    /// however many feet have crossed it. ⭐ And no slope (D735): a deck is level.
    /// </remarks>
    public int CostToEnter(GridPos tile)
    {
        if (_obstacles is not null && _obstacles.DeckOn(tile) is byte deck and > 0)
        {
            return deck;
        }

        return Sloped(WearCostToEnter(tile), _map is null ? -1 : IndexOfTile(tile));
    }

    /// <summary>
    /// ⭐ Whether a tile costs grass's price <b>before its slope</b> — not worn, not a deck at another price (D735,
    /// `heights.md §4.1.3`). The question the cart's slow-on-grass rule and the route's grass counts ask.
    /// </summary>
    /// <remarks>
    /// ⛔ They asked <c>CostToEnter(tile) == BaseTileCost</c>, which was a grass test only while the ground was flat: an
    /// unworn tile on a slope costs 12 or 15, and every one of them would quietly have stopped treating it as grass.
    /// On flat ground this is exactly that old question, so a flat valley answers as it always did.
    /// </remarks>
    public bool IsUnworn(GridPos tile)
    {
        int unsloped = _obstacles is not null && _obstacles.DeckOn(tile) is byte deck and > 0 ? deck : WearCostToEnter(tile);
        return unsloped == BaseTileCost;
    }

    // ---------------------------------------------------------------
    //  The slope (D735, `specs/heights.md §4`)
    // ---------------------------------------------------------------

    /// <summary>Each tile's slope, as the percent its crossing costs — null when the valley is flat (every route then exactly as before).</summary>
    private byte[]? _slopePercent;

    /// <summary>The dearest a step can be: the bucket ring is sized to it.</summary>
    private int _largestStep = BaseTileCost;

    /// <summary>
    /// ⭐ Let the field read the ground's slope (`heights.md §4`): a gentle tile costs <paramref name="gentlePercent"/> of
    /// its flat price, a steep one <paramref name="steepPercent"/>. Worked out once — the heights never change in play.
    /// </summary>
    /// <remarks>
    /// <b>The same entry cost worn paths lower</b>, so movement, catchment, routing and the economy keep reading one field
    /// and nothing else (§2.6). A valley with no slope anywhere keeps no table, so it routes on exactly the old code.
    /// </remarks>
    public void ReadSlope(int gentleAt, int steepAt, int gentlePercent, int steepPercent)
    {
        if (_map is null)
        {
            return;
        }

        var percent = new byte[_map.Width * _map.Height];
        bool anySlope = false;
        for (int i = 0; i < percent.Length; i++)
        {
            percent[i] = Slopes.ClassOf(_map.SteepnessAtIndex(i), gentleAt, steepAt) switch
            {
                Slope.Steep => (byte)steepPercent,
                Slope.Gentle => (byte)gentlePercent,
                _ => (byte)100,
            };
            anySlope |= percent[i] != 100;
        }

        _slopePercent = anySlope ? percent : null;
        _largestStep = Math.Max(BaseTileCost, OnSlope(BaseTileCost, steepPercent));
        Forget();
    }

    /// <summary>A flat price on a tile's slope: × its percent, rounded half up, never below one.</summary>
    private int Sloped(int cost, int index) =>
        _slopePercent is null || index < 0 ? cost : OnSlope(cost, _slopePercent[index]);

    private static int OnSlope(int cost, int percent) => Math.Max(1, ((cost * percent) + 50) / 100);

    private int IndexOfTile(GridPos tile) =>
        _map!.Contains(tile) ? ((tile.Y - _map.MinY) * _map.Width) + (tile.X - _map.MinX) : -1;

    /// <summary>What the ground's wear alone makes a step cost — last spring's price table is taken from this.</summary>
    private int WearCostToEnter(GridPos tile)
    {
        if (_wear is null)
        {
            return BaseTileCost;
        }

        // ⭐ THE STONE FIRST (W9, `paving.md §4.2`): a laid road costs what it is made of, however worn or unworn the ground
        // under it — the fossil §2.6 asks for. Its wear still counts and fades beneath (S6), and decides nothing here.
        switch (_wear.PavedAt(tile))
        {
            case PathWear.Cobble:
                return _cobbleCost;
            case PathWear.Gravel:
                return _gravelCost;
        }

        // ⭐ The CLASS, not the raw wear (D362): the class carries the hysteresis, so a path that is
        // still a path on the map is still a path to walk on — one answer for both.
        return _wear.ClassAt(tile) switch
        {
            2 => _packedCost,
            1 => _wornCost,
            _ => BaseTileCost,
        };
    }



    public TravelCostField(int ticksPerBaseTile = 1, GeneratedMap? map = null)
    {
        if (ticksPerBaseTile < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ticksPerBaseTile), $"Must be at least one tick per tile (got {ticksPerBaseTile}).");
        }

        _ticksPerBaseTile = ticksPerBaseTile;
        _map = map;
    }

    /// <summary>
    /// Travel cost between two points, in cost units — round the water, not through it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Manhattan distance rather than straight-line: a square root would put a float in
    /// the middle of arithmetic that decides who takes which job. With a map, the walk
    /// is a real path over the terrain and water is impassable (D40); without one it
    /// falls back to plain distance, which is what the pure unit tests measure and what
    /// a valley with no river amounts to anyway.
    /// </para>
    /// <para>
    /// <b>Unreachable comes back as <see cref="Unreachable"/>, not as a big number.</b>
    /// A sentinel that takes part in arithmetic silently wins nearest-thing searches
    /// and sends villagers on errands they can never finish.
    /// </para>
    /// </remarks>
    public int Cost(GridPos from, GridPos to)
    {
        if (_map is null)
        {
            return from.ManhattanDistanceTo(to) * BaseTileCost;
        }

        TerrainCostField field = FieldTo(to);
        int direct = field.CostFrom(from);
        return direct != Unreachable ? direct : CostLeaving(field, from);
    }

    /// <summary>
    /// The cost from a tile a building stands on — <b>stepping off it</b> to the cheapest free
    /// tile beside any tile of its footprint (D383).
    /// </summary>
    /// <remarks>
    /// A villager at home, or on the hut they just cleared, starts on a tile no field reaches
    /// (it is a wall to every destination but its own). The walk out is one step to the best
    /// neighbour of the building, whichever of its tiles that neighbour touches: a family at a
    /// 2×2's centre leaves by whichever side is open. Unreachable stays unreachable — a tile
    /// that is not a building's, or a building walled in on every side.
    /// </remarks>
    private int CostLeaving(TerrainCostField field, GridPos from)
    {
        GridPos? step = StepOff(field, from, out int cost);
        return step is null ? Unreachable : cost;
    }

    private GridPos? StepOff(TerrainCostField field, GridPos from, out int cost)
    {
        cost = Unreachable;
        if (_obstacles is null)
        {
            return null;
        }

        IReadOnlyList<GridPos> footprint = _obstacles.FootprintCovering(from);
        GridPos? best = null;
        int cheapest = Unreachable;

        // ⭐ OUT OF A DOORED BUILDING BY ITS DOORSTEP ALONE (D623, `doors.md §4.4`).
        if (_obstacles.DoorCovering(from) is Door door)
        {
            Consider(door.Tile, door.Doorstep);
            cost = cheapest;
            return best;
        }
        for (int i = 0; i < footprint.Count; i++)
        {
            // ⛔ Not out through a fence (D404): a building beside a yard carries the yard's wall
            // on its own side of the edge, and stepping off it into the yard is crossing that wall.
            byte walls = _obstacles.WallsOn(footprint[i]);
            if ((walls & 2) == 0) { Consider(footprint[i], new GridPos(footprint[i].X + 1, footprint[i].Y)); }
            if ((walls & 8) == 0) { Consider(footprint[i], new GridPos(footprint[i].X - 1, footprint[i].Y)); }
            if ((walls & 4) == 0) { Consider(footprint[i], new GridPos(footprint[i].X, footprint[i].Y + 1)); }
            if ((walls & 1) == 0) { Consider(footprint[i], new GridPos(footprint[i].X, footprint[i].Y - 1)); }
        }

        cost = cheapest;
        return best;

        void Consider(GridPos off, GridPos beside)
        {
            // ⛔ NOR INTO A NEIGHBOUR ACROSS ITS WALL (D625): off a pile or a well, any side, the next tile can be a doored
            // building's own — open in its own field — and the step went straight in across a wall that is not its door
            // (`NoStepEverCrossesABuildingsEdgeButAtItsDoor`: a hauler on the pile beside the warehouse, sent to the warehouse).
            if (LineOfSight.ADoorBars(_obstacles!, off, beside))
            {
                return;
            }

            int there = field.CostFrom(beside);
            if (there == Unreachable)
            {
                return;
            }

            int viaThere = there + CostToEnter(beside);
            if (viaThere < cheapest)
            {
                cheapest = viaThere;
                best = beside;
            }
        }
    }

    /// <summary>No walk gets there — across the river, or off the map.</summary>
    public const int Unreachable = TerrainCostField.Unreachable;

    /// <summary>Whether any route exists at all.</summary>
    public bool CanReach(GridPos from, GridPos to) => Cost(from, to) != Unreachable;

    /// <summary>
    /// One step from <paramref name="from"/> toward <paramref name="to"/>.
    /// </summary>
    /// <remarks>
    /// The movement half of the same field, and it must come from the same place as
    /// the cost or the two will disagree — a villager walking a straight line while
    /// the economy budgets for a path round the water is the worst of both.
    /// </remarks>
    public GridPos StepToward(GridPos from, GridPos to)
    {
        if (_map is null)
        {
            return from.StepToward(to);
        }

        TerrainCostField field = FieldTo(to);
        if (field.CostFrom(from) != Unreachable)
        {
            return field.StepFrom(from);
        }

        return StepOff(field, from, out _) ?? from;
    }

    /// <summary>
    /// ⭐ The whole route from <paramref name="from"/> to <paramref name="to"/> — the tiles
    /// <see cref="StepToward"/> would visit, in order, ending on <paramref name="to"/>; empty if
    /// there is no way, or nowhere to go (gridless slice 4, D356).
    /// </summary>
    /// <remarks>
    /// <b>Nothing new is computed.</b> It is <see cref="StepToward"/> repeated over the cached flow
    /// field, so a pulled string is pulled over exactly the staircase a villager would have walked,
    /// and the two cost systems `CLAUDE.md` forbids never come into being. O(route length), each
    /// step one array read once the field is cached.
    /// </remarks>
    public List<GridPos> RouteFrom(GridPos from, GridPos to)
    {
        var route = new List<GridPos>();
        GridPos here = from;

        // Bounded by the field's own answer: a step that does not move is "no way through", and
        // a route longer than the valley is a field that has gone wrong, not a walk.
        int budget = (_map?.Width ?? 512) * (_map?.Height ?? 512);
        while (here != to && budget-- > 0)
        {
            GridPos next = StepToward(here, to);
            if (next == here)
            {
                route.Clear();
                return route;
            }

            route.Add(next);
            here = next;
        }

        return route;
    }

    /// <summary>
    /// Throw away every cached route, because the ground they were computed over has
    /// changed shape.
    /// </summary>
    /// <remarks>
    /// <b>All of them, not the ones near the change.</b> A flow field spans the whole valley,
    /// so a single tile becoming impassable can lengthen a route that starts nowhere near it —
    /// working out which fields are affected is the same Dijkstra as rebuilding them, and
    /// getting it subtly wrong would leave exactly the stale route this exists to prevent. It
    /// is cheap because it is rare: only a change of <em>passability</em> gets here.
    /// </remarks>
    public void Forget()
    {
        _fields.Clear();
        _scratch = null;
        _routeCostBuiltAt = (-1, -1);
    }

    /// <summary>How many routes are currently cached. For tests and diagnostics.</summary>
    internal int CachedFields => _fields.Count;

    private TerrainCostField FieldTo(GridPos destination)
    {
        // ⭐ Wear reaches the routes at a season turn, here, and nowhere else (D358) — and only when
        // some tile's PRICE changed (`RoutesGeneration`): a rebuild every season took the suite past
        // ten minutes. The fields are KEPT and refilled in place on the next ask, with a price table
        // computed once for the generation — the first draft threw them away and re-allocated, and a
        // fifty-year run went 1.6 s → 3.4 s.
        if (_wear is not null && _wear.RoutesGeneration != _builtAtWearGeneration)
        {
            _builtAtWearGeneration = _wear.RoutesGeneration;
            _anythingWorn = _wear.PathTiles > 0 || _wear.PavedTiles > 0;
            if (_anythingWorn)
            {
                _entryCost ??= new byte[_map!.Width * _map.Height];
                for (int i = 0; i < _entryCost.Length; i++)
                {
                    _entryCost[i] = (byte)WearCostToEnter(_wear.PositionOf(i));
                }
            }
        }

        // ⛔ THE STANDING SET CHANGED: EVERY FIELD IS WRONG (D383). A building placed, moved or
        // pulled down changes routes everywhere, so the fields go and the scratch's passability is
        // rebuilt with the buildings closed. A few times a year, on demand — D358's shape.
        // ⭐ And a fence is the same kind of change (D404): a wall goes up or comes down with a plot,
        // and `WallGeneration` is the counter that says so — no caller has to remember to forget.
        if (_obstacles is not null
            && (_obstacles.Generation != _builtAtObstacleGeneration || _obstacles.WallGeneration != _builtAtWallGeneration))
        {
            _builtAtObstacleGeneration = _obstacles.Generation;
            _builtAtWallGeneration = _obstacles.WallGeneration;
            _fields.Clear();
            _scratch = null;
            _routeCostBuiltAt = (-1, -1);
        }

        // ⭐ THE PRICES A ROUTE IS WALKED ON: last spring's wear, with every bridge deck at its own price
        // (D546). Composed once per wear hand-over or standing change — never saved, because both halves
        // are (the wear's table) or are derived from what is (the bridges).
        if (_routeCostBuiltAt != (_builtAtWearGeneration, _builtAtObstacleGeneration))
        {
            _routeCostBuiltAt = (_builtAtWearGeneration, _builtAtObstacleGeneration);
            _routeCost = ComposeTheRouteCost();
        }

        if (_scratch is null)
        {
            _scratch = new TerrainCostField.Scratch(_map!, _largestStep);
            if (_obstacles is not null)
            {
                _scratch.Block(_map!, _obstacles);
            }
        }

        if (!_fields.TryGetValue(destination, out TerrainCostField? field))
        {
            // Empty, and marked as never filled: with no wear map the wear generation is −1,
            // which is also a fresh field's, and an "up to date" empty field routes nowhere
            // (the island guard caught it).
            field = TerrainCostField.Empty(_map!, destination);
            field.BuiltAtGeneration = int.MinValue;
            _fields[destination] = field;
        }

        if (field.BuiltAtGeneration != _builtAtWearGeneration)
        {
            // The destination's own footprint is open for this field only — a building can be
            // walked TO. Opened, filled, closed again.
            IReadOnlyList<GridPos> own = _obstacles?.FootprintCovering(destination) ?? System.Array.Empty<GridPos>();
            for (int i = 0; i < own.Count; i++)
            {
                int index = _scratch.IndexOf(_map!, own[i]);
                if (index >= 0)
                {
                    _scratch.Passable[index] = true;
                }
            }

            // ⭐⭐ AND A DOORED BUILDING IS ENTERED THROUGH ITS DOOR ALONE (D623, `doors.md §4.4`): every other edge of
            // its footprint is a wall for this field only — put up on the shared scratch for the fill, taken down after,
            // and kept on the field for its descent. No second cost field, and no wall written into the village.
            (int Index, byte Bits)[] doorWalls = DoorWallsFor(own, destination);
            byte[] walls = _scratch.Walls;
            var kept = new byte[doorWalls.Length];
            for (int i = 0; i < doorWalls.Length && walls.Length > 0; i++)
            {
                kept[i] = walls[doorWalls[i].Index];
                walls[doorWalls[i].Index] |= doorWalls[i].Bits;
            }

            field.Refill(BaseTileCost, _routeCost, _scratch);

            // Taken down in the reverse order, so a tile walled on two edges gets its own byte back.
            for (int i = doorWalls.Length - 1; i >= 0 && walls.Length > 0; i--)
            {
                walls[doorWalls[i].Index] = kept[i];
            }

            field.DoorWalls = doorWalls;

            for (int i = 0; i < own.Count; i++)
            {
                int index = _scratch.IndexOf(_map!, own[i]);
                if (index >= 0)
                {
                    _scratch.Passable[index] = false;
                }
            }

            field.BuiltAtGeneration = _builtAtWearGeneration;
        }

        return field;
    }

    /// <summary>
    /// Every edge of the destination's footprint but its door's, as walls on both sides — empty for a building with no
    /// door in use (a well, a pile, a shut door: D383's any side).
    /// </summary>
    private (int Index, byte Bits)[] DoorWallsFor(IReadOnlyList<GridPos> own, GridPos destination)
    {
        if (own.Count == 0 || _obstacles?.DoorCovering(destination) is not Door door)
        {
            return System.Array.Empty<(int, byte)>();
        }

        var inside = new HashSet<GridPos>(own);
        var walls = new List<(int Index, byte Bits)>();
        for (int i = 0; i < own.Count; i++)
        {
            GridPos tile = own[i];
            foreach (GridPos next in new[]
            {
                new GridPos(tile.X, tile.Y - 1), new GridPos(tile.X + 1, tile.Y),
                new GridPos(tile.X, tile.Y + 1), new GridPos(tile.X - 1, tile.Y),
            })
            {
                if (inside.Contains(next) || (tile == door.Tile && next == door.Doorstep))
                {
                    continue;
                }

                int here = _scratch!.IndexOf(_map!, tile);
                int there = _scratch.IndexOf(_map!, next);
                if (here >= 0)
                {
                    walls.Add((here, ZoneMap.EdgeBit(next.X - tile.X, next.Y - tile.Y)));
                }

                if (there >= 0)
                {
                    walls.Add((there, ZoneMap.EdgeBit(tile.X - next.X, tile.Y - next.Y)));
                }
            }
        }

        return walls.ToArray();
    }

    /// <summary>The wear table on its slopes with every deck priced in — or null when every tile costs grass (D179's sweep is exact).</summary>
    private byte[]? _routeCost;

    private (int Wear, int Standing) _routeCostBuiltAt = (-1, -1);

    private byte[]? ComposeTheRouteCost()
    {
        byte[]? worn = _anythingWorn ? _entryCost : null;

        // ⭐ THE SLOPE (D735): every tile's wear price on its slope. On a valley with any slope the table always exists, so
        // the ring runs every time — D179's sweep is exact only on uniform ground (`heights.md §4.1`, measured in §8).
        byte[]? composed = null;
        if (_slopePercent is not null)
        {
            composed = new byte[_slopePercent.Length];
            for (int j = 0; j < composed.Length; j++)
            {
                composed[j] = (byte)OnSlope(worn is null ? BaseTileCost : worn[j], _slopePercent[j]);
            }
        }

        if (_obstacles is null || _map is null)
        {
            return composed ?? worn;
        }

        int width = _map.Width;
        for (int i = 0; i < width * _map.Height; i++)
        {
            byte deck = _obstacles.DeckOn(new GridPos((i % width) + _map.MinX, (i / width) + _map.MinY));
            if (deck == 0)
            {
                continue;
            }

            if (composed is null)
            {
                if (deck == BaseTileCost && worn is null)
                {
                    // A deck at grass's price on unworn ground changes nothing the sweep would not see.
                    continue;
                }

                composed = new byte[width * _map.Height];
                for (int j = 0; j < composed.Length; j++)
                {
                    composed[j] = worn is null ? (byte)BaseTileCost : worn[j];
                }
            }

            composed[i] = deck;
        }

        return composed ?? worn;
    }

    /// <summary>Ticks it takes to travel a given cost.</summary>
    public int TicksForCost(int cost)
    {
        if (cost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cost), $"Cost cannot be negative (got {cost}).");
        }

        // Kept whole rather than scaled into a number of ticks. Multiplying
        // int.MaxValue by anything is the overflow this sentinel exists to avoid.
        if (cost == Unreachable)
        {
            return Unreachable;
        }

        // Integer division truncates, so a sub-tile remainder is free. Rounding up
        // instead would make every short hop cost a full tile.
        return cost * _ticksPerBaseTile / BaseTileCost;
    }

    /// <summary>Ticks to travel between two points. The form callers actually want.</summary>
    public int TicksBetween(GridPos from, GridPos to) => TicksForCost(Cost(from, to));

    // ⛔ `IsWithinCatchment` IS DELETED with the catchment it was named for
    // (`forests-and-gathering.md §3`). Nothing in the sim asked it any more: the allocator's
    // only question is `CanReach`, and a workplace's reach is not a thing the village
    // enforces. Deleted rather than renamed to something like `IsWithin`, on D98's rule —
    // a general-purpose radius test with no caller is an invitation to reintroduce the fence
    // by accident.
    //
    // The property it was protecting survives: distance is measured in *cost*, so a road can
    // extend a workplace's reach later without either system knowing about the other. That is
    // still true of `Cost` itself, and still tested.
    //
    // `TilesToCost` went the same way in D159, and for the same reason it should have gone
    // with the fence: converting a radius in tiles into cost units is a question only the
    // catchment ever asked, and it had sat here with no caller since D120.

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md §5.2`)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ THE PRICES THE ROUTES ARE WALKED ON ARE LAST SPRING'S, NOT TODAY'S. `_entryCost` is copied from
    // the wear's price classes the first time a route is asked for after a re-price (`FieldTo`), and the
    // classes go on moving every season in between. So a field rebuilt on load from today's classes
    // would route differently until the next spring — the copy is saved, and so is whether it has been
    // taken yet this generation (a save between the re-price and the first ask must take it late, as the
    // village that never stopped would). The flow fields themselves are a cache and are not saved.

    internal JsonObject ToSave() => new()
    {
        ["wear_taken"] = _wear is not null && _builtAtWearGeneration == _wear.RoutesGeneration,
        ["anything_worn"] = _anythingWorn,
        ["entry_cost"] = _entryCost is null ? null : SaveWriter.Bytes(_entryCost),
    };

    /// <summary>Last spring's prices, read back — after <see cref="ReadWearFrom"/> and the wear's own load.</summary>
    internal void ReadSave(SaveReader save)
    {
        if (_wear is null || _map is null)
        {
            throw new InvalidOperationException("The wear is read before the prices it was priced from.");
        }

        _anythingWorn = save.Bool("anything_worn");
        _entryCost = save.HasValue("entry_cost") ? save.Bytes("entry_cost", _map.Width * _map.Height) : null;
        _builtAtWearGeneration = save.Bool("wear_taken") ? _wear.RoutesGeneration : -1;
        Forget();
    }
}

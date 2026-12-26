using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// The land the exiles arrive having already chosen to live on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A village founded with nothing painted could never build a house at all, and
    /// the first thing the game asked of a player would be a decision they had no basis
    /// for (D43, spec §12.7). So the exiles turn up having decided where to live —
    /// plausible in fiction, and a gentle tutorial: you see what a zone looks like
    /// before being asked to paint one.
    /// </para>
    /// <para>
    /// Deliberately modest. Big enough that an unattended village behaves as it always
    /// has, small enough that a player who is actually growing the place will meet the
    /// brush rather than never needing it.
    /// </para>
    /// </remarks>
    private void PaintTheStarterZone(GridPos origin, SimConfig config) =>
        PaintTheStarterZone(origin, config.StartingResidentialRadius);

    private void PaintTheStarterZone(GridPos origin, int radius)
    {

        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (Math.Abs(dx) + Math.Abs(dy) > radius)
                {
                    continue;
                }

                // ⚠️ NOT WATER IS NOT THE SAME AS NOT CUT OFF BY WATER (D111). This painted
                // a diamond around the founding site skipping only water tiles — so in a
                // valley where the river runs close it painted the **far bank**, and
                // `ChooseSite` would then find a beautifully-scoring, permanently
                // unreachable home site there. That is how seed 11 froze a whole village
                // (D110): one house nobody could walk to sat at the head of the build queue
                // and starved every site behind it for a century.
                //
                // Asked of the shared cost field, which is the one place in this game that
                // knows the river goes round (§2.6). The starter zone is the village's own
                // land, so *reachable from the founding site* is exactly the right question.
                var tile = new GridPos(origin.X + dx, origin.Y + dy);
                // ⛔ AND NOT THE FOUNDING BUILDINGS' GROUND (D1355; Joe's Larkspur: home paint on 8 of the forester's tiles). The
                // brush skips another building's ground, and a house never stands on it; the founders' paint keeps the same rule,
                // for a village founded with its buildings (whose hut is given its wood before this zone is painted).
                if (Map.Contains(tile)
                    && Map.TerrainAt(tile) != Terrain.Water
                    && !AnotherBuildingsGround(tile)
                    && TravelCost.CanReach(origin, tile))
                {
                    Zones.SetResidential(tile, true);
                }
            }
        }
    }

    /// <summary>
    /// Whether a building may be marked here, and what the player should be told.
    /// </summary>
    /// <remarks>
    /// Pure — asks nothing of the world but questions, changes nothing. That is what
    /// lets the view call it every frame under the cursor and show the answer before
    /// anybody commits to it, which is the whole of D43's "warn and allow".
    /// </remarks>
    /// <summary>The ground a building of this kind would stand on, marked here (D321).</summary>
    /// <remarks>
    /// ⭐ One place that knows how to turn a kind and a tile into a footprint, so placement, the
    /// ghost and occupancy cannot drift apart. Facing is not a parameter yet: a building is only
    /// turned at the moment it is marked, and every 1×1 building covers its own tile at every
    /// angle regardless (`FootprintTests.NoRotationOfAOneTileBuildingEverLeavesItsTile`).
    /// </remarks>
    /// <summary>
    /// ⭐ <b>The tile overload means "centred on that tile"</b>, which is what a tile-placed
    /// building has always been (D329).
    /// </summary>
    /// <remarks>
    /// It is not a compatibility shim: <c>Point.CentreOf</c> is the honest reading of *"a building
    /// at tile (x, y)"*, and everything the SIM places — homes chosen inside a painted zone, the
    /// founding layout, the two free gifts — genuinely does belong on a tile centre (Joe's call).
    /// **Only what the player places by hand is free.**
    /// </remarks>
    public Footprint FootprintOf(BuildingKind kind, GridPos position, Angle facing = default) =>
        FootprintOf(kind, AnchorOn(kind, position), facing);

    /// <summary>
    /// Where a building of this kind stands when it is put <em>on a tile</em> — <b>the tile you
    /// point at is its south-east tile, and it grows west and north</b> (D382, `specs/footprints.md §3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The centre of the tile, less half a tile westward if the width is even and half a tile
    /// northward if the depth is even. ⛔ <b>Without the half-tile an even extent claims a tile
    /// too many on every side:</b> <see cref="Footprint.Covers(Point)"/> is the centre rule with
    /// an inclusive edge (D319), so a 2×2 anchored on a tile centre has its edges exactly on the
    /// four neighbours' centres and covers a 3×3. The longhouse never met this — 3 is odd — and
    /// every other building was 1×1 until D382 typed the table.
    /// </para>
    /// <para>
    /// ⚠️ <b>Minus, not plus, and the reason is <c>Tile</c>.</b> A building's <c>Tile</c> is its
    /// anchor's floor (D329), and every finder, site lookup and test keys on <em>the tile you
    /// pointed at</em>. An anchor half a tile east floors to the next tile over; half a tile west
    /// floors to the tile itself. So the pointed tile is the building's south-east corner — the
    /// ghost shows the rest.
    /// </para>
    /// <para>
    /// ⭐ One rule for every place the sim puts a building on a tile — the <c>GridPos</c>
    /// overloads of <c>Mark</c> / <c>CanBuildAt</c> / <c>FootprintOf</c>, the Move tool, the founding
    /// layout — and for the view's snap, so the ghost shows the tiles it will claim. Free
    /// placement (snap off) is the point the player chose and does not come through here.
    /// </para>
    /// </remarks>
    /// <summary>A building's extent from the catalogue, 1×1 for a kind the catalogue does not know.</summary>
    /// <remarks>
    /// ⚠️ The founding layout sets each building's <c>Position</c> by hand and, until D382, never
    /// its extent — so the fixture's granary read 1×1 at a tile corner the day the table was
    /// typed, while a granary the player marks read 2×2. One reader for both.
    /// </remarks>
    public (int Width, int Height) ExtentOf(BuildingKind kind) =>
        (BuildingsCatalog[kind]?.ExtentWidth ?? 1, BuildingsCatalog[kind]?.ExtentHeight ?? 1);

    public Point AnchorOn(BuildingKind kind, GridPos tile)
    {
        (int width, int height) = ExtentOf(kind);
        Point centre = Point.CentreOf(tile);
        return new Point(
            width % 2 == 0 ? centre.X - Fixed.FromRatio(1, 2) : centre.X,
            height % 2 == 0 ? centre.Y - Fixed.FromRatio(1, 2) : centre.Y);
    }

    public Footprint FootprintOf(BuildingKind kind, Point position, Angle facing = default) =>
        new()
        {
            Origin = position,
            Width = BuildingsCatalog[kind]?.ExtentWidth ?? 1,
            Height = BuildingsCatalog[kind]?.ExtentHeight ?? 1,
            Facing = facing,
        };

    // ---------------------------------------------------------------
    //  Homes in plots (D386, `specs/organic-housing.md`)
    // ---------------------------------------------------------------

    /// <summary>
    /// Where a house pointed at this tile stands for this facing — D382's anchor rule applied to
    /// the <em>turned</em> extent (§5): a 2×1 facing north or south is anchored half a tile west
    /// and covers the tile and its western neighbour; facing east or west, half a tile north and
    /// the tile and its northern neighbour. Exactly two tiles either way.
    /// </summary>
    /// <remarks>
    /// ⚠️ Not <see cref="AnchorOn"/>, which reads the extent unturned: a 2×1 anchored west and then
    /// turned a quarter has its long edges <em>on</em> two neighbours' centres (D331's slip) and
    /// claims four tiles. Homes are the one building the sim turns itself.
    /// </remarks>
    public Point HomeAnchorOn(GridPos tile, Angle facing)
    {
        (int width, int height) = ExtentOf(BuildingKind.Home);
        bool turned = PlotShape.LaneDirection(facing).X != 0;
        (int across, int deep) = turned ? (height, width) : (width, height);
        Point centre = Point.CentreOf(tile);
        return new Point(
            across % 2 == 0 ? centre.X - Fixed.FromRatio(1, 2) : centre.X,
            deep % 2 == 0 ? centre.Y - Fixed.FromRatio(1, 2) : centre.Y);
    }

    /// <summary>The footprint of a house pointed at this tile, facing this way.</summary>
    public Footprint HomeFootprintAt(GridPos front, Angle facing) =>
        FootprintOf(BuildingKind.Home, HomeAnchorOn(front, facing), facing);

    /// <summary>A household's house as it stands — its position and facing — or null while roofless.</summary>
    public Footprint? HomeFootprintOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return household.HomePosition is Point home
            ? FootprintOf(BuildingKind.Home, home, household.HomeFacing)
            : null;
    }

    /// <summary>The plot a house pointed here, facing this way, would give this household (§3.1, §9.5 P4).</summary>
    /// <remarks>
    /// The house's tiles are its footprint's by the centre rule — the tiles it stands on as an
    /// obstacle (D383) — so the plot, the obstacle and the fence cannot disagree about where the
    /// house is. The yard's reach and depth are the household's, by hash (D411).
    /// </remarks>
    public PlotShape PlotFor(GridPos front, Angle facing, int householdId)
    {
        // ⭐ A PURE FUNCTION, REMEMBERED (D411). A plot is arithmetic on these three and the
        // config, nothing in the world, and the chooser asks for the same one four times a facing
        // (its own fit, the gate, the trial fence, the detour) — rebuilt each time it was most of the
        // chooser's cost. The same inputs always give the same plot, so remembering it cannot change
        // an answer; it is never hashed and never read as state. Bounded, and emptied whole when full.
        var key = (front, facing.Raw, householdId);
        if (_plotsAsked.TryGetValue(key, out PlotShape known))
        {
            return known;
        }

        if (_plotsAsked.Count >= 65536)
        {
            _plotsAsked.Clear();
        }

        // ⭐ SHAPED ONCE A FACING, THEN MOVED (D1398). The tiles are tested from the house's own centre, so a plot is the same shape
        // wherever it stands (`APlotIsTheSameShapeWhereverItStands`), and moving one is a few additions where shaping it was the
        // chooser's cost: a full village asks every painted tile at all 64 turns.
        PlotShape plot = front == AtTheOrigin
            ? ShapeThePlot(front, facing, householdId)
            : PlotFor(AtTheOrigin, facing, householdId).MovedTo(front);
        _plotsAsked[key] = plot;
        return plot;
    }

    /// <summary>Where a plot is shaped, to be moved from (D1398).</summary>
    internal static readonly GridPos AtTheOrigin = new(0, 0);

    internal PlotShape ShapeThePlot(GridPos front, Angle facing, int householdId)
    {
        Point centre = HomeAnchorOn(front, facing);
        Footprint footprint = FootprintOf(BuildingKind.Home, centre, facing);
        List<GridPos> house = footprint.CoveredTiles();
        Fixed gateEnd = Fixed.FromRatio(PlotShape.ByHash(householdId, PlotShape.SideSalt, Config.HomeYardSideQuarters), 4);
        Fixed otherEnd = Fixed.FromRatio(PlotShape.ByHash(householdId, PlotShape.OtherSideSalt, Config.HomeYardOtherSideQuarters), 4);
        Fixed back = Fixed.FromRatio(PlotShape.ByHash(householdId, PlotShape.BackSalt, Config.HomeYardBackQuarters), 4);
        bool gateOnTheLeft = PlotShape.ByHash(householdId, PlotShape.WhichSideSalt, TheTwoEnds) == 0;
        PlotShape plot = gateOnTheLeft
            ? PlotShape.Of(front, facing, centre, house, gateEnd, otherEnd, back)
            : PlotShape.Of(front, facing, centre, house, otherEnd, gateEnd, back);
        return plot with { Doorstep = FrontDoorstepOf(footprint) };
    }

    /// <summary>
    /// The tiles a house marked here today would fence (D388, `organic-housing.md §3.5`): the
    /// plot's rectangle less what the paint, the water, a building or another plot clips off — the
    /// house's own two tiles always. Fixed on the household at the marking; this is the one place
    /// the fence is decided.
    /// </summary>
    private static bool IsOneOf(IReadOnlyList<GridPos> tiles, GridPos tile)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i] == tile)
            {
                return true;
            }
        }

        return false;
    }

    internal List<GridPos> FencedTilesFor(PlotShape plot)
    {
        var fenced = new List<GridPos>(plot.Tiles.Count);
        for (int i = 0; i < plot.Tiles.Count; i++)
        {
            GridPos tile = plot.Tiles[i];
            bool house = IsOneOf(plot.House, tile);
            if (house
                || (Map.Contains(tile)
                    && Map.TerrainAt(tile) != Terrain.Water
                    && Zones.IsResidential(tile)
                    && !SomethingStandsAt(tile)
                    && !ABuildingReachesInto(tile)
                    && !BesideAWell(tile)
                    && !ABridgeKeepsYardsOff(tile)
                    && !AnotherBuildingsGround(tile) // D1355: a yard is never fenced over a field, a pasture or the woods
                    && Zones.PlotOwner(tile) == 0
                    && !Zones.IsLane(tile)))
            {
                fenced.Add(tile);
            }
        }

        return fenced;
    }

    /// <summary>
    /// ⭐ Whose yard lies on one of the eight round these tiles and not on them (D1117) — the fountain's square keeps a tile of
    /// open ground from every yard, as a yard keeps one from every well (<see cref="BesideAWell"/>), and so does a new bridge (D1391).
    /// <c>null</c> when none.
    /// </summary>
    internal string? YardBeside(List<GridPos> tiles)
    {
        var covered = new HashSet<GridPos>(tiles);
        for (int i = 0; i < tiles.Count; i++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var round = new GridPos(tiles[i].X + dx, tiles[i].Y + dy);
                    if (!covered.Contains(round) && Map.Contains(round) && WhoseYard(round) is string yard)
                    {
                        return yard;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Whether a tile is a well's or one of the eight round it — <b>a well keeps a ring of public ground</b> (Joe, D604:
    /// <i>"homes built on top of a well - that shouldnt happens"</i>; `organic-housing.md §3.5`).
    /// </summary>
    /// <remarks>
    /// The yard clip took what stood on a tile and nothing round it, so a yard laid by a well wrapped it on three sides —
    /// both wells in Joe's Year-62 village, the fence down the well's sides and under it. A handful of wells, nine
    /// `Covers` each (the fast path, D329): cheap enough for the chooser, which asks this of every candidate's yard.
    /// </remarks>
    internal bool BesideAWell(GridPos tile)
    {
        // ⭐ Read from the wells' rings, kept as a set while the wells are the ones it was laid from (D1284, measured: the house
        // chooser asked this 3.5 million times in the Phase Six golden run, a third of the whole run, nine `Covers` a well each).
        // Checked against the wells' footprints at every ask — a handful of value comparisons — so a well built, moved or gone
        // lays the rings afresh. A derived index, never hashed; `BesideAWellByScan` is the rule itself, and a test holds them equal.
        if (!TheWellsRingsAreCurrent())
        {
            LayTheWellsRings();
        }

        return _wellsRings!.Contains(tile);
    }

    private HashSet<GridPos>? _wellsRings;
    private Footprint[] _wellsRingsLaidFrom = Array.Empty<Footprint>();

    private bool TheWellsRingsAreCurrent()
    {
        if (_wellsRings is null || _wellsRingsLaidFrom.Length != Wells.Count)
        {
            return false;
        }

        for (int i = 0; i < Wells.Count; i++)
        {
            if (_wellsRingsLaidFrom[i] != Wells[i].Footprint)
            {
                return false;
            }
        }

        return true;
    }

    private void LayTheWellsRings()
    {
        _wellsRings ??= new HashSet<GridPos>();
        _wellsRings.Clear();
        _wellsRingsLaidFrom = new Footprint[Wells.Count];
        for (int i = 0; i < Wells.Count; i++)
        {
            Footprint well = Wells[i].Footprint;
            _wellsRingsLaidFrom[i] = well;

            // Every tile the well covers lies within this box round its anchor (`Footprint.Joins`'s own reach, and one more).
            GridPos anchor = well.Origin.ToTile();
            int reach = ((well.Width + well.Height + 1) / 2) + 3;
            for (int y = anchor.Y - reach; y <= anchor.Y + reach; y++)
            {
                for (int x = anchor.X - reach; x <= anchor.X + reach; x++)
                {
                    if (!well.Covers(new GridPos(x, y)))
                    {
                        continue;
                    }

                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            _wellsRings.Add(new GridPos(x - dx, y - dy));
                        }
                    }
                }
            }
        }
    }

    /// <summary><see cref="BesideAWell"/> asked of every well afresh — the rule the rings are laid from, and what the test holds them to.</summary>
    internal bool BesideAWellByScan(GridPos tile)
    {
        for (int i = 0; i < Wells.Count; i++)
        {
            Footprint well = Wells[i].Footprint;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (well.Covers(new GridPos(tile.X + dx, tile.Y + dy)))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// A house's recipe with its fence (D388): the catalogue's house, plus
    /// <see cref="SimConfig.FenceLogsPerTile"/> for every yard tile the fence encloses.
    /// </summary>
    internal BuildingRecipe HomeRecipeWithFence(int yardTiles, BuildingKind dwelling = BuildingKind.Home)
    {
        // 7H (`materials.md` call 6): at what the village can pay today — a manor's bricks are stone until a kiln is known.
        BuildingRecipe house = PricedForTheVillage(BuildingRecipe.For(dwelling, Config));
        int fence = yardTiles < 0 ? 0 : yardTiles * Config.FenceLogsPerTile;
        if (fence <= 0)
        {
            return house;
        }

        var materials = new List<MaterialCost>(house.Materials.Count + 1);
        bool merged = false;
        for (int i = 0; i < house.Materials.Count; i++)
        {
            MaterialCost cost = house.Materials[i];
            if (cost.Goods == Goods.Logs)
            {
                materials.Add(new MaterialCost(Goods.Logs, cost.Amount + fence));
                merged = true;
            }
            else
            {
                materials.Add(cost);
            }
        }

        if (!merged)
        {
            materials.Add(new MaterialCost(Goods.Logs, fence));
        }

        return new BuildingRecipe(house.WorkTicks, materials.ToArray());
    }

    /// <summary>
    /// Give a household its plot — the tiles its fence encloses — when its house is marked out or
    /// raised at the founding, and raise its fence (D386, D388; a wall since D404). The zone map's
    /// index is maintained here, in <see cref="ReleasePlotOf"/> and in the hand-me-down, and
    /// nowhere else; it restates <see cref="Household.FencedTiles"/>.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>The house's own tiles are passed</b> so the fence is not raised on them: a house tile
    /// is already impassable and is entered only by the field whose destination it is, so a wall
    /// there is a family that can never get home (`fences-as-walls.md §3.1`). The routes notice
    /// by <see cref="WallGeneration"/>, as they notice a building by the standing generation.
    /// </remarks>
    internal void ClaimPlotFor(
        int householdId, IReadOnlyList<GridPos> fenced, IReadOnlyList<GridPos> lane, IReadOnlyList<GridPos> house) =>
        Zones.ClaimPlot(householdId, fenced, lane, house);

    /// <summary>The walls on a tile's edges (D404) — <see cref="IObstacles"/>.</summary>
    /// <remarks>
    /// ⭐ <b>The standing fences, plus whatever the site-chooser is standing for a moment</b>
    /// (<see cref="DetourOfAHouseAt"/>): a candidate plot's fence is part of the trial, so the
    /// same re-pricing that already refuses a house which would wall somebody off refuses a
    /// *fence* that would — no second sweep, no second rule.
    /// </remarks>
    public byte WallsOn(GridPos tile)
    {
        // ⭐ And a deck's sides (D858): boarded and left only at its ends — the routing reads it as a fence, with no new reader.
        byte standing = (byte)(Zones.WallsOn(tile) | DeckWallsOn(tile));
        if (_trialWalls is null)
        {
            return standing;
        }

        return _trialWalls.TryGetValue(tile, out byte trial) ? (byte)(standing | trial) : standing;
    }

    /// <summary>The fence the chooser is standing for the length of one measurement (D404).</summary>
    private Dictionary<GridPos, byte>? _trialWalls;

    /// <summary>Moves when a fence goes up or comes down (D404) — <see cref="IObstacles"/>.</summary>
    public int WallGeneration => Zones.WallGeneration;

    internal void ReleasePlotOf(int householdId) => Zones.ReleasePlot(householdId);
}

using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Whether a building already occupies this tile.
    /// </summary>
    /// <remarks>
    /// Without this, two buildings whose offsets both landed in the river nudged to the
    /// same dry tile and stood on top of each other — and a granary drawn underneath a
    /// warehouse is a granary nobody can see, which makes "why is nobody fetching food?"
    /// unanswerable by looking.
    /// </remarks>
    /// <summary>
    /// ⭐⭐ Does any standing building share ground with this shape? — <b>the collision question</b>
    /// (D331).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The same five collections <see cref="SomethingStandsAt"/> walks, in the same order</b>, so
    /// the two cannot disagree about which building they mean — the rule D326 paid for twice. What
    /// differs is the question: this one asks whether two rectangles share space, where that one
    /// asks whether a building is filed under a tile.
    /// </para>
    /// <para>
    /// ⚠️ <b>Cheaper than what it replaces, not dearer</b>, which matters because the ghost calls
    /// <c>CanBuildAt</c> on every motion event. The old path ran <see cref="SomethingStandsAt"/>
    /// <em>once per covered tile</em>, and each of those walks five collections doing a rotation
    /// per building; this walks them once.
    /// </para>
    /// </remarks>
    internal bool SomethingOverlaps(Footprint shape, Footprint? except = null)
    {
        // ⭐ `except` is a moving building's own footprint (D947): the one shape a move may cover.
        bool Hits(Footprint standing) => standing != except && standing.Overlaps(shape);

        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is Footprint home && Hits(home))
            {
                return true;
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            // A bridge's site is not a shape on the ground (see `StandingShapes`); its ends refuse a
            // building through `SomethingStandsAt`.
            if (!IsABridgeSite(Workplaces[i]) && !StandsOnABuilding(Workplaces[i]) && !IsAPavingSite(Workplaces[i])
                && Hits(Workplaces[i].Footprint))
            {
                return true;
            }
        }

        for (int i = 0; i < Libraries.Count; i++)
        {
            if (Hits(Libraries[i].Footprint))
            {
                return true;
            }
        }

        if (TownHall is not null && Hits(TownHall.Footprint))
        {
            return true;
        }

        for (int i = 0; i < Wells.Count; i++)
        {
            if (Hits(Wells[i].Footprint))
            {
                return true;
            }
        }

        for (int i = 0; i < Monuments.Count; i++)
        {
            if (Hits(Monuments[i].Footprint))
            {
                return true;
            }
        }

        for (int i = 0; i < Pens.Count; i++)
        {
            if (Hits(Pens[i].Footprint))
            {
                return true;
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (Hits(StoreBuildings[i].Footprint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐⭐ Which building is DRAWN under this exact point, if any — <b>answered as the
    /// tile every other finder is keyed on</b> (D338).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: *"i should be able to click anywhere on the building to select it, but
    /// there are areas of a building in which clicking selects a non-building tile even though part
    /// of the building looks like it is in that spot."*</b> The click was quantised to a tile before
    /// anything was asked about buildings, so a rotated building's overhang — ground it is
    /// drawn over but whose centre it does not stand on (D319) — was unclickable.
    /// </para>
    /// <para>
    /// ⭐ <b>It returns the ANCHOR TILE, which is what makes this a two-line change at the call
    /// site.</b> <see cref="Footprint.Covers(GridPos)"/> is guaranteed true of a building's own
    /// anchor (D331), so every one of the dozen tile-keyed finders resolves the answer without
    /// knowing this method exists. **<c>BuildingClicked</c> stays an <c>Action&lt;GridPos&gt;</c>
    /// and the shell is untouched.**
    /// </para>
    /// <para>
    /// ⛔ <b>THE VIEW FALLS BACK TO THE ROUNDED TILE WHEN THIS ANSWERS NOTHING, AND THAT IS THE
    /// WHOLE SAFETY OF IT.</b> A true-rectangle test on its own would **lose D331's anchor
    /// forgiveness** — a small building turned 45° between tile centres is drawn away from
    /// the middle of its own anchor tile, and clicking that middle would stop selecting it. With the
    /// fallback the change can only ever *add* a hit.
    /// </para>
    /// <para>
    /// ⚠️ <b>The same five collections <see cref="SomethingOverlaps"/> walks, in the same
    /// order</b> — the third list of the five in this file, and the comment on
    /// <see cref="SomethingStandsAt"/> is a warning about exactly that: *"a new kind of building is
    /// a new line here or it can be built on top of."* **<c>EveryKindOfBuildingCanBeClickedOn</c>
    /// poses one of each and is what stops the three lists drifting apart.**
    /// </para>
    /// </remarks>
    public GridPos? WhatStandsUnder(Point at)
    {
        foreach ((Footprint shape, GridPos anchor) in StandingShapes())
        {
            if (shape.Covers(at))
            {
                return anchor;
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ The building a click on <b>no</b> building's drawing means, when the tile it rounds to is a building's: <b>the one
    /// drawn nearest the click</b>, not the one that owns the tile (D1022). Null on bare ground, so a bare tile is still a bare
    /// tile.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: <i>"i couldn't demolish the well by the smithy - it chose the smithy when i clicked on the well."</i></b>
    /// The smithy stood free-placed at (−3.64, 5.33), turned 92°, owning tiles (−4, 4) and (−4, 5) by D319's centre rule —
    /// whose ground runs to x = −3.0 — while its rectangle ends at −3.14 and its painting, at 0.8 of that, at −3.24. The well
    /// sat on (−3, 4), painted at 0.7, its left edge at −2.85. <b>A click in the gap between the two paintings was on neither
    /// rectangle, so the view rounded it to a tile, and the tile was the smithy's</b> — a building drawn further from the
    /// click than the well was. Measured on his own save (hollowmere-honey-harrow-82): the smithy's demolition order he never
    /// meant, and well 3 still standing.
    /// </para>
    /// <para>
    /// ⛔ <b>Only when the rounded tile is a building's</b> (<see cref="Footprint.Covers(GridPos)"/>, D331's forgiveness
    /// included). A click on bare ground beside a house still asks about the ground, as it always has; this only changes
    /// <i>which</i> building a click on a building's tile means. A building more than a tile from the click is never chosen.
    /// The first of equals wins, in <see cref="StandingShapes"/>' order — the order every other finder keeps.
    /// </para>
    /// </remarks>
    public GridPos? WhatStandsNearest(Point at, GridPos rounded)
    {
        bool onABuilding = false;
        GridPos? nearest = null;
        Fixed best = Fixed.One;
        foreach ((Footprint shape, GridPos anchor) in StandingShapes())
        {
            onABuilding |= shape.Covers(rounded);
            Fixed gap = shape.GapSquared(at);
            if (gap < best || (nearest is null && gap <= best))
            {
                best = gap;
                nearest = anchor;
            }
        }

        return onABuilding ? nearest : null;
    }

    /// <summary>
    /// ⭐ The shape of whatever stands on a tile — <b>so the view can outline the building
    /// rather than the tile</b> (D341).
    /// </summary>
    /// <remarks>
    /// <b>Joe, from play: *"clicking a rotated building selects it as expected, but it looks off
    /// visually, because the building's square is outlined, which doesn't align with the building
    /// itself."*</b> The selection highlight drew a one-tile square at the tile's centre, which is
    /// right for bare ground and wrong for anything turned or bigger than a tile or standing
    /// between four of them. ⚠️ Asked with <see cref="Footprint.Covers(GridPos)"/>, so it
    /// agrees with the finder that produced the selection — <b>including D331's anchor
    /// forgiveness</b>, which a rectangle test alone would not.
    /// </remarks>
    public Footprint? FootprintOn(GridPos tile)
    {
        foreach ((Footprint shape, GridPos _) in StandingShapes())
        {
            if (shape.Covers(tile))
            {
                return shape;
            }
        }

        return null;
    }

    // ---------------------------------------------------------------
    //  The occupancy index — what stands where, kept on a counter (D383)
    // ---------------------------------------------------------------

    /// <summary>
    /// Bumped every time a footprint appears, moves or goes — the cost field forgets its flow
    /// fields on it and the index below rebuilds on it (D383).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Call <see cref="StandingChanged"/> at every mutation, and the guard
    /// <c>TheOccupancyIndexAgreesWithTheShapes</c> is what catches the one you forgot.</b> A
    /// missed bump is a stale index: villagers walking through a new store, or round a ghost.
    /// Not hashed — bookkeeping about a cache, the `TerrainGeneration` shape.
    /// </remarks>
    public int StandingGeneration { get; private set; }

    int IObstacles.Generation => StandingGeneration;

    internal void StandingChanged() => StandingGeneration++;

    /// <summary>
    /// ⭐ <see cref="StandingGeneration"/> less the site chooser's trial houses (D622) — moves only when something really
    /// stands, moves or goes.
    /// </summary>
    /// <remarks>
    /// <see cref="DetourOfAHouseAt"/> stands a trial house and takes it down again for every plot it prices, and both
    /// bump the standing counter, as they must: the cost field has to forget flow fields priced round the trial. The
    /// world after a trial is the world before it, so an index that is only asked between trials keys on this instead
    /// and is not thrown away twice a candidate — the doors were, and a subset of the suite went from minutes to twenty
    /// (D622, Joe's rule). Not hashed: bookkeeping about a cache.
    /// </remarks>
    public int SettledStandingGeneration => StandingGeneration - _trialBumps;

    /// <summary>
    /// Whether a building stands on this tile — read off the index, not off every building.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>This is the incrementally kept tile → building index CLAUDE.md said the occupancy
    /// scans would want "the day the suite's clock says so."</b> Six scans did
    /// `Footprint.Covers` over every building per ask; the cost field's sweep would ask ten
    /// thousand times a field. Rebuilt from <see cref="StandingShapes"/> when
    /// <see cref="StandingGeneration"/> moves — a few dozen footprints, a few hundred tiles.
    /// </remarks>
    public bool StandsOn(GridPos tile)
    {
        RebuildTheStandingIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && _standing![index];
    }

    /// <summary>
    /// ⭐ Whether a standing building stands on this tile or its drawn rectangle reaches into it (D1163, Joe's Willowdale note 3) —
    /// what a yard keeps off, so no fence is drawn under a wall. A rectangle reaching into a tile it does not stand on stands on one
    /// of the eight round it, so those eight owners' shapes are asked and nothing else: no index of its own, nothing rebuilt.
    /// </summary>
    internal bool ABuildingReachesInto(GridPos tile)
    {
        if (StandsOn(tile))
        {
            return true;
        }

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int index = IndexOfTile(new GridPos(tile.X + dx, tile.Y + dy));
                if (index >= 0 && _standing![index] && _standingShapes[_standingOwner![index]].ReachesInto(tile))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The tiles of the building standing on this one — empty when nothing does.</summary>
    public IReadOnlyList<GridPos> FootprintCovering(GridPos tile)
    {
        RebuildTheStandingIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && _standing![index] ? _standingFootprints[_standingOwner![index]] : System.Array.Empty<GridPos>();
    }

    private int IndexOfTile(GridPos tile)
    {
        int x = tile.X - Map.MinX;
        int y = tile.Y - Map.MinY;
        return x < 0 || x >= Map.Width || y < 0 || y >= Map.Height ? -1 : (y * Map.Width) + x;
    }

    private void RebuildTheStandingIndexIfStale()
    {
        if (_standingBuiltAt == StandingGeneration && _standing is not null)
        {
            return;
        }

        int tiles = Map.Width * Map.Height;
        _standing ??= new bool[tiles];
        _standingOwner ??= new int[tiles];
        _plaza ??= new bool[tiles];
        System.Array.Clear(_standing);
        System.Array.Clear(_plaza);
        _standingFootprints.Clear();
        _standingShapes.Clear();

        foreach ((Footprint shape, GridPos _) in StandingShapes())
        {
            List<GridPos> covered = shape.CoveredTiles();
            int owner = _standingFootprints.Count;
            _standingFootprints.Add(covered.ToArray());
            _standingShapes.Add(shape);
            for (int i = 0; i < covered.Count; i++)
            {
                int index = IndexOfTile(covered[i]);
                if (index >= 0)
                {
                    _standing[index] = true;
                    _standingOwner[index] = owner;
                }
            }
        }

        // ⭐ A WELL'S WALKABLE RING IS NOT AN OBSTACLE (D1116; Joe, from play: *"they should gather around it"*). Its whole
        // footprint was filed above, as every building's is; its ring comes off again here — free to walk and to stand on — and
        // its basin is the shape its own field opens. Nothing may be built on the ring (`OnAWellsRing`, asked with the bridge's
        // ends in `SomethingStandsAt`); `SomethingOverlaps` asks the whole footprint, so no building's rectangle reaches it.
        for (int w = 0; w < Wells.Count; w++)
        {
            if (Wells[w].Border <= 0)
            {
                continue;
            }

            List<GridPos> basin = Wells[w].Basin.CoveredTiles();
            List<GridPos> whole = Wells[w].Footprint.CoveredTiles();
            int basinOwner = -1;
            for (int i = 0; i < basin.Count; i++)
            {
                int index = IndexOfTile(basin[i]);
                if (index >= 0 && _standing[index])
                {
                    basinOwner = _standingOwner[index];
                    break;
                }
            }

            for (int i = 0; i < whole.Count; i++)
            {
                int index = IndexOfTile(whole[i]);
                if (index >= 0 && !basin.Contains(whole[i]) && _standing[index] && _standingOwner[index] == basinOwner)
                {
                    _standing[index] = false;
                    _plaza[index] = true;
                }
            }

            if (basinOwner >= 0)
            {
                _standingFootprints[basinOwner] = basin.ToArray();
            }
        }

        _standingBuiltAt = StandingGeneration;
    }

    /// <summary>
    /// ⭐ Whether this tile is a well's walkable ring (D1116) — the fountain's paved square: walked and stood on like open ground,
    /// built, sited and placed on by nothing.
    /// </summary>
    public bool OnAWellsRing(GridPos tile)
    {
        RebuildTheStandingIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && _plaza![index];
    }

    /// <summary>
    /// Everything standing, its shape and the tile it is filed under, in <see cref="WhatStandsUnder"/>'s order (D1313) — for a
    /// caller with thousands of points to ask, which would walk every building once a point.
    /// </summary>
    public IReadOnlyList<(Footprint Shape, GridPos Anchor)> EverythingStanding() => new List<(Footprint, GridPos)>(StandingShapes());

    /// <summary>
    /// ⛔⛔ Every standing building's rectangle and the tile it is filed under —
    /// <b>ONE list, because this file had grown three</b> (D341).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b><see cref="SomethingStandsAt"/>'s comment has been a standing warning about exactly this
    /// for two slices:</b> *"a new kind of building is a new line here or it can be built on top
    /// of."* By D339 the five collections were being walked by <see cref="SomethingStandsAt"/>,
    /// <see cref="SomethingOverlaps"/>, <see cref="WhatStandsUnder"/> and
    /// <see cref="WhatStandsAt"/> — **four chances to forget a kind, and D326 has already paid
    /// for that mistake once.** Adding a fifth for the selection outline was not on.
    /// </para>
    /// <para>
    /// ⚠️ <b>It does NOT absorb <see cref="SomethingOverlaps"/>, deliberately.</b> That
    /// one runs inside <c>CanBuildAt</c>, which the ghost calls on every motion event and the suite
    /// calls in loops — *the path whose horizon D329 watched go from 4m55s to 9m.* An iterator
    /// there is a change with a measurement attached, and this slice is not the place for it.
    /// **<c>EveryKindOfBuildingCanBeClickedOn</c> guards them against each other in the meantime.**
    /// </para>
    /// <para>
    /// ⚠️ <b>The order is <see cref="SomethingOverlaps"/>'s order</b>, so the two cannot
    /// disagree about which building they mean when two overlap.
    /// </para>
    /// </remarks>
    private IEnumerable<(Footprint Shape, GridPos Anchor)> StandingShapes()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is Footprint home)
            {
                yield return (home, home.Origin.ToTile());
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            // ⛔ A BRIDGE'S SITE STANDS ON THE BANK IT IS BUILT FROM, AND MUST NOT CLOSE IT (D546): the
            // near abutment stays walkable while it is raised, and while a wooden deck is rebuilt in stone.
            // ⭐ Nor a repair's site (D555): it stands on the building it mends, which is the obstacle already. Listed
            // too, it took over the tiles' owner in the index, and the opener then opened the site's shape instead of
            // the building's — a granary under repair was unreachable to everyone fetching food from it (found by
            // `TheMarketKeepsLardersFromRunningDry`: a 15-tick dry spell against a round trip of -2).
            // ⭐ Nor a stretch of road (W9): it lies along the path it paves, which stays open while it is laid.
            if (IsABridgeSite(Workplaces[i]) || StandsOnABuilding(Workplaces[i]) || IsAPavingSite(Workplaces[i]))
            {
                continue;
            }

            Footprint shape = Workplaces[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        for (int i = 0; i < Libraries.Count; i++)
        {
            Footprint shape = Libraries[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        if (TownHall is not null)
        {
            yield return (TownHall.Footprint, TownHall.Footprint.Origin.ToTile());
        }

        for (int i = 0; i < Wells.Count; i++)
        {
            Footprint shape = Wells[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        for (int i = 0; i < Monuments.Count; i++)
        {
            Footprint shape = Monuments[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        for (int i = 0; i < Pens.Count; i++)
        {
            Footprint shape = Pens[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            Footprint shape = StoreBuildings[i].Footprint;
            yield return (shape, shape.Origin.ToTile());
        }

        if (_trialHome is Footprint trial)
        {
            yield return (trial, trial.Origin.ToTile());
        }
    }

    /// <summary>
    /// The free ground the village reaches today, by map-order index — swept once per standing and wall generation and
    /// shared by the wall-off check and the doors (D621).
    /// </summary>
    private bool[] FreeGroundToday()
    {
        RebuildTheStandingIndexIfStale();
        if (_freeGroundToday is null
            || _freeGroundTodayGeneration != StandingGeneration
            || _freeGroundTodayWalls != Zones.WallGeneration)
        {
            _freeGroundToday = SweepTheFreeGround(System.Array.Empty<GridPos>(), null);
            _freeGroundTodayPieces = null;
            _freeGroundTodayGeneration = StandingGeneration;
            _freeGroundTodayWalls = Zones.WallGeneration;
        }

        return _freeGroundToday;
    }
}

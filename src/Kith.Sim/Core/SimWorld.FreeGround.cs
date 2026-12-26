using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// What a building here would cut off from the village — a name, or null if nothing (D383).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two breadth-first sweeps of the free ground from the founding site — as it is (cached per
    /// standing and wall generation) and with this footprint closed as well. The founding site,
    /// every standing shape, and the new one must keep a reached free tile beside them; what had
    /// none before is not this proposal's doing. ~10,000 tiles a sweep, at a click, a site search
    /// or a hut's founding — and last in <c>CanBuildAt</c>, after every cheaper refusal.
    /// </para>
    /// <para>
    /// ⚠️ Reachability is asked of the FOUNDING SITE, as `EveryVillageCanReachItsOwnBuildings`
    /// asks it (D111): the village is where it landed, and a building that only the far bank
    /// can reach is walled off however much bank there is.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>AND THE SWEEP READS THE FENCES</b> (D404, `fences-as-walls.md §3.3`). A fence is a
    /// wall in the cost field, and a sweep that walked through one judged a hut on the lane tile
    /// outside a gate harmless — the yard behind it was "reached" across its own fence. Both
    /// sweeps refuse a step across a wall, and a shape counts as reached only from a side with no
    /// wall on it. <paramref name="fence"/> is a house's own fence, stood for this question only
    /// (<see cref="TrialFence"/>): the site-chooser asks it of every plot, so a plot whose fence
    /// would shut a neighbour in is refused before anybody sees it — and says so in those words.
    /// </para>
    /// </remarks>
    // ⭐ `except` is a moving building's own footprint (D947): it is leaving, so being shut in is not its trouble, and nor
    // is its own door. ⚠️ Its old ground stays closed in both sweeps — the cautious reading, since it stands there until
    // the builders finish.
    internal string? WhatThisWouldWallOff(Footprint proposed, IReadOnlyDictionary<GridPos, byte>? fence = null, Footprint? except = null)
    {
        List<GridPos> covered = proposed.CoveredTiles();
        return WhatWouldBeWalledOff(covered, fence, covered, except);
    }

    /// <summary>
    /// The same question for a fence alone (D598, a pasture's): nothing stands where it goes, and its gate's outside tile
    /// must still be reached.
    /// </summary>
    internal string? WhatAFenceWouldWallOff(IReadOnlyDictionary<GridPos, byte> fence, GridPos gateFront) =>
        WhatWouldBeWalledOff(new List<GridPos>(), fence, new List<GridPos> { gateFront });

    private string? WhatWouldBeWalledOff(List<GridPos> proposedTiles, IReadOnlyDictionary<GridPos, byte>? fence, List<GridPos> mustStayReached, Footprint? except = null)
    {
        // ⚠️ AGAINST TODAY, NOT AGAINST PERFECTION. A shape nothing reaches today — a hut the
        // generator put across the water (seed 42's forager's hut) — is not something this
        // proposal walls off, and refusing every building in the valley on its account is how
        // the founding stopped founding. Two sweeps: the free ground as it is, and as it would be.
        bool[] before = FreeGroundToday();
        bool[] after = TheFreeGroundAfter(before, proposedTiles, fence);

        // First, the village can still leave where it landed: the founding site keeps a reached
        // free tile beside it. Seed 11's founding is a one-tile spit with one land neighbour, and
        // the builder's hut, walked off its watery offset, sealed it — nothing could be founded
        // past that. Asked before the shapes, so a one-exit spit is told that, not the name of
        // whichever house happens to be first in the list.
        GridPos[] founding = { Map.FoundingSite };
        if (HasAReachedNeighbour(before, founding, null) && !HasAReachedNeighbour(after, founding, fence))
        {
            return "That would wall off the founding site — the village could not leave it.";
        }

        for (int i = 0; i < _standingFootprints.Count; i++)
        {
            if (except is Footprint leaving && leaving.Covers(_standingFootprints[i][0]))
            {
                continue;
            }

            if (HasAReachedNeighbour(before, _standingFootprints[i], null)
                && !HasAReachedNeighbour(after, _standingFootprints[i], fence))
            {
                // A house shut in by somebody's new fence is a family that cannot get home, and
                // the sentence says it that way (§3.3).
                if (fence is not null && HouseholdAt(_standingFootprints[i][0]) is Household shutIn)
                {
                    return $"{FencesSomebodyIn} {FamilyWords.TheFamily(shutIn.Name)} — nobody could reach their door.";
                }

                return $"That would wall off {NameOfWhatStandsAt(_standingFootprints[i][0])} — nobody could reach it.";
            }
        }

        // ⭐ AND NO DOOR IN USE IS SHUT (D622, `doors.md §4.5`): not covered, not fenced across, not left in a pocket —
        // though another side of the building would still be open. After the walled-off check, whose sentence is the
        // stronger truth when both hold.
        if (WhatDoorThisWouldShut(after, proposedTiles, fence, except) is string shutsADoor)
        {
            return shutsADoor;
        }

        if (!HasAReachedNeighbour(after, mustStayReached, fence))
        {
            return "Nobody could reach that spot — it is walled in.";
        }

        return null;
    }

    /// <summary>
    /// ⭐⭐ The free ground as it would be with this proposal closed — asked locally first, and swept
    /// across the whole valley only when the local answer cannot be trusted (D404).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>Joe's year-109 village read a 237.6 ms tick</b>, and it was the site-chooser: one sweep
    /// of the valley (~10,000 tiles) for every candidate plot, so a big painted neighbourhood paid
    /// hundreds of sweeps for one house — 147 ms on main over 441 painted tiles, 211 ms once the
    /// fences made the question per facing. *Nothing derivable incrementally may be rebuilt per
    /// candidate* is Joe's rule in another coat.
    /// </para>
    /// <para>
    /// ⭐ <b>The local answer, and why it is exact.</b> Closing the proposal can only cut a walk that
    /// went through it — through a closed tile or across a new wall. Every such walk enters and
    /// leaves the changed ground from a <em>boundary</em> tile: free, reached today, beside a closed
    /// tile or on a new wall. If all the boundary tiles still reach one another inside a small box
    /// round the proposal, every cut walk can be re-routed round it, so everything reached today is
    /// reached after — and the free ground after is today's, less the closed tiles. Only when the
    /// box cannot join them (or the proposal is near where the sweep starts) is the valley swept.
    /// <c>TheQuickWallOffAnswerIsTheSweepsAnswer</c> holds the two to the same answer.
    /// </para>
    /// </remarks>
    private bool[] TheFreeGroundAfter(bool[] before, List<GridPos> proposedTiles, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        if (AlwaysSweepTheWholeValley)
        {
            return TheVillagesPiece(before, SweepTheFreeGround(proposedTiles, fence), proposedTiles, fence);
        }

        var closed = new HashSet<int>();
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        void Grow(GridPos t)
        {
            minX = Math.Min(minX, t.X);
            minY = Math.Min(minY, t.Y);
            maxX = Math.Max(maxX, t.X);
            maxY = Math.Max(maxY, t.Y);
        }

        for (int i = 0; i < proposedTiles.Count; i++)
        {
            int index = IndexOfTile(proposedTiles[i]);
            if (index >= 0)
            {
                closed.Add(index);
            }

            Grow(proposedTiles[i]);
        }

        if (fence is not null)
        {
            foreach (GridPos t in fence.Keys)
            {
                Grow(t);
            }
        }

        const int Margin = 2;
        minX -= Margin;
        minY -= Margin;
        maxX += Margin;
        maxY += Margin;

        // Where the sweep starts is special (it seeds from the site and beside it, walls or not
        // at the seeding): near it, the whole sweep answers.
        GridPos site = Map.FoundingSite;
        if (site.X >= minX - 1 && site.X <= maxX + 1 && site.Y >= minY - 1 && site.Y <= maxY + 1)
        {
            return TheVillagesPiece(before, SweepTheFreeGround(proposedTiles, fence), proposedTiles, fence);
        }

        // The boundary: reached today, not closed, and beside a closed tile or on a new wall.
        var boundary = new List<GridPos>();
        void Consider(GridPos t)
        {
            int index = IndexOfTile(t);
            if (index >= 0 && before[index] && !closed.Contains(index) && !boundary.Contains(t))
            {
                boundary.Add(t);
            }
        }

        for (int i = 0; i < proposedTiles.Count; i++)
        {
            GridPos t = proposedTiles[i];
            Consider(new GridPos(t.X, t.Y - 1));
            Consider(new GridPos(t.X + 1, t.Y));
            Consider(new GridPos(t.X, t.Y + 1));
            Consider(new GridPos(t.X - 1, t.Y));
        }

        if (fence is not null)
        {
            foreach (GridPos t in fence.Keys)
            {
                Consider(t);
            }
        }

        if (boundary.Count > 1)
        {
            // Walk the after-ground inside the box from the first boundary tile.
            var seen = new HashSet<GridPos> { boundary[0] };
            var queue = new Queue<GridPos>();
            queue.Enqueue(boundary[0]);
            while (queue.Count > 0)
            {
                GridPos at = queue.Dequeue();
                byte walls = WallsForTheSweep(at, fence);
                Step(at, 0, -1, 1, walls);
                Step(at, 1, 0, 2, walls);
                Step(at, 0, 1, 4, walls);
                Step(at, -1, 0, 8, walls);
            }

            for (int i = 1; i < boundary.Count; i++)
            {
                if (!seen.Contains(boundary[i]))
                {
                    return TheVillagesPiece(before, SweepTheFreeGround(proposedTiles, fence), proposedTiles, fence);
                }
            }

            void Step(GridPos from, int dx, int dy, byte bit, byte walls)
            {
                if ((walls & bit) != 0)
                {
                    return;
                }

                var next = new GridPos(from.X + dx, from.Y + dy);
                if (next.X < minX || next.X > maxX || next.Y < minY || next.Y > maxY || seen.Contains(next))
                {
                    return;
                }

                int index = IndexOfTile(next);
                if (index < 0 || closed.Contains(index) || _standing![index]
                    || !IsWalkable(next))
                {
                    return;
                }

                seen.Add(next);
                queue.Enqueue(next);
            }
        }

        var after = (bool[])before.Clone();
        foreach (int index in closed)
        {
            after[index] = false;
        }

        return after;
    }

    /// <summary>
    /// Always sweep the whole valley in <see cref="TheFreeGroundAfter"/> — for the guard that holds
    /// the local answer to the sweep's, never for play.
    /// </summary>
    internal bool AlwaysSweepTheWholeValley { get; set; }

    /// <summary>
    /// How §3.3's sentence begins — one copy, so the chooser can count a plot refused for its
    /// fence apart from one cut off by its house (D404).
    /// </summary>
    internal const string FencesSomebodyIn = "That would fence in";

    /// <summary>
    /// A house's fence as wall bits, for the length of one question (D404) — the plot's own fence
    /// by <see cref="ZoneMap.FenceEdges"/>, the one rule the real fence goes up by.
    /// </summary>
    /// <remarks>
    /// Two consumers: the chooser's wall-off question (<see cref="WhatThisWouldWallOff"/>) and its
    /// detour trial (<see cref="DetourOfAHouseAt"/>). Built per candidate, never kept.
    /// </remarks>
    /// <summary>
    /// ⭐ Whether a plot's yard would have a gate that works (D404): one onto ground somebody can
    /// stand on, with every yard tile reachable from it inside the fence — or no yard at all.
    /// </summary>
    /// <remarks>
    /// ⛔ Found by <c>AGateIsTheOneWayIn</c> on its first two runs. The fixture's founding put the
    /// Thatchers' gate on a lane tile a founding building already stood on; moved, the Fletchers'
    /// yard lost the only tile that touched the lane to a building's clip and had no gate at all;
    /// and a yard the clip cuts in two has a half no gate reaches. The chooser asks this of every
    /// facing it keeps, beside the paint and the neighbours — a facing whose yard cannot be got
    /// into does not fit.
    /// </remarks>
    internal bool GateOpensAt(GridPos front, Angle facing, int householdId) => GateOpensAt(front, facing, householdId, out _);

    /// <summary>The same question, and ⭐ the yard the fence would hold, house tiles left out — what the chooser asks a smallest yard of (D1398).</summary>
    internal bool GateOpensAt(GridPos front, Angle facing, int householdId, out int yardTiles)
    {
        PlotShape plot = PlotFor(front, facing, householdId);
        List<GridPos> fenced = FencedTilesFor(plot);
        var yard = new HashSet<GridPos>(fenced);
        for (int h = 0; h < plot.House.Count; h++)
        {
            yard.Remove(plot.House[h]);
        }

        yardTiles = yard.Count;
        if (yard.Count == 0)
        {
            return true;
        }

        ZoneMap.FenceEdges(fenced, plot.Lane, plot.House, out (GridPos Yard, GridPos Lane)? gate);
        if (gate is not (GridPos inside, GridPos lane)
            || !Map.Contains(lane) || !TerrainRules.IsPassable(Map.TerrainAt(lane)) || SomethingStandsAt(lane))
        {
            return false;
        }

        // Every yard tile reached from the gate's, inside the fence.
        var reached = new HashSet<GridPos> { inside };
        var queue = new Queue<GridPos>();
        queue.Enqueue(inside);
        while (queue.Count > 0)
        {
            GridPos at = queue.Dequeue();
            foreach (GridPos next in new[]
            {
                new GridPos(at.X, at.Y - 1), new GridPos(at.X + 1, at.Y),
                new GridPos(at.X, at.Y + 1), new GridPos(at.X - 1, at.Y),
            })
            {
                if (yard.Contains(next) && reached.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return reached.Count == yard.Count;
    }

    internal Dictionary<GridPos, byte> TrialFence(GridPos front, Angle facing, int householdId)
    {
        PlotShape trial = PlotFor(front, facing, householdId);
        List<(GridPos From, GridPos To)> edges = ZoneMap.FenceEdges(FencedTilesFor(trial), trial.Lane, trial.House, out _);
        var walls = new Dictionary<GridPos, byte>(edges.Count * 2);
        for (int e = 0; e < edges.Count; e++)
        {
            (GridPos from, GridPos to) = edges[e];
            walls[from] = (byte)(walls.GetValueOrDefault(from) | ZoneMap.EdgeBit(to.X - from.X, to.Y - from.Y));
            walls[to] = (byte)(walls.GetValueOrDefault(to) | ZoneMap.EdgeBit(from.X - to.X, from.Y - to.Y));
        }

        return walls;
    }

    /// <summary>The walls on a tile for a sweep: the standing fences, and a proposed one if any.</summary>
    private byte WallsForTheSweep(GridPos tile, IReadOnlyDictionary<GridPos, byte>? fence) =>
        fence is not null && fence.TryGetValue(tile, out byte proposed)
            ? (byte)(Zones.WallsOn(tile) | proposed)
            : Zones.WallsOn(tile);

    /// <summary>
    /// The free ground reachable from the founding site — passable terrain with nothing standing
    /// on it and none of <paramref name="alsoClosed"/>, and no step across a wall — as a bitmap
    /// over the map (D383; walls D404).
    /// </summary>
    private bool[] SweepTheFreeGround(IReadOnlyList<GridPos> alsoClosed, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        int width = Map.Width;
        int height = Map.Height;
        int tiles = width * height;
        var closed = new bool[tiles];
        for (int i = 0; i < alsoClosed.Count; i++)
        {
            int index = IndexOfTile(alsoClosed[i]);
            if (index >= 0)
            {
                closed[index] = true;
            }
        }

        var reached = new bool[tiles];
        var queue = new int[tiles];
        int head = 0;
        int tail = 0;

        // Seeded with the founding site, the tiles beside it, and the tiles beside whatever
        // stands on it (the cart, a home). ⚠️ The site's own neighbours are seeded even when
        // the site is free: a proposal ON a free founding site closes the only seed otherwise,
        // and an empty sweep says everything is walled off.
        GridPos site = Map.FoundingSite;
        Seed(site);
        SeedBeside(site);
        IReadOnlyList<GridPos> underTheFounding = FootprintCovering(site);
        for (int i = 0; i < underTheFounding.Count; i++)
        {
            SeedBeside(underTheFounding[i]);
        }

        // ⭐ A step across a wall is not taken (D404) — N 1, E 2, S 4, W 8, read on the tile
        // being left, which `ZoneMap.Wall` keeps equal to the bit on the tile being entered.
        while (head < tail)
        {
            int at = queue[head++];
            int x = at % width;
            int y = at / width;
            byte walls = WallsForTheSweep(new GridPos(x + Map.MinX, y + Map.MinY), fence);
            if (x + 1 < width && (walls & 2) == 0) { Visit(at + 1); }
            if (x > 0 && (walls & 8) == 0) { Visit(at - 1); }
            if (y + 1 < height && (walls & 4) == 0) { Visit(at + width); }
            if (y > 0 && (walls & 1) == 0) { Visit(at - width); }
        }

        return reached;

        void SeedBeside(GridPos tile)
        {
            byte walls = WallsForTheSweep(tile, fence);
            if ((walls & 2) == 0) { Seed(new GridPos(tile.X + 1, tile.Y)); }
            if ((walls & 8) == 0) { Seed(new GridPos(tile.X - 1, tile.Y)); }
            if ((walls & 4) == 0) { Seed(new GridPos(tile.X, tile.Y + 1)); }
            if ((walls & 1) == 0) { Seed(new GridPos(tile.X, tile.Y - 1)); }
        }

        void Seed(GridPos tile)
        {
            int index = IndexOfTile(tile);
            if (index >= 0)
            {
                Visit(index);
            }
        }

        void Visit(int index)
        {
            if (reached[index] || closed[index] || _standing![index]
                || !IsWalkable(new GridPos((index % width) + Map.MinX, (index / width) + Map.MinY)))
            {
                return;
            }

            reached[index] = true;
            queue[tail++] = index;
        }
    }

    /// <summary>
    /// ⛔⛔ The free ground after a proposal, kept to the village's piece of it (D614) — where the proposal splits one piece of
    /// today's ground in two, the piece most of what stands touches is the village, and the rest is walled off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Established seed 18 froze for this.</b> <see cref="SweepTheFreeGround"/> starts beside the founding site — the
    /// site's own neighbours even when the site is free, and the tiles beside whatever stands on it. So a proposal ON the site,
    /// or beside what stands there, can close the only way into a pocket one of those seeds sits in, and the sweep starts
    /// inside the pocket: everything in it is "reached". In Spring, Year 29 a house went up on the free founding site and
    /// filled the two-tile gap that was the only way into twelve tiles of ground walled by the warehouse, the granary, two
    /// houses, the market, the builder's hut and three yards' fences — woodcutter's hut 1 touching nothing else. The sweep
    /// seeded beside the site on both sides of the new house and called the hut fine. Nobody reached it again: it fell in, its repair site was never served
    /// (<see cref="NextToBuild"/> skips what it cannot reach), and all 41 villagers froze in Year 43.
    /// </para>
    /// <para>
    /// ⭐ <b>The rule is the invariant, not a better seed:</b> ground that is one piece today must not become two that both hold
    /// something. Each piece of the after-ground lies inside one piece of today's (a proposal only closes ground), so per piece
    /// of today's the after-piece touched by the most shapes — what stands, the proposal itself and the founding site — is
    /// kept, ties to the first found, and the rest dropped. A shape left touching only a dropped piece is then walled off by
    /// the ordinary test, and named. Ground already in pieces today (a hut the generator put across the water) stays in them:
    /// <i>against today, not against perfection</i>.
    /// </para>
    /// <para>
    /// Only the full sweeps come through here: the quick local answer has already shown the proposal cuts nothing.
    /// </para>
    /// </remarks>
    private bool[] TheVillagesPiece(bool[] before, bool[] after, IReadOnlyList<GridPos> proposedTiles, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        int[] afterPieces = PiecesOf(after, fence, out int count);
        if (count <= 1)
        {
            return after;
        }

        int[] beforePieces;
        if (ReferenceEquals(before, _freeGroundToday))
        {
            _freeGroundTodayPieces ??= PiecesOf(before, null, out _);
            beforePieces = _freeGroundTodayPieces;
        }
        else
        {
            beforePieces = PiecesOf(before, null, out _);
        }

        // How many shapes touch each after-piece, across an edge with no wall on it.
        var touching = new int[count + 1];
        var counted = new HashSet<int>();
        for (int i = 0; i < _standingFootprints.Count; i++)
        {
            Score(_standingFootprints[i]);
        }

        if (proposedTiles.Count > 0)
        {
            Score(proposedTiles);
        }

        Score(new[] { Map.FoundingSite });

        // Per piece of today's ground, the after-piece most shapes touch; ties to the lowest, which was found first.
        var kept = new Dictionary<int, int>();
        for (int i = 0; i < afterPieces.Length; i++)
        {
            int piece = afterPieces[i];
            if (piece != 0 && (!kept.TryGetValue(beforePieces[i], out int best) || touching[piece] > touching[best]))
            {
                kept[beforePieces[i]] = piece;
            }
        }

        var village = new bool[after.Length];
        for (int i = 0; i < afterPieces.Length; i++)
        {
            village[i] = afterPieces[i] != 0 && kept[beforePieces[i]] == afterPieces[i];
        }

        return village;

        void Score(IReadOnlyList<GridPos> shape)
        {
            counted.Clear();
            for (int i = 0; i < shape.Count; i++)
            {
                GridPos t = shape[i];
                byte walls = WallsForTheSweep(t, fence);
                if ((walls & 1) == 0) { Touch(new GridPos(t.X, t.Y - 1)); }
                if ((walls & 2) == 0) { Touch(new GridPos(t.X + 1, t.Y)); }
                if ((walls & 4) == 0) { Touch(new GridPos(t.X, t.Y + 1)); }
                if ((walls & 8) == 0) { Touch(new GridPos(t.X - 1, t.Y)); }
            }
        }

        void Touch(GridPos tile)
        {
            int index = IndexOfTile(tile);
            if (index >= 0 && afterPieces[index] != 0 && counted.Add(afterPieces[index]))
            {
                touching[afterPieces[index]]++;
            }
        }
    }

    /// <summary>
    /// The reached tiles of a sweep in pieces — 1, 2, … in tile order, 0 off the reached ground — joined only across an edge
    /// with no wall on it (D614).
    /// </summary>
    private int[] PiecesOf(bool[] reached, IReadOnlyDictionary<GridPos, byte>? fence, out int count)
    {
        int width = Map.Width;
        int height = Map.Height;
        var pieces = new int[reached.Length];
        var queue = new int[reached.Length];
        int found = 0;
        for (int start = 0; start < reached.Length; start++)
        {
            if (!reached[start] || pieces[start] != 0)
            {
                continue;
            }

            found++;
            int head = 0;
            int tail = 0;
            pieces[start] = found;
            queue[tail++] = start;
            while (head < tail)
            {
                int at = queue[head++];
                int x = at % width;
                int y = at / width;
                byte walls = WallsForTheSweep(new GridPos(x + Map.MinX, y + Map.MinY), fence);
                if (x + 1 < width && (walls & 2) == 0) { Join(at + 1); }
                if (x > 0 && (walls & 8) == 0) { Join(at - 1); }
                if (y + 1 < height && (walls & 4) == 0) { Join(at + width); }
                if (y > 0 && (walls & 1) == 0) { Join(at - width); }
            }

            void Join(int index)
            {
                if (reached[index] && pieces[index] == 0)
                {
                    pieces[index] = found;
                    queue[tail++] = index;
                }
            }
        }

        count = found;
        return pieces;
    }

    /// <summary>Whether a shape has a reached tile beside it, across an edge with no wall on it (D383; walls D404).</summary>
    private bool HasAReachedNeighbour(bool[] reached, IReadOnlyList<GridPos> footprint, IReadOnlyDictionary<GridPos, byte>? fence)
    {
        for (int i = 0; i < footprint.Count; i++)
        {
            GridPos t = footprint[i];
            byte walls = WallsForTheSweep(t, fence);
            if (((walls & 2) == 0 && Reached(new GridPos(t.X + 1, t.Y)))
                || ((walls & 8) == 0 && Reached(new GridPos(t.X - 1, t.Y)))
                || ((walls & 4) == 0 && Reached(new GridPos(t.X, t.Y + 1)))
                || ((walls & 1) == 0 && Reached(new GridPos(t.X, t.Y - 1))))
            {
                return true;
            }
        }

        return false;

        bool Reached(GridPos tile)
        {
            int index = IndexOfTile(tile);
            return index >= 0 && reached[index];
        }
    }

    /// <summary>A walk the village makes every day, what it costs today, and how many people walk it (D383).</summary>
    internal readonly record struct DailyWalk(GridPos From, GridPos To, int Cost, int Walkers);

    /// <summary>
    /// The walks the village makes every day — each workplace to its nearest storage, and each
    /// villager's home to their work — so a house is not sited on the road (D383).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Buildings are obstacles, and <c>ChooseSite</c> puts the founders' second house on the
    /// straight line from the forager's hut to the cart at tick 4 — the old walk went through it,
    /// the new one goes round (64 → 81), and a village that used to ride out its lean twentieth
    /// year starved instead.
    /// </para>
    /// <para>
    /// Priced as they are today, so <see cref="DetourOfAHouseAt"/> can say what a house would
    /// add to them.
    /// </para>
    /// </remarks>
    internal List<DailyWalk> TheDailyWalks()
    {
        var walks = new List<DailyWalk>();
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace place = Workplaces[i];
            StoreBuilding? store = NearestStore(place.Tile, StoreKind.Granary, static _ => true)
                ?? NearestStore(place.Tile, StoreKind.Warehouse, static _ => true)
                ?? (StoreBuildings.Count > 0 ? StoreBuildings[0] : null);
            if (store is null)
            {
                continue;
            }

            // Walked by everyone who holds a seat there — a haul two foragers make is two walks,
            // and a house that bends it costs the village twice what one commute would.
            Add(place.Tile, store.Tile, place.WorkerIds.Count < 1 ? 1 : place.WorkerIds.Count);
        }

        // And the commutes: each home to EVERY workplace, not only the ones its people hold
        // today. A house on a neighbour's way to work costs that neighbour every day (home → hut
        // 96 → 115 in the played opening, once the hauls alone were kept clear) — and the seats
        // change hands every season, so a house that only spared the walks of the moment
        // closed the founders' way to the hut the year their seats went to the new couple
        // (73 → 118 on the fixture). Walked by one, as a stand-in for whoever holds the seat.
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HomePosition is not Point home || LivingMembersOf(Households[i]) == 0)
            {
                continue;
            }

            for (int j = 0; j < Workplaces.Count; j++)
            {
                Add(home.ToTile(), Workplaces[j].Tile, 1);
            }
        }

        return walks;

        void Add(GridPos from, GridPos to, int walkers)
        {
            int cost = TravelCost.Cost(from, to);
            if (cost != TravelCostField.Unreachable)
            {
                walks.Add(new DailyWalk(from, to, cost, walkers));
            }
        }
    }

    /// <summary>A house stood for the length of one measurement (D383) — see <see cref="DetourOfAHouseAt"/>.</summary>
    private Footprint? _trialHome;

    /// <summary>
    /// What the village's daily walks would lengthen by, in tiles walked, if a house stood here
    /// — each walk by everyone who walks it — or <see cref="int.MaxValue"/> if one of them could
    /// not be walked at all (D383).
    /// </summary>
    /// <remarks>
    /// Measured, not guessed: the house is stood for the length of the question — a shape in the
    /// standing index, the fields forgotten and rebuilt against it — and every walk is priced
    /// again. A dozen fields per candidate, and <c>ChooseSite</c> asks it of its few best sites,
    /// once per house the village ever builds. The two cheap guesses that came first — the tiles
    /// of the one route the field returned, then the corridor of every route of that cost — both
    /// mis-sited the fixture's houses: the first missed the tile beside the warehouse that
    /// lengthened the haul 58 → 72, the second penalised every tile in the middle of the village
    /// for seven converging hauls and sent the founders' second house into a pocket 147 tiles
    /// from their work.
    /// </remarks>
    internal int DetourOfAHouseAt(List<DailyWalk> walks, GridPos front, Angle facing, int householdId)
    {
        _trialHome = HomeFootprintAt(front, facing);

        // ⭐ THE FENCE IS PART OF THE TRIAL (D404). Without it the chooser sites a house whose own
        // yard walls the lane it came down — measured: six shipped seeds built 14 houses in fifty
        // years against 33 before fences, and the villages stopped growing at two homes.
        _trialWalls = TrialFence(front, facing, householdId);
        StandingChanged();
        _trialBumps++;
        int detour = 0;
        try
        {
            for (int i = 0; i < walks.Count; i++)
            {
                int now = TravelCost.Cost(walks[i].From, walks[i].To);
                if (now == TravelCostField.Unreachable)
                {
                    return int.MaxValue;
                }

                detour += (now - walks[i].Cost) * walks[i].Walkers;
            }
        }
        finally
        {
            _trialHome = null;
            _trialWalls = null;
            StandingChanged();
            _trialBumps++;
        }

        return (detour + (TravelCostField.BaseTileCost / 2)) / TravelCostField.BaseTileCost;
    }

    internal bool SomethingStandsAt(GridPos position)
    {
        // ⭐ THE INDEX, SINCE D383 — one answer for placement, the cost field and the leg planner.
        // This walked households, workplaces, libraries, the hall and the stores doing
        // `Footprint.Covers` per ask (D321's own comment warned about two rules for "is this tile
        // free?"); the index is those same shapes, rebuilt when one of them changes.
        // ⭐ AND A BRIDGE'S ENDS AND DECK (D546): not an obstacle to a walker, but nothing else may be
        // built, sited or placed on them — a house on an abutment would close the crossing it stands on.
        // ⭐ AND A WELL'S WALKABLE RING (D1116): the fountain's paved square, walked and stood on, built on by nothing.
        return StandsOn(position) || BridgeLandsOn(position) || OnAWellsRing(position);
    }
}

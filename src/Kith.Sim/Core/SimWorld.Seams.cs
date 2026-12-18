using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// Which seam each tile belongs to — the ground a quarry or a mine may work (D561, `seam-reach.md §6`). A seam is the rock
/// (or the iron) joined to itself through any of a tile's eight neighbours, so an outcrop drawn as one blob is one seam.
/// </summary>
/// <remarks>
/// ⭐ <b>AN INDEX KEPT ON THE GROUND'S OWN COUNTER</b> (CLAUDE.md: nothing derivable rebuilt per ask). The brush asks a
/// verdict per quarter-tile of every stroke; a flood fill per ask would be the D179 shape. Rebuilt only when
/// <see cref="TerrainGeneration"/> has moved since it was built — a seam cleared or destroyed, a crop turning — and only
/// when somebody asks. Never hashed (D335: it restates the map) and never saved.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The seam each tile belongs to by map-order index, 0 for no seam. Derived, never hashed.</summary>
    private int[]? _seamPatch;

    private int _seamPatchBuiltAt = -1;

    /// <summary>Each seam's tiles by map-order index, in map order — <c>[patch]</c>; index 0 unused. Derived with
    /// <see cref="_seamPatch"/>, never hashed (D613: the claim and the ghost read a whole seam, and a scan of the map per
    /// ask would be the D179 shape).</summary>
    private List<int>[] _seamTiles = System.Array.Empty<List<int>>();

    /// <summary>The seam this tile belongs to, or 0 — the same number for every tile of one seam, rock and iron never shared.</summary>
    internal int SeamPatchOf(GridPos tile)
    {
        RebuildTheSeamIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 ? _seamPatch![index] : 0;
    }

    private void RebuildTheSeamIndexIfStale()
    {
        if (_seamPatchBuiltAt == _terrainGeneration && _seamPatch is not null)
        {
            return;
        }

        _seamPatchBuiltAt = _terrainGeneration;
        int tiles = Map.Width * Map.Height;
        _seamPatch ??= new int[tiles];
        System.Array.Clear(_seamPatch);

        var frontier = new Stack<int>();
        int next = 0;
        for (int start = 0; start < tiles; start++)
        {
            Terrain kind = Map.Tiles[start];
            if (_seamPatch[start] != 0 || !TerrainRules.IsSeam(kind))
            {
                continue;
            }

            next++;
            _seamPatch[start] = next;
            frontier.Push(start);
            while (frontier.Count > 0)
            {
                int at = frontier.Pop();
                int x = at % Map.Width;
                int y = at / Map.Width;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        if ((dx == 0 && dy == 0) || nx < 0 || nx >= Map.Width || ny < 0 || ny >= Map.Height)
                        {
                            continue;
                        }

                        int neighbour = (ny * Map.Width) + nx;
                        if (_seamPatch[neighbour] == 0 && Map.Tiles[neighbour] == kind)
                        {
                            _seamPatch[neighbour] = next;
                            frontier.Push(neighbour);
                        }
                    }
                }
            }
        }

        // Each seam's tiles, listed once while the index is fresh — walked in map order, so each list is in map order.
        _seamTiles = new List<int>[next + 1];
        for (int patch = 1; patch <= next; patch++)
        {
            _seamTiles[patch] = new List<int>();
        }

        for (int i = 0; i < tiles; i++)
        {
            if (_seamPatch[i] != 0)
            {
                _seamTiles[_seamPatch[i]].Add(i);
            }
        }
    }

    /// <summary>The tiles of one seam, by map-order index, in map order (D613). Empty for 0 or a patch that is not one.</summary>
    internal IReadOnlyList<int> SeamTilesOf(int patch)
    {
        RebuildTheSeamIndexIfStale();
        return patch > 0 && patch < _seamTiles.Length ? _seamTiles[patch] : System.Array.Empty<int>();
    }

    /// <summary>
    /// ⭐ THE SEAM A QUARRY OR A MINE WOULD CLAIM STANDING HERE (D613, `seam-reach.md §8`) — pure, so the ghost asks it as it
    /// moves and completion claims exactly what the ghost showed.
    /// </summary>
    /// <remarks>
    /// Of the face tiles in the building's placement diamond, the nearest to its tile by that same distance — ties to map
    /// order, never a draw — that the village can walk to and whose seam no other building holds; then every tile of that
    /// seam it may take (<see cref="MayClaim"/>). Empty for a building with no face, or none to claim.
    /// </remarks>
    /// <param name="kind">The building.</param>
    /// <param name="position">Its tile.</param>
    /// <param name="claimant">The workplace that would hold it, or 0 for a building not yet raised: its own ground is no obstacle.</param>
    public IReadOnlyList<GridPos> SeamToClaim(BuildingKind kind, GridPos position, int claimant = 0) =>
        SeamToClaim(kind, FootprintOf(kind, AnchorOn(kind, position)).CoveredTiles(), claimant);

    /// <summary>
    /// The seam a building with this footprint would claim (§8.1): of the face tiles within reach of its NEAREST tile (D701 —
    /// the reach was the anchor tile's diamond until then, so a 2×1 quarry reached two tiles right and one left), the nearest,
    /// ties in map order, that the village can walk to and nobody holds; then every tile joined to it.
    /// </summary>
    public IReadOnlyList<GridPos> SeamToClaim(BuildingKind kind, IReadOnlyList<GridPos> footprint, int claimant = 0)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        if (BuildingsCatalog[kind]?.MustBeNear is not NearRule near
            || BuildingsCatalog.EmployedBy(kind) is not JobKind trade
            || JobsCatalog.FaceOf(trade) is not Terrain face
            || face != near.Terrain)
        {
            return System.Array.Empty<GridPos>();
        }

        GridPos village = FirstHomeOrFoundingSite();
        foreach ((GridPos at, _) in TilesWithinReachOf(footprint, near.Tiles))
        {
            if (!Map.Contains(at) || Map.TerrainAt(at) != face || !TravelCost.CanReach(village, at)
                || HolderOfTheSeam(SeamPatchOf(at), claimant) is not null)
            {
                continue;
            }

            var claim = new List<GridPos>();
            IReadOnlyList<int> seam = SeamTilesOf(SeamPatchOf(at));
            for (int i = 0; i < seam.Count; i++)
            {
                GridPos tile = Zones.PositionOf(seam[i]);
                if (MayClaim(face, tile, claimant, village))
                {
                    claim.Add(tile);
                }
            }

            return claim;
        }

        return System.Array.Empty<GridPos>();
    }

    /// <summary>
    /// ⭐ THE TILES WITHIN <paramref name="reach"/> OF THE NEAREST TILE OF A FOOTPRINT (D701; `seam-reach.md §3`). D540's diamond
    /// (`|dx| + |dy| ≤ reach`) was asked of the anchor tile alone, and `AnchorOn` puts a 2×1's anchor on its right-hand tile —
    /// so rock a tile past the left end was three tiles off and refused while the same seam on the right passed (Joe,
    /// 2026-11-07: <i>"why cant i build a quarry near this particular stone seam. it works for all other seams."</i>). Now the
    /// distance is to the footprint's rectangle: <c>dx = max(0, minX − x, x − maxX)</c>, the same for y, kept where
    /// <c>dx + dy ≤ reach</c>. Yielded in rings of increasing distance and map order (y, then x) within a ring, so a
    /// "nearest first, ties in map order" reader keeps its shape. A 2×1 at reach 2 is 24 tiles; nothing is kept between asks.
    /// </summary>
    internal static IEnumerable<(GridPos Tile, int Distance)> TilesWithinReachOf(IReadOnlyList<GridPos> footprint, int reach)
    {
        if (footprint.Count == 0)
        {
            yield break;
        }

        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        for (int i = 0; i < footprint.Count; i++)
        {
            minX = Math.Min(minX, footprint[i].X);
            maxX = Math.Max(maxX, footprint[i].X);
            minY = Math.Min(minY, footprint[i].Y);
            maxY = Math.Max(maxY, footprint[i].Y);
        }

        var rings = new List<GridPos>[reach + 1];
        for (int y = minY - reach; y <= maxY + reach; y++)
        {
            int dy = y < minY ? minY - y : y > maxY ? y - maxY : 0;
            for (int x = minX - reach; x <= maxX + reach; x++)
            {
                int dx = x < minX ? minX - x : x > maxX ? x - maxX : 0;
                int distance = dx + dy;
                if (distance <= reach)
                {
                    (rings[distance] ??= new List<GridPos>()).Add(new GridPos(x, y));
                }
            }
        }

        for (int distance = 0; distance <= reach; distance++)
        {
            if (rings[distance] is List<GridPos> ring)
            {
                for (int i = 0; i < ring.Count; i++)
                {
                    yield return (ring[i], distance);
                }
            }
        }
    }

    /// <summary>
    /// A tile a quarry or a mine may take as its claim (D613) — the rules painted ground already keeps
    /// (`CanPaintWorkGround`): its face, walkable to from the village, nobody's yard, and nobody else's ground — ⭐ but ground
    /// held by a building that does not work this face is no one's to keep from it (D1094): a forester's hut whose ground was
    /// painted over rock before its brush went round seams gives those tiles up to the quarry raised beside them.
    /// </summary>
    private bool MayClaim(Terrain face, GridPos tile, int claimant, GridPos village) =>
        Map.TerrainAt(tile) == face
        && TravelCost.CanReach(village, tile)
        && Zones.WorkGroundOwner(tile) is var owner && (owner == 0 || owner == claimant || !IsFace(tile))
        && WhoseYard(tile) is null;

    /// <summary>
    /// The card's line for a quarry or a mine (D613): <i>"Works the seam beside it — 23 tiles of rock."</i> — or, with none to
    /// work, why. Null for a building with no face.
    /// </summary>
    public string? SayTheClaim(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (FaceOf(workplace) is not Terrain face)
        {
            return null;
        }

        int tiles = Zones.WorkGroundTiles(workplace.Id);
        return tiles > 0
            ? $"Works the seam beside it — {tiles} {(tiles == 1 ? "tile" : "tiles")} of {FaceWord(face)}."
            : $"Works no seam — none of the {FaceWord(face)} it stands by is its own to work.";
    }

    /// <summary>
    /// The building other than <paramref name="claimant"/> that holds any tile of this seam, or null — a seam is never shared (D613).
    /// ⭐ <b>Only a building that works the seam holds it</b> — a quarry its rock, a mine its iron (D1094; the face, as
    /// <see cref="IsFace"/> asks it). Joe, 2026-12-06, refused a quarry with <i>"The rock there is forester's hut 1's"</i>: <i>"how
    /// does a rock seam belong to a forest hut?? rock seams should only belong to quarries, no?"</i> Until then any painted
    /// ground counted, and a forester's brush took rock — his saves held 1–6 such tiles in 11 villages, each barring a seam.
    /// </summary>
    internal Workplace? HolderOfTheSeam(int patch, int claimant = 0)
    {
        IReadOnlyList<int> seam = SeamTilesOf(patch);
        for (int i = 0; i < seam.Count; i++)
        {
            GridPos tile = Zones.PositionOf(seam[i]);
            int owner = Zones.WorkGroundOwner(tile);
            if (owner != 0 && owner != claimant && IsFace(tile) && FindWorkplace(owner) is Workplace holder)
            {
                return holder;
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ A finished quarry or mine takes the seam it stands by (D613) — whole tiles, through the brush's own door
    /// (<see cref="PaintWorkGround(Workplace, GridPos)"/>), so everything that reads painted ground reads this. Called when
    /// one is raised and when one finishes moving; a building with no face claims nothing.
    /// </summary>
    /// <returns>How many tiles were claimed.</returns>
    private int ClaimTheSeam(Workplace workplace)
    {
        if (JobsCatalog.FaceOf(workplace.Kind) is null || BuildingKindOf(workplace) is not BuildingKind kind)
        {
            return 0;
        }

        int claimed = 0;
        IReadOnlyList<GridPos> seam = SeamToClaim(kind, workplace.Footprint.CoveredTiles(), workplace.Id);
        for (int i = 0; i < seam.Count; i++)
        {
            // ⭐ A tile another building held without working it (D1094: a forester's, painted before its brush went round
            // seams) is let go first — `MayClaim` let the claim through it — so the brush's own door takes it.
            int owner = Zones.WorkGroundOwner(seam[i]);
            if (owner != 0 && owner != workplace.Id && FindWorkplace(owner) is Workplace other)
            {
                Zones.SetWorkGround(seam[i], 0);
                if (Logs(LogLevel.Info))
                {
                    Log(LogLevel.Info, "work", $"{workplace.Name} took the {FaceWord(Map.TerrainAt(seam[i]))} at {seam[i]} from {other.Name}'s ground.");
                }
            }

            claimed += PaintWorkGround(workplace, seam[i]).Allowed ? 1 : 0;
        }

        return claimed;
    }

    /// <summary>
    /// Whether this tile is part of a seam the workplace stands by — one with a tile of its face within the placement
    /// reach of the building (`MustBeNear`, the diamond `CanBuildAt` asks). At most thirteen lookups.
    /// </summary>
    private bool IsOnASeamItStandsBy(Workplace workplace, NearRule near, GridPos tile)
    {
        int patch = SeamPatchOf(tile);
        if (patch == 0)
        {
            return false;
        }

        // Within reach of the building's nearest tile (D701), the same tiles the placement and the claim read.
        foreach ((GridPos nearby, _) in TilesWithinReachOf(workplace.Footprint.CoveredTiles(), near.Tiles))
        {
            if (Map.Contains(nearby) && Map.TerrainAt(nearby) == near.Terrain && SeamPatchOf(nearby) == patch)
            {
                return true;
            }
        }

        return false;
    }

    // ---------------------------------------------------------------
    //  The quarry (D434, `specs/quarry.md`)
    // ---------------------------------------------------------------

    /// <summary>
    /// Whether this tile is a face — a seam held by the trade that works it, never cleared
    /// (`quarry.md §3.4`; D449 made it one rule for the quarry and the mine).
    /// </summary>
    /// <remarks>
    /// The terrain is asked first, so the owner lookup (a walk over the workplaces) is paid only on
    /// a held seam tile.
    /// </remarks>
    public bool IsFace(GridPos tile) =>
        Map.Contains(tile)
        && TerrainRules.Yields(Map.TerrainAt(tile)) is not null
        && Zones.WorkGroundOwner(tile) is int owner and not 0
        && FindWorkplace(owner) is Workplace holder
        && JobsCatalog.FaceOf(holder.Kind) == Map.TerrainAt(tile);

    /// <summary>The seam this workplace works as a face, or null (D449).</summary>
    public Terrain? FaceOf(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return JobsCatalog.FaceOf(workplace.Kind);
    }

    /// <summary>The good a face of this seam gives up — stone for rock, iron for an iron seam.</summary>
    private static Goods GoodOfTheFace(Terrain face) =>
        TerrainRules.Yields(face)
        ?? throw new InvalidOperationException($"{face} is worked as a face and yields nothing.");

    /// <summary>A face's seam in a word a sentence can hold — "rock", "iron".</summary>
    private string FaceWord(Terrain face) =>
        face == Terrain.Rock ? "rock" : GoodsCatalog.NameOf(GoodOfTheFace(face));

    /// <summary>
    /// The face a quarrier or miner walks to next: the cheapest tile of its seam on the workplace's
    /// own ground, or null (`quarry.md §3.5`, `iron-mine.md §3.2`).
    /// </summary>
    /// <remarks>
    /// The <see cref="NextGroundToWork"/> shape — the building's own tiles from the owner index,
    /// never a scan of the valley; lowest travel cost; map order breaks ties; never an
    /// <c>Rng</c> draw.
    /// </remarks>
    public GridPos? NextFace(Workplace workplace, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (FaceOf(workplace) is not Terrain face)
        {
            return null;
        }

        GridPos? best = null;
        int cheapest = int.MaxValue;
        IReadOnlyList<int> ground = Zones.WorkGroundOf(workplace.Id);
        for (int i = 0; i < ground.Count; i++)
        {
            GridPos at = Zones.PositionOf(ground[i]);
            if (Map.TerrainAt(at) != face)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost != TravelCostField.Unreachable && cost < cheapest)
            {
                cheapest = cost;
                best = at;
            }
        }

        return best;
    }

    /// <summary>
    /// Why a quarry or a mine is not working its face, in a sentence the player can act on — or
    /// null when it can. <b>One copy</b>, read by the hand before the walk and after every dig, and
    /// by the card (D76's lesson).
    /// </summary>
    public string? WhyTheFaceIsIdle(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (FaceOf(workplace) is not Terrain face)
        {
            return null;
        }

        Goods good = GoodOfTheFace(face);
        if (LimitIsMet(good))
        {
            return $"Nothing to dig — you asked the village to keep {StockLimits.For(good)?.Grouped()} "
                + $"{GoodsCatalog.NameOf(good)} and it has {HeldAgainstItsLimit(good).Grouped()} stored.";
        }

        if (Zones.WorkGroundTiles(workplace.Id) == 0)
        {
            return $"No {FaceWord(face)} painted for it — give it ground on "
                + $"{GoodsCatalog.SourceNameOf(good)}.";
        }

        return null;
    }

    /// <summary>The ground a tile is, in a word a sentence can hold.</summary>
    /// <summary>
    /// Why this building may not stand here for want of its ground nearby — or null when a tile of it the village can
    /// walk to lies within the rule's reach (D540).
    /// </summary>
    private string? WhyNotNearItsGround(BuildingKind kind, IReadOnlyList<GridPos> footprint, NearRule near, GridPos village, Footprint? itself = null)
    {
        bool cutOff = false;
        Workplace? heldBy = null;
        bool claims = BuildingsCatalog.EmployedBy(kind) is JobKind faceTrade && JobsCatalog.FaceOf(faceTrade) is not null;

        // ⭐ WITHIN REACH OF THE BUILDING'S NEAREST TILE (D701), not of its anchor tile alone — the same tiles the claim reads
        // (`SeamToClaim`), so a quarry allowed here always has a seam to claim. Rings of increasing distance, so the scan past
        // the reach below reports the nearest.
        foreach ((GridPos at, int distance) in TilesWithinReachOf(footprint, near.Tiles + NearestSeamTold))
        {
            if (!Map.Contains(at) || Map.TerrainAt(at) != near.Terrain)
            {
                continue;
            }

            if (distance > near.Tiles)
            {
                // Out of reach: the sentence below names how far the nearest reachable seam nobody holds is (D701), so the
                // player can tell a seam two tiles too far from no seam at all. Nothing else is read out here.
                if (TravelCost.CanReach(village, at) && (!claims || HolderOfTheSeam(SeamPatchOf(at)) is null))
                {
                    string groundOff = Describe(near.Terrain);
                    string nameOff = BuildingsCatalog[kind]!.Name;
                    string anOff = "aeiou".Contains(nameOff[0], StringComparison.Ordinal) ? "An" : "A";
                    return heldBy is not null || cutOff
                        ? NotNearSentence(kind, near, heldBy, cutOff)
                        : $"{anOff} {nameOff} has to stand near {groundOff}, and there is none within {near.Tiles} tiles of there — "
                            + $"the nearest is {distance} tiles off.";
                }

                continue;
            }

            if (TravelCost.CanReach(village, at))
            {
                // ⭐ A SEAM OF ITS OWN (D613): a quarry or a mine claims the seam it stands by, so one another building
                // holds is no ground for a new one. ⚠️ Not asked of a move — the building's own seam is its own.
                if (claims && HolderOfTheSeam(SeamPatchOf(at)) is Workplace holder && holder.Footprint != itself)
                {
                    heldBy ??= holder;
                    continue;
                }

                return null;
            }

            cutOff = true;
        }

        return NotNearSentence(kind, near, heldBy, cutOff);
    }

    /// <summary>How far past the reach the refusal looks for the nearest seam to name (D701) — rings, never the whole map.</summary>
    private const int NearestSeamTold = 4;

    /// <summary>The refusal when nothing within reach will do: held by another, cut off, or none at all (`seam-reach.md §3`).</summary>
    private string NotNearSentence(BuildingKind kind, NearRule near, Workplace? heldBy, bool cutOff)
    {
        string ground = Describe(near.Terrain);
        string named = BuildingsCatalog[kind]!.Name;
        if (heldBy is not null)
        {
            string an = "aeiou".Contains(named[0], StringComparison.Ordinal) ? "an" : "a";
            return $"The {WithoutArticle(ground)} there is {heldBy.Name}'s — {an} {named} needs a seam of its own.";
        }

        if (cutOff && BuildingsCatalog.EmployedBy(kind) is JobKind trade)
        {
            return CutOff(WithoutArticle(ground), JobsCatalog.PluralOf(trade));
        }

        string name = BuildingsCatalog[kind]!.Name;
        string a = "aeiou".Contains(name[0], StringComparison.Ordinal) ? "An" : "A";
        return $"{a} {name} has to stand near {ground}, and there is none within {near.Tiles} tiles of there.";
    }

    /// <summary>The sentence for ground in reach that nobody can walk to (D540, D110).</summary>
    private static string CutOff(string ground, string workers) =>
        $"The {ground} there is cut off — across the water or walled in — and the {workers} could not reach it.";

    /// <summary><c>"an iron seam"</c> → <c>"iron seam"</c>, for a sentence that brings its own article.</summary>
    private static string WithoutArticle(string ground) =>
        ground.StartsWith("an ", StringComparison.Ordinal) ? ground[3..]
        : ground.StartsWith("a ", StringComparison.Ordinal) ? ground[2..]
        : ground;

    private static string Describe(Terrain terrain) => terrain switch
    {
        Terrain.Grass => "grass",
        Terrain.Forest => "woodland",
        Terrain.Rock => "rock",
        Terrain.IronDeposit => "an iron seam",
        Terrain.Sapling => "a young tree",
        Terrain.Field or Terrain.Sown or Terrain.Ripe => "a field",
        Terrain.Orchard or Terrain.Fruiting => "a fruit tree",
        _ => terrain.ToString().ToLowerInvariant(),
    };
}

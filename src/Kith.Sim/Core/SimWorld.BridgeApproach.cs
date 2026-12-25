using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The way on and off a bridge (D1312, `specs/bridges.md §4.2`) — the ground at each end that nothing is built on.
/// </summary>
/// <remarks>
/// <para>
/// Joe, playing Elderwood: <i>"how can we prevent houses from being built in front of bridges like in the screenshot? (the bridge
/// was there first)"</i>. His stone bridge 1 landed on a spit three tiles wide, the Greens' house was raised on the one tile its end
/// led onto, and <b>nobody had crossed it since</b>. Only the bridge's own tiles were kept (<see cref="BridgeLandsOn"/>).
/// </para>
/// <para>
/// <b>The ground:</b> three tiles wide — the bridge's own line and one each side — from the end tile to
/// <c>bridge_approach_tiles</c> beyond it, at whatever angle the bridge lies. Kept for a bridge standing, fallen in or only marked
/// out. It is still open ground: walked, painted, paved, planted and felled as before, so it is not in
/// <see cref="SomethingStandsAt"/>, which those ask. Only what would stand in the way asks: a house and its fence
/// (<c>TilesClippedOff</c>, <c>FencedTilesFor</c>), the player's own placing (<c>CanBuildAt</c>) and a pasture's fence.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The ground kept clear at the bridges' ends, by map-order index — laid with the decks, never per tick, never hashed.</summary>
    private bool[]? _bridgeApproach;

    /// <summary>Whether this tile is on the way on or off a bridge, or one marked out (D1312).</summary>
    public bool OnABridgesApproach(GridPos tile)
    {
        RebuildTheBridgeIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && _bridgeApproach![index];
    }

    /// <summary>Every tile a bridge lies on, and the eight round each — laid with the approaches, never per tick, never hashed.</summary>
    private bool[]? _besideABridge;

    /// <summary>
    /// ⭐ Whether a home's yard keeps off this tile for a bridge's sake (D1391): the way on or off one, or a tile beside one. A deck is up to
    /// 0.84 of a tile wide and lies wherever it was dragged, so on the tile beside a fence it reached over it. <see cref="BridgeLineFrom"/>
    /// keeps a new bridge the same tile off the yards that are there. ⚠️ A yard's rule only: a fishery or a well may stand beside a deck.
    /// </summary>
    internal bool ABridgeKeepsYardsOff(GridPos tile)
    {
        RebuildTheBridgeIndexIfStale();
        int index = IndexOfTile(tile);
        return index >= 0 && (_bridgeApproach![index] || _besideABridge![index]);
    }

    /// <summary>Keep a tile round one bridge's line from yards — called by the index rebuild, once a bridge.</summary>
    private void KeepYardsOff(IReadOnlyList<GridPos> under)
    {
        for (int i = 0; i < under.Count; i++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int index = IndexOfTile(new GridPos(under[i].X + dx, under[i].Y + dy));
                    if (index >= 0)
                    {
                        _besideABridge![index] = true;
                    }
                }
            }
        }
    }

    /// <summary>Keep both ends of one bridge's line — called by the index rebuild, once a bridge.</summary>
    private void KeepTheApproaches(Point near, Point far)
    {
        foreach (GridPos tile in ApproachOf(near, far))
        {
            _bridgeApproach![IndexOfTile(tile)] = true;
        }

        foreach (GridPos tile in ApproachOf(far, near))
        {
            _bridgeApproach![IndexOfTile(tile)] = true;
        }
    }

    /// <summary>The dry tiles kept clear at <paramref name="end"/> of a bridge that comes to it from <paramref name="from"/>.</summary>
    private List<GridPos> ApproachOf(Point end, Point from)
    {
        var kept = new List<GridPos>();
        int depth = Config.BridgeApproachTiles;
        Fixed length = from.DistanceTo(end);
        if (depth <= 0 || length == Fixed.Zero)
        {
            return kept;
        }

        Fixed alongX = (end.X - from.X) / length, alongY = (end.Y - from.Y) / length;
        Fixed half = Fixed.FromRatio(1, 2);
        Fixed deepest = Fixed.FromInt(depth) + half, widest = Fixed.One + half;
        GridPos landing = end.ToTile();
        int reach = depth + 2;
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                Fixed along = (alongX * Fixed.FromInt(dx)) + (alongY * Fixed.FromInt(dy));
                Fixed across = (alongX * Fixed.FromInt(dy)) - (alongY * Fixed.FromInt(dx));
                var tile = new GridPos(landing.X + dx, landing.Y + dy);
                if (along > -half && along <= deepest && across <= widest && across >= -widest
                    && Map.Contains(tile) && Map.TerrainAt(tile) != Terrain.Water)
                {
                    kept.Add(tile);
                }
            }
        }

        return kept;
    }

    /// <summary>The bridge whose way on or off this tile is, by name — asked once a tile is known to be refused.</summary>
    private string NameOfTheBridgeLedOntoAt(GridPos tile)
    {
        for (int i = 0; i < Bridges.Count; i++)
        {
            if (ApproachOf(Bridges[i].Near, Bridges[i].Far).Contains(tile) || ApproachOf(Bridges[i].Far, Bridges[i].Near).Contains(tile))
            {
                return Bridges[i].Name;
            }
        }

        return "the bridge marked out there";
    }

    /// <summary>
    /// What shuts an end of this bridge, so nobody can step off it — a sentence for its card, or null while both are open (D1312).
    /// A building raised before the approach was kept is left standing; this is how the player learns of it.
    /// </summary>
    public string? WhatShuts(Bridge bridge)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        return WhatShutsTheEnd(bridge.Tiles(), fromTheStart: true) ?? WhatShutsTheEnd(bridge.Tiles(), fromTheStart: false);
    }

    /// <summary>
    /// What stands in the only ways off one end of a line of tiles — or null when a way is open, or when it is the river or the
    /// valley's edge that closes it and nothing built. Every dry tile from the end to the water is asked, because a bridge dragged
    /// past its bank may be stepped off from any of them.
    /// </summary>
    private string? WhatShutsTheEnd(IReadOnlyList<GridPos> tiles, bool fromTheStart)
    {
        string? inTheWay = null;
        for (int i = 0; i < tiles.Count; i++)
        {
            GridPos at = tiles[fromTheStart ? i : tiles.Count - 1 - i];
            if (Map.TerrainAt(at) == Terrain.Water)
            {
                break;
            }

            foreach ((int dx, int dy) in FourWays)
            {
                var beside = new GridPos(at.X + dx, at.Y + dy);
                if (tiles.Contains(beside) || !IsWalkable(beside))
                {
                    continue;
                }

                bool walled = (WallsOn(at) & ZoneMap.EdgeBit(dx, dy)) != 0;
                if (!walled && !StandsOn(beside))
                {
                    return null;
                }

                inTheWay ??= StandsOn(beside) ? NameOfWhatStandsAt(beside)
                    : WhoseYard(beside) is string yard ? $"{yard} fence"
                    : "a fence";
            }
        }

        return inTheWay is null ? null : $"Nobody can step off its end — {inTheWay} is in the way.";
    }
}

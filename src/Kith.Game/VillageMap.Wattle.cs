using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ EVERY HOUSEHOLD FENCE IN WOVEN WATTLE (A557, <c>specs/building-yards.md §4.3</c>; Joe, 2026-12-20, relayed: <i>"did we add house fences to the
/// list? if not, they should look like this reference"</i> — a snowy street of cottages, each yard behind a low woven hurdle, the stake tops
/// showing, snow on the top rods). With the watercolour on, a house's fence is one painted strip (<see cref="WattleAt"/>: grey-brown hazel
/// rods woven between stakes about a quarter of a tile apart, the caps above the weave) along each of the walls the sim built (D404), whatever
/// the house's tier: A86's cottage rail and manor stone give way to his picture. Collinear sides run on in one weave (the strip's length is
/// read off the valley's own axis, so it never restarts at a tile's edge); a fence being built is faint, as before. In winter the snow lying
/// on the ground lies on the top rod too. Built once a trace, never a frame. With the painting missing, A86's pieces by tier, as before.
/// ⛔ View only: the walls are the sim's.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The wattle: 1152 × 96, a stake every 96 pixels, the caps at the top, the weave between 29 and 73.</summary>
    internal const string WattleAt = "res://textures/ground/wattle.png";

    /// <summary>How wide the strip is across its wall, in tiles, centred on it; how far each side runs past its ends to close a corner.</summary>
    internal const float WattleWidth = 0.26f, WattleOverlap = 0.04f;

    /// <summary>How long one repeat of the strip is, in tiles: twelve stakes, one every 0.26 of a tile.</summary>
    internal const float WattleRepeatTiles = 1152f * WattleWidth / 96f;

    /// <summary>The top rod's place across the strip (0 the caps' edge, 1 the shadow's), where the snow lies.</summary>
    private const float WattleTopRod = 0.31f;

    private static readonly Color WattleSnow = new("#f3f5f7");

    /// <summary>Each household side's strip in tile space and how much of it shows; null until first drawn after a trace.</summary>
    private List<(Vector2[] Points, Vector2[] Uvs, int[] Indices, Vector2 SnowFrom, Vector2 SnowTo, float Shows)>? _wattleStrips;

    private CanvasTexture? _wattlePainting;
    private bool _wattleLooked;

    /// <summary>
    /// Pure: one wall's strip (tile space, the wall along a tile's edge): its four corners, the caps' edge up the screen for a wall running
    /// across and to the left for one running down; u the valley's own coordinate along the wall over the repeat, so collinear walls run on.
    /// </summary>
    internal static (Vector2[] Points, Vector2[] Uvs, int[] Indices, Vector2 SnowFrom, Vector2 SnowTo) WattleStrip(Vector2 a, Vector2 b)
    {
        bool across = Mathf.Abs(b.X - a.X) >= Mathf.Abs(b.Y - a.Y);
        (Vector2 from, Vector2 to) = (across ? a.X <= b.X : a.Y <= b.Y) ? (a, b) : (b, a);
        Vector2 d = (to - from).Normalized();
        from -= d * WattleOverlap;
        to += d * WattleOverlap;
        Vector2 n = across ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
        float half = WattleWidth / 2f;
        Vector2[] points = { from - (n * half), to - (n * half), to + (n * half), from + (n * half) };
        float uFrom = (across ? from.X : from.Y) / WattleRepeatTiles, uTo = (across ? to.X : to.Y) / WattleRepeatTiles;
        Vector2[] uvs = { new(uFrom, 0f), new(uTo, 0f), new(uTo, 1f), new(uFrom, 1f) };
        Vector2 rod = n * ((WattleTopRod - 0.5f) * WattleWidth);
        return (points, uvs, new[] { 0, 1, 2, 0, 2, 3 }, from + rod, to + rod);
    }

    /// <summary>The household fences in wattle; false if the painting is missing (A86's pieces are drawn instead).</summary>
    private bool DrawTheWattle()
    {
        if (ThePaintedWattle() is not CanvasTexture painting)
        {
            return false;
        }

        if (_wattleStrips is null)
        {
            _wattleStrips = new();
            foreach ((Vector2 from, Vector2 to, _, bool standing) in _householdFences)
            {
                if (from.DistanceSquaredTo(to) > 1e-8f)
                {
                    (Vector2[] points, Vector2[] uvs, int[] indices, Vector2 snowFrom, Vector2 snowTo) = WattleStrip(from, to);
                    _wattleStrips.Add((points, uvs, indices, snowFrom, snowTo, standing ? 1f : 0.35f));
                }
            }
        }

        PenGivesWay();
        Rid canvas = GetCanvasItem();
        float snow = TheSnowNow().Lying;
        float rod = Mathf.Max(1f, _pixelsPerTile * 0.035f);
        foreach ((Vector2[] points, Vector2[] uvs, int[] indices, Vector2 snowFrom, Vector2 snowTo, float shows) in _wattleStrips)
        {
            RenderingServer.CanvasItemAddTriangleArray(canvas, indices, OnScreen(points), new[] { AtNight(Colors.White with { A = shows }) }, uvs, texture: painting.GetRid());
            if (snow > 0f)
            {
                RenderingServer.CanvasItemAddLine(canvas, ToScreen(snowFrom), ToScreen(snowTo), AtNight(WattleSnow with { A = 0.85f * snow * shows }), rod, antialiased: true);
            }
        }

        return true;
    }

    /// <summary>The wattle, repeating along its length; null (and said once) if missing.</summary>
    internal CanvasTexture? ThePaintedWattle()
    {
        if (!_wattleLooked)
        {
            _wattleLooked = true;
            _wattlePainting = AStripPainting(WattleAt, "yards: the wattle");
        }

        return _wattlePainting;
    }
}

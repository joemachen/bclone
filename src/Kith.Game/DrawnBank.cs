using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ THE RIVER'S BANK AS IT IS DRAWN, for painted ground to end at (D1394, `specs/painted-crops.md §13`; Joe, 2026-12-25: <i>"painting homes
/// on riverbanks and the paint doesnt align - it has always been like this"</i>).
/// </summary>
/// <remarks>
/// <para>
/// <b>The cause:</b> there were two banks. The river is painted along a smooth line, where the valley's mix is half water
/// (<see cref="ValleyTexture.WeightsBytes"/>, read by the shader's <c>terrain_weights</c>); a painted ground was traced round its own
/// quarter-tiles, which stop at the edge of a water <i>tile</i>. So its wash lay on the river wherever the smooth bank cuts a corner off a
/// land tile, and stopped short of it wherever the bank swings out over a water one. A559 moved the fields' and quarries' lines off the
/// bank; the washes of homes, woods, pastures and marks kept the staircase.
/// </para>
/// <para>
/// <b>The cut, in two steps:</b> the painted cells are carried out over the water beside them, each water cell going with the land cell
/// nearest it (<see cref="Carried(HashSet{Vector2I})"/>), so the wash reaches the drawn bank and no further along it than it was painted; then the traced
/// shape has the drawn water taken out of it (<see cref="Cut"/>). What is left is filled; its edge is drawn everywhere but along the bank,
/// whose own ink is the edge there.
/// </para>
/// ⛔ View only: the paint, and where a home may stand, are the sim's and untouched. Asked when the zones are traced, never a frame.
/// </remarks>
internal sealed class DrawnBank
{
    /// <summary>How far out over the water a painted cell is carried, in quarter-tiles: past the furthest a bank is drawn from its tiles.</summary>
    private const int CarriedCells = 6;

    /// <summary>A piece smaller than this, in square quarter-tiles, is a crumb of the cutting and not ground.</summary>
    private const float CrumbCells = 0.05f;

    /// <summary>How near the bank both ends and the middle of a line lie for it to be the bank's own, in quarter-tiles: under a line's width.</summary>
    private const float OnTheBank = 0.15f;

    private const int Per = ValleyTexture.WeightsPerTile;

    private readonly int _wide, _tall;

    /// <summary>The map's corner in the tracer's space, where a quarter-tile's middle is a whole number.</summary>
    private readonly Vector2 _corner;

    private readonly float _texel = SubTile.PerTile / (float)Per;

    /// <summary>The water's share at each of the mix's texels, less what the buildings beside the river keep dry.</summary>
    private readonly float[] _share;

    /// <summary>Each water quarter-tile near the land, and the land quarter-tile nearest it.</summary>
    private readonly List<(Vector2I Water, Vector2I Land)> _shore;

    /// <summary>
    /// The bank of a valley's mix (RGBA8, its alpha the water's share), with the mask of what is kept dry under buildings
    /// (<see cref="VillageMap.DryPerTile"/> points a tile) or none — and another bank's shore to share, when only those buildings changed.
    /// </summary>
    internal DrawnBank(byte[] mix, byte[]? dry, float dryStrength, int tilesWide, int tilesTall, int minX, int minY, Func<int, int, bool> water, DrawnBank? shore = null)
    {
        _wide = tilesWide * Per;
        _tall = tilesTall * Per;
        _corner = new Vector2((minX * SubTile.PerTile) - 0.5f, (minY * SubTile.PerTile) - 0.5f);
        _share = new float[_wide * _tall];
        for (int i = 0; i < _share.Length; i++)
        {
            _share[i] = mix[(i * 4) + 3] / 255f;
        }

        if (dry is not null && dryStrength > 0f)
        {
            KeepDry(dry, dryStrength, tilesWide, tilesTall);
        }

        _shore = shore?._shore ?? ShoreOf(tilesWide, tilesTall, minX, minY, water);
    }

    /// <summary>
    /// The land given back under the buildings beside the river, as the shader gives it (<c>terrain_weights</c>, A524): the mask read a
    /// little off true, by the same two noises. Only the texels by a marked point are asked.
    /// </summary>
    private void KeepDry(byte[] dry, float strength, int tilesWide, int tilesTall)
    {
        const int points = VillageMap.DryPerTile;
        int across = tilesWide * points, down = tilesTall * points;
        const int each = Per / points;
        var asked = new HashSet<int>();
        for (int i = 0; i < dry.Length; i++)
        {
            if (dry[i] == 0)
            {
                continue;
            }

            // The mask is read between its points (one) and a tenth of a tile off true (one more).
            int px = i % across, py = i / across;
            for (int y = Math.Max(0, (py - 2) * each); y < Math.Min(_tall, (py + 3) * each); y++)
            {
                for (int x = Math.Max(0, (px - 2) * each); x < Math.Min(_wide, (px + 3) * each); x++)
                {
                    if (_share[(y * _wide) + x] > 0f)
                    {
                        asked.Add((y * _wide) + x);
                    }
                }
            }
        }

        foreach (int i in asked)
        {
            var tile = new Vector2((((i % _wide) + 0.5f) / Per) - (tilesWide / 2f), (((i / _wide) + 0.5f) / Per) - (tilesTall / 2f));
            float offX = (GrassLabGround.Noise(tile.X * 1.7f, tile.Y * 1.7f, 81u) - 0.5f) * 0.2f;
            float offY = (GrassLabGround.Noise((tile.X * 1.7f) + 5.3f, (tile.Y * 1.7f) + 5.3f, 82u) - 0.5f) * 0.2f;
            float mask = Between((p, q) => dry[(q * across) + p] / 255f, across, down,
                ((tile.X + offX + (tilesWide / 2f)) * points) - 0.5f, ((tile.Y + offY + (tilesTall / 2f)) * points) - 0.5f);
            _share[i] *= 1f - (strength * Mathf.SmoothStep(0.05f, 0.45f, mask));
        }
    }

    /// <summary>A grid read between its points, held to its rim — as the graphics card reads a texture.</summary>
    private static float Between(Func<int, int, float> at, int wide, int tall, float x, float y)
    {
        x = Mathf.Clamp(x, 0f, wide - 1);
        y = Mathf.Clamp(y, 0f, tall - 1);
        int x0 = (int)x, y0 = (int)y, x1 = Math.Min(x0 + 1, wide - 1), y1 = Math.Min(y0 + 1, tall - 1);
        return Mathf.Lerp(Mathf.Lerp(at(x0, y0), at(x1, y0), x - x0), Mathf.Lerp(at(x0, y1), at(x1, y1), x - x0), y - y0);
    }

    /// <summary>The water's share at a point in the tracer's space: over a half is drawn as water.</summary>
    internal float ShareAt(Vector2 traced)
    {
        Vector2 at = ((traced - _corner) / _texel) - new Vector2(0.5f, 0.5f);
        return Between((x, y) => _share[(y * _wide) + x], _wide, _tall, at.X, at.Y);
    }

    /// <summary>
    /// How far a point near the bank is from it, in quarter-tiles: how far its share is from a half, over how fast the share changes there —
    /// slowly on an open shore, in a texel or two round a building's dry ground.
    /// </summary>
    private float FromTheBank(Vector2 traced)
    {
        const float step = 0.125f;
        var slope = new Vector2(
            ShareAt(traced + new Vector2(step, 0f)) - ShareAt(traced - new Vector2(step, 0f)),
            ShareAt(traced + new Vector2(0f, step)) - ShareAt(traced - new Vector2(0f, step))) / (2f * step);
        return Mathf.Abs(ShareAt(traced) - 0.5f) / Mathf.Max(slope.Length(), 1e-3f);
    }

    /// <summary>
    /// Every water quarter-tile within <see cref="CarriedCells"/> of the land, with the land quarter-tile nearest it (the first met, of two
    /// as near). Found once a world.
    /// </summary>
    private static List<(Vector2I Water, Vector2I Land)> ShoreOf(int tilesWide, int tilesTall, int minX, int minY, Func<int, int, bool> water)
    {
        const int cells = SubTile.PerTile;
        var near = new List<(int X, int Y, int Far)>();
        for (int y = -CarriedCells; y <= CarriedCells; y++)
        {
            for (int x = -CarriedCells; x <= CarriedCells; x++)
            {
                int far = (x * x) + (y * y);
                if (far > 0 && far <= CarriedCells * CarriedCells)
                {
                    near.Add((x, y, far));
                }
            }
        }

        near = near.OrderBy(n => n.Far).ThenBy(n => n.Y).ThenBy(n => n.X).ToList();
        const int reach = (CarriedCells + cells - 1) / cells;
        var shore = new List<(Vector2I, Vector2I)>();
        for (int ty = 0; ty < tilesTall; ty++)
        {
            for (int tx = 0; tx < tilesWide; tx++)
            {
                if (!water(tx, ty) || !LandNear(tx, ty))
                {
                    continue;
                }

                for (int c = 0; c < cells * cells; c++)
                {
                    int x = (tx * cells) + (c % cells), y = (ty * cells) + (c / cells);
                    foreach ((int dx, int dy, _) in near)
                    {
                        int lx = x + dx, ly = y + dy;
                        if (lx >= 0 && ly >= 0 && lx < tilesWide * cells && ly < tilesTall * cells && !water(lx / cells, ly / cells))
                        {
                            shore.Add((new Vector2I((minX * cells) + x, (minY * cells) + y), new Vector2I((minX * cells) + lx, (minY * cells) + ly)));
                            break;
                        }
                    }
                }
            }
        }

        return shore;

        bool LandNear(int tx, int ty)
        {
            for (int y = Math.Max(0, ty - reach); y <= Math.Min(tilesTall - 1, ty + reach); y++)
            {
                for (int x = Math.Max(0, tx - reach); x <= Math.Min(tilesWide - 1, tx + reach); x++)
                {
                    if (!water(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    /// <summary>The painted cells, and every water cell beside them whose nearest land is painted; the set itself where there is none.</summary>
    internal HashSet<Vector2I> Carried(HashSet<Vector2I> painted)
    {
        HashSet<Vector2I>? carried = null;
        if (painted.Count > 0)
        {
            foreach ((Vector2I water, Vector2I land) in _shore)
            {
                if (painted.Contains(land))
                {
                    (carried ??= new HashSet<Vector2I>(painted)).Add(water);
                }
            }
        }

        return carried ?? painted;
    }

    /// <summary>Whose each water cell beside the land is, by the land nearest it, added to whose each land cell is.</summary>
    internal Dictionary<Vector2I, int> Carried(Dictionary<Vector2I, int> owners)
    {
        var carried = new Dictionary<Vector2I, int>(owners);
        foreach ((Vector2I water, Vector2I land) in _shore)
        {
            if (owners.TryGetValue(land, out int owner))
            {
                carried[water] = owner;
            }
        }

        return carried;
    }

    /// <summary>
    /// Traced loops with the drawn water taken out: the loops to fill, and the lines to draw, which stop at the bank. A loop the water does
    /// not reach is returned as it was, byte for byte. A piece holding none of the <paramref name="painted"/> cells — the far bank of a
    /// narrow river — is dropped.
    /// </summary>
    internal (List<Vector2[]> Loops, List<Vector2[]> Lines) Cut(List<Vector2[]> traced, HashSet<Vector2I> painted)
    {
        var loops = new List<Vector2[]>(traced.Count);
        var lines = new List<Vector2[]>(traced.Count);
        foreach (Vector2[] loop in traced)
        {
            List<Vector2[]> water = WaterUnder(loop);
            List<Vector2[]> dry = water.Count == 0 ? new List<Vector2[]> { loop } : Without(loop, water);
            if (dry.Count == 1 && Mathf.Abs(Mathf.Abs(Area(dry[0])) - Mathf.Abs(Area(loop))) < 1e-3f)
            {
                loops.Add(loop);
                lines.Add(loop);
                continue;
            }

            foreach (Vector2[] piece in dry)
            {
                if (Mathf.Abs(Area(piece)) >= CrumbCells && HoldsAny(piece, painted))
                {
                    loops.Add(piece);
                    lines.AddRange(OffTheBank(piece));
                }
            }
        }

        return (loops, lines);
    }

    /// <summary>The drawn water inside traced loops, as loops to fill: what a brush over the river would be refused.</summary>
    internal List<Vector2[]> WaterIn(List<Vector2[]> traced)
    {
        var wet = new List<Vector2[]>();
        foreach (Vector2[] loop in traced)
        {
            // A contour's own holes, the islands, are loops of their own, and the fill counts a point in two loops as outside.
            foreach (Vector2[] water in WaterUnder(loop))
            {
                wet.AddRange(Geometry2D.IntersectPolygons(Open(loop), water).Where(p => Mathf.Abs(Area(p)) >= CrumbCells));
            }
        }

        return wet;
    }

    /// <summary>A loop less the water: every river taken out of it, and the islands in them put back.</summary>
    private static List<Vector2[]> Without(Vector2[] loop, List<Vector2[]> water)
    {
        Vector2[] whole = Open(loop);
        var left = new List<Vector2[]> { whole };
        foreach (Vector2[] river in water.Where(w => Area(w) > 0f))
        {
            left = left.SelectMany(p => Geometry2D.ClipPolygons(p, river)).ToList();
        }

        foreach (Vector2[] island in water.Where(w => Area(w) < 0f))
        {
            left.AddRange(Geometry2D.IntersectPolygons(whole, island));
        }

        return left;
    }

    /// <summary>A closed loop without its closing repeat of the first point.</summary>
    private static Vector2[] Open(Vector2[] loop) => loop.Length > 1 && loop[0] == loop[^1] ? loop[..^1] : loop;

    /// <summary>The signed area, positive for the way <see cref="WaterUnder"/> winds a river and negative for an island in one.</summary>
    private static float Area(Vector2[] loop)
    {
        double sum = 0;
        Vector2 o = loop[0]; // from a corner of its own, so a far-off loop keeps its digits
        for (int i = 0; i < loop.Length; i++)
        {
            Vector2 a = loop[i] - o, b = loop[(i + 1) % loop.Length] - o;
            sum += ((double)a.X * b.Y) - ((double)b.X * a.Y);
        }

        return (float)(sum / 2);
    }

    /// <summary>Whether a painted cell's middle is inside a piece.</summary>
    private static bool HoldsAny(Vector2[] piece, HashSet<Vector2I> painted)
    {
        Rect2 box = BoxOf(piece);
        for (int y = Mathf.CeilToInt(box.Position.Y); y <= Mathf.FloorToInt(box.End.Y); y++)
        {
            for (int x = Mathf.CeilToInt(box.Position.X); x <= Mathf.FloorToInt(box.End.X); x++)
            {
                if (painted.Contains(new Vector2I(x, y)) && Geometry2D.IsPointInPolygon(new Vector2(x, y), piece))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Rect2 BoxOf(Vector2[] points)
    {
        Vector2 least = points[0], most = points[0];
        foreach (Vector2 p in points)
        {
            least = least.Min(p);
            most = most.Max(p);
        }

        return new Rect2(least, most - least);
    }

    /// <summary>A cut loop's outline without its stretches along the bank: open lines, or the loop closed where it meets no water.</summary>
    private List<Vector2[]> OffTheBank(Vector2[] piece)
    {
        int n = piece.Length;
        var at = new bool[n];
        for (int i = 0; i < n; i++)
        {
            at[i] = FromTheBank(piece[i]) < OnTheBank;
        }

        bool Bank(int i) => at[i % n] && at[(i + 1) % n] && FromTheBank((piece[i % n] + piece[(i + 1) % n]) / 2f) < OnTheBank;
        int first = Enumerable.Range(0, n).FirstOrDefault(Bank, -1);
        if (first < 0)
        {
            return new List<Vector2[]> { piece.Append(piece[0]).ToArray() };
        }

        var lines = new List<Vector2[]>();
        var line = new List<Vector2>();
        for (int i = first + 1; i <= first + n; i++)
        {
            if (Bank(i))
            {
                Finish();
                continue;
            }

            if (line.Count == 0)
            {
                line.Add(piece[i % n]);
            }

            line.Add(piece[(i + 1) % n]);
        }

        Finish();
        return lines;

        void Finish()
        {
            if (line.Count > 1)
            {
                lines.Add(line.ToArray());
            }

            line.Clear();
        }
    }

    /// <summary>
    /// The drawn water under a loop: the line where its share is a half, round the texels the loop lies over and closed a little outside
    /// them, by marching squares. A river winds one way and an island in it the other.
    /// </summary>
    private List<Vector2[]> WaterUnder(Vector2[] loop)
    {
        Rect2 box = BoxOf(loop);
        Vector2 from = (box.Position - _corner) / _texel, to = (box.End - _corner) / _texel;
        int x0 = Mathf.FloorToInt(from.X) - 3, y0 = Mathf.FloorToInt(from.Y) - 3;
        int wide = Mathf.CeilToInt(to.X) + 3 - x0, tall = Mathf.CeilToInt(to.Y) + 3 - y0;

        // The window's own rim is dry, so every line in it closes.
        float At(int x, int y) => x <= 0 || y <= 0 || x >= wide - 1 || y >= tall - 1 ? 0f
            : _share[(Math.Clamp(y0 + y, 0, _tall - 1) * _wide) + Math.Clamp(x0 + x, 0, _wide - 1)];

        // Each step of the line goes from one side of a square of four texels to another, always the same way round the water.
        var next = new Dictionary<int, int>();
        int Across(int x, int y) => ((y * wide) + x) * 2;
        int Down(int x, int y) => (((y * wide) + x) * 2) + 1;
        for (int y = 0; y + 1 < tall; y++)
        {
            float a = At(0, y), d = At(0, y + 1);
            for (int x = 0; x + 1 < wide; x++)
            {
                float b = At(x + 1, y), c = At(x + 1, y + 1);
                int wet = (a > 0.5f ? 1 : 0) | (b > 0.5f ? 2 : 0) | (c > 0.5f ? 4 : 0) | (d > 0.5f ? 8 : 0);
                if (wet is not (0 or 15))
                {
                    int top = Across(x, y), bottom = Across(x, y + 1), left = Down(x, y), right = Down(x + 1, y);
                    switch (wet)
                    {
                        case 1: next[top] = left; break;
                        case 2: next[right] = top; break;
                        case 3: next[right] = left; break;
                        case 4: next[bottom] = right; break;
                        case 6: next[bottom] = top; break;
                        case 7: next[bottom] = left; break;
                        case 8: next[left] = bottom; break;
                        case 9: next[top] = bottom; break;
                        case 11: next[right] = bottom; break;
                        case 12: next[left] = right; break;
                        case 13: next[top] = right; break;
                        case 14: next[left] = top; break;
                        case 5 when a + b + c + d > 2f: next[top] = right; next[bottom] = left; break;
                        case 5: next[top] = left; next[bottom] = right; break;
                        case 10 when a + b + c + d > 2f: next[left] = top; next[right] = bottom; break;
                        default: next[right] = top; next[left] = bottom; break;
                    }
                }

                (a, d) = (b, c);
            }
        }

        var loops = new List<Vector2[]>();
        for (int y = 0; y < tall && next.Count > 0; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                Follow(Across(x, y));
                Follow(Down(x, y));
            }
        }

        return loops;

        void Follow(int start)
        {
            if (!next.ContainsKey(start))
            {
                return;
            }

            var points = new List<Vector2>();
            int here = start;
            while (next.Remove(here, out int then))
            {
                points.Add(PointOn(here));
                here = then;
            }

            loops.Add(points.ToArray());
        }

        Vector2 PointOn(int side)
        {
            int x = side / 2 % wide, y = side / 2 / wide;
            bool down = side % 2 == 1;
            float p = At(x, y), q = down ? At(x, y + 1) : At(x + 1, y);
            float along = (0.5f - p) / (q - p);
            var texel = new Vector2(x0 + x + 0.5f + (down ? 0f : along), y0 + y + 0.5f + (down ? along : 0f));
            return _corner + (texel * _texel);
        }
    }
}

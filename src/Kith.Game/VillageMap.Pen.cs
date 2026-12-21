using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐⭐ The pen the animals, the birds and the dashed borders are drawn with (D1313, <c>view-speed.md §3</c>): the same fills and the same
/// antialiased strokes Godot's own <c>DrawColoredPolygon</c>, <c>DrawLine</c>, <c>DrawPolyline</c> and <c>DrawCircle</c> lay, gathered
/// into one triangle array a picture (a mesh, for the borders) instead of a canvas command — and, for a fill or a polyline, a GPU buffer made and thrown away —
/// a stroke. A duck was nine of them and Joe's Year 74 valley has eighteen ducks in view.
/// </summary>
/// <remarks>
/// ⚠️ The strokes are Godot 4.7's own geometry, corner for corner (a solid core, a feather fading to nothing round it, its own clamped
/// joins: <see cref="StrokeOf"/>), so a picture drawn with the
/// pen is the picture drawn without it; §4 has the pixels compared. ⚠️ While a picture is open (<see cref="APicture"/>) nothing may be
/// drawn past the pen: what is would land under it.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Godot's feather round an antialiased stroke, at its widest.</summary>
    private const float PenFeather = 1.25f;

    /// <summary>The sides Godot gives a filled circle.</summary>
    private const int PenDiscSides = 64;

    private readonly List<Vector2> _penPoints = new();
    private readonly List<Color> _penColours = new();
    private readonly List<int> _penCorners = new();
    private int _penDepth;

    /// <summary>One picture: everything drawn with the pen until it is disposed goes to the canvas as one array, in its order.</summary>
    private Picture APicture()
    {
        _penDepth++;
        return new Picture(this);
    }

    private readonly ref struct Picture
    {
        private readonly VillageMap _map;

        internal Picture(VillageMap map) => _map = map;

        public void Dispose()
        {
            _map._penDepth--;
            _map.LayThePen();
        }
    }

    /// <summary>What the pen holds, to the canvas — unless a picture is still open.</summary>
    private void LayThePen()
    {
        if (_penDepth > 0 || _penCorners.Count == 0)
        {
            return;
        }

        LayAPicture(LiftThePen());
    }

    /// <summary>
    /// What the pen holds, to the canvas now, even inside a picture — before something is drawn past the pen (a painting, A550), so it
    /// lies over what the pen drew before it and under what the pen draws after.
    /// </summary>
    private void PenGivesWay() => LayAPicture(LiftThePen());

    /// <summary>What the pen holds, taken off it.</summary>
    private (int[] Corners, Vector2[] Points, Color[] Colours) LiftThePen()
    {
        (int[], Vector2[], Color[]) drawn = (_penCorners.ToArray(), _penPoints.ToArray(), _penColours.ToArray());
        _penPoints.Clear();
        _penColours.Clear();
        _penCorners.Clear();
        return drawn;
    }

    private void LayAPicture((int[] Corners, Vector2[] Points, Color[] Colours) picture)
    {
        if (picture.Corners.Length > 0)
        {
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), picture.Corners, picture.Points, picture.Colours);
        }
    }

    private int PenPoint(Vector2 at, Color colour)
    {
        _penPoints.Add(at);
        _penColours.Add(colour);
        return _penPoints.Count - 1;
    }

    private void PenCorner(int a, int b, int c)
    {
        _penCorners.Add(a);
        _penCorners.Add(b);
        _penCorners.Add(c);
    }

    /// <summary>A filled shape seen whole from its own middle — every ellipse, body and triangle drawn here is.</summary>
    private void PenFill(ReadOnlySpan<Vector2> shape, Color colour)
    {
        Vector2 middle = Vector2.Zero;
        foreach (Vector2 p in shape)
        {
            middle += p;
        }

        int centre = PenPoint(middle / shape.Length, colour);
        foreach (Vector2 p in shape)
        {
            PenPoint(p, colour);
        }

        for (int i = 0; i < shape.Length; i++)
        {
            PenCorner(centre, centre + 1 + i, centre + 1 + ((i + 1) % shape.Length));
        }

        LayThePen();
    }

    private void PenDisc(Vector2 at, float radius, Color colour)
    {
        Span<Vector2> rim = stackalloc Vector2[PenDiscSides];
        for (int i = 0; i < PenDiscSides; i++)
        {
            float a = i * Mathf.Tau / PenDiscSides;
            rim[i] = at + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }

        PenFill(rim, colour);
    }

    /// <summary>
    /// How wide Godot 4.7 lays a stroke of <paramref name="width"/>, measured from its own at 69 px a unit: the solid core — half the width for a
    /// thin one, the width less half a feather for a thick one, and between the two from 2.5 to 5 — and the feather outside it.
    /// </summary>
    internal static (float Core, float Feather) StrokeOf(float width) => (
        Mathf.Lerp(width / 2f, width - (PenFeather / 2f), Mathf.Clamp((width - 2.5f) / 2.5f, 0f, 1f)),
        Mathf.Min(PenFeather, width * PenFeather / 2f));

    /// <summary>Godot's antialiased line: its core, and a feather on each side, each end and each corner.</summary>
    private void PenLine(Vector2 from, Vector2 to, Color colour, float width)
    {
        Color clear = colour with { A = 0f };
        Vector2 along = (from - to).Normalized();
        Vector2 across = new(along.Y, -along.X);
        (float core, float feather) = StrokeOf(width);
        Vector2 half = across * (core * 0.5f), side = across * feather, end = along * feather;
        Vector2 fl = from + half, fr = from - half, tl = to + half, tr = to - half;

        Quad(fl, fr, tr, tl, colour, colour, colour, colour);
        Quad(fl, fl + side, tl + side, tl, colour, clear, clear, colour);
        Quad(fr, fr - side, tr - side, tr, colour, clear, clear, colour);
        Quad(fl, fl + end, fr + end, fr, colour, clear, clear, colour);
        Quad(tl, tl - end, tr - end, tr, colour, clear, clear, colour);
        Quad(fl, fl + end, fl + end + side, fl + side, colour, clear, clear, clear);
        Quad(fr, fr + end, fr + end - side, fr - side, colour, clear, clear, clear);
        Quad(tl, tl - end, tl - end + side, tl + side, colour, clear, clear, clear);
        Quad(tr, tr - end, tr - end - side, tr - side, colour, clear, clear, clear);
        LayThePen();
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int first = _penPoints.Count;
        _penPoints.AddRange([a, b, c, d]);
        _penColours.AddRange([ca, cb, cc, cd]);
        _penCorners.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    /// <summary>Godot's antialiased polyline: one strip joined at its corners with the feather outside it, closed when its ends meet.</summary>
    private void PenStroke(ReadOnlySpan<Vector2> points, Color colour, float width)
    {
        int n = points.Length;
        if (n < 2)
        {
            return;
        }

        Color clear = colour with { A = 0f };
        (float core, float feather) = StrokeOf(width);
        bool closed = points[0].IsEqualApprox(points[n - 1]);
        Vector2 firstWay = Vector2.Zero, lastWay = Vector2.Zero;
        for (int i = 1; i < n; i++)
        {
            Vector2 way = (points[i] - points[i - 1]).Normalized();
            if (!way.IsZeroApprox())
            {
                firstWay = firstWay.IsZeroApprox() ? way : firstWay;
                lastWay = way;
            }
        }

        Vector2 before = closed ? lastWay : firstWay;
        int was = -1;
        for (int i = 0; i < n; i++)
        {
            Vector2 way = i == n - 1 ? (closed ? firstWay : before) : (points[i + 1] - points[i]).Normalized();
            if (way.IsZeroApprox())
            {
                way = before;
            }

            Vector2 join = PenJoin(way, before);
            Vector2 half = join * (core * 0.5f), side = join * feather;
            int left = PenPoint(points[i] + half, colour);
            PenPoint(points[i] - half, colour);
            PenPoint(points[i] + half + side, clear);
            PenPoint(points[i] - half - side, clear);
            if (was >= 0)
            {
                // the core, then the feather to its left and its right: each a strip of two triangles a segment
                PenCorner(was, was + 1, left);
                PenCorner(was + 1, left, left + 1);
                PenCorner(was, was + 2, left);
                PenCorner(was + 2, left, left + 2);
                PenCorner(was + 1, was + 3, left + 1);
                PenCorner(was + 3, left + 1, left + 3);
            }

            if (!closed && (i == 0 || i == n - 1))
            {
                Vector2 end = way * (i == 0 ? -feather : feather);
                Vector2 l = points[i] + half, r = points[i] - half;
                Quad(l, l + end, r + end, r, colour, clear, clear, colour);
                Quad(l, l + end, l + end + side, l + side, colour, clear, clear, clear);
                Quad(r, r + end, r + end - side, r - side, colour, clear, clear, clear);
            }

            was = left;
            before = way;
        }

        LayThePen();
    }

    /// <summary>The way across a stroke where one segment meets the next, long enough that both keep their width — Godot's, never past 3.</summary>
    private static Vector2 PenJoin(Vector2 way, Vector2 before)
    {
        Vector2 square = new(way.Y, -way.X);
        if (way.IsEqualApprox(before))
        {
            return square;
        }

        Vector2 bisector = (before - way).Normalized();
        float sine = bisector.Cross(before);
        return Mathf.IsZeroApprox(sine) ? square : bisector * Mathf.Clamp(1f / sine, -3f, 3f);
    }

    /// <summary>Godot's arc: a polyline through <paramref name="points"/> points of it.</summary>
    private void PenArc(Vector2 centre, float radius, float from, float to, int points, Color colour, float width)
    {
        Span<Vector2> line = stackalloc Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float a = from + (i / (points - 1f) * (to - from));
            line[i] = centre + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }

        PenStroke(line, colour, width);
    }
}

using System.Globalization;
using Godot;

namespace Kith.Game;

// The Records window's drawn pieces (A450, `specs/records-window-art.md`): the charts, the founder's ring and flourish, the marks
// for everyone since, a shelf's bar, the plain silhouette and the standing's mark. Each is drawn when it is given new values — a
// Control redraws on a change of size or a QueueRedraw, never asked anything per frame — in the window's own inks (`UiLook`).

/// <summary>One line on a records chart: its name, written at its right end, its ink, and its points placed by the tick counted.</summary>
internal sealed record RecordsSeries(string Name, Color Ink, (ulong Tick, float Value)[] Points);

/// <summary>
/// A records chart (art spec §5): lines placed by the tick each point was counted — so people and food line up year for year —
/// three gridlines with their values (0, half, a round top), each line's name at its right end, year ticks at the foot; a
/// stretch before a record was kept hatched and said; and, for brought in and eaten, the stretch between them shaded.
/// </summary>
internal sealed partial class RecordsLineChart : Control
{
    public IReadOnlyList<RecordsSeries> Lines { get; set; } = Array.Empty<RecordsSeries>();
    public ulong From { get; set; }
    public ulong To { get; set; }
    public int TicksPerYear { get; set; } = 1;

    /// <summary>The tick a record began, when after <see cref="From"/>: the stretch before it is hatched with <see cref="NoRecord"/>.</summary>
    public ulong NoRecordUntil { get; set; }

    public string NoRecord { get; set; } = string.Empty;

    /// <summary>Shade between the two lines: green where the first leads, red where the second does (art spec §5.2).</summary>
    public bool ShadeBetween { get; set; }

    public bool YearTicks { get; set; } = true;

    /// <summary>The room at the left for the gridlines' values, and at the right for the lines' names.</summary>
    internal const float Left = 52f, Right = 120f;

    /// <summary>The top gridline's value — the most drawn, rounded up to a plain number (never an axis maximum shown as a headline).</summary>
    public float Top { get; private set; } = 1f;

    private float X(ulong tick) =>
        Left + ((Size.X - Left - Right) * (float)((double)(tick - System.Math.Min(tick, From)) / System.Math.Max(1UL, To - From)));

    public override void _Draw()
    {
        Font figures = UiLook.ReadingFace;
        Font words = GetThemeFont("font", "Label");
        float foot = YearTicks ? 18f : 4f, top = 6f, floor = Size.Y - foot, wide = Size.X - Left - Right;
        float most = 1f;
        foreach (RecordsSeries s in Lines)
        {
            foreach ((ulong _, float v) in s.Points)
            {
                most = Mathf.Max(most, v);
            }
        }

        Top = RoundTop(most);
        float Y(float v) => floor - ((floor - top) * v / Top);

        Color grid = UiLook.Faint * new Color(1, 1, 1, 0.35f);
        foreach (float g in new[] { 0f, Top / 2f, Top })
        {
            DrawLine(new Vector2(Left, Y(g)), new Vector2(Left + wide, Y(g)), grid, 1f);
            DrawString(figures, new Vector2(0, Y(g) + 5f), g.ToString("N0", CultureInfo.InvariantCulture), HorizontalAlignment.Right, Left - 8f, 12, UiLook.Faint);
        }

        if (NoRecordUntil > From)
        {
            Hatched(Left, X(NoRecordUntil), top, floor, grid, words);
        }

        if (ShadeBetween)
        {
            Shaded(Y);
        }

        var ends = new List<(float Y, RecordsSeries S)>();
        foreach (RecordsSeries s in Lines)
        {
            if (s.Points.Length >= 2)
            {
                DrawPolyline(s.Points.Select(p => new Vector2(X(p.Tick), Y(p.Value))).ToArray(), s.Ink, 1.8f, true);
            }
            else if (s.Points.Length == 1)
            {
                DrawCircle(new Vector2(X(s.Points[0].Tick), Y(s.Points[0].Value)), 2.5f, s.Ink);
            }

            if (s.Points.Length > 0)
            {
                ends.Add((Y(s.Points[^1].Value), s));
            }
        }

        // Each name at its line's right end, nudged down so two that end together never overprint.
        ends.Sort((p, q) => p.Y.CompareTo(q.Y));
        float last = -100f;
        foreach ((float y, RecordsSeries s) in ends)
        {
            float at = Mathf.Max(y + 5f, last + 15f);
            DrawString(words, new Vector2(Left + wide + 8f, at), s.Name, HorizontalAlignment.Left, Right - 8f, 15, s.Ink);
            last = at;
        }

        DrawLine(new Vector2(Left, floor), new Vector2(Left + wide, floor), UiLook.Faint, 1f);
        if (YearTicks)
        {
            int perYear = System.Math.Max(1, TicksPerYear);
            int first = (int)(From / (ulong)perYear) + 1, lastYear = (int)(To / (ulong)perYear) + 1;
            int step = System.Math.Max(1, (lastYear - first) / 5);
            for (int year = first; year <= lastYear; year += step)
            {
                ulong at = (ulong)(year - 1) * (ulong)perYear;
                if (at < From)
                {
                    continue;
                }

                float x = X(at);
                DrawLine(new Vector2(x, floor), new Vector2(x, floor + 4f), UiLook.Faint, 1f);
                DrawString(words, new Vector2(x - 40f, Size.Y - 1f), $"Year {year}", HorizontalAlignment.Center, 80f, 13, UiLook.Faint);
            }
        }
    }

    private void Hatched(float x0, float x1, float top, float floor, Color ink, Font words)
    {
        DrawRect(new Rect2(x0, top, x1 - x0, floor - top), UiLook.Empty);
        float mid = (top + floor) / 2f;
        bool said = x1 - x0 > 140f && NoRecord.Length > 0;
        if (!said)
        {
            HatchIn(new Rect2(x0, top, x1 - x0, floor - top), ink);
            return;
        }

        // The words sit in a clear gap in the hatching (the window has no opaque paper ink to back them with).
        float tw = words.GetStringSize(NoRecord, HorizontalAlignment.Left, -1, 13).X + 16f;
        float gx = x0 + ((x1 - x0 - tw) / 2f);
        HatchIn(new Rect2(x0, top, x1 - x0, mid - 10f - top), ink);
        HatchIn(new Rect2(x0, mid + 10f, x1 - x0, floor - mid - 10f), ink);
        HatchIn(new Rect2(x0, mid - 10f, gx - x0, 20f), ink);
        HatchIn(new Rect2(gx + tw, mid - 10f, x1 - gx - tw, 20f), ink);
        DrawString(words, new Vector2(x0, mid + 5f), NoRecord, HorizontalAlignment.Center, x1 - x0, 13, UiLook.Faint);
    }

    /// <summary>Hatch a rectangle at 45°, the lines on one grid across the chart so the pieces of a gapped stretch meet.</summary>
    private void HatchIn(Rect2 r, Color ink)
    {
        if (r.Size.X <= 0f || r.Size.Y <= 0f)
        {
            return;
        }

        const float gap = 9f;
        float x0 = r.Position.X, x1 = r.End.X, y0 = r.Position.Y, y1 = r.End.Y;

        // Lines x + y = k: from k = x0 + y0 to x1 + y1, each clipped to the rectangle.
        for (float k = Mathf.Ceil((x0 + y0) / gap) * gap; k <= x1 + y1; k += gap)
        {
            float ax = Mathf.Max(x0, k - y1), bx = Mathf.Min(x1, k - y0);
            if (bx > ax)
            {
                DrawLine(new Vector2(ax, k - ax), new Vector2(bx, k - bx), ink, 1f);
            }
        }
    }

    private void Shaded(System.Func<float, float> y)
    {
        if (Lines.Count != 2 || Lines[0].Points.Length < 2 || Lines[0].Points.Length != Lines[1].Points.Length)
        {
            return;
        }

        Vector2 At((ulong Tick, float Value) p) => new(X(p.Tick), y(p.Value));
        var leads = new Color(UiLook.Known, 0.28f);
        var falls = new Color(UiLook.Refused, 0.28f);
        foreach ((Vector2[] shape, bool firstLeads) in ShadedPieces(Lines[0].Points.Select(At).ToArray(), Lines[1].Points.Select(At).ToArray()))
        {
            DrawColoredPolygon(shape, firstLeads ? leads : falls);
        }
    }

    /// <summary>
    /// The stretches between two lines as polygons Godot can fill, each with whether the first line leads there (is higher on the
    /// screen). Both lines have a point at the same x.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>NEVER A SHAPE WITH NO ROOM IN IT</b> (D1312): where the two lines run together, or all but, there is nothing between
    /// them to fill, and Godot printed <i>Invalid polygon data, triangulation failed</i> for it — 16 times in one evening of Joe's
    /// (A433's trap). A stretch that only meets at one end is a triangle with a corner said twice, which it fills.
    /// </remarks>
    internal static List<(Vector2[] Shape, bool FirstLeads)> ShadedPieces(Vector2[] a, Vector2[] b)
    {
        var pieces = new List<(Vector2[], bool)>();
        for (int i = 0; i + 1 < a.Length; i++)
        {
            float d0 = b[i].Y - a[i].Y, d1 = b[i + 1].Y - a[i + 1].Y;
            if (d0 * d1 >= 0)
            {
                Add(d0 + d1 >= 0, a[i], a[i + 1], b[i + 1], b[i]);
                continue;
            }

            // The lines cross between two counts: each side of the crossing takes its own shade.
            Vector2 cross = a[i].Lerp(a[i + 1], d0 / (d0 - d1));
            Add(d0 >= 0, a[i], cross, b[i]);
            Add(d1 >= 0, cross, a[i + 1], b[i + 1]);
        }

        return pieces;

        void Add(bool firstLeads, params Vector2[] shape)
        {
            float twice = 0f;
            for (int i = 0; i < shape.Length; i++)
            {
                twice += (shape[i] - shape[0]).Cross(shape[(i + 1) % shape.Length] - shape[0]);
            }

            if (Mathf.Abs(twice) / 2f >= NoRoom)
            {
                pieces.Add((shape, firstLeads));
            }
        }
    }

    /// <summary>A shape smaller than this, in square pixels, is nothing to see.</summary>
    private const float NoRoom = 0.02f;

    /// <summary>The most drawn, rounded up to a plain number — 1, 1.2, 1.5, 2, 2.5, 3, 4, 5, 6, 8 or 10 of its power of ten.</summary>
    internal static float RoundTop(float most)
    {
        float power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log(Mathf.Max(1f, most)) / Mathf.Log(10f)));
        foreach (float m in new[] { 1f, 1.2f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 6f, 8f, 10f })
        {
            if (m * power >= most)
            {
                return m * power;
            }
        }

        return most;
    }
}

/// <summary>Each year's comings (up, green) and goings (down, red), on the people chart's years and under it (art spec §5.1).</summary>
internal sealed partial class RecordsComingsAndGoings : Control
{
    public (int Year, int Up, int Down)[] Years { get; set; } = Array.Empty<(int, int, int)>();
    public ulong From { get; set; }
    public ulong To { get; set; }
    public int TicksPerYear { get; set; } = 1;

    public override void _Draw()
    {
        Font words = GetThemeFont("font", "Label");
        float left = RecordsLineChart.Left, wide = Size.X - left - RecordsLineChart.Right, mid = Size.Y / 2f;
        DrawString(words, new Vector2(0, mid - 4f), "came", HorizontalAlignment.Right, left - 8f, 13, UiLook.Faint);
        DrawString(words, new Vector2(0, mid + 13f), "went", HorizontalAlignment.Right, left - 8f, 13, UiLook.Faint);
        DrawLine(new Vector2(left, mid), new Vector2(left + wide, mid), UiLook.Faint, 1f);
        int most = 1;
        foreach ((int _, int up, int down) in Years)
        {
            most = System.Math.Max(most, System.Math.Max(up, down));
        }

        int perYear = System.Math.Max(1, TicksPerYear);
        double span = System.Math.Max(1UL, To - From);
        float bar = Mathf.Clamp((float)(wide * perYear / span) * 0.5f, 2f, 12f);
        foreach ((int year, int up, int down) in Years)
        {
            ulong at = System.Math.Max(From, ((ulong)(year - 1) * (ulong)perYear) + ((ulong)perYear / 2));
            float x = left + (wide * (float)((at - From) / span));
            float hu = (mid - 3f) * up / most, hd = (mid - 3f) * down / most;
            DrawRect(new Rect2(x - (bar / 2f), mid - hu, bar, hu), UiLook.Known);
            DrawRect(new Rect2(x - (bar / 2f), mid, bar, hd), UiLook.Refused);
        }

        DrawString(words, new Vector2(left + wide + 8f, mid - 4f), "born or came", HorizontalAlignment.Left, RecordsLineChart.Right, 13, UiLook.Known);
        DrawString(words, new Vector2(left + wide + 8f, mid + 13f), "died or left", HorizontalAlignment.Left, RecordsLineChart.Right, 13, UiLook.Refused);
    }
}

/// <summary>A founder's ring with their trade's painted icon in it (art spec §2) — no villager has a portrait.</summary>
internal sealed partial class RecordsMedallion : Control
{
    public Texture2D? Icon { get; set; }

    public override void _Draw()
    {
        var c = new Vector2(Size.X / 2f, Size.Y / 2f);
        float r = (Size.Y / 2f) - 3f;
        Rect2 Middle(float side) => new(c - (Vector2.One * side / 2f), Vector2.One * side);
        UiLook.DrawMark(this, "ring_ground", Middle(r * 1.9f));
        UiLook.DrawMark(this, "portrait_ring", Middle(Size.Y * 1.14f)); // the penwork every portrait wears
        if (Icon is not null)
        {
            float side = r * 1.15f;
            DrawTextureRect(Icon, new Rect2(c - new Vector2(side / 2f, side / 2f), new Vector2(side, side)), false);
        }
    }
}

/// <summary>The pen flourish under a founder's dates.</summary>
internal sealed partial class RecordsFlourish : Control
{
    public override void _Draw()
    {
        float wide = Mathf.Min(Size.X - 12f, 140f); // ten times its height, as painted
        UiLook.DrawMark(this, "records_flourish", new Rect2((Size.X - wide) / 2f, (Size.Y / 2f) - (wide / 20f), wide, wide / 10f));
    }
}

/// <summary>A small figure for every soul since the founders — inked for the living, faded for the gone (art spec §2).</summary>
internal sealed partial class RecordsEveryoneSince : Control
{
    public int Alive { get; set; }
    public int Gone { get; set; }

    internal const float Step = 9f, RowTall = 22f;

    internal static int RowsFor(int people, float wide) => (people + PerRow(wide) - 1) / PerRow(wide);

    private static int PerRow(float wide) => System.Math.Max(1, (int)(wide / Step));

    public override void _Draw()
    {
        int all = Alive + Gone, perRow = PerRow(Size.X);
        float x0 = (Size.X - (System.Math.Min(all, perRow) * Step)) / 2f;
        for (int i = 0; i < all; i++)
        {
            // A crowd's mix and nothing more: which figure stands where says nothing about who it is.
            string figure = (i * 7 % 5) switch { 0 or 3 => "soul_man", 1 or 4 => "soul_woman", _ => "soul_child" };
            UiLook.DrawMark(this, figure, new Rect2(x0 + ((i % perRow) * Step), (i / perRow) * RowTall, Step, RowTall), i < Alive ? UiLook.Text : UiLook.Ghost with { A = 0.42f });
        }
    }
}

/// <summary>A shelf's share met, beside its heading (art spec §3): the share bars' trough and paint.</summary>
internal sealed partial class RecordsShelfBar : Control
{
    public float Share { get; set; }

    public override void _Draw()
    {
        const float tall = 12f;
        float y = (Size.Y - tall) / 2f;
        DrawStyleBox(UiLook.Bar(fill: false), new Rect2(0, y, Size.X, tall));
        if (Share > 0f)
        {
            DrawStyleBox(UiLook.Bar(fill: true), new Rect2(0, y, Mathf.Max(10f, Size.X * Mathf.Clamp(Share, 0f, 1f)), tall));
        }
    }
}

/// <summary>One plain silhouette for whatever is not met yet — a house, or a sack for a field or beast — so no shape is given away.</summary>
internal sealed partial class RecordsSilhouette : Control
{
    public bool Sheaf { get; set; }

    public override void _Draw()
    {
        var c = new Vector2(Size.X / 2f, Size.Y / 2f);
        UiLook.DrawMark(this, Sheaf ? "unmet_field" : "unmet_building", new Rect2(c - new Vector2(23f, 23f), new Vector2(46f, 46f)));
    }
}

/// <summary>
/// ⭐ A standing's shape, so it is never carried by colour alone (art spec §4.1): a full seal, secure; a ring half filled,
/// exposed; a cross, lost; a dash, not worked out yet. Painted, a third larger than its room (A643).
/// </summary>
internal sealed partial class RecordsStandingMark : Control
{
    public Main.Standing Kind { get; set; }

    internal static Color InkOf(Main.Standing standing) => standing switch
    {
        Main.Standing.Secure => UiLook.Known,
        Main.Standing.Exposed => UiLook.Warned,
        Main.Standing.Lost => UiLook.Refused,
        _ => UiLook.Ghost,
    };

    public override void _Draw()
    {
        var c = new Vector2(Size.X / 2f, Size.Y / 2f);
        string mark = Kind switch
        {
            Main.Standing.Secure => "standing_secure",
            Main.Standing.Exposed => "standing_exposed",
            Main.Standing.Lost => "standing_lost",
            _ => "standing_unknown",
        };
        Vector2 side = Vector2.One * (Mathf.Min(Size.X, Size.Y) * 1.3f);
        UiLook.DrawMark(this, mark, new Rect2(c - (side / 2f), side));
    }
}

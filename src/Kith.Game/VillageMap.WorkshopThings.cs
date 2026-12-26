using Godot;

namespace Kith.Game;

/// <summary>A thing painted on the rarer workshops' sheet (A650, A651; <c>awaiting-paint.md §10</c>).</summary>
internal enum WorkshopThing
{
    Oven,
    LitOven,
    OreHeap,
    Tub,
    FullTub,
    Rails,
    Cloth,
    IdleLine,
    Bale,
    Flagstones,

    // The six herbs' beds, in HerbBedColours' order.
    Sage,
    Lavender,
    Calendula,
    Yarrow,
    Mint,
    Borage,
    BareBed,
    SeededBed,
    Peg,
    SteppingStones,
    WovenFence,
    HungRack,
    EmptyRack,
    Shelf,
    Jar,
    SheetLine,
    WardBoards,
    Bed,
    Blanket,
    FoldedBlanket,
    Face,
    Hair,
    Flush,
    DampCloth,
    Stool,
}

/// <remarks>
/// ⭐⭐ WHAT STANDS IN THE RARER WORKSHOPS' YARDS, PAINTED, THE FIRST SIX (A651; Joe's <i>"A for all"</i> to the mocks of A650;
/// <c>awaiting-paint.md §10</c>): the mine's tub, rails and ore; the bakery's oven, its fire seen only while it bakes; the tailor's cloth
/// and wool; the library's and the town hall's flagstones; the herbalist's garden, standing and going up; the infirmary's ward, its beds
/// and its sheets — and with the bed, the picture over a sick house (<c>VillageMap.Sickroom.cs</c>). Each is laid as textured quads in its
/// building's frame, once, never a frame. The blankets and the faces are painted pale and take their own colour here.
/// </remarks>
public partial class VillageMap
{
    internal const string WorkshopThingsAt = "res://textures/buildings/workshop_things.png";

    /// <summary>The rarer workshops' sheet, its side in pixels.</summary>
    internal const float WorkshopSheet = 1024f;

    /// <summary>How long and how deep the ward's painted boards lie before they repeat, in tiles.</summary>
    internal const float WardBoardsLong = 1f, WardBoardsDeep = 0.39f;

    /// <summary>The stones in the painted path.</summary>
    private const int PathStones = 9;

    /// <summary>Each thing's box on the sheet, in its pixels: none touches the sheet's edge or another, so neither shows beside it.</summary>
    internal static Rect2 WorkshopThingBox(WorkshopThing thing) => thing switch
    {
        WorkshopThing.Oven => new Rect2(756, 8, 220, 240),
        WorkshopThing.LitOven => new Rect2(528, 8, 220, 240),
        WorkshopThing.OreHeap => new Rect2(820, 624, 180, 140),
        WorkshopThing.Tub => new Rect2(820, 504, 146, 112),
        WorkshopThing.FullTub => new Rect2(868, 815, 146, 114),
        WorkshopThing.Rails => new Rect2(294, 605, 220, 96),
        WorkshopThing.Cloth => new Rect2(294, 709, 340, 108),
        WorkshopThing.IdleLine => new Rect2(642, 772, 340, 35),
        WorkshopThing.Bale => new Rect2(642, 654, 104, 67),
        WorkshopThing.Flagstones => new Rect2(8, 216, 350, 165),
        WorkshopThing.Sage => new Rect2(296, 914, 278, 81),
        WorkshopThing.Lavender => new Rect2(8, 921, 280, 81),
        WorkshopThing.Calendula => new Rect2(8, 832, 278, 81),
        WorkshopThing.Yarrow => new Rect2(8, 743, 278, 81),
        WorkshopThing.Mint => new Rect2(582, 914, 278, 81),
        WorkshopThing.Borage => new Rect2(580, 825, 278, 81),
        WorkshopThing.BareBed => new Rect2(294, 825, 278, 81),
        WorkshopThing.SeededBed => new Rect2(8, 654, 278, 81),
        WorkshopThing.Peg => new Rect2(522, 654, 50, 46),
        WorkshopThing.SteppingStones => new Rect2(8, 527, 490, 70),
        WorkshopThing.WovenFence => new Rect2(8, 605, 180, 27),
        WorkshopThing.HungRack => new Rect2(8, 389, 254, 130),
        WorkshopThing.EmptyRack => new Rect2(634, 366, 254, 130),
        WorkshopThing.Shelf => new Rect2(824, 256, 180, 90),
        WorkshopThing.Jar => new Rect2(506, 524, 60, 56),
        WorkshopThing.SheetLine => new Rect2(366, 256, 450, 102),
        WorkshopThing.WardBoards => new Rect2(8, 8, 512, 200),
        WorkshopThing.Bed => new Rect2(366, 366, 260, 150),
        WorkshopThing.Blanket => new Rect2(634, 504, 178, 142),
        WorkshopThing.FoldedBlanket => new Rect2(896, 354, 66, 134),
        WorkshopThing.Face => new Rect2(932, 937, 60, 58),
        WorkshopThing.Hair => new Rect2(868, 937, 56, 56),
        WorkshopThing.Flush => new Rect2(984, 8, 30, 48),
        WorkshopThing.DampCloth => new Rect2(974, 354, 40, 74),
        _ => new Rect2(522, 588, 60, 58),
    };

    /// <summary>
    /// One of the rarer workshops' things about <paramref name="at"/>, <paramref name="perLong"/> of the sheet's pixels to a tile along it
    /// and <paramref name="perShort"/> across (the same, when none is given); of its length only the first <paramref name="share"/>, laid where the whole would have it.
    /// </summary>
    private static void WorkshopQuad(YardKit k, string part, WorkshopThing thing, Vector2 at, float turn, float perLong, float perShort = 0f, Color? tint = null, float share = 1f)
    {
        Rect2 box = WorkshopThingBox(thing);
        float halfLong = box.Size.X / 2f / perLong;
        PaintedQuad(k, part, RoofMaterial.WorkshopThings, new Rect2(box.Position / WorkshopSheet, new Vector2(box.Size.X * share, box.Size.Y) / WorkshopSheet),
            Tn(at, halfLong * (share - 1f), 0f, turn), halfLong * share, box.Size.Y / 2f / (perShort > 0f ? perShort : perLong), turn, tint ?? Colors.White);
    }

    // ------------------------------------------------------------------ the mine

    /// <summary>Iron rails on timber sleepers across the yard, the tub on them; ore in the tub and in a loose heap only while the mine works.</summary>
    private static void MineYard(YardKit k, YardLayout l, bool working)
    {
        if (working)
        {
            Vector2 heap = l.P(0f, -0.4f);
            k.Shade("ore shadow", Oval(heap, 0.17f, 0.15f, 0f, 14), 0.35f);
            WorkshopQuad(k, "ore", WorkshopThing.OreHeap, heap, 0f, 480f);
        }

        Vector2 from = l.P(-1f, 0.6f), to = l.P(1f, 0.6f), tub = l.P(0.3f, 0.6f);
        WorkshopQuad(k, "rails", WorkshopThing.Rails, from.Lerp(to, 0.5f), (to - from).Angle(), 214f / from.DistanceTo(to), 525f);
        k.Shade("tub shadow", Box(tub, 0.26f, 0.18f, l.Turn), 0.4f);
        WorkshopQuad(k, working ? "full tub" : "tub", working ? WorkshopThing.FullTub : WorkshopThing.Tub, tub, l.Turn, 505f);
    }

    // ------------------------------------------------------------------ the bakery

    /// <summary>The clay oven in its ring of stones, <paramref name="r"/> to the ring; the fire in its mouth only while the bakery works.</summary>
    private static void Oven(YardKit k, Vector2 at, float r, bool lit)
    {
        k.Shade("oven shadow", Oval(at, r, r, 0f, 16), 0.5f);
        WorkshopQuad(k, lit ? "lit oven" : "oven", lit ? WorkshopThing.LitOven : WorkshopThing.Oven, at + new Vector2(0f, 0.12f * r), 0f, 98f / r);
    }

    // ------------------------------------------------------------------ the tailor

    /// <summary>Three dyed lengths hung on a line between two posts, or the line bare.</summary>
    private static void ClothLine(YardKit k, Vector2 from, Vector2 to, bool cloth)
    {
        float turn = (to - from).Angle(), length = from.DistanceTo(to), per = 306f / length;
        Vector2 middle = from.Lerp(to, 0.5f);
        if (!cloth)
        {
            WorkshopQuad(k, "cloth line", WorkshopThing.IdleLine, middle, turn, per);
            return;
        }

        k.Shade("cloth shadow", Box(Tn(middle, 0f, 0.075f, turn), length * 0.92f, 0.15f, turn), 0.3f);
        WorkshopQuad(k, "cloth", WorkshopThing.Cloth, Tn(middle, 0f, 33f / per, turn), turn, per);
    }

    /// <summary>Wool in tied sacks, one behind another from <paramref name="at"/> along <paramref name="way"/>, each lying across it.</summary>
    private static void Bales(YardKit k, Vector2 at, Vector2 way, int count)
    {
        float turn = way.Angle() + (Mathf.Pi / 2f);
        for (int i = 0; i < count; i++)
        {
            Vector2 c = at + (way * (i * 0.13f));
            k.Shade("bale shadow", Box(c, 0.16f, 0.11f, turn), 0.3f);
            WorkshopQuad(k, "bale", WorkshopThing.Bale, c, turn, 565f);
        }
    }

    // ------------------------------------------------------------------ the library and the town hall

    /// <summary>Cut flagstones, grass in the joints: whole paintings laid side by side to fill it, every other one turned about.</summary>
    private static void Paving(YardKit k, Vector2 at, float halfLong, float halfShort, float turn)
    {
        if (halfShort > halfLong)
        {
            (halfLong, halfShort) = (halfShort, halfLong);
            turn += Mathf.Pi / 2f;
        }

        int along = Math.Max(1, Mathf.RoundToInt(2f * halfLong / 0.66f)), down = Math.Max(1, Mathf.RoundToInt(2f * halfShort / 0.31f));
        float wide = 2f * halfLong / along, deep = 2f * halfShort / down;
        for (int i = 0; i < along; i++)
        {
            for (int j = 0; j < down; j++)
            {
                Vector2 middle = Tn(at, -halfLong + ((i + 0.5f) * wide), -halfShort + ((j + 0.5f) * deep), turn);
                WorkshopQuad(k, "paving", WorkshopThing.Flagstones, middle, turn + ((i + j) % 2 * Mathf.Pi), 344f / wide, 160f / deep);
            }
        }
    }

    // ------------------------------------------------------------------ the herbalist

    /// <summary>The stepping stones from the gate to the door, or the first <paramref name="stones"/> of them, laid from the gate.</summary>
    private static void HerbPath(YardKit k, YardLayout l, float pathAt, int stones = PathStones)
    {
        // The painting: its stones 53.5 pixels apart, the first 31 from its end; cut halfway between two.
        float share = stones >= PathStones ? 1f : (57.75f + (53.5f * (stones - 1))) / WorkshopThingBox(WorkshopThing.SteppingStones).Size.X;
        WorkshopQuad(k, "garden path", WorkshopThing.SteppingStones, l.P(pathAt, 0f), l.Turn + (Mathf.Pi / 2f), 482f / (l.YardShort * 2f), 480f, share: share);
    }

    /// <summary>A raised bed in boards, <paramref name="what"/> in it, or the first <paramref name="share"/> of it.</summary>
    private static void HerbBed(YardKit k, string part, WorkshopThing what, Vector2 at, float turn, float length, float share = 1f) =>
        WorkshopQuad(k, part, what, at, turn, 266f / length, 505f, share: share);

    /// <summary>The garden's woven fence, its first <paramref name="woven"/> share, whole panels from the gate round.</summary>
    private static void HerbWattle(YardKit k, (Vector2 From, Vector2 To)[] runs, float woven = 1f)
    {
        static int Panels((Vector2 From, Vector2 To) run) => Math.Max(1, Mathf.RoundToInt(run.From.DistanceTo(run.To) / 0.36f));

        int left = Mathf.CeilToInt((woven * runs.Sum(Panels)) - 1e-3f);
        foreach ((Vector2 From, Vector2 To) run in runs)
        {
            int panels = Panels(run);
            for (int i = 0; i < panels && left > 0; i++, left--)
            {
                WorkshopQuad(k, "wattle", WorkshopThing.WovenFence, run.From.Lerp(run.To, (i + 0.5f) / panels), (run.To - run.From).Angle(), 172f / (run.From.DistanceTo(run.To) / panels), 575f);
            }
        }
    }

    /// <summary>Herbs drying in bunches from a rail by the wall; the rail bare until the hut stands.</summary>
    private static void HerbRack(YardKit k, Vector2 at, float turn, float length, bool hung) =>
        WorkshopQuad(k, hung ? "drying rack hung" : "drying rack", hung ? WorkshopThing.HungRack : WorkshopThing.EmptyRack, Tn(at, 0f, 0.07f, turn), turn, 236f / length, 550f);

    /// <summary>The remedies, at a hut or an infirmary: <paramref name="jars"/> clay jars on a shelf by the door, two abreast; none, no shelf.</summary>
    private static void RemedyShelf(YardKit k, Vector2 at, float turn, int jars)
    {
        if (jars == 0)
        {
            return;
        }

        int pairs = (jars + 1) / 2;
        float wide = (0.1f * pairs) + 0.06f;
        k.Shade("remedy shelf shadow", Box(at, wide, 0.17f, turn), 0.35f);
        WorkshopQuad(k, "remedy shelf", WorkshopThing.Shelf, at, turn, 172f / wide, 480f);
        for (int i = 0; i < jars; i++)
        {
            WorkshopQuad(k, "remedy", WorkshopThing.Jar, Tn(at, (-0.05f * (pairs - 1)) + (0.1f * (i / 2)), (i % 2 == 0) ? -0.04f : 0.04f, turn), 0f, 575f);
        }
    }

    // ------------------------------------------------------------------ the infirmary

    /// <summary>The ward's sheets drying on a line, about the middle of <paramref name="from"/> to <paramref name="to"/>.</summary>
    private static void WardSheets(YardKit k, Vector2 from, Vector2 to)
    {
        float turn = (to - from).Angle();
        Vector2 middle = from.Lerp(to, 0.5f);
        k.Shade("sheet shadow", Box(Tn(middle, 0f, 0.09f, turn), 0.78f, 0.17f, turn), 0.25f);
        WorkshopQuad(k, "sheet", WorkshopThing.SheetLine, Tn(middle, 0f, 0.06f, turn), turn, 525f);
    }

    /// <summary>
    /// A floor of the ward's boards, any convex <paramref name="shape"/> of it, the boards along <paramref name="along"/> and counted from
    /// <paramref name="middle"/>: cut where the painting repeats, so they run on across a ward of several pieces.
    /// </summary>
    private static void WardBoards(YardKit k, string part, Vector2[] shape, Vector2 middle, Vector2 along)
    {
        Vector2 across = new(-along.Y, along.X);
        Vector2[] own = shape.Select(p => new Vector2((p - middle).Dot(along), (p - middle).Dot(across))).ToArray();
        Rect2 box = WorkshopThingBox(WorkshopThing.WardBoards);
        for (int i = Mathf.FloorToInt(own.Min(p => p.X) / WardBoardsLong); i * WardBoardsLong < own.Max(p => p.X); i++)
        {
            for (int j = Mathf.FloorToInt(own.Min(p => p.Y) / WardBoardsDeep); j * WardBoardsDeep < own.Max(p => p.Y); j++)
            {
                Vector2 o = new(i * WardBoardsLong, j * WardBoardsDeep), size = new(WardBoardsLong, WardBoardsDeep);
                foreach (Vector2[] cut in Geometry2D.IntersectPolygons(own, new[] { o, o + new Vector2(size.X, 0f), o + size, o + new Vector2(0f, size.Y) }))
                {
                    if (cut.Length >= 3)
                    {
                        k.Pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, k.On(cut.Select(p => middle + (along * p.X) + (across * p.Y)).ToArray()), Colors.White,
                            RoofMaterial.WorkshopThings, cut.Select(p => (box.Position + ((p - o) / size * box.Size)) / WorkshopSheet).ToArray()));
                    }
                }
            }
        }
    }
}

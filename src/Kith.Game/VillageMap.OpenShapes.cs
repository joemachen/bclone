using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE MARKET, THE MARKET STALL, THE WELL AND THE WINDMILL IN THEIR PAINTED VERSIONS (A615, `specs/building-versions.md §9`; Joe:
/// <i>"yes the otehr repeated buildings should be mocked the same way"</i>, and <i>"push it all through"</i>). None of the four is one roof
/// over one yard, so each is laid in layers: its own trodden ground, then what stands on it with nothing over it — the counters, a kerb, a
/// mound — then its awnings or its roof as any other version's (<see cref="PaintedVersion"/>), a mill's sails between its shadow and its
/// body. An open well and a round tower have no roof: their one painting is the top they are seen by, a flat face that takes no light. The
/// goods lie where that version has room for them, on its counters or between its tents. The fountain is one to a village and keeps its own.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The kinds painted in versions that are no pitched roof over a yard, by the form they were drawn in: the painting's name, and its material.</summary>
    internal static readonly Dictionary<RoofForm, (string Name, RoofMaterial Own)> OpenInVersions = new()
    {
        [RoofForm.Market] = ("market", RoofMaterial.Shingle),
        [RoofForm.Stall] = ("stall", RoofMaterial.Shingle),
        [RoofForm.Mill] = ("mill", RoofMaterial.Shingle),
        [RoofForm.Well] = ("well", RoofMaterial.StoneSlab),
        [RoofForm.Apiary] = ("apiary", RoofMaterial.Thatch),
        [RoofForm.Chapel] = ("chapel", RoofMaterial.Shingle),
        [RoofForm.Church] = ("church", RoofMaterial.Slate),
    };

    /// <summary>Where a sail stands on its spar, in tiles from the hub of a mill two tiles wide: from the body out, the cloth to one side of the spar.</summary>
    private static readonly Rect2 SailOn = new(0.11f, -0.018f, 0.86f, 0.242f);

    /// <summary>The slant the sails are laid at, as the drawn mill's were.</summary>
    private const float SailSlant = 0.35f;

    /// <summary>
    /// An open kind's shape on its ground. A market fills it whichever way its door is; a stall's counter is on the long side nearest its door
    /// (<see cref="Stall"/>); a mill's ladder comes down to its door; a well and a mill keep their shape on a ground that is not square.
    /// </summary>
    private static PlacedShape PlacedInTheOpen(RoofForm form, BuildingShape shape, bool mirrored, float hw, float hd, Vector2 doorOut)
    {
        if (form is RoofForm.Chapel or RoofForm.Church)
        {
            return PlacedNave(shape, hw, hd, doorOut);
        }

        int quarter = 0;
        if (form == RoofForm.Apiary)
        {
            // The hives behind, their mouths and the trodden ground to the door's side.
            Vector2 way = DominantAxis(doorOut);
            quarter = way.X > 0.5f ? 1 : way.X < -0.5f ? 3 : way.Y > 0.5f ? 2 : 0;
        }
        else if (form == RoofForm.Stall)
        {
            quarter = hw >= hd ? (doorOut.Y < -0.5f ? 0 : 2) : doorOut.X < -0.5f ? 3 : 1;
        }
        else if (form == RoofForm.Mill)
        {
            Vector2 way = DominantAxis(doorOut);
            quarter = way.X > 0.5f ? 3 : way.X < -0.5f ? 1 : way.Y > 0.5f ? 0 : 2;
        }

        float round = Mathf.Min(hw, hd);
        return form is RoofForm.Mill or RoofForm.Well or RoofForm.Apiary
            ? new PlacedShape(shape, Vector2.Zero, round, round, quarter, mirrored)
            : new PlacedShape(shape, Vector2.Zero, hw, hd, quarter, mirrored);
    }

    /// <summary>A painting of a version laid whole, as it was painted: its ground, or what stands on it.</summary>
    private static void ShapePainting(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, ShapeLevel layer, Color tint, string part)
    {
        Vector2 a = layer.Paint.Position, b = layer.Paint.End;
        Vector2[] box = { a, new(b.X, a.Y), b, new(a.X, b.Y) };
        pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, box.Select(p => frame.At(placed.On(p))).ToArray(), tint,
            Uvs: box.Select(p => (layer.At + (p * ShapePixels)) / placed.Shape.SheetSize).ToArray(), Sheet: placed.Shape.Sheet));
    }

    /// <summary>One of the four in its painted version, ground to goods.</summary>
    private static void OpenVersion(
        List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, RoofLook look, YardLayout layout, float hw, float hd, Color colour, bool fallenIn, YardState yard, int seed)
    {
        BuildingShape shape = placed.Shape;
        Color tint = TintOf(colour, shape.Colour);
        if (shape.Floor is ShapeLevel floor)
        {
            // Trodden earth does not wear as cloth does: it takes two fifths of the wear, the share of the kind's colour the drawn ground had.
            ShapePainting(pieces, frame, placed, floor, Colors.White.Lerp(tint, 0.4f), "ground");
            if (fallenIn && look.Form != RoofForm.Apiary)
            {
                pieces.Add(new RoofPiece(RoofPieceKind.Line, "ground", frame.Box(Vector2.Zero, hw, hd), Ink with { A = 0.55f }, Width: 1.5f, Closed: true, Dashed: true));
            }
        }
        else
        {
            YardUnder(pieces, frame, look.Yard, layout, yard, seed, placed);
        }

        if (shape.Under is ShapeLevel under)
        {
            ShapeShadow(pieces, frame, placed, under);
            ShapePainting(pieces, frame, placed, under, tint, "under");
        }

        PaintedVersion(pieces, frame, placed, colour, fallenIn, () =>
        {
            if (look.Form == RoofForm.Mill)
            {
                Sails(pieces, frame, shape, Mathf.Min(hw, hd) / 0.8f);
            }
        });
        if (look.Form == RoofForm.Market)
        {
            YardUnder(pieces, frame, look.Yard, layout, yard, seed, placed);
        }
        else if (look.Form == RoofForm.Stall)
        {
            GoodsOnTheCounters(new YardKit(pieces, frame), placed, yard, seed);
        }
        else if (look.Form == RoofForm.Apiary && !fallenIn)
        {
            BeforeTheHives(new YardKit(pieces, frame), placed, yard, seed);
        }
    }

    /// <summary>A mill's four painted sails, a quarter turn apart about its hub, which lies unseen under the body (<see cref="HubOf"/>).</summary>
    private static void Sails(List<RoofPiece> pieces, RoofFrame frame, BuildingShape shape, float s)
    {
        pieces.Add(new RoofPiece(RoofPieceKind.Fill, "hub", frame.Circle(Vector2.Zero, 0.04f * s, 8), Ink));
        Vector2 a = shape.Sail.Position / shape.SheetSize, b = shape.Sail.End / shape.SheetSize;
        Vector2[] uvs = { a, new(b.X, a.Y), b, new(a.X, b.Y) };
        for (int k = 0; k < 4; k++)
        {
            float turn = SailSlant + (k * Mathf.Pi / 2f);
            Vector2[] sail = { SailOn.Position, new(SailOn.End.X, SailOn.Position.Y), SailOn.End, new(SailOn.Position.X, SailOn.End.Y) };
            pieces.Add(new RoofPiece(RoofPieceKind.Textured, "sail", sail.Select(p => frame.At(p.Rotated(turn) * s)).ToArray(), Colors.White, Uvs: uvs, Sheet: shape.Sheet));
        }
    }

    /// <summary>
    /// Pure: where a store's <paramref name="n"/> goods lie on a version's own counters — shared between them, the first counter first, side
    /// by side along each — in the building's frame: each (centre, half width, half depth).
    /// </summary>
    internal static List<(Vector2 At, float Hx, float Hy)> BaysOnTheCounters(PlacedShape placed, int n)
    {
        var bays = new List<(Vector2, float, float)>();
        float[][] counters = placed.Shape.Counters;
        for (int c = 0; c < counters.Length; c++)
        {
            (float from, float to, float across) = (counters[c][0], counters[c][1], counters[c][2]);
            int here = Enumerable.Range(0, n).Count(i => i * counters.Length / n == c);
            for (int k = 0; k < here; k++)
            {
                Vector2 half = placed.Half(new Vector2((to - from) / here / 2f * 0.88f, 0.075f));
                bays.Add((placed.On(new Vector2(from + ((to - from) * (k + 0.5f) / here), across)), half.X, half.Y));
            }
        }

        return bays;
    }

    /// <summary>Pure: where a market's goods (a well's pail) lie on a version's own ground, clear of its tents — the first <paramref name="n"/> of its places.</summary>
    internal static List<(Vector2 At, float Hx, float Hy)> BaysBetweenTheTents(PlacedShape placed, int n) =>
        placed.Shape.Bays.Take(n).Select(b =>
        {
            Vector2 half = placed.Half(new Vector2(b[2], b[3]));
            return (placed.On(new Vector2(b[0], b[1])), half.X, half.Y);
        }).ToList();

    /// <summary>A stall's goods on its version's counters, each as itself (A442); with none named, the baskets and bolts of cloth by its stock (A429).</summary>
    private static void GoodsOnTheCounters(YardKit k, PlacedShape placed, YardState yard, int seed)
    {
        if (yard.Piles is not null)
        {
            List<(Goods Goods, byte Level)> held = YardGoodsOf(yard.Piles, MostCounterGoods);
            List<(Vector2 At, float Hx, float Hy)> bays = BaysOnTheCounters(placed, held.Count);
            for (int i = 0; i < held.Count; i++)
            {
                PileOf(k, held[i].Goods, held[i].Level, bays[i].At, bays[i].Hx, bays[i].Hy, seed + (i * 101), tidy: true);
            }

            return;
        }

        List<(Vector2 At, float Hx, float Hy)> spots = BaysOnTheCounters(placed, 6);
        if (yard.Stock > 0)
        {
            Basket(k, spots[0].At, new Color("#a3283a"), seed);
            Basket(k, spots[1].At, Straw, seed + 1);
        }

        if (yard.Stock > 1)
        {
            k.Thing("cloth", Box(spots[2].At, spots[2].Hx, spots[2].Hy, 0f), Linen[1], 0.8f);
            k.Thing("cloth", Box(spots[3].At, spots[3].Hx, spots[3].Hy, 0f), Linen[2], 0.8f);
        }

        if (yard.Stock > 2)
        {
            Basket(k, spots[4].At, new Color("#7f9a3e"), seed + 2);
        }

        if (yard.Stock > 3)
        {
            Basket(k, spots[5].At, new Color("#d4b25a"), seed + 3);
        }
    }

    /// <summary>What lies on the trodden ground before a version's hives: the honey's crocks, one a level (A497), and grass up through it when worn.</summary>
    private static void BeforeTheHives(YardKit k, PlacedShape placed, YardState yard, int seed)
    {
        for (int i = 0; i < (yard.Stock2 > 0 ? 9 : 0); i++)
        {
            Vector2 at = placed.On(new Vector2(-0.3f + (0.6f * Hash01(seed, i, 531)), -0.04f - (0.2f * Hash01(seed, i, 532))));
            k.Line("grass", at, at + new Vector2(-0.012f, -0.04f), Clover.Darkened(0.2f));
            k.Line("grass", at, at + new Vector2(0.014f, -0.035f), Clover.Darkened(0.2f));
        }

        foreach ((Vector2 at, float r, float _) in BaysBetweenTheTents(placed, yard.Stock))
        {
            HoneyCrock(k, at, r);
        }
    }

    /// <summary>
    /// The well's trough and pail, clear of its version's kerb and roof: a well with a board roof has its trough at the open side, and one with
    /// a winding roller has its pail painted on its kerb.
    /// </summary>
    private static void BesideTheWell(YardKit k, PlacedShape placed)
    {
        float kerb = placed.Outline.SelectMany(r => r).Max(p => p.Y);
        bool roofed = placed.Shape.Under is not null;
        Trough(k, new Vector2(0f, roofed ? -kerb : kerb + 0.075f), 0f, 0.44f);
        foreach ((Vector2 at, float _, float _) in BaysBetweenTheTents(placed, 1))
        {
            Barrel(k, "bucket", at, 0.07f, YardWater);
        }
    }
}

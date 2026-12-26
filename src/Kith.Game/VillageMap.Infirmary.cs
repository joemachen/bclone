using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE INFIRMARY, DRAWN AHEAD OF ITS HOOK-UP (A364, <c>specs/infirmary-art.md</c>; Joe: <i>"All as recommended"</i> — the long
/// ward with its sheets out, the beds open, A). W6 piece 3 (<c>health.md §7</c>, on <c>slice/w6-infirmary</c>) makes the infirmary: a
/// herbalist's workplace raised as one, six beds, stocked with remedies from a hut, gathering and making nothing (D987) — so <b>no herb
/// garden</b>. This is its look, built before the slice reaches <c>main</c>; the lines that name the slice's kinds come after it
/// (<c>infirmary-art.md §3</c>): the roof picked by <c>RaisedAs</c> (<see cref="InfirmaryLook"/>) and the yard's state counted from its beds.
/// A long shingled ward along the footprint's long axis, a louvre on its ridge and the stove's chimney at its far end; in front, a bench
/// and the remedies by the door — <b>one jar a remedy, to six, one a bed</b> — and a line of white sheets drying while anyone lies there.
/// <b>While anyone lies there the roof is taken off over the ward</b>: its floor, the stove, six beds in two rows, heads to the long walls,
/// a sleeper in each bed taken, a made bed with the blanket folded at the foot for each one free, the remedy jar on a stool by each bed
/// tended (A345's jar beside a tended face, moved to the bed). Nobody in, the roof is whole.
/// </remarks>
public partial class VillageMap
{
    /// <summary>
    /// The infirmary's look: shingle, its chimney drawn by <see cref="InfirmaryOver"/> at the stove (so it smokes as any chimney),
    /// its yard. Returned for a workplace raised as an infirmary once <c>slice/w6-infirmary</c> is in <c>main</c>.
    /// </summary>
    internal static readonly RoofLook InfirmaryLook = new(RoofForm.Roof, RoofMaterial.Shingle, Yard: YardKind.Infirmary);

    /// <summary>The beds an infirmary keeps (<c>infirmary_beds</c>, the slice's data): two rows of three.</summary>
    internal const int InfirmaryBeds = 6;

    /// <summary>
    /// ⭐ A367 (trap 111): the look a workplace is drawn in — its trade's, or <see cref="InfirmaryLook"/> for the herbalist's trade raised
    /// as an infirmary (<see cref="SimWorld.IsAnInfirmary"/>, the sim's own test). Before it the infirmary wore the hut's thatch and garden.
    /// </summary>
    internal static RoofLook WorkplaceLookOf(Workplace workplace) =>
        SimWorld.IsAChurch(workplace) ? ChurchLook : SimWorld.IsOrchard(workplace) ? OrchardLook : WorkplaceLookOf(workplace.Kind, SimWorld.IsAnInfirmary(workplace));

    /// <summary>
    /// ⭐ The church's look (7B; drawn A493, `chapel-art.md`): the chapel's plan in slate with a stone tower and spire where the
    /// chapel has its bell-cote (<see cref="SimWorld.IsAChurch"/>, the sim's own test, as the infirmary's is).
    /// </summary>
    internal static readonly RoofLook ChurchLook = new(RoofForm.Church, RoofMaterial.Slate);

    /// <summary>Pure: a trade's look, or the infirmary's when its building is one.</summary>
    internal static RoofLook WorkplaceLookOf(JobKind kind, bool infirmary) => infirmary ? InfirmaryLook : RoofOf(kind);

    /// <summary>Pure (A367): the sick face over an infirmary only where the buildings are not painted — painted, its beds show them.</summary>
    internal static bool FaceOverTheInfirmary(bool paintsBuildings) => !paintsBuildings;

    /// <summary>Pure: the ward's yard — the remedies on its shelf, the beds taken, of those how many tended, each to six.</summary>
    internal static YardState WardState(int remedies, int taken, int tended)
    {
        int beds = Math.Clamp(taken, 0, InfirmaryBeds);
        return new YardState(Stock: (byte)Math.Clamp(remedies, 0, InfirmaryBeds), Stock2: (byte)beds, Tended: (byte)Math.Clamp(tended, 0, beds));
    }

    /// <summary>Pure: one patient noted into a ward's count, once a tick (<see cref="NoteTheSick"/>).</summary>
    internal static (int Taken, int Tended) NoteAPatient((int Taken, int Tended) ward, bool tended) => (ward.Taken + 1, ward.Tended + (tended ? 1 : 0));

    /// <summary>An infirmary's yard as it stands: its shelf's remedies, and its beds as noted this tick (never counted per frame).</summary>
    private YardState WardStateOf(Workplace infirmary)
    {
        (int taken, int tended) = _infirmariesSick.GetValueOrDefault(infirmary.Id);
        return WardState(infirmary.Store[Goods.Remedy], taken, tended) with { Sleepers = _wardsSkins.GetValueOrDefault(infirmary.Id) };
    }

    /// <summary>Pure (A544): a ward's sleepers with one more, in the <paramref name="nth"/> bed, of this tone; past the last bed, as they were.</summary>
    internal static int WithASleeper(int sleepers, int nth, int tone) => nth >= InfirmaryBeds ? sleepers : sleepers | ((tone & 15) << (4 * nth));

    /// <summary>Pure (A544): the tone of whoever lies in the <paramref name="nth"/> bed.</summary>
    internal static int SleeperIn(int sleepers, int nth) => (sleepers >> (4 * nth)) & 15;

    /// <summary>A tone's colour for the pieces (A544); <paramref name="flush"/> of the cheek's own red in it, for a fever.</summary>
    private static Color SkinColour(int tone, float flush = 0f)
    {
        PersonPainter.Rgb skin = PersonPainter.Skins[tone % PersonPainter.Skins.Length];
        skin = skin.Mix(PersonPainter.CheekOn(skin), flush);
        return Color.Color8(skin.R, skin.G, skin.B);
    }

    /// <summary>The ward's walls, left standing round the floor when the roof is off, in tiles.</summary>
    private const float WardWall = 0.1f;


    /// <summary>The blankets, a bed each by the building's seed: madder, woad, ochre, moss, heather, rust.</summary>
    internal static readonly Color[] WardBlankets =
    {
        new("#9c4a3a"), new("#5a7290"), new("#b98a3e"), new("#6f7f4a"), new("#7a5a8a"), new("#a0663c"),
    };

    /// <summary>The ward along the long axis; the yard a strip on the door's side, shallower when the door is on a long wall.</summary>
    private static YardLayout InfirmaryLayout(float hw, float hd, float fw, float fd, Vector2 doorOut, Vector2 doorLocal, float gap)
    {
        Vector2 way = DominantAxis(doorOut);
        bool wayIsX = Mathf.Abs(way.X) > 0.5f;
        float depthHalf = wayIsX ? hw : hd;
        float fullDepth = wayIsX ? fw : fd;
        float widthHalf = wayIsX ? hd : hw;
        float fullWidth = wayIsX ? fd : fw;
        float roofDepthHalf = depthHalf * (depthHalf < widthHalf ? 0.72f : 0.8f);
        float roofCentre = -(depthHalf - roofDepthHalf);
        Vector2 across = new(-way.Y, way.X);
        float inner = roofCentre + roofDepthHalf + gap;
        float yardDepth = (fullDepth - inner) / 2f;
        return new YardLayout(way * roofCentre, wayIsX ? roofDepthHalf : widthHalf, wayIsX ? widthHalf : roofDepthHalf,
            way * (inner + yardDepth), across, fullWidth, yardDepth, Mathf.Clamp(doorLocal.Dot(across) / fullWidth, -1f, 1f));
    }

    /// <summary>
    /// The yard in front: its trodden ground, the remedy shelf and a bench beside the door by the wall, and the sheets
    /// drying on a line along the outer edge while any bed is taken (<see cref="YardState.Stock2"/>).
    /// </summary>
    private static void InfirmaryYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        float door = l.DoorAt;
        float away = door < -0.05f ? 1f : door > 0.05f ? -1f : (seed & 2) == 0 ? 1f : -1f;
        YardGround(k, l.YardAt, l.YardLong * 0.95f, l.YardShort, t, seed, null, 0.4f);

        // The shelf beside the door's step and the bench beyond it, on the roomier side, in tiles: on the other side of a door at the
        // yard's end, and by shares of the yard's length, the step lay over the jars (A651).
        RemedyShelf(k, l.P(door + (away * 0.41f / l.YardLong), 0.6f), t, Mathf.Min(s.Stock, InfirmaryBeds));
        Bench(k, l.P(door + (away * 0.79f / l.YardLong), 0.55f), t);
        if (s.Stock2 > 0)
        {
            WardSheets(k, l.P(away > 0f ? 0.1f : -0.9f, -0.35f), l.P(away > 0f ? 0.9f : -0.1f, -0.35f));
        }
    }

    /// <summary>
    /// Over the roof (from <c>RoofDrawing</c>, after its faces): nobody in, the louvre on the ridge; anyone in, the roof off over the
    /// ward and its beds (<see cref="OpenWard"/>). Either way the stove's chimney at the ward's far end, which the smoke finds.
    /// </summary>
    private static void InfirmaryOver(List<RoofPiece> pieces, RoofFrame frame, YardState s, int seed, float ew, float ed, Vector2 roofAt, Color colour)
    {
        bool alongX = ew >= ed;
        float stoveAt = (alongX ? ew : ed) - WardWall - 0.12f;
        Vector2 stove = roofAt + (alongX ? new Vector2(stoveAt, 0f) : new Vector2(0f, stoveAt));
        if (s.Stock2 == 0)
        {
            Shadow(pieces, frame, 0.13f, 0.13f, roofAt, 0.8f);
            RoofFaces(pieces, frame, 0.13f, 0.13f, roofAt, Washed(colour).Lightened(0.15f), RoofMaterial.Shingle, false, false, "louvre", seed + 5);
        }
        else
        {
            OpenWard(new YardKit(pieces, frame), s, seed, WardUnder(ew, ed, roofAt, stoveAt));
        }

        Chimney(pieces, frame, stove);
    }

    /// <summary>
    /// A ward with its roof off, in the building's frame: its middle and the way it lies, its floor as convex pieces and as its walls
    /// go round it, their shade on it, half its length, how far the beds' heads stand from its middle line, and the stove's place along and across.
    /// </summary>
    private readonly record struct WardFloorPlan(Vector2 Middle, Vector2 Along, Vector2 Across, Vector2[][] Floor, Vector2[][] Walls, Vector2[][] Shade, float Long, float Beds, Vector2 Stove)
    {
        public Vector2 L(float a, float c) => Middle + (Along * a) + (Across * c);
    }

    /// <summary>The drawn ward's floor: its roof's rectangle less its walls, the stove at its far end.</summary>
    private static WardFloorPlan WardUnder(float ew, float ed, Vector2 roofAt, float stoveAt)
    {
        bool alongX = ew >= ed;
        var plan = new WardFloorPlan(roofAt, alongX ? new Vector2(1f, 0f) : new Vector2(0f, 1f), alongX ? new Vector2(0f, 1f) : new Vector2(1f, 0f),
            Array.Empty<Vector2[]>(), Array.Empty<Vector2[]>(), Array.Empty<Vector2[]>(), (alongX ? ew : ed) - WardWall, (alongX ? ed : ew) - WardWall, new Vector2(stoveAt, 0f));
        (float l, float b) = (plan.Long, plan.Beds);
        Vector2[][] floor = { new[] { plan.L(-l, -b), plan.L(l, -b), plan.L(l, b), plan.L(-l, b) } };
        return plan with
        {
            Floor = floor,
            Walls = floor,
            Shade = new[] { new[] { plan.L(-l, -b), plan.L(l, -b), plan.L(l, -b + 0.07f), plan.L(-l, -b + 0.07f) } },
        };
    }

    /// <summary>
    /// A painted version's ward (A617): the floor its own roof has under it less its walls, the stove under the chimney it was painted
    /// with, the beds' heads to the narrowest wall behind any of them.
    /// </summary>
    private static WardFloorPlan WardIn(PlacedShape placed)
    {
        Vector2 middle = placed.On(Vector2.Zero), along = placed.Way(new Vector2(1f, 0f)), across = placed.Way(new Vector2(0f, 1f));
        var floor = new List<Vector2[]>();
        var shade = new List<Vector2[]>();
        Vector2[][] walls = placed.Outline.SelectMany(r => Geometry2D.OffsetPolygon(r, -WardWall, Geometry2D.PolyJoinType.Miter)).ToArray();
        foreach (Vector2[] ring in walls)
        {
            floor.AddRange(Geometry2D.DecomposePolygonInConvex(ring));
            for (int i = 0; i < ring.Length; i++)
            {
                // The shade of a wall whose floor lies below it.
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                if (Mathf.Abs(b.Y - a.Y) < 0.1f * Mathf.Abs(b.X - a.X) && Geometry2D.IsPointInPolygon(((a + b) / 2f) + new Vector2(0f, 0.03f), ring))
                {
                    shade.Add(new[] { a, b, b + new Vector2(0f, 0.07f), a + new Vector2(0f, 0.07f) });
                }
            }
        }

        float half = (placed.Reach(middle, along) ?? 1f) - WardWall;
        Vector2 stove = placed.On(placed.Shape.Chimneys[0]) - middle;
        var plan = new WardFloorPlan(middle, along, across, floor.ToArray(), walls, shade.ToArray(), half, 0f, new Vector2(Mathf.Clamp(stove.Dot(along), 0.11f - half, half - 0.11f), stove.Dot(across)));
        float beds = float.MaxValue;
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float at in BedsAlong(plan, side))
            {
                beds = Mathf.Min(beds, Mathf.Min(placed.Reach(plan.L(at - (BedWide / 2f), 0f), across * side) ?? 0f, placed.Reach(plan.L(at + (BedWide / 2f), 0f), across * side) ?? 0f));
            }
        }

        return plan with { Beds = beds - WardWall };
    }

    /// <summary>How wide a ward's bed is, in tiles.</summary>
    private const float BedWide = 0.25f;

    /// <summary>Where the three beds along one wall stand: spread along the ward short of its far end, the last moved past a stove that stands on their side.</summary>
    private static float[] BedsAlong(WardFloorPlan ward, float side)
    {
        var at = new float[3];
        for (int i = 0; i < at.Length; i++)
        {
            at[i] = -ward.Long + 0.22f + ((i + 0.5f) * ((2f * ward.Long) - 0.6f) / 3f);
        }

        if (ward.Stove.Y * side > 0.05f && Mathf.Abs(at[2] - ward.Stove.X) < 0.3f)
        {
            at[2] = Mathf.Min(ward.Stove.X + 0.4f, ward.Long - 0.16f);
        }

        return at;
    }

    /// <summary>The roof off over the ward: its floor and boards, the walls' shade, the stove, and six beds in two rows.</summary>
    private static void OpenWard(YardKit k, YardState s, int seed, WardFloorPlan ward)
    {
        foreach (Vector2[] part in ward.Floor)
        {
            WardBoards(k, "ward floor", part, ward.Middle, ward.Along);
        }

        foreach (Vector2[] wall in ward.Shade)
        {
            k.Fill("ward shade", wall, RoofShadow with { A = 0.35f });
        }

        foreach (Vector2[] wall in ward.Walls)
        {
            k.Outline("ward floor", wall, 0.9f, 1.4f);
        }

        int taken = Mathf.Min(s.Stock2, InfirmaryBeds);
        int tended = Mathf.Min(s.Tended, taken);
        float bedLong = Mathf.Min(0.46f, ward.Beds - 0.06f);
        int bed = 0;
        foreach (float side in new[] { -1f, 1f })
        {
            float[] along = BedsAlong(ward, side);
            for (int i = 0; i < 3; i++, bed++)
            {
                Vector2 head = ward.L(along[i], side * (ward.Beds - 0.04f));
                Vector2 foot = ward.L(along[i], side * (ward.Beds - 0.04f - bedLong));
                Color blanket = WardBlankets[(seed + bed) % WardBlankets.Length];

                // The stool between beds, on the side away from the stove's end for the last of a row.
                SickBed(k, head, foot, bedLong, BedWide, blanket, taken: bed < taken, tended: bed < tended, stoolSide: i == 2 ? -1f : 1f, fevered: false, SleeperIn(s.Sleepers, bed));
            }
        }
    }

    /// <summary>
    /// ⭐ One bed — the ward's (A364), and since A485 the one in the picture over a sick house (<c>VillageMap.Sickroom.cs</c>), so the
    /// two are one bed: its frame, sheet and pillow; taken, a sleeper under the blanket turned down, and the stool with the remedy jar on
    /// the <paramref name="stoolSide"/> when tended; free, the blanket folded at the foot. <paramref name="fevered"/> (the picture's) adds
    /// the flushed cheeks and the damp cloth on the brow — the ward's sleepers as they were. The face is of their own skin (A544).
    /// </summary>
    private static void SickBed(YardKit k, Vector2 head, Vector2 foot, float bedLong, float bedWide, Color blanket, bool taken, bool tended, float stoolSide, bool fevered, int skin)
    {
        Vector2 mid = head.Lerp(foot, 0.5f);
        float bt = (foot - head).Angle();
        Color dye = blanket.Lightened(0.12f);
        k.Shade("bed shadow", Box(mid, bedLong, bedWide, bt), 0.35f);
        WorkshopQuad(k, "bed", WorkshopThing.Bed, mid, bt, 243f / bedLong, 137f / bedWide);
        if (!taken)
        {
            WorkshopQuad(k, "blanket folded", WorkshopThing.FoldedBlanket, head.Lerp(foot, 0.84f), bt, 52f / (bedLong * 0.2f), 122f / (bedWide - 0.02f), dye);
            return;
        }

        Vector2 face = head.Lerp(foot, 0.2f);
        WorkshopQuad(k, "sleeper head", WorkshopThing.Face, face, bt, 430f, tint: SkinColour(skin, fevered ? 0.25f : 0f));
        WorkshopQuad(k, "sleeper hair", WorkshopThing.Hair, face, bt, 415f);
        if (fevered)
        {
            WorkshopQuad(k, "fever flush", WorkshopThing.Flush, face, bt, 430f, tint: SkinColour(skin, 0.85f));
            WorkshopQuad(k, "damp cloth", WorkshopThing.DampCloth, Tn(face, -0.022f, 0f, bt), bt, 850f);
        }

        WorkshopQuad(k, "blanket", WorkshopThing.Blanket, head.Lerp(foot, 0.66f), bt, 165f / (bedLong * 0.62f), 132f / (bedWide - 0.01f), dye);
        if (tended)
        {
            Vector2 stool = face + (new Vector2(0f, bedWide * 0.75f).Rotated(bt) * stoolSide);
            k.Shade("stool shadow", Oval(stool, 0.045f, 0.045f, 0f, 10), 0.3f);
            WorkshopQuad(k, "stool", WorkshopThing.Stool, stool, 0f, 545f);
            WorkshopQuad(k, "bedside remedy", WorkshopThing.Jar, stool, 0f, 825f);
        }
    }
}

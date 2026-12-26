using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE CHAPEL AND THE CHURCH, PAINTED (A493, <c>specs/chapel-art.md</c>; Joe's <i>"yes as recommended"</i> to A492's mock, and
/// <i>"Yes, build it"</i> to the bell said back). One plan for both, the long way of the 3×2 ground: at the west end the chapel's
/// bell-cote or the church's tower, then the nave, then a narrower, lower chancel — the stepped plan is what reads as a church at
/// play zoom (a bell-cote alone on a gabled roof read as a chimney, A492). A gabled porch over the door on the long side. The
/// chapel shingled, the church slate, each roof its own colour a quarter of the way to the priest's, weathered as every roof.
/// <b>The bell</b> hangs in an arch at the front of the bell-cote or the tower (front as the figures are drawn: down the screen)
/// and swings, as a mill's sails turn (A145): its own run, drawn turned about its headstock. It rings while somebody walks to a
/// service there, and tolls, slower, while a grave is filled, if the chapel has a priest; faint rings spread from it as it
/// strikes. View only; nothing here is hashed.
/// </remarks>
public partial class VillageMap
{
    private static readonly Color BellBronze = new("#b8893a"), BellShine = new("#e8c879");
    private static readonly Color TowerStone = new("#b3aa98");
    private static readonly Color TowerDark = new("#3a3430");
    private static readonly Color ChapelOwnRoof = new("#7d6a58");
    private static readonly Color ChurchOwnRoof = new("#77757a");
    private static readonly Color BellBeam = new("#4a3424");
    private static readonly Color BellRing = new("#f6eed8");

    /// <summary>How far a chapel's or church's roof goes toward the priest's colour from its own (A492: a quarter).</summary>
    internal const float ChapelTradeShare = 0.25f;

    /// <summary>The church's tower: its half-width in tiles, of a 3×2 ground drawn at 0.8.</summary>
    internal const float TowerHalf = 0.38f;

    /// <summary>The bell's swing at full ring, radians either way, and its seconds a swing there and back: calling, and tolling.</summary>
    internal const float BellSwingRadians = 0.6f, BellCallSeconds = 1.8f, BellTollSeconds = 3.4f;

    /// <summary>A toll swings to this share of a call's height.</summary>
    internal const float BellTollShare = 0.55f;

    /// <summary>How long the bell takes to swing up from still, and to come to rest.</summary>
    internal const float BellRingUpSeconds = 1.5f, BellRestSeconds = 3f;

    /// <summary>The chapels and churches whose bell calls to a service this tick, and those that toll for a burial.</summary>
    private readonly HashSet<int> _bellsCalling = new(), _bellsTolling = new();

    private ulong _bellsNotedAt = ulong.MaxValue;

    /// <summary>
    /// The chapel (<paramref name="church"/> false) or the church: the plan in a frame where the ridge runs along x, the bell-cote
    /// or tower at the low end. <paramref name="colour"/> is the trade's colour as weathered (<see cref="Weathered"/>).
    /// </summary>
    private static void Nave(
        List<RoofPiece> pieces, RoofFrame frame, float wide, float deep, ushort facing, Color colour, Door? door, Vector2 doorAt, float ppt,
        bool fallenIn, int seed, bool church)
    {
        float hw = wide / 2f, hd = deep / 2f;
        bool alongX = hw >= hd;
        float lh = alongX ? hw : hd, sh = alongX ? hd : hw;

        Vector2 L(float x, float y) => alongX ? new Vector2(x, y) : new Vector2(y, x);
        (float Hw, float Hd) S(float x, float y) => alongX ? (x, y) : (y, x);

        Color wash = Washed(ChapelRoofColour(church, colour));
        RoofMaterial roofOf = church ? RoofMaterial.Slate : RoofMaterial.Shingle;
        bool mirrored = (seed & 1) == 1;

        float th = church ? TowerHalf : 0f;
        float naveLow = -lh + (2f * th), naveHigh = church ? 0.62f : 0.5f;
        float nlh = (naveHigh - naveLow) / 2f, nsh = church ? 0.54f : sh * 0.76f;
        Vector2 naveAt = L((naveLow + naveHigh) / 2f, 0f);
        (float nw, float nd) = S(nlh + RoofEaves, nsh + RoofEaves);
        float chLow = naveHigh - 0.25f, csh = nsh * 0.68f;
        Vector2 chancelAt = L((chLow + lh) / 2f, 0f);
        (float cw, float cd) = S(((lh - chLow) / 2f) + RoofEaves, csh + RoofEaves);
        Shadow(pieces, frame, cw, cd, chancelAt, church ? 1.0f : 0.9f);
        Shadow(pieces, frame, nw, nd, naveAt, church ? 1.3f : 1.1f);

        // The porch, over the door, when the sim's door opens through a long side.
        (Vector2 Out, Vector2 Middle) doorIn = door is Door dd ? DoorInFrame(frame, wide, deep, facing, dd, doorAt, ppt) : (L(0f, 1f), L(0f, sh));
        Vector2 o = alongX ? doorIn.Out : new Vector2(doorIn.Out.Y, doorIn.Out.X);
        Vector2 m = alongX ? doorIn.Middle : new Vector2(doorIn.Middle.Y, doorIn.Middle.X);
        bool onTheLongSide = Mathf.Abs(o.Y) > 0.5f;
        Vector2 porchAt = Vector2.Zero;
        (float pw, float pd) = (0f, 0f);
        if (onTheLongSide)
        {
            float along = Mathf.Clamp(m.X, naveLow + 0.3f, naveHigh - 0.3f);
            porchAt = L(along, Mathf.Sign(o.Y) * (nsh + 0.17f));
            (pw, pd) = S(0.17f, 0.2f);
            Shadow(pieces, frame, pw, pd, porchAt, 0.6f);
        }

        if (door is Door d)
        {
            Step(pieces, frame, wide, deep, facing, d, doorAt, ppt, onTheLongSide ? porchAt : naveAt, onTheLongSide ? pw : nw - RoofEaves, onTheLongSide ? pd : nd - RoofEaves);
        }

        RoofFaces(pieces, frame, cw, cd, chancelAt, wash.Darkened(0.06f), roofOf, mirrored, fallenIn, "chancel", seed + 9, ridge: alongX ? 1 : 2);
        RoofFaces(pieces, frame, nw, nd, naveAt, wash, roofOf, mirrored, fallenIn, "nave", seed, ridge: alongX ? 1 : 2);
        if (onTheLongSide)
        {
            RoofFaces(pieces, frame, pw, pd, porchAt, wash.Darkened(0.04f), roofOf, !mirrored, fallenIn, "porch", seed + 3);
        }

        if (church)
        {
            Tower(pieces, frame, L(-lh + th, 0f), th, wash, fallenIn, seed);
            return;
        }

        BellCote(pieces, frame, L(naveLow + 0.17f, 0f), S(0.15f, 0.23f), wash.Lightened(0.12f), fallenIn, seed);
    }

    /// <summary>
    /// Pure: a chapel's or church's roof colour — its own (an oak shingle, a grey slate) a quarter toward the priest's, weathered
    /// as far as <paramref name="weathered"/>, the trade's colour as the map weathered it, says (a colour that is none of the
    /// priest's steps — a probe's — reads as sound).
    /// </summary>
    internal static Color ChapelRoofColour(bool church, Color weathered)
    {
        Color trade = TradeGlyph.ColourOf(JobKind.Priest);
        return Weathered((church ? ChurchOwnRoof : ChapelOwnRoof).Lerp(trade, ChapelTradeShare), WornAs(trade, weathered));
    }

    /// <summary>Pure: how worn a trade's colour is, as the map weathered it; sound for a colour that is none of its steps.</summary>
    private static Condition WornAs(Color trade, Color weathered)
    {
        Condition worn = Condition.Sound;
        for (int step = 1; step <= (int)Condition.Ruin; step++)
        {
            Color at = Weathered(trade, (Condition)step);
            if (Mathf.Abs(at.R - weathered.R) + Mathf.Abs(at.G - weathered.G) + Mathf.Abs(at.B - weathered.B) < 0.004f)
            {
                worn = (Condition)step;
            }
        }

        return worn;
    }

    // ------------------------------------------------------------------ its painted versions (A617, `building-versions.md §10`)

    /// <summary>
    /// A chapel's or church's shape on its ground: the nave along it, the porch to the door's side, and the end the drawn one had its
    /// bell-cote or tower at kept there whichever side that is — so it is never the ground that turns a chapel round.
    /// </summary>
    private static PlacedShape PlacedNave(BuildingShape shape, float hw, float hd, Vector2 doorOut)
    {
        int quarter = hw >= hd ? (doorOut.Y > 0.5f ? 2 : 0) : doorOut.X < -0.5f ? 3 : 1;
        return new PlacedShape(shape, Vector2.Zero, hw + RoofEaves, hd + RoofEaves, quarter, mirrored: quarter >= 2);
    }

    /// <summary>
    /// A chapel or a church in its painted version: the nave, its porch's step, then the bell-cote or the tower with its long shadow, and
    /// the game's own bell in front of it, swinging as ever (<see cref="Bell"/>). A ruin has no bell: a chapel its bell-cote's stump, a church its tower's painted wall top round a dark well.
    /// </summary>
    private static void NaveVersion(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, Color colour, bool church, bool fallenIn, Vector2 doorOut, bool? doorShut, Action stepAtTheWall)
    {
        BuildingShape shape = placed.Shape;
        ShapeLevel nave = shape.Levels[0], tower = shape.Levels[1];
        Color own = ChapelRoofColour(church, colour), tint = TintOf(own, shape.Colour), wear = WearOver(own, shape.Colour);
        ShapeShadow(pieces, frame, placed, nave);
        Vector2 front = placed.Way(new Vector2(0f, -1f));
        if (doorShut is bool shut && doorOut.Dot(front) > 0.5f)
        {
            StepAt(pieces, frame, placed.On(shape.Porch) + (front * 0.06f), front.X == 0f ? new Vector2(0.15f, 0.06f) : new Vector2(0.06f, 0.15f), shut);
        }
        else
        {
            stepAtTheWall();
        }

        ShapeRoof(pieces, frame, placed, nave, tint, wear, fallenIn, "face");
        Vector2 at = placed.On(new Vector2(shape.Bell[0], shape.Bell[1])), half = placed.Half(new Vector2(shape.Bell[2], shape.Bell[3]));
        if (fallenIn && !church)
        {
            BellCote(pieces, frame, at, (half.X, half.Y), own, fallenIn: true, 0);
            return;
        }

        SweptShadow(pieces, frame, at, half.X, half.Y, fallenIn ? 1.8f : tower.Lift);
        // Its stone does not wear as its slates do: a ruin's wall top stays pale round the dark.
        ShapeRoof(pieces, frame, placed, tower, fallenIn ? Colors.White.Lerp(tint, 0.3f) : tint, fallenIn ? default : wear, fallenIn: false, "storey");
        if (fallenIn)
        {
            var k = new YardKit(pieces, frame);
            Vector2[] well = HalfBox(at, half.X - 0.07f, half.Y - 0.07f, 0f);
            k.Fill("tower", well, TowerDark);
            k.Outline("tower", well, 0.85f, 2f);
            return;
        }

        Bell(pieces, frame, at, half.X, half.Y, shape.Bell[4]);
    }

    private static Vector2[] HalfBox(Vector2 at, float hw, float hd, float turn) => Box(at, 2f * hw, 2f * hd, turn);

    /// <summary>The chapel's bell-cote on the ridge at its west gable: a small shingled cap with a finial, its bell in front.</summary>
    private static void BellCote(List<RoofPiece> pieces, RoofFrame frame, Vector2 at, (float W, float D) size, Color wash, bool fallenIn, int seed)
    {
        var k = new YardKit(pieces, frame);
        if (fallenIn)
        {
            // Fallen with the roof: its posts' stumps on the ridge, and no bell.
            k.Fill("bell-cote", HalfBox(at, 0.104f, 0.104f, 0f), TowerDark with { A = 0.55f });
            k.Outline("bell-cote", HalfBox(at, 0.104f, 0.104f, 0f), 0.6f);
            return;
        }

        SweptShadow(pieces, frame, at, size.W, size.D, 2.6f);
        RoofFaces(pieces, frame, size.W, size.D, at, wash.Darkened(0.1f), RoofMaterial.Shingle, false, false, "bell-cote", seed + 5);
        k.Fill("bell-cote finial", HalfBox(at, 0.025f, 0.025f, 0f), Ink with { A = 0.8f });
        Bell(pieces, frame, at, size.W, size.D, 0.72f);
    }

    /// <summary>The church's tower at its west end: stone walls, a slate spire and its finial, its bell in front; open when ruined.</summary>
    private static void Tower(List<RoofPiece> pieces, RoofFrame frame, Vector2 at, float half, Color wash, bool fallenIn, int seed)
    {
        var k = new YardKit(pieces, frame);
        SweptShadow(pieces, frame, at, half, half, fallenIn ? 1.8f : 4.2f);
        Vector2[] walls = HalfBox(at, half, half, 0f);
        k.Fill("tower", walls, TowerStone);
        if (fallenIn)
        {
            // Its top fallen in: the walls' broken heads round a dark well, and no bell.
            k.Fill("tower", HalfBox(at, half - 0.07f, half - 0.07f, 0f), TowerDark with { A = 0.85f });
            k.Outline("tower", walls, 0.85f, 2f);
            return;
        }

        k.Outline("tower", walls, 0.9f, 2f);
        RoofFaces(pieces, frame, half - 0.07f, half - 0.07f, at, wash.Darkened(0.08f), RoofMaterial.Slate, false, false, "spire", seed + 7);
        k.Fill("spire finial", HalfBox(at, 0.03f, 0.03f, 0f), Ink with { A = 0.85f });
        Bell(pieces, frame, at, half, half, 1f);
    }

    /// <summary>
    /// ⭐ The bell (A493), in the view's tiles where the screen's down is +y: an arch of stone at the front of what it hangs in
    /// (its foot on the edge nearest the bottom of the screen, turned as the figures are, not as the building), dark inside; the
    /// headstock across its head (the <c>hub</c> the swing turns about, still); the bell and its clapper hung from it, a run of
    /// their own that swings (<see cref="TurnsWithTheSails"/>).
    /// </summary>
    private static void Bell(List<RoofPiece> pieces, RoofFrame frame, Vector2 at, float hw, float hd, float scale)
    {
        // The front edge: the lowest of the rectangle's corners on screen, under its middle.
        float front = float.MinValue;
        foreach (Vector2 c in HalfBox(at, hw, hd, 0f))
        {
            front = Mathf.Max(front, frame.At(c).Y);
        }

        // Its sizes are in tiles: × the frame's pixels a tile (1 in the cache, the probe's own when it draws).
        float s = scale * frame.At(Vector2.Zero).DistanceTo(frame.At(Vector2.Right));
        Vector2 foot = new(frame.At(at).X, front + (0.1f * s));
        List<(Vector2[] Points, string Part, Color Colour)> fills = BellPieces(foot, s);
        for (int i = 0; i < fills.Count; i++)
        {
            pieces.Add(new RoofPiece(RoofPieceKind.Fill, fills[i].Part, fills[i].Points, fills[i].Colour));
            if (i == 1)
            {
                pieces.Add(new RoofPiece(RoofPieceKind.Line, "belfry", ArchOf(foot, 0.17f * s, 0.4f * s), Ink with { A = 0.85f }, Width: 1.2f, Closed: true));
            }
        }

        pieces.Add(new RoofPiece(RoofPieceKind.Line, "hung bell", BellOutline(BellHeadOf(foot, s), s), Ink with { A = 0.85f }, Width: 1f, Closed: true));
    }

    /// <summary>Pure: the pieces that swing with a bell, or turn with a mill's sails — a run of their own either way.</summary>
    internal static bool Swings(RoofPiece piece) => TurnsWithTheSails(piece) || piece.Part == "hung bell";

    /// <summary>Pure: a bell's size (its scale) from its headstock — the <c>hub</c> piece is 0.2 of it across; 1 with none.</summary>
    internal static float BellScaleOf(List<RoofPiece> pieces)
    {
        foreach (RoofPiece piece in pieces)
        {
            if (piece.Kind == RoofPieceKind.Fill && piece.Part == "hub")
            {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (Vector2 p in piece.Points)
                {
                    lo = Mathf.Min(lo, p.X);
                    hi = Mathf.Max(hi, p.X);
                }

                return (hi - lo) / 0.2f;
            }
        }

        return 1f;
    }

    /// <summary>Pure: the headstock's middle — what the bell hangs from and swings about — over an arch's foot.</summary>
    internal static Vector2 BellHeadOf(Vector2 foot, float s) => foot + new Vector2(0f, -0.3f * s);

    /// <summary>Pure: the bell's fills in order — the arch's stone and its dark, the headstock (<c>hub</c>), the bell, its clapper.</summary>
    internal static List<(Vector2[] Points, string Part, Color Colour)> BellPieces(Vector2 foot, float s)
    {
        Vector2 head = BellHeadOf(foot, s);
        Vector2 B(float x, float y) => head + (new Vector2(x, y) * s);
        return new List<(Vector2[], string, Color)>
        {
            (ArchOf(foot, 0.17f * s, 0.4f * s), "belfry", TowerStone),
            (ArchOf(foot, 0.12f * s, 0.34f * s), "belfry", TowerDark),
            (new[] { B(-0.1f, -0.019f), B(0.1f, -0.019f), B(0.1f, 0.019f), B(-0.1f, 0.019f) }, "hub", BellBeam),
            (new[] { B(-0.045f, 0.012f), B(0.045f, 0.012f), B(0.062f, 0.11f), B(-0.062f, 0.11f) }, "hung bell", BellBronze),
            (new[] { B(-0.062f, 0.11f), B(0.062f, 0.11f), B(0.095f, 0.175f), B(-0.095f, 0.175f) }, "hung bell", BellBronze.Darkened(0.12f)),
            (new[] { B(-0.035f, 0.02f), B(-0.012f, 0.02f), B(-0.02f, 0.15f), B(-0.05f, 0.15f) }, "hung bell", BellShine),
            (new[] { B(-0.022f, 0.175f), B(0.022f, 0.175f), B(0.016f, 0.205f), B(-0.016f, 0.205f) }, "hung bell", TowerDark),
        };
    }

    private static Vector2[] BellOutline(Vector2 head, float s)
    {
        Vector2 B(float x, float y) => head + (new Vector2(x, y) * s);
        return new[] { B(-0.045f, 0.012f), B(0.045f, 0.012f), B(0.062f, 0.11f), B(0.095f, 0.175f), B(-0.095f, 0.175f), B(-0.062f, 0.11f) };
    }

    /// <summary>Pure: an arch standing on <paramref name="foot"/> — upright sides and a round head — <paramref name="tall"/> high in all.</summary>
    internal static Vector2[] ArchOf(Vector2 foot, float half, float tall)
    {
        var pts = new List<Vector2> { foot + new Vector2(-half, 0f), foot + new Vector2(half, 0f) };
        Vector2 middle = foot + new Vector2(0f, -(tall - half));
        for (int i = 0; i <= 8; i++)
        {
            float a = i * Mathf.Pi / 8f;
            pts.Add(middle + (new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * half));
        }

        return pts.ToArray();
    }

    /// <summary>A tall thing's shadow, swept from its foot down and right to where its top's would fall: the hull of the two squares.</summary>
    private static void SweptShadow(List<RoofPiece> pieces, RoofFrame frame, Vector2 at, float hw, float hd, float lift)
    {
        Vector2 off = frame.Local(new Vector2(0.13f, 0.17f) * lift);
        foreach (float grow in new[] { 0.04f, 0f, -0.04f })
        {
            var pts = new List<Vector2>();
            foreach (Vector2 c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            {
                Vector2 p = at + new Vector2(c.X * (hw + grow), c.Y * (hd + grow));
                pts.Add(p);
                pts.Add(p + off);
            }

            Vector2[] hull = Hull(pts);
            var screen = new Vector2[hull.Length];
            for (int i = 0; i < hull.Length; i++)
            {
                screen[i] = frame.At(hull[i]);
            }

            pieces.Add(new RoofPiece(RoofPieceKind.Fill, "shadow", screen, RoofShadow with { A = 0.16f }));
            if (grow == 0f)
            {
                HatchInto(pieces, frame, hull, "shadow", 1f);
            }
        }
    }

    /// <summary>Pure: the convex hull of the points (the monotone chain), counter-clockwise.</summary>
    internal static Vector2[] Hull(List<Vector2> pts)
    {
        pts.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        var h = new List<Vector2>();
        for (int pass = 0; pass < 2; pass++)
        {
            int start = h.Count;
            for (int j = 0; j < pts.Count; j++)
            {
                Vector2 p = pass == 0 ? pts[j] : pts[pts.Count - 1 - j];
                while (h.Count >= start + 2 && (h[^1] - h[^2]).Cross(p - h[^2]) <= 0f)
                {
                    h.RemoveAt(h.Count - 1);
                }

                h.Add(p);
            }

            h.RemoveAt(h.Count - 1);
        }

        return h.ToArray();
    }

    // ------------------------------------------------------------------ the bell's swing

    /// <summary>
    /// Once a tick, at the first chapel drawn in it (never a frame): whose bells ring — a chapel somebody walks to a service at,
    /// not their own work (the priest's daily walk is not a call); and while a grave is filled, every chapel and church with a
    /// priest seated tolls.
    /// </summary>
    private void NoteTheBells()
    {
        if (_world is not SimWorld world || world.Tick == _bellsNotedAt)
        {
            return;
        }

        _bellsNotedAt = world.Tick;
        _bellsCalling.Clear();
        _bellsTolling.Clear();
        bool aGraveIsFilled = false;
        foreach (Villager villager in world.Villagers)
        {
            if (!villager.Alive)
            {
                continue;
            }

            aGraveIsFilled |= villager.State == VillagerState.Burying;
            if (villager.State == VillagerState.WalkingToTheService
                && world.ChapelAt(new GridPos(villager.ErrandX, villager.ErrandY)) is Workplace chapel
                && chapel.Id != villager.WorkplaceId)
            {
                _bellsCalling.Add(chapel.Id);
            }
        }

        if (!aGraveIsFilled)
        {
            return;
        }

        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Kind == JobKind.Priest && !workplace.IsSite && workplace.WorkerIds.Count > 0)
            {
                _bellsTolling.Add(workplace.Id);
            }
        }
    }

    /// <summary>Pure: the bell's height after a frame — toward its call's or toll's, or to rest; paused (no seconds), held.</summary>
    internal static float BellHeightOn(float height, bool calling, bool tolling, double frameSeconds)
    {
        float want = calling ? 1f : tolling ? BellTollShare : 0f;
        return height < want
            ? Mathf.MoveToward(height, want, (float)frameSeconds / BellRingUpSeconds)
            : Mathf.MoveToward(height, want, (float)frameSeconds / BellRestSeconds);
    }

    /// <summary>Pure: the bell's swing (radians) at a height and a phase — through the run's turn, as a mill's sails' angle.</summary>
    internal static float BellSwingAt(float height, double phase) => BellSwingRadians * height * Mathf.Sin((float)phase);

    /// <summary>The bell's swing this frame, carried on its roof's cache; the phase runs at the call's pace or the toll's.</summary>
    private void SwingTheBell(RoofCache held, int id)
    {
        NoteTheBells();
        bool calling = _bellsCalling.Contains(id), tolling = _bellsTolling.Contains(id);
        if (calling || tolling)
        {
            held.BellTolls = !calling;
        }

        held.BellHeight = BellHeightOn(held.BellHeight, calling, tolling, _peopleFrameSeconds);
        if (held.BellHeight <= 0f)
        {
            held.BellPhase = 0.0;
            held.SailsAt = 0f;
            return;
        }

        double seconds = held.BellTolls ? BellTollSeconds : BellCallSeconds;
        held.BellPhase = (held.BellPhase + (_peopleFrameSeconds * Mathf.Tau / seconds)) % Mathf.Tau;
        held.SailsAt = BellSwingAt(held.BellHeight, held.BellPhase);
    }

    /// <summary>
    /// Pure: the rings round a bell as it strikes — at each end of its swing a pair, either side, spreading and fading until the
    /// next: how far out (in its arch's widths) and how strong (0 … 1), or none at rest.
    /// </summary>
    internal static (float Out, float Strength) BellRingAt(float height, double phase)
    {
        if (height <= 0.15f)
        {
            return (0f, 0f);
        }

        double since = (phase - (Mathf.Pi / 2.0) + Mathf.Tau) % Mathf.Pi;
        float t = (float)(since / Mathf.Pi);
        return (Mathf.Lerp(1.1f, 4f, t), Mathf.Pow(1f - t, 1.5f) * height);
    }

    /// <summary>The rings spreading from a bell that is ringing — a pair of arcs either side, the sound to come (A493).</summary>
    private void DrawTheBellRings(RoofCache held, float alpha)
    {
        if (held.BellHeight <= 0f || held.Hub == Vector2.Zero)
        {
            return;
        }

        (float spread, float strength) = BellRingAt(held.BellHeight, held.BellPhase);
        float a = strength * alpha * 0.8f;
        if (a <= 0.01f)
        {
            return;
        }

        Transform2D toScreen = TileToScreen();
        Vector2 bell = toScreen * (held.Hub + new Vector2(0f, 0.1f * held.BellScale));
        // In the bell's arch's widths, never under 6 px: at play zoom the bell is a speck and the rings are what reads.
        float unit = Mathf.Max(0.17f * held.BellScale * _pixelsPerTile, 6f);
        // A pale line on a dark edge, so it reads over a slate roof as over the grass.
        Color edge = AtNight(Ink), light = AtNight(BellRing);
        for (int i = 0; i < 2; i++)
        {
            float r = unit * (spread + (i * 0.7f));
            float k = a * (i == 0 ? 1f : 0.6f);
            foreach (float from in new[] { -0.55f, Mathf.Pi - 0.55f })
            {
                DrawArc(bell, r, from, from + 1.1f, 10, edge with { A = k * 0.7f }, 3.4f, true);
                DrawArc(bell, r, from, from + 1.1f, 10, light with { A = k }, 1.6f, true);
            }
        }
    }
}

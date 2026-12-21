using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE ANIMALS DRAWN AS ANIMALS (A298, <c>specs/bushes-and-animals.md</c>; the art queue's piece 4, Joe's play note (g): <i>"berry
/// bushes / gathering resources and animals for hunting, animated"</i>; his <i>"just power through all these"</i> — the recommended
/// option taken). The barn's cattle were cream discs and the woods' game brown ones. With the watercolour tick on, each is a small
/// animal standing side-on, as the people do: a cow cream and brown, a deer tawny with a white rump (a hart's antlers on one in three);
/// facing the way its path goes, stepping while it moves, its head down to graze while it is slow. ⛔ <b>Where each one is, and how it
/// wanders, is untouched</b> — the herd's spots and the woods' roam are the systems lane's (D366, livestock); the view asks the same
/// path a moment on for which way it faces and how fast it goes. With the tick off, the discs, to the byte.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Under this many tiles a second along its path an animal grazes, head down; over it, it walks.</summary>
    internal const float GrazeBelow = 0.009f;

    /// <summary>Pure: the way an animal faces, from where its path is now and a moment on: −1 left, +1 right; a standstill keeps
    /// the side its seed gives it.</summary>
    internal static float FacingOf(Vector2 now, Vector2 next, uint seed) =>
        Mathf.Abs(next.X - now.X) > 1e-5f ? Mathf.Sign(next.X - now.X) : ((seed & 1) == 0 ? 1f : -1f);

    /// <summary>Pure: whether an animal going <paramref name="tilesPerUnit"/> along its path is grazing.</summary>
    internal static bool Grazes(float tilesPerUnit) => tilesPerUnit < GrazeBelow;

    private static readonly Color CowHide = new("#e6dcc4"), CowPatch = new("#7a5034"), DeerHide = new("#a8743c"),
        DeerRump = new("#f0e8d8"), BeastInk = new("#2a2018"), Antler = new("#d8c8a8");

    /// <summary>
    /// One animal at <paramref name="feet"/> (screen), side-on: <paramref name="facing"/> −1 or +1, <paramref name="grazing"/> head
    /// down, <paramref name="step"/> the legs' phase while it walks.
    /// </summary>
    private void DrawTheBeast(Vector2 feet, bool deer, float facing, bool grazing, float step, uint seed)
    {
        // ⭐ Painted (A552); the drawn beast below with the watercolour off.
        if (PaintsPeople && DrawThePaintedBeast(deer ? PaintedDeerOf(seed) : PaintedCow, feet, facing, grazing, step, deer ? DeerLength : CowLength))
        {
            return;
        }

        using Picture picture = APicture();
        float u = _pixelsPerTile;
        float len = (deer ? 0.46f : 0.52f) * u;
        float legH = (deer ? 0.16f : 0.12f) * u;
        float rx = len * (deer ? 0.28f : 0.32f), ry = len * (deer ? 0.12f : 0.16f);
        var body = feet + new Vector2(0f, -legH - ry);
        Color hide = AtNight(deer ? DeerHide : CowHide), ink = AtNight(BeastInk with { A = 0.75f });
        float line = Mathf.Max(1f, u * 0.025f);

        // The shadow on the ground.
        PenFill(Ellipse(feet + new Vector2(0f, u * 0.01f), rx * 1.05f, u * 0.035f, 12), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f)));

        // The legs: the near and far pair swing against each other while it walks.
        float swing = grazing ? 0f : Mathf.Sin(step * Mathf.Tau) * 0.035f * u;
        foreach ((float x, float s) in new[] { (-0.62f, 1f), (-0.42f, -1f), (0.42f, 1f), (0.62f, -1f) })
        {
            Vector2 top = body + new Vector2(x * rx * facing, ry * 0.6f);
            PenLine(top, top + new Vector2(swing * s * facing, legH + (ry * 0.4f)), ink, line * (deer ? 0.9f : 1.2f));
        }

        // The body, the cow's patches or the deer's white rump, the ink round it.
        Vector2[] torso = Ellipse(body, rx, ry, 16);
        PenFill(torso, hide);
        if (deer)
        {
            PenFill(Ellipse(body + new Vector2(-rx * 0.82f * facing, -ry * 0.1f), ry * 0.55f, ry * 0.6f, 10), AtNight(DeerRump));
        }
        else
        {
            PenFill(Ellipse(body + new Vector2((((seed >> 3) & 3) - 1.5f) * rx * 0.25f * facing, -ry * 0.15f), rx * 0.32f, ry * 0.55f, 10), AtNight(CowPatch));
        }

        PenStroke(torso.Append(torso[0]).ToArray(), ink, line);

        // The tail behind, the neck and head before: the head down at the grass while it grazes.
        Vector2 rump = body + new Vector2(-rx * facing, -ry * 0.2f);
        PenLine(rump, rump + new Vector2(-0.04f * u * facing, ry * 1.1f), ink, line);
        Vector2 shoulder = body + new Vector2(rx * 0.8f * facing, -ry * 0.3f);
        Vector2 head = grazing
            ? feet + new Vector2((rx + (0.06f * u)) * facing, -0.03f * u)
            : shoulder + new Vector2(0.09f * u * facing, (deer ? -0.16f : -0.06f) * u);
        PenLine(shoulder, head, hide, (deer ? 0.05f : 0.09f) * u);
        Vector2[] skull = Ellipse(head, (deer ? 0.055f : 0.07f) * u, (deer ? 0.035f : 0.05f) * u, 10);
        PenFill(skull, hide);
        PenStroke(skull.Append(skull[0]).ToArray(), ink, line);
        if (deer && !grazing && seed % 3 == 0)
        {
            // a hart: two branched antlers
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 b = head + new Vector2(-0.01f * u * facing + (side * 0.012f * u), -0.03f * u);
                Vector2 t = b + new Vector2(side * 0.03f * u, -0.09f * u);
                PenLine(b, t, AtNight(Antler), line);
                PenLine(b + ((t - b) * 0.5f), b + ((t - b) * 0.5f) + new Vector2(0.03f * u * facing, -0.02f * u), AtNight(Antler), line);
            }
        }
    }

    /// <summary>
    /// ⭐ A beast's look as a row (W10, A400): the shape a kind is drawn in, so a second kind — and 7F's pig and goat — is a row,
    /// not a new painter. The cow keeps A298's own painter above (unchanged to the byte); a fleeced kind is drawn from a row.
    /// </summary>
    /// <param name="Len">Body length in tiles.</param>
    /// <param name="LegH">Leg height in tiles.</param>
    /// <param name="Rx">Body half-length, a share of <paramref name="Len"/>.</param>
    /// <param name="Ry">Body half-height, a share of <paramref name="Len"/>.</param>
    /// <param name="Hide">The body's colour.</param>
    /// <param name="Fleece">The body's edge in curls: 0 smooth; over 0.1 a fleece (shade under, light on top); under, a shorn stubble.</param>
    /// <param name="Face">The head's and ears' colour.</param>
    /// <param name="Legs">The legs' colour.</param>
    /// <param name="HeadRx">The head's half-width in tiles.</param>
    /// <param name="HeadRy">The head's half-height in tiles.</param>
    /// <param name="NeckW">The neck's width in tiles.</param>
    /// <param name="HeadUp">How far the head stands above the shoulder, in tiles (negative is up).</param>
    /// <param name="Tail">The tail's length, a share of the body's half-height.</param>
    /// <param name="LegW">The legs' pen, a share of the outline's.</param>
    internal sealed record BeastLook(
        float Len, float LegH, float Rx, float Ry, Color Hide, float Fleece, Color Face, Color Legs,
        float HeadRx, float HeadRy, float NeckW, float HeadUp, float Tail, float LegW)
    {
        /// <summary>A bristled crest along the spine, in this colour (7E's boar, A503); none on a kind without one.</summary>
        public Color? Crest { get; init; }

        /// <summary>A snout's disc at the head's front, in this colour (A503).</summary>
        public Color? Snout { get; init; }

        /// <summary>A tusk curled up from the jaw, in this colour (A503).</summary>
        public Color? Tusk { get; init; }

        /// <summary>A tail in a curl at the rump, in this colour, in the straight tail's place (7F's pig, A505).</summary>
        public Color? CurlTail { get; init; }

        /// <summary>A dark patch on the flank, in this colour (A505: one pig in three).</summary>
        public Color? Spot { get; init; }

        /// <summary>Horns swept back from the crown, in this colour (7F's goat, A505).</summary>
        public Color? Horns { get; init; }

        /// <summary>A beard hung from the chin, in this colour (A505).</summary>
        public Color? Beard { get; init; }
    }

    /// <summary>
    /// ⭐ Joe's sheep (A398, look A at strength 1): a white fleece in curls, a black face and legs — smaller and rounder than the
    /// cow, so the two read apart mixed on one pasture, in snow (the fleece edged in ink against the white) and at night.
    /// </summary>
    internal static readonly BeastLook Sheep = new(0.40f, 0.075f, 0.34f, 0.24f, new Color("#f1ece0"), 0.16f, new Color("#2e2620"),
        new Color("#2e2620"), 0.05f, 0.04f, 0.05f, -0.02f, 0.25f, 1.1f);

    /// <summary>A sheep shorn (A398): the fleece gone — slimmer, a pale pink-buff body, a stubble of a few strokes.</summary>
    internal static readonly BeastLook ShornSheep = Sheep with { Rx = Sheep.Rx * 0.88f, Ry = Sheep.Ry * 0.72f, Fleece = 0.04f, Hide = new Color("#e8d8c6") };

    /// <summary>Pure: the look a barn's kind is drawn in — a fleeced kind a sheep (shorn or not); <c>null</c> for the cow's own painter.</summary>
    internal static BeastLook? LookOf(bool fleeced, bool shorn) => !fleeced ? null : shorn ? ShornSheep : Sheep;

    /// <summary>
    /// One beast from its look, at <paramref name="feet"/> (screen), side-on — facing, grazing and step as <see cref="DrawTheBeast"/>'s.
    /// Drawn live, as the cows are: a few more polygons than a cow (the curled edge and the fleece's light and shade).
    /// </summary>
    private void DrawTheLook(Vector2 feet, BeastLook look, float facing, bool grazing, float step, uint seed)
    {
        // ⭐ A painted kind is its painting (A550); the rest are drawn.
        if (PaintsPeople && PaintedKindOf(look) is PaintedKind painted && DrawThePaintedBeast(painted, feet, facing, grazing, step, look.Len))
        {
            return;
        }

        using Picture picture = APicture();
        float u = _pixelsPerTile;
        float len = look.Len * u;
        float legH = look.LegH * u;
        float rx = len * look.Rx, ry = len * look.Ry;
        var body = feet + new Vector2(0f, -legH - (ry * 0.85f));
        Color hide = AtNight(look.Hide), ink = AtNight(BeastInk with { A = 0.75f });
        float line = Mathf.Max(1f, u * 0.025f);

        PenFill(Ellipse(feet + new Vector2(0f, u * 0.01f), rx * 1.05f, u * 0.035f, 12), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f)));

        float swing = grazing ? 0f : Mathf.Sin(step * Mathf.Tau) * 0.03f * u;
        foreach ((float x, float s) in new[] { (-0.55f, 1f), (-0.35f, -1f), (0.40f, 1f), (0.60f, -1f) })
        {
            Vector2 top = body + new Vector2(x * rx * facing, ry * 0.5f);
            PenLine(top, top + new Vector2(swing * s * facing, legH + (ry * 0.4f)), AtNight(look.Legs), line * look.LegW);
        }

        // The body: smooth, or an edge in curls (a fleece, or a shorn stubble).
        int n = look.Fleece > 0f ? 28 : 16;
        var torso = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n;
            float bump = look.Fleece > 0f ? 1f + (look.Fleece * Mathf.Abs(Mathf.Sin((a * 7f) + (seed % 7)))) - (look.Fleece * 0.5f) : 1f;
            torso[i] = body + new Vector2(rx * bump * Mathf.Cos(a), ry * bump * Mathf.Sin(a));
        }

        PenFill(torso, hide);
        if (look.Fleece > 0.1f)
        {
            // the fleece's shade underneath and its light on top (the valley's light is from the upper left)
            PenFill(Ellipse(body + new Vector2(0f, ry * 0.45f), rx * 0.82f, ry * 0.42f, 14), AtNight(look.Hide.Darkened(0.12f)));
            PenFill(Ellipse(body + new Vector2(-rx * 0.18f, -ry * 0.35f), rx * 0.5f, ry * 0.3f, 12), AtNight(look.Hide.Lightened(0.12f)));
        }
        else if (look.Fleece > 0f)
        {
            // shorn: the stubble's few short strokes
            for (int c = 0; c < 4; c++)
            {
                Vector2 p = body + new Vector2(((c * 0.29f) - 0.45f) * rx, -ry * 0.1f);
                PenLine(p, p + new Vector2(u * 0.012f, -u * 0.008f), ink with { A = 0.35f }, line * 0.6f);
            }
        }

        if (look.Spot is Color spot)
        {
            PenFill(Ellipse(body + new Vector2(rx * 0.15f * facing, -ry * 0.2f), rx * 0.35f, ry * 0.45f, 10), AtNight(spot));
        }

        PenStroke(torso.Append(torso[0]).ToArray(), ink, line);
        if (look.Crest is Color crest)
        {
            // ⭐ The boar's crest (A503): short bristles stood up along the spine, longest over the shoulder.
            for (int c = 0; c < 6; c++)
            {
                float along = (c / 5f) - 0.45f;
                Vector2 p = body + new Vector2(along * rx * 1.3f * facing, -ry * (0.95f - (0.1f * along * along)));
                float tall = u * (0.02f + (0.012f * (1f - Mathf.Abs(along - 0.25f))));
                PenLine(p, p + new Vector2(0.006f * u * facing, -tall), AtNight(crest), line * 1.1f);
            }
        }

        Vector2 rump = body + new Vector2(-rx * facing, -ry * 0.2f);
        if (look.CurlTail is Color curl)
        {
            // ⭐ The pig's curl (A505): a small loop at the rump.
            float r = Mathf.Max(1.2f, len * 0.05f);
            PenArc(rump + new Vector2(-r * facing, -r * 0.3f), r, 0f, Mathf.Tau * 0.85f, 10, AtNight(curl.Darkened(0.25f)), Mathf.Max(1f, line * 1.1f));
        }
        else
        {
            PenLine(rump, rump + new Vector2(-0.04f * u * facing, ry * look.Tail), ink, line);
        }

        Vector2 shoulder = body + new Vector2(rx * 0.85f * facing, -ry * 0.2f);
        Vector2 head = grazing
            ? feet + new Vector2((rx + (0.05f * u)) * facing, -0.025f * u)
            : shoulder + new Vector2(0.07f * u * facing, look.HeadUp * u);
        Color face = AtNight(look.Face);
        PenLine(shoulder, head, look.Fleece > 0.1f ? face : hide, look.NeckW * u);
        Vector2 ear = head + new Vector2(-0.02f * u * facing, -look.HeadRy * u * 0.6f);
        PenLine(ear, ear + new Vector2(-0.035f * u * facing, -0.01f * u), face, line * 1.6f);
        Vector2[] skull = Ellipse(head + new Vector2(0.01f * u * facing, 0f), look.HeadRx * u, look.HeadRy * u, 10);
        PenFill(skull, face);
        PenStroke(skull.Append(skull[0]).ToArray(), ink, line);
        if (look.Horns is Color horns)
        {
            // ⭐ The goat's horns (A505): up from the crown and swept back over the neck, in two strokes.
            Vector2 root = head + new Vector2(-look.HeadRx * u * 0.2f * facing, -look.HeadRy * u * 0.8f);
            Vector2 bend = root + new Vector2(-0.02f * u * facing, -0.045f * u);
            PenLine(root, bend, AtNight(horns), Mathf.Max(1f, line * 1.3f));
            PenLine(bend, bend + new Vector2(-0.035f * u * facing, 0.01f * u), AtNight(horns), Mathf.Max(1f, line * 1.1f));
        }

        if (look.Beard is Color beard)
        {
            Vector2 chin = head + new Vector2(look.HeadRx * u * 0.55f * facing, look.HeadRy * u * 0.7f);
            PenLine(chin, chin + new Vector2(-0.005f * u * facing, 0.035f * u), AtNight(beard), Mathf.Max(1f, line * 1.4f));
        }

        if (look.Snout is Color snout)
        {
            Vector2 nose = head + new Vector2((0.01f + look.HeadRx) * u * facing, look.HeadRy * u * 0.2f);
            PenFill(Ellipse(nose, look.HeadRy * u * 0.35f, look.HeadRy * u * 0.55f, 8), AtNight(snout));
            if (look.Tusk is Color tusk)
            {
                Vector2 jaw = nose + new Vector2(-look.HeadRx * u * 0.45f * facing, look.HeadRy * u * 0.5f);
                PenLine(jaw, jaw + new Vector2(0.012f * u * facing, -0.03f * u), AtNight(tusk), Mathf.Max(1f, line * 1.2f));
            }
        }
    }

    /// <summary>
    /// ⭐ THE SHEARING, A SHEEP AT A TIME (Joe's A403 pick over A402's mocks; his play note: <i>"the sheep in the field magically become
    /// shorn. that shearing needs a transition too - it is too abrupt"</i>). Pure: a look between two — the body's size, its curl and
    /// its hide; the rest is the first's.
    /// </summary>
    internal static BeastLook Between(BeastLook a, BeastLook b, float t) => a with
    {
        Rx = Mathf.Lerp(a.Rx, b.Rx, t), Ry = Mathf.Lerp(a.Ry, b.Ry, t), Fleece = Mathf.Lerp(a.Fleece, b.Fleece, t), Hide = a.Hide.Lerp(b.Hide, t),
    };

    /// <summary>
    /// Pure: how far a head under the shears is shorn, 0 to 1 and eased — the shearer's countdown (<paramref name="length"/> ticks, as
    /// <c>WorkTicksFor</c> gives it; <paramref name="remaining"/> left) and <paramref name="alpha"/> of the tick between, as the
    /// woodcutter's split and the grave's filling read theirs. When the countdown ends the sim counts the head (<c>ShearAHead</c>) and
    /// it is drawn shorn from then on, so the slimming meets the count and nothing snaps.
    /// </summary>
    internal static float ShornSoFar(int length, int remaining, double alpha)
    {
        int whole = Math.Max(1, length);
        float done = Mathf.Clamp((whole - Math.Clamp(remaining, 0, whole) + (float)alpha) / whole, 0f, 1f);
        return done * done * (3f - (2f * done));
    }

    /// <summary>How many of the last shorn keep their fleece on the grass while the shearing goes on (A403).</summary>
    internal const int FleecesLyingBehind = 3;

    /// <summary>
    /// Pure (A409): the last <paramref name="n"/> heads shorn — the highest shearing keys behind the barn's frontier (<c>ShearKey</c>,
    /// <c>ShearFrontier</c>, D1059), latest first. Their fleeces lie on the grass beside them while the flock is still being shorn.
    /// ⏳ Joe's A398 <i>"a fleece on the grass for a day"</i> still waits on a per-head shorn time; the barn's yard keeps the wool (A401).
    /// </summary>
    internal static List<int> LastShornOf(IReadOnlyList<long> keys, long frontier, int n)
    {
        var shorn = new List<int>();
        for (int head = 0; head < keys.Count; head++)
        {
            if (keys[head] < frontier)
            {
                shorn.Add(head);
            }
        }

        shorn.Sort((x, y) => keys[y].CompareTo(keys[x]));
        return shorn.Count > n ? shorn.GetRange(0, n) : shorn;
    }

    /// <summary>
    /// A barn's flock as the herdsman works it (A409): the last few shorn, the unshorn heads waiting at each shearing spot in the
    /// shearing's order, and the head grazing each home tile. ⭐ Kept, and rebuilt only when the frontier, the head, the zones or the
    /// buildings change (CLAUDE.md: nothing derivable rebuilt per frame) — the strips' keys ask the zone map for every head.
    /// </summary>
    private sealed record FlockAtWork(long Frontier, int Head, int Edits, int Buildings, long[] Keys, List<int> LastShorn,
        Dictionary<GridPos, List<int>> ShearAt, Dictionary<GridPos, int> TendAt);

    private readonly Dictionary<int, FlockAtWork> _flocksAtWork = new();

    private FlockAtWork FlockOf(SimWorld world, Workplace barn)
    {
        if (_flocksAtWork.TryGetValue(barn.Id, out FlockAtWork? kept) && kept.Frontier == barn.ShearFrontier && kept.Head == barn.HerdHead
            && kept.Edits == world.Zones.Edits && kept.Buildings == world.BuildingGeneration)
        {
            return kept;
        }

        var keys = new long[barn.HerdHead];
        var shearAt = new Dictionary<GridPos, List<int>>();
        var tendAt = new Dictionary<GridPos, int>();
        for (int head = 0; head < barn.HerdHead; head++)
        {
            keys[head] = world.ShearKey(barn, head);
            if (keys[head] >= barn.ShearFrontier)
            {
                GridPos spot = world.ShearingFold(barn) ?? barn.Tile;
                if (!shearAt.TryGetValue(spot, out List<int>? waiting))
                {
                    shearAt[spot] = waiting = new List<int>();
                }

                waiting.Add(head);
            }

            if (world.WhereToTend(barn, head) is GridPos home)
            {
                tendAt.TryAdd(home, head);
            }
        }

        foreach (List<int> waiting in shearAt.Values)
        {
            waiting.Sort((x, y) => keys[x].CompareTo(keys[y]));
        }

        var flock = new FlockAtWork(barn.ShearFrontier, barn.HerdHead, world.Zones.Edits, world.BuildingGeneration, keys,
            LastShornOf(keys, barn.ShearFrontier, FleecesLyingBehind), shearAt, tendAt);
        _flocksAtWork[barn.Id] = flock;
        return flock;
    }

    /// <summary>
    /// The beast a herdsman has in hand (A409, the seam `warm-clothing.md §12.5`): shearing, the next unshorn head shorn from his spot
    /// — the second of two hands on one spot the one after it; tending, the head grazing the tile he walked out to. Null when none.
    /// </summary>
    private int? BeastAtHand(SimWorld world, Workplace barn, Villager v)
    {
        FlockAtWork flock = FlockOf(world, barn);
        var spot = new GridPos(v.ErrandX, v.ErrandY);
        if (v.State == VillagerState.TendingTheHerd)
        {
            return flock.TendAt.TryGetValue(spot, out int tended) ? tended : null;
        }

        if (!flock.ShearAt.TryGetValue(spot, out List<int>? waiting))
        {
            return null;
        }

        int before = 0;
        foreach (int id in barn.WorkerIds)
        {
            if (id == v.Id)
            {
                break;
            }

            if (world.FindVillager(id) is { State: VillagerState.Shearing, ActionTicksRemaining: > 0 } other && other.ErrandX == v.ErrandX
                && other.ErrandY == v.ErrandY)
            {
                before++;
            }
        }

        return before < waiting.Count ? waiting[before] : null;
    }

    /// <summary>
    /// ⭐ The heads under the shears at a barn this frame, each with how far it is shorn (A404, re-keyed A409): each of the barn's
    /// herdsmen in <c>Shearing</c> with his countdown running has the beast at his spot (<see cref="BeastAtHand"/>). Empty unless the sim
    /// says the flock is owed its shearing (summer, a fleeced kind, heads unshorn).
    /// </summary>
    private List<(int Beast, float Done)> UnderTheShears(SimWorld world, Workplace barn)
    {
        var under = new List<(int, float)>();
        if (!world.ShearIsOwed(barn))
        {
            return under;
        }

        foreach (int id in barn.WorkerIds)
        {
            if (world.FindVillager(id) is { State: VillagerState.Shearing, ActionTicksRemaining: > 0 } shearer
                && BeastAtHand(world, barn, shearer) is int head)
            {
                // ⭐ The shears start when he has stopped at it (A410): the first tick's walk-in is not shearing.
                int length = world.WorkTicksFor(shearer, JobKind.Herdsman, world.Config.ShearTicks);
                double at = shearer.ActionTicksRemaining >= length ? SnipsFrom(_alpha) : _alpha;
                under.Add((head, ShornSoFar(length, shearer.ActionTicksRemaining, at)));
            }
        }

        return under;
    }

    /// <summary>The last shorn whose fleeces lie on the grass (A409): none once the flock is done, or with nobody at the barn.</summary>
    private List<int> FleecesOnTheGrass(SimWorld world, Workplace barn) =>
        barn.WorkerIds.Count > 0 && world.ShearIsOwed(barn) ? FlockOf(world, barn).LastShorn : new List<int>();

    private static readonly Color FleeceLaidOut = new("#f1ece0");

    /// <summary>
    /// A fleece come off in one piece and opened out on the grass, <paramref name="grown"/> of the way off (it grows as the sheep beside
    /// it slims): a curled mat in the fleece's white, its light on top, edged in ink as the sheep are.
    /// </summary>
    private void DrawAFleeceOnTheGrass(Vector2 at, float grown)
    {
        using Picture picture = APicture();
        float u = _pixelsPerTile;
        float size = Mathf.Max(0.3f, grown);
        float rx = 0.15f * u * size, ry = 0.08f * u * size;
        var mat = new Vector2[24];
        for (int i = 0; i < mat.Length; i++)
        {
            float a = Mathf.Tau * i / mat.Length;
            float bump = 1f + (0.12f * Mathf.Abs(Mathf.Sin(a * 6f)));
            mat[i] = at + new Vector2(rx * bump * Mathf.Cos(a), ry * bump * Mathf.Sin(a));
        }

        float shown = Mathf.Clamp(grown * 1.5f, 0f, 1f);
        PenFill(Ellipse(at + new Vector2(u * 0.012f, u * 0.018f), rx * 1.05f, ry * 1.05f, 14), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f * shown)));
        PenFill(mat, AtNight(FleeceLaidOut) with { A = shown });
        PenFill(Ellipse(at + new Vector2(-rx * 0.15f, -ry * 0.2f), rx * 0.55f, ry * 0.45f, 12), AtNight(FleeceLaidOut.Lightened(0.12f)) with { A = shown });
        PenStroke(mat.Append(mat[0]).ToArray(), AtNight(BeastInk with { A = 0.75f * shown }), Mathf.Max(1f, u * 0.025f));
    }

    private static Vector2[] Ellipse(Vector2 c, float rx, float ry, int n)
    {
        var points = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n;
            points[i] = c + new Vector2(rx * Mathf.Cos(a), ry * Mathf.Sin(a));
        }

        return points;
    }
}

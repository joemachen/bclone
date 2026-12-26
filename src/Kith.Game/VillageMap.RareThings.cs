using Godot;

namespace Kith.Game;

/// <summary>A thing painted on the rarer yards' sheet (A648, A649; <c>awaiting-paint.md §8</c>).</summary>
internal enum RareThing
{
    Sty,
    Coop,
    Copper,
    OpenCopper,
    Trestle,
    Hopscotch,
    Cask,
    Eggs,
    Ball,
    Pot,
    MashTun,
    Stillage,
    Hoop,
    Bell,
    OpenPork,
    Pork,
    Fleece,
    Stake,
    Sign,
    HayRack,
}

/// <remarks>
/// ⭐⭐ WHAT STANDS IN THE RARER YARDS, PAINTED (A649; Joe's <i>"A for all"</i> to the mocks of A648; <c>awaiting-paint.md §8</c>): a
/// brewery's copper, mash tun and racked casks; a tavern's table, sign, casks and pot; the school's playground; a barn's sty, coop and
/// goats' rack, and its pork, eggs and fleeces — each laid as one textured quad in its building's frame, once, never a frame. And what is
/// drawn each frame because it comes and goes: a fleece on the grass at shearing, the stake the trading boat is tied to. Two strips that
/// repeat along their length have paintings of their own: the boat's rope, and the snow along a woven fence. The shearing fold's hurdles
/// are the holding pen's (<see cref="ThePaintedHurdles"/>), Joe's pick.
/// </remarks>
public partial class VillageMap
{
    internal const string RareThingsAt = "res://textures/buildings/rare_things.png";

    /// <summary>The boat's rope: 448 × 32, thirty-two turns of its lay to a repeat.</summary>
    internal const string BoatRopeAt = "res://textures/buildings/boat/boat_rope.png";

    /// <summary>The snow on a woven fence: 640 × 64, a stake every 64 pixels.</summary>
    internal const string WattleSnowAt = "res://textures/ground/wattle_snow.png";

    /// <summary>The rarer things' sheet, its side in pixels.</summary>
    internal const float RareSheet = 1024f;

    /// <summary>How far one repeat of the rope runs, and how wide the painted strip lies, in tiles.</summary>
    internal const float RopeRepeatTiles = 1.1375f, RopeWidth = 0.084f;

    /// <summary>The snow's stakes to a repeat, and the wattle's: the one is laid over the other, stake on stake.</summary>
    internal const float SnowStakes = 10f, WattleStakes = 12f;

    private readonly Dictionary<string, CanvasTexture?> _repeatingStrips = new();

    /// <summary>Each thing's box on the sheet, in its pixels.</summary>
    internal static Rect2 RareThingBox(RareThing thing) => thing switch
    {
        RareThing.Sty => new Rect2(0, 0, 380, 340),
        RareThing.Coop => new Rect2(380, 0, 380, 300),
        RareThing.Copper => new Rect2(760, 0, 220, 220),
        RareThing.OpenCopper => new Rect2(760, 220, 220, 220),
        RareThing.Trestle => new Rect2(380, 300, 280, 220),
        RareThing.Hopscotch => new Rect2(0, 340, 380, 130),
        RareThing.Cask => new Rect2(660, 300, 100, 70),
        RareThing.Eggs => new Rect2(660, 370, 100, 100),
        RareThing.Ball => new Rect2(660, 470, 50, 50),
        RareThing.Pot => new Rect2(760, 440, 160, 160),
        RareThing.MashTun => new Rect2(920, 440, 104, 104),
        RareThing.Stillage => new Rect2(0, 470, 240, 140),
        RareThing.Hoop => new Rect2(240, 520, 220, 110),
        RareThing.Bell => new Rect2(460, 520, 170, 160),
        RareThing.OpenPork => new Rect2(630, 520, 90, 90),
        RareThing.Pork => new Rect2(630, 610, 90, 90),
        RareThing.Fleece => new Rect2(720, 600, 150, 100),
        RareThing.Stake => new Rect2(870, 648, 100, 100),
        RareThing.Sign => new Rect2(0, 630, 180, 140),
        _ => new Rect2(180, 635, 240, 95),
    };

    /// <summary>One of the rarer things about <paramref name="at"/>, <paramref name="perTile"/> of the sheet's pixels to a tile; <paramref name="flip"/>: seen in a mirror across its length.</summary>
    private static void RareQuad(YardKit k, string part, RareThing thing, Vector2 at, float turn, float perTile, bool flip = false)
    {
        Rect2 box = RareThingBox(thing);
        PaintedQuad(k, part, RoofMaterial.RareThings, new Rect2(box.Position / RareSheet, box.Size / RareSheet), at, box.Size.X / 2f / perTile, (flip ? -1f : 1f) * box.Size.Y / 2f / perTile, turn, Colors.White);
    }

    // ------------------------------------------------------------------ the brewery

    /// <summary>The copper from above in its ring of brick, <paramref name="r"/> the vessel's half width — shut under a wooden lid, or open, the wort in it and a paddle across.</summary>
    private static void CopperVessel(YardKit k, Vector2 at, float r, bool open)
    {
        k.Shade("copper shadow", Oval(at, r * 1.25f, r * 1.25f, 0f, 16), 0.45f);
        RareQuad(k, open ? "open copper" : "copper", open ? RareThing.OpenCopper : RareThing.Copper, at, 0f, 75f / r);
    }

    /// <summary>The mash tun: a wide open tub of staves, hooped with iron, the mash in it.</summary>
    private static void MashTun(YardKit k, Vector2 at, float r)
    {
        k.Shade("mash tun shadow", Oval(at, r, r, 0f, 14), 0.35f);
        RareQuad(k, "mash tun", RareThing.MashTun, at, 0f, 50f / r);
    }

    /// <summary>Three empty casks racked on a timber stillage — the brewery's dressing.</summary>
    private static void Stillage(YardKit k, Vector2 at, float turn)
    {
        k.Shade("stillage shadow", Box(at, 0.36f, 0.18f, turn), 0.3f);
        RareQuad(k, "stillage", RareThing.Stillage, at, turn, 575f);
    }

    // ------------------------------------------------------------------ the tavern

    /// <summary>A cask on its side from above.</summary>
    private static void CaskLying(YardKit k, string part, Vector2 at, float turn, float length)
    {
        k.Shade("cask shadow", Box(at, length, length * 0.65f, turn), 0.3f);
        RareQuad(k, part, RareThing.Cask, at, turn, 92f / length);
    }

    /// <summary>An outside table with a bench either side, two mugs left on it.</summary>
    private static void Trestle(YardKit k, Vector2 at, float turn)
    {
        k.Shade("trestle shadow", Box(at, 0.46f, 0.36f, turn), 0.25f);
        RareQuad(k, "trestle", RareThing.Trestle, at, turn, 515f);
    }

    /// <summary>The sign: an iron arm out from the front wall beside the door, the red board hung from it, a gold tankard on it.</summary>
    private static void HangingSign(YardKit k, Vector2 wall, Vector2 across, Vector2 outward)
    {
        // The painting's arm starts at its upper left and the board hangs below: turned along the wall, and mirrored where "below" is the wall's side.
        float turn = across.Angle();
        Vector2 middle = wall + (across.Normalized() * (166f / 1060f)) + (outward * (80f / 1060f));
        k.Shade("sign shadow", Box(middle + (across.Normalized() * 0.02f) + (outward * 0.04f), 0.23f, 0.14f, turn), 0.45f);
        RareQuad(k, "sign", RareThing.Sign, middle, turn, 530f, flip: new Vector2(-across.Y, across.X).Dot(outward) < 0f);
    }

    /// <summary>⭐ The tavern's pot (<c>kitchen-art.md §2.3</c>) from above: a ring of stones round the embers, the black pot on its three legs and the stew in it. Its middle is where the steam rises.</summary>
    private static void PotOnTheFire(YardKit k, Vector2 at) => RareQuad(k, "pot", RareThing.Pot, at, 0f, 530f);

    // ------------------------------------------------------------------ the school's playground

    /// <summary>A hopscotch scratched in the earth — one, one, two, one, two, one, then the round home — a pebble in the third.</summary>
    private static void Hopscotch(YardKit k, Vector2 at, float t) => RareQuad(k, "hopscotch", RareThing.Hopscotch, Tn(at, 0.05f, 0f, t), t, 495f);

    /// <summary>A hoop lying in the yard about <paramref name="at"/>, and the stick that drives it.</summary>
    private static void Hoop(YardKit k, Vector2 at, float t) => RareQuad(k, "hoop", RareThing.Hoop, Tn(at, 108f / 1040f, 0f, t), t, 520f);

    private static void LeatherBall(YardKit k, Vector2 at)
    {
        k.Shade("ball shadow", Oval(at, 0.035f, 0.035f, 0f, 10), 0.3f);
        RareQuad(k, "ball", RareThing.Ball, at, 0f, 550f);
    }

    /// <summary>The school bell from above: two posts and a beam, the bronze bell hung between, its rope.</summary>
    private static void SchoolBell(YardKit k, Vector2 at, float t)
    {
        k.Shade("bell shadow", Box(at, 0.28f, 0.1f, t), 0.9f);
        RareQuad(k, "bell", RareThing.Bell, at, t, 520f);
    }

    // ------------------------------------------------------------------ the barn's beasts

    /// <summary>⭐ The pigs' sty (A505): a woven pen on churned mud, a low roof of boards in one corner, a trough of swill, a gap for the gate.</summary>
    private static void Sty(YardKit k, Vector2 at, float turn) => RareQuad(k, "sty", RareThing.Sty, at, turn, 500f);

    /// <summary>⭐ The hens' coop (A505): a little thatched house on legs, a ladder down to the ground and grain scattered at its foot.</summary>
    private static void Coop(YardKit k, Vector2 at, float turn)
    {
        k.Shade("coop shadow", Box(Tn(at, -0.05f, -0.03f, turn), 0.38f, 0.3f, turn), 0.5f);
        RareQuad(k, "coop", RareThing.Coop, Tn(at, 0.06f, 0.03f, turn), turn, 500f);
    }

    /// <summary>The goats' hay rack (A505): a slatted manger on posts, hay showing through.</summary>
    private static void HayRack(YardKit k, Vector2 at, float turn)
    {
        k.Shade("hay rack shadow", Box(at, 0.43f, 0.14f, turn), 0.4f);
        RareQuad(k, "hay rack", RareThing.HayRack, at, turn, 520f);
    }

    /// <summary>Where the <paramref name="i"/>th of a barn's things lies about <paramref name="at"/>: two by two.</summary>
    private static Vector2 TwoByTwo(Vector2 at, int i, float along, float across, float turn) =>
        Tn(at, ((i % 2) - 0.5f) * along, ((i / 2) - 0.5f) * across, turn);

    /// <summary>The slaughter's pork salted down (A505): a barrel a stock level, the lid off one to show the joints in their salt.</summary>
    private static void SaltBarrels(YardKit k, Vector2 at, float turn, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 c = TwoByTwo(at, i, 0.2f, 0.18f, turn);
            k.Shade("barrel shadow", Oval(c, 0.075f, 0.075f, 0f, 12), 0.35f);
            RareQuad(k, i == 0 ? "open salt barrel" : "salt barrel", i == 0 ? RareThing.OpenPork : RareThing.Pork, c, i * 1.3f, 540f);
        }
    }

    /// <summary>The day's eggs gathered (A505): a round basket a stock level, lined with straw.</summary>
    private static void EggBaskets(YardKit k, Vector2 at, float turn, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 c = TwoByTwo(at, i, 0.2f, 0.18f, turn);
            k.Shade("basket shadow", Oval(c, 0.08f, 0.08f, 0f, 12), 0.25f);
            RareQuad(k, "egg basket", RareThing.Eggs, c, i * 2.1f, 565f);
        }
    }

    /// <summary>⭐ Shorn fleeces laid open in the yard (W10, A400), one a stock level, each lying its own way.</summary>
    private static void Fleeces(YardKit k, Vector2 at, float turn, int count, int seed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 c = TwoByTwo(at, i, 0.27f, 0.19f, turn);
            float lie = turn + ((Hash01(seed, i, 91) - 0.5f) * 0.8f);
            k.Shade("fleece shadow", Oval(c, 0.13f, 0.08f, lie, 12), 0.3f);
            RareQuad(k, "fleece", RareThing.Fleece, c, lie, 540f);
        }
    }

    // ------------------------------------------------------------------ drawn each frame

    /// <summary>A fleece come off in one piece and opened out on the grass, <paramref name="grown"/> of the way off (it grows as the sheep beside it slims).</summary>
    private void DrawAFleeceOnTheGrass(Vector2 at, float grown)
    {
        if (RoofTextureOf(RoofMaterial.RareThings) is CanvasTexture sheet)
        {
            var size = new Vector2(0.32f, 0.32f * 2f / 3f) * _pixelsPerTile * Mathf.Max(0.3f, grown);
            DrawTextureRectRegion(sheet, new Rect2(at - (size / 2f), size), RareThingBox(RareThing.Fleece), AtNight(Colors.White) with { A = Mathf.Clamp(grown * 1.5f, 0f, 1f) });
        }
    }

    /// <summary>A strip that repeats along its length, loaded once; null (and said once) if missing.</summary>
    private CanvasTexture? RepeatingStrip(string at, string what)
    {
        if (!_repeatingStrips.TryGetValue(at, out CanvasTexture? held))
        {
            _repeatingStrips[at] = held = AStripPainting(at, what);
        }

        return held;
    }

    internal CanvasTexture? ThePaintedRope() => RepeatingStrip(BoatRopeAt, "boat: the rope");

    internal CanvasTexture? ThePaintedFenceSnow() => RepeatingStrip(WattleSnowAt, "yards: the snow on a woven fence");

    /// <summary>
    /// Pure: a rope from the hull to its stake (tile space), slack in the middle: a ribbon <see cref="RopeWidth"/> across, its painting run
    /// along its own length so the lay is never stretched.
    /// </summary>
    internal static (Vector2[] Points, Vector2[] Uvs, int[] Indices) RopeStrip(Vector2 from, Vector2 stake)
    {
        const int parts = 14;
        Vector2 slack = ((from + stake) / 2f) + (new Vector2(0f, 0.12f) * from.DistanceTo(stake));
        var line = new Vector2[parts + 1];
        for (int i = 0; i <= parts; i++)
        {
            float t = i / (float)parts;
            line[i] = from.Lerp(slack, t).Lerp(slack.Lerp(stake, t), t);
        }

        var points = new Vector2[(parts + 1) * 2];
        var uvs = new Vector2[points.Length];
        var indices = new int[parts * 6];
        float run = 0f;
        for (int i = 0; i <= parts; i++)
        {
            Vector2 half = (line[Math.Min(parts, i + 1)] - line[Math.Max(0, i - 1)]).Normalized().Orthogonal() * (RopeWidth / 2f);
            run += i == 0 ? 0f : line[i].DistanceTo(line[i - 1]);
            points[i * 2] = line[i] - half;
            points[(i * 2) + 1] = line[i] + half;
            uvs[i * 2] = new Vector2(run / RopeRepeatTiles, 0f);
            uvs[(i * 2) + 1] = new Vector2(run / RopeRepeatTiles, 1f);
            if (i > 0)
            {
                int a = (i - 1) * 2, n = (i - 1) * 6;
                (indices[n], indices[n + 1], indices[n + 2], indices[n + 3], indices[n + 4], indices[n + 5]) = (a, a + 2, a + 3, a, a + 3, a + 1);
            }
        }

        return (points, uvs, indices);
    }

    /// <summary>The ropes that tie the boat up and the stakes on the bank they are made fast to (A528), their ribbons kept with them.</summary>
    private void DrawTheBoatsRopes()
    {
        if (ThePaintedRope() is not CanvasTexture rope || RoofTextureOf(RoofMaterial.RareThings) is not CanvasTexture sheet)
        {
            return;
        }

        foreach ((Vector2[] points, Vector2[] uvs, int[] indices, Vector2 stake) in _boatRopes)
        {
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), indices, OnScreen(points), new[] { AtNight(Colors.White) }, uvs, texture: rope.GetRid());
            Vector2 at = ToScreen(stake);
            DrawCircle(at + (new Vector2(0.03f, 0.04f) * _pixelsPerTile), 0.085f * _pixelsPerTile, BoatShadowWash);
            Vector2 size = new Vector2(0.26f, 0.26f) * _pixelsPerTile;
            DrawTextureRectRegion(sheet, new Rect2(at - (size / 2f), size), RareThingBox(RareThing.Stake), AtNight(Colors.White));
        }
    }

    /// <summary>
    /// Pure: one run of the shearing fold's hurdles (tile space) — the holding pen's woven panels, whole ones to a run whatever its length,
    /// their caps up the screen on a run across and to the right on one down; a run across stands a little up from its line.
    /// </summary>
    internal static (Vector2[] Points, Vector2[] Uvs) FoldHurdle(Vector2 from, Vector2 to)
    {
        bool across = Mathf.Abs(to.X - from.X) >= Mathf.Abs(to.Y - from.Y);
        (Vector2 a, Vector2 b) = (across ? from.X <= to.X : from.Y <= to.Y) ? (from, to) : (to, from);
        Vector2 half = (across ? Vector2.Down : Vector2.Left) * (HurdleWidth / 2f), up = across ? new Vector2(0f, -0.05f) : Vector2.Zero;
        float u = Math.Max(1, Mathf.RoundToInt(a.DistanceTo(b) / (HurdleRepeatTiles / 4f))) / 4f;
        return (new[] { a + up - half, b + up - half, b + up + half, a + up + half }, new Vector2[] { new(0f, 0f), new(u, 0f), new(u, 1f), new(0f, 1f) });
    }

    private void DrawAHurdle(Vector2 from, Vector2 to)
    {
        if (ThePaintedHurdles() is CanvasTexture painting)
        {
            (Vector2[] points, Vector2[] uvs) = FoldHurdle(from, to);
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), StripIndices, OnScreen(points), new[] { AtNight(Colors.White) }, uvs, texture: painting.GetRid());
        }
    }
}

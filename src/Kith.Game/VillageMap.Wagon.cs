using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ TOBIN'S WAGON (A433, <c>specs/caravan-art.md §6</c>; Joe's C1 and K2 at A423, built at his *"Yes, all four"*). The systems
/// lane's stand-in (flat shapes in the boat's way, W11) replaced by the art lane's picture, as <c>caravan.md §8</c> asked: on his road
/// a covered wagon side-on — a linen tilt on hoops with a red stripe at its foot, spoked wheels that turn as he drives — two oxen at
/// the yoke and Tobin walking at their heads; at his stand by the trading post (D1104), K2: the tilt rolled back over the load (hay,
/// two casks, hides, a sack), the pole grounded and the oxen out of it grazing beside the wagon, Tobin at its tail. Everything faces
/// the way he drives, left or right, as every figure on the map is drawn (D1107's heading, read side-on).
/// <para>
/// ⛔ Nothing is kept or rebuilt a frame but the side he faces: the pose is <see cref="WhereTheCarterIs"/>'s lerp, the oxen are the
/// pastures' own painter (<see cref="DrawTheLook"/>), Tobin a merchant's figure from the people's cache.
/// </para>
/// </remarks>
public partial class VillageMap
{
    private static readonly Color OxHide = new("#9a6a42"), OxFace = new("#7a4e2e"), OxLegs = new("#4e3422"), OxHorn = new("#e8dcc0");

    private static readonly Color WagonWood = new("#8a6238"), WagonDark = new("#5a4028"), WagonIron = new("#3a3430"), WagonTilt = new("#ece2c8"),
        WagonTiltShade = new("#cfc2a2"), WagonStripe = new("#a83a2c"), WagonHay = new("#d8bf68"), WagonHayDark = new("#b89a48"),
        WagonCask = new("#8a5a2e"), WagonHide = new("#7a5034"), WagonSack = new("#cbb48a");

    /// <summary>A draught ox (A422): longer and lower than the cow, a ruddy hide and pale horns.</summary>
    internal static readonly BeastLook DraughtOx = new(0.64f, 0.15f, 0.33f, 0.17f, OxHide, 0f, OxFace, OxLegs, 0.075f, 0.055f, 0.11f, 0.0f, 1.0f, 1.3f);

    /// <summary>The figure Tobin is painted as: one id, so the people's cache keeps one Tobin.</summary>
    private const int TobinsFigure = 7001;

    /// <summary>The side Tobin faces, +1 right or −1 left — kept, so a drive straight up or down the map keeps the side it had.</summary>
    private float _tobinFacing = 1f;

    /// <summary>
    /// Where each piece of Tobin's turnout stands on screen this frame: the wagon's middle on the ground, the side it faces, whether
    /// the oxen are out of the pole (at his stand), Tobin's feet, and the near and far ox's feet.
    /// </summary>
    internal readonly record struct TobinsPose(Vector2 Wagon, float Facing, bool Unhitched, Vector2 Tobin, Vector2 NearOx, Vector2 FarOx);

    /// <summary>
    /// Tobin's turnout posed where <see cref="WhereTheCarterIs"/> has him: hitched while he drives (setting out, coming in, leaving),
    /// unhitched while he stands. The one place the drawing, a click and the probe read it from. Null while he is off the map.
    /// </summary>
    internal TobinsPose? PoseTobin(SimWorld world)
    {
        if (WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return null;
        }

        _tobinFacing = TobinFacesAfter(_tobinFacing, h);
        float f = _tobinFacing, u = _pixelsPerTile;
        Vector2 feet = ToScreen(at);
        if (world.Carter is { Arrived: true, Leaving: false })
        {
            return new TobinsPose(feet, f, true, feet + new Vector2(-0.62f * u * f, 0.14f * u), feet + new Vector2(1.55f * u * f, 0.12f * u), feet + new Vector2(1.15f * u * f, -0.20f * u));
        }

        Vector2 team = feet + new Vector2(0.95f * u * f, 0f);
        return new TobinsPose(feet, f, false, team + new Vector2(0.62f * u * f, 0.18f * u), team, team + new Vector2(0.12f * u * f, -0.14f * u));
    }

    /// <summary>
    /// Pure: the side he faces after a heading <paramref name="heading"/> — its own side when it leans left or right, the side he
    /// <paramref name="kept"/> when it runs (nearly) straight up or down the map, so a turn there never flips him back and forth.
    /// </summary>
    internal static float TobinFacesAfter(float kept, Vector2 heading) => Mathf.Abs(heading.X) > 0.2f ? Mathf.Sign(heading.X) : kept;

    /// <summary>Tobin's turnout, C1 on the road and K2 at his stand, with the chevron over him while he waits to be greeted.</summary>
    private void DrawTheCarter()
    {
        SimWorld world = _world!;
        if (PoseTobin(world) is not TobinsPose pose)
        {
            return;
        }

        float f = pose.Facing;
        if (!pose.Unhitched)
        {
            float step = (float)((world.Tick + _alpha) * 3.0);
            DrawTheOx(pose.FarOx, f, step + 0.5f, far: true);
            DrawTheWagon(pose.Wagon, f, covered: true, resting: false, step);
            DrawTheOx(pose.NearOx, f, step, far: false);
            DrawTheYoke(pose.NearOx, f);
            DrawTobin(pose.Tobin, f, walking: true);
        }
        else
        {
            DrawTheWagon(pose.Wagon, f, covered: false, resting: true, 0f);
            DrawTheLook(pose.FarOx, DraughtOx, f, true, 0f, 77u);
            DrawTheOxHorns(pose.FarOx, f, grazing: true);
            DrawTheLook(pose.NearOx, DraughtOx, -f, true, 0f, 80u);
            DrawTheOxHorns(pose.NearOx, -f, grazing: true);
            DrawTobin(pose.Tobin, f, walking: false);
        }

        if (world.CarterWaiting)
        {
            float r = Mathf.Max(2.5f, _pixelsPerTile * 0.16f);
            float bob = Mathf.Sin((float)_peopleClock * 4f) * r * 0.5f;
            DrawTheChevron(pose.Tobin - new Vector2(0f, PersonPixels + (r * 1.6f) + bob), r, 1f);
        }
    }

    /// <summary>An ox at the yoke, stepping; the far one a shade darker.</summary>
    private void DrawTheOx(Vector2 feet, float f, float step, bool far)
    {
        BeastLook look = far ? DraughtOx with { Hide = OxHide.Darkened(0.12f), Face = OxFace.Darkened(0.12f) } : DraughtOx;
        DrawTheLook(feet, look, f, false, step, far ? 5u : 9u);
        DrawTheOxHorns(feet, f, grazing: false);
    }

    /// <summary>The ox's head as <see cref="DrawTheLook"/> puts it, for the horns and the yoke.</summary>
    private Vector2 OxHead(Vector2 feet, float f, bool grazing)
    {
        float u = _pixelsPerTile, len = DraughtOx.Len * u, legH = DraughtOx.LegH * u, rx = len * DraughtOx.Rx, ry = len * DraughtOx.Ry;
        var body = feet + new Vector2(0f, -legH - (ry * 0.85f));
        Vector2 shoulder = body + new Vector2(rx * 0.85f * f, -ry * 0.2f);
        return grazing ? feet + new Vector2((rx + (0.05f * u)) * f, -0.025f * u) : shoulder + new Vector2(0.07f * u * f, DraughtOx.HeadUp * u);
    }

    private void DrawTheOxHorns(Vector2 feet, float f, bool grazing)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Vector2 head = OxHead(feet, f, grazing);
        Vector2 root = head + new Vector2(-0.01f * u * f, -DraughtOx.HeadRy * u * 0.8f);
        Vector2 mid = root + new Vector2(0.025f * u * f, -0.03f * u), tip = mid + new Vector2(0.025f * u * f, 0.006f * u);
        DrawPolyline(new[] { root, mid, tip }, AtNight(BeastInk with { A = 0.7f }), line * 1.5f, true);
        DrawPolyline(new[] { root, mid, tip }, AtNight(OxHorn), line * 0.8f, true);
    }

    /// <summary>The yoke over the near ox's neck — the far one's hidden behind it.</summary>
    private void DrawTheYoke(Vector2 team, float f)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Vector2 neck = OxHead(team, f, false) + new Vector2(-0.09f * u * f, -0.02f * u);
        DrawLine(neck + new Vector2(0f, -0.06f * u), neck + new Vector2(0f, 0.05f * u), AtNight(WagonDark), line * 2.2f, true);
        DrawLine(neck + new Vector2(-0.03f * u * f, -0.06f * u), neck + new Vector2(0.03f * u * f, -0.06f * u), AtNight(WagonDark), line * 2.6f, true);
    }

    /// <summary>
    /// The wagon side-on about <paramref name="feet"/> (its middle, on the ground), facing <paramref name="f"/>: covered on the road,
    /// or (at his stand) the tilt rolled to the front and the load plain to see; <paramref name="step"/> turns the wheels.
    /// </summary>
    private void DrawTheWagon(Vector2 feet, float f, bool covered, bool resting, float step)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Color ink = AtNight(BeastInk with { A = 0.8f });
        float rear = 0.17f * u, front = 0.14f * u;
        Vector2 rw = feet + new Vector2(-0.30f * u * f, -rear), fw = feet + new Vector2(0.30f * u * f, -front);
        float bedBottom = feet.Y - (0.30f * u), bedTop = bedBottom - (0.17f * u);
        float back = feet.X - (0.50f * u * f), fore = feet.X + (0.48f * u * f);

        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, u * 0.01f), 0.62f * u, 0.05f * u, 16), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.24f)));

        // The far wheels peeping under the bed, then the bed, its planks and its shade.
        DrawWheel(rw + new Vector2(0.05f * u * f, -0.03f * u), rear, dim: true, step);
        DrawWheel(fw + new Vector2(0.05f * u * f, -0.03f * u), front, dim: true, step);
        var bed = new[] { new Vector2(back, bedTop), new Vector2(fore, bedTop), new Vector2(fore - (0.04f * u * f), bedBottom), new Vector2(back + (0.03f * u * f), bedBottom) };
        DrawColoredPolygon(bed, AtNight(WagonWood));
        DrawColoredPolygon(new[] { bed[3], bed[2], bed[2] + new Vector2(0f, -0.05f * u), bed[3] + new Vector2(0f, -0.05f * u) }, AtNight(WagonDark with { A = 0.55f }));
        for (int k = 1; k < 3; k++)
        {
            float y = Mathf.Lerp(bedTop, bedBottom, k / 3f);
            DrawLine(new Vector2(back + (0.02f * u * f), y), new Vector2(fore - (0.03f * u * f), y), ink with { A = 0.35f }, line * 0.7f, true);
        }

        DrawPolyline(bed.Append(bed[0]).ToArray(), ink, line, true);

        // The pole: up to the yoke while he drives, down on the ground while he stands.
        Vector2 poleEnd = resting ? feet + new Vector2(0.80f * u * f, -0.02f * u) : feet + new Vector2(0.95f * u * f, -0.40f * u);
        DrawLine(new Vector2(fore, bedBottom + (0.03f * u)), poleEnd, AtNight(WagonDark), line * 1.6f, true);

        if (covered)
        {
            // The tilt: a linen hood on hoops, a shade on its far half, a stripe along its foot in the neighbour's red. The arch's
            // ends sit on the bed, so it closes on itself: A422's two extra base corners repeated them, and a polygon with a point
            // twice fails Godot's triangulation on some frames (A433, found in the windowed look).
            var hood = new Vector2[17];
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.Pi * i / 16f;
                hood[i] = new Vector2(Mathf.Lerp(back - (0.02f * u * f), fore + (0.02f * u * f), i / 16f), bedTop - (Mathf.Sin(a) * 0.34f * u));
            }

            DrawColoredPolygon(hood, AtNight(WagonTilt));
            DrawColoredPolygon(Ellipse(new Vector2(Mathf.Lerp(back, fore, 0.62f), bedTop - (0.10f * u)), 0.30f * u, 0.09f * u, 14), AtNight(WagonTiltShade with { A = 0.6f }));
            DrawColoredPolygon(new[] { new Vector2(back - (0.02f * u * f), bedTop), new Vector2(fore + (0.02f * u * f), bedTop), new Vector2(fore + (0.02f * u * f), bedTop - (0.05f * u)), new Vector2(back - (0.02f * u * f), bedTop - (0.05f * u)) }, AtNight(WagonStripe));
            foreach (float s in new[] { 0.25f, 0.5f, 0.75f })
            {
                float x = Mathf.Lerp(back, fore, s);
                float top = bedTop - (Mathf.Sin(Mathf.Pi * s) * 0.34f * u);
                DrawLine(new Vector2(x, bedTop - (0.05f * u)), new Vector2(x, top), ink with { A = 0.35f }, line * 0.7f, true);
            }

            DrawPolyline(hood.Append(hood[0]).ToArray(), ink, line, true);
        }
        else
        {
            // The load, heaped and plain to see: hay at the back, two casks, folded hides, a sack.
            Vector2 c = new(Mathf.Lerp(back, fore, 0.5f), bedTop);
            Vector2[] hay = Ellipse(c + new Vector2(-0.20f * u * f, -0.04f * u), 0.20f * u, 0.13f * u, 14).Where(p => p.Y <= bedTop + 1f).ToArray();
            DrawColoredPolygon(hay.Length > 2 ? hay : Ellipse(c, 0.2f * u, 0.1f * u, 12), AtNight(WagonHay));
            for (int k = 0; k < 4; k++)
            {
                Vector2 p = c + new Vector2((-0.34f + (k * 0.07f)) * u * f, -0.05f * u);
                DrawLine(p, p + new Vector2(0.04f * u * f, -0.06f * u), AtNight(WagonHayDark), line * 0.8f, true);
            }

            foreach (float dx in new[] { 0.06f, 0.20f })
            {
                Vector2 k = c + new Vector2(dx * u * f, -0.08f * u);
                Vector2[] cask = Ellipse(k, 0.065f * u, 0.085f * u, 12);
                DrawColoredPolygon(cask, AtNight(WagonCask));
                DrawLine(k + new Vector2(-0.065f * u, -0.03f * u), k + new Vector2(0.065f * u, -0.03f * u), AtNight(WagonIron), line * 0.8f, true);
                DrawLine(k + new Vector2(-0.065f * u, 0.03f * u), k + new Vector2(0.065f * u, 0.03f * u), AtNight(WagonIron), line * 0.8f, true);
                DrawPolyline(cask.Append(cask[0]).ToArray(), ink, line, true);
            }

            DrawColoredPolygon(new[] { c + new Vector2(0.28f * u * f, 0f), c + new Vector2(0.42f * u * f, 0f), c + new Vector2(0.40f * u * f, -0.07f * u), c + new Vector2(0.29f * u * f, -0.08f * u) }, AtNight(WagonHide));
            DrawColoredPolygon(Ellipse(c + new Vector2(-0.02f * u * f, -0.04f * u), 0.06f * u, 0.05f * u, 10), AtNight(WagonSack));
            if (resting)
            {
                // The tilt rolled up at the front, its hoops bare over the load.
                foreach (float s in new[] { 0.3f, 0.55f })
                {
                    var hoop = new List<Vector2>();
                    for (int i = 0; i <= 10; i++)
                    {
                        float a = Mathf.Pi * i / 10f;
                        hoop.Add(new Vector2(Mathf.Lerp(back, fore, s) + (Mathf.Cos(a) * 0.03f * u), bedTop - (Mathf.Sin(a) * 0.34f * u)));
                    }

                    DrawPolyline(hoop.ToArray(), AtNight(WagonDark), line, true);
                }

                Vector2 roll = new(Mathf.Lerp(back, fore, 0.86f), bedTop - (0.30f * u));
                Vector2[] rolled = Ellipse(roll, 0.08f * u, 0.06f * u, 12);
                DrawColoredPolygon(rolled, AtNight(WagonTilt));
                DrawColoredPolygon(Ellipse(roll + new Vector2(0f, 0.04f * u), 0.08f * u, 0.02f * u, 10), AtNight(WagonStripe));
                DrawPolyline(rolled.Append(rolled[0]).ToArray(), ink, line, true);
            }
        }

        DrawWheel(rw, rear, dim: false, step);
        DrawWheel(fw, front, dim: false, step);
    }

    /// <summary>A spoked wheel, iron-tyred; the far pair paler. <paramref name="step"/> turns its spokes as the wagon rolls.</summary>
    private void DrawWheel(Vector2 at, float r, bool dim, float step)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Color rim = AtNight(dim ? WagonIron.Lightened(0.25f) : WagonIron), spoke = AtNight(dim ? WagonWood.Darkened(0.1f) : WagonDark);
        DrawArc(at, r, 0f, Mathf.Tau, 24, rim, line * 1.8f, true);
        DrawArc(at, r * 0.86f, 0f, Mathf.Tau, 24, AtNight(WagonWood), line * 1.2f, true);
        for (int k = 0; k < 6; k++)
        {
            float a = (Mathf.Tau * k / 6f) + (step * 0.8f);
            DrawLine(at, at + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.84f), spoke, line * 0.9f, true);
        }

        DrawCircle(at, r * 0.16f, rim);
    }

    /// <summary>Tobin: a merchant's figure from the people's painter, walking at the team's head or standing at the tail.</summary>
    private void DrawTobin(Vector2 feet, float f, bool walking)
    {
        var key = new FigureKey(TobinsFigure, LifeStage.Adult, JobKind.Merchant, FigurePose.Side, f < 0f, FigureHold.None, walking, false, null, false, false, false);
        if (CachedPerson(key, (ulong)Engine.GetFramesDrawn(), true) is not { } held)
        {
            return;
        }

        PaintedFigure fig = held.Figure;
        float scale = PersonPixels / PersonPainter.BakeHeight;
        var rect = new Rect2(feet - (new Vector2(fig.FeetX, fig.FeetY) * scale), new Vector2(fig.Width, fig.Height) * scale);
        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, _pixelsPerTile * 0.01f), PersonPixels * 0.18f, PersonPixels * 0.04f, 12), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f)));
        DrawTextureRect(held.Texture, rect, tile: false, modulate: PersonTint(1f));
    }
}

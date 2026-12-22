using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ TOBIN'S TEAM, PAINTED (A567; Joe's Larkspur pick 5, <i>"All as recommended"</i>: the painted ox fitted to his team, his wagon painted
/// to match; <c>larkspur-art.md §4</c>). Stage 1, side-on: the ox the Stonebridge pass painted (repainted on the cow's wider canvas, its
/// muzzle had been cut by the old one) at the yoke, stepping, and grazing at his stand; the wagon painted as the parts the drawn wagon was
/// laid from — the bed with its load, the linen hood, the bare hoops, the rolled tilt, a spoked wheel, a length of pole, the yoke — so the
/// wheels still turn as he drives, and at the hitch the tilt still unrolls from the front to the tail over the load (A457), the hood shown
/// from its rolled edge back. Laid exactly where the drawn team was, squeezed across mid-turn (A452) and tilted along his heading on a
/// slanted road (D1354), each piece painted facing right and turned left by its transform. Tobin is his figure, as before. End-on, and
/// with the watercolour off, the drawn team, as before (stage 2 paints the end-on and diagonal views).
/// <para>
/// ⛔ View only. The one call into here is the head of <c>DrawTheCarter</c> (the systems lane's file, touched at that one place).
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the wagon's parts are, one PNG each, named <c>wagon_{part}.png</c>.</summary>
    internal const string WagonPaintedAt = "res://textures/tobin/";

    /// <summary>The wagon's parts, painted at this many pixels a tile; the bed, hood and hoops share a cell, the wagon's middle on the ground at its origin.</summary>
    internal const float WagonPaintedPerTile = 200f;

    /// <summary>The shared cell's origin, and the roll's, wheel's, pole's and yoke's own.</summary>
    internal static readonly Vector2 WagonCellOrigin = new(130f, 180f), RollOrigin = new(24f, 20f), WheelOrigin = new(40f, 40f), PoleOrigin = new(0f, 10f), YokeOrigin = new(24f, 32f);

    /// <summary>The painted wheel's radius, in tiles; the front wheel is drawn smaller (0.14) as the drawn one.</summary>
    internal const float WheelPaintedRadius = 0.17f;

    /// <summary>The painted ox: the cow's frame (Stonebridge), shortened to the drawn draught ox's length (A567: at a cow's, its head ran into Tobin walking at its nose).</summary>
    internal static readonly PaintedKind PaintedOx = new("ox", 320, 195, 177.6f, 0.8f);

    /// <summary>Where the yoke sits on the painted ox's neck, in its cell's pixels (the feet at <see cref="BeastFeetX"/>, 177.6).</summary>
    internal static readonly Vector2 OxNeckOnTheSheet = new(205f, 52f);

    /// <summary>The part names, in the order <see cref="_wagonParts"/> holds them.</summary>
    internal static readonly string[] WagonParts = { "bed", "hood", "hoops", "roll", "wheel", "pole", "yoke" };

    private Texture2D?[]? _wagonParts;

    /// <summary>The transform <see cref="Laid"/> is drawing under, for a part turned inside it (a wheel, the grounded pole).</summary>
    private Transform2D _laidNow = Transform2D.Identity;

    /// <summary>Pure (A457's arithmetic): how much of the hood shows at <paramref name="cover"/> — from its rolled edge <c>S0</c> back to <c>S1</c>, as shares of the bed.</summary>
    internal static (float S0, float S1) HoodShown(float cover) =>
        (Mathf.Lerp(0.86f, 0f, cover), Mathf.Lerp(0.86f, 1f, Mathf.Min(1f, cover * 6f)));

    /// <summary>Pure: a share of the bed, in tiles from the wagon's middle (the hood's arch runs a fiftieth past each end).</summary>
    internal static float WagonX(float share) => Mathf.Lerp(-0.52f, 0.50f, share);

    /// <summary>Pure: a share of the bed across the shared cell, in its pixels.</summary>
    internal static float WagonCellX(float share) => WagonCellOrigin.X + (WagonX(share) * WagonPaintedPerTile);

    /// <summary>The parts, loaded once; null when any is missing (the team is then drawn, and the probe says why).</summary>
    private Texture2D?[]? TheWagonParts()
    {
        if (_wagonParts is null)
        {
            _wagonParts = new Texture2D?[WagonParts.Length];
            for (int i = 0; i < WagonParts.Length; i++)
            {
                string at = $"{WagonPaintedAt}wagon_{WagonParts[i]}.png";
                _wagonParts[i] = ResourceLoader.Exists(at) ? GD.Load<Texture2D>(at) : null;
                if (_wagonParts[i] is null)
                {
                    GD.PushError($"tobin: the painting {at} is missing; his team is drawn");
                }
            }
        }

        return _wagonParts.All(t => t is not null) && ThePosesOf(PaintedOx).Length > 0 ? _wagonParts : null;
    }

    /// <summary>
    /// ⭐ Tobin's turnout painted — false, having drawn nothing, when the watercolour is off or a painting is missing: the caller
    /// then draws it as before. Driving, in the view the team lies toward (A570, <see cref="DrawTheTeamInView"/>) unless that is
    /// side-on; side-on, and at his stand and the hitch, here.
    /// </summary>
    private bool DrawThePaintedTeam(TobinsPose pose)
    {
        if (!PaintsPeople || TheWagonParts() is not { } parts)
        {
            return false;
        }

        if (pose.Unhitched)
        {
            _teamView = -1;
        }
        else if (TeamViewNow(pose) is int view && (view % 4 != 0 || TobinDrawnEndOn(pose)))
        {
            int shown = view % 4 != 0 ? view : (pose.Swing >= 0f ? 2 : 6);
            return DrawTheTeamInView(pose, shown, 3f * _tobinWalk.Walked, parts);
        }

        float f = pose.Facing < 0f ? -1f : 1f, wide = DrawnWidth(pose.Facing), u = _pixelsPerTile;
        if (!pose.Unhitched)
        {
            // Side-on, turned along a slanted road by the systems lane's tilt (D1354), within the side-on view's eighth of a turn.
            float step = 3f * _tobinWalk.Walked, tilt = pose.Tilt;
            void Wagon() => Laid(pose.Wagon, wide, f, tilt, () => DrawThePaintedWagon(parts, cover: 1f, resting: false, step));
            void Pole() => DrawThePaintedPole(parts, pose.Wagon + new Vector2(0.44f * u * wide, -0.27f * u).Rotated(tilt), OxYokeAt(pose.NearOx, wide, f, tilt));
            void FarOx() => Laid(pose.FarOx, wide, f, tilt, () => DrawThePaintedOx(PaintedPoseOf(false, step + 0.5f), 0.12f, yoked: false));
            void NearOx() => Laid(pose.NearOx, wide, f, tilt, () => DrawThePaintedOx(PaintedPoseOf(false, step), 0f, yoked: true));
            if (pose.Swing > 0.2f)
            {
                Wagon();
                Pole();
                FarOx();
                NearOx();
                DrawTobin(pose);
            }
            else if (pose.Swing < -0.2f)
            {
                DrawTobin(pose);
                FarOx();
                NearOx();
                Pole();
                Wagon();
            }
            else
            {
                FarOx();
                Pole();
                Wagon();
                NearOx();
                DrawTobin(pose);
            }
        }
        else if (pose.Hitch is Hitching hitch)
        {
            Laid(pose.Wagon, wide, f, 0f, () => DrawThePaintedWagon(parts, hitch.Cover, resting: false, 0f));
            Laid(pose.FarOx, wide, f, 0f, () => DrawThePaintedOx(PaintedPoseOf(hitch.FarGrazes, hitch.FarStep), 0.12f * hitch.FarShade, yoked: false));
            Vector2 grounded = pose.Wagon + new Vector2(0.80f * u * wide, -0.02f * u), yoke = OxYokeAt(pose.NearOx, wide, f, 0f);
            Vector2 from = pose.Wagon + new Vector2(Mathf.Lerp(0.48f, 0.44f, hitch.PoleLift) * u * wide, -0.27f * u);
            DrawThePaintedPole(parts, from, grounded.Lerp(yoke, hitch.PoleLift));
            float faces = f * Mathf.Sign(hitch.NearFaces == 0f ? 1f : hitch.NearFaces);
            Laid(pose.NearOx, DrawnWidth(hitch.NearFaces) * wide, faces, 0f, () => DrawThePaintedOx(PaintedPoseOf(hitch.NearGrazes, hitch.NearStep), 0f, hitch.Yoked));
            DrawTobin(pose);
        }
        else
        {
            Laid(pose.Wagon, wide, f, 0f, () => DrawThePaintedWagon(parts, cover: 0f, resting: true, 0f));
            Laid(pose.FarOx, wide, f, 0f, () => DrawThePaintedOx(BeastPose.Graze, 0.12f, yoked: false));
            Laid(pose.NearOx, wide, -f, 0f, () => DrawThePaintedOx(BeastPose.Graze, 0f, yoked: false));
            DrawTobin(pose);
        }

        return true;
    }

    /// <summary>Draws <paramref name="draw"/> (painting about the origin, facing right) at <paramref name="at"/>: squeezed across to <paramref name="wide"/>, turned to face <paramref name="f"/>, tilted.</summary>
    private void Laid(Vector2 at, float wide, float f, float tilt, System.Action draw)
    {
        _laidNow = new Transform2D(tilt, new Vector2(Mathf.Abs(wide) * f, 1f), 0f, at);
        DrawSetTransformMatrix(_laidNow);
        draw();
        DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>A painted ox at the origin, facing right; <paramref name="shade"/> darkens the far one; the yoke on its neck if <paramref name="yoked"/>.</summary>
    private void DrawThePaintedOx(BeastPose pose, float shade, bool yoked)
    {
        float u = _pixelsPerTile, len = DraughtOx.Len * PaintedOx.Length * BeastPaintedSize * u, s = len / BeastPaintedUnit;
        DrawColoredPolygon(Ellipse(new Vector2(0f, u * 0.01f), len * 0.36f, u * 0.035f, 12), new Color(0.16f, 0.12f, 0.08f, 0.22f));
        Texture2D[] poses = ThePosesOf(PaintedOx);
        float lit = 1f - shade;
        DrawTextureRect(poses[(int)pose * 2], new Rect2(-new Vector2(PaintedOx.FeetX, PaintedOx.FeetY) * s, new Vector2(PaintedOx.CellWide, PaintedOx.CellTall) * s), tile: false, modulate: new Color(lit, lit, lit));
        if (yoked && TheWagonParts() is { } parts)
        {
            float k = u / WagonPaintedPerTile;
            Vector2 neck = (OxNeckOnTheSheet - new Vector2(PaintedOx.FeetX, PaintedOx.FeetY)) * s;
            DrawTextureRect(parts[6]!, new Rect2(neck - (YokeOrigin * k), new Vector2(48f, 64f) * k), tile: false);
        }
    }

    /// <summary>Where the pole meets the near ox's yoke, on the screen, the ox laid at <paramref name="feet"/> as <see cref="Laid"/> lays it.</summary>
    private Vector2 OxYokeAt(Vector2 feet, float wide, float f, float tilt)
    {
        float u = _pixelsPerTile, s = DraughtOx.Len * PaintedOx.Length * BeastPaintedSize * u / BeastPaintedUnit;
        Vector2 neck = (OxNeckOnTheSheet - new Vector2(PaintedOx.FeetX, PaintedOx.FeetY)) * s;
        return new Transform2D(tilt, new Vector2(Mathf.Abs(wide) * f, 1f), 0f, feet) * (neck + new Vector2(-0.02f * u, 0.02f * u));
    }

    /// <summary>The pole from <paramref name="from"/> to <paramref name="to"/> (screen): the painted length stretched along it.</summary>
    private void DrawThePaintedPole(Texture2D?[] parts, Vector2 from, Vector2 to)
    {
        float k = _pixelsPerTile / WagonPaintedPerTile, length = from.DistanceTo(to);
        if (length < 1f)
        {
            return;
        }

        DrawSetTransformMatrix(new Transform2D((to - from).Angle(), from));
        DrawTextureRect(parts[5]!, new Rect2(0f, -PoleOrigin.Y * k, length, 20f * k), tile: false);
        DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>
    /// The painted wagon about the origin, facing right, inside a <see cref="Laid"/>: covered on the road (<paramref name="cover"/> 1),
    /// open at his stand (0), between at the hitch — the hood from its rolled edge back, the hoops bare ahead of it, the roll shrinking
    /// as it unrolls; <paramref name="resting"/> puts the pole down; <paramref name="step"/> turns the wheels.
    /// </summary>
    private void DrawThePaintedWagon(Texture2D?[] parts, float cover, bool resting, float step)
    {
        float u = _pixelsPerTile, k = u / WagonPaintedPerTile;
        Transform2D laid = _laidNow;
        DrawColoredPolygon(Ellipse(new Vector2(0f, u * 0.01f), 0.62f * u, 0.05f * u, 16), new Color(0.16f, 0.12f, 0.08f, 0.24f));
        Vector2 rear = new(-0.30f * u, -0.17f * u), front = new(0.30f * u, -0.14f * u);
        var dim = new Color(0.82f, 0.82f, 0.82f);
        Wheel(rear + new Vector2(0.05f * u, -0.03f * u), 1f, dim);
        Wheel(front + new Vector2(0.05f * u, -0.03f * u), 0.14f / WheelPaintedRadius, dim);
        DrawSetTransformMatrix(laid);

        var cell = new Vector2(260f, 192f);
        DrawTextureRect(parts[0]!, new Rect2(-WagonCellOrigin * k, cell * k), tile: false);
        (float s0, float s1) = HoodShown(cover);
        if (s0 > 0.001f)
        {
            float x1 = WagonCellX(s0);
            DrawTextureRectRegion(parts[2]!, new Rect2(-WagonCellOrigin * k, new Vector2(x1, cell.Y) * k), new Rect2(0f, 0f, x1, cell.Y));
        }

        if (s1 - s0 > 0.001f)
        {
            float x0 = WagonCellX(s0), x1 = WagonCellX(s1);
            DrawTextureRectRegion(parts[1]!, new Rect2((new Vector2(x0, 0f) - WagonCellOrigin) * k, new Vector2(x1 - x0, cell.Y) * k), new Rect2(x0, 0f, x1 - x0, cell.Y));
        }

        float left = 1f - cover;
        if (left > 0.05f)
        {
            float bedTop = -0.47f, rise = Mathf.Sin(Mathf.Pi * s0) * 0.34f;
            Vector2 roll = new Vector2(Mathf.Lerp(-0.50f, 0.48f, s0), bedTop - Mathf.Lerp(0.30f, rise, cover)) * u;
            Vector2 size = new Vector2(48f * left, 40f * Mathf.Max(left, 0.5f)) * k;
            DrawTextureRect(parts[3]!, new Rect2(roll - (size * 0.5f), size), tile: false);
        }

        if (resting)
        {
            Vector2 from = new Vector2(0.48f, -0.27f) * u, to = new Vector2(0.80f, -0.02f) * u;
            DrawSetTransformMatrix(laid * new Transform2D((to - from).Angle(), from));
            DrawTextureRect(parts[5]!, new Rect2(0f, -PoleOrigin.Y * k, from.DistanceTo(to), 20f * k), tile: false);
            DrawSetTransformMatrix(laid);
        }

        Wheel(rear, 1f, Colors.White);
        Wheel(front, 0.14f / WheelPaintedRadius, Colors.White);
        DrawSetTransformMatrix(laid);

        void Wheel(Vector2 at, float scale, Color tint)
        {
            DrawSetTransformMatrix(laid * new Transform2D(step * 0.8f, new Vector2(scale, scale), 0f, at));
            DrawTextureRect(parts[4]!, new Rect2(-WheelOrigin * k, new Vector2(80f, 80f) * k), tile: false, modulate: tint);
        }
    }

    /// <summary>The parts' painted sizes, in the order of <see cref="WagonParts"/>.</summary>
    internal static readonly Vector2I[] WagonPartSizes = { new(260, 192), new(260, 192), new(260, 192), new(48, 40), new(80, 80), new(256, 20), new(48, 64) };

    /// <summary>
    /// The probe's look at Tobin's painted team (A567): every part painted at its size and the ox's sheet three poses across; the hood
    /// whole on the road, gone at his stand, unrolled from the front back and never shrinking as it comes down; the hood's shares on the
    /// shared cell; the yoke's place on the painted ox's neck, inside its cell, ahead of its feet and above its back.
    /// </summary>
    internal string ThePaintedTeamHolds()
    {
        var faults = new List<string>();
        for (int i = 0; i < WagonParts.Length; i++)
        {
            string at = $"{WagonPaintedAt}wagon_{WagonParts[i]}.png";
            Texture2D? t = ResourceLoader.Exists(at) ? GD.Load<Texture2D>(at) : null;
            if (t is null || t.GetWidth() != WagonPartSizes[i].X || t.GetHeight() != WagonPartSizes[i].Y)
            {
                faults.Add($"the {WagonParts[i]} is {(t is null ? "missing" : $"{t.GetWidth()} × {t.GetHeight()}")}, want {WagonPartSizes[i].X} × {WagonPartSizes[i].Y}");
            }
        }

        Texture2D? ox = ResourceLoader.Exists($"{BeastSheetsAt}ox.png") ? GD.Load<Texture2D>($"{BeastSheetsAt}ox.png") : null;
        if (ox is null || ox.GetWidth() != PaintedOx.CellWide * 3 || ox.GetHeight() != PaintedOx.CellTall)
        {
            faults.Add($"the ox's sheet is {(ox is null ? "missing" : $"{ox.GetWidth()} × {ox.GetHeight()}")}, want {PaintedOx.CellWide * 3} × {PaintedOx.CellTall}");
        }

        if (HoodShown(1f) is not (0f, 1f) || HoodShown(0f).S1 - HoodShown(0f).S0 > 1e-4f)
        {
            faults.Add($"the hood shows {HoodShown(1f)} on the road and {HoodShown(0f)} at his stand (want all of it, and none)");
        }

        (float S0, float S1) before = HoodShown(0f);
        for (int i = 1; i <= 20; i++)
        {
            (float S0, float S1) now = HoodShown(i / 20f);
            if (now.S0 > before.S0 + 1e-5f || now.S1 < before.S1 - 1e-5f)
            {
                faults.Add($"at {i / 20f:F2} the hood shows {now}, less than {before} before");
            }

            before = now;
        }

        if (WagonCellX(0f) < 0f || WagonCellX(1f) > WagonPartSizes[1].X || OxNeckOnTheSheet.X <= PaintedOx.FeetX || OxNeckOnTheSheet.X >= PaintedOx.CellWide || OxNeckOnTheSheet.Y <= 0f || OxNeckOnTheSheet.Y >= PaintedOx.FeetY * 0.5f)
        {
            faults.Add($"the hood runs {WagonCellX(0f):F0}–{WagonCellX(1f):F0} on a {WagonPartSizes[1].X} cell, the yoke at {OxNeckOnTheSheet} on a {PaintedOx.CellWide} × {PaintedOx.CellTall} ox (want inside, the yoke ahead of the feet and above the back)");
        }

        return faults.Count == 0
            ? $"[widths] painted team: ✅ the wagon's seven parts painted at their sizes, the ox three poses across; the hood whole on the road, none at his stand, unrolling from the front and never less for more; the hood inside its cell, the yoke on the ox's neck"
            : "[widths] painted team: ⛔ " + string.Join("; ", faults);
    }
}

using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ TOBIN'S TEAM FROM EVERY SIDE (A570; Joe's Larkspur pick 5, <i>"in four diagonal views too"</i>, stage 2 after his
/// <i>"looks right"</i> to the side-on team, sheet 11; <c>larkspur-art.md §4</c>). With the watercolour on, while he drives, the turnout is
/// painted as seen from the side the team lies toward from the wagon — eight ways round, five paintings and their mirrors: side-on (the
/// A567 team), three-quarter toward, head-on, three-quarter away and from behind (<c>D:/Projects/brushes/larkspur/tobin/turnout.jsx</c>,
/// one model seen the game's own way: its length true on the map, its width a sliver where it points up or down the screen, heights
/// straight up). The pieces stand where <see cref="PoseTobin"/> lays them — the systems lane's tilt along his heading (D1354) still lays
/// them along a slanted road — and the view is the one nearest the way the team truly lies, held a little past half-way
/// (<see cref="TeamViewHeldPast"/>) so a road that wanders about a boundary never flickers. A turn passes through the views between.
/// <para>
/// Side-on is drawn as A567 has it, turned with the tilt; every other view upright, the wheels the side-on wheel turned into the view
/// (so they still spin) and painted in head-on and from behind, the pole and the yoke the painted pole laid between their ends, every
/// piece in order of how near it stands. At his stand and at the hitch, side-on as before.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>A view is kept this far past half-way to the next (radians, about 8°) before the next is taken.</summary>
    internal const float TeamViewHeldPast = 0.14f;

    /// <summary>The across axis's up-down share in the painted views (<c>turnout.jsx</c>'s KC), and the ox's along axis's (its KA).</summary>
    internal const float TeamAcrossDepth = 0.25f, OxAlongDepth = 0.6f;

    /// <summary>The views' paintings at this many pixels a tile, and where in each the piece's middle stands on the ground.</summary>
    internal static readonly Vector2 TeamViewWagonOrigin = new(200f, 280f), TeamViewOxOrigin = new(120f, 160f);

    /// <summary>The views painted, by the eight ways round (0 side-on right, 1 down-right, … 7 up-right): the name, and whether mirrored.</summary>
    internal static readonly (string Name, bool Mirrored)[] TeamViews =
        { ("side", false), ("se", false), ("s", false), ("se", true), ("side", true), ("ne", true), ("n", false), ("ne", false) };

    /// <summary>The view the team was last drawn in, kept for <see cref="TeamViewFor"/>'s holding; −1 when none.</summary>
    private int _teamView = -1;

    private readonly Dictionary<string, Texture2D?> _teamViewPaintings = new();

    /// <summary>
    /// Pure: the view (0–7, an eighth of a turn each, 0 to the right, round through down) for a team lying at
    /// <paramref name="angle"/> (screen radians, + down) from the wagon — the nearest, but <paramref name="was"/> kept until the angle
    /// is <see cref="TeamViewHeldPast"/> beyond half-way to the next.
    /// </summary>
    internal static int TeamViewFor(float angle, int was)
    {
        int nearest = Mathf.PosMod(Mathf.RoundToInt(angle / (Mathf.Pi / 4f)), 8);
        if (was < 0 || was == nearest)
        {
            return nearest;
        }

        float off = Mathf.Abs(Mathf.Wrap(angle - (was * Mathf.Pi / 4f), -Mathf.Pi, Mathf.Pi));
        return off <= (Mathf.Pi / 8f) + TeamViewHeldPast ? was : nearest;
    }

    /// <summary>Pure: a tile along the heading <paramref name="angle"/>, on the screen, its up-down share <paramref name="depth"/>.</summary>
    internal static Vector2 AlongInView(float angle, float depth = 1f) => new(Mathf.Cos(angle), Mathf.Sin(angle) * depth);

    /// <summary>Pure: a tile across the heading <paramref name="angle"/> (to its right), on the screen — its up-down share a sliver.</summary>
    internal static Vector2 AcrossInView(float angle) => new(-Mathf.Sin(angle), Mathf.Cos(angle) * TeamAcrossDepth);

    /// <summary>A view's painting by name (<c>wagon_se</c>, <c>ox_n_1</c>), loaded once; null if it is missing.</summary>
    private Texture2D? TeamViewPainting(string name)
    {
        if (!_teamViewPaintings.TryGetValue(name, out Texture2D? t))
        {
            string at = $"{WagonPaintedAt}{name}.png";
            t = ResourceLoader.Exists(at) ? GD.Load<Texture2D>(at) : null;
            if (t is null)
            {
                GD.PushError($"tobin: the painting {at} is missing; his team is drawn");
            }

            _teamViewPaintings[name] = t;
        }

        return t;
    }

    /// <summary>The view the hitched team is drawn in this frame, from where the pose lays it, held as <see cref="TeamViewFor"/> holds it.</summary>
    private int TeamViewNow(TobinsPose pose)
    {
        Vector2 lies = pose.NearOx - pose.Wagon;
        _teamView = lies.LengthSquared() < 1e-6f ? Mathf.Max(_teamView, 0) : TeamViewFor(lies.Angle(), _teamView);
        return _teamView;
    }

    /// <summary>
    /// The hitched team drawn in view <paramref name="view"/> (not side-on): every piece upright where the pose lays it, nearest last.
    /// False, having drawn nothing, if a painting is missing.
    /// </summary>
    private bool DrawTheTeamInView(TobinsPose pose, int view, float step, Texture2D?[] parts)
    {
        (string name, bool mirrored) = TeamViews[view];
        bool stepping = PaintedPoseOf(false, step) == BeastPose.Step;
        Texture2D? wagon = TeamViewPainting($"wagon_{name}"), near = TeamViewPainting($"ox_{name}_{(stepping ? 0 : 1)}"), far = TeamViewPainting($"ox_{name}_{(stepping ? 1 : 0)}");
        if (wagon is null || near is null || far is null)
        {
            return false;
        }

        float u = _pixelsPerTile, k = u / WagonPaintedPerTile, angle = view * Mathf.Pi / 4f, mirror = mirrored ? -1f : 1f;
        Vector2 along = AlongInView(angle) * u, across = AcrossInView(angle) * u, oxAlong = AlongInView(angle, OxAlongDepth) * u, up = new(0f, -u);
        Vector2 feet = pose.Wagon, team = pose.NearOx;
        Vector2 nearOx = team + (across * 0.16f), farOx = team - (across * 0.16f);
        Vector2 neck = (oxAlong * 0.20f) + (up * 0.34f);
        var pieces = new List<(float Y, System.Action Draw)>();

        // The ground's shade under the wagon, first of all.
        var shade = new Vector2[16];
        for (int i = 0; i < shade.Length; i++)
        {
            float t = Mathf.Tau * i / shade.Length;
            shade[i] = feet + (along * (0.62f * Mathf.Cos(t))) + (across * (0.34f * Mathf.Sin(t)));
        }

        DrawColoredPolygon(shade, new Color(0.16f, 0.12f, 0.08f, 0.24f));

        pieces.Add((feet.Y, () => Laid(feet, 1f, mirror, 0f, () => DrawTextureRect(wagon, new Rect2(-TeamViewWagonOrigin * k, wagon.GetSize() * k), tile: false))));

        // The three-quarter views' wheels: the side-on wheel turned into the view, spinning; head-on and from behind they are painted in.
        if (Mathf.Abs(Mathf.Cos(angle)) > 0.3f)
        {
            foreach ((float a, float c, float r) in new[] { (-0.30f, 0.31f, 0.17f), (-0.30f, -0.31f, 0.17f), (0.30f, 0.31f, 0.14f), (0.30f, -0.31f, 0.14f) })
            {
                Vector2 at = feet + (along * a) + (across * c) + (up * r);
                float ground = feet.Y + (u * ((a * Mathf.Sin(angle)) + (c * Mathf.Cos(angle))));
                Color tint = c * Mathf.Cos(angle) < 0f ? new Color(0.82f, 0.82f, 0.82f) : Colors.White;
                float spin = step * 0.8f, size = r / WheelPaintedRadius;
                pieces.Add((ground, () =>
                {
                    DrawSetTransformMatrix(new Transform2D(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size, new Vector2(0f, 1f) * size, at) * new Transform2D(spin, Vector2.Zero));
                    DrawTextureRect(parts[4]!, new Rect2(-WheelOrigin * k, new Vector2(80f, 80f) * k), tile: false, modulate: tint);
                    DrawSetTransformMatrix(Transform2D.Identity);
                }));
            }
        }

        // The oxen, the far one a shade darker, each on its own soft shade.
        void Ox(Vector2 at, Texture2D painting, float dark)
        {
            DrawColoredPolygon(Ellipse(at + new Vector2(0f, u * 0.01f), 0.22f * u, 0.06f * u, 12), new Color(0.16f, 0.12f, 0.08f, 0.22f));
            Laid(at, 1f, mirror, 0f, () => DrawTextureRect(painting, new Rect2(-TeamViewOxOrigin * k, painting.GetSize() * k), tile: false, modulate: new Color(1f - dark, 1f - dark, 1f - dark)));
        }

        // The one further back (higher on the screen) a shade darker, whichever side of the pole it is in this view.
        bool farBehind = farOx.Y <= nearOx.Y;
        pieces.Add((farOx.Y, () => Ox(farOx, far, farBehind ? 0.12f : 0f)));
        pieces.Add((nearOx.Y, () => Ox(nearOx, near, farBehind ? 0f : 0.12f)));

        // The pole from the wagon's front to the yoke, under whatever stands nearer; the yoke over both necks, over the oxen.
        Vector2 poleFrom = feet + (along * 0.50f) + (up * 0.30f), yoke = team + neck;
        pieces.Add((Mathf.Min(poleFrom.Y, yoke.Y + (0.30f * u)) - 0.5f, () => DrawThePaintedPole(parts, poleFrom, yoke)));
        Vector2 yokeL = nearOx + neck + (across * 0.06f), yokeR = farOx + neck - (across * 0.06f);
        pieces.Add((Mathf.Max(nearOx.Y, farOx.Y) + 0.5f, () => DrawThePaintedPole(parts, yokeL, yokeR)));

        pieces.Add((pose.Tobin.Y, () => DrawTobin(pose)));

        foreach ((float _, System.Action draw) in pieces.OrderBy(p => p.Y))
        {
            draw();
        }

        return true;
    }

    /// <summary>The views' paintings and their sizes, for the probe: the four wagons, 400 square, and eight oxen, 240 square.</summary>
    internal static readonly (string Name, int Size)[] TeamViewPaintings =
    {
        ("wagon_se", 400), ("wagon_s", 400), ("wagon_ne", 400), ("wagon_n", 400),
        ("ox_se_0", 240), ("ox_se_1", 240), ("ox_s_0", 240), ("ox_s_1", 240), ("ox_ne_0", 240), ("ox_ne_1", 240), ("ox_n_0", 240), ("ox_n_1", 240),
    };

    /// <summary>
    /// The probe's look at the views (A570): every painting there at its size; the view nearest the way the team lies, held past
    /// half-way and never further, round the wrap at the left; the across axis a sliver up and down, the along axis true.
    /// </summary>
    internal string TheTeamViewsHold()
    {
        var faults = new List<string>();
        foreach ((string name, int size) in TeamViewPaintings)
        {
            Texture2D? t = TeamViewPainting(name);
            if (t is null || t.GetWidth() != size || t.GetHeight() != size)
            {
                faults.Add($"{name} is {(t is null ? "missing" : $"{t.GetWidth()} × {t.GetHeight()}")}, want {size} square");
            }
        }

        float Deg(float d) => Mathf.DegToRad(d);
        (float Angle, int Was, int Want)[] cases =
        {
            (Deg(0f), -1, 0), (Deg(44f), -1, 1), (Deg(90f), -1, 2), (Deg(135f), -1, 3), (Deg(180f), -1, 4), (Deg(-179f), -1, 4), (Deg(-90f), -1, 6), (Deg(-45f), -1, 7),
            (Deg(28f), 0, 0), (Deg(33f), 0, 1), (Deg(16f), 1, 1), (Deg(12f), 1, 0), (Deg(-166f), 4, 4), (Deg(160f), 4, 4), (Deg(-147f), 4, 5), (Deg(100f), 6, 2),
        };
        foreach ((float angle, int was, int want) in cases)
        {
            if (TeamViewFor(angle, was) != want)
            {
                faults.Add($"a team at {Mathf.RadToDeg(angle):F0}° last in view {was} is in view {TeamViewFor(angle, was)}, want {want}");
            }
        }

        if (TeamViews[1] != ("se", false) || TeamViews[3] != ("se", true) || TeamViews[5] != ("ne", true) || TeamViews[6] != ("n", false)
            || AcrossInView(0f).Y != TeamAcrossDepth || AlongInView(Mathf.Pi / 2f).Y != 1f || Mathf.Abs(AcrossInView(Mathf.Pi / 2f).X + 1f) > 1e-5f)
        {
            faults.Add("the views are named or laid wrong (want down-left the down-right mirrored, up-left the up-right mirrored; across a quarter-deep sliver side-on, along true head-on)");
        }

        return faults.Count == 0
            ? "[widths] team views: ✅ four wagons and eight oxen painted at their sizes; the view nearest the way the team lies, held 8° past half-way, round the wrap at the left; the left-hand views the right-hand mirrored; across a sliver, along true"
            : "[widths] team views: ⛔ " + string.Join("; ", faults);
    }
}

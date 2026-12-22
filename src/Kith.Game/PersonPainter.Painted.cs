using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The villagers' parts kit as read (A569, <c>specs/villagers-painted.md §3</c>): every watercolour part once, cut to what is painted
/// on it, premultiplied, and never changed again — so figures are laid from it on the thread pool as the drawn ones are painted (D1192).
/// </summary>
internal sealed class PeopleKit
{
    /// <summary>The parts are painted on a sheet the size of a figure's canvas at this many pixels a figure height.</summary>
    internal const int PixelsATall = 256;

    /// <summary>A part's sheet: the figure's canvas (<see cref="PersonPainter.CanvasW"/> × <see cref="PersonPainter.CanvasH"/>) at <see cref="PixelsATall"/>.</summary>
    internal const int SheetWide = 436, SheetTall = 397;

    /// <summary>Every part stage 1 lays (§3); a tinted part's file is two sheets wide, its dark painting on the left.</summary>
    internal static readonly string[] Names =
    {
        "gown_ankle", "gown_calf", "gown_knee", "gown_ankle_side", "gown_calf_side", "gown_knee_side", "belt", "collar_linen", "apron",
        "hose", "shoe_front", "shoe_side", "sleeve", "hand", "neck", "face_front", "face_side", "eyes_front", "eye_side", "whites_front",
        "white_side", "cheeks_front", "cheek_side", "hair_front", "fringe_front", "hair_back", "hair_side", "fringe_side", "coif",
        "coif_strap", "coifcap", "hood", "straw", "felt", "kerchief", "redcap", "chaperon", "veil", "veil_face", "veil_hat", "scholar",
        "scholar_tippet", "woolcap", "cloak_behind", "cloak_behind_side", "cloak_front", "cloak_back", "cloak_side", "collar_front",
        "collar_back", "collar_side", "stole_front", "stole_back", "stole_side", "cloth_front", "cloth_back", "cloth_side",
    };

    /// <summary>The parts painted in greys, to be laid in a person's own colours.</summary>
    internal static readonly HashSet<string> TintedNames = new(StringComparer.Ordinal)
    {
        "gown_ankle", "gown_calf", "gown_knee", "gown_ankle_side", "gown_calf_side", "gown_knee_side", "apron", "hose", "sleeve", "hand",
        "neck", "face_front", "face_side", "cheeks_front", "cheek_side", "hair_front", "fringe_front", "hair_back", "hair_side",
        "fringe_side", "hood", "felt", "veil_face", "woolcap", "cloak_behind", "cloak_behind_side", "cloak_front", "cloak_back",
        "cloak_side", "collar_front", "collar_back", "collar_side",
    };

    /// <summary>One part: the box it fills on its sheet, and each pixel's dark and light paintings premultiplied by its cover.</summary>
    internal sealed class Part
    {
        internal int X0, Y0, Wide, High;
        internal bool Tinted;

        /// <summary>Premultiplied 0..1: per pixel the dark painting's three, then (tinted) the light's three, then the cover.</summary>
        internal float[] Px = Array.Empty<float>();
    }

    private readonly Dictionary<string, Part> _parts = new(StringComparer.Ordinal);
    private readonly List<string> _missing = new();

    private PeopleKit()
    {
    }

    /// <summary>The parts asked for and not there, or there at the wrong size — said once by the map; a kit with any is not used.</summary>
    internal IReadOnlyList<string> Missing => _missing;

    /// <summary>Every part there, the size it should be: only then are figures laid from it.</summary>
    internal bool Whole => _missing.Count == 0;

    /// <summary>How many parts were read.</summary>
    internal int Count => _parts.Count;

    /// <summary>A part by name, or null.</summary>
    internal Part? this[string name] => _parts.TryGetValue(name, out Part? p) ? p : null;

    /// <summary>Reads every part by <paramref name="read"/> (its pixels by name, or null) and cuts each to what is painted.</summary>
    internal static PeopleKit Read(Func<string, PartPixels?> read)
    {
        var kit = new PeopleKit();
        foreach (string name in Names)
        {
            bool tinted = TintedNames.Contains(name);
            if (read(name) is not PartPixels px || px.Height != SheetTall || px.Width != (tinted ? SheetWide * 2 : SheetWide))
            {
                kit._missing.Add(name);
                continue;
            }

            kit._parts[name] = Cut(px, tinted);
        }

        return kit;
    }

    private static Part Cut(PartPixels px, bool tinted)
    {
        int x0 = SheetWide, y0 = SheetTall, x1 = -1, y1 = -1;
        for (int y = 0; y < SheetTall; y++)
        {
            for (int x = 0; x < SheetWide; x++)
            {
                if (px.Rgba[(((y * px.Width) + x) * 4) + 3] > 0)
                {
                    x0 = Math.Min(x0, x);
                    x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y);
                    y1 = y;
                }
            }
        }

        if (x1 < 0)
        {
            return new Part { Tinted = tinted };
        }

        // a pixel of nothing round the box, so a sample at its edge fades out rather than stopping
        x0 = Math.Max(0, x0 - 1);
        y0 = Math.Max(0, y0 - 1);
        x1 = Math.Min(SheetWide - 1, x1 + 1);
        y1 = Math.Min(SheetTall - 1, y1 + 1);
        int wide = x1 - x0 + 1, high = y1 - y0 + 1, stride = tinted ? 7 : 4;
        var p = new Part { X0 = x0, Y0 = y0, Wide = wide, High = high, Tinted = tinted, Px = new float[wide * high * stride] };
        const float one = 1f / 255f;
        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                int from = ((((y + y0) * px.Width) + x + x0) * 4), o = ((y * wide) + x) * stride;
                float a = px.Rgba[from + 3] * one;
                for (int k = 0; k < 3; k++)
                {
                    p.Px[o + k] = px.Rgba[from + k] * one * a;
                    if (tinted)
                    {
                        p.Px[o + 3 + k] = px.Rgba[from + (SheetWide * 4) + k] * one * a;
                    }
                }

                p.Px[o + stride - 1] = a;
            }
        }

        return p;
    }
}

/// <remarks>
/// ⭐⭐ THE VILLAGERS LAID FROM PAINTED PARTS (A569, <c>specs/villagers-painted.md</c>; Joe: <i>"yes to the parts kit, go on"</i>).
/// Stage 1, adults (and children) walking: where <see cref="Paint"/> fills a polygon, <see cref="FromTheKit"/> lays the watercolour part
/// painted in that shape's place, in the person's own colours (<see cref="Who"/>'s), along <see cref="Paint"/>'s own segments and in its
/// order. Same canvas, same feet, so the map moves, steps and shadows a painted person as it did a drawn one. Godot-free and pure.
/// </remarks>
internal static partial class PersonPainter
{
    /// <summary>A tinted part laid with no tint given: linen.</summary>
    private static readonly Rgb KitPaper = Rgb.Hex("#efe6d2");

    /// <summary>The reference head the kit's head parts were painted round: the grown head's centre, and from the side its x.</summary>
    private const float KitHeadY = -0.75f - (0.105f * GrownHead), KitSideX = 0.02f;

    /// <summary>The bee veil's colour, as <see cref="Hat"/> paints it.</summary>
    private static readonly Rgb Veil = Rgb.Hex("#e8e2cf");

    /// <summary>
    /// ⭐ Pure (§2): whether the kit paints this figure — a grown person or a child walking, hands free, nothing carried, no tool, cart,
    /// cold, paper, posy, pail, fork, snares or basket; any trade, any way, either step, with or without a coat. Everyone else is drawn.
    /// </summary>
    internal static bool FromTheKitCovers(FigureKey f) =>
        f.Stage is LifeStage.Adult or LifeStage.Child && f.Walking && f.Hold == FigureHold.None && !f.ToolOut && f.Good is null && !f.Cart
        && !f.Cold && !f.Paper && !f.Posy && !f.Pail && !f.Garden && !f.Snare && f.Farm == FarmWork.None && f.Beat is 0 or 1;

    /// <summary>A map from figure units to figure units: x' = A x + B y + C, y' = D x + E y + F.</summary>
    private readonly record struct Aff(float A, float B, float C, float D, float E, float F)
    {
        internal static readonly Aff Id = new(1f, 0f, 0f, 0f, 1f, 0f);

        internal static Aff Move(float dx, float dy) => new(1f, 0f, dx, 0f, 1f, dy);

        /// <summary>Mirrored about x = 0 (the feet), then moved.</summary>
        internal static Aff Mirror(float dx = 0f, float dy = 0f) => new(-1f, 0f, dx, 0f, 1f, dy);

        /// <summary>The ellipse (cx, cy, rx, ry) onto (tx, ty, sx·rx, sy·ry).</summary>
        internal static Aff Onto(float cx, float cy, float tx, float ty, float sx, float sy) => new(sx, 0f, tx - (sx * cx), 0f, sy, ty - (sy * cy));

        /// <summary>A shear in x along y: moved by <paramref name="atTop"/> at <paramref name="top"/> and <paramref name="atHem"/> at <paramref name="hem"/>.</summary>
        internal static Aff Shear(float top, float atTop, float hem, float atHem)
        {
            float b = (atHem - atTop) / (hem - top);
            return new(1f, b, atTop - (b * top), 0f, 1f, 0f);
        }

        /// <summary>A painted limb, its reference segment (0, y0) → (0, y1), laid along a → b, its width times <paramref name="wide"/>.</summary>
        internal static Aff Limb(float y0, float y1, (float X, float Y) a, (float X, float Y) b, float wide = 1f)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, len = MathF.Sqrt((dx * dx) + (dy * dy)), along = y1 - y0;
            if (len < 1e-6f)
            {
                return Move(a.X, a.Y - y0);
            }

            // across the limb: the reference's +x, whichever way its segment runs
            float across = MathF.Sign(along) * wide, nx = dy / len * across, ny = -dx / len * across;
            return new(nx, dx / along, a.X - (dx / along * y0), ny, dy / along, a.Y - (dy / along * y0));
        }

        /// <summary>This, then <paramref name="then"/>.</summary>
        internal Aff Then(Aff then) => new(
            (then.A * A) + (then.B * D), (then.A * B) + (then.B * E), (then.A * C) + (then.B * F) + then.C,
            (then.D * A) + (then.E * D), (then.D * B) + (then.E * E), (then.D * C) + (then.E * F) + then.F);

        internal (float X, float Y) Of(float x, float y) => ((A * x) + (B * y) + C, (D * x) + (E * y) + F);

        internal Aff Inverse()
        {
            float det = (A * E) - (B * D);
            float ia = E / det, ib = -B / det, id = -D / det, ie = A / det;
            return new(ia, ib, -((ia * C) + (ib * F)), id, ie, -((id * C) + (ie * F)));
        }
    }

    /// <summary>The sheet a kit figure is laid on: the drawn figure's canvas, at the supersample, premultiplied floats.</summary>
    private sealed class KitSheet
    {
        internal readonly int W, H;
        internal readonly float S;
        internal readonly bool Flip;
        internal readonly float[] Px;
        private readonly PeopleKit _kit;

        internal KitSheet(PeopleKit kit, float pxH, bool flip)
        {
            _kit = kit;
            S = pxH * Supersample;
            W = (int)(CanvasW * S) + 2;
            H = (int)(CanvasH * S) + 2;
            Flip = flip;
            Px = new float[W * H * 4];
        }

        /// <summary>A part laid by <paramref name="m"/> (its sheet's figure units to the figure's), in <paramref name="tint"/> if it is a tinted one.</summary>
        internal void Lay(string name, Aff m, Rgb? tint = null, float strength = 1f)
        {
            if (_kit[name] is not { Wide: > 0 } p || strength <= 0f)
            {
                return;
            }

            const float k = 1f / PeopleKit.PixelsATall;
            float tr = 0f, tg = 0f, tb = 0f;
            if (p.Tinted)
            {
                Rgb t = tint ?? KitPaper;
                const float dark = 0x50 / 255f, span = (0xd0 - 0x50) / 255f;
                tr = ((t.R / 255f) - dark) / span;
                tg = ((t.G / 255f) - dark) / span;
                tb = ((t.B / 255f) - dark) / span;
            }

            // the part's box on its sheet, in figure units, through m and the flip: the pixels it can reach
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach ((int cx, int cy) in new[] { (p.X0, p.Y0), (p.X0 + p.Wide, p.Y0), (p.X0, p.Y0 + p.High), (p.X0 + p.Wide, p.Y0 + p.High) })
            {
                (float x, float y) = m.Of((cx * k) - FeetFromLeft, (cy * k) - FeetFromTop);
                float sx = (FeetFromLeft + (Flip ? -x : x)) * S, sy = (FeetFromTop + y) * S;
                minX = MathF.Min(minX, sx);
                maxX = MathF.Max(maxX, sx);
                minY = MathF.Min(minY, sy);
                maxY = MathF.Max(maxY, sy);
            }

            int x0 = Math.Max(0, (int)MathF.Floor(minX) - 1), x1 = Math.Min(W - 1, (int)MathF.Ceiling(maxX) + 1);
            int y0 = Math.Max(0, (int)MathF.Floor(minY) - 1), y1 = Math.Min(H - 1, (int)MathF.Ceiling(maxY) + 1);
            Aff back = m.Inverse();
            int stride = p.Tinted ? 7 : 4;
            for (int y = y0; y <= y1; y++)
            {
                float fy = ((y + 0.5f) / S) - FeetFromTop;
                for (int x = x0; x <= x1; x++)
                {
                    float fx = ((x + 0.5f) / S) - FeetFromLeft;
                    (float u, float v) = back.Of(Flip ? -fx : fx, fy);

                    // on the part's sheet, in pixels, less its box's corner
                    float px = ((u + FeetFromLeft) * PeopleKit.PixelsATall) - 0.5f - p.X0, py = ((v + FeetFromTop) * PeopleKit.PixelsATall) - 0.5f - p.Y0;
                    if (px < 0f || py < 0f || px >= p.Wide - 1 || py >= p.High - 1)
                    {
                        continue;
                    }

                    int ix = (int)px, iy = (int)py;
                    float ax = px - ix, ay = py - iy;
                    int i00 = ((iy * p.Wide) + ix) * stride, i10 = i00 + stride, i01 = i00 + (p.Wide * stride), i11 = i01 + stride;
                    float w00 = (1f - ax) * (1f - ay), w10 = ax * (1f - ay), w01 = (1f - ax) * ay, w11 = ax * ay;
                    float[] q = p.Px;
                    float a = ((q[i00 + stride - 1] * w00) + (q[i10 + stride - 1] * w10) + (q[i01 + stride - 1] * w01) + (q[i11 + stride - 1] * w11)) * strength;
                    if (a <= 0.0005f)
                    {
                        continue;
                    }

                    int o = ((y * W) + x) * 4;
                    float left = 1f - a;
                    for (int c = 0; c < 3; c++)
                    {
                        float dk = ((q[i00 + c] * w00) + (q[i10 + c] * w10) + (q[i01 + c] * w01) + (q[i11 + c] * w11)) * strength;
                        if (p.Tinted)
                        {
                            float lt = ((q[i00 + 3 + c] * w00) + (q[i10 + 3 + c] * w10) + (q[i01 + 3 + c] * w01) + (q[i11 + 3 + c] * w11)) * strength;
                            dk = Math.Clamp(dk + ((lt - dk) * (c == 0 ? tr : c == 1 ? tg : tb)), 0f, a);
                        }

                        Px[o + c] = (Px[o + c] * left) + dk;
                    }

                    Px[o + 3] = (Px[o + 3] * left) + a;
                }
            }
        }

        /// <summary>
        /// The ink round the whole silhouette, under the paint — <see cref="Finish"/>'s line, grown by the same reach, so a painted person
        /// reads off the grass as a drawn one does (A569: without it they melted into the ground at the map's size); then the supersample
        /// averaged down: straight RGBA, as <see cref="Finish"/> hands the drawn figure back.
        /// </summary>
        internal PaintedFigure Done(float hk)
        {
            int r = Math.Max(1, (int)MathF.Round(Supersample * 0.5f));
            var inside = new bool[W * H];
            for (int k = 0; k < inside.Length; k++)
            {
                inside[k] = Px[(k * 4) + 3] >= 0.5f;
            }

            var rows = new bool[W * H];
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    bool m = false;
                    for (int d = Math.Max(0, x - r); d <= Math.Min(W - 1, x + r) && !m; d++)
                    {
                        m = inside[(y * W) + d];
                    }

                    rows[(y * W) + x] = m;
                }
            }

            const float inkA = 0.92f;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    bool m = false;
                    for (int d = Math.Max(0, y - r); d <= Math.Min(H - 1, y + r) && !m; d++)
                    {
                        m = rows[(d * W) + x];
                    }

                    int k = ((y * W) + x) * 4;
                    float under = (1f - Px[k + 3]) * inkA;
                    if (m && under > 0f)
                    {
                        Px[k] += Ink.R / 255f * under;
                        Px[k + 1] += Ink.G / 255f * under;
                        Px[k + 2] += Ink.B / 255f * under;
                        Px[k + 3] += under;
                    }
                }
            }

            int ow = (W + Supersample - 1) / Supersample, oh = (H + Supersample - 1) / Supersample;
            var acc = new float[ow * oh * 4];
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int k = ((y * W) + x) * 4, o = (((y / Supersample) * ow) + (x / Supersample)) * 4;
                    acc[o] += Px[k];
                    acc[o + 1] += Px[k + 1];
                    acc[o + 2] += Px[k + 2];
                    acc[o + 3] += Px[k + 3];
                }
            }

            var rgba = new byte[ow * oh * 4];
            const float n = Supersample * Supersample;
            for (int o = 0; o < ow * oh; o++)
            {
                float a = acc[(o * 4) + 3];
                if (a <= 0f)
                {
                    continue;
                }

                for (int c = 0; c < 3; c++)
                {
                    rgba[(o * 4) + c] = (byte)Math.Clamp((int)MathF.Round(acc[(o * 4) + c] / a * 255f), 0, 255);
                }

                rgba[(o * 4) + 3] = (byte)Math.Clamp((int)MathF.Round(a / n * 255f), 0, 255);
            }

            return new PaintedFigure(ow, oh, rgba, FeetFromLeft * hk, FeetFromTop * hk);
        }
    }

    /// <summary>
    /// ⭐ One person laid from the kit (§4), <see cref="BakeHeight"/> tall as the drawn one: <see cref="Paint"/>'s order and geometry,
    /// a painted part where it fills a polygon. Only for a key <see cref="FromTheKitCovers"/>, from a <see cref="PeopleKit.Whole"/> kit.
    /// </summary>
    internal static PaintedFigure FromTheKit(FigureKey f, PeopleKit kit)
    {
        var w = new Who(f);
        float hk = BakeHeight * w.K;
        var s = new KitSheet(kit, hk, f.Flip);
        FigurePose pose = f.Pose;
        bool side = pose == FigurePose.Side, front = pose == FigurePose.Front;
        int beat = f.Beat;

        // the coat behind
        if (w.CoatOn)
        {
            s.Lay(side ? "cloak_behind_side" : "cloak_behind", Aff.Id, front || side ? w.Cloak.Shade(0.85f) : w.Cloak);
        }

        // the legs: Legs' segments, the hose painted once and laid along each
        const float hip = -0.42f, hoseFrom = -0.42f, hoseTo = -0.03f;
        if (side)
        {
            if (beat == 1)
            {
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (0f, hip), (0f, -0.03f)), w.Hose.Shade(0.85f));
                s.Lay("shoe_side", Aff.Move(-0.14f, 0f));
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (0f, hip), (0.07f, -0.22f)), w.Hose);
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (0.07f, -0.22f), (0.02f, -0.10f)), w.Hose);
                s.Lay("shoe_side", Aff.Move(-0.10f, -0.07f));
            }
            else
            {
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (0f, hip), (0.12f, -0.03f)), w.Hose.Shade(0.85f));
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (0f, hip), (-0.10f, -0.03f)), w.Hose);
                s.Lay("shoe_side", Aff.Id);
                s.Lay("shoe_side", Aff.Move(-0.22f, 0f));
            }
        }
        else
        {
            float lift = beat == 0 ? 0.05f : 0f, rift = beat == 1 ? 0.05f : 0f;
            if (w.Length == Length.Ankle)
            {
                // under a gown to the ankle only the shoes show, a smaller step (Legs')
                s.Lay("shoe_front", Aff.Move(0.015f, 0.01f - (lift * 0.8f)));
                s.Lay("shoe_front", Aff.Mirror(-0.015f, 0.01f - (rift * 0.8f)));
            }
            else
            {
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (-0.05f, hip), (-0.06f, -0.04f - lift)), w.Hose);
                s.Lay("hose", Aff.Limb(hoseFrom, hoseTo, (0.05f, hip), (0.06f, -0.04f - rift)), w.Hose.Shade(0.9f));
                s.Lay("shoe_front", Aff.Move(0f, -lift));
                s.Lay("shoe_front", Aff.Mirror(0f, -rift));
            }
        }

        // the gown's group, sheared as Gown leans it: its top by the lean, its hem by the counter-swing and the step
        float hem = Hem[w.Length], top = GownTop(w.Stoop), lean = w.Stoop + w.Sway;
        float hemSwing = !side ? (beat == 0 ? -0.03f : 0.03f) : 0f;
        float hs = (-w.Sway * 0.6f) + hemSwing;
        Aff gownShear = Aff.Shear(top, lean, hem, hs);
        string length = w.Length switch { Length.Ankle => "ankle", Length.Calf => "calf", _ => "knee" };
        s.Lay("gown_" + length + (side ? "_side" : string.Empty), gownShear, w.Gown);
        if (w.Apron is Rgb apron && pose != FigurePose.Back)
        {
            const float apronTop = -0.63f, apronFoot = -0.13f;
            float k = (hem + 0.02f - apronTop) / (apronFoot - apronTop);
            s.Lay("apron", new Aff(1f, 0f, 0f, 0f, k, apronTop - (k * apronTop)).Then(gownShear), apron);
        }

        s.Lay("belt", gownShear);
        if (front)
        {
            s.Lay("collar_linen", gownShear);
        }

        // the arms, free and swinging (Arms' walking poses), the sleeve painted once and laid along each
        const float sleeveFrom = -0.72f, sleeveTo = -0.45f, handX = 0.185f, handY = -0.45f;
        if (side)
        {
            float swing = beat == 0 ? 0.09f : 0f;
            s.Lay("sleeve", Aff.Limb(sleeveFrom, sleeveTo, Shoulder(0f, top, lean), (swing, -0.45f)), w.Sleeve);
            s.Lay("hand", Aff.Move(swing - handX, -0.45f - handY), w.Skin);
        }
        else
        {
            float rightUp = beat == 0 ? 0.045f : 0f, leftUp = beat == 1 ? 0.045f : 0f;
            (float X, float Y) right = (0.185f - (rightUp * 0.4f), -0.45f - rightUp), left = (-0.185f + (leftUp * 0.4f), -0.45f - leftUp);
            s.Lay("sleeve", Aff.Limb(sleeveFrom, sleeveTo, Shoulder(-1f, top, lean), left), w.Sleeve);
            s.Lay("sleeve", Aff.Limb(sleeveFrom, sleeveTo, Shoulder(1f, top, lean), right), w.Sleeve);
            if (front)
            {
                s.Lay("hand", Aff.Move(left.X - handX, left.Y - handY), w.Skin);
                s.Lay("hand", Aff.Move(right.X - handX, right.Y - handY), w.Skin);
            }
        }

        // the coat in front, then the trades' cloths
        if (w.CoatOn)
        {
            string way = front ? "front" : pose == FigurePose.Back ? "back" : "side";
            s.Lay("cloak_" + way, Aff.Id, w.Cloak);
            s.Lay("collar_" + way, Aff.Id, CollarOf(w));
        }

        string ways = front ? "_front" : pose == FigurePose.Back ? "_back" : "_side";
        if (w.Cloth)
        {
            s.Lay("cloth" + ways, Aff.Id);
        }

        if (w.Priest)
        {
            s.Lay("stole" + ways, Aff.Shear(top, lean, -0.22f, 0f));
        }

        HeadFromTheKit(s, w, pose, top);
        return s.Done(hk);
    }

    /// <summary>The head as <see cref="HeadOf"/>, <see cref="Hat"/> and <see cref="WoolCap"/> paint it, from the kit's head parts.</summary>
    private static void HeadFromTheKit(KitSheet s, Who w, FigurePose pose, float top)
    {
        bool side = pose == FigurePose.Side, back = pose == FigurePose.Back;
        float hk = w.HeadK, scale = hk / GrownHead;
        float hy = top - (0.105f * hk);
        float hx = HeadForward(w.Stoop, w.Elder) + (w.Sway * 1.4f) + (side ? 0.02f : 0f);
        float rx = 0.074f * GrownHead, ry = 0.088f * GrownHead; // the reference head's, in which every head part is placed

        // a head part painted round the reference head at refX, moved and scaled to this head
        Aff OnTheHead(float refX) => Aff.Move(-refX, -KitHeadY).Then(new Aff(scale, 0f, hx, 0f, scale, hy));
        Aff hats = OnTheHead(0f), own = OnTheHead(side ? KitSideX : 0f);

        s.Lay("neck", Aff.Limb(-0.73f, -0.81f, (hx * 0.6f, top + 0.02f), (hx, hy + (0.088f * hk * 0.6f)), scale), w.Skin.Shade(0.9f));
        bool covered = w.Head is Head.Coif or Head.CoifCap or Head.Liripipe;
        if (!covered)
        {
            s.Lay(back ? "hair_back" : side ? "hair_side" : "hair_front", own, w.Hair);
        }

        // where the face and the eyes are painted, in the reference head; and where Hat would put a face under a covering
        float faceX = side ? KitSideX + (rx * 0.25f) : 0f, faceY = KitHeadY + (ry * 0.08f), faceRx = rx * (side ? 0.78f : 0.86f), faceRy = ry * 0.86f;
        string face = side ? "face_side" : "face_front";
        void FaceAt(float dy, float rxK, float ryK) =>
            s.Lay(face, Aff.Onto(faceX, faceY, faceX, faceY + (ry * dy), rxK * rx / faceRx, ryK * ry / faceRy).Then(own), w.Skin);
        void EyesAt(float dy)
        {
            Aff at = Aff.Move(0f, ry * dy).Then(own);
            float white = Math.Clamp((Darkness(w.Skin) - 0.6f) / 0.4f, 0f, 1f) * 0.95f;
            s.Lay(side ? "white_side" : "whites_front", at, strength: white);
            s.Lay(side ? "eye_side" : "eyes_front", at);
            s.Lay(side ? "cheek_side" : "cheeks_front", at, CheekOn(w.Skin));
        }

        if (!back && !covered)
        {
            s.Lay(face, own, w.Skin);
            s.Lay(side ? "fringe_side" : "fringe_front", own, w.Hair);
            EyesAt(0f);
        }

        switch (w.Head)
        {
            case Head.Coif:
            case Head.CoifCap:
                if (back)
                {
                    float cy = KitHeadY - (ry * 0.05f);
                    s.Lay("coif", Aff.Onto(0f, cy, 0f, cy, 1.12f / 1.15f, 1.08f / 1.12f).Then(hats));
                    break;
                }

                s.Lay("coif", hats);
                FaceAt(0.06f, side ? 0.74f : 0.82f, 0.8f);
                s.Lay("coif_strap", Aff.Move(faceX, 0f).Then(own));
                EyesAt(0.04f);
                if (w.Head == Head.CoifCap)
                {
                    s.Lay("coifcap", hats);
                }

                break;
            case Head.Liripipe:
                s.Lay("hood", hats, w.Hood ?? ElderHood);
                if (!back)
                {
                    FaceAt(0.04f, side ? 0.74f : 0.86f, 0.86f);
                    EyesAt(0.04f);
                }

                break;
            case Head.Straw:
                s.Lay("straw", hats);
                break;
            case Head.Bucket:
            case Head.Felt:
                s.Lay("felt", hats, w.Head == Head.Bucket ? Rgb.Hex("#8d979c") : Rgb.Hex("#4a3a2e"));
                break;
            case Head.Kerchief:
                s.Lay("kerchief", hats);
                break;
            case Head.RedCap:
                s.Lay("redcap", hats);
                break;
            case Head.Chaperon:
                s.Lay("chaperon", hats);
                break;
            case Head.Veiled:
                s.Lay("veil", hats);
                if (!back)
                {
                    float vy = KitHeadY + (ry * 0.12f);
                    s.Lay("veil_face", Aff.Onto(0f, vy, faceX, vy, side ? 0.6f / 0.68f : 1f, 1f).Then(own), w.Skin.Mix(Veil, 0.6f));
                }

                s.Lay("veil_hat", hats);
                break;
            case Head.Scholar:
                s.Lay("scholar", hats);
                if (!back)
                {
                    s.Lay("scholar_tippet", hats);
                }

                break;
        }

        if (w.Wool)
        {
            s.Lay("woolcap", hats, w.Dyed);
        }
    }
}

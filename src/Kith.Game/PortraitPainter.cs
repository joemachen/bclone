using Kith.Sim.World;

namespace Kith.Game;

/// <summary>Everything a villager's portrait depends on, and nothing else: one picture for each, made once and kept.</summary>
/// <param name="Id">Whose: their face, hair, hood's wear and how they stand fall from it, so a person keeps their face for life.</param>
/// <param name="Stage">Child, adult or elder.</param>
/// <param name="Trade">Their trade, null for a labourer — as the figure on the map has it.</param>
/// <param name="Skin">Their skin's tone (<see cref="SkinTones"/>).</param>
/// <param name="Gone">Dead: the last portrait, its colour drained.</param>
/// <param name="Close">The face alone, drawn closer in a heavier border — for the family tree.</param>
internal readonly record struct PortraitKey(int Id, LifeStage Stage, JobKind? Trade, int Skin, bool Gone = false, bool Close = false);

/// <summary>One painted part's pixels as they ship: straight RGBA, and how wide and tall.</summary>
internal sealed record PartPixels(int Width, int Height, byte[] Rgba);

/// <summary>
/// ⭐⭐ A VILLAGER'S PORTRAIT, put together from painted parts (A548, <c>specs/villager-portraits.md</c>; Joe: <i>"Build as
/// recommended"</i>). The picks that dress the figure on the map dress the portrait — the same method works them out
/// (<see cref="PersonPainter.DressOf"/>) — so the two cannot disagree; what the figure is too small to show, a face, how the hair is
/// cut, a hood's lining, how they stand, falls from the id.
/// </summary>
/// <remarks>
/// <para>
/// <b>The tint.</b> A coloured part ships painted twice from one seed, in a dark grey and a light one, side by side in one file. Each
/// pixel lies on the line between the two, so a colour laid along it goes through the washes and the pen as paint would; one grey
/// multiplied by a colour would dull both.
/// </para>
/// <para>
/// <b>Godot-free on purpose</b>, as <see cref="PersonPainter"/> is: parts in, bytes out. ⛔ View only: nothing here is saved, hashed or
/// drawn from the sim's dice. ⚠️ <b>No sex is drawn — the sim has none.</b>
/// </para>
/// </remarks>
internal sealed class PortraitPainter
{
    /// <summary>A portrait's side in pixels, and a face's; the parts ship at the first.</summary>
    internal const int Side = 384, FaceSide = 192;

    /// <summary>The two greys a tinted part is painted in.</summary>
    private const float DarkGrey = 0x50 / 255f, LightGrey = 0xd0 / 255f;

    /// <summary>How far a map's flat pigment is taken toward the paper: the portraits are washes.</summary>
    private const float Wash = 0.10f;

    /// <summary>The roundel: its middle, its radius, and how far down the figure is kept inside it (above, a hat or a tool may cross).</summary>
    private const float Middle = 192f, Radius = 150f, KeptInsideFrom = 169.5f;

    /// <summary>The neck, about which the head tilts; the middle of a face, and of a child's; and how much closer a face is drawn.</summary>
    private const float HeadX = 192f, HeadY = 150f, FaceY = 122.5f, ChildsFaceY = 119.2f, Closer = 1.95f * FaceSide / Side, ChildCloser = 2.05f * FaceSide / Side;

    private static readonly PersonPainter.Rgb Paper = PersonPainter.Rgb.Hex("#cdb892"), Faded = PersonPainter.Rgb.Hex("#b4aa98"), Linen = PersonPainter.Rgb.Hex("#efe6d2");

    /// <summary>The hood's lining, seen round the face and nowhere on the map: what tells one elder's hood from the next.</summary>
    private static readonly PersonPainter.Rgb[] Linings = Array.ConvertAll(new[] { "#efe6d2", "#c4796a", "#8ba0c0", "#dcbc6c", "#9aab74", "#b394ae" }, PersonPainter.Rgb.Hex);

    private static readonly string[] Faces = { "face_a", "face_b", "face_c", "face_d" },
        Features = { "feat_a", "feat_b", "feat_c", "feat_d", "feat_e", "feat_f", "feat_g", "feat_h" },
        OldFeatures = { "feat_old_a", "feat_old_b", "feat_old_c", "feat_old_d", "feat_old_e" },
        ChildFeatures = { "feat_child_a", "feat_child_b", "feat_child_c", "feat_child_d" },
        Wisps = { "wisp", "wisp_b", "wisp_c" };

    /// <summary>The hair, back and front: the map's round bob, cut or curled another way.</summary>
    private static readonly (string Back, string Front)[] Hair =
    {
        ("hair_back", "hair_front"), ("hair_back_b", "hair_front_b"), ("hair_back_c", "hair_front_d"), ("hair_back", "hair_front_c"), ("hair_back_c", "hair_front"), ("hair_back", "hair_front_d"),
    };

    private static readonly (string Back, string Front)[] ChildHair =
    {
        ("hair_back", "hair_child"), ("hair_back_b", "hair_front_b"), ("hair_back_c", "hair_child"), ("hair_back", "hair_front_c"),
    };

    private static readonly (string Back, string Front, string Lining)[] Hoods =
    {
        ("hood_back", "hood_front", "lining"), ("hood_back_b", "hood_front_b", "lining_b"), ("hood_back_c", "hood_front_c", "lining"),
    };

    /// <summary>The left arm of somebody whose right hand holds a tool.</summary>
    private static readonly (string Arm, string Hand)[] FreeArms = { ("arm_l_waist", "hand_l_waist"), ("arm_l_hip", "hand_l_hip"), ("arm_l_breast", "hand_l_breast") };

    private readonly Func<string, PartPixels?> _read;
    private readonly Dictionary<string, Part> _parts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _missing = new(StringComparer.Ordinal);

    /// <summary><paramref name="read"/> gives a part's pixels by its name, or null for none of that name.</summary>
    internal PortraitPainter(Func<string, PartPixels?> read) => _read = read;

    /// <summary>How many parts have been read — for the probe: each once.</summary>
    internal int Read => _parts.Count;

    /// <summary>The parts asked for and not found — for the probe, and for a modder who misnames one; a portrait is made without them.</summary>
    internal IReadOnlyCollection<string> Missing => _missing;

    /// <summary>A part as it is laid: the box it fills, and in it each pixel's dark and light paintings and its cover.</summary>
    private sealed class Part
    {
        internal int X0, Y0, Wide, High;
        internal bool Tinted;
        internal byte[] Dark = Array.Empty<byte>(), Light = Array.Empty<byte>(), Cover = Array.Empty<byte>();
    }

    /// <summary>One part in a portrait: its name, its tint (none for a part in its own colours), how strongly, and how far it is moved.</summary>
    internal readonly record struct Laid(string Part, PersonPainter.Rgb? Tint = null, float Strength = 1f, int Dx = 0);

    /// <summary>What a portrait is made of, back to front: the body, the head (which tilts as one), and the arms and what they hold.</summary>
    internal sealed record Recipe(List<Laid> Body, List<Laid> Head, List<Laid> Arms, float Tilt, float HeadDx, float HeadDy);

    /// <summary>The sheet of paper with a portrait's colours on it, worked in premultiplied floats.</summary>
    private sealed class Sheet
    {
        internal readonly int Side;
        internal readonly float[] Px;

        internal Sheet(int side)
        {
            Side = side;
            Px = new float[side * side * 4];
        }
    }

    // ------------------------------------------------------------------ who wears what
    /// <summary>Pure: which of <paramref name="of"/> a person has.</summary>
    private static int One(int id, string salt, int of) => Math.Min(of - 1, (int)(PersonPainter.Hash01(id, salt) * of));

    /// <summary>
    /// ⭐ Pure: what a person's portrait is made of. Everything the map's figure shows — skin, hair, gown, sleeves, apron, hood, hat,
    /// tool, the priest's stole, the keeper's cloth — is the figure's own; the rest falls from the id.
    /// </summary>
    internal static Recipe RecipeOf(PortraitKey key)
    {
        int id = key.Id;
        PersonPainter.Dress d = PersonPainter.DressOf(new FigureKey(
            id, key.Stage, key.Trade, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false, Skin: key.Skin));
        bool child = key.Stage == LifeStage.Child, elder = key.Stage == LifeStage.Elder;
        PersonPainter.Rgb skin = d.Skin, gown = Washed(d.Gown), sleeve = Washed(d.Sleeve);
        var body = new List<Laid>();
        var head = new List<Laid>();
        var arms = new List<Laid>();

        // ── the body
        string cut = child ? "gown_child" : d.Stoled ? "gown" : One(id, "portrait-gown", 3) switch { 0 => "gown", 1 => "gown_b", _ => "gown_c" };
        body.Add(new Laid(cut, gown));
        body.Add(new Laid(child ? "neck_child" : "neck", skin));
        if (!child)
        {
            if (d.Apron is PersonPainter.Rgb apron)
            {
                body.Add(new Laid("apron", Washed(apron)));
            }

            body.Add(new Laid("belt"));
            if (d.Stoled)
            {
                body.Add(new Laid("stole"));
            }

            if (d.Cloth)
            {
                body.Add(new Laid("cloth"));
            }

            if (d.Head == PersonPainter.Head.Scholar)
            {
                body.Add(new Laid("cape_red"));
            }
        }

        // ── the head, over the gown and under the arms
        float dark = PersonPainter.Darkness(skin);
        bool hooded = d.Head == PersonPainter.Head.Liripipe, coifed = d.Head is PersonPainter.Head.Coif or PersonPainter.Head.CoifCap;
        (string Back, string Front, string Lining) hood = Hoods[One(id, "portrait-hood", Hoods.Length)];
        (string Back, string Front) hair = child ? ChildHair[One(id, "portrait-hair", ChildHair.Length)] : Hair[One(id, "portrait-hair", Hair.Length)];
        if (hooded)
        {
            head.Add(new Laid(hood.Back, Washed(d.Hood ?? Linen)));
        }
        else
        {
            head.Add(coifed ? new Laid("coif_back") : new Laid(hair.Back, d.Hair));
        }

        // A face a little turned: the features to one side of it.
        int turn = One(id, "portrait-turn", 5) - 2;
        head.Add(new Laid(child ? "face_child" : Faces[One(id, "portrait-face", Faces.Length)], skin));
        head.Add(new Laid(child ? "cheeks_child" : "cheeks", PersonPainter.CheekOn(skin), 0.5f, turn));
        head.Add(new Laid("brow", null, 0.10f + (0.10f * dark)));
        if (dark > 0.6f && !child)
        {
            head.Add(new Laid("whites", null, Math.Min(1f, (dark - 0.6f) / 0.3f), turn));
        }

        string features = child ? ChildFeatures[One(id, "portrait-child", ChildFeatures.Length)]
            : elder ? OldFeatures[One(id, "portrait-old", OldFeatures.Length)]
            : Features[One(id, "portrait-feat", Features.Length)];
        head.Add(new Laid(features, skin, 1f, turn));
        if (hooded)
        {
            if (elder)
            {
                head.Add(new Laid(Wisps[One(id, "portrait-wisp", Wisps.Length)], d.Hair));
            }

            head.Add(new Laid(hood.Front, Washed(d.Hood ?? Linen)));

            // ⭐ The lighter the darker the face: a deep brown face in a dark brown hood was a hole, and the lining is the edge that shows it.
            PersonPainter.Rgb lining = Linings[One(id, "portrait-lining", Linings.Length)];
            head.Add(new Laid(hood.Lining, lining.Mix(Linen, 0.7f * dark)));
        }
        else if (coifed)
        {
            head.Add(new Laid("coif_front"));
        }
        else
        {
            head.Add(new Laid(hair.Front, d.Hair));
        }

        switch (d.Head)
        {
            case PersonPainter.Head.CoifCap: head.Add(new Laid("coifcap")); break;
            case PersonPainter.Head.RedCap: head.Add(new Laid("redcap")); break;
            case PersonPainter.Head.Straw: head.Add(new Laid("straw")); break;
            case PersonPainter.Head.Bucket: head.Add(new Laid("hat")); break;
            case PersonPainter.Head.Felt: head.Add(new Laid("hat_felt")); break;
            case PersonPainter.Head.Kerchief: head.Add(new Laid("kerchief")); break;
            case PersonPainter.Head.Chaperon: head.Add(new Laid("chaperon")); break;
            case PersonPainter.Head.Scholar: head.Add(new Laid("scholar")); break;
            case PersonPainter.Head.Veiled:
                head.Add(new Laid("veil", null, 0.34f));
                head.Add(new Laid("veilhat"));
                break;
            default: break;
        }

        // ── the arms, and what they hold
        if (child)
        {
            string way = One(id, "portrait-stance", 3) switch { 0 => "child", 1 => "child_b", _ => "child_c" };
            arms.Add(new Laid("arms_" + way, sleeve));
            arms.Add(new Laid("hands_" + way, skin));
        }
        else if (!key.Close)
        {
            string? tool = ToolPart(d.Tool, key.Trade);
            (string Arm, string Hand) free = FreeArms[One(id, "portrait-free", FreeArms.Length)];
            if (tool is not null and not "basket")
            {
                arms.Add(new Laid(tool));
                arms.Add(new Laid("arm_hold", sleeve));
                arms.Add(new Laid("hand_hold", skin));
                arms.Add(new Laid(free.Arm, sleeve));
                arms.Add(new Laid(free.Hand, skin));
            }
            else if (tool == "basket" || One(id, "portrait-stance", 3) == 2)
            {
                free = FreeArms[1 + One(id, "portrait-free", FreeArms.Length - 1)];
                arms.Add(new Laid(free.Arm, sleeve));
                arms.Add(new Laid(free.Hand, skin));
                arms.Add(new Laid("arm_r_waist", sleeve));
                arms.Add(new Laid("hand_r_waist", skin));
                if (tool == "basket")
                {
                    arms.Add(new Laid("basket"));
                }
            }
            else
            {
                string way = One(id, "portrait-stance", 3) == 0 ? "clasped" : "folded";
                arms.Add(new Laid("arms_" + way, sleeve));
                arms.Add(new Laid("hands_" + way, skin));
            }
        }
        else
        {
            // A face alone shows a shoulder at most: the plainest arms, and nothing in the hand to be cut off by the ring.
            arms.Add(new Laid("arms_clasped", sleeve));
        }

        float tilt = (PersonPainter.Hash01(id, "portrait-tilt") - 0.5f) * (elder ? 3f : 6f);
        return elder
            ? new Recipe(body, head, arms, 4.5f + tilt, 3.75f, 2.25f)
            : new Recipe(body, head, arms, tilt, tilt * 0.4f, 0f);
    }

    /// <summary>The painted part for a tool on the map. ⚠️ The map draws one hammer; the smith's is iron, and the builder's and the mason's a wooden mallet.</summary>
    private static string? ToolPart(PersonPainter.Tool tool, JobKind? trade) => tool switch
    {
        PersonPainter.Tool.None => null,
        PersonPainter.Tool.Hammer => trade == JobKind.Smith ? "hammer" : "mallet",
        _ => tool.ToString().ToLowerInvariant(),
    };

    private static PersonPainter.Rgb Washed(PersonPainter.Rgb pigment) => pigment.Mix(Paper, Wash);

    // ------------------------------------------------------------------ the painting
    /// <summary>A portrait, or a face: straight RGBA, <see cref="Side"/> or <see cref="FaceSide"/> square.</summary>
    internal PartPixels Paint(PortraitKey key)
    {
        Recipe r = RecipeOf(key);
        int side = key.Close ? FaceSide : Side;
        var on = new Sheet(side);
        Lay(on, new Laid(key.Close ? "frame_face" : "frame"), 0, 0);

        // The figure, closer and lifted to the middle for a face; the whole of it as painted for a portrait.
        float scale = key.Close ? key.Stage == LifeStage.Child ? ChildCloser : Closer : 1f;
        (float X, float Y) about = key.Close
            ? (key.Stage == LifeStage.Elder ? Middle + r.HeadDx - 1f : Middle + (r.HeadDx * 0.5f), key.Stage == LifeStage.Child ? ChildsFaceY : FaceY)
            : (Middle, Middle);
        var group = new Sheet(Side);
        Put(on, group, r.Body, scale, about, 0f, 0f, 0f);
        Put(on, group, r.Head, scale, about, r.Tilt, r.HeadDx, r.HeadDy);
        Put(on, group, r.Arms, scale, about, 0f, 0f, 0f);
        Lay(on, new Laid(key.Close ? "frame_face_line" : "frame_line"), 0, 0);
        return Finished(on, key.Gone);
    }

    /// <summary>A group's parts laid on a sheet of their own, then that sheet on the portrait — turned, moved and drawn closer as one.</summary>
    private void Put(Sheet on, Sheet group, List<Laid> parts, float scale, (float X, float Y) about, float degrees, float dx, float dy)
    {
        Array.Clear(group.Px);
        int x0 = Side, y0 = Side, x1 = 0, y1 = 0;
        foreach (Laid part in parts)
        {
            if (Of(part.Part) is Part p)
            {
                Lay(group, part, part.Dx, 0);
                x0 = Math.Min(x0, p.X0 + part.Dx);
                y0 = Math.Min(y0, p.Y0);
                x1 = Math.Max(x1, p.X0 + part.Dx + p.Wide);
                y1 = Math.Max(y1, p.Y0 + p.High);
            }
        }

        if (x1 <= x0)
        {
            return;
        }

        // Every pixel of the portrait, back to where on the group it came from.
        float radians = degrees * MathF.PI / 180f, cos = MathF.Cos(radians), sin = MathF.Sin(radians), half = on.Side / 2f;
        float radius = Radius * on.Side / Side, keptFrom = KeptInsideFrom * on.Side / Side;
        float[] from = group.Px, to = on.Px;
        for (int y = 0; y < on.Side; y++)
        {
            for (int x = 0; x < on.Side; x++)
            {
                float u = ((x + 0.5f - half) / scale) + about.X - dx - HeadX, v = ((y + 0.5f - half) / scale) + about.Y - dy - HeadY;
                float sx = (u * cos) + (v * sin) + HeadX - 0.5f, sy = (v * cos) - (u * sin) + HeadY - 0.5f;
                if (sx < x0 - 1 || sy < y0 - 1 || sx > x1 || sy > y1 || sx < 0f || sy < 0f || sx >= Side - 1 || sy >= Side - 1)
                {
                    continue;
                }

                float kept = 1f;
                if (y >= keptFrom)
                {
                    float ox = x + 0.5f - half, oy = y + 0.5f - half;
                    kept = Math.Clamp(radius + 0.5f - MathF.Sqrt((ox * ox) + (oy * oy)), 0f, 1f);
                    if (kept <= 0f)
                    {
                        continue;
                    }
                }

                int ix = (int)sx, iy = (int)sy;
                float fx = sx - ix, fy = sy - iy;
                int a = ((iy * Side) + ix) * 4, c = a + (Side * 4), o = ((y * on.Side) + x) * 4;
                float wa = (1f - fx) * (1f - fy) * kept, wb = fx * (1f - fy) * kept, wc = (1f - fx) * fy * kept, wd = fx * fy * kept;
                float cover = (from[a + 3] * wa) + (from[a + 7] * wb) + (from[c + 3] * wc) + (from[c + 7] * wd);
                if (cover <= 0.0001f)
                {
                    continue;
                }

                float left = 1f - cover;
                for (int k = 0; k < 3; k++)
                {
                    to[o + k] = (to[o + k] * left) + (from[a + k] * wa) + (from[a + 4 + k] * wb) + (from[c + k] * wc) + (from[c + 4 + k] * wd);
                }

                to[o + 3] = (to[o + 3] * left) + cover;
            }
        }
    }

    /// <summary>One part on a sheet of its own size, in its tint.</summary>
    private void Lay(Sheet on, Laid laid, int dx, int dy)
    {
        if (Of(laid.Part) is not Part p)
        {
            return;
        }

        Span<float> along = stackalloc float[3];
        if (p.Tinted)
        {
            PersonPainter.Rgb tint = laid.Tint ?? Linen;
            along[0] = ((tint.R / 255f) - DarkGrey) / (LightGrey - DarkGrey);
            along[1] = ((tint.G / 255f) - DarkGrey) / (LightGrey - DarkGrey);
            along[2] = ((tint.B / 255f) - DarkGrey) / (LightGrey - DarkGrey);
        }

        const float byteToOne = 1f / 255f;
        for (int y = 0; y < p.High; y++)
        {
            int ty = y + p.Y0 + dy;
            if (ty < 0 || ty >= on.Side)
            {
                continue;
            }

            for (int x = 0; x < p.Wide; x++)
            {
                int tx = x + p.X0 + dx, i = (y * p.Wide) + x;
                if (tx < 0 || tx >= on.Side || p.Cover[i] == 0)
                {
                    continue;
                }

                float a = p.Cover[i] * byteToOne * laid.Strength, left = 1f - a;
                int o = ((ty * on.Side) + tx) * 4;
                for (int k = 0; k < 3; k++)
                {
                    float one = p.Dark[(i * 3) + k];
                    if (p.Tinted)
                    {
                        one = Math.Clamp(one + ((p.Light[(i * 3) + k] - one) * along[k]), 0f, 255f);
                    }

                    on.Px[o + k] = (on.Px[o + k] * left) + (one * byteToOne * a);
                }

                on.Px[o + 3] = (on.Px[o + 3] * left) + a;
            }
        }
    }

    /// <summary>The sheet as a picture; <paramref name="gone"/>, its colour drained and faded as the dead one's shield and ribbon are, and still solid (D1321).</summary>
    private static PartPixels Finished(Sheet on, bool gone)
    {
        var rgba = new byte[on.Side * on.Side * 4];
        for (int o = 0; o < rgba.Length; o += 4)
        {
            float a = on.Px[o + 3];
            if (a <= 0f)
            {
                continue;
            }

            float r = on.Px[o] / a, g = on.Px[o + 1] / a, b = on.Px[o + 2] / a;
            if (gone)
            {
                float grey = (0.299f * r) + (0.587f * g) + (0.114f * b);
                const float drained = 0.55f, faded = FamilyShields.Fading;
                r = (((r * (1f - drained)) + (grey * drained)) * (1f - faded)) + (Faded.R / 255f * faded);
                g = (((g * (1f - drained)) + (grey * drained)) * (1f - faded)) + (Faded.G / 255f * faded);
                b = (((b * (1f - drained)) + (grey * drained)) * (1f - faded)) + (Faded.B / 255f * faded);
            }

            rgba[o] = Byte(r);
            rgba[o + 1] = Byte(g);
            rgba[o + 2] = Byte(b);
            rgba[o + 3] = Byte(a);
        }

        return new PartPixels(on.Side, on.Side, rgba);
    }

    private static byte Byte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);

    /// <summary>A part by its name, read once; null when there is no such picture.</summary>
    private Part? Of(string name)
    {
        if (_parts.TryGetValue(name, out Part? known))
        {
            return known;
        }

        if (_missing.Contains(name) || _read(name) is not PartPixels px)
        {
            _missing.Add(name);
            return null;
        }

        return _parts[name] = Cut(px);
    }

    /// <summary>A shipped picture cut to what is painted on it. Twice as wide as it is tall: a tinted part, its dark painting on the left and its light on the right.</summary>
    private static Part Cut(PartPixels px)
    {
        int side = px.Height;
        bool tinted = px.Width == side * 2;
        byte CoverAt(int x, int y) => px.Rgba[(((y * px.Width) + x) * 4) + 3];
        int x0 = side, y0 = side, x1 = -1, y1 = -1;
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                if (CoverAt(x, y) > 0)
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
            return new Part();
        }

        int wide = x1 - x0 + 1, high = y1 - y0 + 1;
        var p = new Part
        {
            X0 = x0, Y0 = y0, Wide = wide, High = high, Tinted = tinted,
            Dark = new byte[wide * high * 3], Light = tinted ? new byte[wide * high * 3] : Array.Empty<byte>(), Cover = new byte[wide * high],
        };
        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                int i = (y * wide) + x, from = (((y + y0) * px.Width) + x + x0) * 4;
                p.Cover[i] = px.Rgba[from + 3];
                for (int k = 0; k < 3; k++)
                {
                    p.Dark[(i * 3) + k] = px.Rgba[from + k];
                    if (tinted)
                    {
                        p.Light[(i * 3) + k] = px.Rgba[from + (side * 4) + k];
                    }
                }
            }
        }

        return p;
    }
}

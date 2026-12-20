using Godot;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ A544 (`villager-art.md §3c`) — <b>a probe line</b>, <c>skin tones:</c>. Anybody from outside: every tone as likely as the
    /// next. The tones run evenly from pale to very dark, and each is told from the next at the size he plays, bareheaded, in a coif
    /// and in a hood, with eyes that read on every one. A child is one parent, or between the two, or a step from that; brothers and
    /// sisters differ; one parent known is enough, none is outside. One skin from child to elder and in bed. And the spread holds in a
    /// closed village for twelve generations.
    /// </summary>
    private string TheSkinTonesHold()
    {
        var faults = new List<string>();
        void Want(bool held, string otherwise)
        {
            if (!held)
            {
                faults.Add(otherwise);
            }
        }

        // ---- the range ----
        const int Many = 20000;
        var each = new int[SkinTones.Count];
        for (int id = 1; id <= Many; id++)
        {
            each[SkinTones.FromOutside(id)]++;
        }

        Want(each.Min() > Many * 0.09 && each.Max() < Many * 0.11, $"from outside the tones fall {string.Join("/", each)} of {Many}, not evenly");
        Want(PersonPainter.Skins.Length == SkinTones.Count, $"{PersonPainter.Skins.Length} colours for {SkinTones.Count} tones");
        Vector3[] lab = PersonPainter.Skins.Select(s => Lab(s.R / 255f, s.G / 255f, s.B / 255f)).ToArray();
        Want(lab[0].X > 82f && lab[^1].X < 30f, $"the palest is {lab[0].X:F0} light and the darkest {lab[^1].X:F0} (want over 82, under 30)");
        for (int t = 1; t < lab.Length; t++)
        {
            float darker = lab[t - 1].X - lab[t].X;
            Want(darker is > 5f and < 10f, $"tone {t + 1} is {darker:F1} darker than the one before it (want 5 to 10)");
        }

        // ---- told apart, and eyes that read, at the size he plays: the painting halved, 32 pixels tall ----
        float nearest = float.MaxValue, faintest = float.MaxValue;
        foreach ((string what, LifeStage stage, JobKind? trade) in new (string, LifeStage, JobKind?)[]
            { ("bareheaded", LifeStage.Adult, JobKind.Smith), ("in a coif", LifeStage.Adult, JobKind.Baker), ("in a hood", LifeStage.Adult, JobKind.Forester), ("old", LifeStage.Elder, null) })
        {
            (int W, Vector3[] Lab)[] small = Enumerable.Range(0, SkinTones.Count).Select(t => Halved(FaceOf(t))).ToArray();
            for (int t = 1; t < small.Length; t++)
            {
                // The four pixels that differ the most are face or hands; a tone that moves fewer is not seen.
                float apart = small[t].Lab.Zip(small[t - 1].Lab, (a, b) => a.DistanceTo(b)).OrderDescending().ElementAt(3);
                nearest = Mathf.Min(nearest, apart);
                Want(apart > 4f, $"{what}, tone {t + 1} is {apart:F1} ΔE from the one before at 32 pixels (want over 4)");
            }

            PaintedFigure FaceOf(int t) => PersonPainter.Paint(
                new FigureKey(BareheadedId, stage, trade, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false, Skin: t));
            Rect2I face = FaceIn(FaceOf(5), lab[5]);
            for (int t = 0; t < SkinTones.Count && stage != LifeStage.Elder; t++)
            {
                float eyes = EyesOn(FaceOf(t), face, lab[t]);
                faintest = Mathf.Min(faintest, eyes);
                Want(eyes > 14f, $"{what}, the eyes stand {eyes:F1} off tone {t + 1} (want over 14)");
            }
        }

        // ---- the hair (A545): blond and red as common as ever on the six lighter tones, one in ten on the four darkest, each colour still there ----
        var fair = new float[SkinTones.Count];
        for (int t = 0; t < SkinTones.Count; t++)
        {
            PersonPainter.Rgb[] hair = Enumerable.Range(1, 8000).Select(id => PersonPainter.HairOf(new FigureKey(id, LifeStage.Adult, null, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false, Skin: t))).ToArray();
            fair[t] = 100f * hair.Count(PersonPainter.IsFair) / hair.Length;
            bool rare = t >= SkinTones.Count - 4;
            Want(rare ? fair[t] is > 7f and < 13f : fair[t] is > 59f and < 66f, $"{fair[t]:F0}% of tone {t + 1} are blond or red (want {(rare ? "7 to 13" : "59 to 66")})");
            Want(hair.Distinct().Count() == 8, $"tone {t + 1} has {hair.Distinct().Count()} hair colours (want all eight)");
        }

        // ---- a child of the village ----
        int near = 0, asked = 0, alike = 0, families = 0;
        for (int a = 0; a < SkinTones.Count; a++)
        {
            for (int b = 0; b < SkinTones.Count; b++)
            {
                for (int k = 0; k < 20; k++)
                {
                    int[] children = Enumerable.Range(0, 3).Select(c => SkinTones.Born(1000 + (a * 6000) + (b * 600) + (k * 7) + c, a, b)).ToArray();
                    Want(children.All(c => c >= Math.Min(a, b) - 1 && c <= Math.Max(a, b) + 1 && c is >= 0 and < SkinTones.Count), $"a child of {a + 1} and {b + 1} is {string.Join(", ", children.Select(c => c + 1))}");
                    near += children.Count(c => Math.Min(Math.Abs(c - a), Math.Abs(c - b)) <= 1);
                    asked += children.Length;
                    alike += children.Distinct().Count() == 1 ? 1 : 0;
                    families++;
                }
            }
        }

        Want(near > asked * 0.85, $"{100f * near / asked:F0}% of children are within a step of a parent (want over 85)");
        Want(alike < families * 0.25, $"in {100f * alike / families:F0}% of families all three children are one tone (want under 25)");
        Want(SkinTones.Born(77, null, null) == SkinTones.FromOutside(77) && Enumerable.Range(1, 200).All(i => Math.Abs(SkinTones.Born(i, null, 8) - 8) <= 1 && Math.Abs(SkinTones.Born(i, 1, null) - 1) <= 1),
            "a child with one parent known does not take after them, or with none is not as anybody from outside");

        // ---- twelve generations with nobody new ----
        double spread = 0, kept = 0;
        const int Villages = 20, People = 76;
        for (int v = 0; v < Villages; v++)
        {
            int id = 1 + (v * 2000);
            List<int> living = Enumerable.Range(0, People).Select(_ => SkinTones.FromOutside(id++)).ToList();
            for (int g = 0; g < 12; g++)
            {
                List<int> paired = living.Select((tone, i) => (tone, by: PersonPainter.Hash01(id + i, "probe pairs"))).OrderBy(p => p.by).Select(p => p.tone).ToList();
                living = Enumerable.Range(0, People).Select(i => (i, couple: (int)(PersonPainter.Hash01(id + i, "probe couple") * 0.999f * (People / 2))))
                    .Select(p => SkinTones.Born(id + p.i, paired[2 * p.couple], paired[(2 * p.couple) + 1])).ToList();
                id += People;
            }

            double mean = living.Average();
            spread += Math.Sqrt(living.Average(t => (t - mean) * (t - mean))) / Villages;
            kept += living.Distinct().Count() / (double)Villages;
        }

        Want(spread > 1.8 && kept > 8, $"after twelve generations closed, the spread is {spread:F2} over {kept:F1} tones (want over 1.8, over 8; 2.87 and 10 at the start)");

        // ---- a family, through the same book the valley is asked through: three generations, a parent lost from it, one never known ----
        var book = new Dictionary<int, (int, int)>
        {
            [1] = (0, 0), [2] = (0, 0), [3] = (0, 0), [10] = (1, 2), [11] = (1, 2), [12] = (3, 0), [13] = (3, 999), [14] = (998, 999), [20] = (10, 12), [21] = (10, 12), [22] = (11, 13),
        };
        (int, int)? InTheBook(int id) => book.TryGetValue(id, out (int, int) parents) ? parents : null;
        SkinTones young = new(), old = new();
        foreach (int id in book.Keys.OrderDescending())
        {
            young.WorkOut(id, InTheBook);
        }

        foreach (int id in book.Keys.Order())
        {
            int tone = old.WorkOut(id, InTheBook);
            (int first, int second) = book[id];
            int? Parent(int p) => book.ContainsKey(p) ? old.WorkOut(p, InTheBook) : null;
            Want(tone == young.WorkOut(id, InTheBook), $"{id} of the family is tone {tone + 1} asked from the eldest and {young.WorkOut(id, InTheBook) + 1} from the youngest");
            Want(tone == SkinTones.Born(id, Parent(first), Parent(second)), $"{id} of the family does not take after the parents in the book");
        }

        Want(old.Worked == book.Count && young.Worked == book.Count, $"a family of {book.Count} was worked out {old.Worked} and {young.Worked} times");

        // ---- the valley's own people: the picture has the tone, and asking again works nothing out ----
        if (_world is { } world)
        {
            // What was known of another valley's people is forgotten at this one's: the same ids, other people.
            var again = new SkinTones();
            foreach (Villager v in world.Villagers)
            {
                again.WorkOut(v.Id, i => i > 0 ? (-5, 0) : i == -5 ? (0, 0) : null);
            }

            int others = again.Worked;
            foreach (Villager v in world.Villagers)
            {
                int tone = again.Of(world, v.Id);
                Want(PersonKeyOf(v, world, Vector2.Zero).Skin == tone && again.Of(world, v.Id) == tone, $"{v.Name} is tone {tone + 1}, and {PersonKeyOf(v, world, Vector2.Zero).Skin + 1} in the picture");
            }

            Want(world.Villagers.Count > 0 && again.Worked - others == world.Villagers.Count, $"{world.Villagers.Count} people cost {again.Worked - others} workings-out");
        }

        // ---- one skin for life, and in bed ----
        Want(PersonPainter.SkinOf(new FigureKey(5, LifeStage.Child, null, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false, Skin: 7)) == PersonPainter.Skins[7]
            && PersonPainter.SkinOf(new FigureKey(5, LifeStage.Elder, JobKind.Priest, FigurePose.Side, true, FigureHold.Hug, true, false, null, true, false, true, Skin: 7)) == PersonPainter.Skins[7],
            "the same person, a child and an old priest, has two skins");
        Want(PersonPainter.SkinOf(TobinsFigureNow(default, poses: false).Key) == PersonPainter.Rgb.Hex("#a06e48"), "Tobin is not the brown he was painted in");
        int ward = WithASleeper(WithASleeper(WithASleeper(0, 0, 9), 1, 0), 5, 4);
        Want((SleeperIn(ward, 0), SleeperIn(ward, 1), SleeperIn(ward, 5)) == (9, 0, 4) && WithASleeper(ward, InfirmaryBeds, 3) == ward, "the ward's sleepers are not in the beds they were put in");
        Want(Enumerable.Range(0, SkinTones.Count).Select(t => PictureOfTheSickBed(false, t).First(p => p.Part == "sleeper head").Colour).Distinct().Count() == SkinTones.Count,
            "two tones are one in the picture of the sickbed");

        return faults.Count == 0
            ? $"[widths] skin tones: ✅ {SkinTones.Count} from pale to very dark, each 5 to 10 darker than the last, anybody from outside any of them alike ({each.Min()} to {each.Max()} of {Many}); at 32 pixels, bareheaded, in a coif, hooded and old, no two nearer than {nearest:F1} ΔE, the eyes {faintest:F1} off the skin in lightness at the least; blond and red on {fair.Take(6).Min():F0} to {fair.Take(6).Max():F0}% of the six lighter tones and {fair.Skip(6).Min():F0} to {fair.Skip(6).Max():F0}% of the four darkest; a child one parent or between, {100f * near / asked:F0}% within a step of one, brothers and sisters alike in {100f * alike / families:F0}% of families; three generations the same asked from either end, each worked out once; twelve closed generations keep {spread:F2} of 2.87 and {kept:F1} tones; one skin from child to elder and in bed"
            : $"[widths] skin tones: ⛔ {string.Join("; ", faults.Take(8))}";
    }

    /// <summary>Somebody whose id wears no coif and no cap, so the smith's head is bare.</summary>
    private static readonly int BareheadedId = Enumerable.Range(1, 99).First(i => PersonPainter.Hash01(i, "head") > 0.4f && PersonPainter.Hash01(i, "skin") > 0.2f);

    /// <summary>A painting at half its size in CIELAB over grass, as the map's mipmap draws it.</summary>
    private static (int W, Vector3[] Lab) Halved(PaintedFigure f)
    {
        int w = f.Width / 2, h = f.Height / 2;
        var lab = new Vector3[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float r = 0f, g = 0f, b = 0f;
                for (int k = 0; k < 4; k++)
                {
                    int o = ((((y * 2) + (k / 2)) * f.Width) + (x * 2) + (k % 2)) * 4;
                    float a = f.Rgba[o + 3] / 255f;
                    r += ((f.Rgba[o] * a) + (150f * (1f - a))) / 4f;
                    g += ((f.Rgba[o + 1] * a) + (160f * (1f - a))) / 4f;
                    b += ((f.Rgba[o + 2] * a) + (84f * (1f - a))) / 4f;
                }

                lab[(y * w) + x] = Lab(r / 255f, g / 255f, b / 255f);
            }
        }

        return (w, lab);
    }

    private static Vector3 LabAt(PaintedFigure f, int x, int y)
    {
        int o = ((y * f.Width) + x) * 4;
        return Lab(f.Rgba[o] / 255f, f.Rgba[o + 1] / 255f, f.Rgba[o + 2] / 255f);
    }

    /// <summary>The box round the pixels of this skin above the shoulders. Asked once, of a brown no cloth is near; the face is in the same place whatever its tone.</summary>
    private static Rect2I FaceIn(PaintedFigure f, Vector3 skin)
    {
        int x0 = f.Width, x1 = 0, y0 = f.Height, y1 = 0;
        for (int y = 0; y < f.FeetY - (0.78f * 64f); y++)
        {
            for (int x = 0; x < f.Width; x++)
            {
                if (f.Rgba[(((y * f.Width) + x) * 4) + 3] == 255 && LabAt(f, x, y).DistanceTo(skin) < 5f)
                {
                    (x0, x1, y0, y1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(y0, y), Math.Max(y1, y));
                }
            }
        }

        return new Rect2I(x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0));
    }

    /// <summary>
    /// How far the eyes stand off the skin, in lightness: in the middle band of the face, clear of its outline, how much darker its
    /// darkest pixel is than the skin and how much lighter its lightest, together — the dot on a light face, the whites on a dark one,
    /// both between.
    /// </summary>
    private static float EyesOn(PaintedFigure f, Rect2I face, Vector3 skin)
    {
        float dot = 0f, white = 0f;
        for (int y = face.Position.Y + Mathf.RoundToInt(face.Size.Y * 0.3f); y <= face.Position.Y + Mathf.RoundToInt(face.Size.Y * 0.7f); y++)
        {
            for (int x = face.Position.X + 2; x <= face.End.X - 2; x++)
            {
                float light = LabAt(f, x, y).X - skin.X;
                (dot, white) = (Mathf.Max(dot, -light), Mathf.Max(white, light));
            }
        }

        return dot + white;
    }
}

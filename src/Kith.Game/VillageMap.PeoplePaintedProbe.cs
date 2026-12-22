using System.Diagnostics;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>The kit's parts, counted from the spec's table (<c>villagers-painted.md §3</c>): 57 pictures, 32 of them tinted (two paintings side by side).</summary>
    private const int PeopleKitParts = 57;

    private const int PeopleKitTinted = 32;

    /// <summary>
    /// ⭐ The probe's <c>painted people:</c> line (A569, <c>villagers-painted.md §7</c>): the walkers laid from the painted kit. Every
    /// expectation is named from the spec or asked of the drawn figure the kit stands in for — never read back from the kit's own laying.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): whether the painted walkers <i>read</i> is the window's and Joe's (sheet 12).</remarks>
    private string ThePeopleKitHolds()
    {
        try
        {
            var faults = new List<string>();
            var watch = Stopwatch.StartNew();

            // The kit whole: every part there at its size (Read refuses one at the wrong size), the tinted ones twice as wide.
            PeopleKit? kit = ThePeopleKit();
            if (kit is null || kit.Count != PeopleKitParts)
            {
                return $"[widths] painted people: ⛔ the kit is {(kit is null ? "missing parts" : $"{kit.Count} parts")} (want {PeopleKitParts}, all there, at {PeopleKit.SheetWide} × {PeopleKit.SheetTall})";
            }

            int tinted = PeopleKit.Names.Count(n => kit[n]?.Tinted == true);
            if (tinted != PeopleKitTinted || PeopleKit.TintedNames.Count != PeopleKitTinted)
            {
                faults.Add($"{tinted} parts read as tinted, {PeopleKit.TintedNames.Count} named (want {PeopleKitTinted})");
            }

            // Covered: every walker hands free, in every trade, three ways, both beats, coat or wool or none, adult or child (§2).
            JobKind?[] trades = Enum.GetValues<JobKind>().Select(t => (JobKind?)t).Append(null).ToArray();
            int covered = 0;
            var notCovered = new List<string>();
            foreach (JobKind? t in trades)
            {
                foreach (LifeStage stage in new[] { LifeStage.Adult, LifeStage.Child })
                {
                    foreach ((FigurePose pose, bool flip) in new[] { (FigurePose.Front, false), (FigurePose.Back, false), (FigurePose.Side, false), (FigurePose.Side, true) })
                    {
                        for (int beat = 0; beat <= 1; beat++)
                        {
                            foreach ((bool coat, bool wool) in new[] { (false, false), (true, false), (true, true) })
                            {
                                var key = new FigureKey(7, stage, t, pose, flip, FigureHold.None, true, false, null, coat, false, false, beat, 3, Wool: wool);
                                if (PersonPainter.FromTheKitCovers(key))
                                {
                                    covered++;
                                }
                                else if (notCovered.Count < 3)
                                {
                                    notCovered.Add($"{stage} {t?.ToString() ?? "labourer"} {pose}{(flip ? " left" : "")} beat {beat}{(wool ? " wool" : coat ? " coat" : "")}");
                                }
                            }
                        }
                    }
                }
            }

            if (notCovered.Count > 0)
            {
                faults.Add($"walkers drawn, not laid: {string.Join(", ", notCovered)} (want every walker hands free the kit's)");
            }

            // Not covered, still drawn (§2): each a later stage.
            var walker = new FigureKey(7, LifeStage.Adult, JobKind.Baker, FigurePose.Front, false, FigureHold.None, true, false, null, false, false, false);
            foreach ((string what, FigureKey key) in new[]
            {
                ("a tool held", walker with { Hold = FigureHold.Tool, ToolOut = true }),
                ("the tool out", walker with { ToolOut = true }),
                ("hands at a tool", walker with { Hold = FigureHold.Tool }),
                ("arms full", walker with { Hold = FigureHold.Front }),
                ("a load", walker with { Good = Goods.Produce }),
                ("an elder", walker with { Stage = LifeStage.Elder }),
                ("standing", walker with { Walking = false }),
                ("talking", walker with { Walking = false, Hold = FigureHold.Talk }),
                ("the handcart", walker with { Cart = true }),
                ("the cold", walker with { Cold = true, Hold = FigureHold.Hug }),
                ("paper", walker with { Paper = true }),
                ("the pail", walker with { Pail = true }),
                ("a third beat", walker with { Beat = 2 }),
            })
            {
                if (PersonPainter.FromTheKitCovers(key))
                {
                    faults.Add($"{what} is laid from the kit (want drawn until its stage)");
                }
            }

            // Laid, not drawn: on the drawn one's canvas, its feet where they were; the same key twice the same bytes; the beats apart;
            // walking left the right-walker turned about the feet.
            foreach (FigurePose pose in new[] { FigurePose.Front, FigurePose.Back, FigurePose.Side })
            {
                FigureKey key = walker with { Pose = pose };
                PaintedFigure drawn = PersonPainter.Paint(key), laid = PersonPainter.FromTheKit(key, kit), again = PersonPainter.FromTheKit(key, kit);
                if (laid.Width != drawn.Width || laid.Height != drawn.Height || laid.FeetX != drawn.FeetX || laid.FeetY != drawn.FeetY)
                {
                    faults.Add($"{pose}: laid on {laid.Width} × {laid.Height}, feet ({laid.FeetX:0.0}, {laid.FeetY:0.0}) (want the drawn {drawn.Width} × {drawn.Height}, ({drawn.FeetX:0.0}, {drawn.FeetY:0.0}))");
                    continue;
                }

                int apart = VisibleChange(drawn, laid, 64f);
                if (apart < 40)
                {
                    faults.Add($"{pose}: the laid figure is {apart} pixels from the drawn one (want painted, at least 40)");
                }

                if (!laid.Rgba.AsSpan().SequenceEqual(again.Rgba))
                {
                    faults.Add($"{pose}: the same key laid twice differs");
                }

                int beats = VisibleChange(laid, PersonPainter.FromTheKit(key with { Beat = 1 }, kit), 64f);
                if (beats < 8)
                {
                    faults.Add($"{pose}: the two beats {beats} pixels apart (want a step, at least 8)");
                }
            }

            PaintedFigure right = PersonPainter.FromTheKit(walker with { Pose = FigurePose.Side }, kit), left = PersonPainter.FromTheKit(walker with { Pose = FigurePose.Side, Flip = true }, kit);
            float mirrored = MirrorOverlap(right, left);
            if (mirrored < 0.97f)
            {
                faults.Add($"walking left is {mirrored:0.00} the right-walker turned (want at least 0.97)");
            }

            // The colours (§7): the gown's in the gown (from behind, where no apron hides it), the dye in the cloak (from behind), the hose
            // in the planted leg — each box of the laid figure nearer the drawn figure's own than any other trade's, dye's or person's
            // that the drawn ones tell apart (10 in CIE Lab, the drawn gowns' own "alike" above).
            string? gown = NearestOwn("gown", trades.Select(t => (t?.ToString() ?? "labourer", walker with { Trade = t, Pose = FigurePose.Back })), -0.07f, 0.07f, -0.42f, -0.30f, kit);
            string? cloak = NearestOwn("cloak", Enumerable.Range(0, PersonPainter.CloakDyes.Length).Select(d => ($"dye {d}", walker with { Pose = FigurePose.Back, Coat = true, Dye = d })), -0.08f, 0.08f, -0.62f, -0.45f, kit);
            string? hose = NearestOwn("hose", Enumerable.Range(1, 24).Select(i => ($"#{i}", walker with { Id = i, Trade = null, Beat = 1 })), -0.07f, -0.045f, -0.16f, -0.10f, kit);
            foreach (string? fault in new[] { gown, cloak, hose })
            {
                if (fault is not null)
                {
                    faults.Add(fault);
                }
            }

            // The map's own door: the kit's figure for a walker, the drawn one for a tool, and the drawn one with the kit set aside.
            FigureKey tool = walker with { Hold = FigureHold.Tool, ToolOut = true };
            bool doorLaid = PaintOf(walker).Rgba.AsSpan().SequenceEqual(PersonPainter.FromTheKit(walker, kit).Rgba);
            bool doorTool = PaintOf(tool).Rgba.AsSpan().SequenceEqual(PersonPainter.Paint(tool).Rgba);
            PeopleFromTheKit = false;
            bool doorOff = PaintOf(walker).Rgba.AsSpan().SequenceEqual(PersonPainter.Paint(walker).Rgba);
            PeopleFromTheKit = true;
            if (!doorLaid || !doorTool || !doorOff)
            {
                faults.Add($"the map's door: a walker {(doorLaid ? "laid" : "drawn")}, a tool {(doorTool ? "drawn" : "laid")}, the kit off {(doorOff ? "drawn" : "laid")} (want laid, drawn, drawn)");
            }

            long ms = watch.ElapsedMilliseconds;
            return faults.Count == 0
                ? $"[widths] painted people: ✅ the kit whole, {PeopleKitParts} parts ({PeopleKitTinted} tinted); {covered} walking keys laid from it — every trade, three ways, both steps, coat, wool or none, adult or child — and a tool, hands at a tool, arms full, a load, an elder, standing, talking, the cart, the cold, paper, the pail and a third beat drawn; on the drawn canvas with the feet where they were, the same key the same bytes, the steps apart, walking left the right turned; the gown, the cloak's dye and the hose each nearest their own; the map's door laid, drawn for a tool and with the kit off ({ms} ms)"
                : "[widths] painted people: ⛔ " + string.Join("; ", faults);
        }
        catch (Exception e)
        {
            return $"[widths] painted people: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>
    /// Whether each laid figure's box (in figure units about the feet) is nearer in colour to its own drawn figure's box than to any
    /// other drawn one that is itself more than 10 (CIE Lab) from its own — the drawn gowns' "alike"; the fault, or null.
    /// </summary>
    private static string? NearestOwn(string what, IEnumerable<(string Name, FigureKey Key)> keys, float x0, float x1, float y0, float y1, PeopleKit kit)
    {
        var rows = keys.Select(k => (k.Name, Drawn: BoxLab(PersonPainter.Paint(k.Key), x0, x1, y0, y1), Laid: BoxLab(PersonPainter.FromTheKit(k.Key, kit), x0, x1, y0, y1))).ToList();
        var wrong = new List<string>();
        foreach (var row in rows)
        {
            if (row.Drawn is not Vector3 own || row.Laid is not Vector3 laid)
            {
                wrong.Add($"{row.Name} has no {what} in the box");
                continue;
            }

            float toOwn = laid.DistanceTo(own);
            foreach (var other in rows)
            {
                if (other.Drawn is Vector3 them && them.DistanceTo(own) >= 10f && laid.DistanceTo(them) < toOwn)
                {
                    wrong.Add($"{row.Name} nearer {other.Name} ({laid.DistanceTo(them):0} against {toOwn:0})");
                    break;
                }
            }
        }

        return wrong.Count == 0 ? null : $"the {what}: {string.Join(", ", wrong.Take(4))}{(wrong.Count > 4 ? $" and {wrong.Count - 4} more" : "")}";
    }

    /// <summary>The mean colour (CIE Lab) of the solid pixels in a box of a painting, in figure units about the feet (64 px to the height); null if none.</summary>
    private static Vector3? BoxLab(PaintedFigure f, float x0, float x1, float y0, float y1)
    {
        double r = 0, g = 0, b = 0;
        int n = 0;
        for (int y = (int)(f.FeetY + (y0 * 64f)); y <= (int)(f.FeetY + (y1 * 64f)); y++)
        {
            for (int x = (int)(f.FeetX + (x0 * 64f)); x <= (int)(f.FeetX + (x1 * 64f)); x++)
            {
                int k = ((y * f.Width) + x) * 4;
                if (f.Rgba[k + 3] < 200)
                {
                    continue;
                }

                r += f.Rgba[k];
                g += f.Rgba[k + 1];
                b += f.Rgba[k + 2];
                n++;
            }
        }

        return n == 0 ? null : Lab((float)(r / n / 255), (float)(g / n / 255), (float)(b / n / 255));
    }
}

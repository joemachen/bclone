using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ The probe's <c>pail in hand:</c> line (A473, <c>pail-art.md §5</c>), riding on <c>painted villagers:</c> as the paper's does.
    /// The places are named here from the spec — the free hand at (∓0.185, −0.45) of a person's height, 0.05 forward from the side,
    /// the hip at (0.27, −0.50), the swing 6° empty and 2.5° full — never read back from the code that draws it (art traps 17, 25).
    /// </summary>
    /// <remarks>⚠️ No probe draws a frame (D340): <see cref="DrawThePaintedPail"/>'s one call in the people's draw scores zero here,
    /// written down; the film on a copy of his save is its proof. How it <i>looks</i> is the mock's and Joe's.</remarks>
    private string ThePailInHandHolds()
    {
        try
        {
            var faults = new List<string>();

            // §3: two paintings, at their size, mipmapped; the full one has water in its mouth, the empty one dark wood.
            Texture2D? empty = PailPainting(false), full = PailPainting(true);
            string water = "?";
            if (empty is null || full is null || ReferenceEquals(empty, full))
            {
                faults.Add($"the paintings: empty {(empty is null ? "missing" : "found")}, full {(full is null ? "missing" : "found")}{(ReferenceEquals(empty, full) && empty is not null ? ", the same picture" : string.Empty)}");
            }
            else
            {
                foreach ((string name, Texture2D t) in new[] { ("empty", empty), ("full", full) })
                {
                    if (t.GetWidth() != 96 || t.GetHeight() != 128 || t.GetImage() is not { } image || !image.HasMipmaps())
                    {
                        faults.Add($"pail_{name}.png is {t.GetWidth()}×{t.GetHeight()}{(t.GetImage() is { } i && i.HasMipmaps() ? string.Empty : ", no mipmaps")} (want 96×128, mipmapped)");
                    }
                }

                // The mouth's middle, 0.40 down the painting: water (#689ec4) in the full one, wood in the empty one.
                Color Mouth(Texture2D t)
                {
                    Image im = t.GetImage();
                    im.Decompress();
                    if (im.HasMipmaps())
                    {
                        im.ClearMipmaps();
                    }

                    return im.GetPixel(48, 51);
                }

                Color wet = Mouth(full), dry = Mouth(empty);
                water = wet.ToHtml(false);
                if (wet.B < wet.R + 0.2f || dry.B > dry.R)
                {
                    faults.Add($"the mouth: #{wet.ToHtml(false)} full, #{dry.ToHtml(false)} empty (want water, then wood)");
                }
            }

            // §4: the free hand held still on the handle as they walk — toward, away and from the side; and swinging without it.
            // ⚠️ The arm above the hand, as the paper's line asks it: down to −0.40 the hem's swing beside the hand counted (17 px).
            FigureKey Walker(FigurePose pose, int beat) =>
                new(41, LifeStage.Adult, null, pose, false, FigureHold.None, true, false, null, false, false, false, beat, 2);
            foreach (FigurePose pose in new[] { FigurePose.Front, FigurePose.Back, FigurePose.Side })
            {
                (float x0, float x1) = pose switch { FigurePose.Front => (-0.33f, -0.10f), FigurePose.Back => (0.10f, 0.33f), _ => (0f, 0.19f) };
                int Moved(bool pail) => Differing(PersonPainter.Paint(Walker(pose, 0) with { Pail = pail }), PersonPainter.Paint(Walker(pose, 1) with { Pail = pail }), x0, x1, -0.62f, -0.46f);
                int holding = Moved(true), swinging = Moved(false);
                if (holding > 15 || swinging <= 15)
                {
                    faults.Add($"{pose}: the arm moves {holding} px from one step to the other holding the pail, {swinging} without it (want ≤15, then more)");
                }
            }

            // A hand that is busy holds no handle: with a load in both arms, or paper in it, the picture is as it would be without.
            bool Same(FigureKey a, FigureKey b) => PersonPainter.Paint(a).Rgba.AsSpan().SequenceEqual(PersonPainter.Paint(b).Rgba);
            FigureKey loaded = Walker(FigurePose.Front, 0) with { Hold = FigureHold.Front, Good = Goods.Ale };
            FigureKey papered = Walker(FigurePose.Front, 0) with { Paper = true };
            var busy = new List<string>();
            foreach ((string what, FigureKey k) in new[]
            {
                ("a load", loaded), ("paper", papered),
                ("a tool, side-on", Walker(FigurePose.Side, 0) with { Trade = JobKind.Woodcutter, Hold = FigureHold.Tool, ToolOut = true }),
                ("a tool, toward us", Walker(FigurePose.Front, 1) with { Trade = JobKind.Woodcutter, Hold = FigureHold.Tool, ToolOut = true }),
                ("the cold, side-on", Walker(FigurePose.Side, 0) with { Hold = FigureHold.Hug, Cold = true }),
            })
            {
                if (!Same(k with { Pail = true }, k))
                {
                    busy.Add(what);
                }
            }

            if (busy.Count > 0)
            {
                faults.Add($"a busy hand still takes the handle: with {string.Join(", ", busy)} the picture changes with the pail");
            }

            // §4: where it hangs — the hand from the front, behind and the side, mirrored walking left; the swing; the hip when busy.
            const float tall = 100f;
            bool Near(Vector2 a, Vector2 b) => a.DistanceTo(b) < 0.01f;
            (FigureKey k, bool wet, Vector2 hand, float swing, bool inHand, string what)[] cases =
            {
                (Walker(FigurePose.Front, 0), false, new Vector2(-18.5f, -45f), -6f, true, "toward us, empty, first step"),
                (Walker(FigurePose.Front, 1), false, new Vector2(-18.5f, -45f), 6f, true, "toward us, empty, second step"),
                (Walker(FigurePose.Back, 0), true, new Vector2(18.5f, -45f), -2.5f, true, "away, full"),
                (Walker(FigurePose.Side, 1), true, new Vector2(5f, -45f), 2.5f, true, "right, full"),
                (Walker(FigurePose.Side, 0) with { Flip = true }, false, new Vector2(-5f, -45f), -6f, true, "left, empty"),
                (Walker(FigurePose.Front, 0) with { Walking = false }, true, new Vector2(-18.5f, -45f), 0f, true, "standing"),
                (loaded, true, new Vector2(27f, -50f), 0f, false, "with a load"),
                (Walker(FigurePose.Front, 0) with { Hold = FigureHold.Hug, Cold = true }, false, new Vector2(27f, -50f), 0f, false, "cold"),
                (papered, false, new Vector2(27f, -50f), 0f, false, "with paper"),
                (Walker(FigurePose.Side, 0) with { Flip = true, Hold = FigureHold.Tool, ToolOut = true }, false, new Vector2(-27f, -50f), 0f, false, "tool in hand, left"),
            };
            foreach ((FigureKey k, bool wet, Vector2 hand, float swing, bool inHand, string what) in cases)
            {
                PailPlace at = PailPlaceOf(k, wet, tall);
                if (!Near(at.Hand, hand) || Mathf.Abs(at.SwingDegrees - swing) > 0.01f || at.InHand != inHand)
                {
                    faults.Add($"{what}: hung at {at.Hand} swinging {at.SwingDegrees}° {(at.InHand ? "in the hand" : "at the hip")} (want {hand}, {swing}°, {(inHand ? "in the hand" : "at the hip")})");
                }
            }

            // Its foot stays off the ground: handle to foot is 0.30 of a person, the handle 1/16 down the painting.
            float foot = PailPlaceOf(Walker(FigurePose.Front, 0), true, tall).Hand.Y + (tall * PailTall * (1f - PailBail));
            if (foot >= -5f)
            {
                faults.Add($"the pail's foot is {-foot:F1} px above the feet of a person 100 tall (want 5+)");
            }

            // §5: the draw's key — a pail carrier's handle in the hand, and nobody else's.
            if (_world is not SimWorld world || world.Villagers.Count == 0)
            {
                faults.Add("no village to ask a villager of");
            }
            else
            {
                Villager founder = world.Villagers[0];
                FigureKey bare = Walker(FigurePose.Front, 0) with { Id = founder.Id };
                Dictionary<int, bool> pails = _pails;
                bool carrying, not;
                try
                {
                    _pails = new Dictionary<int, bool> { [founder.Id] = true };
                    carrying = WithThePail(bare, founder).Pail;
                    _pails = new Dictionary<int, bool>();
                    not = WithThePail(bare, founder).Pail;
                }
                finally
                {
                    _pails = pails;
                }

                if (!carrying || not)
                {
                    faults.Add($"the key: carrying water {carrying}, not {not} (want true, false)");
                }
            }

            return faults.Count == 0
                ? $"[widths] pail in hand: ✅ two paintings, 96×128 and mipmapped, water (#{water}) in the full one's mouth and wood in the empty one's; the hand held still on the handle toward, away and from the side (the arm swings without it); a busy hand — a load, paper, a tool, the cold — takes no handle; hung from the free hand, mirrored walking left, swinging 6° empty and 2.5° full on the step and still standing, at the hip when the hand is busy; its foot off the ground; a carrier's key holds the handle and nobody else's"
                : $"[widths] pail in hand: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] pail in hand: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}

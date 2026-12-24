using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The <c>oak look:</c> line's pass 8 (A598), Joe's answers to pass 7 at <c>5fe25f37</c>: a window dragged taller lengthens its paper,
/// never stretches it; and his four picks painted (A561) — the build bar's centrepiece in the smith's iron (A), the held build button a
/// lapis silk bookmark (4), the buttons' edge one line of ink, the cards' walnut thinner. Asked of the oak's theme, which the probe builds
/// in either look; nothing here is worn in the parchment. ⭐ And after it (A604), Joe's <i>"yes, thinner on those too"</i>: the tabs' walnut and
/// the held square's halved the same way.
/// </summary>
public partial class Main
{
    private static string TheOakPassEightStands(Theme oak, System.Collections.Generic.List<string> faults)
    {
        string t = UiLook.Type;

        // ---- the paper lengthened: the windows' patches, and the pieces laid for a window twice the master's height ----
        bool windows = oak.GetStylebox("panel", t) is PaintedPatch { Lengthens: true } && oak.GetStylebox("pause_sheet", t) is PaintedPatch { Lengthens: true }
            && oak.GetStylebox("card", t) is PaintedPatch { Lengthens: false } && oak.GetStylebox("log_rule", t) is PaintedPatch { Lengthens: false };
        if (!windows)
        {
            faults.Add("the windows' paper is not lengthened (or a card or the log's rule is)");
        }

        var pieces = PaintedPatch.Lengthened(840f, 1540f, 78f, 82f);
        bool laid = pieces.Count >= 4 && pieces[0].At == 0f && Mathf.IsEqualApprox(pieces[^1].At + pieces[^1].Tall, 1540f)
            && PaintedPatch.Lengthened(840f, 800f, 78f, 82f).Count == 0;
        float most = 0f;
        for (int i = 1; i < pieces.Count && laid; i++)
        {
            var (at, tall, from, over) = pieces[i];
            var before = pieces[i - 1];
            float ended = before.Over ? before.From : before.From + before.Tall; // the master row the piece before ended on
            float starts = over ? from + tall : from;
            laid = Mathf.IsEqualApprox(before.At + before.Tall, at) && Mathf.IsEqualApprox(ended, starts) && from >= 0f && from + tall <= 840f;
            most = Mathf.Max(most, tall);
        }

        if (!laid || most > 420f)
        {
            faults.Add($"a window 1,540 master px tall is laid in {pieces.Count} pieces that do not meet row to row, or end short of its foot");
        }

        // ---- his four picks, painted: each part's own mark where the old one had another ----
        static Color At(Theme theme, string part, int x, int y, bool icon, string? type = null)
        {
            Texture2D? texture = icon ? theme.GetIcon(part, UiLook.Type) : (theme.GetStylebox(part, type ?? UiLook.Type) as PaintedPatch)?.Texture;
            return OakPixels(texture) is { } image ? image.GetPixel(x, y) : Colors.Transparent;
        }

        static bool Lapis(Color c) => c.A > 0.8f && c.B > c.R + 0.25f;
        static bool Paper(Color c) => c.A > 0.9f && c.Luminance > 0.55f;

        Color silk = At(oak, "paper_held", 60, 20, true), oldBead = At(oak, "paper_held", 60, 140, true);
        Color rosette = At(oak, "crest", 170, 58, true), arch = At(oak, "crest", 120, 40, true); // open air beside the ring, where the arch stood
        string[] states = { "normal", "hover", "pressed" }; // the plaque, its hover's and its held's
        bool inked = states.All(s => Paper(At(oak, s, 8, 48, false, "Button")));
        bool thin = Paper(At(oak, "card", 15, 420, false)) && Lapis(At(oak, "card_selected", 19, 420, false));
        if (!Lapis(silk) || Lapis(oldBead) || rosette.A < 0.8f || rosette.Luminance > 0.45f || arch.A > 0.5f || !inked || !thin)
        {
            faults.Add($"his picks are not painted in: the bookmark {Lapis(silk)} (the old bead {Lapis(oldBead)}), the crest's iron rosette {rosette.A:F2} / {rosette.Luminance:F2} "
                + $"with no arch over it {arch.A:F2}, the buttons inked {inked}, the cards' walnut thin with its lapis bead {thin}");
        }

        // ---- the tabs and the held square, their walnut halved too (A604): wood still at the edge, and the paper (the square's lapis bead)
        // where the old rim, or the paper inside it, was ----
        static bool Walnut(Color c) => c.A > 0.9f && c.Luminance < 0.3f;

        string[] thick = new[] { "normal", "hover", "pressed" }.Where(s => !Walnut(At(oak, s, 5, 50, false, OakLook.TabVariation))
            || At(oak, s, 9, 50, false, OakLook.TabVariation) is not { A: > 0.9f, Luminance: > 0.4f }).Select(s => $"the {s} tab")
            .Concat(new[] { OakLook.SquareVariation, OakLook.SpeedVariation }.Where(v => !Walnut(At(oak, "pressed", 5, 44, false, v))
                || !Lapis(At(oak, "pressed", 9, 44, false, v))).Select(v => $"the held {v}")).ToArray();
        if (thick.Length > 0)
        {
            faults.Add($"the walnut is not the thinner one on {string.Join(", ", thick)}");
        }

        return $"the windows' paper lengthened ({pieces.Count} pieces for 1,540 of 840, row to row), the crest the smith's iron, the held button a bookmark, the buttons inked, the cards' walnut thin, the tabs' and the held square's with it";
    }
}

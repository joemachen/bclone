using Godot;

namespace Kith.Game;

/// <summary>
/// The interface's inks and papers (<c>ui-assets.md §1.4</c>, A113), by name: what every window, card, chart and mark is written and
/// drawn in. <see cref="OakLook"/> gives them their roles.
/// </summary>
/// <remarks>
/// ⭐ <b>Every text colour here is measured against the paper</b> (probe <c>ui contrast:</c> and <c>oak look:</c>, 4.5 : 1 at least,
/// Non-Negotiable §1.1): the palette's gold leaf is 2.1 : 1 on its own sheet, so an owed gift's words are a darkened gold,
/// and the leaf stays in the painting.
/// </remarks>
internal static class Inks
{
    // ---- the palette (ui-assets.md §1.4), and the darkened inks the words need ----
    /// <summary>The paper's own colour where the words stand: what <c>ui contrast:</c> reads every ink against.</summary>
    internal static readonly Color Sheet = new("#ead3a9");
    internal static readonly Color Ink = new("#2a2018");
    internal static readonly Color InkMuted = new("#503f2c"); // #5c4833 read 4.06 on A117's weathered paper
    /// <summary>
    /// A text box's hint (<i>Find a name</i>) on its cream field (A606): the muted ink thinned, 4.87 : 1 where a
    /// typed word is 12.87 — read, and plainly not typed. Unset, it was Godot's near-white, 1.05 : 1.
    /// </summary>
    internal static readonly Color FieldHint = InkMuted with { A = 0.8f };

    internal static readonly Color InkSoft = new("#4a3a2a");
    // ⚠️ The text inks are measured on the paper as painted, its darkest mottle and every frame's inner edge, at 5 : 1 or
    // more (ui contrast:, A116): on the flat colour alone they passed at 4.5 and read 3.2 under A116's first inked edges.
    internal static readonly Color InkDim = new("#503f30"); // #6b5640 4.30 (A113), #644f3c 4.65 (A116), #5c4837 4.05 on the weathered paper (A117)
    internal static readonly Color Rubric = new("#9b2d1f");
    internal static readonly Color RubricInk = new("#7b2318"); // the rubric as words: #9b2d1f 4.55 (A116), #8b281b 4.08 on the weathered paper (A117)
    internal static readonly Color VerdigrisInk = new("#264a21"); // the verdigris as words: #2f5a28 4.85 (A116), #2c5526 4.05 (A117)
    internal static readonly Color Lapis = new("#2a3f7b"); // the lapis as words (the log's buildings): #30488c read 4.06 on the weathered paper (A117)
    internal static readonly Color LapisFill = new("#30488c"); // the palette's lapis, for a mark rather than a word (hud.md §10)
    internal static readonly Color GoldInk = new("#553e0c"); // #6e5010 4.50 (A116), #61470e 4.09 on the weathered paper (A117)
    internal static readonly Color OchreInk = new("#62370c"); // #7a4510 4.72 (A116), #703f0e 4.10 (A117)

    /// <summary>The text roles and their colours, for the contrast probe — every one a word read on the paper.</summary>
    internal static readonly (string Role, Color Colour)[] Words =
    {
        ("text", Ink), ("text_faint", InkMuted), ("text_soft", InkSoft), ("text_hint", InkMuted), ("text_dim", InkDim),
        ("text_strong", Ink), ("working", VerdigrisInk), ("stopped", RubricInk), ("owed", GoldInk), ("held", Lapis),
        ("refused", RubricInk), ("saved", VerdigrisInk), ("known", VerdigrisInk), ("stamp", InkDim), ("log_death", RubricInk),
        ("log_life", VerdigrisInk), ("log_discovery", GoldInk), ("log_warning", OchreInk), ("log_building", Lapis),
        ("log_season", InkMuted), ("log_ordinary", Ink), ("warned", OchreInk),
    };

    /// <summary>The paper base the sheets are painted on (A124, `#e8dbc3`).</summary>
    internal static readonly Color Paper = new("#e8dbc3");

    /// <summary>Words on the rubric: the paper, a touch lighter.</summary>
    internal static readonly Color PaperWords = new("#f6ecd8");
}

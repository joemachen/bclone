using Godot;
using Kith.Sim.Core;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE MARKS YOU CLICK SHOW OVER THE LEAVES (A464, Joe: <i>"tobin should go under tree crowns like he does. bubbles should show
/// above tree crowns because they are a UI element"</i>, and *"i agree"* to the sick face counting as one). The painted canopy is
/// drawn over everyone (A36, his <i>"Everything under"</i>) and still is — Tobin, his team, the band and the people. What rose
/// above them was drawn with them and so went under too: the greeting bubble over Tobin or a waiting band (A453), Joe's sick
/// face over a sick house and over anyone ill out of doors (A321). They are the interface, not the world, so with the canopy
/// drawn they wait for it and come after (<see cref="DrawTheMarksOverTheLeaves"/>, called from <c>_Draw</c>); with no canopy
/// they draw where they always did, in the same order. View only, nothing kept or hashed.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Whether the canopy is drawn this frame, so the clickable marks wait until after it (the same test as <c>_Draw</c>'s).</summary>
    private bool MarksAfterTheCanopy => _paintedTrees && _treesShown;

    /// <summary>This frame's sick faces over people out of doors: where, and whether a remedy is beside — gathered in the people's pass.</summary>
    private readonly List<(Vector2 Face, bool Tended)> _sickOverHeads = new();

    /// <summary>
    /// The badges over buildings (A640), then the sick faces — over the people ill out of doors, then over the sick houses — and the greeting bubbles over them all.
    /// Called by the people's pass with no canopy, by <c>_Draw</c> after the canopy with one.
    /// </summary>
    private void DrawTheMarksOverTheLeaves(SimWorld world)
    {
        // ⭐ A640: the badges over buildings — under the faces, so an illness is never hidden by one.
        DrawTheBadges(world);
        if (PaintsPeople)
        {
            foreach ((Vector2 face, bool tended) in _sickOverHeads)
            {
                DrawTheSickFace(face);
                if (tended)
                {
                    DrawTheRemedyBeside(face);
                }
            }

            // ⭐ A321: the sick face over each house somebody lies sick in — over the people, so nobody walking past hides it.
            DrawTheSickFacesOverHouses(world);
        }

        // ⭐ A453: the greeting bubble over Tobin or the band while they wait — over the people and the sick faces.
        DrawTheGreetingBubbles(world);
        _sickOverHeads.Clear();
    }

    /// <summary>
    /// The probe's line (A464): with the painted canopy drawn the marks you click wait for it, so they come over the leaves;
    /// with the trees off, or with the plain map, they draw with the people as they always did. The tick put back as it was.
    /// ⚠️ It holds the rule, not <c>_Draw</c>'s call — no probe draws a frame; a film on a copy of Joe's save is that proof.
    /// </summary>
    private string TheMarksOverTheLeavesHold()
    {
        bool wasOn = _watercolour, wasShown = _treesShown;
        var faults = new List<string>();
        try
        {
            foreach ((string how, bool watercolour, bool trees, bool want) in new[]
            {
                ("painted, the trees drawn", true, true, true),
                ("painted, the trees off", true, false, false),
                ("the plain map", false, true, false),
            })
            {
                ShowWatercolour(watercolour);
                ShowTrees(trees);
                if (MarksAfterTheCanopy != want)
                {
                    faults.Add($"{how}: the marks are drawn {(MarksAfterTheCanopy ? "after the canopy" : "with the people")} (want {(want ? "after the canopy" : "with the people")})");
                }
            }
        }
        finally
        {
            ShowWatercolour(wasOn);
            ShowTrees(wasShown);
        }

        return faults.Count == 0
            ? "[widths] marks over the leaves: ✅ with the painted trees drawn the greeting bubbles and the sick faces wait for the canopy and come over it; with the trees off, or the plain map, they draw with the people (A464)"
            : $"[widths] marks over the leaves: ⛔ {string.Join("; ", faults)}";
    }
}

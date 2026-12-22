using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>heap tags:</c> line (A516, <c>specs/heap-tags.md §4</c>) — every expectation named from the spec, never read back
/// from the code's own tables (art traps 17, 25). Printed with the people's lines, after <c>materials:</c>. ⚠️ It holds the rules —
/// the draw order, the leaves' reach, the grouping, the tag's place — not <c>_Draw</c>'s calls: no probe draws a frame (D340); the
/// window on a copy of Joe's Ravenscar is that proof.
/// </remarks>
public partial class VillageMap
{
    private string TheHeapTagsHold()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool ok, string what)
            {
                if (!ok)
                {
                    faults.Add(what);
                }
            }

            // §2: with the canopy drawn the piles go under it and the marks after it; with none, both before, as always.
            Want(HeapsBeforeTheCanopy(true) == (true, false), $"with the canopy, piles first {HeapsBeforeTheCanopy(true).Piles}, marks first {HeapsBeforeTheCanopy(true).Marks} (want the piles under the leaves, the marks over them)");
            Want(HeapsBeforeTheCanopy(false) == (true, true), "with no canopy the heaps do not draw where they always did");

            // §2: the leaves may hide a pile beside a wood, or on one; not one two tiles out in the open, nor one diagonally two off.
            bool WoodAt(GridPos t) => t == new GridPos(1, 0) || t == new GridPos(10, 10) || t == new GridPos(22, 22);
            bool beside = UnderTheLeaves(new Vector2(0f, 0f), WoodAt), on = UnderTheLeaves(new Vector2(10f, 10.2f), WoodAt);
            bool open = UnderTheLeaves(new Vector2(-1f, 0f), WoodAt), diagonal = UnderTheLeaves(new Vector2(20f, 20f), WoodAt);
            Want(beside && on && !open && !diagonal, $"a pile beside a wood {(beside ? "hidden" : "open")}, on one {(on ? "hidden" : "open")}, two out {(open ? "hidden" : "open")}, two diagonally {(diagonal ? "hidden" : "open")} (want the first two hidden, the last two open)");

            // §2: one tag a tile the leaves hide, every good on it once with its whole amount, in the piles' order; none for an open tile.
            GroundStack Heap(int x, Goods g, int n) => new() { Position = new GridPos(x, 0), Goods = g, Amount = n };
            var piles = new List<(GroundStack, Rect2)>
            {
                (Heap(3, Goods.Roots, 741), new Rect2(100, 100, 20, 14)),
                (Heap(3, Goods.Nuts, 137), new Rect2(100, 80, 18, 14)),
                (Heap(5, Goods.Logs, 4), new Rect2(300, 100, 10, 10)),
                (Heap(3, Goods.Roots, 9), new Rect2(122, 100, 8, 8)),
                (Heap(7, Goods.Fish, 2453), new Rect2(500, 100, 24, 16)),
            };
            List<HeapTag> tags = HeapTagsOf(piles, box => box.Position.X != 300);
            HeapTag? hut = tags.FirstOrDefault(t => t.Tile == new GridPos(3, 0));
            Want(tags.Count == 2 && hut is not null && tags.All(t => t.Tile != new GridPos(5, 0)), $"{tags.Count} tags (want two: the two hidden tiles, none for the open one)");
            Want(hut is not null && hut.Goods.Count == 2 && hut.Goods[0] == (Goods.Roots, 750) && hut.Goods[1] == (Goods.Nuts, 137),
                $"the hut's tag reads {(hut is null ? "nothing" : string.Join(", ", hut.Goods.Select(g => $"{g.Amount} {g.Goods}")))} (want 750 Roots, 137 Nuts — each good once, its heaps summed, in order)");
            Want(hut is not null && hut.Piles == new Rect2(100, 80, 30, 34), $"the hut's tag hangs from {hut?.Piles} (want every pile on the tile, 100,80 30×34)");

            // §3: beside its piles, never over them; to the right, flipped left at the right edge; inside the view top and bottom; wider for
            // a wider figure.
            var view = new Vector2(1000f, 700f);
            Rect2 tagRect = HeapTagRect(new Rect2(400, 300, 40, 30), 90f, view);
            Rect2 atEdge = HeapTagRect(new Rect2(940, 300, 40, 30), 90f, view);
            Rect2 atTop = HeapTagRect(new Rect2(400, 0, 40, 10), 90f, view);
            Want(!tagRect.Intersects(new Rect2(400, 300, 40, 30)) && tagRect.Position.X > 440f && !atEdge.Intersects(new Rect2(940, 300, 40, 30)) && atEdge.End.X < 940f && atTop.Position.Y >= 4f,
                $"the tag at {tagRect}, at the right edge {atEdge}, at the top {atTop} (want beside the piles, right of them, left at the edge, inside the view)");
            bool onScreen = HeapTagShows(new Rect2(990, 690, 30, 30), view), offAbove = HeapTagShows(new Rect2(400, -60, 40, 30), view), offRight = HeapTagShows(new Rect2(1010, 300, 40, 30), view);
            Want(onScreen && !offAbove && !offRight, $"a tag shows for piles part on screen {onScreen}, above the view {offAbove}, right of it {offRight} (want only the first: no tag pinned to the edge for piles out of sight)");
            Want(HeapTagCell(40f) > HeapTagCell(10f) && HeapTagCell(10f) >= HeapTagIconPixels, "a tag's cell does not fit its icon and its figure");

            // §3: the icons the Ravenscar tag draws are there to draw (forage, nuts, roots, fish).
            string[] want = { "forage", "nuts", "roots", "fish" };
            string[] missing = want.Where(n => UiIcons.Find("goods", n) is null).ToArray();
            Want(missing.Length == 0, $"no icon to draw for {string.Join(", ", missing)}");
            if (_world is SimWorld world)
            {
                Want(world.GoodsCatalog.NameOf(Goods.Produce) == "forage", $"forage is named {world.GoodsCatalog.NameOf(Goods.Produce)} in the catalogue, so its icon is not found");
            }

            // ⭐ Joe's Larkspur (2026-12-21): a click on a tag is the tag's — the tile of its piles, the tag drawn last where two overlap,
            // and nothing a pixel outside. Posed on the drawn list and put back; the click's order (the tag before the band, the carter,
            // the people, the heaps and the building) is `_GuiInput`'s.
            var keptTags = new List<(GridPos, Rect2)>(_heapTagsDrawn);
            try
            {
                _heapTagsDrawn.Clear();
                _heapTagsDrawn.Add((new GridPos(3, 0), new Rect2(200, 200, 60, 40)));
                _heapTagsDrawn.Add((new GridPos(9, 4), new Rect2(240, 220, 60, 40)));
                GridPos? first = HeapTagUnder(new Vector2(210, 210)), both = HeapTagUnder(new Vector2(250, 230)), outside = HeapTagUnder(new Vector2(199, 199));
                Want(first == new GridPos(3, 0) && both == new GridPos(9, 4) && outside is null,
                    $"a click on a tag opens {first?.ToString() ?? "nothing"}, on two overlapping {both?.ToString() ?? "nothing"}, a pixel outside {outside?.ToString() ?? "nothing"} (want 3,0; 9,4 — the one drawn on top; nothing)");
            }
            finally
            {
                _heapTagsDrawn.Clear();
                _heapTagsDrawn.AddRange(keptTags);
            }

            return faults.Count == 0
                ? $"[widths] heap tags: ✅ a click on a tag opens its piles, the top one where two overlap, nothing outside; with the canopy the piles lie under the leaves, the carcass, the well's reach and the fire's seals over them; a pile beside a wood or on one is hidden, one two tiles out is not; one tag a hidden tile, each good once with its heaps summed (750 roots, 137 nuts), none for an open tile; the tag beside its piles, left at the right edge, inside the view, and none for piles out of sight; the forage, nut, root and fish icons there"
                : $"[widths] heap tags: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] heap tags: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}

using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ GOODS ON THE GROUND LIE UNDER THE LEAVES, AND A TAG OVER THEM SAYS WHAT LIES THERE (A516, <c>specs/heap-tags.md</c>; Joe, of
/// his Ravenscar forager's hut: <i>"the forage on the ground should be below the canopies of trees - is there a better, different,
/// novel, or innovative way we can tell the player that those goods are on the ground?"</i>, and of A514's three mocks, <i>"B"</i>).
/// Since A159 (his call 4) the piles were drawn after the painted canopy, so a full store's overflow could always be found — and so
/// they lay on the leaves. Now, with the canopy drawn, they are drawn with the buildings, under it, and where the leaves may hide
/// them a small parchment tag over the canopy, on a string down to them, carries each good's woodcut icon and how much lies there:
/// the interface, like the greeting bubbles over the crowns (A464), never the world. The marks drawn with the heaps — a carcass,
/// the well's reach, the fire's seals — still wait for the canopy, as they did. With no canopy, everything as it was, to the byte.
/// View only: nothing is kept, stored or hashed; the tags are grouped from the piles this frame already lays out.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The piles drawn this frame and where (filled by the piles' pass, read by the tags after the canopy) (A516).</summary>
    private readonly List<(GroundStack Heap, Rect2 Box)> _pilesDrawn = new();

    /// <summary>
    /// The tags drawn this frame and the tile each is tied to — what a click is asked against (Joe's Larkspur, 2026-12-21: a click
    /// on a tag went through it to the ground). Cleared at the top of each draw; filled as each tag is drawn, never worked out apart.
    /// </summary>
    private readonly List<(GridPos Tile, Rect2 Box)> _heapTagsDrawn = new();

    /// <summary>The tile of the piles a tag drawn at <paramref name="screen"/> is tied to — the last drawn, which is on top — or null.</summary>
    private GridPos? HeapTagUnder(Vector2 screen)
    {
        for (int i = _heapTagsDrawn.Count - 1; i >= 0; i--)
        {
            if (_heapTagsDrawn[i].Box.HasPoint(screen))
            {
                return _heapTagsDrawn[i].Tile;
            }
        }

        return null;
    }

    /// <summary>How near a wooded tile's centre must be to a pile's centre, in tiles, for its crown to reach over it (A516) — a painted
    /// crown reaches about 1.6 tiles off its tile (A462), most of its leaves well inside that.</summary>
    internal const float LeavesReach = 1.3f;

    /// <summary>The tag's icon, on screen at every zoom as the greeting bubble is (A516).</summary>
    internal const float HeapTagIconPixels = 22f;

    /// <summary>The tag's figures' size, and the gap between the piles and the tag, in screen pixels (A516).</summary>
    internal const int HeapTagFigurePixels = 13;

    internal const float HeapTagGap = 14f;

    /// <summary>
    /// Pure: which passes draw the ground's heaps before the canopy — the piles, and the marks drawn with them (A516). With the canopy
    /// drawn the piles go under it and the marks after it; with none, both where they always were. <c>_Draw</c> draws by this rule.
    /// </summary>
    internal static (bool Piles, bool Marks) HeapsBeforeTheCanopy(bool canopyDrawn) => (true, !canopyDrawn);

    /// <summary>Pure: whether the leaves may hide a pile whose centre is <paramref name="at"/> (tiles) — a wooded tile within <see cref="LeavesReach"/>.</summary>
    internal static bool UnderTheLeaves(Vector2 at, Func<GridPos, bool> wooded)
    {
        int cx = Mathf.RoundToInt(at.X), cy = Mathf.RoundToInt(at.Y);
        for (int y = cy - 2; y <= cy + 2; y++)
        {
            for (int x = cx - 2; x <= cx + 2; x++)
            {
                if (at.DistanceTo(new Vector2(x, y)) <= LeavesReach && wooded(new GridPos(x, y)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>One tag: its tile's piles' bounds on screen, and each good lying there with how much, in the piles' order.</summary>
    internal sealed record HeapTag(GridPos Tile, Rect2 Piles, List<(Goods Goods, int Amount)> Goods);

    /// <summary>
    /// Pure: the tags for this frame's piles (A516) — one a tile whose piles the leaves may hide (<paramref name="hidden"/>, asked of
    /// each pile's box), every good on it once with its amount. A tile the leaves leave open gets none: the piles show for themselves.
    /// </summary>
    internal static List<HeapTag> HeapTagsOf(IReadOnlyList<(GroundStack Heap, Rect2 Box)> piles, Func<Rect2, bool> hidden)
    {
        var tags = new List<HeapTag>();
        var byTile = new Dictionary<GridPos, int>();
        var hiddenTiles = new HashSet<GridPos>();
        foreach ((GroundStack heap, Rect2 box) in piles)
        {
            if (hidden(box))
            {
                hiddenTiles.Add(heap.Position);
            }
        }

        foreach ((GroundStack heap, Rect2 box) in piles)
        {
            if (!hiddenTiles.Contains(heap.Position))
            {
                continue;
            }

            if (!byTile.TryGetValue(heap.Position, out int i))
            {
                byTile[heap.Position] = i = tags.Count;
                tags.Add(new HeapTag(heap.Position, box, new List<(Goods, int)>()));
            }

            HeapTag tag = tags[i];
            int k = tag.Goods.FindIndex(g => g.Goods == heap.Goods);
            if (k < 0)
            {
                tag.Goods.Add((heap.Goods, heap.Amount));
            }
            else
            {
                tag.Goods[k] = (heap.Goods, tag.Goods[k].Amount + heap.Amount);
            }

            tags[i] = tag with { Piles = tag.Piles.Merge(box) };
        }

        return tags;
    }

    /// <summary>Pure: whether a tag shows — only while some of its piles are on screen, so no tag is ever pinned to the view's edge
    /// for piles scrolled out of it (A516; the first window showed the hut's tag hanging in a corner over the river).</summary>
    internal static bool HeapTagShows(Rect2 piles, Vector2 view) => new Rect2(Vector2.Zero, view).Intersects(piles);

    /// <summary>Pure: a tag's cell width for a figure <paramref name="figureWide"/> pixels wide — the icon or the figure, whichever is wider, and a margin.</summary>
    internal static float HeapTagCell(float figureWide) => Mathf.Max(HeapTagIconPixels, figureWide) + 8f;

    /// <summary>
    /// Pure: where a tag lies (A516) — beside its piles, to the right and level with them, or to the left where the right would run off
    /// <paramref name="view"/>; never over the piles it names, and kept inside the view top and bottom.
    /// </summary>
    internal static Rect2 HeapTagRect(Rect2 piles, float wide, Vector2 view)
    {
        float high = HeapTagIconPixels + HeapTagFigurePixels + 9f;
        float x = piles.End.X + HeapTagGap;
        if (x + wide > view.X - 4f && piles.Position.X - HeapTagGap - wide >= 4f)
        {
            x = piles.Position.X - HeapTagGap - wide;
        }

        float y = Mathf.Clamp(piles.GetCenter().Y - (high / 2f), 4f, Mathf.Max(4f, view.Y - high - 4f));
        return new Rect2(x, y, wide, high);
    }

    /// <summary>
    /// ⭐ THE PLAYER'S SWITCH FOR THE TAGS (A518; Joe, of A516's tags in his Ravenscar: <i>"it's a settings toggle on/off for all of
    /// the 'resources on the ground' alerts. yes, lets do that."</i>). Settings' <i>tag goods on the ground under the trees</i> tick
    /// (<c>heap_tags</c>), on by default so a full store's overflow can still be found under the leaves (A159's reason) — his to
    /// overrule. A view preference, kept in the player's settings file with the other ticks, never in the sim or the save. Off, no
    /// tag is drawn; the piles stay where they lie, under the leaves.
    /// </summary>
    private bool _showHeapTags = true;

    /// <summary>Whether the tags over the leaves are drawn (A518).</summary>
    public bool HeapTagsShown => _showHeapTags;

    /// <summary>Show or hide every tag over the leaves (A518) — the Settings tick's handler.</summary>
    public void ShowHeapTags(bool on)
    {
        _showHeapTags = on;
        QueueRedraw();
    }

    /// <summary>The tags to draw for <paramref name="piles"/> (A518): <see cref="HeapTagsOf"/>'s, or none while the player has them
    /// off. The draw asks this, so the probe asks what the draw is given.</summary>
    internal List<HeapTag> HeapTagsToDraw(IReadOnlyList<(GroundStack Heap, Rect2 Box)> piles, Func<Rect2, bool> hidden) =>
        _showHeapTags ? HeapTagsOf(piles, hidden) : new List<HeapTag>();

    /// <summary>
    /// A tag's paper, its ink, its string's ink and what its goods' pictures are drawn × (A645; Joe, of the tags left dark by night when
    /// the greeting bubbles were lifted: <i>"Yes, brighten them"</i>): a bubble's own (<see cref="BubbleInks"/>), so by night as bright
    /// as a badge, and by day what they were. Its shadow lies on the valley and goes dark with it.
    /// </summary>
    internal (Color Paper, Color Ink, Color String, Color Picture) HeapTagInks =>
        (BubbleInks.Paper, BubbleInks.Ink, BubbleInks.Ink with { A = 0.8f }, MarkTint);

    /// <summary>The tags over the leaves for the piles drawn under them this frame (A516). Called after the canopy.</summary>
    private void DrawTheHeapTags()
    {
        SimWorld world = _world!;
        List<HeapTag> tags = HeapTagsToDraw(_pilesDrawn, box => UnderTheLeaves(ToTile(box.GetCenter()), IsWoodland));
        if (tags.Count == 0)
        {
            return;
        }

        Font font = GetThemeDefaultFont();
        (Color paper, Color ink, Color twine, Color picture) = HeapTagInks;
        foreach (HeapTag tag in tags)
        {
            if (!HeapTagShows(tag.Piles, Size))
            {
                continue;
            }

            var figures = tag.Goods.Select(g => g.Amount.Grouped()).ToList();
            var cells = figures.Select(f => HeapTagCell(font.GetStringSize(f, HorizontalAlignment.Left, -1f, HeapTagFigurePixels).X)).ToList();
            Rect2 r = HeapTagRect(tag.Piles, cells.Sum() + 8f, Size);
            _heapTagsDrawn.Add((tag.Tile, r));

            // The string from the piles to the tag, knotted on the near pile.
            bool right = r.Position.X >= tag.Piles.End.X;
            var knot = new Vector2(right ? tag.Piles.End.X - (tag.Piles.Size.X * 0.2f) : tag.Piles.Position.X + (tag.Piles.Size.X * 0.2f), tag.Piles.GetCenter().Y);
            var hook = new Vector2(right ? r.Position.X : r.End.X, r.GetCenter().Y);
            DrawLine(knot, hook, twine, 1.5f, true);
            DrawCircle(knot, 2.5f, twine);

            DrawRect(new Rect2(r.Position + new Vector2(2f, 3f), r.Size), BubbleShadow);
            DrawRect(r, paper);
            DrawRect(r, ink, filled: false, width: 1.5f);
            float x = r.Position.X + 4f;
            for (int i = 0; i < tag.Goods.Count; i++)
            {
                (Goods goods, int _) = tag.Goods[i];
                var iconAt = new Vector2(x + ((cells[i] - HeapTagIconPixels) / 2f), r.Position.Y + 3f);
                if (UiIcons.Find("goods", world.GoodsCatalog.NameOf(goods)) is Texture2D icon)
                {
                    DrawTextureRect(icon, new Rect2(iconAt, new Vector2(HeapTagIconPixels, HeapTagIconPixels)), tile: false, modulate: picture);
                }
                else
                {
                    DrawRect(new Rect2(iconAt + new Vector2(5f, 5f), new Vector2(HeapTagIconPixels - 10f, HeapTagIconPixels - 10f)), GoodsPalette.ColourOf(goods) * picture);
                }

                float figureWide = font.GetStringSize(figures[i], HorizontalAlignment.Left, -1f, HeapTagFigurePixels).X;
                DrawString(font, new Vector2(x + ((cells[i] - figureWide) / 2f), r.Position.Y + 3f + HeapTagIconPixels + HeapTagFigurePixels - 1f),
                    figures[i], HorizontalAlignment.Left, -1f, HeapTagFigurePixels, ink);
                x += cells[i];
            }
        }
    }
}

using Godot;

namespace Kith.Game;

/// <summary>A thing painted on the yard sheet (A562, <c>larkspur-art.md §3</c>).</summary>
internal enum YardThing
{
    Log,
    Ladder,
    Planks,
    Firewood,
    Sawhorse,
    ChoppingBlock,
    Stump,
    Crate,
    Barrel,
    Sack,
    Stone,
    Cloth,
}

/// <remarks>
/// ⭐⭐ THE YARD THINGS PAINTED (A562; Joe's Larkspur pick, <i>"All as recommended"</i>: the yard things after the trunk and the
/// berries; <c>larkspur-art.md §3</c>). One Photoshop sheet, <c>textures/buildings/yard_things.png</c>, 1024 square, holds the
/// things every yard is made of — the log, the ladder, planks, firewood, the sawhorse, the chopping block, a stump, a crate, a
/// barrel, a sack, a stone and a hung cloth — each in its own box, seen from above, lit from the upper left. A yard lays each as
/// one textured quad in its building's frame (a roof material of its own, <see cref="RoofMaterial.YardThings"/>, so it rides
/// A85's runs and is laid once with the building, never a frame), turned with the thing, its soft shade still the yard's. A sack,
/// a stone and a cloth are painted pale and tinted by the colour the yard gives them (a textured face is its colour × the
/// painting). Yards are drawn only with the watercolour on, so there is no drawn twin to fall back to.
/// </remarks>
public partial class VillageMap
{
    internal const string YardThingsAt = "res://textures/buildings/yard_things.png";

    /// <summary>The sheet's side, in pixels; every box is in these.</summary>
    internal const float YardSheet = 1024f;

    /// <summary>Each thing is painted inside its box less this many pixels a side, so the mipmaps never bleed one into the next.</summary>
    internal const float YardThingMargin = 8f;

    /// <summary>The firewood box holds fifteen split pieces; a shorter stack shows the first so many whole (§3).</summary>
    internal const int FirewoodPieces = 15;

    /// <summary>Each thing's box on the sheet, in pixels: x, y, width, height.</summary>
    internal static Rect2 YardThingBox(YardThing thing) => thing switch
    {
        YardThing.Log => new Rect2(0, 0, 512, 128),
        YardThing.Ladder => new Rect2(512, 0, 512, 128),
        YardThing.Planks => new Rect2(0, 128, 512, 192),
        YardThing.Firewood => new Rect2(512, 128, 512, 192),
        YardThing.Sawhorse => new Rect2(0, 320, 512, 256),
        YardThing.ChoppingBlock => new Rect2(512, 320, 256, 256),
        YardThing.Stump => new Rect2(768, 320, 256, 256),
        YardThing.Crate => new Rect2(0, 576, 256, 256),
        YardThing.Barrel => new Rect2(256, 576, 256, 256),
        YardThing.Sack => new Rect2(512, 576, 256, 256),
        YardThing.Stone => new Rect2(0, 832, 192, 192),
        _ => new Rect2(192, 832, 192, 192),
    };

    /// <summary>A tint for a pale painting: the yard's colour a little toward white, as the drawn shape's wash was.</summary>
    private static Color Lighter(Color colour) => colour.Lerp(Colors.White, 0.15f) with { A = 1f };

    /// <summary>
    /// Pure: <paramref name="thing"/> painted as one quad about <paramref name="at"/> (local tiles), its painted part
    /// <paramref name="halfLong"/> by <paramref name="halfShort"/> along and across <paramref name="turn"/>, tinted by
    /// <paramref name="tint"/> (white: as painted). <paramref name="share"/> of the box's width from its left is shown (the firewood).
    /// </summary>
    private static void PaintedThing(YardKit k, string part, YardThing thing, Vector2 at, float halfLong, float halfShort, float turn, Color? tint = null, float share = 1f)
    {
        Rect2 box = YardThingBox(thing);
        float width = box.Size.X * share;
        float innerW = width - (share < 1f ? YardThingMargin : 2f * YardThingMargin), innerH = box.Size.Y - (2f * YardThingMargin);
        float hx = halfLong * width / innerW, hy = halfShort * box.Size.Y / innerH;

        // The quad's middle is the box's (or, cut short, the shown part's): the painted part is centred in what is shown.
        float shift = share < 1f ? (YardThingMargin / 2f) * (2f * halfLong / innerW) : 0f;
        Vector2 middle = Tn(at, -shift, 0f, turn);
        Vector2[] corners = { Tn(middle, -hx, -hy, turn), Tn(middle, hx, -hy, turn), Tn(middle, hx, hy, turn), Tn(middle, -hx, hy, turn) };
        float u0 = box.Position.X / YardSheet, u1 = (box.Position.X + width) / YardSheet;
        float v0 = box.Position.Y / YardSheet, v1 = box.End.Y / YardSheet;
        Vector2[] uvs = { new(u0, v0), new(u1, v0), new(u1, v1), new(u0, v1) };
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, k.On(corners), tint ?? Colors.White, RoofMaterial.YardThings, uvs));
    }

    /// <summary>
    /// The probe's <c>yard things:</c> line (A562): the sheet there, 1024 square and mipmapped, the material that draws it; every box
    /// inside the sheet and none over another; a crate one textured quad on the crate's box, as wide as deep, about where it stands,
    /// in the yard things' material; a short firewood stack shows whole pieces from the box's left, the full stack the whole box; a
    /// sack and a stone tinted by their colour; an open barrel its contents over the lid, a lidded one the quad alone.
    /// </summary>
    internal string TheYardThingsHold()
    {
        var faults = new List<string>();
        CanvasTexture? held = RoofTextureOf(RoofMaterial.YardThings);
        Texture2D? sheet = held?.DiffuseTexture;
        if (sheet is null || sheet.ResourcePath != YardThingsAt || sheet.GetWidth() != 1024 || sheet.GetHeight() != 1024 || sheet.GetImage() is not Image { } image || !image.HasMipmaps())
        {
            faults.Add($"the sheet is {(sheet is null ? "missing" : $"{sheet.ResourcePath}, {sheet.GetWidth()} × {sheet.GetHeight()}, mipmaps {sheet.GetImage()?.HasMipmaps()}")}, want {YardThingsAt}, 1024 square, mipmapped");
        }

        YardThing[] all = System.Enum.GetValues<YardThing>();
        var sheetRect = new Rect2(0, 0, YardSheet, YardSheet);
        foreach (YardThing a in all)
        {
            if (!sheetRect.Encloses(YardThingBox(a)))
            {
                faults.Add($"the {a}'s box runs off the sheet");
            }

            foreach (YardThing b in all.Where(b => b > a))
            {
                if (YardThingBox(a).Intersects(YardThingBox(b)))
                {
                    faults.Add($"the {a}'s box and the {b}'s overlap");
                }
            }
        }

        var frame = new RoofFrame(new Vector2(10f, 10f), 0, 1f);
        List<RoofPiece> Laid(System.Action<YardKit> draw)
        {
            var pieces = new List<RoofPiece>();
            draw(new YardKit(pieces, frame));
            return pieces;
        }

        Rect2 Uv(RoofPiece p) => new Rect2(p.Uvs![0] * YardSheet, (p.Uvs[2] - p.Uvs[0]) * YardSheet);

        List<RoofPiece> crate = Laid(k => Crate(k, "crate", new Vector2(0.5f, 0.25f), 0.3f));
        RoofPiece? c = crate.Count == 1 ? crate[0] : null;
        if (c is null || c.Kind != RoofPieceKind.Textured || c.Material != RoofMaterial.YardThings || c.Points.Length != 4 || c.Uvs is null
            || !Uv(c).IsEqualApprox(YardThingBox(YardThing.Crate)) || Mathf.Abs(c.Points[0].DistanceTo(c.Points[1]) - c.Points[1].DistanceTo(c.Points[2])) > 1e-4f
            || CentreOf(c.Points).DistanceTo(frame.At(new Vector2(0.5f, 0.25f))) > 1e-4f || c.Colour != Colors.White)
        {
            faults.Add($"a crate laid {crate.Count} pieces ({c?.Kind}, {c?.Material}, uv {(c?.Uvs is null ? "none" : Uv(c).ToString())}) — want one white textured quad on the crate's box, square, where it stands");
        }

        Rect2 wood = YardThingBox(YardThing.Firewood);
        float perPiece = (wood.Size.X - (2f * YardThingMargin)) / FirewoodPieces;
        RoofPiece? shortStack = Laid(k => Firewood(k, "firewood", Vector2.Zero, 0f, 0.6f, 1)).SingleOrDefault();
        RoofPiece? fullStack = Laid(k => Firewood(k, "firewood", Vector2.Zero, 0f, 2f, 4)).SingleOrDefault();
        float shownPieces = shortStack?.Uvs is null ? -1f : ((Uv(shortStack).Size.X - YardThingMargin) / perPiece);
        if (shortStack?.Uvs is null || Uv(shortStack).Position.X != wood.Position.X || shownPieces < 2f || Mathf.Abs(shownPieces - Mathf.Round(shownPieces)) > 1e-3f || shownPieces >= FirewoodPieces
            || fullStack?.Uvs is null || !Uv(fullStack).IsEqualApprox(wood))
        {
            faults.Add($"firewood shows {shownPieces} pieces from {(shortStack?.Uvs is null ? "nothing" : Uv(shortStack).ToString())} for a short stack, {(fullStack?.Uvs is null ? "nothing" : Uv(fullStack).ToString())} for a full one (want whole pieces from the box's left; the whole box)");
        }

        var burlap = new Color("#d2bc8e");
        RoofPiece? sack = Laid(k => Sack(k, "sack", Vector2.Zero, 0f, burlap)).SingleOrDefault();
        RoofPiece? stone = Laid(k => Stones(k, "stone", Vector2.Zero, 1, 3, 0.1f, YardStone, 0.1f)).SingleOrDefault();
        if (sack is null || !Uv(sack).IsEqualApprox(YardThingBox(YardThing.Sack)) || !sack.Colour.IsEqualApprox(Lighter(burlap))
            || stone is null || !Uv(stone).IsEqualApprox(YardThingBox(YardThing.Stone)) || !stone.Colour.IsEqualApprox(Lighter(YardStone)))
        {
            faults.Add($"a sack tinted {sack?.Colour}, a stone {stone?.Colour} (want {Lighter(burlap)} and {Lighter(YardStone)}, each on its box)");
        }

        List<RoofPiece> open = Laid(k => Barrel(k, "barrel", Vector2.Zero, 0.1f, CutStone)), lidded = Laid(k => Barrel(k, "barrel", Vector2.Zero, 0.1f));
        if (lidded.Count != 1 || lidded[0].Kind != RoofPieceKind.Textured || open.Count != 2 || open[1].Kind != RoofPieceKind.Fill || open[1].Colour != CutStone)
        {
            faults.Add($"a lidded barrel laid {lidded.Count} pieces, an open one {open.Count} (want the quad; the quad and its contents over it)");
        }

        return faults.Count == 0
            ? "[widths] yard things: ✅ the sheet painted, 1024 square, mipmapped, its 12 boxes apart; a crate one white quad on its box, square, where it stands; firewood whole pieces from the left, the full stack the box; a sack and a stone tinted; an open barrel's contents over its lid"
            : "[widths] yard things: ⛔ " + string.Join("; ", faults);
    }
}

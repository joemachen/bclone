using Godot;

namespace Kith.Game;

/// <summary>A thing painted on the work yards' sheet (A646, A647; <c>awaiting-paint.md §8</c>).</summary>
internal enum WorkThing
{
    HideFrame,
    Hide,
    HayRick,
    Charcoal,
    Grindstone,
    Iron,
    SeedlingBed,
    Dock,
    Boat,
    Trough,
    Net,
    Tools,
    LongRack,
    ShortRack,
    Barrow,
    FullBarrow,
    Basket,
    Berries,
    Mushrooms,
    Greens,
    Creels,
    Meat,
    Fish,
    Herbs,
    Chips,
}

/// <remarks>
/// ⭐⭐ WHAT STANDS IN THE YARDS OF MOST VILLAGES, PAINTED (A647; Joe's <i>"A for all"</i> to the mocks of A646; <c>awaiting-paint.md §8</c>):
/// a woodcutter's and a carpenter's chips; a hunter's hide on its frame and joints on their rack; a forager's baskets and herbs; a
/// forester's seedlings; a fisher's net, creels, fish, dock and boat; a smith's charcoal, grindstone and iron; a farm's tools and barrow,
/// a quarry's barrow of cut stone; a barn's rick; a trough. Each laid as one textured quad in its building's frame with the rest of the
/// yard, once, never a frame. Drawn only with the watercolour on, so there is no drawn twin to fall back to.
/// </remarks>
public partial class VillageMap
{
    internal const string WorkThingsAt = "res://textures/buildings/work_things.png";

    /// <summary>The work things' sheet, its side in pixels.</summary>
    internal const float WorkSheet = 1024f;

    /// <summary>Each thing's box on the sheet, in its pixels.</summary>
    internal static Rect2 WorkThingBox(WorkThing thing) => thing switch
    {
        WorkThing.HideFrame => new Rect2(0, 0, 220, 220),
        WorkThing.Hide => new Rect2(220, 0, 220, 220),
        WorkThing.HayRick => new Rect2(440, 0, 280, 280),
        WorkThing.Charcoal => new Rect2(720, 0, 160, 160),
        WorkThing.Grindstone => new Rect2(880, 0, 144, 144),
        WorkThing.Iron => new Rect2(720, 160, 200, 120),
        WorkThing.SeedlingBed => new Rect2(0, 280, 320, 120),
        WorkThing.Dock => new Rect2(320, 280, 400, 144),
        WorkThing.Boat => new Rect2(720, 280, 304, 120),
        WorkThing.Trough => new Rect2(320, 424, 240, 88),
        WorkThing.Net => new Rect2(560, 424, 200, 128),
        WorkThing.Tools => new Rect2(760, 400, 240, 128),
        WorkThing.LongRack => new Rect2(0, 552, 280, 104),
        WorkThing.ShortRack => new Rect2(280, 552, 180, 104),
        WorkThing.Barrow => new Rect2(460, 552, 220, 120),
        WorkThing.FullBarrow => new Rect2(680, 552, 220, 120),
        WorkThing.Basket => new Rect2(0, 672, 112, 112),
        WorkThing.Berries => new Rect2(112, 672, 112, 112),
        WorkThing.Mushrooms => new Rect2(224, 672, 112, 112),
        WorkThing.Greens => new Rect2(336, 672, 112, 112),
        WorkThing.Creels => new Rect2(448, 672, 176, 128),
        WorkThing.Meat => new Rect2(624, 672, 64, 100),
        WorkThing.Fish => new Rect2(688, 672, 64, 100),
        WorkThing.Herbs => new Rect2(752, 672, 64, 100),
        _ => new Rect2(832, 672, 160, 160),
    };

    /// <summary>One of the work things about <paramref name="at"/>, <paramref name="perTile"/> of the sheet's pixels to a tile.</summary>
    private static void WorkQuad(YardKit k, string part, WorkThing thing, Vector2 at, float turn, float perTile)
    {
        Rect2 box = WorkThingBox(thing);
        PaintedQuad(k, part, RoofMaterial.WorkThings, new Rect2(box.Position / WorkSheet, box.Size / WorkSheet), at, box.Size.X / 2f / perTile, box.Size.Y / 2f / perTile, turn, Colors.White);
    }

    /// <summary>The chips round a block or under a sawhorse, <paramref name="r"/> their spread, each yard's turned its own way.</summary>
    private static void Chips(YardKit k, Vector2 at, float r, int seed) =>
        WorkQuad(k, "chips", WorkThing.Chips, at, Hash01(seed, 1, 44) * Mathf.Tau, 56f / r);

    /// <summary>A hunter's frame of lashed poles, with a deer's hide laced in it or without.</summary>
    private static void HideFrame(YardKit k, Vector2 at, float turn, bool hide)
    {
        k.Shade("hide shadow", Box(at, 0.42f, 0.42f, turn), 0.25f);
        WorkQuad(k, hide ? "hide" : "hide frame", hide ? WorkThing.Hide : WorkThing.HideFrame, at, turn, 400f);
    }

    /// <summary>A pole on two feet with <paramref name="hung"/> of a thing hung along it: a hunter's joints, a forager's herbs, a fisher's fish.</summary>
    private static void Rack(YardKit k, string part, WorkThing thing, Vector2 at, float turn, float length, int hung)
    {
        k.Shade(part + " shadow", Box(at, length, 0.14f, turn), 0.25f);
        WorkQuad(k, part, length > 0.45f ? WorkThing.LongRack : WorkThing.ShortRack, at, turn, 400f);
        for (int i = 0; i < hung; i++)
        {
            float x = (-length / 2) + ((i + 0.5f) * length / hung);
            WorkQuad(k, part + " hung", thing, Tn(at, x, 0.045f, turn), turn, Mathf.Clamp(50f * hung / length, 500f, 625f));
        }
    }

    /// <summary>A round basket from above, <paramref name="fill"/> what is in it — nothing in a plain one.</summary>
    private static void Basket(YardKit k, Vector2 at, WorkThing fill = WorkThing.Basket)
    {
        k.Shade("basket shadow", Oval(at, 0.085f, 0.085f, 0f), 0.2f);
        WorkQuad(k, fill == WorkThing.Basket ? "basket" : "full basket", fill, at, 0f, 565f);
    }

    /// <summary>A forester's bed of seedlings in its woven edge, <paramref name="length"/> from end to end.</summary>
    private static void SeedlingBed(YardKit k, Vector2 at, float turn, float length) =>
        WorkQuad(k, "seedling bed", WorkThing.SeedlingBed, at, turn, 308f / length);

    private static void NetFrame(YardKit k, Vector2 at, float turn, float length)
    {
        k.Shade("net shadow", Box(at, length, 0.2f, turn), 0.25f);
        WorkQuad(k, "net", WorkThing.Net, at, turn, 165f / length);
    }

    /// <summary>A fisher's three creels, lying together.</summary>
    private static void Creels(YardKit k, Vector2 at, float turn) => WorkQuad(k, "creel", WorkThing.Creels, at, turn, 640f);

    private static void Dock(YardKit k, Vector2 at, float turn, float length)
    {
        k.Shade("dock shadow", Box(at, length, 0.24f, turn), 0.5f);
        WorkQuad(k, "dock", WorkThing.Dock, at, turn, 360f / length);
    }

    private static void Boat(YardKit k, Vector2 at, float turn)
    {
        k.Shade("boat shadow", Oval(at, 0.34f, 0.11f, turn), 0.3f);
        WorkQuad(k, "boat", WorkThing.Boat, at, turn, 403f);
    }

    /// <summary>A smith's heap of charcoal, <paramref name="r"/> its half width.</summary>
    private static void CharcoalHeap(YardKit k, Vector2 at, float r)
    {
        k.Shade("charcoal shadow", Oval(at, r, r * 0.85f, 0f), 0.3f);
        WorkQuad(k, "charcoal", WorkThing.Charcoal, at, 0f, 67f / r);
    }

    private static void Grindstone(YardKit k, Vector2 at, float r)
    {
        k.Shade("grindstone shadow", Oval(at, r, r, 0f), 0.25f);
        WorkQuad(k, "grindstone", WorkThing.Grindstone, at, 0f, 60f / r);
    }

    /// <summary>A smith's bars, laid out on two timbers.</summary>
    private static void IronBars(YardKit k, Vector2 at, float turn)
    {
        k.Shade("iron shadow", Box(at, 0.36f, 0.2f, turn), 0.2f);
        WorkQuad(k, "iron", WorkThing.Iron, at, turn, 480f);
    }

    /// <summary>A farm's rake, fork, hoe and scythe hung on their rail.</summary>
    private static void ToolRack(YardKit k, Vector2 at, float turn, float length = 0.44f) =>
        WorkQuad(k, "tool rack", WorkThing.Tools, Tn(at, 0f, 0.07f, turn), turn, 216f / length);

    /// <summary>A wheelbarrow, its handles behind it; <paramref name="stone"/>: cut stone in it.</summary>
    private static void Barrow(YardKit k, Vector2 at, float turn, bool stone)
    {
        k.Shade("barrow shadow", Box(at, 0.26f, 0.17f, turn), 0.25f);
        WorkQuad(k, stone ? "full barrow" : "barrow", stone ? WorkThing.FullBarrow : WorkThing.Barrow, Tn(at, -0.03f, 0f, turn), turn, 430f);
    }

    /// <summary>A barn's round rick of hay, roped, <paramref name="r"/> its half width.</summary>
    private static void HayRick(YardKit k, Vector2 at, float r)
    {
        k.Shade("hay rick shadow", Oval(at, r, r, 0f, 16), 0.6f);
        WorkQuad(k, "hay rick", WorkThing.HayRick, at, 0f, 125f / r);
    }

    /// <summary>A hollowed log of water, <paramref name="length"/> from end to end.</summary>
    private static void Trough(YardKit k, Vector2 at, float turn, float length = 0.5f)
    {
        k.Shade("trough shadow", Box(at, length, 0.14f * length / 0.5f, turn), 0.25f);
        WorkQuad(k, "trough", WorkThing.Trough, at, turn, 216f / length);
    }
}

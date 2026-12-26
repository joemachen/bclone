using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7H'S MATERIALS DRAWN (A511, <c>specs/materials-art.md</c>; the request <c>materials.md §8</c>, D1255). Picked under Joe's overnight
/// word (<i>"power through the rest of the content packs with your best judgment"</i>), his to overrule. All four are A86's yards with the
/// roof on the door's end and <b>the yard the work</b> — the woodcutter's layout, the yard half the ground: <b>the sawpit</b> a shingled saw
/// shed over the dark pit, a log on its cross-bearers, the long pit saw down through it and sawdust in the pit while it saws, planks
/// stacked by it; <b>the mason's yard</b> an open lean-to in slate (it never burns), the banker with a block on it, dressed blocks and a
/// stack of slates, the mallet and chisel and the chips while it works; <b>the clay pit</b> a little turf shelter on the bank, the wet cut
/// into it, the spade in the clay and the cut blocks while it digs; <b>the kiln</b> a shingled potter's shed (it burns, as its row says)
/// and the squat brick kiln in its yard, smoking from its crown while it fires (A139's rule: a batch fired, its fire noted), green bricks
/// drying beside it. The mason's yard and the kiln show what they are making now — slate or cut stone, roof tiles or bricks. ⛔ The four
/// trades work indoors (A139: every building with a door), so their work is drawn as the building's look (A199's, A508's precedent).
/// </remarks>
public partial class VillageMap
{
    /// <summary>⭐ The sawpit (A511): a shingled saw shed — it burns, as its row says — over the door's end; the pit in its yard.</summary>
    internal static readonly RoofLook SawpitLook = new(RoofForm.Roof, RoofMaterial.Shingle, Yard: YardKind.Sawpit);

    /// <summary>⭐ The mason's yard (A511): an open lean-to in slate (it never burns — the one honest slate among the four), the banker in its yard.</summary>
    internal static readonly RoofLook MasonsYardLook = new(RoofForm.Roof, RoofMaterial.Slate, Yard: YardKind.MasonsYard);

    /// <summary>⭐ The clay pit (A511): a low turf shelter on the bank (it never burns); the wet cut its yard.</summary>
    internal static readonly RoofLook ClayPitLook = new(RoofForm.Roof, RoofMaterial.Turf, Yard: YardKind.ClayPit);

    /// <summary>⭐ The kiln (A511): a shingled potter's shed — it burns at its timber roof, as its row says — and no chimney: its smoke rises
    /// from the kiln's crown in the yard (<see cref="KilnVent"/>).</summary>
    internal static readonly RoofLook KilnLook = new(RoofForm.Roof, RoofMaterial.Shingle, Yard: YardKind.Kiln);

    /// <summary>⭐ The kiln's shed (§2.4): weathered boards — not the potter's brick red, which on a roof reads as tile, and the kiln burns.</summary>
    internal static readonly Color KilnShedColour = new("#7d6650");

    /// <summary>⭐ The clay pit's shelter (§2.3): turf, green going brown — never the digger's clay brown, which on a roof reads as boards.</summary>
    internal static readonly Color ClayPitTurfColour = new("#76804e");

    /// <summary>⭐ A re-roof in slate (§2.5): a dark grey, barely blue — the cottage's <see cref="SlateColour"/> washed periwinkle on a cabin.</summary>
    internal static readonly Color SlateRoofColour = new("#5d6267");

    /// <summary>⭐ A re-roof in roof tiles (§2.5): fired terracotta, the kiln's tiles on the roof — apart from the baker's ochre and the barn's.</summary>
    internal static readonly Color TileRoofColour = new("#9a4528");

    /// <summary>
    /// ⭐ Pure (§2.5): the colour a roof is painted — a building re-roofed in slate or roof tiles takes that roof's own colour, whatever its
    /// kind's (a slate texture washed in thatch's gold read as thatch); every other building, and a look that is no pitched roof, its own.
    /// </summary>
    internal static Color RoofPaintOf(Color own, RoofLook? look, Goods? roof) =>
        roof is not Goods g || look is not { Form: RoofForm.Roof } ? own : g == Goods.RoofTiles ? TileRoofColour : SlateRoofColour;

    /// <summary>
    /// The roof's colour for a building on this site (<see cref="RoofPaintOf"/>), asked of the sim's roofs only while the village has laid
    /// one — so a village that never has draws exactly as before (as <see cref="RoofedAs"/> is asked).
    /// </summary>
    private static Color RoofedColour(SimWorld world, Color own, RoofLook? look, GridPos? site, BuildingKind? kind) =>
        world.RoofsLaid.Count == 0 || site is not GridPos at || kind is not BuildingKind k ? own : RoofPaintOf(own, look, world.RoofAt(at, k));

    /// <summary>What a mason's yard or a kiln is making now, for its yard — <c>YardState.Stock2</c>: its row's own good (1), or its second (2).</summary>
    internal const byte MakingFirst = 1, MakingSecond = 2;

    /// <summary>A two-good hut's making as last asked, by workplace id, with the sim tick it was asked at.</summary>
    private readonly Dictionary<int, (ulong Tick, byte Making)> _making = new();

    /// <summary>
    /// ⭐ Pure (§2.2, §2.4): which of its two a hut is making — 1 its row's own good (cut stone, bricks), 2 its second (slate, roof tiles),
    /// 0 none (no second good, or a good that is neither).
    /// </summary>
    internal static byte MakingOf(Goods? making, Goods first, Goods? second) =>
        making is not Goods g ? (byte)0 : g == first ? MakingFirst : g == second ? MakingSecond : (byte)0;

    /// <summary>
    /// A mason's yard's or a kiln's yard state: working as every batch trade, and what it makes now. ⚠️ The sim's choice counts the whole
    /// village's holding (<c>HeldAgainstItsLimit</c>, every store and carrier), so it is asked once a sim tick per hut and kept — never per
    /// frame (CLAUDE.md's rule). It can only change on a tick.
    /// </summary>
    private YardState TwoGoodYardOf(SimWorld world, Workplace workplace)
    {
        bool working = world.IdleNote(workplace, world.KeptPlan) is null;
        if (!_making.TryGetValue(workplace.Id, out var kept) || kept.Tick != world.Tick)
        {
            byte making = world.Batches.For(workplace.Kind) is BatchRow row ? MakingOf(world.BatchAt(workplace)?.Output, row.Output, row.OrOutput) : (byte)0;
            kept = (world.Tick, making);
            _making[workplace.Id] = kept;
        }

        return new YardState(Working: working, Stock2: kept.Making);
    }
}

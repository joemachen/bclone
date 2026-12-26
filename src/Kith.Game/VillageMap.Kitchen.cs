using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7G'S KITCHEN DRAWN (A508, <c>specs/kitchen-art.md</c>; the request <c>kitchen.md §8</c>, D1253–D1254). Picked under Joe's overnight
/// word (<i>"power through the rest of the content packs with your best judgment"</i>), his to overrule. Both buildings are A86's yards
/// in the bakery's layout (2 × 1, the roof on the door's end, the strip the rest): <b>the creamery</b> a cool stone dairy with no fire,
/// its cheese press and its board always, the churns, the pails and the new wheels on the board while it works; <b>the smokehouse</b> a
/// board-roofed shed with a louvre along its ridge in a chimney's place — the smoke seeps out of both its vents while it is lit
/// (A139's rule: a batch fired, its fire noted) — its drying rack always, hung with split fish or with dark flitches while it smokes,
/// and the wood stacked by it. <b>The tavern's pot</b>: an iron pot on a tripod over a ring of stones in its yard while the pot holds
/// food, steaming as the brewery's copper does. ⛔ The dairy hand, the smoker and the keeper at work are indoors (A139), so their work is
/// drawn as the building's own look (A199's precedent) — never as figures in a yard the sim never stands them in. <b>The herdsman
/// milking</b> is the one figure: crouched at the beast with a wooden pail, spring and summer, while a creamery stands to take it.
/// </remarks>
public partial class VillageMap
{
    /// <summary>⭐ The creamery (A508): a cool stone dairy — slab roof, no chimney (it keeps no fire) — the press and churns in its yard.</summary>
    internal static readonly RoofLook CreameryLook = new(RoofForm.Roof, RoofMaterial.StoneSlab, Yard: YardKind.Creamery);

    /// <summary>⭐ The smokehouse (A508): a board-roofed shed, no chimney — the louvre on its ridge (<see cref="SmokehouseOver"/>).</summary>
    internal static readonly RoofLook SmokehouseLook = new(RoofForm.Roof, RoofMaterial.Boards, Yard: YardKind.Smokehouse);

    /// <summary>The smokehouse's racks: hung with fish (1) or a meat (2) while it smokes, by its card's pick — <c>YardState.Stock2</c>.</summary>
    internal const byte RackFish = 1, RackMeat = 2;

    /// <summary>Pure: what a smokehouse's racks are hung with for the good it smokes — fish for fish, a flitch for any meat; none for nothing.</summary>
    internal static byte RackOf(Goods? smokes) => smokes switch
    {
        null => 0,
        Goods.Fish => RackFish,
        _ => RackMeat,
    };

    /// <summary>A smokehouse's yard state: working as every batch trade, and its racks' hanging by its pick (§2.2).</summary>
    private static YardState SmokehouseYardOf(SimWorld world, Workplace workplace) =>
        new(Working: world.IdleNote(workplace, world.KeptPlan) is null, Stock2: RackOf(world.SmokedAt(workplace)));

    /// <summary>⭐ Pure (§2.3): the tavern's pot steams while it holds food — the yard's second stock, the pot's food.</summary>
    internal static bool PotSteams(YardState yard) => yard.Stock2 > 0;

    /// <summary>The pot's middle among a building's pieces, where its steam rises; null if it has none.</summary>
    internal static Vector2? PotOf(List<RoofPiece> pieces) =>
        pieces.FirstOrDefault(p => p.Kind == RoofPieceKind.Textured && p.Part == "pot") is RoofPiece pot ? CentreOf(pot.Points) : null;

    // ------------------------------------------------------------------ the milking (§2.4)

    private readonly List<Workplace> _milkTakers = new();
    private int _milkTakersGeneration = -1, _milkTakersCount = -1;
    private SimWorld? _milkTakersWorld;

    /// <summary>
    /// Whether a creamery stands to take the milk — the sim's own rule (<c>SomebodyTakesTheLaid</c>, `kitchen.md §5.2`): a batch trade
    /// whose input is milk, built and open. The workplaces are an index kept by <see cref="SimWorld.BuildingGeneration"/> (CLAUDE.md:
    /// never rebuilt per frame); only whether each is shut is read now, a handful of flags.
    /// </summary>
    private bool MilkIsTaken(SimWorld world, Goods milk)
    {
        if (_milkTakersWorld != world || _milkTakersGeneration != world.BuildingGeneration || _milkTakersCount != world.Workplaces.Count)
        {
            _milkTakers.Clear();
            for (int i = 0; i < world.Workplaces.Count; i++)
            {
                if (world.Workplaces[i] is { IsSite: false } hut && world.BatchFor(hut.Kind) is Batch { Input: Goods input } && input == milk)
                {
                    _milkTakers.Add(hut);
                }
            }

            _milkTakersGeneration = world.BuildingGeneration;
            _milkTakersCount = world.Workplaces.Count;
            _milkTakersWorld = world;
        }

        for (int i = 0; i < _milkTakers.Count; i++)
        {
            if (!_milkTakers[i].Closed && !_milkTakers[i].IsSite)
            {
                return true;
            }
        }

        return false;
    }

    // ------------------------------------------------------------------ the louvre (§2.2); the yards' things are `VillageMap.TradeThings.cs`

    /// <summary>
    /// ⭐ The louvre along the smokehouse's ridge (§2.2), laid after its faces: a raised cap two-thirds of the ridge, lighter, with a vent's
    /// dark mouth near each end — the two flues its smoke rises from (<see cref="FluesOf"/> finds them as it finds a chimney's).
    /// </summary>
    private static void SmokehouseOver(List<RoofPiece> pieces, RoofFrame frame, int seed, float ew, float ed, Vector2 roofAt, Color colour)
    {
        bool alongX = ew >= ed;
        float ridge = alongX ? ew : ed;
        float capLong = ridge * 0.62f;
        const float capShort = 0.075f;
        float hw = alongX ? capLong : capShort, hd = alongX ? capShort : capLong;
        Shadow(pieces, frame, hw, hd, roofAt, 0.6f);
        RoofFaces(pieces, frame, hw, hd, roofAt, Washed(colour).Lightened(0.18f), RoofMaterial.Boards, false, false, "louvre", seed + 7);
        foreach (float s in new[] { -0.62f, 0.62f })
        {
            Vector2 vent = roofAt + (alongX ? new Vector2(s * capLong, 0f) : new Vector2(0f, s * capLong));
            pieces.Add(new RoofPiece(RoofPieceKind.Fill, LouvreVent, frame.Box(vent, 0.05f, 0.05f), ChimneyFlue));
            pieces.Add(new RoofPiece(RoofPieceKind.Line, "louvre", frame.Box(vent, 0.05f, 0.05f), Ink, Width: 1f, Closed: true));
        }
    }

    /// <summary>A vent's dark mouth on the smokehouse's louvre — a flue, as a chimney's mouth is.</summary>
    internal const string LouvreVent = "louvre vent";
}

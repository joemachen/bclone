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

    private static readonly Color CheeseRind = new("#d8a63c"), CheeseCut = new("#f1d98a"), MilkWhite = new("#f4f1e8"), ChurnTin = new("#a7aaa8");
    private static readonly Color PressStone = new("#9d978c"), Kipper = new("#b0783c"), KipperDark = new("#6e4424"), Flitch = new("#6e3220");
    private static readonly Color FlitchFat = new("#e2c9a6"), PotIron = new("#2b2826"), Stew = new("#8a5a30"), Ember = new("#e0702a");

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
        new(Working: world.IdleNote(workplace) is null, Stock2: RackOf(world.SmokedAt(workplace)));

    /// <summary>⭐ Pure (§2.3): the tavern's pot steams while it holds food — the yard's second stock, the pot's food.</summary>
    internal static bool PotSteams(YardState yard) => yard.Stock2 > 0;

    /// <summary>The pot's middle among a building's pieces, where its steam rises; null if it has none.</summary>
    internal static Vector2? PotOf(List<RoofPiece> pieces) =>
        pieces.FirstOrDefault(p => p.Kind == RoofPieceKind.Fill && p.Part == "pot") is RoofPiece pot ? CentreOf(pot.Points) : null;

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

    // ------------------------------------------------------------------ the yards (§2.1, §2.2)

    /// <summary>
    /// ⭐ The creamery's yard (§2.1), in the bakery's layout: the cheese press — a board under a round stone weight on its screw — and the
    /// cheese board always; while it works (a batch keeps no stock, its things show while working, §2), the plunger churn with its dasher,
    /// two tin milk churns open on the milk, a pail, and new wheels on the board. Idle, one churn stands scrubbed and upturned.
    /// </summary>
    private static void CreameryYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#c2b9a2"));
        CheesePress(k, l.P(0f, -0.62f), t);
        CheeseBoard(k, l.P(0f, 0.02f), t, s.Working ? 3 : 0);
        if (s.Working)
        {
            PlungerChurn(k, l.P(-0.3f, 0.62f), 0.062f);
            MilkChurn(k, l.P(0.38f, 0.5f), 0.05f, true);
            MilkChurn(k, l.P(0.32f, 0.78f), 0.045f, true);
        }
        else
        {
            MilkChurn(k, l.P(0.2f, 0.6f), 0.05f, false);
        }
    }

    /// <summary>
    /// ⭐ The smokehouse's yard (§2.2), in the bakery's layout: the drying rack always — two trestles and three poles across; while it smokes,
    /// split fish hung along the poles or dark flitches of bacon, by its card's pick, and the wood for its fire stacked by the wall.
    /// </summary>
    private static void SmokehouseYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#9e8f78"));
        DryingRack(k, l.P(0f, -0.2f), t, s.Working ? s.Stock2 : (byte)0);
        Firewood(k, "smokehouse wood", l.P(0f, 0.7f), t + (Mathf.Pi / 2f), 0.36f, s.Working ? 4 : 1);
        k.Thing("chopping block", Oval(l.P(0.4f, 0.32f), 0.045f, 0.045f, 0f, 10), EndGrain, 0.8f);
        if (s.Working)
        {
            k.Line("axe", l.P(0.33f, 0.24f), l.P(0.46f, 0.36f), TimberDark, 1.6f);
        }
    }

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

    // ------------------------------------------------------------------ the things

    /// <summary>The cheese press from above: a square board on its frame, the round stone weight on it, the screw's head at its middle.</summary>
    private static void CheesePress(YardKit k, Vector2 at, float turn)
    {
        k.Shade("cheese press shadow", Box(at, 0.2f, 0.2f, turn), 0.4f);
        k.Thing("cheese press", Box(at, 0.18f, 0.18f, turn), TimberLight, 0.85f);
        foreach ((float x, float y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
        {
            k.Fill("cheese press post", Box(Tn(at, x * 0.08f, y * 0.08f, turn), 0.03f, 0.03f, turn), TimberDark);
        }

        k.Thing("press stone", Oval(at, 0.062f, 0.062f, 0f, 14), PressStone, 0.8f);
        k.Fill("press screw", Oval(at, 0.016f, 0.016f, 0f, 8), YardIron);
    }

    /// <summary>The cheese board: a plank on two trestles, the new wheels on it (yellow, a rind ring) — <paramref name="wheels"/> of them.</summary>
    private static void CheeseBoard(YardKit k, Vector2 at, float turn, int wheels)
    {
        k.Shade("cheese board shadow", Box(at, 0.14f, 0.5f, turn), 0.3f);
        k.Thing("cheese board", Box(at, 0.11f, 0.46f, turn), PlankColour, 0.8f);
        for (int i = 0; i < wheels; i++)
        {
            Vector2 c = Tn(at, 0f, (i - ((wheels - 1) / 2f)) * 0.14f, turn);
            k.Thing("cheese", Oval(c, 0.05f, 0.05f, 0f, 14), CheeseRind, 0.8f);
            k.Fill("cheese top", Oval(c + new Vector2(-0.008f, -0.008f), 0.035f, 0.035f, 0f, 12), CheeseCut);
        }
    }

    /// <summary>The plunger churn from above: a tall staved tub, its lid, the dasher's handle up through it — a little milk splashed by it.</summary>
    private static void PlungerChurn(YardKit k, Vector2 at, float r)
    {
        k.Shade("churn shadow", Oval(at, r * 1.1f, r * 1.1f, 0f, 14), 0.5f);
        k.Thing("churn", Oval(at, r, r, 0f, 16), Timber, 0.9f);
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Line, "churn hoop", k.On(Oval(at, r * 0.82f, r * 0.82f, 0f, 14)), YardIron with { A = 0.8f }, Closed: true));
        k.Fill("churn lid", Oval(at, r * 0.62f, r * 0.62f, 0f, 12), TimberLight);
        k.Thing("churn dasher", Oval(at, r * 0.22f, r * 0.22f, 0f, 8), TimberDark, 0.7f);
        k.Fill("churn splash", Oval(at + new Vector2(r * 1.1f, r * 0.5f), r * 0.3f, r * 0.2f, 0.3f, 8), MilkWhite with { A = 0.85f });
    }

    /// <summary>A tin milk churn from above: its grey shoulder, open on the white milk — or shut, upturned and scrubbed, its base showing.</summary>
    private static void MilkChurn(YardKit k, Vector2 at, float r, bool full)
    {
        k.Shade("milk churn shadow", Oval(at, r * 1.1f, r * 1.1f, 0f, 14), 0.5f);
        k.Thing("milk churn", Oval(at, r, r, 0f, 16), ChurnTin, 0.85f);
        if (full)
        {
            k.Fill("milk", Oval(at, r * 0.62f, r * 0.62f, 0f, 12), MilkWhite);
        }
        else
        {
            k.Fill("milk churn base", Oval(at, r * 0.72f, r * 0.72f, 0f, 12), ChurnTin.Lightened(0.2f));
        }
    }

    /// <summary>
    /// The drying rack from above: two trestle ends and three poles across between them, hung — by <paramref name="hung"/> — with split fish
    /// in pairs (golden, the dark backs) or with flitches of bacon (dark, a pale band of fat), or bare.
    /// </summary>
    private static void DryingRack(YardKit k, Vector2 at, float turn, byte hung)
    {
        const float half = 0.36f, gap = 0.06f;
        foreach (float y in new[] { -half, half })
        {
            k.Thing("rack trestle", Box(Tn(at, 0f, y, turn), 0.2f, 0.035f, turn), TimberDark, 0.8f);
        }

        for (int p = -1; p <= 1; p++)
        {
            Vector2 a = Tn(at, p * gap, -half, turn), b = Tn(at, p * gap, half, turn);
            if (hung == RackFish)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector2 c = Tn(at, (p * gap) + 0.012f, -half + 0.12f + (i * 0.12f), turn);
                    k.Thing("kipper", Oval(c, 0.024f, 0.045f, turn, 10), Kipper, 0.6f);
                    k.Fill("kipper back", Oval(c + new Vector2(0f, -0.01f).Rotated(turn), 0.01f, 0.035f, turn, 8), KipperDark with { A = 0.7f });
                }
            }
            else if (hung == RackMeat && p != 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector2 c = Tn(at, (p * gap) + 0.015f, -half + 0.16f + (i * 0.2f), turn);
                    k.Thing("flitch", Box(c, 0.07f, 0.12f, turn), Flitch, 0.7f);
                    k.Fill("flitch fat", Box(c + new Vector2(-0.024f, 0f).Rotated(turn), 0.016f, 0.11f, turn), FlitchFat);
                }
            }

            k.Line("rack pole", a, b, Timber, 1.6f);
        }
    }

    /// <summary>
    /// ⭐ The tavern's pot (§2.3) from above: a ring of stones round the embers, the tripod's three legs out to them, the black pot hung at its
    /// middle and the stew in it — its middle the "pot" piece the steam rises from.
    /// </summary>
    private static void PotOnTheFire(YardKit k, Vector2 at)
    {
        const float r = 0.1f;
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.Tau / 7f;
            k.Thing("pot fire stone", Oval(at + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r), 0.024f, 0.02f, a, 8), YardStone, 0.6f);
        }

        k.Fill("pot embers", Oval(at, r * 0.75f, r * 0.75f, 0f, 12), Ember with { A = 0.75f });
        foreach (float a in new[] { 0.5f, 2.6f, 4.7f })
        {
            k.Line("pot tripod", at + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.35f), at, YardIron, 1.4f);
        }

        k.Thing("pot iron", Oval(at, r * 0.62f, r * 0.62f, 0f, 14), PotIron, 0.9f);
        k.Fill("pot", Oval(at, r * 0.45f, r * 0.45f, 0f, 12), Stew);
    }
}

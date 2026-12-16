using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>kitchen:</c> line (A509, <c>specs/kitchen-art.md §7</c>) — every expectation named from the spec, never read back from
/// the code's own tables (art traps 17, 25). Printed with the people's lines, after <c>farmyard:</c>. The eight icons are checked on
/// <c>ui icons:</c>, the two build cards on the build bar's own line. ⚠️ Nothing is drawn headless (D340): the creamery and the smokehouse
/// on the map, their smoke, the tavern's pot and the herdsman milking are the window's proof.
/// </remarks>
public partial class VillageMap
{
    private string TheKitchenHolds()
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

            static bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);

            // §2.1, §2.2: the two buildings by their trades — the creamery a stone-slab roof, the smokehouse boards; neither a chimney.
            RoofLook creamery = RoofOf(JobKind.DairyHand), smokehouse = RoofOf(JobKind.Smoker);
            Want(creamery.Material == RoofMaterial.StoneSlab && creamery.Chimneys == 0 && creamery.Yard == YardKind.Creamery,
                "the creamery is not a stone-slab roof without a chimney over its own yard");
            Want(smokehouse.Material == RoofMaterial.Boards && smokehouse.Chimneys == 0 && smokehouse.Yard == YardKind.Smokehouse,
                "the smokehouse is not a board roof without a chimney over its own yard");

            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            Color colour = new("#9a7a52");
            List<RoofPiece> Draw(RoofLook look, ushort facing, YardState s) => RoofDrawing(look, centre, 2f, 1f, facing, colour, ppt, null, centre, 5, false, s);

            // §2.2: the louvre on the smokehouse's ridge, a vent near each end — its two flues, the smoke's way out — and no chimney; the
            // creamery none at all (it keeps no fire).
            int vents = FluesOf(Draw(smokehouse, 0, new YardState(Working: true, Stock2: RackFish))).Length;
            int coldFlues = FluesOf(Draw(creamery, 0, new YardState(Working: true))).Length;
            Want(vents == 2 && !Has(Draw(smokehouse, 0, default), "chimney") && Has(Draw(smokehouse, 0, default), "louvre"),
                $"the smokehouse has {vents} flues (want the louvre's two, and no chimney)");
            Want(coldFlues == 0, $"the creamery has {coldFlues} flues (want none: it keeps no fire)");

            // §2.1: the creamery's yard — the press and the board always; the churns, the milk and the new wheels only while it works.
            List<RoofPiece> busy = Draw(creamery, 0, new YardState(Working: true)), still = Draw(creamery, 0, new YardState(Working: false));
            Want(Has(busy, "cheese press") && Has(busy, "press stone") && Has(busy, "cheese board") && Has(busy, "cheese") && Has(busy, "churn")
                && Has(busy, "churn dasher") && Has(busy, "milk churn") && Has(busy, "milk"),
                "a working creamery's yard lacks the press, the board's wheels, the plunger churn or the churns of milk");
            Want(Has(still, "cheese press") && Has(still, "cheese board") && Has(still, "milk churn") && !Has(still, "milk") && !Has(still, "cheese")
                && !Has(still, "churn"), "an idle creamery's yard shows milk, wheels or the plunger churn (want the press, the bare board and one churn upturned)");

            // §2.2: the smokehouse's racks by its pick — fish for fish, flitches for any meat, bare when idle or with nothing picked.
            Want(RackOf(null) == 0 && RackOf(Goods.Fish) == RackFish && RackOf(Goods.Meat) == RackMeat && RackOf(Goods.Pork) == RackMeat
                && RackFish != RackMeat && RackFish != 0, "the rack's hanging is not fish for fish and a flitch for meat or pork");
            List<RoofPiece> fish = Draw(smokehouse, 0, new YardState(Working: true, Stock2: RackFish)),
                meat = Draw(smokehouse, 0, new YardState(Working: true, Stock2: RackMeat)),
                cold = Draw(smokehouse, 0, new YardState(Working: false, Stock2: RackFish));
            Want(Has(fish, "kipper") && !Has(fish, "flitch") && Has(meat, "flitch") && Has(meat, "flitch fat") && !Has(meat, "kipper"),
                "the smokehouse's rack is not hung with fish for fish and with flitches for meat");
            Want(Has(cold, "rack pole") && Has(cold, "rack trestle") && !Has(cold, "kipper") && !Has(cold, "flitch") && Has(fish, "smokehouse wood"),
                "an idle smokehouse's rack is hung, or the rack or the wood is missing");

            // §2.3: the tavern's pot — on its tripod in the yard while it holds food, steaming; nothing when it is empty; never a copper.
            var frame = new RoofFrame(Vector2.Zero, 0, 1f);
            List<RoofPiece> Tavern(byte food)
            {
                YardLayout l = LayoutOf(YardKind.Tavern, 0.8f, 0.8f, new Vector2(0, 1), new Vector2(0f, 0.8f), 5);
                var pieces = new List<RoofPiece>();
                YardUnder(pieces, frame, YardKind.Tavern, l, new YardState(Stock: 2, Stock2: food), 5);
                return pieces;
            }

            List<RoofPiece> full = Tavern(3), empty = Tavern(0);
            Want(Has(full, "pot") && Has(full, "pot tripod") && Has(full, "pot embers") && PotOf(full) is not null && !Has(empty, "pot") && PotOf(empty) is null,
                "the tavern's pot is not on its tripod while it holds food, or stands there empty");
            Want(PotSteams(new YardState(Stock2: 3)) && !PotSteams(new YardState(Stock: 3)) && CopperOf(full) is null,
                "the pot does not steam with food in it, or steams on the ale alone, or is taken for a copper");

            // §2.4: the milking — tending a milked kind in spring or summer while a creamery takes it; never without one, in autumn, for hens.
            AnimalRow? Row(string name) => _world?.Config.Animals.FirstOrDefault(a => a.Name == name);
            AnimalRow? cattle = Row("cattle"), goat = Row("goat"), hen = Row("hen");
            if (cattle is null || goat is null || hen is null)
            {
                return "[widths] kitchen: ⛔ the data has no cattle, goat or hen";
            }

            const VillagerState tend = VillagerState.TendingTheHerd;
            Want(FarmWorkOf(tend, Season.Spring, cattle, true) == FarmWork.Milking && FarmWorkOf(tend, Season.Summer, goat, true) == FarmWork.Milking,
                "a herdsman tending cattle or goats in spring or summer, a creamery standing, is not milking");
            Want(FarmWorkOf(tend, Season.Spring, cattle, false) == FarmWork.None && FarmWorkOf(tend, Season.Fall, cattle, true) == FarmWork.None
                && FarmWorkOf(tend, Season.Winter, goat, true) == FarmWork.None && FarmWorkOf(VillagerState.Culling, Season.Spring, cattle, true) == FarmWork.None,
                "a herdsman milks with no creamery to take it, in autumn or winter, or at a cull");
            Want(FarmWorkOf(tend, Season.Spring, hen, true) == FarmWork.Hens && FarmWorkOf(tend, Season.Spring, hen, false) == FarmWork.Hens,
                "the hens' feeding changed with a creamery");
            Want(PersonKeyOf(61, LifeStage.Child, JobKind.Herdsman, tend, Vector2.Zero, null, false, false, farm: FarmWork.Milking).Farm == FarmWork.None
                && PersonKeyOf(61, LifeStage.Adult, JobKind.Herdsman, tend, Vector2.Zero, null, false, false, farm: FarmWork.Milking).Farm == FarmWork.Milking,
                "a child milks, or an adult's milking is lost from the key");
            Want(FarmPhraseOf(FarmWork.Milking) == (JobKind.Herdsman, tend) && PhraseOf(JobKind.Herdsman, tend, true) is { Up: PersonPainter.MilkPull, Down: PersonPainter.MilkStrip }
                && PhraseOf(JobKind.Herdsman, tend) is null, "the milking is not the herdsman's own pull and strip, or a herdsman tending otherwise took it");

            // §2.4: painted — crouched with the pail, the milk white in it: its own picture, the pull and the strip two.
            byte[] Painted(FigureKey k) => PersonPainter.Paint(k).Rgba;
            var tending = new FigureKey(61, LifeStage.Adult, JobKind.Herdsman, FigurePose.Front, false, FigureHold.Tool, false, true, null, false, false, false,
                Beat: PersonPainter.MilkPull);
            byte[] crook = Painted(tending), milking = Painted(tending with { Farm = FarmWork.Milking }), hens = Painted(tending with { Farm = FarmWork.Hens });
            Want(!milking.AsSpan().SequenceEqual(crook) && !milking.AsSpan().SequenceEqual(hens)
                && !Painted(tending with { Farm = FarmWork.Milking, Beat = PersonPainter.MilkStrip }).AsSpan().SequenceEqual(milking),
                "the milking is the crook's or the hens' picture, or the pull and the strip are one");
            static int Light(byte[] px)
            {
                int n = 0;
                for (int i = 0; i < px.Length; i += 4)
                {
                    n += px[i + 3] > 200 && px[i] + px[i + 1] + px[i + 2] > 430 ? 1 : 0;
                }

                return n;
            }

            int milk = Light(milking) - Light(crook);
            Want(milk > 12, $"the milk in the pail is {milk} white px over the crook's (want over 12)");

            // §4: carried — the milk on a yoke, the flitch and the kippers on the shoulder, the cheese in the arms; each its own shape.
            Want(PersonPainter.OnTheShoulder(Goods.Milk) && PersonPainter.OnTheShoulder(Goods.SmokedMeat) && PersonPainter.OnTheShoulder(Goods.SmokedFish)
                && !PersonPainter.OnTheShoulder(Goods.Cheese), "milk, smoked meat or smoked fish is not on the shoulder, or the cheese is");
            FigureHold HoldFor(Goods g) => PersonPainter.OnTheShoulder(g) ? FigureHold.None : FigureHold.Front;
            PaintedFigure Carrying(Goods? g, FigureHold hold) =>
                PersonPainter.Paint(new FigureKey(61, LifeStage.Adult, null, FigurePose.Front, false, hold, false, false, g, false, false, false));
            bool[] Shape(Goods g)
            {
                PaintedFigure with = Carrying(g, HoldFor(g)), bare = Carrying(null, HoldFor(g));
                if (with.Width != bare.Width || with.Height != bare.Height)
                {
                    return Array.Empty<bool>();
                }

                var own = new bool[with.Rgba.Length / 4];
                for (int i = 0; i < own.Length; i++)
                {
                    for (int ch = 0; ch < 4 && !own[i]; ch++)
                    {
                        own[i] = Math.Abs(with.Rgba[(i * 4) + ch] - bare.Rgba[(i * 4) + ch]) > 8;
                    }
                }

                return own;
            }

            static float Apart(bool[] a, bool[] b)
            {
                if (a.Length != b.Length || a.Length == 0)
                {
                    return 1f;
                }

                int either = 0, one = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    either += a[i] || b[i] ? 1 : 0;
                    one += a[i] != b[i] ? 1 : 0;
                }

                return either == 0 ? 0f : one / (float)either;
            }

            const float AlikeBelow = 0.05f;
            Goods[] four = { Goods.Milk, Goods.Cheese, Goods.SmokedMeat, Goods.SmokedFish };
            Goods[] others = { Goods.Pork, Goods.Meat, Goods.Fish, Goods.Chicken, Goods.Eggs, Goods.Wildfowl, Goods.Rabbit, Goods.Boar, Goods.Bread, Goods.Produce };
            float closest = 1f;
            string closestTwo = "";
            int alike = 0;
            foreach (Goods g in four)
            {
                foreach (Goods o in four.Where(x => x > g).Concat(others))
                {
                    float apart = Apart(Shape(g), Shape(o));
                    alike += apart < AlikeBelow ? 1 : 0;
                    if (apart < closest)
                    {
                        closest = apart;
                        closestTwo = $"{g} and {o}";
                    }
                }
            }

            Want(alike == 0, $"{alike} pairs of the kitchen's carried in one shape (the closest, {closestTwo}, {closest:P0} apart, want {AlikeBelow:P0})");

            // §4: piled — churns of milk, cheese wheels, flitches with their fat, bundles of kippers; none as a sack or meat's joint.
            List<RoofPiece> Pile(Goods g)
            {
                var pieces = new List<RoofPiece>();
                PileOf(new YardKit(pieces, new RoofFrame(centre, 0, ppt)), g, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
                return pieces;
            }

            Want(Has(Pile(Goods.Milk), "milk churn") && Has(Pile(Goods.Milk), "milk") && Has(Pile(Goods.Cheese), "cheese wheel")
                && Has(Pile(Goods.SmokedMeat), "flitch") && Has(Pile(Goods.SmokedMeat), "flitch fat") && Has(Pile(Goods.SmokedFish), "kipper")
                && !four.Any(g => Has(Pile(g), "joint") || Has(Pile(g), "sack")),
                "milk, cheese, smoked meat or smoked fish is not piled as churns, wheels, flitches and kippers (or as joints or sacks)");

            return faults.Count == 0
                ? $"[widths] kitchen: ✅ the creamery a stone-slab dairy with no flue, its press and board always and the churns, the milk and new wheels while it works; the smokehouse boards with a louvre of {vents} vents and no chimney, its rack hung with kippers for fish and flitches for meat while it smokes, bare idle; the tavern's pot on its tripod only while it holds food, steaming, never a copper; the herdsman milking cattle and goats in spring and summer only while a creamery stands, crouched with the pail ({milk} white px of milk), his own pull and strip — no child, no hens, no cull; milk on a yoke, the flitch and the kippers on the shoulder, the cheese in the arms, the closest, {closestTwo}, {closest:P0} apart; piled as churns, wheels, flitches and kippers"
                : $"[widths] kitchen: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the kitchen probe threw: {e}");
            return $"[widths] kitchen: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}

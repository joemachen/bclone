using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>farmyard:</c> line (A506, <c>specs/farmyard-art.md §6</c>) — every expectation named from the spec, never read back
/// from the code's own tables (art traps 17, 25). Printed with the people's lines, after <c>wild game:</c>. The six icons are checked on
/// <c>ui icons:</c>, the Beasts tab's pictures on <c>post:</c>. ⚠️ Nothing is drawn headless (D340): the beasts on the pasture, the sty
/// and the coop on the map, and the herdsman at work are the window's proof.
/// </remarks>
public partial class VillageMap
{
    private string TheFarmyardHolds()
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

            AnimalRow? Row(string name) => _world?.Config.Animals.FirstOrDefault(a => a.Name == name);
            AnimalRow? cattle = Row("cattle"), sheep = Row("sheep"), pig = Row("pig"), hen = Row("hen"), goat = Row("goat");
            if (cattle is null || sheep is null || pig is null || hen is null || goat is null)
            {
                return "[widths] farmyard: ⛔ the data has no cattle, sheep, pig, hen or goat";
            }

            // §2.1: each kind drawn as itself by its row — a pig, a hen, a goat; cattle and sheep keep their own painters.
            Want(FarmBeastOf(pig) == FarmBeast.Pig && FarmBeastOf(hen) == FarmBeast.Hen && FarmBeastOf(goat) == FarmBeast.Goat
                && FarmBeastOf(cattle) == FarmBeast.None && FarmBeastOf(sheep) == FarmBeast.None && FarmBeastOf(null) == FarmBeast.None,
                "the pig, hen and goat are not each drawn as themselves, or the cattle or sheep are drawn as one of them");

            // §2.1, A551: the watercolour-off disc by the same columns — a pig by its pork, not its woods (D1339 lets pigs graze any pasture).
            Want(FarmyardStandIn(pig) is { Size: 1.0f } && FarmyardStandIn(goat) is { Size: 0.9f } && FarmyardStandIn(hen) is { Size: 0.55f }
                && FarmyardStandIn(cattle) is null && FarmyardStandIn(sheep) is null && FarmyardStandIn(null) is null,
                "with the watercolour off, the pig, hen and goat are not each their own disc, or the cattle or sheep wear one");

            // §2.1: the pig pink, round and low — legs shorter than the sheep's, the snout and the curl, no tusk or crest; paler than the boar.
            Want(Pig.LegH < Sheep.LegH && Pig.Hide.R > Pig.Hide.G && Pig.Hide.G > Pig.Hide.B && Pig.Hide.Luminance > Boar.Hide.Luminance * 1.8f
                && Pig.Snout is not null && Pig.CurlTail is not null && Pig.Tusk is null && Pig.Crest is null && Pig.Fleece == 0f,
                "the pig is not pink and low with its snout and curled tail (or has the boar's tusk or crest, or a fleece)");

            // §2.1: one pig in three spotted, and the spotted pig is the pink with a dark patch.
            int spotted = 0;
            for (uint s = 0; s < 3000; s++)
            {
                spotted += PigOf(SimWorld.HerdScatter(77, (int)s)).Spot is not null ? 1 : 0;
            }

            Want(spotted is > 700 and < 1300 && SpottedPig.Spot is Color patch && patch.Luminance < 0.3f && SpottedPig.Hide == Pig.Hide,
                $"{spotted} pigs in 3,000 spotted (want about one in three, a dark patch on the pink)");

            // §2.1: the goat lean and long-legged, smooth-coated, horned and bearded, the tail up — in three coats, white and dark among them.
            var coats = new HashSet<Color>();
            for (uint s = 0; s < 300; s++)
            {
                coats.Add(GoatOf(SimWorld.HerdScatter(78, (int)s)).Hide);
            }

            Want(Goat.LegH > Sheep.LegH * 1.4f && Goat.Fleece == 0f && Goat.Horns is not null && Goat.Beard is not null && Goat.Tail < 0f
                && Goat.Ry / Goat.Rx < Sheep.Ry / Sheep.Rx && coats.Count == 3 && coats.Any(c => c.Luminance > 0.8f) && coats.Any(c => c.Luminance < 0.3f),
                $"the goat is not lean and long-legged with horns, beard and tail up, or not in three coats ({coats.Count})");
            Want(Sheep.Horns is null && Sheep.Beard is null && Sheep.CurlTail is null && Boar.CurlTail is null, "the sheep or the boar took the pig's or the goat's parts");

            // §2.1: the hens in three plumages, a russet among them.
            var plumes = new HashSet<Color>();
            for (uint s = 0; s < 300; s++)
            {
                plumes.Add(HenPlumageOf(SimWorld.HerdScatter(79, (int)s)));
            }

            Want(plumes.Count == 3 && plumes.Any(c => c.R > c.G * 1.5f), $"the hens are in {plumes.Count} plumages (want three, a russet among them)");

            // §2.2: by age — the heads above the winter stock are this year's: young in spring (a chick), growing in summer, grown by autumn.
            const int stock = 4;
            Want(GrownShare(0, stock, Season.Spring) == 1f && GrownShare(3, stock, Season.Summer) == 1f, "the winter's stock is drawn young");
            Want(GrownShare(4, stock, Season.Spring) < ChickBelow && GrownShare(9, stock, Season.Summer) is >= 0.7f and < 1f
                && GrownShare(9, stock, Season.Fall) == 1f && GrownShare(9, stock, Season.Winter) == 1f,
                "this year's young are not small in spring, growing in summer and grown by autumn");
            Want(GrownShare(40, int.MaxValue, Season.Spring) == 1f, "a kind kept whole (no winter stock) is drawn young");
            Want(Young(Pig, YoungInSpring).Len < Pig.Len * 0.6f && Young(Pig, YoungInSpring).LegH < Pig.LegH && Young(Pig, 1f) == Pig,
                "a piglet is not drawn smaller than its sow, or a grown pig is changed");

            // §2.3: the herdsman's farmyard work, as the sim names it — the hens fed in spring and summer, the slaughter in autumn and winter.
            Want(FarmWorkOf(VillagerState.TendingTheHerd, Season.Spring, hen) == FarmWork.Hens && FarmWorkOf(VillagerState.TendingTheHerd, Season.Summer, hen) == FarmWork.Hens,
                "a herdsman tending the hens in spring or summer is not feeding them");
            Want(FarmWorkOf(VillagerState.TendingTheHerd, Season.Fall, hen) == FarmWork.None && FarmWorkOf(VillagerState.TendingTheHerd, Season.Spring, goat) == FarmWork.None
                && FarmWorkOf(VillagerState.TendingTheHerd, Season.Summer, cattle) == FarmWork.None,
                "the hens are fed in autumn, or goats or cattle are fed as hens");
            Want(FarmWorkOf(VillagerState.Culling, Season.Fall, pig) == FarmWork.Slaughter && FarmWorkOf(VillagerState.Culling, Season.Winter, pig) == FarmWork.Slaughter
                && FarmWorkOf(VillagerState.Culling, Season.Fall, hen) == FarmWork.Slaughter,
                "the autumn's slaughter of the pigs or the hens is not drawn as the slaughter");
            Want(FarmWorkOf(VillagerState.Culling, Season.Summer, pig) == FarmWork.None && FarmWorkOf(VillagerState.Culling, Season.Fall, cattle) == FarmWork.None
                && FarmWorkOf(VillagerState.Culling, Season.Fall, goat) == FarmWork.None && FarmWorkOf(VillagerState.Shearing, Season.Fall, pig) == FarmWork.None,
                "a summer cull, a cattle or goat cull, or another work, is drawn as the slaughter");
            Want(PersonKeyOf(61, LifeStage.Child, JobKind.Herdsman, VillagerState.TendingTheHerd, Vector2.Zero, null, false, false, farm: FarmWork.Hens).Farm == FarmWork.None
                && PersonKeyOf(61, LifeStage.Adult, JobKind.Herdsman, VillagerState.TendingTheHerd, Vector2.Zero, null, false, false, farm: FarmWork.Hens).Farm == FarmWork.Hens,
                "a child does the farmyard's work, or an adult's is lost from the key");
            Want(FarmPhraseOf(FarmWork.None) is null && FarmPhraseOf(FarmWork.Hens) == (JobKind.Farmer, VillagerState.Sowing)
                && FarmPhraseOf(FarmWork.Slaughter) == (JobKind.Farmer, VillagerState.Sowing),
                "the farmyard's work is not the sower's reach and toss");

            // §2.3: painted — the basket of grain in the crook's place, the apron and the salt at the slaughter: three pictures.
            byte[] Painted(FigureKey k) => PersonPainter.Paint(k).Rgba;
            var tending = new FigureKey(61, LifeStage.Adult, JobKind.Herdsman, FigurePose.Front, false, FigureHold.Tool, false, true, null, false, false, false,
                Beat: PersonPainter.SowToss);
            byte[] crook = Painted(tending), hens = Painted(tending with { Farm = FarmWork.Hens }), slaughter = Painted(tending with { Farm = FarmWork.Slaughter });
            Want(!hens.AsSpan().SequenceEqual(crook) && !slaughter.AsSpan().SequenceEqual(crook) && !slaughter.AsSpan().SequenceEqual(hens),
                "feeding the hens, the slaughter and the crook are not three pictures");
            Want(!Painted(tending with { Farm = FarmWork.Hens, Beat = PersonPainter.SowReach }).AsSpan().SequenceEqual(hens), "the reach and the toss are one picture");
            // Light pixels: the painter shades every colour (linen comes out near 177,160,147), so the pale cloth and the ham's rind are
            // counted as light against the same figure without them, never by an exact colour.
            static int Light(byte[] px)
            {
                int n = 0;
                for (int i = 0; i < px.Length; i += 4)
                {
                    n += px[i + 3] > 200 && px[i] + px[i + 1] + px[i + 2] > 430 ? 1 : 0;
                }

                return n;
            }

            int apron = Light(slaughter) - Light(hens);
            Want(apron > 150, $"the slaughter's apron is {apron} light px more than the hens' feeding (want over 150)");

            // §4: carried — pork and chicken on the shoulder, the eggs in the arms; each its own shape, none another's or meat's or a brace's.
            Want(PersonPainter.OnTheShoulder(Goods.Pork) && PersonPainter.OnTheShoulder(Goods.Chicken) && !PersonPainter.OnTheShoulder(Goods.Eggs),
                "pork and chicken are not on the shoulder, or the eggs are");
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

            // How far apart two shapes are: the pixels in one and not the other over those in either (7E's measure, A503).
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
            Goods[] three = { Goods.Pork, Goods.Chicken, Goods.Eggs };
            Goods[] others = { Goods.Meat, Goods.Boar, Goods.Wildfowl, Goods.Rabbit, Goods.Produce, Goods.Nuts };
            float closest = 1f;
            string closestTwo = "";
            int alike = 0;
            foreach (Goods g in three)
            {
                foreach (Goods o in three.Where(x => x > g).Concat(others))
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

            int rind = Light(Carrying(Goods.Pork, FigureHold.None).Rgba) - Light(Carrying(Goods.Meat, FigureHold.None).Rgba);
            Want(alike == 0 && rind > 20, $"{alike} pairs of the farmyard's carried in one shape (the closest, {closestTwo}, {closest:P0} apart, want {AlikeBelow:P0}); the ham's rind {rind} px (want over 20)");

            // §4: piled — hams with their rind, the dressed birds in pairs, the eggs in straw-lined baskets; none as meat's joint.
            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            List<RoofPiece> Pile(Goods g)
            {
                var pieces = new List<RoofPiece>();
                PileOf(new YardKit(pieces, new RoofFrame(centre, 0, ppt)), g, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
                return pieces;
            }

            bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);
            Want(Has(Pile(Goods.Pork), "ham") && Has(Pile(Goods.Pork), "ham rind") && Has(Pile(Goods.Chicken), "dressed bird") && Has(Pile(Goods.Chicken), "drumstick")
                && Has(Pile(Goods.Eggs), "egg basket") && Has(Pile(Goods.Eggs), "egg") && !three.Any(g => Has(Pile(g), "joint") || Has(Pile(g), "sack")),
                "pork, chicken or eggs are not piled as hams, dressed birds and egg baskets (or as joints or sacks)");

            // §3: the barn's yard — the sty for pigs, the coop for hens, the rack for goats, nothing new for cattle or sheep; and the buffer.
            Want(FarmyardYardOf(FarmBeast.Pig) == FarmyardSty && FarmyardYardOf(FarmBeast.Hen) == FarmyardCoop && FarmyardYardOf(FarmBeast.Goat) == FarmyardRack
                && FarmyardYardOf(FarmBeast.None) == 0, "the barn's yard is not the sty, the coop and the rack by its kind");
            var buffer = new Stockpile(_world!.GoodsCatalog.Count);
            buffer.Add(Goods.Pork, 30);
            buffer.Add(Goods.Eggs, 7);
            buffer.Add(Goods.Chicken, 5);
            buffer.Add(Goods.Meat, 50);
            Want(FarmyardStock(buffer, FarmyardSty) == 30 && FarmyardStock(buffer, FarmyardCoop) == 12 && FarmyardStock(buffer, FarmyardRack) == 0
                && FarmyardStock(buffer, 0) == 0, "the sty's pork or the coop's eggs and chicken are not what waits in the yard");
            var frame = new RoofFrame(Vector2.Zero, 0, 1f);
            List<RoofPiece> Barn(byte herd, byte stock2)
            {
                YardLayout l = LayoutOf(YardKind.Barn, 1.2f, 0.8f, new Vector2(0, 1), new Vector2(0f, 0.8f), 5);
                var pieces = new List<RoofPiece>();
                YardUnder(pieces, frame, YardKind.Barn, l, new YardState(Stock: 2, Stock2: stock2, Herd: herd), 5);
                return pieces;
            }

            List<RoofPiece> plain = Barn(0, 2), sty = Barn(FarmyardSty, 2), coop = Barn(FarmyardCoop, 2), rack = Barn(FarmyardRack, 0);
            Want(Has(sty, "sty shelter") && Has(sty, "wattle") && Has(sty, "salt barrel") && Has(sty, "pork") && !Has(sty, "fleece") && !Has(sty, "coop"),
                "a pig barn's yard has no sty, or no pork salted in barrels (or a coop, or fleeces)");
            Want(Has(coop, "coop") && Has(coop, "coop ladder") && Has(coop, "egg basket") && !Has(coop, "fleece") && !Has(coop, "sty shelter"),
                "a hen barn's yard has no coop, or no eggs in baskets (or a sty, or fleeces)");
            Want(Has(rack, "hay rack") && Has(rack, "trough") && !Has(rack, "coop") && !Has(rack, "sty shelter"), "a goat barn's yard has no hay rack or trough");
            Want(Has(plain, "fleece") && Has(plain, "trough") && !Has(plain, "sty shelter") && !Has(plain, "coop") && !Has(plain, "hay rack"),
                "a cattle or sheep barn's yard changed (want the trough and the fleeces as before)");
            Want(!Has(Barn(FarmyardSty, 0), "salt barrel") && !Has(Barn(FarmyardCoop, 0), "egg basket"), "the barrels or the egg baskets stand with nothing in the buffer");

            return faults.Count == 0
                ? $"[widths] farmyard: ✅ the pig pink and low with its snout and curl ({spotted} in 3,000 spotted), the goat long-legged, horned and bearded in three coats, the hens in three plumages; this year's young drawn young by the winter stock (chicks and piglets in spring, grown by autumn); the herdsman feeding the hens grain from a basket in spring and summer, at the autumn's slaughter in a linen apron ({apron} px) with a basket of salt — none for a cattle or goat cull, or a child; pork and chicken on the shoulder, the eggs in a basket, the closest, {closestTwo}, {closest:P0} apart, the ham's rind {rind} px; piled as hams, dressed birds and egg baskets; the sty, the coop and the goats' rack by the barn's kind, the pork salted in barrels and the eggs in baskets while they wait"
                : $"[widths] farmyard: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the farmyard probe threw: {e}");
            return $"[widths] farmyard: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}

using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>wild game:</c> line (A503, <c>specs/wild-art.md §4</c>) — every expectation named from the spec, never read back from
/// the code's own tables (art traps 17, 25). Printed with the people's lines, after <c>animals:</c>. The six icons are checked on
/// <c>ui icons:</c>. ⚠️ Nothing is drawn headless (D340): the animals on the map and the trapper at the run are the window's proof.
/// </remarks>
public partial class VillageMap
{
    private string TheWildGameHolds()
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

            // §2.2: the animal is the kind a hunt on that ground brings — deer deep, boar at the edge, fowl by the water, rabbit by the fields.
            Want(BeastOn(WildGround.DeepWood) == WildBeast.Deer && BeastOn(WildGround.WoodsEdge) == WildBeast.Boar
                && BeastOn(WildGround.Riverbank) == WildBeast.Fowl && BeastOn(WildGround.Fields) == WildBeast.Rabbit && BeastOn(WildGround.None) is null,
                "the animals by ground are not deer, boar, fowl and rabbit, or something lives on no ground");

            // §2.2: about one open tile in eighteen carries one, measured over a block (not one in a handful, and not none).
            int carry = 0;
            for (int y = -60; y < 60; y++)
            {
                for (int x = -60; x < 60; x++)
                {
                    carry += OpenTileHasOne(x, y) ? 1 : 0;
                }
            }

            float oneIn = 14400f / Mathf.Max(1, carry);
            Want(oneIn is > 13f and < 25f, $"one open tile in {oneIn:F1} carries an animal (want about 18)");

            // §2.3: the rabbit sits most of a hop's time, then hops in an arc to the next spot.
            int sits = 0, n = 0;
            float highest = 0f;
            bool landed = true;
            for (double h = 0; h < 20; h += 0.01)
            {
                (float along, float lift) = RabbitHop(h);
                sits += along == 0f && lift == 0f ? 1 : 0;
                highest = Mathf.Max(highest, lift);
                landed &= along is >= 0f and <= 1f;
                n++;
            }

            float sitting = sits / (float)n;
            Want(sitting is > 0.7f and < 0.92f && highest > 0.9f && landed, $"a rabbit sits {sitting:P0} of the time and lifts {highest:F2} (want most of it sitting, a full arc between)");

            // §2.2: the boar low, long and dark beside the deer — shorter legs, a darker hide, the crest, the snout and the tusk; the sheep unchanged.
            Color deerHide = new("#a8743c");
            Want(Boar.LegH < 0.1f && Boar.Hide.Luminance < deerHide.Luminance * 0.6f && Boar.Crest is not null && Boar.Snout is not null && Boar.Tusk is not null,
                "the boar is not low and dark with its crest, snout and tusk");
            Want(Sheep.Crest is null && Sheep.Snout is null && Sheep.Tusk is null, "the sheep took the boar's crest, snout or tusk");

            // §2.4: the trapper — the snares out for a hunter walking out to the run and at it, and only then.
            FigureKey Hunter(VillagerState state, bool traps, LifeStage stage = LifeStage.Adult, JobKind trade = JobKind.Hunter, Goods? good = null) =>
                PersonKeyOf(53, stage, trade, state, Vector2.Zero, good, false, false, traps: traps);
            Want(Hunter(VillagerState.Hunting, true) is { Snare: true, Hold: FigureHold.Tool }, "a hunter at a run has no snares in hand");
            Want(Hunter(VillagerState.TravelingToGame, true).Snare, "a hunter walking out to a run has no snares");
            Want(!Hunter(VillagerState.Hunting, false).Snare, "a hunter in the woods has the snares (want the bow)");
            Want(!Hunter(VillagerState.HaulingToFarm, true, good: Goods.Rabbit).Snare, "a hunter carrying the catch home still has the snares out");
            Want(!Hunter(VillagerState.Hunting, true, LifeStage.Child).Snare && !Hunter(VillagerState.Hunting, true, trade: JobKind.Forager).Snare,
                "a child, or a forager, sets snares");

            // §2.4: painted — the snares in the bow's place, the peg pressed in and the noose drawn two different beats, the coil on the way.
            byte[] Painted(FigureKey k) => PersonPainter.Paint(k).Rgba;
            FigureKey at = new(53, LifeStage.Adult, JobKind.Hunter, FigurePose.Front, false, FigureHold.Tool, false, true, null, false, false, false,
                Beat: PersonPainter.SnareSet);
            Want(!Painted(at with { Snare = true }).AsSpan().SequenceEqual(Painted(at)), "a trapper at the run is painted as the bowman");
            Want(!Painted(at with { Snare = true }).AsSpan().SequenceEqual(Painted(at with { Snare = true, Beat = PersonPainter.SnarePull })),
                "the peg pressed in and the noose drawn are one picture");
            FigureKey out_ = at with { Beat = 0, Walking = true, Pose = FigurePose.Side };
            Want(!Painted(out_ with { Snare = true }).AsSpan().SequenceEqual(Painted(out_)), "a trapper walking out carries the bow, not the snares");

            // §2.4: the phrase at a run is the snare's two beats and no second motion — no arrow is loosed at a snare; the bow's has one.
            bool arrow = false, other = false, bowSecond = false;
            for (int k = 0; k < 4000; k++)
            {
                if (RhythmAt(JobKind.Hunter, VillagerState.Hunting, 53, k * 0.05, snaring: true) is RhythmMoment m)
                {
                    arrow |= m.Part == RhythmPart.Second;
                    other |= m.Part == RhythmPart.Work && m.Beat is not (PersonPainter.SnareSet or PersonPainter.SnarePull);
                }

                bowSecond |= RhythmAt(JobKind.Hunter, VillagerState.Hunting, 53, k * 0.05) is { Part: RhythmPart.Second };
            }

            Want(!arrow && !other && bowSecond, $"at a run: an arrow {(arrow ? "loosed" : "kept")}, other beats {(other ? "worked" : "none")}; the bow {(bowSecond ? "loosing" : "never loosing")} (want no arrow, the snare's beats only, the bow still loosing)");

            // §2.5: carried — the four game on the shoulder, nuts and roots in a basket in the arms; no two of the six the same SHAPE, none
            // meat's joint or forage's heap. The shape is the good's own pixels — where the figure carrying it differs from the same figure
            // empty-handed — so a kind drawn as another in its own colour still fails. (Not the figure's outline: a basket held in front
            // lies inside the body's, so nuts, roots and produce would all be one.) Boar is meat's joint by the pick, told by its rind.
            Goods[] six = { Goods.Nuts, Goods.Roots, Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Wildfowl };
            Want(PersonPainter.OnTheShoulder(Goods.Venison) && PersonPainter.OnTheShoulder(Goods.Boar) && PersonPainter.OnTheShoulder(Goods.Rabbit)
                && PersonPainter.OnTheShoulder(Goods.Wildfowl) && !PersonPainter.OnTheShoulder(Goods.Nuts) && !PersonPainter.OnTheShoulder(Goods.Roots),
                "the game is not on the shoulder, or nuts and roots are");
            FigureHold HoldFor(Goods g) => PersonPainter.OnTheShoulder(g) ? FigureHold.None : FigureHold.Front;
            PaintedFigure Carrying(Goods? g, FigureHold hold) =>
                PersonPainter.Paint(new FigureKey(53, LifeStage.Adult, null, FigurePose.Front, false, hold, false, false, g, false, false, false));
            byte[] Shape(Goods g)
            {
                PaintedFigure with = Carrying(g, HoldFor(g)), bare = Carrying(null, HoldFor(g));
                var own = new byte[(with.Rgba.Length / 4) + 2];
                bool sameFrame = with.Width == bare.Width && with.Height == bare.Height;
                for (int i = 0; i < with.Rgba.Length / 4; i++)
                {
                    bool differs = !sameFrame;
                    for (int ch = 0; ch < 4 && !differs; ch++)
                    {
                        differs = Math.Abs(with.Rgba[(i * 4) + ch] - bare.Rgba[(i * 4) + ch]) > 8;
                    }

                    own[i] = differs ? (byte)1 : (byte)0;
                }

                own[^2] = (byte)with.Width;
                own[^1] = (byte)with.Height;
                return own;
            }

            var carried = six.Select(Shape).ToList();
            byte[] meat = Shape(Goods.Meat), produce = Shape(Goods.Produce);

            // How far apart two shapes are: the pixels in one and not the other, over the pixels in either. Never an exact match — a
            // shape drawn in another colour differs at its soft edge by a few pixels (roots drawn as the nuts scored zero that way).
            static float Apart(byte[] a, byte[] b)
            {
                if (a.Length != b.Length || a[^2] != b[^2] || a[^1] != b[^1])
                {
                    return 1f;
                }

                int either = 0, one = 0;
                for (int i = 0; i < a.Length - 2; i++)
                {
                    either += a[i] | b[i];
                    one += a[i] ^ b[i];
                }

                return either == 0 ? 0f : one / (float)either;
            }

            const float AlikeBelow = 0.05f; // clean, the closest two are 9% apart; a kind drawn in another's shape, 0–2% (A503)
            int alike = 0;
            float closest = 1f;
            string closestTwo = "";
            for (int i = 0; i < six.Length; i++)
            {
                float toMeat = six[i] == Goods.Boar ? 1f : Apart(carried[i], meat), toProduce = Apart(carried[i], produce);
                if (MathF.Min(toMeat, toProduce) < closest)
                {
                    closest = MathF.Min(toMeat, toProduce);
                    closestTwo = $"{six[i]} and {(toMeat < toProduce ? Goods.Meat : Goods.Produce)}";
                }

                alike += toMeat < AlikeBelow || toProduce < AlikeBelow ? 1 : 0;
                for (int j = i + 1; j < six.Length; j++)
                {
                    float apart = Apart(carried[i], carried[j]);
                    if (apart < closest)
                    {
                        closest = apart;
                        closestTwo = $"{six[i]} and {six[j]}";
                    }

                    alike += apart < AlikeBelow ? 1 : 0;
                }
            }

            int Rind(Goods g)
            {
                byte[] px = Carrying(g, HoldFor(g)).Rgba;
                int n = 0;
                for (int i = 0; i < px.Length; i += 4)
                {
                    n += px[i + 3] > 200 && Math.Abs(px[i] - 0x3e) < 20 && Math.Abs(px[i + 1] - 0x2e) < 20 && Math.Abs(px[i + 2] - 0x24) < 20 ? 1 : 0;
                }

                return n;
            }

            int rind = Rind(Goods.Boar) - Rind(Goods.Meat);
            Want(alike == 0 && rind > 20, $"{alike} of the six carried in one shape, or as meat or forage (the closest, {closestTwo}, {closest:P0} apart, want {AlikeBelow:P0}); the boar's joint {(rind > 20 ? "has" : "lacks")} its rind ({rind} px of it, want over 20)");

            // §2.5: piled — nuts and roots in baskets; venison and boar joints in their own meat; rabbits and fowl laid out in braces.
            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            List<RoofPiece> Pile(Goods g)
            {
                var pieces = new List<RoofPiece>();
                PileOf(new YardKit(pieces, new RoofFrame(centre, 0, ppt)), g, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
                return pieces;
            }

            bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);
            Want(Has(Pile(Goods.Nuts), "basket") && Has(Pile(Goods.Roots), "basket") && !Pile(Goods.Nuts).Any(p => p.Part == "Nuts"),
                "nuts or roots are not piled in baskets");
            Color JointOf(Goods g) => Pile(g).First(p => p.Part == "joint" && p.Kind == RoofPieceKind.Fill).Colour;
            Want(!JointOf(Goods.Venison).IsEqualApprox(JointOf(Goods.Meat)) && !JointOf(Goods.Boar).IsEqualApprox(JointOf(Goods.Venison)),
                "venison's and boar's joints are not each in their own meat");
            Want(Has(Pile(Goods.Rabbit), "rabbit") && Has(Pile(Goods.Rabbit), "rabbit ears") && Has(Pile(Goods.Wildfowl), "fowl") && Has(Pile(Goods.Wildfowl), "fowl head")
                && !Has(Pile(Goods.Rabbit), "joint") && !Has(Pile(Goods.Wildfowl), "joint"),
                "rabbits and fowl are not laid out as themselves, or piled as joints");

            return faults.Count == 0
                ? $"[widths] wild game: ✅ deer in the deep wood, boar at its edge, fowl by the water, rabbits by the fields (one open tile in {oneIn:F1}); a rabbit sits {sitting:P0} of the time and hops in an arc; the boar low and dark with its crest, snout and tusk, the sheep unchanged; the snares out for a hunter walking out to a run and at it, none in the woods, going home, for a child or a forager; the peg and the noose two beats and no arrow loosed; the six carried each its own shape, the closest, {closestTwo}, {closest:P0} apart, the boar's rind {rind} px (the game on the shoulder, nuts and roots in a basket); nuts and roots piled in baskets, venison and boar in their own meat, rabbits and fowl in braces"
                : $"[widths] wild game: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the wild game probe threw: {e}");
            return $"[widths] wild game: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}

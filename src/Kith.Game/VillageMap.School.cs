using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE SCHOOL'S YARD — THE PLAYGROUND (A445, <c>specs/building-yards.md §3.5</c>; Joe's pick of three mocked on his Ashbourne,
/// <i>"Yes, S1 and I0"</i>). Until it the school was the one workplace with no yard (`art-inventory.md §15` row 1): a square shingle
/// roof on its whole ground. Now, in the library's layout — the roof at the back, a strip in front on the door's side, the roof
/// drawn a little shallower (<see cref="SchoolRoofDepth"/>) so the children have room — <b>trodden earth with hopscotch scratched
/// in it, a hoop and its stick, a ball, and the school bell on its frame</b> (dressing: what the school is, always there, §2), and
/// <b>the stove's firewood stacked by the wall by the level of the school's own pile</b> (the stock rule: the school burns firewood
/// like a house since D764 and keeps it in its <c>Workplace.Store</c>; an empty pile, no wood). View only, nothing hashed.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The school's roof as a share of its depth (the library's 0.75, the granary's and tavern's 0.68): the yard is a playground.</summary>
    internal const float SchoolRoofDepth = 0.6f;

    /// <summary>The stove's woodpile at the fourth level, in tiles; shorter by level (<see cref="Firewood"/>).</summary>
    private const float SchoolWoodLength = 0.5f;

    private static readonly Color Scratched = new("#6b5238");
    private static readonly Color BellBronze = new("#b8893a");
    private static readonly Color BellShine = new("#e8c879");
    private static readonly Color BellRope = new("#c9b48a");
    private static readonly Color Ball = new("#a04a32");

    /// <summary>
    /// The playground (§3.5), in the library's front strip: the earth well trodden; on the roomier side of the door the hopscotch,
    /// and the wood by the wall at its far end; on the door's other side the bell at the far end and the hoop out by the edge;
    /// the ball between.
    /// </summary>
    private static void SchoolYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        float door = l.DoorAt;
        float roomy = door > 0.05f ? -1f : door < -0.05f ? 1f : (seed & 2) == 0 ? 1f : -1f;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, null, 0.75f);
        Hopscotch(k, l.P(door + (roomy * 0.45f), -0.25f), t);
        Hoop(k, l.P(door - (roomy * 0.35f), -0.5f), t);
        k.Thing("ball", Oval(l.P(door + (roomy * 0.08f), -0.62f), 0.035f, 0.035f, 0f, 10), Ball, 0.7f);
        SchoolBell(k, l.P(door - (roomy * 0.72f), 0.25f), t + (Mathf.Pi / 2f));
        Firewood(k, "school firewood", l.P(door + (roomy * 0.62f), 0.72f), t, SchoolWoodLength, s.Stock);
    }

    /// <summary>The squares of a hopscotch, from the start: one, one, two, one, two, one — then the round home.</summary>
    internal static readonly int[] HopscotchRow = { 1, 1, 2, 1, 2, 1 };

    /// <summary>A hopscotch scratched in the earth, its squares <see cref="HopscotchRow"/>, the round home at its end, a pebble in the third.</summary>
    private static void Hopscotch(YardKit k, Vector2 at, float t)
    {
        const float c = 0.105f;
        float start = -(HopscotchRow.Length * c) / 2f;
        var lines = new List<Vector2>();
        void Edge(float ax, float ay, float bx, float by)
        {
            lines.Add(Tn(at, ax, ay, t));
            lines.Add(Tn(at, bx, by, t));
        }

        for (int i = 0; i < HopscotchRow.Length; i++)
        {
            float x0 = start + (i * c), x1 = x0 + c;
            float half = HopscotchRow[i] == 2 ? c : c / 2f;
            Edge(x0, -half, x1, -half);
            Edge(x0, half, x1, half);
            Edge(x0, -half, x0, half);
            Edge(x1, -half, x1, half);
            if (HopscotchRow[i] == 2)
            {
                Edge(x0, 0f, x1, 0f);
            }
        }

        k.Strokes("hopscotch", lines, Scratched with { A = 0.7f }, 0f, 1.3f);
        Vector2 home = Tn(at, start + (HopscotchRow.Length * c) + (c * 0.55f), 0f, t);
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Line, "hopscotch home", k.On(Oval(home, c * 0.5f, c * 0.6f, t, 14)), Scratched with { A = 0.7f }, Width: 1.3f, Closed: true));
        k.Thing("pebble", Oval(Tn(at, start + (2.5f * c), 0.01f, t), 0.02f, 0.016f, 0.4f, 8), YardStone, 0.7f);
    }

    /// <summary>A hoop lying in the yard, and the stick that drives it.</summary>
    private static void Hoop(YardKit k, Vector2 at, float t)
    {
        Vector2[] rim = Oval(at, 0.085f, 0.085f, 0f, 20);
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Line, "hoop", k.On(rim), TimberDark, Width: 2.2f, Closed: true));
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Line, "hoop", k.On(rim), Timber, Width: 1.2f, Closed: true));
        k.Line("hoop stick", Tn(at, 0.11f, 0.03f, t), Tn(at, 0.3f, -0.07f, t), TimberDark, 1.6f);
    }

    /// <summary>The school bell from above: two posts and a beam, the bronze bell hung between, its rope.</summary>
    private static void SchoolBell(YardKit k, Vector2 at, float t)
    {
        k.Shade("bell shadow", Box(at, 0.28f, 0.1f, t), 0.9f);
        k.Thing("bell post", Oval(Tn(at, -0.11f, 0f, t), 0.028f, 0.028f, 0f, 8), TimberDark, 0.7f);
        k.Thing("bell post", Oval(Tn(at, 0.11f, 0f, t), 0.028f, 0.028f, 0f, 8), TimberDark, 0.7f);
        k.Thing("bell beam", Box(at, 0.27f, 0.04f, t), Timber, 0.8f);
        k.Thing("bell", Oval(at, 0.055f, 0.055f, 0f, 14), BellBronze, 0.9f);
        k.Fill("bell shine", Oval(at + new Vector2(-0.018f, -0.018f), 0.018f, 0.018f, 0f, 8), BellShine);
        k.Line("bell rope", Tn(at, 0f, 0.05f, t), Tn(at, 0.03f, -0.16f, t), BellRope, 1.2f);
    }
}

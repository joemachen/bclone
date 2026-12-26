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
        LeatherBall(k, l.P(door + (roomy * 0.08f), -0.62f));
        SchoolBell(k, l.P(door - (roomy * 0.72f), 0.25f), t + (Mathf.Pi / 2f));
        Firewood(k, "school firewood", l.P(door + (roomy * 0.62f), 0.72f), t, SchoolWoodLength, s.Stock);
    }
}

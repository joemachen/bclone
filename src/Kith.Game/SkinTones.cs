using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ Whose skin is which tone (A544, <c>specs/villager-art.md §3c</c>; Joe: <i>"i want to ensure a diversity of skin tones for
/// villagers in the game"</i>, and <i>"Yes, add it"</i> to children taking after their parents). A tone is a number,
/// 0 the palest to <see cref="Count"/> − 1 the darkest; the colours are <see cref="PersonPainter"/>'s.
/// </summary>
/// <remarks>
/// <para>
/// <b>Anybody from outside</b> — a founder, a nomad, kin by letter — has a tone by their id alone, over the whole range, every tone as
/// likely as the next. <b>A child of the village</b> takes after one parent or falls between the two, and may be a step lighter or
/// darker than that. Nothing else has a say: no trade, house, standing or place of coming.
/// </para>
/// <para>
/// ⛔ <b>View only.</b> Worked out from the parents the sim already keeps (<see cref="Villager.ParentIds"/>) and a hash of the id:
/// nothing is saved or hashed and the sim's dice are not touched, so it is the same after a load and the same for life.
/// </para>
/// <para>
/// ⚠️ <b>Not an average.</b> Averaging two parents halves the spread every generation, and an old village would end all one brown.
/// Taking after one parent loses almost nothing, and the step lighter or darker puts back what is lost (measured, §3c).
/// </para>
/// </remarks>
internal sealed class SkinTones
{
    /// <summary>How many tones there are.</summary>
    internal const int Count = 10;

    /// <summary>How often a child takes after one parent, the first or the second as likely; else they fall between the two.</summary>
    internal const float AfterOneParent = 0.8f;

    /// <summary>How often a child is a step lighter than that, and how often a step darker.</summary>
    internal const float AStepAside = 0.25f;

    private readonly Dictionary<int, int> _known = new();
    private SimWorld? _world;

    /// <summary>How many tones have been worked out — for the probe: once a person, never again.</summary>
    internal int Worked { get; private set; }

    /// <summary>A person's tone — worked out once a person and kept; another world, another book.</summary>
    internal int Of(SimWorld world, int id)
    {
        if (!ReferenceEquals(world, _world))
        {
            _known.Clear();
            _world = world;
        }

        if (_known.TryGetValue(id, out int known))
        {
            return known;
        }

        return WorkOut(id, ParentsIn(world));
    }

    /// <summary>The valley's book of parents. ⚠️ A method of its own, so that a tone already known, asked every frame, allocates nothing.</summary>
    private static Func<int, (int First, int Second)?> ParentsIn(SimWorld world) => id => world.FindVillager(id)?.ParentIds;

    /// <summary>
    /// The same from any book of parents (the valley's, or the probe's made-up one): null for somebody not in it, (0, 0) for nobody on
    /// record. A parent is always older than their child, so this ends; each ancestor is worked out once, whoever asks next.
    /// </summary>
    internal int WorkOut(int id, Func<int, (int First, int Second)?> parentsOf)
    {
        if (_known.TryGetValue(id, out int known))
        {
            return known;
        }

        Worked++;
        (int first, int second) = parentsOf(id) ?? (0, 0);
        int? a = first != 0 && parentsOf(first) is not null ? WorkOut(first, parentsOf) : null;
        int? b = second != 0 && parentsOf(second) is not null ? WorkOut(second, parentsOf) : null;
        return _known[id] = Born(id, a, b);
    }

    /// <summary>Pure: a tone from the two parents' — from the one known if only one is, and by the id alone if neither.</summary>
    internal static int Born(int id, int? first, int? second)
    {
        if ((first ?? second) is not int a)
        {
            return FromOutside(id);
        }

        int b = second ?? a;
        float one = PersonPainter.Hash01(id, "skin-after");
        int tone = one < AfterOneParent / 2f ? a
            : one < AfterOneParent ? b
            : (int)MathF.Round(a + ((b - a) * PersonPainter.Hash01(id, "skin-between")));
        float own = PersonPainter.Hash01(id, "skin-own");
        int aside = tone + (own < AStepAside ? -1 : own >= 1f - AStepAside ? 1 : 0);
        return aside is < 0 or >= Count ? tone : aside;
    }

    /// <summary>Pure: the tone of anybody whose parents the valley never knew.</summary>
    internal static int FromOutside(int id) => (int)(PersonPainter.Hash01(id, "skin") * Count) % Count;
}

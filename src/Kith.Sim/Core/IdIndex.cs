namespace Kith.Sim.Core;

/// <summary>
/// ⭐ Where in a list the thing with an id stands — a derived index, never hashed (D335), for the id lookups that walked the
/// whole list (the code review's finding 8, D1284): <see cref="SimWorld.FindWorkplace"/>, <see cref="SimWorld.FindVillager"/>
/// and <see cref="SimWorld.HouseholdOf"/>, asked several times a villager a tick, and the villagers' list keeps the dead.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>It checks itself rather than being told</b>, because the lists it indexes are added to and removed from in many
/// places: a hit is believed only when the list still holds that id at that place; anything else — a miss, an entry moved
/// by a removal, a thing added since — walks the list exactly as the lookup always did, and rebuilds the index when it
/// finds the id. So the answer is always the scan's (the first with that id), and an id nobody holds costs what it cost.
/// </para>
/// <para>⚠️ The sim is single-threaded, and so is every reader in the view: the index is not safe to share across threads.</para>
/// </remarks>
internal sealed class IdIndex<T>
    where T : class
{
    private readonly List<T> _list;
    private readonly Func<T, int> _idOf;
    private readonly Dictionary<int, int> _at = new();

    public IdIndex(List<T> list, Func<T, int> idOf)
    {
        _list = list ?? throw new ArgumentNullException(nameof(list));
        _idOf = idOf ?? throw new ArgumentNullException(nameof(idOf));
    }

    /// <summary>The first thing in the list with this id, or null — the scan's answer, mostly without the scan.</summary>
    public T? Find(int id)
    {
        if (_at.TryGetValue(id, out int at) && at < _list.Count && _idOf(_list[at]) == id)
        {
            return _list[at];
        }

        for (int i = 0; i < _list.Count; i++)
        {
            if (_idOf(_list[i]) == id)
            {
                Rebuild();
                return _list[i];
            }
        }

        return null;
    }

    private void Rebuild()
    {
        _at.Clear();
        for (int i = 0; i < _list.Count; i++)
        {
            _at.TryAdd(_idOf(_list[i]), i);
        }
    }
}

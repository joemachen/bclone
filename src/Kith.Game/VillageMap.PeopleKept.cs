namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE PAINTED PEOPLE ARE FREED BY HAND, AND NEVER MORE KEPT THAN THE ENGINE CAN HOLD (D1402, <c>specs/big-village-freeze.md</c>).
/// Godot's 2D renderer makes a small record for each picture drawn and had room for 4,096 of them. Past that it frees the oldest, but the
/// picture still lists it, so freeing the picture frees the record again: an error with the whole call list, 35 ms each. A village of 159
/// at 20× kept 5,212 figures and dropped the old ones for .NET to find, so one clean-up froze the game for 6 to 86 seconds.
/// ⛔ View only: nothing here is hashed.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The engine's own room for the pictures it is drawing: 4,096 if unset, 8,192 in our <c>project.godot</c>.</summary>
    internal const string EnginesRoomSetting = "rendering/2d/batching/uniform_set_cache_size";

    /// <summary>
    /// At most this many painted figures kept, well under half the engine's room: every picture file in the game (1,119) and every portrait
    /// kept (592) fit beside them. 306 people at 10× wear up to about 2,200 looks in 60 frames; with 2,048 kept they were painted over and
    /// over and a frame took a tenth longer, with 3,072 it took what it does with no limit.
    /// </summary>
    internal const int MostPeopleKept = 3072;

    /// <summary>How many go at once when one too many is kept, so the oldest are looked for once in this many paintings and not at each.</summary>
    internal const int PeopleLetGoAtOnce = 256;

    /// <summary>Figures let go and not yet freed: the canvas may still be showing them (A261's trap), so they wait for the next draw.</summary>
    private readonly List<PersonCache> _peopleGoing = new();

    /// <summary>The frame of the draw before this one: whoever was drawn in it is never let go for want of room.</summary>
    private ulong _peopleDrawnAt;

    /// <summary>The kept figure for a key. One this map borrowed may have been freed by the map that painted it: then there is none.</summary>
    private PersonCache? KeptPerson(FigureKey key)
    {
        if (!_people.TryGetValue(key, out PersonCache? held))
        {
            return null;
        }

        if (!held.Freed)
        {
            return held;
        }

        _people.Remove(key);
        return null;
    }

    /// <summary>Forgets a figure, and has it freed at a later draw if this map painted it. A borrowed one is its painter's to free.</summary>
    private void LetThePersonGo(FigureKey key, PersonCache held)
    {
        _people.Remove(key);
        if (ReferenceEquals(held.PaintedBy, this))
        {
            _peopleGoing.Add(held);
        }
    }

    /// <summary>Frees the figures let go before this draw, but for any that a still picture has drawn since: those wait another.</summary>
    private void FreeThePeopleLetGo(ulong frame) => _peopleGoing.RemoveAll(held =>
    {
        if (held.LastDrawn + 1 >= frame)
        {
            return false;
        }

        held.Free();
        return true;
    });

    /// <summary>
    /// With more than <see cref="MostPeopleKept"/> kept, the ones out of use longest are let go. A look on nobody's back is painted again
    /// if it is worn again, off the main thread as ever (D1192), and the person keeps the look they had until it is ready.
    /// </summary>
    private void KeepOnlyWhatTheEngineCanHold()
    {
        if (_people.Count <= MostPeopleKept)
        {
            return;
        }

        var oldest = new List<KeyValuePair<FigureKey, PersonCache>>(_people.Count);
        foreach (KeyValuePair<FigureKey, PersonCache> kept in _people)
        {
            if (kept.Value.LastDrawn < _peopleDrawnAt)
            {
                oldest.Add(kept);
            }
        }

        oldest.Sort((a, b) => a.Value.LastSeen != b.Value.LastSeen
            ? a.Value.LastSeen.CompareTo(b.Value.LastSeen)
            : a.Value.LastDrawn.CompareTo(b.Value.LastDrawn));
        int going = Math.Min(oldest.Count, _people.Count - MostPeopleKept + PeopleLetGoAtOnce);
        for (int i = 0; i < going; i++)
        {
            LetThePersonGo(oldest[i].Key, oldest[i].Value);
        }
    }

    /// <summary>Every figure this map painted, freed now: the map is leaving (another save opened, the title, a still picture done with).</summary>
    private void FreeEveryPerson()
    {
        foreach (PersonCache held in _people.Values)
        {
            if (ReferenceEquals(held.PaintedBy, this))
            {
                held.Free();
            }
        }

        _people.Clear();
        foreach (PersonCache held in _peopleGoing)
        {
            held.Free();
        }

        _peopleGoing.Clear();
        _personShadow?.Free();
        _personShadow = null;
    }

    public override void _ExitTree() => FreeEveryPerson();
}

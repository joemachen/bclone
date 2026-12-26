using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>The probe's <c>people kept:</c> line (D1402, <c>specs/big-village-freeze.md §5</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// The painted people never outgrow the engine's room for them, are freed by the map that painted them and only once nothing shows them,
    /// and a map leaving frees its own. ⚠️ Nothing is drawn headless, so the engine's own errors are the window's to show (§4).
    /// </summary>
    private string ThePeopleKeptHold()
    {
        var faults = new List<string>();
        int room = ProjectSettings.GetSetting(EnginesRoomSetting, 0).AsInt32();
        if (room < MostPeopleKept * 2)
        {
            faults.Add($"the engine has room for {room} pictures and {MostPeopleKept} people may be kept (want half its room at most)");
        }

        VillageMap painter = new(), still = new();
        static FigureKey Key(int id) => new(id, LifeStage.Adult, null, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false);
        var dot = new PaintedFigure(1, 1, new byte[4], 0f, 0f);
        const int fewDrawn = 5, over = 300;
        const ulong lastDraw = 100_000;
        var all = new List<PersonCache>();

        // The oldest five were drawn in the last draw; the rest are older the lower their number, and none of them is on screen.
        painter._peopleDrawnAt = lastDraw;
        int most = 0;
        for (int i = 0; i < MostPeopleKept + over; i++)
        {
            PersonCache made = painter.KeepThePainting(Key(i), dot, (ulong)i + 1);
            if (i < fewDrawn)
            {
                made.DrawnAt(lastDraw);
                made.LastSeen = 0;
            }

            all.Add(made);
            most = System.Math.Max(most, painter._people.Count);
        }

        if (most > MostPeopleKept)
        {
            faults.Add($"{most} people kept at once (want {MostPeopleKept} at most)");
        }

        if (Enumerable.Range(0, fewDrawn).Any(i => painter.KeptPerson(Key(i)) is null))
        {
            faults.Add("somebody drawn in the last draw was let go to make room");
        }

        PersonCache let = all[fewDrawn], newest = all[^1];
        if (painter.KeptPerson(Key(fewDrawn)) is not null || painter.KeptPerson(Key(all.Count - 1)) is null)
        {
            faults.Add("to make room the newest went and the longest unused stayed");
        }

        // Let go is not freed: what is on screen may still be it, or a still picture may draw it the frame after.
        if (all.Any(p => p.Freed))
        {
            faults.Add($"{all.Count(p => p.Freed)} were freed in the draw that let them go (want none until the next)");
        }

        let.DrawnAt(lastDraw + 1);
        painter._peopleSwept = lastDraw;
        painter.ForgetUnseenPeople(lastDraw + 2);
        int gone = all.Count - painter._people.Count, freed = all.Count(p => p.Freed);
        if (let.Freed || freed != gone - 1 || freed == 0)
        {
            faults.Add($"at the next draw {freed} of the {gone} let go were freed, the one a still picture had just drawn {(let.Freed ? "among them" : "not")} (want all but that one)");
        }

        // Borrowed: a still picture forgets a figure without freeing it, and has none once its painter has freed it.
        FigureKey last = Key(all.Count - 1);
        still._people[last] = newest;
        still.LetThePersonGo(last, newest);
        still.ForgetUnseenPeople(lastDraw + 10_000);
        still._people[last] = newest;
        still._ExitTree();
        if (newest.Freed)
        {
            faults.Add("a still picture freed a figure it had only borrowed");
        }

        // Long unseen, everybody goes; and a map that leaves frees whoever is left.
        painter._peopleSwept = 0;
        painter.ForgetUnseenPeople(lastDraw + 700);
        int swept = painter._people.Count;
        painter.ForgetUnseenPeople(lastDraw + 702);
        still._people[last] = newest;
        bool stillHasIt = still.KeptPerson(last) is not null;
        if (swept != 0 || !all.All(p => p.Freed) || stillHasIt)
        {
            faults.Add($"unseen for 700 frames, {swept} were kept and {all.Count(p => !p.Freed)} never freed; a still picture {(stillHasIt ? "would draw a freed one" : "has none")} (want none, none, none)");
        }

        PersonCache left = painter.KeepThePainting(last, dot, 1);
        painter._ExitTree();
        if (!left.Freed || GodotObject.IsInstanceValid(left.Texture))
        {
            faults.Add("a map that left the screen kept its figures");
        }

        painter.Free();
        still.Free();
        return faults.Count == 0
            ? $"[widths] people kept: ✅ {most} at most of the engine's room for {room}, the longest unused let go first and nobody on screen; freed at the next draw and not before, never by a still picture that borrowed them; all freed when long unseen, and when the map leaves"
            : $"[widths] people kept: ❌ {string.Join("; ", faults)}";
    }
}

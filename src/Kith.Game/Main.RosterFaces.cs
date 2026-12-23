using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The alternate UI's step 5 (<c>alternate-ui.md §2</c> row 19, Joe's call 4, A576: <i>small portraits in the People list, in both
/// looks</i>): each row of the People list (<see cref="MakeTheRoster"/>) shows the villager's painted face (A548) before their name, in
/// its own painted ring, at the trade icon's size, so the row stands no taller.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>Never painted per frame, and never all at once.</b> A face takes milliseconds to put together; a village of 200 would stop the
/// game for most of a second the first time the list is shown. So a row whose face is not made yet shows a blank of its size (the name
/// does not move when the face comes), and the list paints <see cref="RosterFacesPerFrame"/> a frame while it is open, in the list's
/// order, until every row has its own. A face is kept by its key (<see cref="VillagerPortraits.ListFaceOf"/>), so the list, rebuilt
/// each tick, finds it made and paints nothing.
/// </para>
/// <para>The same in both looks: the parchment and the oak show the same faces.</para>
/// </remarks>
public partial class Main
{
    /// <summary>Faces painted a frame while the list is open, at most.</summary>
    internal const int RosterFacesPerFrame = 1;

    /// <summary>Each listed villager's face as the list last asked for it — a face painted for a key since gone is not put on a row.</summary>
    private readonly Dictionary<int, PortraitKey> _rosterFaceWanted = new();

    /// <summary>The rows still waiting for their face, by villager, in the list's order; and the same as a set, to ask quickly.</summary>
    private readonly Queue<int> _rosterFacesWaiting = new();

    private readonly HashSet<int> _rosterFacesQueued = new();

    /// <summary>One row's face, as the list is rebuilt: the painted one if it is made, else the blank and the face queued.</summary>
    private void FaceTheRosterRow(TreeItem item, int id, SimWorld world)
    {
        if (world.FindVillager(id) is not Villager villager)
        {
            return;
        }

        PortraitKey key = _map.PortraitKeyOf(world, villager, close: true);
        _rosterFaceWanted[id] = key;
        Texture2D? face = VillagerPortraits.ListFaceHad(key);
        item.SetIcon(0, face ?? VillagerPortraits.ListFaceBlank);
        item.SetIconMaxWidth(0, (int)VillagerPortraits.ListFace);
        if (face is null && _rosterFacesQueued.Add(id))
        {
            _rosterFacesWaiting.Enqueue(id);
        }
    }

    /// <summary>A frame's share of the waiting faces, while the list is open (the probe may ask with it shut).</summary>
    private void PaintTheRosterFaces(bool evenShut = false)
    {
        if (_rosterFacesWaiting.Count == 0 || (!evenShut && !_roster.IsVisibleInTree()))
        {
            return;
        }

        for (int n = 0; n < RosterFacesPerFrame && _rosterFacesWaiting.Count > 0; n++)
        {
            int id = _rosterFacesWaiting.Dequeue();
            _rosterFacesQueued.Remove(id);
            int at = _rosterItems.FindIndex(r => r.Id == id);
            if (at < 0 || !_rosterFaceWanted.TryGetValue(id, out PortraitKey key))
            {
                continue; // gone from the list since: nothing to paint for
            }

            _rosterItems[at].Item.SetIcon(0, VillagerPortraits.ListFaceOf(key));
        }
    }

    /// <summary>
    /// The probe's part for step 5 (<c>alternate-ui.md §3.5</c>), in whichever look is worn: every row a face slot at the trade icon's
    /// size; at most <see cref="RosterFacesPerFrame"/> painted a frame; once painted, every row its own villager's face and no blank; a
    /// rebuilt list painting nothing again; each face round in its painted ring.
    /// </summary>
    private string TheRosterFacesStand(List<string> faults)
    {
        SimWorld world = _loop.World;
        VillagerPortraits.ForgetListFaces();
        _rosterFacesWaiting.Clear();
        _rosterFacesQueued.Clear();
        _rosterBuiltFrom = default;
        int paintedWas = VillagerPortraits.ListFacesPainted;
        RefreshRoster(world); // a frame: rebuilt from none made, then its share painted if the list is open
        if (VillagerPortraits.ListFacesPainted == paintedWas)
        {
            PaintTheRosterFaces(evenShut: true); // the list shut in this run: the frame's share asked for by hand
        }

        int oneFrame = VillagerPortraits.ListFacesPainted - paintedWas;
        var items = _rosterItems.Select(r => r.Item).ToList();
        if (items.Count == 0)
        {
            faults.Add("the People list has no rows to face");
            return "no rows";
        }

        // at the trade icon's side, read from the icons and not from the face's own constant, so a row stands no taller than its trade makes it
        if (items.Any(i => i.GetIcon(0) is null || i.GetIconMaxWidth(0) > (int)UiIcons.Side))
        {
            faults.Add($"a People row has no face slot, or one wider than the trade icon's {UiIcons.Side:F0} px");
        }

        // a frame's share, no more: from none made, the rest of the rows left waiting (a list longer than a frame's share, or it proves nothing)
        int waiting = _rosterItems.Count;
        if (oneFrame < 1 || oneFrame > RosterFacesPerFrame || _rosterFacesWaiting.Count != waiting - oneFrame || waiting <= RosterFacesPerFrame)
        {
            faults.Add($"a frame painted {oneFrame} faces (at most {RosterFacesPerFrame}), leaving {_rosterFacesWaiting.Count} of {waiting} rows waiting");
        }

        for (int frame = 0; frame < 400 && _rosterFacesWaiting.Count > 0; frame++)
        {
            PaintTheRosterFaces(evenShut: true);
        }

        var wrong = new List<string>();
        foreach ((int id, TreeItem item) in _rosterItems)
        {
            if (world.FindVillager(id) is not Villager v
                || !ReferenceEquals(item.GetIcon(0), VillagerPortraits.ListFaceHad(_map.PortraitKeyOf(world, v, close: true))))
            {
                wrong.Add(item.GetText(0));
            }
        }

        if (wrong.Count > 0 || _rosterFacesWaiting.Count > 0)
        {
            faults.Add($"once painted, {wrong.Count} rows do not show their own face ({string.Join(", ", wrong.Take(3))}), {_rosterFacesWaiting.Count} still waiting");
        }

        // rebuilt (as every tick does), nothing painted again and nothing waiting
        int paintedOnce = VillagerPortraits.ListFacesPainted;
        _rosterBuiltFrom = default;
        RefreshRoster(world);
        if (VillagerPortraits.ListFacesPainted != paintedOnce || _rosterFacesWaiting.Count > 0
            || _rosterItems.Any(r => ReferenceEquals(r.Item.GetIcon(0), VillagerPortraits.ListFaceBlank)))
        {
            faults.Add($"the list rebuilt painted {VillagerPortraits.ListFacesPainted - paintedOnce} faces again, {_rosterFacesWaiting.Count} waiting");
        }

        // round in its painted ring: the middle painted, the corners clear
        string ring = "no face";
        if (_rosterItems[0].Item.GetIcon(0) is Texture2D face && face.GetImage() is { } pixels)
        {
            int s = pixels.GetWidth();
            float middle = pixels.GetPixel(s / 2, s / 2).A, corner = Mathf.Max(pixels.GetPixel(1, 1).A, pixels.GetPixel(s - 2, s - 2).A);
            ring = $"{s} px made, its middle {middle:F2} opaque, its corners {corner:F2}";
            // made at least twice the side it is drawn at, so it is crisp at Joe's 1.8 scale
            if (s < 2 * UiIcons.Side || middle < 0.9f || corner > 0.1f)
            {
                faults.Add($"a People face is not round in its ring: {ring}");
            }

            // the face the family tree shows over their name (A548), made smaller — not the whole portrait, which is round in a ring too
            if (world.FindVillager(_rosterItems[0].Id) is Villager first
                && VillagerPortraits.Of(_map.PortraitKeyOf(world, first, close: true)).GetImage() is { } tree)
            {
                tree.Resize(s, s, Image.Interpolation.Bilinear);
                double off = 0;
                int read = 0;
                for (int y = 0; y < s; y += 2)
                {
                    for (int x = 0; x < s; x += 2)
                    {
                        Color a = pixels.GetPixel(x, y), t = tree.GetPixel(x, y);
                        if (a.A > 0.9f && t.A > 0.9f)
                        {
                            off += (Mathf.Abs(a.R - t.R) + Mathf.Abs(a.G - t.G) + Mathf.Abs(a.B - t.B)) / 3f;
                            read++;
                        }
                    }
                }

                double mean = read == 0 ? 1 : off / read;
                ring += $", {mean:F3} off the tree's face";
                if (mean > 0.09) // as built 0.045 (the tree's face made smaller another way); the whole portrait 0.142
                {
                    faults.Add($"a People face is not the face the family tree shows: {mean:F3} off it on average");
                }
            }
        }

        // shut, the list paints nothing: none made, the list hidden, a frame — then shown, and painted again to leave it as it was
        VillagerPortraits.ForgetListFaces();
        _rosterFacesWaiting.Clear();
        _rosterFacesQueued.Clear();
        bool shownWas = _roster.Visible;
        _roster.Visible = false;
        int shutWas = VillagerPortraits.ListFacesPainted;
        _rosterBuiltFrom = default;
        RefreshRoster(world);
        int paintedShut = VillagerPortraits.ListFacesPainted - shutWas;
        _roster.Visible = shownWas;
        for (int frame = 0; frame < 400 && _rosterFacesWaiting.Count > 0; frame++)
        {
            PaintTheRosterFaces(evenShut: true);
        }

        if (paintedShut != 0)
        {
            faults.Add($"with the list shut a frame painted {paintedShut} faces");
        }

        return $"the People list's faces (both looks): {items.Count} rows, each {VillagerPortraits.ListFace:F0} px; {waiting} waiting, "
             + $"{oneFrame} painted in a frame, all {paintedOnce - paintedWas} in {Mathf.CeilToInt(waiting / (float)RosterFacesPerFrame)} frames, "
             + $"each row its own; rebuilt, none painted again; shut, none painted; {ring}";
    }
}

using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ A stone's click (`chronicle.md §3.3`, piece 3, D1146; `cemetery.md §5.3`'s unbuilt <i>"Click it: the stone's card"</i>): a click on a
/// grave — its stone or its mound — opens the person's page; anywhere else in the yard is still the cemetery's card.
/// </summary>
public partial class VillageMap
{
    /// <summary>A stone's click: the villager who lies there.</summary>
    public event System.Action<int>? StoneClicked;

    /// <summary>
    /// ⭐ A waiting body's click (D1270, Joe's Ravenscar: <i>"when the player clicks on a wrapped up body, it should say what/who they are
    /// clicking"</i>): the one under the cloth — where they fell, or set down by the gate — whose page opens, as a stone's does.
    /// </summary>
    public event System.Action<int>? WaitingDeadClicked;

    /// <summary>The cloth's slack beyond its own drawn edge, in screen pixels, so a body far out on the map is a target you can hit (D113).</summary>
    private const float ClothSlack = 5f;

    /// <summary>
    /// The waiting dead whose cloth is under the point, if any — the cloths <see cref="DrawTheWaitingDead"/> draws, and asked of nothing
    /// else: one laid out indoors or in a groundskeeper's arms is not on the ground to be clicked. The nearest wins; a tie, the earlier dead.
    /// </summary>
    private int? WaitingDeadUnder(Vector2 screen)
    {
        if (_world is not SimWorld world)
        {
            return null;
        }

        int? best = null;
        float nearest = float.MaxValue;
        void Ask(int id, Vector2 centre, Vector2 along, float scale)
        {
            if (OnTheCloth(screen - centre, along, _pixelsPerTile, scale) is float near && near < nearest)
            {
                (best, nearest) = (id, near);
            }
        }

        foreach (int id in world.Unburied)
        {
            if (world.FindVillager(id) is Villager dead && !world.IsBeingCarried(dead) && !world.LaidOutIndoors(dead))
            {
                Ask(id, ToScreen(dead.Position), new Vector2(1f, 0f), 1f);
            }
        }

        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager keeper = world.Villagers[i];
            if (keeper.Alive && keeper.CarryingTheDead != 0 && LaidByTheGate(keeper.State, carrying: true)
                && world.FindWorkplace(keeper.WorkplaceId) is { Kind: JobKind.Groundskeeper } c)
            {
                (RoofFrame frame, _, float hd) = CemeteryFrameOf(c);
                Ask(keeper.CarryingTheDead, frame.At(ByTheGateLocal(hd)), frame.Turn(new Vector2(1f, 0f)), 1f);
            }
        }

        return best;
    }

    /// <summary>
    /// Pure: how far a point lies from a cloth's middle — <paramref name="offset"/> from it, in screen pixels — if it falls on the cloth
    /// <see cref="DrawTheCloth"/> draws there (its length along <paramref name="along"/>, its width across), or within
    /// <see cref="ClothSlack"/> of it; null off it.
    /// </summary>
    internal static float? OnTheCloth(Vector2 offset, Vector2 along, float pixelsPerTile, float scale)
    {
        Vector2 u = along.LengthSquared() > 1e-8f ? along.Normalized() : new Vector2(1f, 0f);
        float halfLong = (pixelsPerTile * ClothLong * scale / 2f) + ClothSlack;
        float halfWide = (pixelsPerTile * ClothWide * scale / 2f) + ClothSlack;
        float x = offset.Dot(u) / halfLong, y = offset.Dot(new Vector2(-u.Y, u.X)) / halfWide;
        return (x * x) + (y * y) <= 1f ? offset.Length() : null;
    }

    /// <summary>
    /// <c>cloth:</c> — a cloth at the probe's own scale, drawn across and turned along a gate: its middle, its ends and its sides answer,
    /// a point a tile off and one past its side do not; and far out on the map (8 pixels a tile) the slack still gives a target.
    /// </summary>
    internal static string TheClothIsPicked()
    {
        var faults = new List<string>();
        foreach ((float ppt, Vector2 along) in new[] { (40f, new Vector2(1f, 0f)), (40f, new Vector2(0.6f, 0.8f)), (40f, new Vector2(0f, 1f)), (8f, new Vector2(1f, 0f)) })
        {
            Vector2 u = along.Normalized(), v = new(-u.Y, u.X);
            float l = ppt * ClothLong / 2f, w = ppt * ClothWide / 2f;
            (string Where, Vector2 At, bool Hit)[] asks =
            {
                ("its middle", Vector2.Zero, true), ("an end", u * l * 0.95f, true), ("the other end", -u * l * 0.95f, true),
                ("a side", v * w * 0.95f, true), ("a tile off", u * (l + ppt + ClothSlack), false),
                ("past its side", v * (w + ClothSlack + 3f), false),
            };
            foreach ((string where, Vector2 at, bool hit) in asks)
            {
                if ((OnTheCloth(at, along, ppt, 1f) is not null) != hit)
                {
                    faults.Add($"at {ppt} px a tile along {along}, {where} {(hit ? "missed" : "answered")}");
                }
            }
        }

        return faults.Count > 0
            ? $"[widths] cloth: ❌ {string.Join("; ", faults)}"
            : "[widths] cloth: ✅ a waiting body's cloth answers at its middle, ends and sides, across and turned along a gate, and far out "
                + "on the map; a tile off it and past its side, nothing";
    }

    /// <summary>How near a click must fall to a stone's head, or to the middle of its mound, in tiles.</summary>
    private const float StoneReach = 0.22f, MoundReach = 0.26f;

    /// <summary>The villager whose grave is under the point, if any — in each cemetery's own frame, as its yard is laid.</summary>
    private int? StoneUnder(Vector2 screen)
    {
        if (_world is not SimWorld world)
        {
            return null;
        }

        foreach (Workplace c in world.Workplaces)
        {
            if (c is not { Kind: JobKind.Groundskeeper, IsSite: false })
            {
                continue;
            }

            IReadOnlyList<int> places = world.GravesLaidIn(c);
            (RoofFrame frame, float hw, float hd) = CemeteryFrameOf(c);
            Vector2 local = frame.Local((screen - frame.At(Vector2.Zero)) / _pixelsPerTile);
            if (PlaceUnder(local, hw, hd, GraveRowOf(c), places) is int place)
            {
                return places[place];
            }
        }

        return null;
    }

    /// <summary>
    /// Pure: the grave place whose stone or mound a point in the yard's own frame falls on — the nearest within reach, a laid one only.
    /// </summary>
    internal static int? PlaceUnder(Vector2 local, float hw, float hd, int wide, IReadOnlyList<int> places)
    {
        int? best = null;
        float nearest = float.MaxValue;
        for (int k = 0; k < places.Count; k++)
        {
            if (places[k] == 0)
            {
                continue;
            }

            Vector2 head = GraveHeadLocal(k, hw, hd, wide, places.Count);
            float toHead = local.DistanceTo(head), toMound = local.DistanceTo(head + new Vector2(0f, GraveMiddleFromHead));
            float near = Mathf.Min(toHead <= StoneReach ? toHead : float.MaxValue, toMound <= MoundReach ? toMound : float.MaxValue);
            if (near < nearest)
            {
                nearest = near;
                best = k;
            }
        }

        return best;
    }

    /// <summary>
    /// <c>stones:</c> — a yard of twenty places, every other one laid, turned and on screen as the map draws it: each laid stone, a
    /// point just beside it and its mound answer with their own place, a free one and the hedge with nothing.
    /// </summary>
    internal static string TheStonesArePicked()
    {
        const float hw = 2f * CemeteryShare, hd = 2.5f * CemeteryShare, ppt = 40f;
        const int wide = 4;
        var places = Enumerable.Range(0, 20).Select(k => k % 2 == 0 ? 100 + k : 0).ToList();
        var faults = new List<string>();
        var frame = new RoofFrame(new Vector2(500f, 300f), 9000, ppt);
        int? Pick(Vector2 local) => PlaceUnder(frame.Local((frame.At(local) - frame.At(Vector2.Zero)) / ppt), hw, hd, wide, places);
        for (int k = 0; k < places.Count; k++)
        {
            Vector2 head = GraveHeadLocal(k, hw, hd, wide, places.Count);
            int? want = places[k] != 0 ? k : null;
            bool laidAnswers = places[k] == 0
                || (Pick(head + new Vector2(0f, GraveMiddleFromHead)) == k && Pick(head + new Vector2(0.15f, 0f)) == k);
            if (Pick(head) != want || !laidAnswers)
            {
                string Said(Vector2 at) => Pick(at)?.ToString() ?? "nothing";
                faults.Add($"place {k}: its stone answered {Said(head)}, beside it {Said(head + new Vector2(0.15f, 0f))}, its mound "
                    + $"{Said(head + new Vector2(0f, GraveMiddleFromHead))} (want {want?.ToString() ?? "nothing"})");
            }
        }

        if (Pick(new Vector2(hw + 0.5f, 0f)) is int outside)
        {
            faults.Add($"the hedge answered place {outside}");
        }

        return faults.Count > 0
            ? $"[widths] stones: ❌ {string.Join("; ", faults)}"
            : "[widths] stones: ✅ ten laid stones, a point beside each and their mounds answer with their own place through a turned yard; the free places and the hedge with nothing";
    }
}

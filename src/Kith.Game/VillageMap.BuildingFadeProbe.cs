using Godot;
using Kith.Sim.Core;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ The probe's <c>building fade:</c> line (A388, <c>specs/field-fade.md §6</c>). A finished building's share: 0 at its
    /// raise, a half 2 ticks on, whole at 4; the founding's (a raise of 0) whole; a building seen again with a later raise (rebuilt
    /// where it stood) whole, as its old look crossfades instead. A house emptied eases to its quarter from where it was. A look
    /// laid again where it stands keeps the old, from now, and no more than <see cref="LooksKept"/> of them.
    /// </summary>
    /// <remarks>
    /// ⚠️ Its roofs are laid far off the map and taken out of the cache at once; its objects are its own. ⚠️ The probe's valley stands
    /// at tick 0 with nothing between ticks, so "now" is 0 and a fade stamped 0 cannot be told from one stamped now (A388's red-check
    /// scored zero there): the line runs half a tick on, and puts the map's share back.
    /// </remarks>
    internal string TheBuildingsFade()
    {
        double between = _alpha;
        _alpha = 0.5;
        try
        {
            return TheBuildingsFadeHalfATickOn();
        }
        finally
        {
            _alpha = between;
        }
    }

    private string TheBuildingsFadeHalfATickOn()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] building fade: ⛔ no world to draw";
        }

        var faults = new List<string>();
        if (RaisedFadeAt(0) != 0f || Mathf.Abs(RaisedFadeAt(2) - 0.5f) > 1e-4f || RaisedFadeAt(4) != 1f)
        {
            faults.Add($"the fade-in {RaisedFadeAt(0):F2}, {RaisedFadeAt(2):F2}, {RaisedFadeAt(4):F2} at 0, 2 and 4 ticks (want 0, 0.5, 1)");
        }

        // A building of the probe's own, raised now, then raised again where it stands; and one of the founding.
        ulong now = (ulong)world.Tick;
        object raised = new(), founding = new();
        float fresh = RaisedFadeIn(raised, now + 1);
        float again = RaisedFadeIn(raised, now + 2);
        float first = RaisedFadeIn(founding, 0);
        if (fresh > 0f || again != 1f || first != 1f)
        {
            faults.Add($"a building raised a tick ahead shows {fresh:F2} (want 0), raised again {again:F2} (want 1), the founding's {first:F2} (want 1)");
        }

        // A house emptied two ticks ago eases half-way to its quarter; one first seen snaps.
        const int house = -987_654;
        float snapped = HomeShown(house, 0.25f);
        _homesShown[house] = (1f, 0.25f, FadeNow - 2.0);
        float half = HomeShown(house, 0.25f);
        _homesShown[house] = (1f, 1f, FadeNow);
        float turned = HomeShown(house, 0.25f);
        _homesShown.Remove(house);
        if (snapped != 0.25f || Mathf.Abs(half - 0.625f) > 1e-3f || turned != 1f)
        {
            faults.Add($"a house first seen empty shows {snapped:F2} (want 0.25), half-way {half:F3} (want 0.625), the tick it empties {turned:F2} (want 1)");
        }

        // A look laid again where it stands keeps the old, and only so many.
        var far = new Vector2(-9_999f, -9_999f);
        var look = new RoofLook(RoofForm.Cart, RoofMaterial.Boards);
        RoofCache? laid = null;
        var all = new List<RoofCache>();
        bool keptTheOld = true;
        try
        {
            for (int k = 0; k < 6; k++)
            {
                var signature = new RoofSignature(look, far, 1f, 1f, 0, new Color(0.1f * k, 0.5f, 0.5f), false, null, far, 1);
                laid = CachedRoof(signature);
                keptTheOld &= k == 0 ? laid.Was is null : laid.Was == all[k - 1];
                all.Add(laid);
            }

            int kept = 0;
            for (RoofCache c = laid!; c.Was is RoofCache was; c = was)
            {
                kept++;
            }

            if (!keptTheOld || Math.Abs(all[^1].WasSince - FadeNow) > 1e-6 || kept != LooksKept)
            {
                faults.Add($"a look laid again keeps {(keptTheOld ? "the old" : "not the old")}, {kept} old looks (want {LooksKept}), since {all[^1].WasSince:F2} (want {FadeNow:F2})");
            }
        }
        finally
        {
            _roofCache.Remove(far);
        }

        return faults.Count == 0
            ? $"[widths] building fade: ✅ a finished building fades in over {FieldFadeTicks:F0} ticks from its raise, the founding's and a rebuild's whole; an emptied house eases to its quarter; a look laid again where it stands keeps the old to fade out, at most {LooksKept}"
            : $"[widths] building fade: ⛔ {string.Join("; ", faults)}";
    }
}

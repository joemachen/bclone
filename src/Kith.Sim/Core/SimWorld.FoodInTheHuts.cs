using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ Food waiting in the huts (`specs/food-in-the-huts.md`, D964): the shelves thin while a food hut is swollen — the
/// marketers' first stage (§3) and the warning's card sentence and season line (§4).
/// </summary>
/// <remarks>
/// Joe's Ravenscar, Year 26: 2,742 food held, 1,914 of it in the lodge and 318 on the shelves, and the Fuller family starved
/// beside it. Households take from shelves only (D370, D372), so food in a hut feeds nobody until it is carried in.
/// </remarks>
public sealed partial class SimWorld
{
    // ⛔ `IsAFoodHut` — a hunter's lodge, a fishing hut, a forager's hut, by kind — is gone (D1184, `food-reaches-the-table.md §3.2`).
    // A barn's buffer held 21,600 meat for years beside it, the fifth building kind (after D362, D665, D683, D964) to stall the same
    // way, each fixed for its own kind. One rule now: any standing workplace whose buffer holds food at or above half its room
    // (`BufferIsSwollen`, which is false for a site and for a buffer with no food).

    /// <summary>
    /// Whether the shelves hold less than <paramref name="perHead"/> food for every living villager (§3, §4). At nought it is
    /// never so — no shelf holds less than nothing — which is how nought turns the rule that asks off.
    /// </summary>
    public bool TheShelvesAreThin(int perHead) => FoodInGranaries() < (long)Population * perHead;

    /// <summary>
    /// ⭐ The warning (§4): with the shelves under <c>hut_warning_per_head</c> a head, the swollen food hut holding the most
    /// food — or null while the shelves are not thin, or no food hut is swollen. Ties go to the first in the list (D15).
    /// </summary>
    public Workplace? FoodWaitingInAHut()
    {
        if (!TheShelvesAreThin(Config.HutWarningPerHead))
        {
            return null;
        }

        Workplace? best = null;
        int most = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace hut = Workplaces[i];
            if (BufferIsSwollen(hut) && FoodIn(hut.Store) > most)
            {
                most = FoodIn(hut.Store);
                best = hut;
            }
        }

        return best;
    }

    /// <summary>
    /// The card's sentence for a swollen food hut while the shelves are thin (§4), or null when the warning does not hold
    /// for this hut: <i>"Only 318 food on the shelves for 22 people, and 1,914 waiting here, 24 armfuls — Agward carries it in
    /// alone. More hands here, or a granary beside it, would bring it in."</i>
    /// </summary>
    public string? FoodWaitingNote(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        if (!BufferIsSwollen(hut) || !TheShelvesAreThin(Config.HutWarningPerHead))
        {
            return null;
        }

        return $"Only {FoodInGranaries().Grouped()} food on the shelves for {Population} people, and {FoodIn(hut.Store).Grouped()} "
            + $"waiting here, {Armfuls(ArmfulsWaitingIn(hut))} — {WhoCarriesItIn(hut)}. {WhatWouldBringItIn(hut, "here")}";
    }

    /// <summary>
    /// ⭐ The season's line (§4): at each season's turn while the warning holds, once — derived from the clock, so nothing is
    /// saved. Asked by <c>NeedsSystem</c>.
    /// </summary>
    internal void SayWhereTheFoodIsWaiting()
    {
        if (FoodWaitingInAHut() is not Workplace hut)
        {
            return;
        }

        Narrate($"The food is waiting in the huts — {FoodIn(hut.Store).Grouped()} in the {hut.Name}, only "
            + $"{FoodInGranaries().Grouped()} on the shelves for {Population} people. {WhatWouldBringItIn(hut, $"at the {hut.Name}")}",
            LogCategory.Warning);
    }

    /// <summary>Who is carrying a hut's food in — its seated workers by name, or nobody.</summary>
    private string WhoCarriesItIn(Workplace hut)
    {
        var names = new List<string>();
        for (int i = 0; i < hut.WorkerIds.Count; i++)
        {
            if (FindVillager(hut.WorkerIds[i]) is { Alive: true } worker)
            {
                names.Add(worker.Name);
            }
        }

        return names.Count switch
        {
            0 => "nobody is carrying it in",
            1 => $"{names[0]} carries it in alone",
            2 => $"{names[0]} and {names[1]} carry it in",
            _ => $"its {names.Count} {JobsCatalog.PluralOf(hut.Kind)} carry it in",
        };
    }

    /// <summary>What would bring it in — a handcart offered only to a hut that can own one and has none (§5, D965),
    /// and only once the village can make one (D1381).</summary>
    private string WhatWouldBringItIn(Workplace hut, string where) =>
        hut.IsAHutCartOwner && hut.HandcartUses <= 0 && KnowsOf(Goods.Handcart)
            ? $"More hands {where}, a handcart for it, or a granary beside it, would bring it in."
            : $"More hands {where}, or a granary beside it, would bring it in.";
}

using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ What a good says for itself (<c>hud.md §6.3</c>, D1383) — Joe: <i>"mousing over the food, logs, stone, tools, etc should show a
/// tooltip with more info on that resource."</i> The top board's cells and <c>more ▾</c>'s rows read these; the sim's own words, so the
/// view restates no rule (D142).
/// </summary>
/// <remarks>
/// ⭐ <b>Composed when it is asked, never per frame</b>: a tooltip is read while the pointer rests on it, and nothing here is kept.
/// Every name is off its row, and no sentence names a building or a good the village cannot have yet (D1381).
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// A good in short lines: its name; what is held, and where; what lies on the ground and why; the player's limit; who makes it and
    /// how many are at it; what it is for; and, last, the shortage or the met limit when there is one. A line that does not apply is left out.
    /// </summary>
    public IReadOnlyList<string> SayTheGood(Goods goods)
    {
        var lines = new List<string> { Capitalised(GoodsCatalog.ShownNameOf(goods)) };
        WhatIsHeldOf(goods, lines);
        if (OnTheGround(goods) is int heaps and > 0)
        {
            lines.Add($"{heaps.Grouped()} on the ground — {WhyItLiesOnTheGround(goods)}");
        }

        Goods row = GoodsCatalog.LimitRowOf(goods);
        string? met = WhyTheLimitIsMet(row);
        if (met is null && StockLimits.For(row) is int limit)
        {
            string whose = GoodsCatalog.HeldWith(row).Count > 1 ? $", for {LimitRowNameOf(row)}" : string.Empty;
            lines.Add($"Your limit: {limit.Grouped()}{whose}");
        }

        WhoMakes(goods, lines);
        WhatItIsFor(goods, lines);
        if (WhyTheVillageIsShortOf(goods) is string shortage)
        {
            lines.Add(Capitalised(shortage));
        }

        if (met is not null)
        {
            lines.Add(met);
        }

        return lines;
    }

    /// <summary>
    /// The hands the village is short of on a good, by the trade's own reckoning (D378, D391, D678) — what turns its number amber.
    /// Nought when it is not short, and for a good with no quota.
    /// </summary>
    public int HandsShortOf(Goods goods) => goods switch
    {
        Goods.Firewood => LabourQuota.WoodcuttersWanted(this),
        Goods.Logs => LabourQuota.ForestersWanted(this),
        Goods.Tools => LabourQuota.SmithsWanted(this),
        Goods.Handcart => LabourQuota.CarpentersWanted(this),
        _ => 0,
    };

    /// <summary>The amber number's reason, or null while the village is not short of the good.</summary>
    public string? WhyTheVillageIsShortOf(Goods goods) => HandsShortOf(goods) is int hands and > 0
        ? goods switch
        {
            Goods.Firewood => $"the village is short of firewood — {hands} on splitting it would cover the winter",
            Goods.Logs => $"the village is short of logs — {hands} on felling would cover what is waiting to be built",
            Goods.Tools => $"the village is short of tools — {hands} at a forge would cover the hands that use them",
            _ => $"the village wants a carpenter — {LabourQuota.HandcartsShortfall(this)} households are short of a handcart",
        }
        : null;

    /// <summary>⭐ The strip's number, and everything held when that is more (D1286's two counts); a good kept at its hut is counted there.</summary>
    private void WhatIsHeldOf(Goods goods, List<string> lines)
    {
        int inAll = HeldOfOneGood(goods);
        if (GoodsCatalog[goods].StoredBy is [StoreKind.Hut])
        {
            lines.Add(inAll == 0 ? "None held" : $"{inAll.Grouped()} held, at {GoodsCatalog.SourceNameOf(goods)}");
            return;
        }

        int inStores = InStores(goods);
        lines.Add(inStores == 0 ? "None in the stores" : $"{inStores.Grouped()} in the stores");
        if (inAll != inStores)
        {
            lines.Add($"{inAll.Grouped()} held in all, with what lies on the ground, waits at the workplaces and is being carried");
        }
    }

    /// <summary>
    /// A line for each trade that makes the good — the hands at it now, of the seats (Professions' count) — and what painted ground gives.
    /// Only the workplaces set to this good count; a trade whose building cannot be built yet is not named.
    /// </summary>
    private void WhoMakes(Goods goods, List<string> lines)
    {
        bool anyTrade = false;
        for (int id = 0; id < JobsCatalog.Count; id++)
        {
            var trade = (JobKind)id;
            if (!CanMake(trade, goods))
            {
                continue;
            }

            anyTrade = true;
            int standing = 0;
            int making = 0;
            int working = 0;
            int seats = 0;
            for (int i = 0; i < Workplaces.Count; i++)
            {
                Workplace place = Workplaces[i];
                if (place.Kind != trade || place.IsSite || IsAnInfirmary(place))
                {
                    continue;
                }

                standing++;
                if (MakesNow(place, goods))
                {
                    making++;
                    working += place.WorkerIds.Count;
                    seats += place.Places;
                }
            }

            if (standing == 0 && !ItsBuildingIsKnown(trade, goods))
            {
                continue;
            }

            string who = Capitalised(JobsCatalog.PluralOf(trade));
            if (making > 0)
            {
                lines.Add($"{who}: {(working == 0 ? "nobody" : working.Grouped())} working of {seats.Grouped()} {(seats == 1 ? "seat" : "seats")}");
            }
            else if (standing > 0)
            {
                lines.Add($"{who}: none making this now");
            }
            else if (BuildingFor(trade, goods) is BuildingKind building)
            {
                lines.Add($"{who}: no {BuildingsCatalog.NameOf(building)} stands");
            }
        }

        string source = GoodsCatalog.SourceNameOf(goods);
        if (GoodsCatalog.YieldPerTileOf(goods) > 0)
        {
            int out_ = HandsOutFelling(goods, null);
            lines.Add($"Laborers take it from {source} painted for harvest" + (out_ > 0 ? $" — {out_.Grouped()} at it now" : string.Empty));
        }
        else if (!anyTrade && GoodsCatalog[goods].SourceName.Length > 0)
        {
            lines.Add($"Comes from {source}"); // wool, milk, eggs, the garden's: no trade's own good
        }
    }

    /// <summary>What a good is burnt, worn, carried, eaten or drunk for, and what it builds and makes — of what the village knows.</summary>
    private void WhatItIsFor(Goods goods, List<string> lines)
    {
        GoodRow row = GoodsCatalog[goods];
        string made = GoodsCatalog.IsTool(goods) || row.IsCoat ? string.Empty : ListOf(MadeWith(goods));
        if (goods == Goods.Firewood)
        {
            lines.Add("Burnt in the homes through the winter" + (made.Length > 0 ? $", and to make {made}" : string.Empty));
            return;
        }

        var ways = new List<string>();
        if (IsBuiltWith(goods))
        {
            ways.Add("building");
        }

        if (goods == Goods.Logs)
        {
            ways.Add("mending"); // a repair is in logs whatever the building was raised in (`RepairRecipeOf`)
        }

        if (row.Roof)
        {
            ways.Add("roofs");
        }

        if (ways.Count > 0)
        {
            lines.Add($"Used for {ListOf(ways)}" + (made.Length > 0 ? $", and to make {made}" : string.Empty));
        }
        else if (made.Length > 0)
        {
            lines.Add($"Used to make {made}");
        }

        string? use = row switch
        {
            { IsTool: true } => "Carried by people at their work until they wear out",
            { IsCoat: true } => $"Worn against the cold; each lasts {CountWord(row.CoatWinters)} {(row.CoatWinters == 1 ? "winter" : "winters")}",
            { Drink: true } => ItsBuildingStandsOrMay(BuildingKind.Tavern) ? "Drunk at the tavern" : null,
            { Edible: true } => "Eaten in the homes",
            _ => goods switch
            {
                Goods.Handcart => "Pulled on trips to and from the stores, to carry more at once",
                Goods.Hay => "Fed to the animals through the winter",
                Goods.Remedy => "Given to the sick",
                _ => null,
            },
        };
        if (use is not null)
        {
            lines.Add(use);
        }
    }

    /// <summary>Whether a trade makes a good at any setting — read off the rows, as each trade's own choice is.</summary>
    private bool CanMake(JobKind trade, Goods goods)
    {
        GoodRow row = GoodsCatalog[goods];
        switch (trade)
        {
            case JobKind.Farmer:
                return CropOf(goods) is not null;
            case JobKind.Smith:
                return row.ForgedFrom.Count > 0;
            case JobKind.Beekeeper:
                return goods == Goods.Honey;
        }

        if (Batches.For(trade) is BatchRow batch)
        {
            return batch.FromTheProduct ? row.MadeFrom.Count > 0
                : batch.Output == goods || batch.OrOutput == goods || (batch.KeptAtTheHut && batch.Input == goods)
                    || (IsBrewing(batch) && row is { Drink: true, BrewedFrom.Count: > 0 })
                    || (IsSmoking(batch) && row.SmokedFrom.Count > 0)
                    || (GoodsCatalog[batch.Output].IsCoat && row.SewnFrom.Count > 0);
        }

        // The forager's nuts and the hunter's venison are held under their trade's own row (7E).
        return JobsCatalog.LimitedBy(trade) is Goods own
            && (own == goods || JobsCatalog.AlsoLimitedBy(trade) == goods || (row.WildGround != WildGround.None && GoodsCatalog.LimitRowOf(goods) == own));
    }

    /// <summary>Whether a workplace of a trade that can make a good is set to it now.</summary>
    private bool MakesNow(Workplace place, Goods goods) => place.Kind switch
    {
        JobKind.Farmer => GoodGrownAt(place) == goods,
        JobKind.Smith => place.ForgeGood == goods,
        _ when Batches.For(place.Kind) is BatchRow batch =>
            (batch.KeptAtTheHut && batch.Input == goods) || (BatchAt(place)?.Output ?? batch.Output) == goods,
        _ => true,
    };

    /// <summary>The first crop that yields a good and may be grown, or null.</summary>
    private CropRow? CropOf(Goods goods)
    {
        for (int id = 1; id < Crops.Count; id++)
        {
            if (Crops[id] is CropRow crop && crop.Yields == goods && WhyCannotGrow(id) is null)
            {
                return crop;
            }
        }

        return null;
    }

    private BuildingKind? BuildingFor(JobKind trade, Goods goods) =>
        trade == JobKind.Farmer && CropOf(goods) is { IsTree: true } ? BuildingKind.Orchard : JobsCatalog.WorksAt(trade);

    private bool ItsBuildingIsKnown(JobKind trade, Goods goods) => BuildingFor(trade, goods) is BuildingKind building && IsUnlocked(building);

    /// <summary>One stands, or may be built.</summary>
    private bool ItsBuildingStandsOrMay(BuildingKind kind)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (!Workplaces[i].IsSite && Workplaces[i].RaisedAs == kind)
            {
                return true;
            }
        }

        return IsUnlocked(kind);
    }

    private bool IsBuiltWith(Goods goods)
    {
        for (int id = 0; id < BuildingsCatalog.Count; id++)
        {
            if (!BuildingsCatalog.Has(id) || BuildingsCatalog[(BuildingKind)id] is not BuildingRow row)
            {
                continue;
            }

            for (int m = 0; m < row.Materials.Count; m++)
            {
                if (row.Materials[m].Goods == goods && row.Materials[m].Amount > 0 && IsUnlocked((BuildingKind)id))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The goods this one goes into, by name — each known, and its trade's building standing or able to be built.</summary>
    private List<string> MadeWith(Goods goods)
    {
        var names = new List<string>();
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            var product = (Goods)id;
            if (product != goods && GoesInto(goods, product) && KnowsOf(product) && MayBeMade(product))
            {
                names.Add(GoodsCatalog.ShownNameOf(product));
            }
        }

        return names;
    }

    private bool GoesInto(Goods goods, Goods product)
    {
        GoodRow row = GoodsCatalog[product];
        if (Takes(row.ForgedFrom, goods) || Takes(row.MadeFrom, goods) || Takes(row.BrewedFrom, goods) || Takes(row.SewnFrom, goods)
            || row.SmokedFrom.Contains(goods) || (goods == Goods.Logs && product == Goods.Firewood))
        {
            return true;
        }

        foreach (BatchRow batch in Batches.Rows)
        {
            if ((batch.Firing > 0 && goods == Goods.Firewood && CanMake(batch.Trade, product))
                || (!batch.FromTheProduct && batch.Input == goods && (batch.Output == product || batch.OrOutput == product)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Takes(IReadOnlyList<MaterialCost> recipe, Goods goods)
    {
        for (int i = 0; i < recipe.Count; i++)
        {
            if (recipe[i].Goods == goods && recipe[i].Amount > 0)
            {
                return true;
            }
        }

        return false;
    }

    private bool MayBeMade(Goods goods)
    {
        for (int id = 0; id < JobsCatalog.Count; id++)
        {
            if (CanMake((JobKind)id, goods) && BuildingFor((JobKind)id, goods) is BuildingKind building && ItsBuildingStandsOrMay(building))
            {
                return true;
            }
        }

        return false;
    }
}

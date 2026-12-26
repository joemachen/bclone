using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The mill and the oven (D522, `specs/food-chain.md §4–§5`)
    // ---------------------------------------------------------------

    /// <summary>
    /// One stint's recipe at a batch trade's hut — what goes in, what comes out, how long, how many, and what the hut
    /// burns when it is lit. Null for any trade that is not a batch trade.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>One shape for every batch trade</b>, so the walk, the batch, the put-away and every reason it stands still are
    /// written once (`food-chain.md §4`) — <b>and since W1 read off the trade's row</b> (`batch-trade.md §3`), so a new
    /// batch trade is a row. The smith keeps its own path: a forge's recipe is its tool's row and its card chooses the tool.
    /// </remarks>
    public Batch? BatchFor(JobKind trade) => Batches.For(trade) is BatchRow row ? BatchFrom(row) : null;

    /// <summary>
    /// ⭐ One hut's batch (D1057): <see cref="BatchFor"/>, but a tailor's shop sews the coat ITS card is set to, so two shops can
    /// sew two coats. Every reader that knows the hut — the walk, the stint, the waits, the card — asks this.
    /// </summary>
    public Batch? BatchAt(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        if (Batches.For(hut.Kind) is not BatchRow row)
        {
            return null;
        }

        return row.FromTheProduct || BatchFrom(row, choose: false) is not Batch own ? BatchFrom(row) : ChosenBatchAt(hut, row, own);
    }

    /// <summary>
    /// A row's batch. ⭐ A row whose recipe is the product's (the carpenter, D678, `workshop-and-the-carpenter.md §4.3`)
    /// reads what the trade's first standing hut is set to make, and that good's <c>made_from</c> — one line today (the
    /// <see cref="Batch"/> has one input) — as the smith reads its tool's <c>forged_from</c> (D446). With one product in
    /// the game every workshop's is the handcart, and the batch is asked of the trade, not the building.
    /// </summary>
    /// <remarks>
    /// ⭐ A row whose output is a coat reads the coat its trade's first standing shop is set to (D1057, <see cref="BatchAt"/> for a
    /// given shop) — unless <paramref name="choose"/> is false, which asks for the row's own recipe.
    /// </remarks>
    private Batch? BatchFrom(BatchRow row, bool choose = true)
    {
        if (!row.FromTheProduct)
        {
            var own = new Batch(
                row.Trade, row.Input, row.InputPerBatch, row.Output, row.OutputPerBatch,
                row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, row.Output));
            if (choose)
            {
                for (int i = 0; i < Workplaces.Count; i++)
                {
                    if (Workplaces[i] is { IsSite: false } shop && shop.Kind == row.Trade)
                    {
                        return ChosenBatchAt(shop, row, own);
                    }
                }
            }

            return own;
        }

        Goods made = Workplace.DefaultMakeGood;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { IsSite: false } hut && hut.Kind == row.Trade)
            {
                made = hut.MakeGood;
                break;
            }
        }

        if ((int)made < 0 || (int)made >= GoodsCatalog.Count || GoodsCatalog[made].MadeFrom is not { Count: > 0 } recipe)
        {
            return null;
        }

        return new Batch(
            row.Trade, recipe[0].Goods, recipe[0].Amount, made, row.OutputPerBatch,
            row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, made));
    }

    /// <summary>
    /// A batch trade's words for the card and the log, its product put in (W1) — what <see cref="Villager.BatchWords"/>
    /// holds. The product is the trade's batch's output: the first standing workshop's, or the row's.
    /// </summary>
    internal BatchWords WordsFor(JobKind trade, Workplace? hut = null)
    {
        BatchRow row = Batches.For(trade) ?? throw new ArgumentOutOfRangeException(nameof(trade), trade, "not a batch trade");
        Batch? batch = hut is null ? BatchFor(trade) : BatchAt(hut);
        Goods made = batch?.Output ?? row.Output;

        // ⭐ {input} names what goes in (7C): "mashing the apples" at a brewery set to cider, the barley at one on ale.
        string first = Worded(row.FirstBatch, made);
        if (first.Contains("{input}", StringComparison.Ordinal))
        {
            first = first.Replace("{input}", GoodsCatalog.NameOf(batch?.Input ?? row.Input), StringComparison.Ordinal);
        }

        // ⭐ And in what they are doing (7G): "smoking pork" at a smokehouse set to pork.
        string working = Worded(row.Working, made);
        if (working.Contains("{input}", StringComparison.Ordinal))
        {
            working = working.Replace("{input}", GoodsCatalog.NameOf(batch?.Input ?? row.Input), StringComparison.Ordinal);
        }

        return new BatchWords(Worded(row.WalkTo, made), working, row.StintWord, first);
    }

    /// <summary>Put a villager on a batch trade — whose batch it is and its words, together (W1, D792).</summary>
    internal void SetBatchOf(Villager villager, JobKind trade, Workplace? hut = null) => villager.SetBatch(trade, WordsFor(trade, hut));

    /// <summary>
    /// A batch row's words with its good put in: <c>{products}</c> the good's name, <c>{product}</c> one of it — so the
    /// workshop says what it makes rather than the word <em>"handcarts"</em> (`batch-trade.md §4`).
    /// </summary>
    internal string Worded(string text, Goods made) =>
        FillIn(text, slot => slot switch
        {
            "products" => GoodsCatalog.NameOf(made),
            "product" => Singular(GoodsCatalog.NameOf(made)),
            _ => null,
        });

    /// <summary>"handcarts" → "handcart", "planks" → "plank" — a good's row names the plural, the batch speaks of one.</summary>
    private static string Singular(string plural) =>
        plural.EndsWith('s') && plural.Length > 1 ? plural[..^1] : plural;

    /// <summary>Why the mill's stones are still, in a sentence naming the store — or null when it can grind.</summary>
    public string? WhyTheMillIsStill(Workplace mill) => WhyTheBatchWaits(mill);

    /// <summary>Why the oven is cold, in a sentence naming the store — or null when it can bake.</summary>
    public string? WhyTheOvenIsCold(Workplace bakery) => WhyTheBatchWaits(bakery);

    /// <summary>
    /// Why a mill or an oven is not running — or null when it can (`food-chain.md §5`).
    /// </summary>
    /// <remarks>
    /// <b>One copy, read by the worker before the walk and after every batch, and by the card</b> — so
    /// a stint ends for exactly the reasons it would not have started (the forge's rule). In the order
    /// they are cheapest to say: the player's limit, the village's hunger (the mill), what the ovens
    /// will use (the mill, with no limit set), the winter's firewood (the oven), the input.
    /// </remarks>
    public string? WhyTheBatchWaits(Workplace at) => BatchIdleReason(at)?.Note;

    /// <summary><see cref="WhyTheBatchWaits"/> with its kind and the good it turns on (D1396).</summary>
    private IdleReason? BatchIdleReason(Workplace at)
    {
        ArgumentNullException.ThrowIfNull(at);
        if (BatchAt(at) is not Batch batch)
        {
            return null;
        }

        string nothing = $"Nothing to {batch.Verb}";
        if (LimitIsMet(batch.Output))
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{nothing} — you asked the village to keep {StockLimits.For(batch.Output)?.Grouped()} "
                + $"{GoodsCatalog.NameOf(batch.Output)} and it has {HeldAgainstItsLimit(batch.Output).Grouped()} stored.");
        }

        // ⭐ A shop set to the warmer coat (D1057) stops when every grown villager has one, or one on the shelf.
        if (NobodyWantsTheWarmCoat(batch) is IdleReason nobody)
        {
            return nobody;
        }

        // ⭐ DUG AT THE HUT (7H, `materials.md §5.1`): the clay pit's clay comes out of the bank — no store, no input, no fire.
        if (Batches.For(at.Kind) is { Dug: true })
        {
            return null;
        }

        // ⭐ KEPT AT THE HUT (W6 piece 2): the herbs on the hut's own shelf, never a store's.
        if (Batches.For(at.Kind) is { KeptAtTheHut: true })
        {
            return at.Store[batch.Input] >= batch.InputPerBatch
                ? null
                : new IdleReason(IdleKind.GoodMissing, $"{nothing} — {at.Name} holds {at.Store[batch.Input]} {GoodsCatalog.NameOf(batch.Input)}, and {batch.OneOf} takes "
                    + $"{batch.InputPerBatch}.", batch.Input);
        }

        // ⭐ THE ROW'S OWN STOP (`batch-trade.md §3`, W1) — each a named demand rule, read in the order they always were.
        BatchStop stop = Batches.For(at.Kind)!.Stop;

        // ⛔ FLOUR IS NOT FOOD (§5 rule 1). Grinding the last of the wheat in a hungry spring turns a meal into a sack nobody
        // can eat until a baker gets to it.
        if ((stop & BatchStop.FedFirst) != 0 && LabourQuota.VillageIsShortOfFood(this))
        {
            return new IdleReason(IdleKind.KeptForTheVillage, $"{nothing} — the village needs its grain to eat.", batch.Input);
        }

        // With no limit of the player's, the stones turn for what the ovens will bake, and no more: flour that sits is wheat
        // nobody can eat.
        if ((stop & BatchStop.OvensSupplied) != 0 && StockLimits.For(batch.Output) is null
            && HeldAgainstItsLimit(batch.Output) >= LabourQuota.FlourWantedForTheOvens(this))
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{nothing} — the ovens have flour enough ({HeldAgainstItsLimit(batch.Output)} stored).");
        }

        // ⭐ THE TAILOR, WITH NO LIMIT OF THE PLAYER'S, SEWS TOWARD WHAT THE SHELVES SHOULD HOLD (`clothing.md §3.5`, D659):
        // a coat for every adult without one and a year's wear beside them — the derived default under the ceiling
        // (D62), the mill's rule for flour one good over. A set limit is the ceiling, read above.
        // W10: every coat counts toward it, of either kind — the want is the village's, not the cloth's.
        if ((stop & BatchStop.EveryoneClothed) != 0 && StockLimits.For(batch.Output) is null
            && CoatsHeld() >= LabourQuota.ClothingWanted(this))
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{nothing} — every adult has a coat, and the shelves hold a year's wear "
                + $"({CoatsHeld()} stored).");
        }

        // ⭐ THE CARPENTER, WITH NO LIMIT OF THE PLAYER'S, MAKES ONE A HOUSEHOLD AND A SPARE (`workshop-and-the-carpenter.md
        // §4.4`, D678): the tailor's rule one good over. ⚠️ Read where the work is decided, never per tick: a count over the
        // households list. The spare is `LabourQuota.HandcartSpare`, so the stop and the hiring cannot disagree.
        if ((stop & BatchStop.EveryHouseholdCarted) != 0 && StockLimits.For(batch.Output) is null
            && HeldAgainstItsLimit(batch.Output) >= LabourQuota.HandcartsWanted(this) + LabourQuota.HandcartSpare)
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{nothing} — every household has a handcart, and the shelves hold one for the next "
                + $"({HeldAgainstItsLimit(batch.Output)} stored).");
        }

        // ⛔ The oven never takes firewood the homes still want (§5 rule 2, the forge's rule).
        if (batch.Firing > 0 && LabourQuota.FirewoodShortfall(this) > 0)
        {
            return new IdleReason(IdleKind.KeptForTheVillage, $"{nothing} — the village needs its firewood for the winter.", Goods.Firewood);
        }

        // ⭐ NONE ANYWHERE IS NOT NONE IN REACH (D1164, Joe's Willowdale note 13: his bakery said *"no flour within reach"* the winter
        // before the village's first mill stood, and sent him looking at distances). With none of the input in the stores, on the
        // ground, in a buffer or in hand, the sentence says so, and where it comes from.
        if (StoreForTheBatch(at.Tile, batch) is null && HeldAgainstItsLimit(batch.Input) == 0)
        {
            return new IdleReason(IdleKind.GoodMissing, $"{nothing} — {NoneOfItYet(batch.Input)} {char.ToUpperInvariant(batch.OneOf[0])}{batch.OneOf[1..]} takes "
                + $"{batch.InputPerBatch} {GoodsCatalog.NameOf(batch.Input)}.", batch.Input);
        }

        if (StoreForTheBatch(at.Tile, batch) is null)
        {
            // ⭐ A row fired from the woodpile (the kiln, D1255; the oven, D1282) wants its input in one store and its firing in any:
            // the sentence names whichever is missing, never "both", which is not what it waits for.
            bool fromTheWoodpile = batch.Firing > 0 && FiredFromTheWoodpile(batch);
            bool onlyTheFiring = batch.Firing > 0 && StoreHoldingABatchOf(at.Tile, batch) is not null;
            if (fromTheWoodpile && onlyTheFiring)
            {
                return new IdleReason(IdleKind.GoodMissing, $"{nothing} — no store within reach of {at.Name} has the {batch.Firing} "
                    + $"{GoodsCatalog.NameOf(Goods.Firewood)} to light the oven {batch.OneOf} takes.", Goods.Firewood);
            }

            string firing = batch.Firing > 0 && !fromTheWoodpile
                ? $" and the {batch.Firing} {GoodsCatalog.NameOf(Goods.Firewood)} to light the oven"
                : string.Empty;
            // The sentence names both; a store has the input, so the firewood is what is short.
            return new IdleReason(IdleKind.GoodMissing, $"{nothing} — no store within reach of {at.Name} has the {batch.InputPerBatch} "
                + $"{GoodsCatalog.NameOf(batch.Input)}{firing} {batch.OneOf} takes.", onlyTheFiring ? Goods.Firewood : batch.Input);
        }

        return null;
    }

    /// <summary>
    /// The second half of <see cref="WhyTheBatchWaits"/>'s sentence when the village holds none of a good at all (D1164): made by a
    /// batch trade, whether its building stands — <i>"the village holds no flour anywhere, and no mill stands to make any."</i>, or
    /// <i>"… anywhere just now: the mill has none ready."</i> (D1167: <i>"… yet: the mill has made none"</i> until his Year-47 mill, 1,080
    /// ground in its life, said so); otherwise the ground it comes from, the good's own words. "Holds no" for every good: <i>"there is
    /// no logs"</i> read wrong (D1167).
    /// </summary>
    private string NoneOfItYet(Goods goods)
    {
        string name = GoodsCatalog.NameOf(goods);
        for (int i = 0; i < Batches.Rows.Count; i++)
        {
            BatchRow row = Batches.Rows[i];
            if (row.Output != goods || JobsCatalog.WorksAt(row.Trade) is not BuildingKind maker)
            {
                continue;
            }

            string where = BuildingsCatalog.NameOf(maker);
            bool stands = false;
            for (int w = 0; w < Workplaces.Count && !stands; w++)
            {
                stands = Workplaces[w].Kind == row.Trade && !Workplaces[w].IsSite;
            }

            return stands
                ? $"the village holds no {name} anywhere just now: the {where} has none ready."
                : $"the village holds no {name} anywhere, and no {where} stands to make any.";
        }

        string source = GoodsCatalog[goods].SourceName;
        return source.Length == 0
            ? $"the village holds no {name} anywhere."
            : $"the village holds no {name} anywhere, until somebody brings some in from {source}.";
    }

    /// <summary>
    /// The nearest store holding one batch's input — and, for the oven, the firewood to light it — never
    /// the market, whose counter is the households' shop (`storage-and-distribution.md §14.9`).
    /// </summary>
    /// <remarks>
    /// The forge's question, one recipe over: a bake that found its flour in one store and its firewood
    /// in another would be two walks the stint does not price.
    /// <para>
    /// ⭐ <b>BUT A GRANARY KEEPS NO FIREWOOD (7G, `kitchen.md §5.2`, D1253).</b> The smokehouse's fish lives where only food
    /// is kept, so "both in one store" could never be met outside a trading post — measured on Joe's saves, a smokehouse
    /// beside 2,600 fish never lit. Where the input's store is of a kind that can never keep firewood, the firing comes
    /// from the nearest woodpile (<see cref="FiringForTheBatch"/>) — the second walk the stint does not price, said here.
    /// A store that can keep firewood still has to hold both, so the oven and the forge are as they were.
    /// </para>
    /// <para>
    /// ⭐ <b>And a row may say so for itself (7H, D1255):</b> <c>firing_from_the_woodpile</c> — the kiln's clay lies in a pile that
    /// could keep firewood but never gets any, so its firing, too, comes from the nearest woodpile.
    /// </para>
    /// </remarks>
    public StoreBuilding? StoreForTheBatch(GridPos from, Batch batch)
    {
        // The woodpile asked only where it could matter — a store holding the input that can never keep firewood — so the oven's
        // and the forge's lookups, asked every tick, pay nothing for it.
        bool? woodpile = null;
        bool AWoodpileHoldsTheFiring() => woodpile ??= WoodpileFor(from, batch.Firing) is not null;
        return NearestStoreAccepting(
            from,
            batch.Input,
            store => HoldsABatchOf(store, batch)
                && (store.Store[Goods.Firewood] >= batch.Firing
                    || ((!GoodsCatalog.StoredBy(Goods.Firewood, store.Kind) || FiredFromTheWoodpile(batch)) && AWoodpileHoldsTheFiring())));
    }

    /// <summary>
    /// Where a batch's firing comes from, its input found in <paramref name="source"/>: that store if it holds the firewood,
    /// else — only where <paramref name="source"/> can never keep firewood (a granary, 7G) — the nearest woodpile.
    /// </summary>
    public StoreBuilding? FiringForTheBatch(GridPos from, Batch batch, StoreBuilding source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Store[Goods.Firewood] >= batch.Firing)
        {
            return source;
        }

        return GoodsCatalog.StoredBy(Goods.Firewood, source.Kind) && !FiredFromTheWoodpile(batch) ? null : WoodpileFor(from, batch.Firing);
    }

    /// <summary>Whether the batch's row fetches its firing from the nearest woodpile wherever its input lies (7H: the kiln).</summary>
    private bool FiredFromTheWoodpile(Batch batch) => Batches.For(batch.Trade) is { FiringFromTheWoodpile: true };

    /// <summary>The nearest store, never the market, holding <paramref name="firing"/> firewood.</summary>
    private StoreBuilding? WoodpileFor(GridPos from, int firing) =>
        NearestStoreAccepting(from, Goods.Firewood, store => store.Kind != StoreKind.Market && store.Store[Goods.Firewood] >= firing);

    /// <summary>
    /// The nearest store holding one batch's <b>input</b>, firewood aside — the half of <see cref="StoreForTheBatch"/> that
    /// <see cref="AStandingShopIsShortOf"/> asks, so the shop's fetch and the carriers' "is it short?" are one question (D713).
    /// </summary>
    public StoreBuilding? StoreHoldingABatchOf(GridPos from, Batch batch) =>
        NearestStoreAccepting(from, batch.Input, store => HoldsABatchOf(store, batch));

    /// <summary>
    /// A store holding one batch's input — never a market's counter, the households' shop (§14.9), unless the batch's row takes
    /// from it (<c>from_the_counter</c>, D1292: the mill's wheat and the brewery's barley, food eaten raw before a batch pooled).
    /// </summary>
    private bool HoldsABatchOf(StoreBuilding store, Batch batch) =>
        (store.Kind != StoreKind.Market || Batches.For(batch.Trade) is { FromTheCounter: true })
        && store.Store[batch.Input] >= batch.InputPerBatch;

    /// <summary>
    /// Where a batch's output goes: the store it came from if that takes it, else the nearest store
    /// that takes it with room — a granary first for food, because the birth gate reads granaries —
    /// and ⛔ never the market (only a trader stocks the counter, D358). Null when nothing has room.
    /// </summary>
    public StoreBuilding? StoreForTheOutput(GridPos from, Goods made, StoreBuilding? source)
    {
        if (source is not null && source.Kind != StoreKind.Market && source.Accepts(made) && source.HasRoomFor(made))
        {
            return source;
        }

        if (GoodsCatalog.Edible(made)
            && NearestStore(from, StoreKind.Granary, store => store.Accepts(made) && store.HasRoomFor(made)) is StoreBuilding granary)
        {
            return granary;
        }

        return NearestStoreAccepting(from, made, store => store.Kind != StoreKind.Market && store.HasRoomFor(made));
    }

    /// <summary>A batch has come out of a mill or an oven at <paramref name="at"/> — counted where it is made (D522), and in the hut's history (D1172); <paramref name="shelf"/> is where it went, for the first cart's line (D678).</summary>
    internal void Batched(Workplace at, Goods made, int amount, StoreBuilding? shelf = null)
    {
        MadeAt(at, made, amount); // the hut's history, beside the village's count (D1172)
        if (made == Goods.Flour)
        {
            FlourEverGround += amount;
        }
        else if (made == Goods.Bread)
        {
            BreadEverBaked += amount;
            RecordFoodProduced(Goods.Bread, amount);
            TheKilnIsLearnedIfDue(); // 7H (`materials.md §5.2`): the clay at the oven's mouth
        }
        else if (GoodsCatalog.Edible(made) && GoodsCatalog[made].SmokedFrom.Count == 0)
        {
            // ⭐ Food made from what was not food (7G, `kitchen.md §5.2`): cheese from milk — new food, as bread is from flour. ⛔ A
            // smoked good is NOT: its meat or fish was food already, counted when it came in, so the ledger (D397) would see 20
            // made out of nothing. It moves from one food to another, and is worth more.
            RecordFoodProduced(made, amount);
        }
        else if (made == Goods.Clothing)
        {
            CoatsEverSewn += amount;
        }
        else if (made == Goods.Handcart)
        {
            // ⭐ The story's line, once (D8/D9; `workshop-and-the-carpenter.md §6`): the first cart, and where it stands.
            // Nothing per cart — the audit trail at DEBUG has every one.
            if (HandcartsEverMade == 0 && Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "village", shelf is null
                    ? $"The first handcart is made, and waits on the ground by the workshop for a store to take it — {Clock}."
                    : $"The first handcart stands in {shelf.Name} — {Clock}.");
            }

            HandcartsEverMade += amount;
        }

        TheKitchenMade(made); // 7G: the first cheese or smoked food puts a pot on at the tavern
    }
}

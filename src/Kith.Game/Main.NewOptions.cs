using System.Globalization;
using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ NEW ON A CARD'S DROPDOWN, UNTIL OPENED (<c>hud.md §8.3a</c>, D1300; Joe, 2026-12-18, to the coordinator's reading: <i>"your
/// reading of the drop down is right"</i>): when the village learns something a building's dropdown can be set to — wool coats at
/// the tailor's, cider or perry or mead at the brewery, meat at the smokehouse, barley at a farm — that dropdown wears the build
/// bar's new mark (the rubric's red and the title menu's red stroke, A272) until the player opens it. ⭐ <b>Per kind of building,
/// not per building</b>, as the bar's mark is: opening one tailor's list clears it for every tailor. ⛔ <b>Nothing is switched</b>:
/// the mark says the option is there; choosing it is still the player's (wool stays manual, D1057).
/// <para>What counts as learned: an item beyond a list's first (the row's own — leather, ale, fish — never new), and a crop a Lore node
/// unlocks, once it may be sown. ⭐ <b>And the smithy's <i>Forges:</i> since D1306</b> (Joe: <i>"From the first smithy"</i>): iron
/// tools, offered from the day the first smithy stands, marked on its list until opened. The mine is learned by forging them, so a
/// mark at the mine would always come after the choice (D1302's report). ⛔ Not the workshop's <i>Makes:</i>: handcarts only, from
/// the first day.</para>
/// <para>⛔ The view's, never the sim's (D335, as the bar's): the opened set rides in the save's <c>"view"</c> section as
/// <c>"options"</c>, never hashed. A save without it — every save before D1300 — has opened nothing, so an option it already knows
/// shows the mark once (his: wool coats on his current saves); a new village knows none of them, so nothing shows.</para>
/// </remarks>
public partial class Main
{
    /// <summary>The learned options the player has opened a dropdown on — <c>option:&lt;building kind&gt;:&lt;item&gt;</c>.</summary>
    private readonly HashSet<string> _optionsSeen = new(StringComparer.Ordinal);

    /// <summary>One building kind's one option: a good's id on the coat, drink and smoke lists, a crop's id on a farm's.</summary>
    private static string OptionKey(SimWorld world, Workplace place, int item)
    {
        string kind = world.BuildingKindOf(place) is BuildingKind k
            ? ((int)k).ToString(CultureInfo.InvariantCulture)
            : "trade" + ((int)place.Kind).ToString(CultureInfo.InvariantCulture);
        return $"option:{kind}:{item.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Every dropdown on a workplace's card that can learn an option, with what it has learned — empty while its row is hidden, so a
    /// hidden row never keeps a mark.
    /// </summary>
    private static IEnumerable<(OptionButton? Button, IEnumerable<int> Learned)> LearnedOptions(SimWorld world, CardControls c, Workplace place)
    {
        yield return (c.Sews, c.SewsRow is { Visible: true } ? world.CoatsSewnAt(place).Skip(1).Select(g => (int)g) : Enumerable.Empty<int>());
        yield return (c.Brews, c.BrewsRow is { Visible: true } ? world.DrinksBrewedAt(place).Skip(1).Select(g => (int)g) : Enumerable.Empty<int>());
        yield return (c.Smokes, c.SmokesRow is { Visible: true } ? world.GoodsSmokedAt(place).Skip(1).Select(g => (int)g) : Enumerable.Empty<int>());
        yield return (c.Forge, c.ForgeRow is { Visible: true } ? ForgedWorstFirst(world).Skip(1).Select(g => (int)g) : Enumerable.Empty<int>());
        yield return (c.Grows, c.GrowsRow is { Visible: true }
            ? c.GrowsCrops.Where(id => world.WhyCannotGrow(id) is null && ANodeUnlocks(world, id)).ToArray()
            : Enumerable.Empty<int>());
    }

    /// <summary>The smithy's list in its order (D446): every tool row with a recipe, worst first, so stone — the default — leads.</summary>
    private static IEnumerable<Goods> ForgedWorstFirst(SimWorld world)
    {
        IReadOnlyList<Goods> best = world.GoodsCatalog.ToolsBestFirst;
        for (int i = best.Count - 1; i >= 0; i--)
        {
            if (world.GoodsCatalog[best[i]].ForgedFrom.Count > 0)
            {
                yield return best[i];
            }
        }
    }

    /// <summary>
    /// ⭐ A smithy already set to a learned tool has had its list opened (D1306, Joe's answer): on a load, what each of these is set to
    /// counts as seen, so an old save set to iron tools shows no mark and one still on stone shows it once.
    /// </summary>
    private void SeeWhatTheForgesAreSetTo(SimWorld world, IEnumerable<Workplace> smithies)
    {
        Goods first = ForgedWorstFirst(world).First();
        foreach (Workplace smithy in smithies)
        {
            if (smithy.ForgeGood != first)
            {
                _optionsSeen.Add(OptionKey(world, smithy, (int)smithy.ForgeGood));
            }
        }
    }

    /// <summary>Whether a Lore node unlocks this crop — barley's forager's find; wheat, sown from the founding, is never new.</summary>
    private static bool ANodeUnlocks(SimWorld world, int cropId)
    {
        IReadOnlyList<TechNodeRow> nodes = world.Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].UnlocksCrop == cropId)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>After a workplace card's dropdowns are filled: the mark on each with a learned option not yet opened, off the rest.</summary>
    private void MarkTheNewOptions(SimWorld world, Card card, Workplace place)
    {
        CardControls c = card.Controls;
        foreach ((OptionButton? button, IEnumerable<int> learned) in LearnedOptions(world, c, place))
        {
            if (button is null)
            {
                continue;
            }

            string[] keys = learned.Select(id => OptionKey(world, place, id)).ToArray();
            c.OptionsOffered[button] = keys;
            WearNew(button, keys.Any(key => !_optionsSeen.Contains(key)));
        }
    }

    /// <summary>A dropdown opened: what it showed as learned is seen, for every building of the kind; the cards say so at once.</summary>
    private void SeeTheOptions(Card card, OptionButton button)
    {
        if (card.Controls.OptionsOffered.TryGetValue(button, out string[]? keys) && keys.Any(key => !_optionsSeen.Contains(key)))
        {
            _optionsSeen.UnionWith(keys);
            WearNew(button, false);
            RefreshCards(_loop.World);
        }
    }

    /// <summary>
    /// The save's opened options, or none — a save from before D1300 has opened nothing (his: wool coats show once) — and what the
    /// village's standing smithies are set to (D1306).
    /// </summary>
    private void StartTheOptionsSeen(JsonObject? view, SimWorld world)
    {
        _optionsSeen.Clear();
        SeeWhatTheForgesAreSetTo(world, world.Workplaces.Where(w => w.Kind == JobKind.Smith && !w.IsSite));
        if (view?["options"] is JsonArray options)
        {
            foreach (JsonNode? key in options)
            {
                if (key?.GetValue<string>() is string text && text.StartsWith("option:", StringComparison.Ordinal))
                {
                    _optionsSeen.Add(text);
                }
            }
        }
    }
}

using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The rebuild's question (`bridges.md §5.3a`, D1197; Joe: <i>"add an 'are you sure yo uwant to upgrade' window/prompt that the
/// player has to accept"</i>) — asked before a wooden bridge is rebuilt in stone, from either way in: the card's
/// <i>Rebuild in stone</i>, or the Stone bridge clicked on a wooden one (<see cref="ReleaseABridgeAt"/>). Move's box (D947) carries
/// it, with Move's keys: Enter is yes; Esc, a right-click or a click on the map is no.
/// </summary>
/// <remarks>
/// ⛔ <b>A fresh stone bridge dragged over open water is not asked about</b> (Joe's call 3): it is a new build like any other, and a
/// question every time would be the babysitting §1.2 refuses. Only a rebuild over a standing bridge asks, because the logs and
/// stone carried to it are spent and the old timber is not kept. The sim is not touched: <c>MarkBridge</c> is the one door, and
/// it judges the click again when the answer comes, so the ground changing under the question is refused in words.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The bridge a rebuild's question is about — a point on it, the click the sim reads — or null when none is open.</summary>
    private Point? _rebuildAsked;

    /// <summary>The row the bridge would be rebuilt as — the stone bridge, the one row that ships with <c>rebuilds</c>.</summary>
    private BuildingKind _rebuildAs = BuildingKind.StoneBridge;

    /// <summary>Whether a rebuild's question is up — for the shell's keys and the probe.</summary>
    public bool ARebuildIsAsked => _rebuildAsked is not null;

    /// <summary>Whether either question is up — the move's or the rebuild's: Enter answers yes, Esc no.</summary>
    public bool AQuestionIsAsked => _moveAsked is not null || _rebuildAsked is not null || _pullDownAsked is not null;

    /// <summary>
    /// ⭐ Ask before rebuilding the bridge at <paramref name="at"/> as <paramref name="kind"/>: a refusal says why and opens
    /// nothing (Move's rule, `move-revamp.md §2.2`); a rebuild the sim would mark opens the question beside the bridge.
    /// </summary>
    public PlacementVerdict AskToRebuild(BuildingKind kind, Point at)
    {
        if (_world is null)
        {
            return PlacementVerdict.No("No village to ask about.");
        }

        PlacementVerdict could = _world.CanBridge(kind, at, at);
        SimWorld.BridgeLine line = _world.BridgeLineFrom(kind, at, at);
        if (!could.Allowed || line.Rebuilding is not Bridge bridge)
        {
            PlacementMessageChanged?.Invoke(could.Allowed ? "That is not a bridge to rebuild." : could.Reason);
            return could.Allowed ? PlacementVerdict.No("That is not a bridge to rebuild.") : could;
        }

        _rebuildAsked = at;
        _rebuildAs = kind;
        MoveQuestionChanged?.Invoke(AskAboutTheRebuild(kind, bridge, could));
        Announce();
        QueueRedraw();
        return could;
    }

    /// <summary>
    /// The question's words (`bridges.md §5.3a`): what it costs and the work in days, read off the recipe — never typed — and what
    /// happens to the crossing and the old timber, then any warning the sim gives (no builders to raise it).
    /// </summary>
    private MoveQuestion AskAboutTheRebuild(BuildingKind kind, Bridge bridge, PlacementVerdict verdict)
    {
        SimWorld world = _world!;
        string setting = kind == BuildingKind.StoneBridge ? "in stone" : $"as {SimWorld.WithArticle(world.BuildingsCatalog.NameOf(kind))}";
        var body = new System.Collections.Generic.List<string>
        {
            $"{Capitalised(RebuildCostInWords(world, kind, bridge))}. "
                + $"It stays open while they work; the old {(bridge.Kind == BuildingKind.Bridge ? "timber" : "deck")} isn't kept.",
        };

        if (verdict.HasWarning)
        {
            body.Add(verdict.Warning);
        }

        Vector2 middle = (ToScreen(bridge.Near) + ToScreen(bridge.Far)) / 2f;
        return new MoveQuestion(
            $"Rebuild {bridge.Name} {setting}?", string.Join("\n", body), GetGlobalTransformWithCanvas() * middle,
            Yes: "Rebuild it", No: "Not now", NoTip: "Esc or right-click — the bridge stays as it is");
    }

    /// <summary>
    /// <i>"28 logs and 84 stone, and about 27 days of one builder's work"</i> — what rebuilding <paramref name="bridge"/> as
    /// <paramref name="kind"/> costs, read off <see cref="SimWorld.BridgeRecipe"/> (priced by its length, `bridges.md §4`): the
    /// question's first sentence and the card's button's tooltip, so the two never disagree. The days round up, at one tick of
    /// work a builder a tick.
    /// </summary>
    internal static string RebuildCostInWords(SimWorld world, BuildingKind kind, Bridge bridge)
    {
        BuildingRecipe recipe = world.BridgeRecipe(kind, bridge.Length);
        int days = (recipe.WorkTicks + world.Config.TicksPerDay - 1) / world.Config.TicksPerDay;
        string work = $"about {days} {(days == 1 ? "day" : "days")} of one builder's work";
        string cost = CostInWords(world, recipe);
        return cost.Length == 0 ? work : $"{cost}, and {work}";
    }

    /// <summary><i>"28 logs and 84 stone"</i> — a recipe's materials in words, the card's way (D704); empty when it costs none.</summary>
    private static string CostInWords(SimWorld world, BuildingRecipe recipe)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (MaterialCost material in recipe.Materials)
        {
            if (material.Amount > 0)
            {
                parts.Add($"{material.Amount:N0} {world.GoodsCatalog.NameOf(material.Goods)}");
            }
        }

        return parts.Count switch
        {
            0 => string.Empty,
            1 => parts[0],
            _ => $"{string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]}",
        };
    }

    /// <summary>
    /// ⭐ <i>Rebuild it</i> (or Enter): mark the rebuild the question was about. <c>MarkBridge</c> judges it again, so a bridge
    /// that changed under the question (rebuilt already, pulled down) is refused in words and nothing is marked.
    /// </summary>
    private void ConfirmTheRebuild()
    {
        if (_rebuildAsked is not Point at || _world is null)
        {
            return;
        }

        string name = _world.BridgeAt(at.ToTile())?.Name ?? "the bridge";
        PlacementVerdict marked = _world.MarkBridge(_rebuildAs, at, at);
        _rebuildAsked = null;
        MoveQuestionChanged?.Invoke(null);
        PlacementMessageChanged?.Invoke(!marked.Allowed
            ? marked.Reason
            : marked.HasWarning
                ? $"Marked out. {marked.Warning}"
                : $"{Capitalised(name)} will be rebuilt when the village can spare the hands; it stays open meanwhile.");
        Announce();
        QueueRedraw();
    }

    /// <summary><i>Not now</i> (or Esc, a right-click, a click on the map): the question goes, nothing is marked, and whatever was in hand stays there.</summary>
    private bool DeclineTheRebuild()
    {
        if (_rebuildAsked is null)
        {
            return false;
        }

        _rebuildAsked = null;
        MoveQuestionChanged?.Invoke(null);
        Announce();
        QueueRedraw();
        return true;
    }

    /// <summary>The box's yes, and Enter — whichever question is up.</summary>
    public void ConfirmTheQuestion()
    {
        if (_rebuildAsked is not null)
        {
            ConfirmTheRebuild();
            return;
        }

        // ⭐ And a farm's or an orchard's pull-down (D1240, `pull-down-word.md`) — the same box.
        if (_pullDownAsked is not null)
        {
            ConfirmThePullDown();
            return;
        }

        ConfirmTheMove();
    }

    /// <summary>The box's no — whichever question is up. The move's keeps the building in hand (<see cref="LetGoFirst"/>).</summary>
    public void DeclineTheQuestion()
    {
        if (!DeclineTheRebuild() && !DeclineThePullDown())
        {
            LetGoFirst();
        }
    }
}

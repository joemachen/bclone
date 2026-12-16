using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The word before pulling down an orchard or a farm (`pull-down-word.md`, D1240; Joe: <i>"pulling down an orchard: needs a
/// warning - so do fields."</i>) — Demolish clicked on one whose ground would lose trees, a crop or furrows opens Move's box (D947)
/// beside it: <i>Pull down Orchard 1?</i>, the sim's sentence, <i>Pull it down</i> / <i>Keep it</i>. Move's keys: Enter is yes;
/// Esc, a right-click or a click on the map is no.
/// </summary>
/// <remarks>
/// ⛔ <b>Only when something is lost</b> (Joe's call 2): a bare farm or orchard comes down unasked, and so does anything else. And
/// <b>Demolish only</b> (call 3): the brush says what each stroke took, after it. The sim is not touched — <c>MarkDemolition</c>
/// is the one door, and judges the click again when the answer comes.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The tile Demolish was clicked on while its question is up, or null when none is open.</summary>
    private GridPos? _pullDownAsked;

    /// <summary>Whether a pull-down's question is up — for the probe.</summary>
    public bool APullDownIsAsked => _pullDownAsked is not null;

    /// <summary>
    /// Ask before marking the farm or orchard on <paramref name="where"/> to come down, when its ground would lose something (§2).
    /// True when the question opened; false when there is nothing to ask about, and the click goes on to mark it as before.
    /// </summary>
    private bool AskBeforePullingDown(GridPos where)
    {
        if (_world?.WhatPullingDownLoses(where) is not string lost || _world.StandingWorkplaceCovering(where) is not Workplace farm)
        {
            return false;
        }

        _pullDownAsked = where;
        MoveQuestionChanged?.Invoke(new MoveQuestion(
            $"Pull down {Capitalised(farm.Name)}?", lost, GetGlobalTransformWithCanvas() * ToScreen(farm.Position),
            Yes: "Pull it down", No: "Keep it", NoTip: "Esc or right-click — it stays standing"));
        Announce();
        QueueRedraw();
        return true;
    }

    /// <summary><i>Pull it down</i> (or Enter): mark it, through the one door, which judges it again.</summary>
    private void ConfirmThePullDown()
    {
        if (_pullDownAsked is not GridPos where || _world is null)
        {
            return;
        }

        _pullDownAsked = null;
        MoveQuestionChanged?.Invoke(null);
        string name = _world.NameOnTheTile(where);
        PlacementVerdict marked = _world.MarkDemolition(where);
        PlacementMessageChanged?.Invoke(marked.Allowed ? $"{name} is marked to come down." : marked.Reason);
        Announce();
        QueueRedraw();
    }

    /// <summary><i>Keep it</i> (or Esc, a right-click, a click on the map): the question goes, nothing is marked, Demolish stays in hand.</summary>
    private bool DeclineThePullDown()
    {
        if (_pullDownAsked is null)
        {
            return false;
        }

        _pullDownAsked = null;
        MoveQuestionChanged?.Invoke(null);
        Announce();
        QueueRedraw();
        return true;
    }
}

/// <summary>The probe's hand on the map for <c>pull down:</c> (`pull-down-word.md §4`).</summary>
public partial class VillageMap
{
    /// <summary>Demolish clicked on <paramref name="at"/>, as the player's click lands — the tool picked up first if it is not in hand.</summary>
    internal void DemolishClickedOn(Point at)
    {
        if (!_demolishing)
        {
            SetTool(MapTool.Demolishing);
        }

        PlaceOrPullDown(ToScreen(at));
    }

    /// <summary>Whether Demolish is in hand — for the probe: <i>Keep it</i> leaves it there.</summary>
    internal bool DemolishIsInHand => _demolishing;
}

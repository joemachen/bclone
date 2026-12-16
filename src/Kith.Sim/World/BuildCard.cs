namespace Kith.Sim.World;

/// <summary>
/// A line on a building's card (`specs/build-cards.md §2.3`, D971) — a hard rule the placement refuses on, or a soft fact
/// with the config's own number. Asked of the row and the config, never of a list of kinds.
/// </summary>
public enum CardRule
{
    /// <summary>◆ It must stand against this ground (<c>must_touch</c>): the fishing hut, the trading post.</summary>
    MustTouch,

    /// <summary>◆ It must stand within reach of this ground (<c>must_be_near</c>): the quarry, the mine.</summary>
    MustBeNear,

    /// <summary>◆ It needs woods within its hunting reach (<c>hunting_radius</c>): the lodge.</summary>
    Hunts,

    /// <summary>◆ Only one in the village (<c>singleton</c>): the town hall, the great library.</summary>
    OnlyOne,

    /// <summary>○ The ring it gathers in (<c>gathering_radius</c>).</summary>
    Gathers,

    /// <summary>○ The homes a tavern serves (<c>tavern_reach_tiles</c>).</summary>
    Serves,

    /// <summary>○ The homes a library lends paper to (<c>library_reach_tiles</c>).</summary>
    Lends,

    /// <summary>
    /// ○ The homes that draw water at a well (<c>home_well_reach_tiles</c>) — and, where dry years come, the fields it keeps whole
    /// and the fires it puts out (<c>drought_well_reach_tiles</c>, D1099).
    /// </summary>
    Water,

    /// <summary>○ The fields and orchards the bees reach (<c>bees_reach_tiles</c>) and what they add (<c>bees_bonus_percent</c>) — 7C.</summary>
    Bees,
}

/// <summary>One line of a build card: which rule, whether a spot can break it, and its words.</summary>
public sealed record BuildCardRule(CardRule Rule, bool Hard, string Text);

/// <summary>
/// What a building on the bar says before it is put down (`specs/build-cards.md §3.2`): built by
/// <c>SimWorld.BuildCardOf</c> from the row, the config and the gifts owed — content the view draws, never state.
/// </summary>
/// <param name="Name">The row's name.</param>
/// <param name="Cost">The row's materials; empty for a building that is free.</param>
/// <param name="CostEach">What the cost is for when it is not the whole building — <i>"a tile"</i> for a bridge — or null.</param>
/// <param name="Gift">Whether a gift owed covers this building now: the first one marked costs nothing (<c>Mark</c>).</param>
/// <param name="Rules">Hard rules first, then the soft facts.</param>
/// <param name="Description">The row's one sentence, or empty.</param>
public sealed record BuildCard(
    string Name,
    IReadOnlyList<MaterialCost> Cost,
    string? CostEach,
    bool Gift,
    IReadOnlyList<BuildCardRule> Rules,
    string Description);

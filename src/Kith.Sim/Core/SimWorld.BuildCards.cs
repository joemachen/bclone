using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <remarks>
/// ⭐ THE BUILD CARD (`specs/build-cards.md`, D971): what a building on the bar says before it is put down. It lives here,
/// not in the view, because a sentence a player reads belongs where a guard can read it (D966). ⛔ Every hard rule's refusal
/// comes from the method <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> returns it from — the card's red line and
/// the log's refusal are one sentence by construction.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The card for a building: its cost, its rules and its sentence, as the bar shows them now.</summary>
    public BuildCard BuildCardOf(BuildingKind kind)
    {
        BuildingRow row = BuildingsCatalog[kind]
            ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "That kind of building has no row, so it has no card.");

        string? each = row.SpansWater || row.Paves > 0 ? "a tile" : row.EnclosesPasture ? "an edge" : null;
        // ⭐ A barn's card says what is waiting for it (D1223).
        string description = BuildingsCatalog.EmployedBy(kind) == JobKind.Herdsman && BeastsWaitingForABarn() is string waiting
            ? $"{row.Description} {waiting[..1].ToUpperInvariant()}{waiting[1..]}"
            : row.Description;
        return new BuildCard(row.Name, row.Materials, each, AGiftCovers(kind), RulesOf(kind, row), description);
    }

    /// <summary>
    /// The sim's refusal if this one rule is broken with the building standing here at this angle — else null. Asks only
    /// that rule: a hut across the river touches water, and is not refused here for it (its refusal is the route's).
    /// </summary>
    public string? WhyThisRuleRefuses(BuildingKind kind, CardRule rule, Point where, Angle facing)
    {
        GridPos position = where.ToTile();
        if (!Map.Contains(position) || BuildingsCatalog[kind] is not BuildingRow row)
        {
            return null;
        }

        return rule switch
        {
            CardRule.MustTouch => TouchRefusal(kind, position),
            CardRule.Hunts => HuntingRefusal(kind, position),
            CardRule.OnlyOne => SingletonRefusal(kind),
            CardRule.MustBeNear when row.MustBeNear is NearRule near =>
                WhyNotNearItsGround(kind, FootprintOf(kind, where, facing).CoveredTiles(), near, FirstHomeOrFoundingSite()),
            _ => null,
        };
    }

    /// <summary>The card's lines: the row's hard rules, then its reaches as facts with the config's numbers.</summary>
    private List<BuildCardRule> RulesOf(BuildingKind kind, BuildingRow row)
    {
        var rules = new List<BuildCardRule>();
        if (row.MustTouch is Terrain touch)
        {
            rules.Add(new(CardRule.MustTouch, true, $"Must stand against {NameOfTerrain(touch)}"));
        }

        if (row.MustBeNear is NearRule near)
        {
            rules.Add(new(CardRule.MustBeNear, true, $"Must stand within {near.Tiles} tiles of {NameOfTerrain(near.Terrain)}"));
        }

        if (row.HuntingRadius > 0)
        {
            rules.Add(new(CardRule.Hunts, true, $"Needs woods within {row.HuntingRadius} tiles"));
        }

        if (row.Singleton)
        {
            rules.Add(new(CardRule.OnlyOne, true, "Only one in the village"));
        }

        // ⛔ Facts with a number, never advice (Joe's distance warning, 2026-09-02): a building with no reach has no soft line.
        if (row.GatheringRadius > 0)
        {
            rules.Add(new(CardRule.Gathers, false, $"Gathers within {row.GatheringRadius} tiles"));
        }

        if (BuildingsCatalog.EmployedBy(kind) == JobKind.TavernKeeper)
        {
            rules.Add(new(CardRule.Serves, false, $"Serves homes within {Config.TavernReachTiles} tiles' walk"));
        }

        if (row.Shelves > 0)
        {
            rules.Add(new(CardRule.Lends, false, $"Lends paper to homes within {Config.LibraryReachTiles} tiles' walk"));
        }

        // ⭐ The well's three jobs on its one line (D1099, Joe: "the well should cover a radius of 12 tiles, same as homes"): the
        // homes' water, and — once dry years can come at all — the fields it keeps whole and the fires it puts out. One number
        // when the two reaches agree, as they ship; both when a modder parts them.
        if (row.DrawsWater)
        {
            int homes = Config.HomeWellReachTiles, dry = Config.DroughtWellReachTiles;
            rules.Add(new(CardRule.Water, false, Config.DroughtAfterHarvests <= 0
                ? $"Homes within {homes} tiles draw water here"
                : homes == dry
                    ? $"Within {homes} tiles: homes draw water here, and in a dry year fields ripen whole and a fire is put out"
                    : $"Homes within {homes} tiles draw water here; in a dry year, fields within {dry} ripen whole and a fire is put out"));
        }

        // ⭐ The bees' reach, with the number (7C, `orchards-bees.md §5.7`; Joe's call 4): asked of the trade the row employs.
        if (BuildingsCatalog.EmployedBy(kind) == JobKind.Beekeeper)
        {
            rules.Add(new(CardRule.Bees, false,
                $"Fields and orchards within {Config.BeesReachTiles} tiles bear {Config.BeesBonusPercent}% more while a beekeeper is seated"));
        }

        return rules;
    }

    /// <summary>Whether a gift owed covers this building — the five predicates <c>Mark</c> spends them by.</summary>
    private bool AGiftCovers(BuildingKind kind) => TheLibraryGiftCovers(kind) || TheGreatLibraryGiftCovers(kind)
        || TheSmithyGiftCovers(kind) || TheCemeteryGiftCovers(kind) || TheTownHallGiftCovers(kind)
        || TheFountainGiftCovers(kind) || TheShiningRockGiftCovers(kind);

    /// <summary>The fountain's (W12, `specs/gifts.md §5.1`): asked of the row, as the great library's is.</summary>
    internal bool TheFountainGiftCovers(BuildingKind kind) => AFreeFountainIsOwed && BuildingsCatalog[kind]?.Midsummer == true;

    /// <summary>The Shining Rock's (W12, §5.2): a monument's row.</summary>
    internal bool TheShiningRockGiftCovers(BuildingKind kind) => AFreeShiningRockIsOwed && BuildingsCatalog[kind]?.Monument == true;

    /// <summary>The first library's gift (D204): asked of the row, so a modder's library is the gift too.</summary>
    private bool TheLibraryGiftCovers(BuildingKind kind) =>
        AFreeLibraryIsOwed && BuildingsCatalog[kind] is { Shelves: > 0, HoldsEveryTechnique: false };

    /// <summary>The great library's (W5, D922).</summary>
    private bool TheGreatLibraryGiftCovers(BuildingKind kind) =>
        AFreeGreatLibraryIsOwed && BuildingsCatalog[kind]?.HoldsEveryTechnique == true;

    /// <summary>The smithy's (D444): the trade it employs.</summary>
    private bool TheSmithyGiftCovers(BuildingKind kind) =>
        AFreeSmithyIsOwed && BuildingsCatalog.EmployedBy(kind) == JobKind.Smith;

    /// <summary>The cemetery's (W4, D906): the row with the fewest graves.</summary>
    private bool TheCemeteryGiftCovers(BuildingKind kind) => AFreeCemeteryIsOwed && kind == TheFreeCemetery();

    /// <summary>The founders' hall (D252): a civic row.</summary>
    private bool TheTownHallGiftCovers(BuildingKind kind) => ATownHallIsOwed && BuildingsCatalog[kind]?.Civic == true;

    /// <summary>⛔ Ground this building must touch, and none beside the tile is — the first positive terrain rule (D110/D111).</summary>
    private string? TouchRefusal(BuildingKind kind, GridPos position)
    {
        if (BuildingsCatalog[kind]?.MustTouch is not Terrain wanted || Touches(position, wanted))
        {
            return null;
        }

        string ground = NameOfTerrain(wanted);
        return $"{WithArticleFirst(BuildingsCatalog[kind]!.Name)} has to stand against {ground}, and nothing beside that tile is {ground}.";
    }

    /// <summary>⛔ A lodge with no tree in its hunting reach — a reach, not a touch.</summary>
    private string? HuntingRefusal(BuildingKind kind, GridPos position)
    {
        if (BuildingsCatalog[kind]?.HuntingRadius is not (int reach and > 0) || ForestTilesWithin(position, reach) > 0)
        {
            return null;
        }

        return $"{WithArticleFirst(BuildingsCatalog[kind]!.Name)} needs woods to hunt, and there is not a tree within {reach} tiles of there.";
    }

    /// <summary>
    /// ⛔ One, ever (D38, D252) — counting a site as well as a standing one. ⚠️ The two cases get different sentences (D43): a
    /// player who marked one out ten seconds ago and is told <i>"the village has one already"</i> is told something false.
    /// </summary>
    private string? SingletonRefusal(BuildingKind kind)
    {
        if (BuildingsCatalog[kind]?.Singleton != true || !OneIsAlreadyMarkedOrStanding(kind))
        {
            return null;
        }

        string what = BuildingsCatalog[kind]!.Name;
        return TownHall is not null
            ? $"The village has {WithArticle(what)} already, and there is only ever one. Move it if it is in the wrong place."
            : $"{WithArticleFirst(what)} is already marked out and waiting to be built, and there is only ever one. Pull the site down first if you want it somewhere else.";
    }
}

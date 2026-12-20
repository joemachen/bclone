namespace Kith.Sim.World;

/// <summary>Why a village that keeps the midwinter fire had none last winter (`specs/minstrels-and-bonfire.md §4`) — said on Lore only.</summary>
public enum NoFireBecause
{
    /// <summary>There was one.</summary>
    None = 0,

    /// <summary>The homes were short of their winter's wood, and no stack stood in a dark house.</summary>
    TheHomesNeededTheWood = 1,

    /// <summary>No open patch of grass had homes enough near it.</summary>
    NoOpenGround = 2,
}

/// <summary>
/// ⭐ The midwinter fire, once the village has found it (`specs/minstrels-and-bonfire.md §4`, D1323–D1324): whose woodpile gave the
/// first, who lit it, and this winter's fire. Null on <c>SimWorld</c> until then. State: saved and hashed whole.
/// </summary>
public sealed class MidwinterFire
{
    /// <summary>The year of the first fire.</summary>
    public required int FoundYear { get; init; }

    /// <summary>The surname of the family whose wood it was — kept, because the house may be another family's by now.</summary>
    public required string Family { get; init; }

    /// <summary>The last of them to go — a villager's id — or 0 when nobody is known to have left or died (they moved house).</summary>
    public required int LastOfThemId { get; init; }

    /// <summary>The tick their house went dark, as near as the village noted it.</summary>
    public required ulong DarkSince { get; init; }

    /// <summary>Who put the first light to the first one: the oldest living that day.</summary>
    public required int LitById { get; init; }

    /// <summary>The winter of the last fire lit — its year.</summary>
    public int Year { get; set; }

    /// <summary>Where it stood: the middle of a three by three of open grass.</summary>
    public GridPos At { get; set; }

    /// <summary>The firewood it was built of, and how much of that came from dark houses.</summary>
    public int Wood { get; set; }

    /// <inheritdoc cref="Wood"/>
    public int FromDarkHouses { get; set; }

    /// <summary>Whether it was put out before its last night: the ground it stood on was wanted.</summary>
    public bool PutOut { get; set; }

    /// <summary>How many winters there has been one.</summary>
    public int Winters { get; set; }

    /// <summary>The last winter there was none, and why; 0 for never.</summary>
    public int NoneInYear { get; set; }

    /// <inheritdoc cref="NoneInYear"/>
    public NoFireBecause NoneBecause { get; set; }
}

using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>How a sigil's two colours share the shield (<c>specs/family-sigils.md §5</c>).</summary>
public enum SigilParting
{
    /// <summary>One colour, and no second.</summary>
    Plain = 0,

    /// <summary>Halved upright: the field on the left, the second on the right.</summary>
    Halved = 1,

    /// <summary>Halved slantwise, the second below.</summary>
    Slanted = 2,

    /// <summary>The second a band across the top.</summary>
    Band = 3,

    /// <summary>The second the shield's foot.</summary>
    Foot = 4,

    /// <summary>The second a border round it.</summary>
    Border = 5,
}

/// <summary>
/// A family's sigil (<c>specs/family-sigils.md §5</c>): the surname that carries it, the picture that says the name, and the shield's
/// colours — <b>a row, so a modder's families can have theirs</b>. The view's alone: no rule of the sim reads it, and nothing is saved.
/// </summary>
public sealed record FamilySigilRow
{
    /// <summary>The surname.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>The picture on it: <c>textures/sigils/&lt;picture&gt;.png</c>.</summary>
    [JsonPropertyName("picture")]
    public string Picture { get; init; } = string.Empty;

    /// <summary>The shield's colour, and the family's: a <see cref="SigilColourRow.Id"/>.</summary>
    [JsonPropertyName("field")]
    public string Field { get; init; } = string.Empty;

    /// <summary>The second colour — none on a plain shield.</summary>
    [JsonPropertyName("second")]
    public string? Second { get; init; }

    /// <summary>How the two share the shield.</summary>
    [JsonPropertyName("parting")]
    public SigilParting Parting { get; init; }
}

/// <summary>A colour a family can have: the paint on the shield, and the ribbons and banner of the family tree.</summary>
public sealed record SigilColourRow
{
    /// <summary>What a <see cref="FamilySigilRow"/> calls it.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>The paint, <c>#rrggbb</c>.</summary>
    [JsonPropertyName("paint")]
    public string Paint { get; init; } = string.Empty;
}

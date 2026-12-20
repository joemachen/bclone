using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>
/// A surname that was once a trade (D1324, `specs/minstrels-and-bonfire.md §3.2`): somebody who has done that work for years under it is
/// who the minstrel walks over to see. A modder adds a row.
/// </summary>
public sealed record TradeNameRow
{
    /// <summary>The surname, as <c>household_names</c> has it.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>The jobs the name was first given for.</summary>
    [JsonPropertyName("jobs")]
    public IReadOnlyList<JobKind> Jobs { get; init; } = Array.Empty<JobKind>();

    /// <summary>The work, finishing <i>"a Smith who really does …"</i>.</summary>
    [JsonPropertyName("work")]
    public string Work { get; init; } = string.Empty;

    /// <summary>What the old word meant, said when the minstrel comes — empty where the name is the trade's own.</summary>
    [JsonPropertyName("old_word")]
    public string OldWord { get; init; } = string.Empty;
}

/// <summary>What a song is about (§7). Saved by number: append.</summary>
public enum SongKind
{
    /// <summary>Somebody at the work of their name.</summary>
    NameFits = 0,

    /// <summary>The founders, once the last of them has been gone a year.</summary>
    Founders = 1,

    /// <summary>The first master of a trade here.</summary>
    FirstMaster = 2,

    /// <summary>A technique worked out here, and who by.</summary>
    WorkedOut = 3,

    /// <summary>Somebody living, twenty years and more at one trade.</summary>
    LongYears = 4,

    /// <summary>Two born here in the same season, who paired.</summary>
    Cradles = 5,

    /// <summary>Somebody who came because of a letter.</summary>
    Letter = 6,

    /// <summary>The oldest living, past seventy.</summary>
    Eldest = 7,

    /// <summary>A grandparent, a parent and a child, five years each at one trade.</summary>
    ThreeOfThem = 8,

    /// <summary>A couple who died of old age within two seasons of each other.</summary>
    WentTogether = 9,

    /// <summary>The midwinter fire, and who lit the first.</summary>
    MidwinterFire = 10,

    /// <summary>A couple with five children living or more.</summary>
    FullHouse = 11,
}

/// <summary>Four lines, written by hand, with the chronicle's own names and years set into the <c>{slots}</c> (§7).</summary>
public sealed record SongVerseRow
{
    /// <summary>What it is about — and so which slots it may use.</summary>
    [JsonPropertyName("kind")]
    public SongKind Kind { get; init; }

    /// <summary>What it is called.</summary>
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    /// <summary>The four lines.</summary>
    [JsonPropertyName("lines")]
    public IReadOnlyList<string> Lines { get; init; } = Array.Empty<string>();

    /// <summary>The slots a kind's facts fill — a verse that asks for another is refused by the loader.</summary>
    public static IReadOnlyList<string> SlotsOf(SongKind kind)
    {
        string[] own = kind switch
        {
            SongKind.NameFits => new[] { "work" },
            SongKind.Founders => new[] { "count", "names", "last", "years", "now" },
            SongKind.FirstMaster => new[] { "craft", "year" },
            SongKind.WorkedOut => new[] { "thing", "year" },
            SongKind.LongYears => new[] { "craft", "years" },
            SongKind.Cradles => new[] { "other", "season", "born", "year" },
            SongKind.Letter => new[] { "Family", "year" },
            SongKind.Eldest => new[] { "age" },
            SongKind.ThreeOfThem => new[] { "craft", "elder", "parent" },
            SongKind.WentTogether => new[] { "other", "years", "days" },
            SongKind.MidwinterFire => new[] { "year", "Nights" },
            SongKind.FullHouse => new[] { "other", "count" },
            _ => Array.Empty<string>(),
        };
        return own.Concat(new[] { "name", "first", "village" }).ToArray();
    }
}

/// <summary>A song as it was sung — the words kept, so it reads for ever as it was heard. State: saved and hashed.</summary>
public sealed class SungSong
{
    /// <summary>What it was about, once and for all: no key is ever sung twice in a valley.</summary>
    public required string Key { get; init; }

    /// <summary>Its kind.</summary>
    public required SongKind Kind { get; init; }

    /// <summary>The year it was sung.</summary>
    public required int Year { get; init; }

    /// <summary>The trade in it, a skill's id.</summary>
    public required int Skill { get; init; }

    /// <summary>Its title.</summary>
    public required string Title { get; init; }

    /// <summary>Its four lines, filled in.</summary>
    public required IReadOnlyList<string> Lines { get; init; }

    /// <summary>Whether it was the one the village went on humming.</summary>
    public bool Hummed { get; set; }
}

/// <summary>The minstrel on the map (§5) — walking in, at the tavern, walking out. Null while they are elsewhere.</summary>
public sealed class MinstrelVisit
{
    /// <summary>The side they came in by — 0 north, 1 south, 2 west, 3 east.</summary>
    public required int InSide { get; init; }

    /// <summary>The side they leave by; −1 until they set off.</summary>
    public int OutSide { get; set; } = -1;

    /// <summary>The tavern's doorstep.</summary>
    public required GridPos Stand { get; init; }

    /// <summary>The tavern, by its workplace id.</summary>
    public required int Tavern { get; init; }

    /// <summary>The road they are on, a tile at a time.</summary>
    public IReadOnlyList<GridPos> Route { get; set; } = Array.Empty<GridPos>();

    /// <summary>The tick each tile of it is reached.</summary>
    public IReadOnlyList<ulong> ReachedAt { get; set; } = Array.Empty<ulong>();

    /// <summary>Whether they are at the tavern, or have been.</summary>
    public bool Arrived { get; set; }

    /// <summary>The tick they got there.</summary>
    public ulong ArrivedAt { get; set; }

    /// <summary>Whether they are on the road out.</summary>
    public bool Leaving { get; set; }

    /// <summary>This visit's songs, by their place in the village's songs, the minstrel's favourite first.</summary>
    public List<int> Songs { get; } = new();

    /// <summary>Whether a song has been chosen — the song itself is marked <see cref="SungSong.Hummed"/>.</summary>
    public bool Chosen { get; set; }
}

/// <summary>
/// ⭐ The minstrel, once somebody's name has drawn them (D1324, `specs/minstrels-and-bonfire.md §3.2, §5, §6`): who it was, when they may
/// next come, the visit under way, and the song being hummed. Null in a valley whose names have never fitted. Saved and hashed, sparsely.
/// </summary>
public sealed class Minstrel
{
    /// <summary>Whose name fitted, by id.</summary>
    public required int DrawnById { get; init; }

    /// <summary>The name that did — the one they carry or the one they were born to.</summary>
    public required string DrawnByName { get; init; }

    /// <summary>The trade it names, a skill's id.</summary>
    public required int DrawnBySkill { get; init; }

    /// <summary>The year it was noticed.</summary>
    public required int DrawnYear { get; init; }

    /// <summary>The first year they may come (again).</summary>
    public int NextYear { get; set; }

    /// <summary>The visits made.</summary>
    public int Visits { get; set; }

    /// <summary>The year of the last, or 0.</summary>
    public int LastYear { get; set; }

    /// <summary>The visit under way, or null.</summary>
    public MinstrelVisit? Visit { get; set; }

    /// <summary>The song the village is humming, by its place in the village's songs, or −1.</summary>
    public int Humming { get; set; } = -1;

    /// <summary>The tick it is forgotten.</summary>
    public ulong HummedUntil { get; set; }

    /// <summary>What the trade's actions have saved and not yet had, in hundredths of a tick — so a tenth is a tenth over a year.</summary>
    public int HumCarry { get; set; }

    /// <summary>The last tick of the season in which nobody needs to eat (§6.2), or 0.</summary>
    public ulong NotHungryUntil { get; set; }

    /// <summary>The last tick of the season in which everybody walks with a spring in their step (§6.3), or 0.</summary>
    public ulong SpringyUntil { get; set; }
}

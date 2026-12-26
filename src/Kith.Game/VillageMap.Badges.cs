using System.Text;
using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE BADGES ON THE MAP (A640, `specs/awaiting-paint.md §7`), where the full-store ring (D140) and the stopped ring (D147) were.
/// One size at every zoom, the point at the roof's top edge, drawn with the marks over the leaves (A464) and under the illness
/// marks. Pointing at one says the reason. The switches are the rings' own — the two ticks, and each card's Marker — and one new:
/// <i>"enough already"</i> is off until the player ticks it (Joe: <i>"'enough already' can off by default in the settings"</i>).
/// View only; nothing kept or hashed.
/// </remarks>
public partial class VillageMap
{
    /// <summary>A badge's side on screen, in pixels, at every zoom.</summary>
    internal const float BadgePixels = 41f;

    /// <summary>How far apart two badges on one building stand, as a share of a badge.</summary>
    private const float BadgesApart = 0.72f;

    /// <summary>This frame's badges: where, and what each says — what the pointer is asked against.</summary>
    private readonly List<(Rect2 At, BuildingBadge Badge, string Says)> _badges = new();

    private bool _showEnoughMarkers;

    /// <inheritdoc cref="GameShown"/>
    public bool EnoughMarkersShown => _showEnoughMarkers;

    /// <summary>Show the badge of a building that stopped because there is enough, or leave it to the card (the default).</summary>
    public void ShowEnoughMarkers(bool shown)
    {
        _showEnoughMarkers = shown;
        QueueRedraw();
    }

    /// <summary>Whether the ticks let a building stopped for this kind of reason wear its badge — the building's own marker aside.</summary>
    internal bool BadgeTicked(IdleKind kind) => _showIdleMarkers && (_showEnoughMarkers || kind != IdleKind.EnoughAlready);

    /// <summary>⭐ The badge the map draws for why this workplace stopped, and its sentence — the one rule, for the map and the card.</summary>
    internal (BuildingBadge Badge, string Says)? IdleBadgeOf(SimWorld world, Workplace workplace) =>
        !workplace.IsSite && ShowsIdleMarker(workplace) && world.IdleReasonOf(workplace, world.KeptPlan) is IdleReason why && BadgeTicked(why.Kind)
            ? (BuildingBadge.Of(world, why), why.Note)
            : null;

    /// <summary>⭐ The badge the map draws over a full store, and its words.</summary>
    internal (BuildingBadge Badge, string Says)? FullBadgeOf(StoreBuilding store) =>
        ShowsFullMarker(store) && store.Store.IsFull
            ? (BuildingBadge.Full, $"{store.Name} is full. Nothing more fits until something leaves.")
            : null;

    /// <summary>Pure: from a building's middle up to where its badge's point goes, in tiles — the top edge of the roof as it is turned.</summary>
    internal static float BadgeRise(float wide, float deep, ushort facing)
    {
        float turned = facing / 65536f * Mathf.Tau, sin = Mathf.Abs(Mathf.Sin(turned)), cos = Mathf.Abs(Mathf.Cos(turned));
        bool square = Mathf.Min(sin, cos) < 0.2f; // a roof standing square has an edge up there; a turned one only a corner
        return 0.4f * ((wide * sin) + (deep * cos)) * (square ? 0.62f : 0.1f);
    }

    /// <summary>Pure: where the <paramref name="i"/>th of a building's badges goes — one in the middle, two side by side.</summary>
    internal static Rect2 BadgeRect(Vector2 tip, int i, int of) =>
        BuildingBadge.WithItsPointAt(tip + new Vector2((i - ((of - 1) / 2f)) * BadgePixels * BadgesApart, 0f), BadgePixels);

    /// <summary>
    /// Every badge on screen, the southern over the northern. Where a building both works and stores (a barn, a market, a
    /// stall, a trading post) the reason it stopped is on the left and the full store on the right.
    /// </summary>
    private void DrawTheBadges(SimWorld world)
    {
        _badges.Clear();
        var over = new SortedDictionary<(int Y, int X), List<(BuildingBadge Badge, string Says)>>();
        var seen = new Rect2(Vector2.Zero, Size).Grow(BadgePixels);

        void Add(Vector2 tip, (BuildingBadge, string) badge)
        {
            (int, int) key = (Mathf.RoundToInt(tip.Y), Mathf.RoundToInt(tip.X));
            if (!over.TryGetValue(key, out List<(BuildingBadge, string)>? here))
            {
                over[key] = here = new List<(BuildingBadge, string)>();
            }

            here.Add(badge);
        }

        Vector2 Tip(Point at, float wide, float deep, ushort facing) =>
            ToScreen(at) - new Vector2(0f, BadgeRise(wide, deep, facing) * _pixelsPerTile);

        foreach (Workplace workplace in world.Workplaces)
        {
            Vector2 tip = Tip(workplace.Position, workplace.ExtentWidth, workplace.ExtentHeight, workplace.Facing.Raw);
            if (seen.HasPoint(tip) && IdleBadgeOf(world, workplace) is { } stopped)
            {
                Add(tip, stopped);
            }
        }

        foreach (StoreBuilding store in world.StoreBuildings)
        {
            Vector2 tip = Tip(store.Position, store.ExtentWidth, store.ExtentHeight, store.Facing.Raw);
            if (seen.HasPoint(tip) && FullBadgeOf(store) is { } full)
            {
                Add(tip, full);
            }
        }

        if (over.Count == 0)
        {
            return;
        }

        PenGivesWay();
        Color tint = MarkTint;
        foreach (((int y, int x), List<(BuildingBadge Badge, string Says)> here) in over)
        {
            for (int i = here.Count - 1; i >= 0; i--)
            {
                Rect2 at = BadgeRect(new Vector2(x, y), i, here.Count);
                here[i].Badge.Draw(this, at, tint);
                _badges.Add((at, here[i].Badge, here[i].Says));
            }
        }
    }

    /// <summary>What the badge under this point says, the topmost first, or nothing.</summary>
    internal string BadgeSays(Vector2 at)
    {
        for (int i = _badges.Count - 1; i >= 0; i--)
        {
            // The round of paper, not the square it is painted in.
            if (_badges[i].At.GetCenter().DistanceTo(at) <= BadgePixels * 0.46f)
            {
                string says = _badges[i].Says;
                return InShortLines(char.ToUpperInvariant(says[0]) + says[1..]); // as a card starts one (its name is lower case)
            }
        }

        return string.Empty;
    }

    /// <summary>Pointing at a badge says why it is there; with a tool in hand the map says nothing over it.</summary>
    public override string _GetTooltip(Vector2 atPosition) => IsPlacing || IsAPreview ? string.Empty : BadgeSays(atPosition);

    /// <summary>Pure: a sentence broken at spaces into lines of at most this many letters — a tooltip does not wrap.</summary>
    internal static string InShortLines(string sentence, int most = 56)
    {
        var said = new StringBuilder(sentence.Length + 8);
        int line = 0;
        foreach (string word in sentence.Split(' '))
        {
            if (line > 0 && line + 1 + word.Length > most)
            {
                said.Append('\n');
                line = 0;
            }
            else if (line > 0)
            {
                said.Append(' ');
                line++;
            }

            said.Append(word);
            line += word.Length;
        }

        return said.ToString();
    }
}

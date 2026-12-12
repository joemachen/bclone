using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The band walking in, and then standing at the camp waving until it is greeted (`nomads.md §4.3b`, D1101; Joe, 2026-12-06:
/// <i>"the nomads seem to speed up/run to the village center once they get close to it … i want them to walk to the center and wave
/// at the camera or something until the player acknowledges their arrival"</i>).
/// </summary>
/// <remarks>
/// <para>
/// <b>The sim walks them now</b> (<see cref="SimWorld.BandComing"/>): it knows the tick they set out and the tick they are in, and
/// the view draws where that puts them — along the sim's own route from <see cref="BandOnTheRoad.Edge"/>, the leader at the sim's
/// pace, the rest filing in behind, each to their place in a row at the camp. No real-time slide and no bend to a live position:
/// the sprint Joe saw was D573's timed walk bending to wherever the sim had already put them (§4.3b), and it never plays for a band
/// the sim walked (<see cref="Villager.WalkedIn"/>).
/// </para>
/// <para>
/// They are drawn as people by the people's own pass — figures the view makes for them, with the ids and the cloaks they will be
/// given when they settle, so nobody changes face as they join. Standing at the camp they face us and wave
/// (<see cref="FigureHold.Wave"/>, A425 — Joe's pick W1, <c>nomad-wave-art.md</c>; <see cref="WaitingBandHold"/>) and the chevron
/// bobs over each head; a click on any of them greets the band (<see cref="BandClicked"/>, call N1).
/// </para>
/// <para>
/// ⛔ Nothing derivable is rebuilt each frame: the route once a band, the figures when the band or the roster's size changes (the
/// counts are the counters — a list that only grows).
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>How far behind the one before each of the band walks, in tiles.</summary>
    internal const float BandFileGapTiles = 0.7f;

    /// <summary>How far apart the band stands in its row at the camp, in tiles.</summary>
    internal const float BandRowGapTiles = 0.45f;

    /// <summary>A click on one of the band — the shell greets them (call N1).</summary>
    public event System.Action? BandClicked;

    private ulong _bandKnockedAt = ulong.MaxValue;
    private int _bandRosterCount = -1;
    private int _bandHouseholdCount = -1;
    private Vector2[] _bandPath = System.Array.Empty<Vector2>();
    private float[] _bandCumulative = System.Array.Empty<float>();
    private readonly List<Villager> _bandFigures = new();

    /// <summary>Where each of the band is this frame, in the view's tile space — filled by <see cref="PlaceTheBand"/>, by id.</summary>
    private readonly Dictionary<int, Vector2> _bandTiles = new();

    /// <summary>The band's figures, drawn this frame — none while no band is coming. The probe reads it.</summary>
    internal IReadOnlyList<Villager> BandFigures => _bandTiles.Count == 0 ? System.Array.Empty<Villager>() : _bandFigures;

    /// <summary>
    /// Where the band's leader is this frame, for the chip's camera (Joe's Willowdale note 6, D1165) — the camp's tile before a frame
    /// has placed them; none with no band coming.
    /// </summary>
    internal Vector2? WhereTheBandIs(SimWorld world) =>
        world.BandComing is not BandOnTheRoad band ? null
        : _bandFigures.Count > 0 && _bandTiles.TryGetValue(_bandFigures[0].Id, out Vector2 at) ? at
        : new Vector2(band.Camp.X + 0.5f, band.Camp.Y + 0.5f);

    /// <summary>Whether this id is one of the band's drawn figures this frame.</summary>
    private bool IsOfTheBand(int id) => _bandTiles.ContainsKey(id);

    /// <summary>
    /// Where the band is this frame: once a frame, before anybody is drawn or clicked. Pure in what it reads — the sim's band, its
    /// tick and the frame's interpolation.
    /// </summary>
    private void PlaceTheBand(SimWorld world)
    {
        _bandTiles.Clear();
        if (world.BandComing is not BandOnTheRoad band)
        {
            return;
        }

        if (band.KnockedAt != _bandKnockedAt)
        {
            _bandKnockedAt = band.KnockedAt;
            var route = new List<GridPos> { band.Edge };
            if (band.Edge != band.Camp)
            {
                route.AddRange(world.TravelCost.RouteFrom(band.Edge, band.Camp));
            }

            _bandPath = SmoothedPath(route);
            _bandCumulative = CumulativeLengths(_bandPath);
            _bandRosterCount = -1;
        }

        if (world.Villagers.Count != _bandRosterCount || world.Households.Count != _bandHouseholdCount)
        {
            MakeTheBandsFigures(world, band);
        }

        float ticks = Mathf.Max(1f, band.InAt - band.KnockedAt);
        float elapsed = Mathf.Max(0f, (float)((double)world.Tick - band.KnockedAt - 1.0 + _alpha));
        for (int i = 0; i < _bandFigures.Count; i++)
        {
            _bandTiles[_bandFigures[i].Id] = BandMemberAt(_bandPath, _bandCumulative, elapsed / ticks, i, _bandFigures.Count);
        }
    }

    /// <summary>
    /// Where the <paramref name="index"/>th of a band of <paramref name="count"/> is when the leader is <paramref name="led"/> of the
    /// way along <paramref name="path"/> (past 1 once in): each one <see cref="BandFileGapTiles"/> behind the one before, at the
    /// edge until their turn, then on from the camp's tile to their place in the row. Pure, so the probe can pose it.
    /// </summary>
    internal static Vector2 BandMemberAt(Vector2[] path, float[] cumulative, float led, int index, int count)
    {
        if (path.Length == 0)
        {
            return Vector2.Zero;
        }

        float total = cumulative[^1];
        Vector2 end = path[^1];
        Vector2 place = BandPlaceAtCamp(end, index, count);
        float along = (led * Mathf.Max(total, 1f)) - (index * BandFileGapTiles);
        if (along <= total)
        {
            return total <= 0f ? path[0] : AlongThePath(path, cumulative, along / total);
        }

        float toPlace = end.DistanceTo(place);
        return toPlace < 1e-4f ? place : end + ((place - end) / toPlace * Mathf.Min(along - total, toPlace));
    }

    /// <summary>The <paramref name="index"/>th of <paramref name="count"/>'s place at the camp: a row across it, facing us. Pure.</summary>
    internal static Vector2 BandPlaceAtCamp(Vector2 camp, int index, int count) =>
        camp + new Vector2((index - ((count - 1) / 2f)) * BandRowGapTiles, (index % 2) * 0.18f);

    /// <summary>
    /// The band's figures: the ids and households they will be given when they settle (one past the roster's highest, in the band's
    /// order, as <c>SimWorld.Settle</c> hands them out), so a person keeps their face and their cloak's dye as they join.
    /// </summary>
    private void MakeTheBandsFigures(SimWorld world, BandOnTheRoad band)
    {
        _bandRosterCount = world.Villagers.Count;
        _bandHouseholdCount = world.Households.Count;
        int id = 1;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            id = Mathf.Max(id, world.Villagers[i].Id + 1);
        }

        int household = 1;
        for (int i = 0; i < world.Households.Count; i++)
        {
            household = Mathf.Max(household, world.Households[i].Id + 1);
        }

        _bandFigures.Clear();
        foreach (NomadFamily family in band.Band.Families)
        {
            foreach (NomadPerson person in family.People)
            {
                _bandFigures.Add(new Villager
                {
                    Id = id++,
                    Name = person.Name,
                    LifespanYears = person.LifespanYears,
                    Carried = new Stockpile(world.GoodsCatalog.Count),
                    LifeStage = person.Adult ? LifeStage.Adult : LifeStage.Child,
                    AgeYears = person.AgeYears,
                    HouseholdId = household,
                    State = VillagerState.Idle,
                });
            }

            household++;
        }
    }

    /// <summary>One of the band under the pointer — by the body, as a villager is (<see cref="VillagerAt"/>) — or their bubble (A453).</summary>
    private bool BandMemberAt(Vector2 screen)
    {
        if (_world is { } world && OnTheBubble(TheBandsBubble(world), screen))
        {
            return true;
        }

        float reach = PersonReach + 4f;
        foreach (Vector2 tile in _bandTiles.Values)
        {
            if (ToScreen(tile).DistanceSquaredTo(screen) < reach * reach)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The probe's door (D1101): place the band as a frame would, and say where each of them stands, by id, tile and screen.</summary>
    internal List<(int Id, Vector2 Tile, Vector2 Screen)> PoseTheBand(SimWorld world)
    {
        PlaceTheBand(world);
        return _bandFigures.Where(f => _bandTiles.ContainsKey(f.Id)).Select(f => (f.Id, _bandTiles[f.Id], ToScreen(_bandTiles[f.Id]))).ToList();
    }

    /// <summary>The probe's door: whether a click at <paramref name="screen"/> would greet the band.</summary>
    internal bool ClickWouldGreet(Vector2 screen) => BandMemberAt(screen);

    /// <summary>
    /// The chevron over one of the band while they walk in. Waiting at the camp they have one greeting bubble over the row instead
    /// (A453, Joe's note 6: the chevrons bobbing over each head were too small to find — <see cref="DrawTheGreetingBubbles"/>).
    /// </summary>
    private void DrawTheBandsMark(SimWorld world, Vector2 overHead, float radius)
    {
        if (!world.BandWaiting)
        {
            DrawTheChevron(overHead, radius, 1f);
        }
    }
}

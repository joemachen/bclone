using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE MIDWINTER FIRE AND THE MINSTREL ON THE MAP (D1324, `specs/minstrels-and-bonfire.md §4, §5`). The fire burns where the sim lit it,
/// twenty nights (D1333), and leaves a scorched ring until the spring; the minstrel walks in on the sim's own road and stands at the tavern's door,
/// with one bubble over them while the village has a song to choose — a click on it, or on them, opens the songs.
/// <para>
/// 🎨 Painted by the art lane (A537): the fire in <c>VillageMap.Bonfire.cs</c>, the minstrel in <c>VillageMap.MinstrelPainted.cs</c>, the
/// bubble's note <c>icons/moments/song.png</c>.
/// </para>
/// <para>
/// ⛔ View only, and nothing rebuilt a frame: the road is shaped once a walk, as the carter's is (<see cref="SpreadTheTicks"/>,
/// <see cref="CarterPoseOn"/>); the figure is made once.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>A click on the minstrel or the bubble over them — the shell opens their songs.</summary>
    public event System.Action? MinstrelClicked;

    /// <summary>The minstrel's id as a drawn figure: never a villager's, and always the same, so they keep one face in every valley.</summary>
    private const int MinstrelFigureId = int.MaxValue - 11;

    private Villager? _minstrelFigure;
    private IReadOnlyList<GridPos>? _minstrelPathOf;
    private Vector2[] _minstrelPath = System.Array.Empty<Vector2>();
    private double[] _minstrelTimes = System.Array.Empty<double>();

    /// <summary>Where the minstrel is this frame, in the view's tile space — on the sim's road, or at the tavern's door — or null.</summary>
    internal Vector2? WhereTheMinstrelIs(SimWorld world)
    {
        if (world.Minstrel?.Visit is not { Route.Count: > 0 } visit)
        {
            return null;
        }

        if (!ReferenceEquals(visit.Route, _minstrelPathOf))
        {
            _minstrelPathOf = visit.Route;
            _minstrelPath = SmoothedPath(visit.Route.ToList());
            _minstrelTimes = SpreadTheTicks(visit.ReachedAt);
        }

        double now = world.Tick + _alpha;
        return now >= _minstrelTimes[^1] ? _minstrelPath[^1] : CarterPoseOn(_minstrelPath, _minstrelTimes, now, 1).At;
    }

    /// <summary>The minstrel as somebody the people's pass can draw: a grown traveller of no trade and no household.</summary>
    private Villager TheMinstrelsFigure(SimWorld world) => _minstrelFigure ??= new Villager
    {
        Id = MinstrelFigureId,
        Name = world.Config.MinstrelName,
        LifespanYears = 70,
        Carried = new Stockpile(world.GoodsCatalog.Count),
        LifeStage = LifeStage.Adult,
        AgeYears = 40,
        State = VillagerState.Idle,
    };

    /// <summary>Where the bubble over the minstrel is centred this frame — while there is a song to choose — or null.</summary>
    internal Vector2? TheMinstrelsBubble(SimWorld world) =>
        world.MinstrelWaitsForAChoice && WhereTheMinstrelIs(world) is Vector2 at
            ? ToScreen(at) - new Vector2(0f, (PersonPixels * (1f - PersonPointUp)) + (GreetingBubblePixels * 0.75f) + BubbleBob)
            : null;

    /// <summary>Whether a click at <paramref name="screen"/> is on the minstrel at the tavern, or on the bubble over them.</summary>
    internal bool MinstrelAt(Vector2 screen)
    {
        if (_world is null || !_world.MinstrelWaitsForAChoice || WhereTheMinstrelIs(_world) is not Vector2 at)
        {
            return false;
        }

        float reach = PersonReach + 4f;
        return ToScreen(at).DistanceSquaredTo(screen) < reach * reach || OnTheBubble(TheMinstrelsBubble(_world), screen);
    }

    /// <summary>The bubble, with the painted note in it (A537).</summary>
    private void DrawTheMinstrelsBubble(SimWorld world)
    {
        if (TheMinstrelsBubble(world) is Vector2 centre)
        {
            DrawTheGreetingBubble(centre, "moments", "song");
        }
    }

    /// <summary>Somebody whose way leads through the flames, drawn stepping round them — the view's only: to the sim it is open grass.</summary>
    private Vector2 RoundTheFire(Vector2 viewTile) =>
        _world is { TheMidwinterFireBurns: true } world ? RoundTheFire(viewTile, new Vector2(world.MidwinterFire!.At.X, world.MidwinterFire.At.Y)) : viewTile;

    /// <summary>Pure: nobody nearer the middle than three quarters of a tile, and nobody at nine tenths or past it moved at all.</summary>
    internal static Vector2 RoundTheFire(Vector2 viewTile, Vector2 fire)
    {
        const float Clear = 0.75f, Untouched = 0.9f;
        Vector2 off = viewTile - fire;
        float away = off.Length();
        return away >= Untouched ? viewTile
            : fire + ((away < 0.001f ? Vector2.Down : off / away) * (Clear + (away * (Untouched - Clear) / Untouched)));
    }
}

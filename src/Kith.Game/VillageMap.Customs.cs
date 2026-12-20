using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE MIDWINTER FIRE AND THE MINSTREL ON THE MAP (D1324, `specs/minstrels-and-bonfire.md §4, §5`). The fire burns where the sim lit it,
/// five nights, and leaves a scorched ring until the spring; the minstrel walks in on the sim's own road and stands at the tavern's door,
/// with one bubble over them while the village has a song to choose — a click on it, or on them, opens the songs.
/// <para>
/// 🎨 <b>The systems lane's stand-in</b>: the fire is the burning houses' own flames and embers on a small char (A386's paintings), the
/// minstrel an ordinary painted person, the bubble's note a few strokes. The art lane's to paint.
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

    /// <summary>The bubble, with a note in it: two heads, two stems and the beam.</summary>
    private void DrawTheMinstrelsBubble(SimWorld world)
    {
        if (TheMinstrelsBubble(world) is not Vector2 centre)
        {
            return;
        }

        float s = GreetingBubblePixels;
        DrawTheGreetingBubble(centre, null, null);
        Vector2 left = centre + new Vector2(-s * 0.17f, s * 0.15f), right = centre + new Vector2(s * 0.15f, s * 0.09f);
        Vector2 up = new(0f, -s * 0.36f), side = new(s * 0.07f, 0f);
        DrawCircle(left, s * 0.085f, BubbleInk);
        DrawCircle(right, s * 0.085f, BubbleInk);
        DrawLine(left + side, left + side + up, BubbleInk, 2f, true);
        DrawLine(right + side, right + side + up, BubbleInk, 2f, true);
        DrawLine(left + side + up, right + side + up, BubbleInk, 4f, true);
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

    private const int RoundPoints = 36;

    /// <summary>A rough round, one way out and the next way in: the edge a fire leaves on grass.</summary>
    private static Vector2 RoundOf(int i) =>
        Vector2.Right.Rotated(Mathf.Tau * i / RoundPoints) * (1f + (0.05f * Mathf.Sin(Mathf.Tau * i * 3 / RoundPoints)) + (0.03f * Mathf.Sin(Mathf.Tau * i * 7 / RoundPoints)));

    private static readonly Vector2[] RoundOnThePainting =
        Enumerable.Range(0, RoundPoints).Select(i => new Vector2(0.5f, 0.5f) + (RoundOf(i) * 0.4f)).ToArray();

    /// <summary>
    /// The midwinter fire, on the ground and under the people: the ring it has burned, from its first night until the spring; and while it
    /// burns, the light round it — faint by day, strong by night — its embers, and four flames.
    /// </summary>
    private void DrawTheMidwinterFire()
    {
        SimWorld world = _world!;
        if (!world.TheFiresRingShows)
        {
            return;
        }

        float ppt = _pixelsPerTile;
        GridPos tile = world.MidwinterFire!.At;
        Vector2 at = ToScreen(new Vector2(tile.X, tile.Y));
        bool burns = world.TheMidwinterFireBurns;
        if (burns)
        {
            float r = 3.4f * ppt;
            DrawTextureRect(ThePool(), new Rect2(at - new Vector2(r, r), new Vector2(r, r) * 2f), tile: false,
                modulate: Lifted(FireLight, 1f) with { A = 0.14f + (0.62f * _nightLevel) });
        }

        if (FirePainting("char_1x1") is Texture2D ring)
        {
            // ⛔ Cut round: the painting is a burnt building's floor, and square it reads as one (seen in a window, D1324).
            var rim = new Vector2[RoundPoints];
            for (int i = 0; i < RoundPoints; i++)
            {
                rim[i] = at + (RoundOf(i) * 0.6f * ppt);
            }

            Color char_ = AtNight(Colors.White, new Color(0.42f, 0.45f, 0.62f)) with { A = burns ? 0.95f : 0.7f };
            DrawPolygon(rim, new[] { char_ }, RoundOnThePainting, ring);
        }

        if (!burns)
        {
            return;
        }

        var embers = new Vector2(0.62f, 0.5f) * ppt;
        DrawTextureRect(ThePool(), new Rect2(at + new Vector2(0f, 0.1f * ppt) - embers, embers * 2f), tile: false,
            modulate: Lifted(FireLight, 1f) with { A = 0.95f });

        DrawAFlame(at + new Vector2(-0.22f, 0.02f) * ppt, 0.85f * ppt, 0.65f, 1, (float)(_peopleClock * 1.1) + 1.7f, 0.9f);
        DrawAFlame(at + new Vector2(0.24f, 0.04f) * ppt, 0.8f * ppt, 0.65f, 2, (float)(_peopleClock * 1.2) + 3.1f, 0.9f);
        DrawAFlame(at + new Vector2(0f, 0.12f) * ppt, 1.25f * ppt, 0.65f, 0, (float)_peopleClock, 1f);
        DrawAFlame(at + new Vector2(-0.04f, 0.24f) * ppt, 0.6f * ppt, 0.7f, 2, (float)(_peopleClock * 1.3) + 0.6f, 0.95f);
    }
}

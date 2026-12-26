using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ TOBIN'S WAGON (A433, <c>specs/caravan-art.md §6</c>; Joe's C1 and K2 at A423, built at his *"Yes, all four"*). The systems
/// lane's stand-in (flat shapes in the boat's way, W11) replaced by the art lane's picture, as <c>caravan.md §8</c> asked: on his road
/// a covered wagon side-on — a linen tilt on hoops with a red stripe at its foot, spoked wheels that turn as he drives — two oxen at
/// the yoke and Tobin walking at their heads; at his stand by the trading post (D1104), K2: the tilt rolled back over the load (hay,
/// two casks, hides, a sack), the pole grounded and the oxen out of it grazing beside the wagon, Tobin at its tail. Everything faces
/// the way he drives, left or right, as every figure on the map is drawn (D1107's heading, read side-on).
/// <para>
/// ⛔ Nothing is kept or rebuilt a frame but the side he faces, how far round a turn he is and how far the wagon has rolled (A452):
/// the pose is <see cref="WhereTheCarterIs"/>'s lerp, the oxen are the pastures' own painter (<see cref="DrawTheLook"/>), Tobin a
/// merchant's figure from the people's cache, stepping as any villager does.
/// </para>
/// </remarks>
public partial class VillageMap
{
    private static readonly Color OxHide = new("#9a6a42"), OxFace = new("#7a4e2e"), OxLegs = new("#4e3422"), OxHorn = new("#e8dcc0");

    private static readonly Color WagonWood = new("#8a6238"), WagonDark = new("#5a4028"), WagonIron = new("#3a3430"), WagonTilt = new("#ece2c8"),
        WagonTiltShade = new("#cfc2a2"), WagonStripe = new("#a83a2c"), WagonHay = new("#d8bf68"), WagonHayDark = new("#b89a48"),
        WagonCask = new("#8a5a2e"), WagonHide = new("#7a5034"), WagonSack = new("#cbb48a");

    /// <summary>A draught ox (A422): longer and lower than the cow, a ruddy hide and pale horns.</summary>
    internal static readonly BeastLook DraughtOx = new(0.64f, 0.15f, 0.33f, 0.17f, OxHide, 0f, OxFace, OxLegs, 0.075f, 0.055f, 0.11f, 0.0f, 1.0f, 1.3f);

    /// <summary>The figure Tobin is painted as: one id, so the people's cache keeps one Tobin.</summary>
    private const int TobinsFigure = 7001;

    /// <summary>His skin (A544): the brown he was painted in and his portrait has, whatever tones the villagers are given.</summary>
    internal const int TobinsSkin = 5;

    /// <summary>
    /// ⭐ The turn (A452, Joe's C2: <i>"keep left and right only, but add a short turn instead of the instant flip"</i>): how long
    /// the turnout takes to swing from one side to the other, in seconds of the people's clock (so paused it holds, and at speed
    /// it is no quicker than the people's own pace).
    /// </summary>
    internal const float TobinTurnSeconds = 0.55f;

    /// <summary>
    /// The narrowest the side-on wagon and oxen are drawn mid-turn, as a share of their width — near end-on. The picture changes
    /// side there, narrow, never at full width.
    /// </summary>
    internal const float TobinNarrowest = 0.3f;

    /// <summary>
    /// ⭐ THE END-ON VIEWS (A459; Joe's pick B of 2026-12-12, <i>"B, front and back"</i>, of his play note <i>"old tobin is walking
    /// in sideways from the north"</i>). The turnout faces one of four ways, each an angle of the turn: right (0), toward us down
    /// the map (π/2, the oxen's faces to us), left (π) and away up it (−π/2, the wagon's tail to us). A452's turn between left and
    /// right swung the team round the front or the back already; the end-on views are that half-way point, held.
    /// </summary>
    internal const float TobinRight = 0f, TobinToward = Mathf.Pi / 2f, TobinLeft = Mathf.Pi, TobinAway = -Mathf.Pi / 2f;

    /// <summary>
    /// How straight down or up the map a side-on drive must run to turn end-on (the heading's up-down share, ≈ 26° off straight),
    /// and how far an end-on drive must lean to turn side-on again (its left-right share, ≈ 37°): apart, so a road that wanders
    /// between the two never flickers from one picture to the other.
    /// </summary>
    internal const float TobinEndOnAt = 0.9f, TobinSideAgainAt = 0.6f;

    /// <summary>
    /// How far ahead of the wagon's middle the team is end-on, in tiles: toward us (in front, lower on the screen), and away (beyond
    /// the wagon, higher — further, so their backs and horns show over the tilt). Mid-turn it swings round on these between.
    /// </summary>
    internal const float TobinTeamAhead = 0.95f, TobinTeamBeyond = 1.2f;

    /// <summary>Where Tobin walks end-on: this far to the right of his team, in tiles, a tenth of a tile nearer us than they are.</summary>
    internal const float TobinBesideTheTeam = 0.40f;

    /// <summary>
    /// ⭐ The most the side-on team is tilted toward his heading, in radians (about 66°: past where he turns end-on, <see cref="TobinEndOnAt"/>,
    /// at about 64°). Joe's Larkspur, 2026-12-21: on a bridge laid at 45–60° the level team hung over the water — *"do we need a 360
    /// animated turning setup for him?"*, then *"All as recommended"*: tilted along his heading until the art lane's three-quarter views.
    /// </summary>
    internal const float TobinTiltAtMost = 1.15f;

    /// <summary>How far the side-on team is tilted toward his heading now (radians, + clockwise on screen) — eased as the turn is.</summary>
    private float _tobinTilt;

    /// <summary>The side Tobin last faced, +1 right or −1 left — kept, so he draws up side-on at his stand and an end-on U-turn goes round it.</summary>
    private float _tobinFacing = 1f;

    /// <summary>The way the turnout faces or is turning to (A459): <see cref="TobinRight"/>, <see cref="TobinToward"/>, <see cref="TobinLeft"/> or <see cref="TobinAway"/>.</summary>
    private float _tobinAims;

    /// <summary>How far round the turnout is (A452, A459): an angle in [−π, π), following <see cref="_tobinAims"/>.</summary>
    private float _tobinTurn;

    /// <summary>
    /// The wagon's walk as the people's is kept (A452, <see cref="Walk"/>): where it was last frame, how far it has rolled (tiles),
    /// and whether it is rolling. Tobin's stride, the oxen's step and the wheels are all paid for by it.
    /// </summary>
    private Walk _tobinWalk = new(Vector2.Zero, 0f, Vector2.Zero, StandAfterSeconds);

    /// <summary>The visit the turn and the walk are kept for: a new one (a load, a new valley) starts them afresh, square on.</summary>
    private CarterVisit? _tobinVisit;

    /// <summary>
    /// Where each piece of Tobin's turnout stands on screen this frame: the wagon's middle on the ground, the way it faces (+1
    /// right, −1 left, and between the two mid-turn: the cosine of the turn), whether the oxen are out of the pole (at his stand),
    /// Tobin's feet, the near and far ox's feet, and how far the team has swung toward us (+) or away (−) mid-turn.
    /// </summary>
    /// <para>
    /// Mid-hitch (A457) <paramref name="Hitch"/> says how far the team is put to the pole and where each piece of that stands;
    /// null square on, grazing or yoked.
    /// </para>
    internal readonly record struct TobinsPose(Vector2 Wagon, float Facing, bool Unhitched, Vector2 Tobin, Vector2 NearOx, Vector2 FarOx, float Swing = 0f, Hitching? Hitch = null, float Tilt = 0f);

    /// <summary>
    /// Tobin's turnout posed where <see cref="WhereTheCarterIs"/> has him: hitched while he drives (setting out, coming in, leaving),
    /// unhitched while he stands. The one place the drawing, a click and the probe read it from. Null while he is off the map.
    /// Mid-turn the team swings round the wagon on a flattened circle, ahead of it on either side and in front of it (or behind)
    /// half-way. <paramref name="now"/> is the probe's: the sim's tick to pose the hitch at, else this frame's.
    /// </summary>
    internal TobinsPose? PoseTobin(SimWorld world, double? now = null)
    {
        if (world.Carter is not CarterVisit visit || WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return null;
        }

        KeepTobinsVisit(visit, at, h);
        float f = FacingAt(_tobinTurn), s = SwingAt(_tobinTurn), u = _pixelsPerTile;
        Vector2 feet = ToScreen(at);
        float hitched = HitchAt(visit, now ?? (world.Tick + _alpha), world.Config.TicksPerDay, (ulong)(world.Config.CarterStaysDays * world.Config.TicksPerDay));
        if (hitched < 1f)
        {
            // At his stand (K2), and the hitch either side of it (A457): every piece where HitchPose has it, nought grazing.
            (Vector2 tobin, Vector2 near, Vector2 far, Hitching stage) = HitchPose(hitched);
            Vector2 On(Vector2 tile) => feet + new Vector2(tile.X * u * f, tile.Y * u);
            return new TobinsPose(feet, f, true, On(tobin), On(near), On(far), s, hitched > 0f ? stage : null);
        }

        // Hitched: the team ahead of the wagon side-on, in front of it or beyond it end-on (A459), round between; Tobin at their heads
        // side-on, beside them end-on.
        float square = Mathf.Abs(f), reach = s >= 0f ? TobinTeamAhead : TobinTeamBeyond;
        Vector2 team = feet + new Vector2(NearOxYoked.X * u * f, (NearOxYoked.Y + (reach * s)) * u);
        Vector2 tobinOff = new(((TobinLeading.X - NearOxYoked.X) * f) + (TobinBesideTheTeam * (1f - square)), ((TobinLeading.Y - NearOxYoked.Y) * square) + (0.10f * s));
        Vector2 farOx = team + new Vector2((FarOxYoked.X - NearOxYoked.X) * u * f, (FarOxYoked.Y - NearOxYoked.Y) * u);
        float tilt = _tobinTilt;
        return new TobinsPose(feet, f, false, TiltedAbout(feet, team + (tobinOff * u), tilt), TiltedAbout(feet, team, tilt), TiltedAbout(feet, farOx, tilt), s, null, tilt);
    }

    /// <summary>
    /// ⭐ THE HITCH (A457; Joe's pick of 2026-12-12, <i>"building history and tobin's oxen"</i>, of A452's film: the oxen jumping
    /// straight from grazing to yoked). How long putting the team to the pole takes, in days of the sim's own clock — over the last
    /// day before he sets off, and the same taking them out of it over the first day after he draws up. At 1× a day is about five
    /// seconds; faster it is quicker, as every walk on the map is.
    /// </summary>
    internal const double TobinHitchDays = 1.0;

    /// <summary>Where each piece stands at his stand, grazing (K2): tiles from the wagon's middle, facing right (× the side he faces).</summary>
    internal static readonly Vector2 TobinAtTheTail = new(-0.62f, 0.14f), NearOxGrazing = new(1.55f, 0.12f), FarOxGrazing = new(1.15f, -0.20f);

    /// <summary>And yoked, square on (C1): the near ox under the yoke, the far one beside it, Tobin at their heads.</summary>
    internal static readonly Vector2 NearOxYoked = new(0.95f, 0f), FarOxYoked = new(1.07f, -0.14f), TobinLeading = new(1.57f, 0.18f);

    /// <summary>Where Tobin stands mid-hitch: at the near ox's head, the side nearer us.</summary>
    internal static readonly Vector2 TobinAtTheOx = new(1.22f, 0.32f);

    /// <summary>
    /// What the hitch has got to (A457): the tilt drawn over the load (0 rolled up, 1 covered), the pole lifted from the ground to
    /// the yoke, whether the yoke is on, which way the near ox faces (−1 back toward the wagon, as it grazes; +1 the road's way; the
    /// cosine of its turn between), whether each ox has its head down, how far each has stepped, whether Tobin walks and how far,
    /// and how far the far ox has taken the yoked team's shade.
    /// </summary>
    internal readonly record struct Hitching(float Cover, float PoleLift, bool Yoked, float NearFaces, bool NearGrazes, bool FarGrazes, float NearStep, float FarStep, bool TobinWalks, float TobinWalked, float FarShade);

    /// <summary>
    /// Pure (A457): how far the team is hitched at <paramref name="now"/> (the sim's tick, the frame's share of the next included) —
    /// 1 yoked while he drives; at his stand nought, grazing, but falling from 1 over the first <see cref="TobinHitchDays"/> after he
    /// draws up and rising to 1 over the last before the tick he sets off (<paramref name="staysTicks"/> after he is greeted, the
    /// sim's own sum). Read only from what the visit keeps, so a load mid-hitch draws it where it was, and the log's <i>"has
    /// hitched his oxen and set off"</i> lands on a team already at the pole. The first tick the view sees him arrived is the one
    /// after the last tile's (the sim counts the tick after its systems run), so the unhitch starts from there and never jumps.
    /// </summary>
    internal static float HitchAt(CarterVisit visit, double now, int ticksPerDay, ulong staysTicks)
    {
        if (!visit.Arrived || visit.Leaving)
        {
            return 1f;
        }

        double span = TobinHitchDays * ticksPerDay;
        double hitched = visit.ReachedAt.Count > 0 ? 1.0 - ((now - (visit.ReachedAt[^1] + 1.0)) / span) : 0.0;
        if (visit.Greeted)
        {
            hitched = Math.Max(hitched, 1.0 - ((visit.GreetedAt + staysTicks - now) / span));
        }

        return (float)Math.Clamp(hitched, 0.0, 1.0);
    }

    /// <summary>
    /// Pure (A457): the hitch <paramref name="hitched"/> of the way through, as Tobin does it — he draws the tilt down over the load
    /// (to 0.22), walks along the wagon to the near ox's head (to 0.45); the oxen lift their heads, the near one walks back to the
    /// pole (0.48–0.70) and turns round into it (to 0.82) while the far one steps up beside it (0.55–0.75); the yoke goes on and the
    /// pole comes up off the ground to it (0.84–0.95); Tobin walks forward to their heads (0.86–1). Each piece eased in and out of
    /// its move, so nothing starts or stops with a jolt. Tiles from the wagon's middle, facing right.
    /// </summary>
    internal static (Vector2 Tobin, Vector2 NearOx, Vector2 FarOx, Hitching Stage) HitchPose(float hitched)
    {
        float h = Mathf.Clamp(hitched, 0f, 1f);
        float cover = Eased(Phase(h, 0f, 0.22f));
        float along = Eased(Phase(h, 0.22f, 0.45f)), forward = Eased(Phase(h, 0.86f, 1f));
        Vector2 tobin = forward > 0f ? TobinAtTheOx.Lerp(TobinLeading, forward) : TobinAtTheTail.Lerp(TobinAtTheOx, along);
        float walked = (TobinAtTheTail.DistanceTo(TobinAtTheOx) * along) + (TobinAtTheOx.DistanceTo(TobinLeading) * forward);
        bool walks = (h > 0.22f && h < 0.45f) || (h > 0.86f && h < 1f);

        float back = Eased(Phase(h, 0.48f, 0.70f)), round = Eased(Phase(h, 0.70f, 0.82f)), up = Eased(Phase(h, 0.55f, 0.75f));
        Vector2 near = NearOxGrazing.Lerp(NearOxYoked, back), far = FarOxGrazing.Lerp(FarOxYoked, up);
        var stage = new Hitching(
            cover,
            Eased(Phase(h, 0.84f, 0.95f)),
            h >= 0.83f,
            -Mathf.Cos(Mathf.Pi * round),
            h < 0.45f,
            h < 0.50f,
            3f * NearOxGrazing.DistanceTo(NearOxYoked) * back,
            0.5f + (3f * FarOxGrazing.DistanceTo(FarOxYoked) * up),
            walks,
            walked,
            h);
        return (tobin, near, far, stage);

        static float Phase(float x, float from, float to) => Mathf.Clamp((x - from) / (to - from), 0f, 1f);

        static float Eased(float t) => t * t * (3f - (2f * t));
    }

    /// <summary>
    /// Pure (A459): the way he faces after a heading <paramref name="heading"/>, from the way he <paramref name="aims"/> now. Side-on,
    /// a drive nearly straight down or up the map (<see cref="TobinEndOnAt"/>) turns him end-on, toward us or away; otherwise he
    /// faces the side it leans. End-on, he keeps it — toward or away as it runs — until the road leans past
    /// <see cref="TobinSideAgainAt"/>. Standing still he keeps what he had.
    /// </summary>
    internal static float TobinAimsAfter(float aims, Vector2 heading)
    {
        if (heading.LengthSquared() < 1e-8f)
        {
            return aims;
        }

        Vector2 h = heading.Normalized();
        bool endOn = Mathf.Abs(Mathf.Sin(aims)) > 0.5f;
        if (endOn ? Mathf.Abs(h.X) < TobinSideAgainAt : Mathf.Abs(h.Y) >= TobinEndOnAt)
        {
            return h.Y > 0f ? TobinToward : TobinAway;
        }

        return Mathf.Abs(h.X) > 0.2f ? (h.X > 0f ? TobinRight : TobinLeft) : aims;
    }

    /// <summary>
    /// Pure (D1354, Joe's Larkspur): the tilt that lays the side-on team along <paramref name="heading"/> — the angle from the way it
    /// faces (<paramref name="aims"/>, right or left) to the heading, held within <see cref="TobinTiltAtMost"/>; nought end-on
    /// (the end-on picture is drawn as it was) and standing still.
    /// </summary>
    internal static float TobinTiltFor(Vector2 heading, float aims)
    {
        if (heading.LengthSquared() < 1e-8f || Mathf.Abs(Mathf.Sin(aims)) > 0.5f)
        {
            return 0f;
        }

        float from = Mathf.Cos(aims) > 0f ? 0f : Mathf.Pi;
        float tilt = Mathf.Wrap(Mathf.Atan2(heading.Y, heading.X) - from, -Mathf.Pi, Mathf.Pi);
        // ⚠️ A HAIR IS NOUGHT (D1355): `Wrap` leaves a level heading a ten-millionth of a radian below nought, and a team tilted by it is
        // turned for nothing — and the probe's "level, nought" read ⛔ on the commit that built the tilt (D1354), its last probe run
        // before the last edit.
        return Mathf.IsZeroApprox(tilt) ? 0f : Mathf.Clamp(tilt, -TobinTiltAtMost, TobinTiltAtMost);
    }

    /// <summary>Pure (D1354): <paramref name="at"/> turned <paramref name="tilt"/> about the wagon's feet <paramref name="feet"/>.</summary>
    internal static Vector2 TiltedAbout(Vector2 feet, Vector2 at, float tilt) => tilt == 0f ? at : feet + (at - feet).Rotated(tilt);

    /// <summary>
    /// Pure (A459): the angle the turn swings to for an aim — the nearer way round; half a turn off, the way that passes through
    /// <paramref name="through"/> (round the front or the back for a change of side, round the side he kept for toward to away).
    /// </summary>
    internal static float TurnTowardAim(float turn, float aims, float through)
    {
        float delta = Mathf.Wrap(aims - turn, -Mathf.Pi, Mathf.Pi);
        if (Mathf.Abs(delta) > Mathf.Pi - 1e-3f)
        {
            delta = Mathf.Cos(turn + (Mathf.Pi / 2f) - through) > 0f ? Mathf.Pi : -Mathf.Pi;
        }

        return turn + delta;
    }

    /// <summary>Pure (A452): the way the turnout faces a turn <paramref name="turn"/> round — ±1 square on a side, the cosine between, nought end-on.</summary>
    internal static float FacingAt(float turn) => Squared(Mathf.Cos(turn));

    /// <summary>Pure (A452, A459): how far the team has swung toward us (+) or away (−) — nought square on a side, ±1 end-on.</summary>
    internal static float SwingAt(float turn) => Squared(Mathf.Sin(turn));

    /// <summary>Nought for a float's dust about nought (cos π/2 is −4·10⁻⁸), so end-on faces neither side and square on swings neither way.</summary>
    private static float Squared(float x) => Mathf.Abs(x) < 1e-6f ? 0f : x;

    /// <summary>
    /// Pure (A459): whether the turnout is drawn end-on — hitched, and turned past the narrowest the side-on picture is drawn
    /// (<see cref="TobinNarrowest"/>), so it changes from one picture to the other where the two are about as wide.
    /// </summary>
    internal static bool TobinDrawnEndOn(TobinsPose pose) => !pose.Unhitched && Mathf.Abs(pose.Facing) < TobinNarrowest;

    /// <summary>
    /// Pure (A452): the share of their width the side-on pieces are drawn at, signed by the side — the facing, but never narrower
    /// than <see cref="TobinNarrowest"/>, so the picture changes side narrow (±0.3 to ∓0.3) and never at full width (±1 to ∓1).
    /// </summary>
    internal static float DrawnWidth(float facing) => facing >= 0f ? Mathf.Max(facing, TobinNarrowest) : Mathf.Min(facing, -TobinNarrowest);

    /// <summary>
    /// Pure (A452): the turn after <paramref name="seconds"/> of the people's clock, swinging toward <paramref name="target"/> (from
    /// <see cref="TurnTowardAim"/>) at half a turn in <see cref="TobinTurnSeconds"/>, put back in [−π, π).
    /// </summary>
    internal static float TurnedOn(float turn, float target, float seconds) => Mathf.Wrap(Mathf.MoveToward(turn, target, Mathf.Pi * seconds / TobinTurnSeconds), -Mathf.Pi, Mathf.Pi);

    /// <summary>A new visit — his first frame on the map, a load — starts the turn square on the way he drives and the walk still.</summary>
    private void KeepTobinsVisit(CarterVisit visit, Vector2 at, Vector2 heading)
    {
        if (ReferenceEquals(visit, _tobinVisit))
        {
            return;
        }

        _tobinVisit = visit;
        float side = _tobinFacing > 0f ? TobinRight : TobinLeft;
        _tobinAims = visit.Arrived && !visit.Leaving ? side : TobinAimsAfter(side, heading);
        _tobinFacing = Mathf.Abs(Mathf.Cos(_tobinAims)) > 0.5f ? Mathf.Sign(Mathf.Cos(_tobinAims)) : _tobinFacing;
        _tobinTurn = _tobinAims;
        _tobinTilt = visit.Arrived && !visit.Leaving ? 0f : TobinTiltFor(heading, _tobinAims);
        _tobinWalk = new Walk(at, 0f, Vector2.Zero, StandAfterSeconds);
    }

    /// <summary>
    /// The probe's door (A459): a second of the turnout's frames where he stands now, as <see cref="StepTobinsTurnout"/> steps them,
    /// so a pose read after it reads the turn settled — the probe draws no frames of its own.
    /// </summary>
    internal void SettleTobin(SimWorld world)
    {
        if (world.Carter is not CarterVisit visit || WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return;
        }

        KeepTobinsVisit(visit, at, h);
        for (int i = 0; i < 60; i++)
        {
            StepTobin(at, h, 1.0 / 60.0, 1.0 / 60.0, visit.Arrived && !visit.Leaving);
        }
    }

    /// <summary>A frame of Tobin's turnout (A452) — <see cref="_Process"/>, beside the people's clock: the wagon's roll and the turn.</summary>
    private void StepTobinsTurnout()
    {
        if (_world is not { Carter: CarterVisit visit } world || WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return;
        }

        KeepTobinsVisit(visit, at, h);
        StepTobin(at, h, _peopleFrameSeconds, _peopleFrameSeconds * Math.Clamp(_flowPace, 0.0, PeoplePaceAtMost), visit.Arrived && !visit.Leaving);
    }

    /// <summary>
    /// One frame of the turnout at <paramref name="at"/> (tile space), heading <paramref name="heading"/>: the walk advanced as a
    /// person's is (<see cref="WalkedOn"/>, <see cref="HeadingOn"/>), and the turn swung toward the way he now faces
    /// (<see cref="TobinAimsAfter"/>) — at his stand (<paramref name="standing"/>, drawn up, unhitching, grazing, hitching) the side
    /// he last faced, since the hitch is drawn side-on. A change of side begun on a heading up the map swings the team round the
    /// back, otherwise round the front; toward to away goes round the side he kept. Also the probe's door.
    /// </summary>
    internal void StepTobin(Vector2 at, Vector2 heading, double frameSeconds, double clockSeconds, bool standing = false)
    {
        Vector2 moved = at - _tobinWalk.Tile;
        float walked = WalkedOn(_tobinWalk.Walked, moved.Length(), StepOf(LifeStage.Adult), frameSeconds);
        (Vector2 going, float still) = HeadingOn(_tobinWalk.Heading, _tobinWalk.StillFor, moved, frameSeconds);
        _tobinWalk = new Walk(at, walked, going, still);

        float aims = standing ? (_tobinFacing > 0f ? TobinRight : TobinLeft) : TobinAimsAfter(_tobinAims, heading);
        bool endOn = Mathf.Abs(Mathf.Sin(aims)) > 0.5f;
        float through = endOn ? (_tobinFacing > 0f ? TobinRight : TobinLeft) : (heading.Y < 0f ? TobinAway : TobinToward);
        _tobinFacing = endOn ? _tobinFacing : Mathf.Sign(Mathf.Cos(aims));
        _tobinAims = aims;
        _tobinTurn = TurnedOn(_tobinTurn, TurnTowardAim(_tobinTurn, aims, through), (float)clockSeconds);
        _tobinTilt = Mathf.MoveToward(_tobinTilt, standing ? 0f : TobinTiltFor(heading, aims), Mathf.Pi * (float)clockSeconds / TobinTurnSeconds);
    }

    /// <summary>
    /// Tobin's figure this frame (A452): side-on, or mid-turn facing us (the team swinging round the front) or away (round the
    /// back); walking while the wagon rolls, through the same stride as any villager (<see cref="MotionOf"/>, paid for by the
    /// distance the wagon has rolled), standing otherwise. Also the probe's door.
    /// </summary>
    internal (FigureKey Key, PersonMotion Motion) TobinsFigureNow(TobinsPose pose, bool poses)
    {
        FigurePose facing = Mathf.Abs(pose.Facing) < 0.55f ? (pose.Swing >= 0f ? FigurePose.Front : FigurePose.Back) : FigurePose.Side;
        bool walking = pose.Hitch is Hitching hitch ? hitch.TobinWalks : !pose.Unhitched && _tobinWalk.Heading != Vector2.Zero;
        var still = new FigureKey(TobinsFigure, LifeStage.Adult, JobKind.Merchant, facing, pose.Facing < 0f, FigureHold.None, walking, false, null, false, false, false,
            Skin: TobinsSkin);
        PersonMotion motion = MotionOf(still, false, pose.Hitch is Hitching mid ? mid.TobinWalked : _tobinWalk.Walked, _peopleClock, poses);
        return (still with { Beat = motion.Beat }, motion);
    }

    /// <summary>
    /// The probe's door (A452): Tobin steps while the wagon rolls and stands when it stops; a turn takes about half a second, the
    /// team swinging round the front on a drive down the map and round the back on one up it, the picture never changing side at
    /// full width in one frame. Poses its own walk and turn on the people's clock and puts the kept ones back.
    /// </summary>
    internal List<string> TobinsStrideAndTurnFaults()
    {
        var faults = new List<string>();
        (float facingWas, float aimsWas, float turnWas, Walk walkWas, double clockWas, float tiltWas) = (_tobinFacing, _tobinAims, _tobinTurn, _tobinWalk, _peopleClock, _tobinTilt);
        try
        {
            const double frame = 1.0 / 30.0;
            (_tobinFacing, _tobinAims, _tobinTurn) = (1f, TobinRight, TobinRight);
            _tobinWalk = new Walk(Vector2.Zero, 0f, Vector2.Zero, StandAfterSeconds);
            var driving = new TobinsPose(Vector2.Zero, 1f, false, Vector2.Zero, Vector2.Zero, Vector2.Zero);
            int changes = 0, beat = -1;
            bool walking = true;
            for (int i = 1; i <= 60; i++)
            {
                StepTobin(new Vector2(i * 0.03f, 0f), new Vector2(1f, 0f), frame, frame);
                _peopleClock += frame;
                (FigureKey key, _) = TobinsFigureNow(driving, poses: true);
                walking &= key.Walking;
                changes += key.Beat != beat ? 1 : 0;
                beat = key.Beat;
            }

            if (!walking || changes < 6)
            {
                faults.Add($"driving two seconds he walked {walking} and changed his step {changes} times (want walking, 6 or more)");
            }

            for (int i = 0; i < 15; i++)
            {
                StepTobin(new Vector2(1.8f, 0f), new Vector2(1f, 0f), frame, frame);
            }

            if (TobinsFigureNow(driving, poses: true).Key.Walking)
            {
                faults.Add("the wagon stopped half a second and he still walks");
            }

            foreach ((Vector2 heading, float swings) in new[] { (new Vector2(-1f, 0.3f), 1f), (new Vector2(-1f, -0.3f), -1f) })
            {
                (_tobinFacing, _tobinAims, _tobinTurn) = (1f, TobinRight, TobinRight);
                int frames = 0;
                float widthWas = DrawnWidth(1f), widestStep = 0f, swing = 0f;
                bool facedUs = false;
                while (FacingAt(_tobinTurn) > -1f && frames < 200)
                {
                    StepTobin(new Vector2(1.8f, 0f), heading, 1.0 / 60.0, 1.0 / 60.0);
                    frames++;
                    float width = DrawnWidth(FacingAt(_tobinTurn));
                    widestStep = Mathf.Max(widestStep, Mathf.Abs(width - widthWas));
                    widthWas = width;
                    float s = SwingAt(_tobinTurn);
                    swing = Mathf.Abs(s) > Mathf.Abs(swing) ? s : swing;
                    var mid = new TobinsPose(Vector2.Zero, FacingAt(_tobinTurn), false, Vector2.Zero, Vector2.Zero, Vector2.Zero, s);
                    facedUs |= TobinsFigureNow(mid, poses: true).Key.Pose == (swings > 0f ? FigurePose.Front : FigurePose.Back);
                }

                if (frames < 24 || frames > 40 || widestStep > (2f * TobinNarrowest) + 0.05f || swing * swings < 0.9f || !facedUs)
                {
                    faults.Add($"turning to the left heading {heading}: {frames} frames at 60 a second (want 24 to 40), the widest step between frames {widestStep:F2} (want {2f * TobinNarrowest:F2} at most), swung {swing:F2} (want {swings}), faced {(swings > 0f ? "us" : "away")} {facedUs}");
                }
            }

            faults.AddRange(TobinsEndOnFaults());
            faults.AddRange(TobinsTiltFaults());
        }
        finally
        {
            (_tobinFacing, _tobinAims, _tobinTurn, _tobinWalk, _peopleClock, _tobinTilt) = (facingWas, aimsWas, turnWas, walkWas, clockWas, tiltWas);
        }

        return faults;
    }

    /// <summary>
    /// Part of <see cref="TobinsStrideAndTurnFaults"/> (A459, Joe's <i>"B, front and back"</i>): driving straight down the map he
    /// turns end-on toward us, straight up it away, a quarter turn in about a quarter of a second, drawn end-on at its end with
    /// Tobin facing the way the team does; drawn up at his stand he turns back to the side he kept; and an end-on U-turn goes round
    /// that side, never the other.
    /// </summary>
    private List<string> TobinsEndOnFaults()
    {
        var faults = new List<string>();
        foreach ((Vector2 heading, float swings) in new[] { (new Vector2(0f, 1f), 1f), (new Vector2(0.1f, -1f), -1f) })
        {
            (_tobinFacing, _tobinAims, _tobinTurn) = (1f, TobinRight, TobinRight);
            int frames = 0;
            float widthWas = DrawnWidth(1f), widestStep = 0f;
            while (frames < 120 && Mathf.Abs(SwingAt(_tobinTurn) - swings) > 1e-3f)
            {
                StepTobin(new Vector2(1.8f, 0f), heading, 1.0 / 60.0, 1.0 / 60.0);
                frames++;
                float width = DrawnWidth(FacingAt(_tobinTurn));
                widestStep = Mathf.Max(widestStep, Mathf.Abs(width - widthWas));
                widthWas = width;
            }

            var end = new TobinsPose(Vector2.Zero, FacingAt(_tobinTurn), false, Vector2.Zero, Vector2.Zero, Vector2.Zero, SwingAt(_tobinTurn));
            FigurePose figure = TobinsFigureNow(end, poses: true).Key.Pose;
            if (frames < 12 || frames > 22 || widestStep > 0.15f || !TobinDrawnEndOn(end) || figure != (swings > 0f ? FigurePose.Front : FigurePose.Back))
            {
                faults.Add($"driving {(swings > 0f ? "down" : "up")} the map from side-on: {frames} frames at 60 a second to end-on (want 12 to 22), the widest step {widestStep:F2} (want 0.15 at most), drawn end-on {TobinDrawnEndOn(end)}, Tobin {figure} (want {(swings > 0f ? FigurePose.Front : FigurePose.Back)})");
            }
        }

        (_tobinFacing, _tobinAims, _tobinTurn) = (-1f, TobinToward, TobinToward);
        for (int i = 0; i < 30; i++)
        {
            StepTobin(new Vector2(1.8f, 0f), new Vector2(0f, 1f), 1.0 / 60.0, 1.0 / 60.0, standing: true);
        }

        if (FacingAt(_tobinTurn) != -1f)
        {
            faults.Add($"drawn up end-on, half a second at his stand he faces {FacingAt(_tobinTurn):F2} (want -1, the side he kept)");
        }

        (_tobinFacing, _tobinAims, _tobinTurn) = (-1f, TobinToward, TobinToward);
        float most = -1f, least = 1f;
        for (int i = 0; i < 40; i++)
        {
            StepTobin(new Vector2(1.8f, 0f), new Vector2(0f, -1f), 1.0 / 60.0, 1.0 / 60.0);
            most = Mathf.Max(most, FacingAt(_tobinTurn));
            least = Mathf.Min(least, FacingAt(_tobinTurn));
        }

        if (most > 0.3f || least > -0.99f || SwingAt(_tobinTurn) > -0.999f)
        {
            faults.Add($"an end-on U-turn, kept side left: faced between {least:F2} and {most:F2} (want round the left, -1, never past 0.3), swung {SwingAt(_tobinTurn):F2} (want -1, away)");
        }

        return faults;
    }

    /// <summary>
    /// Part of <see cref="TobinsStrideAndTurnFaults"/> (D1354, Joe's Larkspur): the side-on team tilted along his heading. Level on a
    /// level road; on a road down and to the right at 53°, 53° (and to the left, the mirror); held at <see cref="TobinTiltAtMost"/> near
    /// end-on; nought end-on; the team turned with it lies ahead along the heading; a second's driving eases into it, and half a
    /// second at his stand lays it level again.
    /// </summary>
    private List<string> TobinsTiltFaults()
    {
        var faults = new List<string>();
        Vector2 down = new Vector2(0.6f, 0.8f);
        float want = Mathf.Atan2(0.8f, 0.6f);
        float level = TobinTiltFor(new Vector2(1f, 0f), TobinRight), right = TobinTiltFor(down, TobinRight);
        float left = TobinTiltFor(new Vector2(-0.6f, 0.8f), TobinLeft), steep = TobinTiltFor(new Vector2(0.3f, 0.954f), TobinRight);
        float endOn = TobinTiltFor(new Vector2(0f, 1f), TobinToward);
        Vector2 ahead = (TiltedAbout(Vector2.Zero, new Vector2(NearOxYoked.X, 0f), right)).Normalized();
        if (level != 0f || Mathf.Abs(right - want) > 1e-3f || Mathf.Abs(left + want) > 1e-3f || Mathf.Abs(steep - TobinTiltAtMost) > 1e-3f
            || endOn != 0f || ahead.DistanceTo(down) > 1e-3f)
        {
            faults.Add($"the team's tilt: level {level:F2} (want 0), down-right {right:F2} and down-left {left:F2} (want ±{want:F2}), steep {steep:F2} "
                + $"(want {TobinTiltAtMost:F2}), end-on {endOn:F2} (want 0), the team ahead along {ahead} (want {down})");
        }

        (_tobinFacing, _tobinAims, _tobinTurn, _tobinTilt) = (1f, TobinRight, TobinRight, 0f);
        for (int i = 0; i < 60; i++)
        {
            StepTobin(new Vector2(1.8f, 0f), down, 1.0 / 60.0, 1.0 / 60.0);
        }

        float driven = _tobinTilt;
        for (int i = 0; i < 30; i++)
        {
            StepTobin(new Vector2(1.8f, 0f), down, 1.0 / 60.0, 1.0 / 60.0, standing: true);
        }

        if (Mathf.Abs(driven - want) > 1e-3f || _tobinTilt != 0f)
        {
            faults.Add($"a second down-right at 53° tilts the team {driven:F2} (want {want:F2}); half a second at his stand leaves {_tobinTilt:F2} (want 0)");
        }

        return faults;
    }

    /// <summary>
    /// The probe's door (A457): the hitch is a walk, not a jump. Drawn up, the team stays yoked a tick and is out of the pole a day
    /// later; greeted, it is grazing until a day before he sets off and at the pole the tick he does; driving, yoked. Over the hitch
    /// no piece moves more than a twentieth of a tile in a four-hundredth of it, the near ox changes side narrow (its drawn width
    /// never stepping more than Tobin's turn allows), the tilt is down before Tobin walks, the near ox is round before the yoke goes
    /// on, and the pole lifts only once it is.
    /// </summary>
    internal static List<string> TobinsHitchFaults()
    {
        var faults = new List<string>();
        const int day = 4;
        const ulong stays = 5 * day;
        var visit = new CarterVisit { Call = CarterCall.BlueMoon, CalledFor = -1, InSide = 0, Stand = new GridPos(0, 0), OnAt = 90, Route = new List<GridPos> { new(1, 0), new(0, 0) }, ReachedAt = new List<ulong> { 90, 100 }, Reached = 2 };
        float At(double now) => HitchAt(visit, now, day, stays);
        if (At(100.5) != 1f)
        {
            faults.Add($"driving in, {At(100.5):F2} hitched (want 1)");
        }

        visit.Arrived = true;
        (double now, float want, string when)[] arrived = { (101, 1f, "the tick he is seen drawn up"), (103, 0.5f, "half a day on"), (105, 0f, "a day on"), (400, 0f, "waiting long, ungreeted") };
        visit.Greeted = true;
        visit.GreetedAt = 110;
        (double now, float want, string when)[] greeted = { (120, 0f, "greeted, days before he goes"), (126, 0f, "a day before he goes"), (128, 0.5f, "half a day before"), (130, 1f, "the tick he goes") };
        visit.Greeted = false;
        foreach ((double now, float want, string when) in arrived)
        {
            if (Mathf.Abs(At(now) - want) > 0.01f)
            {
                faults.Add($"{when}, {At(now):F2} hitched (want {want})");
            }
        }

        visit.Greeted = true;
        foreach ((double now, float want, string when) in greeted)
        {
            if (Mathf.Abs(At(now) - want) > 0.01f)
            {
                faults.Add($"{when}, {At(now):F2} hitched (want {want})");
            }
        }

        float steepest = 0f;
        for (double now = 100; now < 132; now += 0.05)
        {
            steepest = Mathf.Max(steepest, Mathf.Abs(At(now + 0.05) - At(now)));
        }

        if (steepest > 0.05f / day * 1.01f)
        {
            faults.Add($"the hitch moves {steepest:F2} in a twentieth of a tick (want {0.05f / day:F4} at most — a day's walk, not a jump)");
        }

        visit.Leaving = true;
        if (At(131) != 1f)
        {
            faults.Add($"leaving, {At(131):F2} hitched (want 1)");
        }

        (Vector2 tobin, Vector2 near, Vector2 far, Hitching stage) was = HitchPose(0f);
        float moved = 0f, widthStep = 0f, widthWas = DrawnWidth(was.stage.NearFaces);
        string? order = null;
        for (int i = 1; i <= 400; i++)
        {
            var now = HitchPose(i / 400f);
            moved = Mathf.Max(moved, Mathf.Max(now.Tobin.DistanceTo(was.tobin), Mathf.Max(now.NearOx.DistanceTo(was.near), now.FarOx.DistanceTo(was.far))));
            float width = DrawnWidth(now.Stage.NearFaces);
            widthStep = Mathf.Max(widthStep, Mathf.Abs(width - widthWas));
            widthWas = width;
            Hitching s = now.Stage;
            order ??= s.TobinWalks && s.Cover < 1f ? "Tobin walks before the tilt is down"
                : s.Yoked && (s.NearFaces < 0.99f || now.NearOx.DistanceTo(NearOxYoked) > 0.01f) ? "the yoke is on before the near ox is round at the pole"
                : s.PoleLift > 0f && !s.Yoked ? "the pole lifts before the yoke is on"
                : null;
            was = now;
        }

        if (moved > 0.05f)
        {
            faults.Add($"over the hitch a piece moves {moved:F2} tiles in a four-hundredth of it (want 0.05 at most)");
        }

        if (widthStep > (2f * TobinNarrowest) + 0.05f)
        {
            faults.Add($"the near ox's drawn width steps {widthStep:F2} between frames (want {2f * TobinNarrowest:F2} at most: a turn, not a flip)");
        }

        if (order is not null)
        {
            faults.Add($"out of order: {order}");
        }

        (Vector2 t0, Vector2 n0, Vector2 f0, Hitching s0) = HitchPose(0f);
        (Vector2 t1, Vector2 n1, Vector2 f1, Hitching s1) = HitchPose(1f);
        if (t0 != TobinAtTheTail || n0 != NearOxGrazing || f0 != FarOxGrazing || s0.NearFaces > -0.99f || !s0.NearGrazes || s0.Cover != 0f
            || t1 != TobinLeading || n1 != NearOxYoked || f1 != FarOxYoked || s1.NearFaces < 0.99f || s1.NearGrazes || s1.Cover != 1f || s1.PoleLift != 1f)
        {
            faults.Add($"the hitch's ends are not his stand and the yoke: {HitchPose(0f)} … {HitchPose(1f)}");
        }

        return faults;
    }

    /// <summary>Tobin's turnout, C1 on the road and K2 at his stand (the bubble over him while he waits: <see cref="DrawTheGreetingBubbles"/>).</summary>
    private void DrawTheCarter()
    {
        SimWorld world = _world!;
        if (PoseTobin(world) is not TobinsPose pose)
        {
            return;
        }

        // ⭐ Painted (A567, `VillageMap.TeamPainted.cs`), side-on; end-on and with the watercolour off, drawn here as before.
        if (DrawThePaintedTeam(pose))
        {
            return;
        }

        float f = pose.Facing < 0f ? -1f : 1f, wide = DrawnWidth(pose.Facing), u = _pixelsPerTile;
        if (!pose.Unhitched)
        {
            // ⭐ Paid for by the road rolled (A452), as Tobin's stride is: the oxen step and the wheels turn while the wagon moves.
            float step = 3f * _tobinWalk.Walked;
            if (TobinDrawnEndOn(pose))
            {
                DrawTheCarterEndOn(pose, pose.Swing > 0f, step);
                return;
            }

            // ⭐ Laid along his heading (D1354, Joe's Larkspur): every side-on piece turned by the pose's tilt, so on a bridge set at an
            // angle the team stays on the deck. Tobin walks upright where the turned pose puts him.
            float tilt = pose.Tilt;
            void Wagon() => Squeezed(pose.Wagon, wide, () => DrawTheWagon(Vector2.Zero, f, cover: 1f, resting: false, step), tilt);
            void Pole() => DrawLine(pose.Wagon + new Vector2(0.44f * u * wide, -0.27f * u).Rotated(tilt), pose.NearOx + new Vector2(0f, -0.40f * u).Rotated(tilt), AtNight(WagonDark), Mathf.Max(1f, u * 0.025f) * 1.6f, true);
            void FarOx() => Squeezed(pose.FarOx, wide, () => DrawTheOx(Vector2.Zero, f, step + 0.5f, far: true), tilt);
            void NearOx() => Squeezed(pose.NearOx, wide, () =>
            {
                DrawTheOx(Vector2.Zero, f, step, far: false);
                DrawTheYoke(Vector2.Zero, f);
            }, tilt);

            // Nearer the bottom of the screen is nearer us: mid-turn the team swings in front of the wagon, or behind it.
            if (pose.Swing > 0.2f)
            {
                Wagon();
                Pole();
                FarOx();
                NearOx();
                DrawTobin(pose);
            }
            else if (pose.Swing < -0.2f)
            {
                DrawTobin(pose);
                FarOx();
                NearOx();
                Pole();
                Wagon();
            }
            else
            {
                FarOx();
                Pole();
                Wagon();
                NearOx();
                DrawTobin(pose);
            }
        }
        else if (pose.Hitch is Hitching hitch)
        {
            DrawTheHitch(pose, hitch, f, wide);
        }
        else
        {
            Squeezed(pose.Wagon, wide, () => DrawTheWagon(Vector2.Zero, f, cover: 0f, resting: true, 0f));
            Squeezed(pose.FarOx, wide, () =>
            {
                DrawTheLook(Vector2.Zero, DraughtOx, f, true, 0f, 77u);
                DrawTheOxHorns(Vector2.Zero, f, grazing: true);
            });
            Squeezed(pose.NearOx, wide, () =>
            {
                DrawTheLook(Vector2.Zero, DraughtOx, -f, true, 0f, 80u);
                DrawTheOxHorns(Vector2.Zero, -f, grazing: true);
            });
            DrawTobin(pose);
        }

        // While he waits to be greeted, the greeting bubble over his head (A453) — drawn over the people, with the band's.
    }

    /// <summary>
    /// The hitch under way (A457), as <see cref="HitchPose"/> has it: the wagon with its tilt part drawn, the far ox, the pole on its
    /// way up, the near ox — turning on the squeeze Tobin's own turn uses (A452), so it changes side narrow — and Tobin.
    /// </summary>
    private void DrawTheHitch(TobinsPose pose, Hitching hitch, float f, float wide)
    {
        float u = _pixelsPerTile;
        Squeezed(pose.Wagon, wide, () => DrawTheWagon(Vector2.Zero, f, hitch.Cover, resting: false, 0f));
        Squeezed(pose.FarOx, wide, () =>
        {
            BeastLook look = DraughtOx with { Hide = OxHide.Darkened(0.12f * hitch.FarShade), Face = OxFace.Darkened(0.12f * hitch.FarShade) };
            DrawTheLook(Vector2.Zero, look, f, hitch.FarGrazes, hitch.FarStep, 77u);
            DrawTheOxHorns(Vector2.Zero, f, hitch.FarGrazes);
        });

        Vector2 grounded = pose.Wagon + new Vector2(0.80f * u * wide, -0.02f * u), yoke = pose.NearOx + new Vector2(0f, -0.40f * u);
        Vector2 from = pose.Wagon + new Vector2(Mathf.Lerp(0.48f, 0.44f, hitch.PoleLift) * u * wide, -0.27f * u);
        DrawLine(from, grounded.Lerp(yoke, hitch.PoleLift), AtNight(WagonDark), Mathf.Max(1f, u * 0.025f) * 1.6f, true);

        float faces = f * Mathf.Sign(hitch.NearFaces == 0f ? 1f : hitch.NearFaces);
        Squeezed(pose.NearOx, DrawnWidth(hitch.NearFaces) * wide, () =>
        {
            DrawTheLook(Vector2.Zero, DraughtOx, faces, hitch.NearGrazes, hitch.NearStep, 80u);
            DrawTheOxHorns(Vector2.Zero, faces, hitch.NearGrazes);
            if (hitch.Yoked)
            {
                DrawTheYoke(Vector2.Zero, faces);
            }
        });
        DrawTobin(pose);
    }

    /// <summary>An ox at the yoke, stepping; the far one a shade darker.</summary>
    private void DrawTheOx(Vector2 feet, float f, float step, bool far)
    {
        BeastLook look = far ? DraughtOx with { Hide = OxHide.Darkened(0.12f), Face = OxFace.Darkened(0.12f) } : DraughtOx;
        DrawTheLook(feet, look, f, false, step, far ? 5u : 9u);
        DrawTheOxHorns(feet, f, grazing: false);
    }

    /// <summary>The ox's head as <see cref="DrawTheLook"/> puts it, for the horns and the yoke.</summary>
    private Vector2 OxHead(Vector2 feet, float f, bool grazing)
    {
        float u = _pixelsPerTile, len = DraughtOx.Len * u, legH = DraughtOx.LegH * u, rx = len * DraughtOx.Rx, ry = len * DraughtOx.Ry;
        var body = feet + new Vector2(0f, -legH - (ry * 0.85f));
        Vector2 shoulder = body + new Vector2(rx * 0.85f * f, -ry * 0.2f);
        return grazing ? feet + new Vector2((rx + (0.05f * u)) * f, -0.025f * u) : shoulder + new Vector2(0.07f * u * f, DraughtOx.HeadUp * u);
    }

    private void DrawTheOxHorns(Vector2 feet, float f, bool grazing)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Vector2 head = OxHead(feet, f, grazing);
        Vector2 root = head + new Vector2(-0.01f * u * f, -DraughtOx.HeadRy * u * 0.8f);
        Vector2 mid = root + new Vector2(0.025f * u * f, -0.03f * u), tip = mid + new Vector2(0.025f * u * f, 0.006f * u);
        DrawPolyline(new[] { root, mid, tip }, AtNight(BeastInk with { A = 0.7f }), line * 1.5f, true);
        DrawPolyline(new[] { root, mid, tip }, AtNight(OxHorn), line * 0.8f, true);
    }

    /// <summary>The yoke over the near ox's neck — the far one's hidden behind it.</summary>
    private void DrawTheYoke(Vector2 team, float f)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Vector2 neck = OxHead(team, f, false) + new Vector2(-0.09f * u * f, -0.02f * u);
        DrawLine(neck + new Vector2(0f, -0.06f * u), neck + new Vector2(0f, 0.05f * u), AtNight(WagonDark), line * 2.2f, true);
        DrawLine(neck + new Vector2(-0.03f * u * f, -0.06f * u), neck + new Vector2(0.03f * u * f, -0.06f * u), AtNight(WagonDark), line * 2.6f, true);
    }

    /// <summary>
    /// The wagon side-on about <paramref name="feet"/> (its middle, on the ground), facing <paramref name="f"/>: covered on the road
    /// (<paramref name="cover"/> 1), or (at his stand, 0) the tilt rolled to the front and the load plain to see — and between, the
    /// tilt part drawn back over the load from the front, its rolled edge going with it (A457); <paramref name="resting"/> puts the
    /// pole down on the ground; <paramref name="step"/> turns the wheels.
    /// </summary>
    private void DrawTheWagon(Vector2 feet, float f, float cover, bool resting, float step)
    {
        bool covered = cover >= 1f;
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Color ink = AtNight(BeastInk with { A = 0.8f });
        float rear = 0.17f * u, front = 0.14f * u;
        Vector2 rw = feet + new Vector2(-0.30f * u * f, -rear), fw = feet + new Vector2(0.30f * u * f, -front);
        float bedBottom = feet.Y - (0.30f * u), bedTop = bedBottom - (0.17f * u);
        float back = feet.X - (0.50f * u * f), fore = feet.X + (0.48f * u * f);

        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, u * 0.01f), 0.62f * u, 0.05f * u, 16), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.24f)));

        // The far wheels peeping under the bed, then the bed, its planks and its shade.
        DrawWheel(rw + new Vector2(0.05f * u * f, -0.03f * u), rear, dim: true, step);
        DrawWheel(fw + new Vector2(0.05f * u * f, -0.03f * u), front, dim: true, step);
        var bed = new[] { new Vector2(back, bedTop), new Vector2(fore, bedTop), new Vector2(fore - (0.04f * u * f), bedBottom), new Vector2(back + (0.03f * u * f), bedBottom) };
        DrawColoredPolygon(bed, AtNight(WagonWood));
        DrawColoredPolygon(new[] { bed[3], bed[2], bed[2] + new Vector2(0f, -0.05f * u), bed[3] + new Vector2(0f, -0.05f * u) }, AtNight(WagonDark with { A = 0.55f }));
        for (int k = 1; k < 3; k++)
        {
            float y = Mathf.Lerp(bedTop, bedBottom, k / 3f);
            DrawLine(new Vector2(back + (0.02f * u * f), y), new Vector2(fore - (0.03f * u * f), y), ink with { A = 0.35f }, line * 0.7f, true);
        }

        DrawPolyline(bed.Append(bed[0]).ToArray(), ink, line, true);

        // The pole, down on the ground while he stands. While he drives it runs up to the yoke wherever the team is mid-turn, so
        // the turnout draws it (A452).
        if (resting)
        {
            DrawLine(new Vector2(fore, bedBottom + (0.03f * u)), feet + new Vector2(0.80f * u * f, -0.02f * u), AtNight(WagonDark), line * 1.6f, true);
        }

        if (covered)
        {
            // The tilt: a linen hood on hoops, a shade on its far half, a stripe along its foot in the neighbour's red. The arch's
            // ends sit on the bed, so it closes on itself: A422's two extra base corners repeated them, and a polygon with a point
            // twice fails Godot's triangulation on some frames (A433, found in the windowed look).
            var hood = new Vector2[17];
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.Pi * i / 16f;
                hood[i] = new Vector2(Mathf.Lerp(back - (0.02f * u * f), fore + (0.02f * u * f), i / 16f), bedTop - (Mathf.Sin(a) * 0.34f * u));
            }

            DrawColoredPolygon(hood, AtNight(WagonTilt));
            DrawColoredPolygon(Ellipse(new Vector2(Mathf.Lerp(back, fore, 0.62f), bedTop - (0.10f * u)), 0.30f * u, 0.09f * u, 14), AtNight(WagonTiltShade with { A = 0.6f }));
            DrawColoredPolygon(new[] { new Vector2(back - (0.02f * u * f), bedTop), new Vector2(fore + (0.02f * u * f), bedTop), new Vector2(fore + (0.02f * u * f), bedTop - (0.05f * u)), new Vector2(back - (0.02f * u * f), bedTop - (0.05f * u)) }, AtNight(WagonStripe));
            foreach (float s in new[] { 0.25f, 0.5f, 0.75f })
            {
                float x = Mathf.Lerp(back, fore, s);
                float top = bedTop - (Mathf.Sin(Mathf.Pi * s) * 0.34f * u);
                DrawLine(new Vector2(x, bedTop - (0.05f * u)), new Vector2(x, top), ink with { A = 0.35f }, line * 0.7f, true);
            }

            DrawPolyline(hood.Append(hood[0]).ToArray(), ink, line, true);
        }
        else
        {
            // The load, heaped and plain to see: hay at the back, two casks, folded hides, a sack.
            Vector2 c = new(Mathf.Lerp(back, fore, 0.5f), bedTop);
            Vector2[] hay = Ellipse(c + new Vector2(-0.20f * u * f, -0.04f * u), 0.20f * u, 0.13f * u, 14).Where(p => p.Y <= bedTop + 1f).ToArray();
            DrawColoredPolygon(hay.Length > 2 ? hay : Ellipse(c, 0.2f * u, 0.1f * u, 12), AtNight(WagonHay));
            for (int k = 0; k < 4; k++)
            {
                Vector2 p = c + new Vector2((-0.34f + (k * 0.07f)) * u * f, -0.05f * u);
                DrawLine(p, p + new Vector2(0.04f * u * f, -0.06f * u), AtNight(WagonHayDark), line * 0.8f, true);
            }

            foreach (float dx in new[] { 0.06f, 0.20f })
            {
                Vector2 k = c + new Vector2(dx * u * f, -0.08f * u);
                Vector2[] cask = Ellipse(k, 0.065f * u, 0.085f * u, 12);
                DrawColoredPolygon(cask, AtNight(WagonCask));
                DrawLine(k + new Vector2(-0.065f * u, -0.03f * u), k + new Vector2(0.065f * u, -0.03f * u), AtNight(WagonIron), line * 0.8f, true);
                DrawLine(k + new Vector2(-0.065f * u, 0.03f * u), k + new Vector2(0.065f * u, 0.03f * u), AtNight(WagonIron), line * 0.8f, true);
                DrawPolyline(cask.Append(cask[0]).ToArray(), ink, line, true);
            }

            DrawColoredPolygon(new[] { c + new Vector2(0.28f * u * f, 0f), c + new Vector2(0.42f * u * f, 0f), c + new Vector2(0.40f * u * f, -0.07f * u), c + new Vector2(0.29f * u * f, -0.08f * u) }, AtNight(WagonHide));
            DrawColoredPolygon(Ellipse(c + new Vector2(-0.02f * u * f, -0.04f * u), 0.06f * u, 0.05f * u, 10), AtNight(WagonSack));
            if (cover > 0f)
            {
                DrawThePartTilt(back, fore, bedTop, f, cover, ink, line);
            }
            else
            {
                // The tilt rolled up at the front, its hoops bare over the load.
                foreach (float s in new[] { 0.3f, 0.55f })
                {
                    var hoop = new List<Vector2>();
                    for (int i = 0; i <= 10; i++)
                    {
                        float a = Mathf.Pi * i / 10f;
                        hoop.Add(new Vector2(Mathf.Lerp(back, fore, s) + (Mathf.Cos(a) * 0.03f * u), bedTop - (Mathf.Sin(a) * 0.34f * u)));
                    }

                    DrawPolyline(hoop.ToArray(), AtNight(WagonDark), line, true);
                }

                Vector2 roll = new(Mathf.Lerp(back, fore, 0.86f), bedTop - (0.30f * u));
                Vector2[] rolled = Ellipse(roll, 0.08f * u, 0.06f * u, 12);
                DrawColoredPolygon(rolled, AtNight(WagonTilt));
                DrawColoredPolygon(Ellipse(roll + new Vector2(0f, 0.04f * u), 0.08f * u, 0.02f * u, 10), AtNight(WagonStripe));
                DrawPolyline(rolled.Append(rolled[0]).ToArray(), ink, line, true);
            }
        }

        DrawWheel(rw, rear, dim: false, step);
        DrawWheel(fw, front, dim: false, step);
    }

    /// <summary>
    /// The tilt part drawn back over the load (A457): from <paramref name="cover"/> nought to one its rolled edge goes from where it
    /// sits rolled up at the front (0.86 of the bed) back to the tail, the linen behind it on the same arch, stripe and hoops as the
    /// covered hood's, so the last frame of it is the hood. The bare hoops (still standing behind the edge) are drawn first.
    /// </summary>
    private void DrawThePartTilt(float back, float fore, float bedTop, float f, float cover, Color ink, float line)
    {
        float u = _pixelsPerTile;
        float s0 = Mathf.Lerp(0.86f, 0f, cover), s1 = Mathf.Lerp(0.86f, 1f, Mathf.Min(1f, cover * 6f));
        foreach (float s in new[] { 0.3f, 0.55f })
        {
            if (s < s0)
            {
                var hoop = new Vector2[11];
                for (int i = 0; i <= 10; i++)
                {
                    float a = Mathf.Pi * i / 10f;
                    hoop[i] = new Vector2(Mathf.Lerp(back, fore, s) + (Mathf.Cos(a) * 0.03f * u), bedTop - (Mathf.Sin(a) * 0.34f * u));
                }

                DrawPolyline(hoop, AtNight(WagonDark), line, true);
            }
        }

        float X(float s) => Mathf.Lerp(back - (0.02f * u * f), fore + (0.02f * u * f), s);
        float Rise(float s) => Mathf.Sin(Mathf.Pi * s) * 0.34f * u;
        var hood = new List<Vector2>();
        for (int i = 0; i <= 12; i++)
        {
            float s = Mathf.Lerp(s0, s1, i / 12f);
            hood.Add(new Vector2(X(s), bedTop - Rise(s)));
        }

        // The foot of the linen along the bed, where the arch's ends stand off it (a point twice breaks the triangulation, A433).
        if (Rise(s1) > 0.5f)
        {
            hood.Add(new Vector2(X(s1), bedTop));
        }

        if (Rise(s0) > 0.5f)
        {
            hood.Add(new Vector2(X(s0), bedTop));
        }

        Vector2[] linen = hood.ToArray();
        DrawColoredPolygon(linen, AtNight(WagonTilt));
        DrawColoredPolygon(new[] { new Vector2(X(s0), bedTop), new Vector2(X(s1), bedTop), new Vector2(X(s1), bedTop - (0.05f * u)), new Vector2(X(s0), bedTop - (0.05f * u)) }, AtNight(WagonStripe));
        foreach (float s in new[] { 0.25f, 0.5f, 0.75f })
        {
            if (s > s0 && s < s1)
            {
                DrawLine(new Vector2(Mathf.Lerp(back, fore, s), bedTop - (0.05f * u)), new Vector2(Mathf.Lerp(back, fore, s), bedTop - (Mathf.Sin(Mathf.Pi * s) * 0.34f * u)), ink with { A = 0.35f }, line * 0.7f, true);
            }
        }

        DrawPolyline(linen.Append(linen[0]).ToArray(), ink, line, true);

        // Its rolled edge, the roll shrinking as it unrolls: where K2 has it at nought, nothing left at one.
        float left = 1f - cover;
        Vector2 roll = new(Mathf.Lerp(back, fore, s0), bedTop - Mathf.Lerp(0.30f * u, Rise(s0), cover));
        Vector2[] rolled = Ellipse(roll, 0.08f * u * left, 0.06f * u * Mathf.Max(left, 0.5f), 12);
        if (left > 0.05f)
        {
            DrawColoredPolygon(rolled, AtNight(WagonTilt));
            DrawColoredPolygon(Ellipse(roll + new Vector2(0f, 0.04f * u * left), 0.08f * u * left, 0.02f * u * left, 10), AtNight(WagonStripe));
            DrawPolyline(rolled.Append(rolled[0]).ToArray(), ink, line, true);
        }
    }

    /// <summary>A spoked wheel, iron-tyred; the far pair paler. <paramref name="step"/> turns its spokes as the wagon rolls.</summary>
    private void DrawWheel(Vector2 at, float r, bool dim, float step)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Color rim = AtNight(dim ? WagonIron.Lightened(0.25f) : WagonIron), spoke = AtNight(dim ? WagonWood.Darkened(0.1f) : WagonDark);
        DrawArc(at, r, 0f, Mathf.Tau, 24, rim, line * 1.8f, true);
        DrawArc(at, r * 0.86f, 0f, Mathf.Tau, 24, AtNight(WagonWood), line * 1.2f, true);
        for (int k = 0; k < 6; k++)
        {
            float a = (Mathf.Tau * k / 6f) + (step * 0.8f);
            DrawLine(at, at + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.84f), spoke, line * 0.9f, true);
        }

        DrawCircle(at, r * 0.16f, rim);
    }

    /// <summary>
    /// Tobin: a merchant's figure from the people's painter, walking at the team's head or standing at the tail — stepping,
    /// lifted and leaned as any villager is (A452, Joe's note 4: <i>"Tobin's feet don't move"</i>; until then he was the first
    /// pose, slid along the road).
    /// </summary>
    private void DrawTobin(TobinsPose pose)
    {
        (FigureKey key, PersonMotion motion) = TobinsFigureNow(pose, PersonPixels >= PosesFromPixels);
        ulong frame = Engine.GetProcessFrames(); // the clock every kept figure is dated by: on another he looks long unseen (D1402)
        if (CachedPerson(key, frame, true) is not { } held)
        {
            return;
        }

        held.DrawnAt(frame);
        KeepTheOtherPoses(key, frame);
        PaintedFigure fig = held.Figure;
        float scale = PersonPixels / PersonPainter.BakeHeight, tall = fig.FeetY / PersonPainter.FeetFromTop * scale;
        Vector2 feet = pose.Tobin;
        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, _pixelsPerTile * 0.01f), PersonPixels * 0.18f, PersonPixels * 0.04f, 12), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f)));
        DrawSetTransform(feet + (new Vector2(motion.Dx, motion.Dy) * tall), Mathf.DegToRad(motion.Turn), new Vector2(1f, motion.Squash));
        DrawTextureRect(held.Texture, new Rect2(-(new Vector2(fig.FeetX, fig.FeetY) * scale), new Vector2(fig.Width, fig.Height) * scale), tile: false, modulate: PersonTint(1f));
        DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>
    /// Draws <paramref name="draw"/> (which paints about the origin) about <paramref name="at"/>, squeezed across to
    /// <paramref name="wide"/> of its width (A452): a wagon or an ox mid-turn, foreshortened toward end-on. Square on it is 1. Turned
    /// <paramref name="tilt"/> after the squeeze, so it is squeezed along its own length (D1354).
    /// </summary>
    private void Squeezed(Vector2 at, float wide, System.Action draw, float tilt = 0f)
    {
        DrawSetTransform(at, tilt, new Vector2(Mathf.Abs(wide), 1f));
        draw();
        DrawSetTransformMatrix(Transform2D.Identity);
    }
}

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

    /// <summary>The side Tobin faces or is turning to, +1 right or −1 left — kept, so a drive straight up or down the map keeps it.</summary>
    private float _tobinFacing = 1f;

    /// <summary>How far round the turnout is (A452): 0 facing right, π facing left; it follows <see cref="_tobinFacing"/>.</summary>
    private float _tobinTurn;

    /// <summary>Which way the team swings mid-turn: +1 round the front (toward us, down the map), −1 round the back.</summary>
    private float _tobinSwingsBy = 1f;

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
    internal readonly record struct TobinsPose(Vector2 Wagon, float Facing, bool Unhitched, Vector2 Tobin, Vector2 NearOx, Vector2 FarOx, float Swing = 0f);

    /// <summary>
    /// Tobin's turnout posed where <see cref="WhereTheCarterIs"/> has him: hitched while he drives (setting out, coming in, leaving),
    /// unhitched while he stands. The one place the drawing, a click and the probe read it from. Null while he is off the map.
    /// Mid-turn the team swings round the wagon on a flattened circle, ahead of it on either side and in front of it (or behind)
    /// half-way.
    /// </summary>
    internal TobinsPose? PoseTobin(SimWorld world)
    {
        if (world.Carter is not CarterVisit visit || WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return null;
        }

        KeepTobinsVisit(visit, at, h);
        float f = FacingAt(_tobinTurn), s = SwingAt(_tobinTurn, _tobinSwingsBy), u = _pixelsPerTile;
        Vector2 feet = ToScreen(at);
        if (visit is { Arrived: true, Leaving: false })
        {
            return new TobinsPose(feet, f, true, feet + new Vector2(-0.62f * u * f, 0.14f * u), feet + new Vector2(1.55f * u * f, 0.12f * u), feet + new Vector2(1.15f * u * f, -0.20f * u), s);
        }

        Vector2 team = feet + new Vector2(0.95f * u * f, 0.45f * u * s);
        return new TobinsPose(feet, f, false, team + new Vector2(0.62f * u * f, (0.18f + (0.30f * s)) * u), team, team + new Vector2(0.12f * u * f, -0.14f * u), s);
    }

    /// <summary>
    /// Pure: the side he faces after a heading <paramref name="heading"/> — its own side when it leans left or right, the side he
    /// <paramref name="kept"/> when it runs (nearly) straight up or down the map, so a turn there never flips him back and forth.
    /// </summary>
    internal static float TobinFacesAfter(float kept, Vector2 heading) => Mathf.Abs(heading.X) > 0.2f ? Mathf.Sign(heading.X) : kept;

    /// <summary>Pure (A452): the way the turnout faces a turn <paramref name="turn"/> round — exactly ±1 square on, the cosine between.</summary>
    internal static float FacingAt(float turn) => turn <= 0f ? 1f : turn >= Mathf.Pi ? -1f : Mathf.Cos(turn);

    /// <summary>Pure (A452): how far the team has swung toward us (+) or away (−) — nought square on, ±1 half-way round.</summary>
    internal static float SwingAt(float turn, float swingsBy) => turn <= 0f || turn >= Mathf.Pi ? 0f : Mathf.Sin(turn) * swingsBy;

    /// <summary>
    /// Pure (A452): the share of their width the side-on pieces are drawn at, signed by the side — the facing, but never narrower
    /// than <see cref="TobinNarrowest"/>, so the picture changes side narrow (±0.3 to ∓0.3) and never at full width (±1 to ∓1).
    /// </summary>
    internal static float DrawnWidth(float facing) => facing >= 0f ? Mathf.Max(facing, TobinNarrowest) : Mathf.Min(facing, -TobinNarrowest);

    /// <summary>
    /// Pure (A452): the turn after <paramref name="seconds"/> of the people's clock, swinging toward the side
    /// <paramref name="side"/> (0 for right, π for left) at half a turn in <see cref="TobinTurnSeconds"/>.
    /// </summary>
    internal static float TurnedOn(float turn, float side, float seconds) => Mathf.MoveToward(turn, side > 0f ? 0f : Mathf.Pi, Mathf.Pi * seconds / TobinTurnSeconds);

    /// <summary>A new visit — his first frame on the map, a load — starts the turn square on the side he drives and the walk still.</summary>
    private void KeepTobinsVisit(CarterVisit visit, Vector2 at, Vector2 heading)
    {
        if (ReferenceEquals(visit, _tobinVisit))
        {
            return;
        }

        _tobinVisit = visit;
        _tobinFacing = TobinFacesAfter(_tobinFacing, heading);
        _tobinTurn = _tobinFacing > 0f ? 0f : Mathf.Pi;
        _tobinSwingsBy = 1f;
        _tobinWalk = new Walk(at, 0f, Vector2.Zero, StandAfterSeconds);
    }

    /// <summary>A frame of Tobin's turnout (A452) — <see cref="_Process"/>, beside the people's clock: the wagon's roll and the turn.</summary>
    private void StepTobinsTurnout()
    {
        if (_world is not { Carter: CarterVisit visit } world || WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return;
        }

        KeepTobinsVisit(visit, at, h);
        StepTobin(at, h, _peopleFrameSeconds, _peopleFrameSeconds * Math.Clamp(_flowPace, 0.0, PeoplePaceAtMost));
    }

    /// <summary>
    /// One frame of the turnout at <paramref name="at"/> (tile space), heading <paramref name="heading"/>: the walk advanced as a
    /// person's is (<see cref="WalkedOn"/>, <see cref="HeadingOn"/>), and the turn swung toward the side he now faces. A turn
    /// begun on a heading up the map swings the team round the back, otherwise round the front. Also the probe's door.
    /// </summary>
    internal void StepTobin(Vector2 at, Vector2 heading, double frameSeconds, double clockSeconds)
    {
        Vector2 moved = at - _tobinWalk.Tile;
        float walked = WalkedOn(_tobinWalk.Walked, moved.Length(), StepOf(LifeStage.Adult), frameSeconds);
        (Vector2 going, float still) = HeadingOn(_tobinWalk.Heading, _tobinWalk.StillFor, moved, frameSeconds);
        _tobinWalk = new Walk(at, walked, going, still);

        float side = TobinFacesAfter(_tobinFacing, heading);
        if (side != _tobinFacing && (_tobinTurn <= 0f || _tobinTurn >= Mathf.Pi))
        {
            _tobinSwingsBy = heading.Y < 0f ? -1f : 1f;
        }

        _tobinFacing = side;
        _tobinTurn = TurnedOn(_tobinTurn, side, (float)clockSeconds);
    }

    /// <summary>
    /// Tobin's figure this frame (A452): side-on, or mid-turn facing us (the team swinging round the front) or away (round the
    /// back); walking while the wagon rolls, through the same stride as any villager (<see cref="MotionOf"/>, paid for by the
    /// distance the wagon has rolled), standing otherwise. Also the probe's door.
    /// </summary>
    internal (FigureKey Key, PersonMotion Motion) TobinsFigureNow(TobinsPose pose, bool poses)
    {
        FigurePose facing = Mathf.Abs(pose.Facing) < 0.55f ? (pose.Swing >= 0f ? FigurePose.Front : FigurePose.Back) : FigurePose.Side;
        bool walking = !pose.Unhitched && _tobinWalk.Heading != Vector2.Zero;
        var still = new FigureKey(TobinsFigure, LifeStage.Adult, JobKind.Merchant, facing, pose.Facing < 0f, FigureHold.None, walking, false, null, false, false, false);
        PersonMotion motion = MotionOf(still, false, _tobinWalk.Walked, _peopleClock, poses);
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
        (float facingWas, float turnWas, float swingWas, Walk walkWas, double clockWas) = (_tobinFacing, _tobinTurn, _tobinSwingsBy, _tobinWalk, _peopleClock);
        try
        {
            const double frame = 1.0 / 30.0;
            (_tobinFacing, _tobinTurn, _tobinSwingsBy) = (1f, 0f, 1f);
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
                (_tobinFacing, _tobinTurn, _tobinSwingsBy) = (1f, 0f, 1f);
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
                    float s = SwingAt(_tobinTurn, _tobinSwingsBy);
                    swing = Mathf.Abs(s) > Mathf.Abs(swing) ? s : swing;
                    var mid = new TobinsPose(Vector2.Zero, FacingAt(_tobinTurn), false, Vector2.Zero, Vector2.Zero, Vector2.Zero, s);
                    facedUs |= TobinsFigureNow(mid, poses: true).Key.Pose == (swings > 0f ? FigurePose.Front : FigurePose.Back);
                }

                if (frames < 24 || frames > 40 || widestStep > (2f * TobinNarrowest) + 0.05f || swing * swings < 0.9f || !facedUs)
                {
                    faults.Add($"turning to the left heading {heading}: {frames} frames at 60 a second (want 24 to 40), the widest step between frames {widestStep:F2} (want {2f * TobinNarrowest:F2} at most), swung {swing:F2} (want {swings}), faced {(swings > 0f ? "us" : "away")} {facedUs}");
                }
            }
        }
        finally
        {
            (_tobinFacing, _tobinTurn, _tobinSwingsBy, _tobinWalk, _peopleClock) = (facingWas, turnWas, swingWas, walkWas, clockWas);
        }

        return faults;
    }

    /// <summary>Tobin's turnout, C1 on the road and K2 at his stand, with the chevron over him while he waits to be greeted.</summary>
    private void DrawTheCarter()
    {
        SimWorld world = _world!;
        if (PoseTobin(world) is not TobinsPose pose)
        {
            return;
        }

        float f = pose.Facing < 0f ? -1f : 1f, wide = DrawnWidth(pose.Facing), u = _pixelsPerTile;
        if (!pose.Unhitched)
        {
            // ⭐ Paid for by the road rolled (A452), as Tobin's stride is: the oxen step and the wheels turn while the wagon moves.
            float step = 3f * _tobinWalk.Walked;
            void Wagon() => Squeezed(pose.Wagon, wide, () => DrawTheWagon(Vector2.Zero, f, covered: true, resting: false, step));
            void Pole() => DrawLine(pose.Wagon + new Vector2(0.44f * u * wide, -0.27f * u), pose.NearOx + new Vector2(0f, -0.40f * u), AtNight(WagonDark), Mathf.Max(1f, u * 0.025f) * 1.6f, true);
            void FarOx() => Squeezed(pose.FarOx, wide, () => DrawTheOx(Vector2.Zero, f, step + 0.5f, far: true));
            void NearOx() => Squeezed(pose.NearOx, wide, () =>
            {
                DrawTheOx(Vector2.Zero, f, step, far: false);
                DrawTheYoke(Vector2.Zero, f);
            });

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
        else
        {
            Squeezed(pose.Wagon, wide, () => DrawTheWagon(Vector2.Zero, f, covered: false, resting: true, 0f));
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

        if (world.CarterWaiting)
        {
            float r = Mathf.Max(2.5f, _pixelsPerTile * 0.16f);
            float bob = Mathf.Sin((float)_peopleClock * 4f) * r * 0.5f;
            DrawTheChevron(pose.Tobin - new Vector2(0f, PersonPixels + (r * 1.6f) + bob), r, 1f);
        }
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
    /// The wagon side-on about <paramref name="feet"/> (its middle, on the ground), facing <paramref name="f"/>: covered on the road,
    /// or (at his stand) the tilt rolled to the front and the load plain to see; <paramref name="step"/> turns the wheels.
    /// </summary>
    private void DrawTheWagon(Vector2 feet, float f, bool covered, bool resting, float step)
    {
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
            if (resting)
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
        ulong frame = (ulong)Engine.GetFramesDrawn();
        if (CachedPerson(key, frame, true) is not { } held)
        {
            return;
        }

        held.LastSeen = frame;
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
    /// <paramref name="wide"/> of its width (A452): a wagon or an ox mid-turn, foreshortened toward end-on. Square on it is 1.
    /// </summary>
    private void Squeezed(Vector2 at, float wide, System.Action draw)
    {
        DrawSetTransform(at, 0f, new Vector2(Mathf.Abs(wide), 1f));
        draw();
        DrawSetTransformMatrix(Transform2D.Identity);
    }
}

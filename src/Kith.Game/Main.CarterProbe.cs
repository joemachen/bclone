using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ <c>carter:</c> (W11, `caravan.md §6` test 8, D1106) — the wandering carter is drawn on his kept road where the sim has him,
/// waits at his stand with the chip up, is greeted by the chip or a click, and lays out his wares in a window.
/// </summary>
public partial class Main
{
    /// <summary>
    /// The chip hidden with no carter; a carter posed on his road — no chip while he drives, his wagon at the edge he set out from;
    /// a click on him would greet him, far off not; at his stand, the wagon there and the chip asking to greet him; the chip pressed
    /// greets him and opens his wares — three rows, each named, said and priced — and the chip turns to his wares. Taken back.
    /// </summary>
    private string TheCarterDrivesInAndLaysOutHisWares()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        CarterVisit? was = world.Carter;
        world.Carter = null;
        Refresh();
        if (_greetTheCarter.Visible)
        {
            faults.Add("the chip shows with no carter");
        }

        faults.AddRange(ADiagonalDriveIsOneLine());
        faults.AddRange(HisLiveRoadIsSmoothed(world));
        GridPos stand = world.BandCamp.ToTile();
        GridPos edge = world.EdgeNearest(stand) ?? stand;
        var route = new List<GridPos> { edge };
        route.AddRange(world.TravelCost.RouteFrom(edge, stand));
        ulong from = world.Tick;
        var visit = new CarterVisit
        {
            Call = CarterCall.BlueMoon,
            CalledFor = -1,
            InSide = 0,
            Stand = stand,
            OnAt = from,
            Route = route,
            ReachedAt = route.Select((_, i) => from + (ulong)(i * 2)).ToList(),
            Reached = 1,
        };
        for (int row = 0; row < Math.Min(3, world.Config.CarterWares.Count); row++)
        {
            if (world.Config.CarterWares[row].Kind != CarterWareKind.Technique)
            {
                visit.Wares.Add(new CarterWare(row, -1));
            }
        }

        try
        {
            world.Carter = visit;
            Refresh();
            if (_greetTheCarter.Visible)
            {
                faults.Add($"the chip shows while he drives: \"{_greetTheCarter.Text}\"");
            }

            if (_map.WhereTheCarterIs(world) is not (Vector2 at, _) || at.DistanceTo(new Vector2(edge.X, edge.Y)) > 2.01f)
            {
                faults.Add($"setting out he is drawn at {_map.WhereTheCarterIs(world)?.At}, not by the edge {edge}");
            }
            else if (_map.PoseTheCarter(world) is (Vector2 wagon, Vector2 carter))
            {
                if (_map.TobinsBubble(world) is Vector2 early)
                {
                    faults.Add($"the greeting bubble is up at {early} while he drives");
                }

                if (!_map.ClickWouldGreetTheCarter(carter) || !_map.ClickWouldGreetTheCarter(wagon))
                {
                    faults.Add("a click on him or his wagon would not greet him");
                }

                if (_map.ClickWouldGreetTheCarter(wagon + new Vector2(400f, 400f)))
                {
                    faults.Add("a click far from him would greet him");
                }
            }

            // ⭐ The art lane's picture (A433): driving, hitched — the oxen and Tobin ahead of the wagon, the way it faces.
            // End-on (A459) — this road sets out up the map — the team ahead of the wagon toward us or beyond it, Tobin beside them.
            if (_map.PoseTobin(world) is not VillageMap.TobinsPose driving || driving.Unhitched
                || (Math.Abs(driving.Facing) == 1f
                    ? (driving.NearOx.X - driving.Wagon.X) * driving.Facing <= 0f || (driving.Tobin.X - driving.NearOx.X) * driving.Facing <= 0f
                    : driving.Facing != 0f || Math.Abs(driving.Swing) != 1f || (driving.NearOx.Y - driving.Wagon.Y) * driving.Swing <= 0f
                      || driving.Tobin.X <= driving.NearOx.X))
            {
                faults.Add($"driving, his turnout is posed {_map.PoseTobin(world)} (want hitched, the oxen ahead of the wagon and Tobin ahead of them, or end-on beside them)");
            }

            // ⭐ A459 (Joe: "B, front and back"): he faces the side a road leans to, end-on toward us or away on one running nearly
            // straight down or up the map, and a road between the two keeps whichever he had, so it never flickers.
            (float From, Vector2 Heading, float Want, string Says)[] aims =
            {
                (VillageMap.TobinRight, new Vector2(-0.9f, 0.4f), VillageMap.TobinLeft, "side-on, a road leaning left"),
                (VillageMap.TobinLeft, new Vector2(0.6f, -0.8f), VillageMap.TobinRight, "side-on, a road leaning right"),
                (VillageMap.TobinRight, new Vector2(0.05f, 1f), VillageMap.TobinToward, "side-on, a road straight down the map"),
                (VillageMap.TobinLeft, new Vector2(-0.3f, -0.95f), VillageMap.TobinAway, "side-on, a road nearly straight up it"),
                (VillageMap.TobinRight, new Vector2(0.5f, 0.866f), VillageMap.TobinRight, "side-on, a road 30 degrees off straight down"),
                (VillageMap.TobinToward, new Vector2(0.5f, 0.866f), VillageMap.TobinToward, "end-on, a road 30 degrees off straight down"),
                (VillageMap.TobinToward, new Vector2(0.7071f, 0.7071f), VillageMap.TobinRight, "end-on, a road down at 45 degrees"),
                (VillageMap.TobinToward, new Vector2(-0.8f, 0.6f), VillageMap.TobinLeft, "end-on, a road leaning well left"),
                (VillageMap.TobinAway, new Vector2(0.1f, 1f), VillageMap.TobinToward, "end-on away, a road turned back down the map"),
                (VillageMap.TobinToward, Vector2.Zero, VillageMap.TobinToward, "end-on, standing still"),
            };
            foreach ((float aimed, Vector2 heading, float want, string says) in aims)
            {
                if (VillageMap.TobinAimsAfter(aimed, heading) != want)
                {
                    faults.Add($"{says}: he aims {VillageMap.TobinAimsAfter(aimed, heading):F2} (want {want:F2})");
                }
            }

            // ⭐ A452 (Joe's notes 4 and C2): his feet step as the wagon rolls, and a change of side is a short turn, not a flip.
            faults.AddRange(_map.TobinsStrideAndTurnFaults());

            // ⭐ A457 (Joe's pick, the oxen jumping from grazing to yoked): the hitch a day's walk either side of his stand.
            faults.AddRange(VillageMap.TobinsHitchFaults());

            // Drawn up long enough ago that the team is out of the pole (A457: the unhitch takes the day after he draws up) — the
            // probe's world is at its first ticks, so the hitch is posed at a later one.
            const double later = 1000.0;
            visit.ReachedAt = route.Select(_ => 0UL).ToList();
            visit.Reached = route.Count;
            visit.Arrived = true;
            Refresh();
            if (_map.WhereTheCarterIs(world) is not (Vector2 there, _) || there.DistanceTo(new Vector2(stand.X, stand.Y)) > 0.01f)
            {
                faults.Add($"at his stand he is drawn at {_map.WhereTheCarterIs(world)?.At}, not at {stand}");
            }

            // K2 at his stand: the oxen out of the pole and grazing ahead of the wagon, Tobin at its tail — side-on, turned back from
            // end-on as he drew up (A459), a second of frames on.
            _map.SettleTobin(world);
            if (_map.PoseTobin(world, later) is not VillageMap.TobinsPose standing || !standing.Unhitched
                || (standing.NearOx.X - standing.Wagon.X) * standing.Facing <= 0f || (standing.FarOx.X - standing.Wagon.X) * standing.Facing <= 0f
                || (standing.Tobin.X - standing.Wagon.X) * standing.Facing >= 0f)
            {
                faults.Add($"at his stand his turnout is posed {_map.PoseTobin(world, later)} (want unhitched, the oxen ahead, Tobin at the tail)");
            }

            // ⭐ A453 (Joe's note 6): waiting, the greeting bubble over his head, a fixed size, and a click on its top greets him.
            if (_map.TobinsBubble(world) is not Vector2 bubble || _map.PoseTheCarter(world) is not (_, Vector2 him))
            {
                faults.Add("waiting at his stand there is no greeting bubble over him");
            }
            else if (!_map.ClickWouldGreetTheCarter(bubble - new Vector2(0f, VillageMap.GreetingBubblePixels * 0.45f)) || him.Y - bubble.Y < VillageMap.GreetingBubblePixels * 0.5f)
            {
                faults.Add($"the bubble at {bubble}: a click on its top would not greet him, or it is not over his head ({him})");
            }

            if (!_greetTheCarter.Visible || !_greetTheCarter.Text.EndsWith("greet him", StringComparison.Ordinal))
            {
                faults.Add($"waiting at his stand the chip shows {_greetTheCarter.Visible}, \"{_greetTheCarter.Text}\"");
            }

            // ⭐ D1165 (Joe's Willowdale note 6): the chip brings the camera to him — from a far corner, to where centring on him lands.
            Vector2 cameraWas = _map.CentredOn;
            Vector2 wantCamera = cameraWas;
            if (_map.WhereTheCarterIs(world) is (Vector2 tobinAt, _))
            {
                _map.CentreOn(tobinAt);
                wantCamera = _map.CentredOn;
            }
            else
            {
                faults.Add("waiting at his stand, the map has no place for him to bring the camera to");
            }

            _map.CentreOn(new Vector2(
                wantCamera.X < world.Map.MinX + (world.Map.Width / 2f) ? world.Map.MinX + world.Map.Width : world.Map.MinX,
                wantCamera.Y < world.Map.MinY + (world.Map.Height / 2f) ? world.Map.MinY + world.Map.Height : world.Map.MinY));
            _greetTheCarter.EmitSignal(BaseButton.SignalName.Pressed);
            if (_map.CentredOn.DistanceTo(wantCamera) > 0.01f)
            {
                faults.Add($"the chip pressed, the camera is at {_map.CentredOn} (want on him, {wantCamera})");
            }

            _map.CentreOn(cameraWas);
            if (!visit.Greeted || _carterWindow is not { Panel.Visible: true } w)
            {
                faults.Add($"the chip pressed: greeted {visit.Greeted}, his wares open {_carterWindow?.Panel.Visible}");
            }
            else
            {
                int rows = w.Wares.Count(r => r.Name.GetParent<Control>().Visible);
                if (rows != visit.Wares.Count || w.Wares.Take(rows).Any(r => r.Name.Text.Length == 0 || r.Does.Text.Length == 0 || r.Price.Text.Length == 0))
                {
                    faults.Add($"{rows} of {visit.Wares.Count} wares shown, or one unnamed, unsaid or unpriced");
                }

                // ⭐ His picture at the window's head (A542), and at his longest — three wares, all he can recall — every ware on the screen.
                string[] were = { w.Recalls.Text, w.Foot.Text };
                var rowsWere = w.Wares.Select(r => (r.Name.GetParent<Control>().Visible, r.Name.Text, r.Does.Text, r.Price.Text)).ToList();
                w.Recalls.Text = "\u201cThere were near 120 souls here last time I came through. Fewer now. The trading post was still going up, last I came through. "
                    + "Wrendyl Chandler was the village elder back then … Year 158, was it?\u201d";
                foreach ((Label name, Label does, Label price, _) in w.Wares)
                {
                    name.GetParent<Control>().Visible = true;
                    name.Text = "The secret of standing into winter";
                    does.Text = "He will show the village how to keep cattle: it can build a barn before its town hall, and the pair go to it.";
                    price.Text = "For 20 wool coats, 50 clothing, 10 iron tools, 12 stone tools and 120 leather, from the stores.";
                }

                faults.AddRange(TheVisitorsPictureFaults("his wares' window", VisitorPortrait.Carter, w.Picture, w.Panel, ofTheRoom: 1f));
                (w.Recalls.Text, w.Foot.Text) = (were[0], were[1]);
                for (int i = 0; i < w.Wares.Count; i++)
                {
                    w.Wares[i].Name.GetParent<Control>().Visible = rowsWere[i].Visible;
                    (w.Wares[i].Name.Text, w.Wares[i].Does.Text, w.Wares[i].Price.Text) = (rowsWere[i].Item2, rowsWere[i].Item3, rowsWere[i].Item4);
                }

                if (!w.Foot.Text.StartsWith("The village may take one.", StringComparison.Ordinal))
                {
                    faults.Add($"the foot says \"{w.Foot.Text}\"");
                }

                if (!_greetTheCarter.Text.EndsWith("'s wares", StringComparison.Ordinal))
                {
                    faults.Add($"greeted, the chip says \"{_greetTheCarter.Text}\"");
                }
            }

            // ⭐ A457: half a day before he sets off the hitch is under way — out of the pole still, Tobin between the tail and their heads.
            visit.Greeted = true;
            visit.GreetedAt = (ulong)later + 2UL - (ulong)(world.Config.CarterStaysDays * world.Config.TicksPerDay);
            if (_map.PoseTobin(world, later) is not VillageMap.TobinsPose hitching || !hitching.Unhitched || hitching.Hitch is null
                || (hitching.Tobin.X - hitching.Wagon.X) * hitching.Facing <= 0f)
            {
                faults.Add($"half a day before he sets off his turnout is posed {_map.PoseTobin(world, later)} (want the hitch under way, Tobin past the wagon's middle)");
            }

            // Leaving: yoked again.
            visit.Leaving = true;
            Refresh();
            if (_map.PoseTobin(world) is not VillageMap.TobinsPose leaving || leaving.Unhitched)
            {
                faults.Add($"leaving, his turnout is posed {_map.PoseTobin(world)} (want hitched)");
            }
        }
        finally
        {
            world.Carter = was;
            if (_carterWindow is not null)
            {
                _carterWindow.Panel.Visible = false;
            }

            Refresh();
        }

        return faults.Count == 0
            ? "[widths] carter: ✅ the chip hidden with no carter and while he drives; the oxen put to the pole over the day before he sets off and out of it over the day after he draws up, a walk and a turn, never a jump; a diagonal drive faces its diagonal; his wheels' ground a packed path, faded in over a day; set out at the edge; a click on him or his wagon greets, far off not; driving, the oxen yoked ahead of the wagon and Tobin at their heads, facing the way he drives, end-on toward us or away on a road straight down or up the map (a road between keeping what he had); stepping as the wagon rolls and standing when it stops; a change of side a turn of about half a second, round the front driving down and the back driving up, never a flip at full width; end-on a quarter of that, side-on again at his stand, a U-turn round his side; at his stand, drawn there with the chip up and the greeting bubble over him, a click on it greeting him, the oxen out and grazing and Tobin at the tail; yoked again leaving; the chip greets him and his wares open, his picture at their head, each named, said and priced, and at their longest all on the smallest screen"
            : $"[widths] carter: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// A visitor's picture (A541, A542) is at the head of <paramref name="panel"/>: the painted one asked for, soft when small, the same
    /// size in both windows, beside the words and not over them — and the window, its words laid out, is no taller than
    /// <paramref name="ofTheRoom"/> times the room above the build bar on the smallest screen the game has (1280 × 800): the carter's whole
    /// without a bar, the songs' three longest a short pull past it since no window covers the build bar (A633).
    /// </summary>
    private List<string> TheVisitorsPictureFaults(string where, string at, TextureRect picture, PanelContainer panel, float ofTheRoom)
    {
        var faults = new List<string>();
        if (!picture.IsVisibleInTree() || picture.Texture is not { } face || face.ResourcePath != at)
        {
            return new List<string> { $"{where} shows {picture.Texture?.ResourcePath ?? "no picture"}, not {at}" };
        }

        if (face.GetWidth() != VisitorPortrait.Painted || face.GetHeight() != VisitorPortrait.Painted || face.GetImage() is not { } painted || !painted.HasMipmaps()
            || picture.CustomMinimumSize != new Vector2(VisitorPortrait.High, VisitorPortrait.High))
        {
            faults.Add($"{where}'s picture is {face.GetWidth()}×{face.GetHeight()} shown at {picture.CustomMinimumSize}, or has no small sizes");
        }

        // ⭐ The villagers' portraits' pen-work round their ring (A548), behind the painting.
        if (picture.GetChildren().OfType<TextureRect>().FirstOrDefault(t => t.ShowBehindParent) is not { Texture: not null } pen || pen.Size.X <= picture.CustomMinimumSize.X)
        {
            faults.Add($"{where}'s picture has no pen-work round it");
        }

        WindowFit fit = _fits.First(f => f.Panel == panel);
        if (fit.Below.GetCombinedMinimumSize().X > panel.CustomMinimumSize.X - 30f)
        {
            faults.Add($"{where}'s picture and the words beside it are {fit.Below.GetCombinedMinimumSize().X:F0} wide, more than the window has");
        }

        // A wrapped label's height is for the width it was last laid out at: each is given its own before the window is measured.
        foreach (Node node in fit.Below.FindChildren("*", "Label", true, false))
        {
            if (node is Label { AutowrapMode: not TextServer.AutowrapMode.Off } label)
            {
                label.Size = new Vector2(label.CustomMinimumSize.X, 0f);
            }
        }

        float room = FitTheWindow(fit, new Vector2(1280f, 800f), DrawnScale(PlayerSettings.DefaultUiScalePercent)), wants = fit.Below.GetCombinedMinimumSize().Y;
        FitTheWindow(fit, null, null);
        if (wants > room * ofTheRoom)
        {
            faults.Add($"{where} wants {wants:F0} of the {room:F0} the smallest screen has: something is pushed off it");
        }

        return faults;
    }

    /// <summary>
    /// ⭐ Joe's "staircase" (D1107): a road that steps right, down, right, down — the one field's four-connected route on a
    /// diagonal — drawn as one line. Along its middle the wagon never strays a quarter tile off the diagonal nor turns more than
    /// 10° between frames a quarter tick apart, and faces within 10° of it; tiles the sim reaches in one tick roll by in order, not
    /// in a jump; and ground his wheels have marked is a packed path (D1108), on grass or worn ground alike.
    /// </summary>
    /// <summary>
    /// The road the map draws him along is the smoothed one: posed on a staircase (a straight road smoothed is itself, so it could
    /// not tell — D1107's red-check), every inner point lies within a quarter tile of the diagonal, where the tile centres stray a third.
    /// </summary>
    private List<string> HisLiveRoadIsSmoothed(SimWorld world)
    {
        CarterVisit? was = world.Carter;
        List<GridPos> stairs = Stairs();
        try
        {
            world.Carter = new CarterVisit
            {
                Call = CarterCall.BlueMoon,
                CalledFor = -1,
                InSide = 0,
                Stand = stairs[^1],
                OnAt = world.Tick,
                Route = stairs,
                ReachedAt = stairs.Select((_, i) => world.Tick + (ulong)(i * 2)).ToList(),
                Reached = 1,
            };
            Vector2[] drawn = _map.CartersRoadAsDrawn(world);
            float worst = drawn.Skip(1).Take(drawn.Length - 2).Max(v => OffTheLine(v));
            return worst > 0.25f ? new List<string> { $"his road is drawn {worst:0.00} of a tile off a diagonal — tile centre to tile centre" } : new List<string>();
        }
        finally
        {
            world.Carter = was;
        }
    }

    /// <summary>A road that steps right, down, right, down — the one field's four-connected route on a diagonal, y = x − ½.</summary>
    private static List<GridPos> Stairs()
    {
        var stairs = new List<GridPos>();
        for (int k = 0; k < 24; k++)
        {
            stairs.Add(new GridPos((k + 1) / 2, k / 2));
        }

        return stairs;
    }

    /// <summary>How far a point is from the stairs' diagonal, y = x − ½.</summary>
    private static float OffTheLine(Vector2 v) => Mathf.Abs(v.Y - v.X + 0.5f) / Mathf.Sqrt2;

    private static List<string> ADiagonalDriveIsOneLine()
    {
        var faults = new List<string>();
        List<GridPos> stairs = Stairs();
        static float OffTheDiagonal(Vector2 way) => Mathf.RadToDeg(Mathf.Acos(Mathf.Min(1f, Mathf.Abs(way.Normalized().Dot(new Vector2(1f, 1f).Normalized())))));

        Vector2[] path = VillageMap.SmoothedPath(stairs);
        double[] times = VillageMap.SpreadTheTicks(stairs.Select((_, i) => (ulong)(i * 2)).ToList());
        float worstOff = 0f, worstTurn = 0f, worstFacing = 0f;
        Vector2? was = null;
        for (double now = 8.0; now <= (stairs.Count - 5) * 2.0; now += 0.25)
        {
            (Vector2 at, Vector2 heading) = VillageMap.CarterPoseOn(path, times, now, (int)(now / 2.0) + 1);
            worstOff = Mathf.Max(worstOff, OffTheLine(at));
            worstFacing = Mathf.Max(worstFacing, OffTheDiagonal(heading));
            if (was is Vector2 before)
            {
                worstTurn = Mathf.Max(worstTurn, Mathf.Abs(Mathf.RadToDeg(before.AngleTo(heading))));
            }

            was = heading;
        }

        if (worstOff > 0.25f || worstTurn > 10f || worstFacing > 10f)
        {
            faults.Add($"a diagonal drive strays {worstOff:0.00} of a tile, turns {worstTurn:0}° in a quarter tick and faces {worstFacing:0}° off its diagonal");
        }

        // ⭐ His track is a packed lane of the village's paths from the day his wheels pass (D1108), on grass or worn ground alike.
        if (VillageMap.TrailGradeOf(0, 0, wheeled: true) != 2 || VillageMap.TrailGradeOf(0, 1, wheeled: true) != 2
            || VillageMap.TrailGradeOf(0, 0, wheeled: false) != 0 || VillageMap.TrailGradeOf(0, 1, wheeled: false) != 1)
        {
            faults.Add("ground his wheels marked is not drawn as a packed path");
        }

        // ⭐ And it fades in over a day, not the season's 60 ticks, so it is in before the next day's stretch (D1109).
        if (VillageMap.PathFadeTicksFor(60f, byWheels: true, 4) != 4f || VillageMap.PathFadeTicksFor(60f, byWheels: false, 4) != 60f)
        {
            faults.Add("a stretch of his track fades in over the season's fade, not a day");
        }

        double[] spread = VillageMap.SpreadTheTicks(new List<ulong> { 10, 12, 12, 12, 14 });
        if (!(spread[0] < spread[1] && spread[1] < spread[2] && spread[2] < spread[3] && spread[3] == 12.0 && spread[4] == 14.0))
        {
            faults.Add($"three tiles reached in one tick are spread as {string.Join(", ", spread.Select(t => t.ToString("0.00")))}");
        }

        return faults;
    }
}

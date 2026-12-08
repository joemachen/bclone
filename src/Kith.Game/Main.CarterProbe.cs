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
                if (!_map.ClickWouldGreetTheCarter(carter) || !_map.ClickWouldGreetTheCarter(wagon))
                {
                    faults.Add("a click on him or his wagon would not greet him");
                }

                if (_map.ClickWouldGreetTheCarter(wagon + new Vector2(400f, 400f)))
                {
                    faults.Add("a click far from him would greet him");
                }
            }

            visit.Reached = route.Count;
            visit.Arrived = true;
            Refresh();
            if (_map.WhereTheCarterIs(world) is not (Vector2 there, _) || there.DistanceTo(new Vector2(stand.X, stand.Y)) > 0.01f)
            {
                faults.Add($"at his stand he is drawn at {_map.WhereTheCarterIs(world)?.At}, not at {stand}");
            }

            if (!_greetTheCarter.Visible || !_greetTheCarter.Text.EndsWith("greet him", StringComparison.Ordinal))
            {
                faults.Add($"waiting at his stand the chip shows {_greetTheCarter.Visible}, \"{_greetTheCarter.Text}\"");
            }

            _greetTheCarter.EmitSignal(BaseButton.SignalName.Pressed);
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

                if (!w.Foot.Text.StartsWith("The village may take one.", StringComparison.Ordinal))
                {
                    faults.Add($"the foot says \"{w.Foot.Text}\"");
                }

                if (!_greetTheCarter.Text.EndsWith("'s wares", StringComparison.Ordinal))
                {
                    faults.Add($"greeted, the chip says \"{_greetTheCarter.Text}\"");
                }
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
            ? "[widths] carter: ✅ the chip hidden with no carter and while he drives; set out at the edge; a click on him or his wagon greets, far off not; at his stand, drawn there with the chip up; the chip greets him and his wares open, each named, said and priced"
            : $"[widths] carter: ⛔ {string.Join("; ", faults)}";
    }
}

using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ <c>nomads:</c> (D1101, `nomads.md §4.3b`) — the band the sim walks in is drawn where the sim has it, waits at the camp, and is
/// greeted by the chip or a click; D573's timed walk never replays it.
/// </summary>
public partial class Main
{
    /// <summary>
    /// The chip hidden with no band coming; a band posed on the road — the chip says so, every one of them is drawn, with the ids
    /// they will settle with, at the edge they set out from; the pure walk — the leader ahead, the rest filing behind, then each in
    /// their own place in the camp's row; a click on one would greet them, a click far off would not; the chip greets them and goes;
    /// and a band the sim walked in is no arrival for the timed walk. The pose is taken back.
    /// </summary>
    private string TheBandWalksInAndWaits()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        BandOnTheRoad? was = world.BandComing;
        world.BandComing = null;
        Refresh();
        if (_welcomeTheBand.Visible)
        {
            faults.Add("the chip shows with no band coming");
        }

        GridPos camp = world.BandCamp.ToTile();
        GridPos edge = world.EdgeNearest(camp) ?? camp;
        var family = new NomadFamily { Surname = "Probe" };
        foreach ((string name, bool adult) in new[] { ("Ada", true), ("Brin", true), ("Cole", false) })
        {
            family.People.Add(new NomadPerson { Name = name, AgeYears = adult ? 30 : 6, Adult = adult, LifespanYears = 60, Rhythm = 0, TradeSkillId = 0 });
        }

        var band = new NomadBand();
        band.Families.Add(family);
        int nextId = 1 + world.Villagers.Select(v => v.Id).DefaultIfEmpty(0).Max();
        try
        {
            ulong knocked = world.Tick == 0UL ? 0UL : world.Tick - 1UL;
            world.BandComing = new BandOnTheRoad { Band = band, KnockedAt = knocked, InAt = knocked + 40UL, Edge = edge, Camp = camp };
            Refresh();
            if (!_welcomeTheBand.Visible || !_welcomeTheBand.Text.Contains("on the road", StringComparison.Ordinal))
            {
                faults.Add($"with a band on the road the chip shows {_welcomeTheBand.Visible}, \"{_welcomeTheBand.Text}\"");
            }

            List<(int Id, Vector2 Tile, Vector2 Screen)> drawn = _map.PoseTheBand(world);
            if (drawn.Count != 3 || drawn.Select(d => d.Id).Min() != nextId || drawn.Select(d => d.Id).Max() != nextId + 2)
            {
                faults.Add($"{drawn.Count} of 3 drawn, ids {string.Join(", ", drawn.Select(d => d.Id))} (want {nextId} to {nextId + 2})");
            }
            else if (drawn.Any(d => d.Tile.DistanceTo(new Vector2(edge.X, edge.Y)) > 1.5f))
            {
                faults.Add($"at the knock they stand at {string.Join(", ", drawn.Select(d => d.Tile))}, not the edge {edge}");
            }
            else
            {
                if (!_map.ClickWouldGreet(drawn[0].Screen))
                {
                    faults.Add("a click on one of them would not greet them");
                }

                if (_map.ClickWouldGreet(drawn[0].Screen + new Vector2(400f, 400f)))
                {
                    faults.Add("a click far from them would greet them");
                }

                if (_map.TheBandsBubble(world) is Vector2 early)
                {
                    faults.Add($"the greeting bubble is up at {early} while they are still on the road");
                }
            }

            // ⭐ A453 (Joe's note 6): waiting at the camp, one greeting bubble over the row, a fixed size, and a click on it greets.
            ulong inAt = world.Tick == 0UL ? 0UL : world.Tick - 1UL;
            world.BandComing = new BandOnTheRoad { Band = band, KnockedAt = inAt >= 40UL ? inAt - 40UL : 0UL, InAt = inAt, Edge = edge, Camp = camp };
            List<(int Id, Vector2 Tile, Vector2 Screen)> inCamp = _map.PoseTheBand(world);
            if (!world.BandWaiting || _map.TheBandsBubble(world) is not Vector2 bubble)
            {
                faults.Add($"waiting at the camp ({world.BandWaiting}) there is no greeting bubble over them");
            }
            else
            {
                Vector2 top = bubble - new Vector2(0f, VillageMap.GreetingBubblePixels * 0.45f);
                float above = inCamp.Min(d => d.Screen.Y) - bubble.Y;
                if (!_map.ClickWouldGreet(top) || above < VillageMap.GreetingBubblePixels * 0.5f || Mathf.Abs(bubble.X - inCamp.Average(d => d.Screen.X)) > VillageMap.GreetingBubblePixels)
                {
                    faults.Add($"the bubble at {bubble}: a click on its top greets {_map.ClickWouldGreet(top)}; {above:F0} px over the row (want over their heads, over its middle)");
                }
            }

            world.BandComing = new BandOnTheRoad { Band = band, KnockedAt = knocked, InAt = knocked + 40UL, Edge = edge, Camp = camp };
            _map.PoseTheBand(world);

            // The walk itself, pure: a straight road of ten tiles, three of them.
            var path = Enumerable.Range(0, 11).Select(x => new Vector2(x, 0f)).ToArray();
            float[] lengths = VillageMap.CumulativeLengths(path);
            Vector2[] half = Enumerable.Range(0, 3).Select(i => VillageMap.BandMemberAt(path, lengths, 0.5f, i, 3)).ToArray();
            if (!(half[0].X > half[1].X && half[1].X > half[2].X) || Mathf.Abs(half[0].X - 5f) > 0.01f)
            {
                faults.Add($"half way the band stands at {string.Join(", ", half)} (want the leader at 5, the rest behind)");
            }

            Vector2[] waiting = Enumerable.Range(0, 3).Select(i => VillageMap.BandMemberAt(path, lengths, 50f, i, 3)).ToArray();
            Vector2[] places = Enumerable.Range(0, 3).Select(i => VillageMap.BandPlaceAtCamp(path[^1], i, 3)).ToArray();
            if (Enumerable.Range(0, 3).Any(i => waiting[i].DistanceTo(places[i]) > 0.01f) || places.Distinct().Count() != 3)
            {
                faults.Add($"in, they stand at {string.Join(", ", waiting)} (want their own places {string.Join(", ", places)})");
            }

            // ⭐ D1165 (Joe's Willowdale note 6): the chip brings the camera to them — from a far corner, to where centring on them lands.
            Vector2 cameraWas = _map.CentredOn;
            Vector2 wantCamera = cameraWas;
            if (_map.WhereTheBandIs(world) is Vector2 bandAt)
            {
                _map.CentreOn(bandAt);
                wantCamera = _map.CentredOn;
            }
            else
            {
                faults.Add("a band coming, the map has no place for them to bring the camera to");
            }

            _map.CentreOn(new Vector2(
                wantCamera.X < world.Map.MinX + (world.Map.Width / 2f) ? world.Map.MinX + world.Map.Width : world.Map.MinX,
                wantCamera.Y < world.Map.MinY + (world.Map.Height / 2f) ? world.Map.MinY + world.Map.Height : world.Map.MinY));
            _welcomeTheBand.EmitSignal(BaseButton.SignalName.Pressed);
            if (_map.CentredOn.DistanceTo(wantCamera) > 0.01f)
            {
                faults.Add($"the chip pressed, the camera is at {_map.CentredOn} (want on them, {wantCamera})");
            }

            _map.CentreOn(cameraWas);
            if (world.BandComing?.Welcomed != true || _welcomeTheBand.Visible)
            {
                faults.Add($"the chip pressed: greeted {world.BandComing?.Welcomed}, the chip still shown {_welcomeTheBand.Visible}");
            }

            // ⭐ The timed walk never replays a band the sim walked (D1101).
            var walkedIn = new Villager { Id = 900_001, Name = "W", LifespanYears = 60, Carried = new Stockpile(world.GoodsCatalog.Count), ArrivedAtTick = 5UL, WalkedIn = true };
            var kin = new Villager { Id = 900_002, Name = "K", LifespanYears = 60, Carried = new Stockpile(world.GoodsCatalog.Count), ArrivedAtTick = 5UL };
            List<int> arrivals = VillageMap.ArrivalsSince(new[] { walkedIn, kin }, 5UL, 6UL);
            if (arrivals.Count != 1 || arrivals[0] != kin.Id)
            {
                faults.Add($"the timed walk would replay {string.Join(", ", arrivals)} (want only the kin, {kin.Id})");
            }
        }
        finally
        {
            world.BandComing = was;
            _map.PoseTheBand(world);
            Refresh();
        }

        return faults.Count == 0
            ? "[widths] nomads: ✅ the chip hidden with no band, on the road with one; all three drawn at the edge with the ids they settle with; half way the leader ahead and the rest behind, in at their own places; a click on one greets, far off not; no greeting bubble on the road, one over the row waiting at the camp, and a click on it greets; the chip greets and goes; the timed walk skips them"
            : $"[widths] nomads: ⛔ {string.Join("; ", faults)}";
    }
}

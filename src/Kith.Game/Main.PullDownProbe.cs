using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>⭐ Probe <c>pull down:</c> (`pull-down-word.md §4`, D1240) — the word before a farm's ground is lost.</summary>
public partial class Main
{
    /// <summary>
    /// ⭐ A bare farm is marked to come down unasked (Joe's call 2); a farm with a ploughed field asks first, in the box, with the
    /// sim's sentence, and marks nothing; <i>Keep it</i> marks nothing and leaves Demolish in hand; <i>Pull it down</i> marks it.
    /// </summary>
    /// <remarks>
    /// On a copy read back from a save (the bridge probe's way, D1197), the farm posed into it: the map is handed the copy while
    /// it is clicked, so every site marked is the copy's and the running village is given back untouched.
    /// </remarks>
    private string ThePullDownAsksFirst()
    {
        SimWorld world = _loop.World;
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        SimWorld copy = Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config, null).World;

        GridPos? where = null;
        GridPos centre = copy.Map.FoundingSite;
        for (int r = 4; r < 30 && where is null; r++)
        {
            foreach ((int dx, int dy) in new[] { (r, 0), (-r, 0), (0, r), (0, -r), (r, r), (-r, -r), (r, -r), (-r, r) })
            {
                var tile = new GridPos(centre.X + dx, centre.Y + dy);
                if (copy.Map.Contains(tile) && !copy.HasSomethingToHarvest(tile) && copy.CanBuildAt(BuildingKind.Farmhouse, tile).Allowed)
                {
                    where = tile;
                    break;
                }
            }
        }

        if (where is not GridPos at)
        {
            return "[widths] pull down: ⛔ nowhere near the founding to pose a farm";
        }

        var farm = new Workplace
        {
            Store = new Stockpile(copy.GoodsCatalog.Count),
            Id = 990_004,
            Kind = JobKind.Farmer,
            Name = "the probe's farm",
            Position = copy.AnchorOn(BuildingKind.Farmhouse, at),
            Capacity = 2,
        };
        copy.Workplaces.Add(farm);
        var faults = new List<string>();
        string said = string.Empty;
        try
        {
            _map.Present(copy, 0.0, 0, null, _detail);

            // Bare: marked at once, nothing asked (call 2).
            _map.DemolishClickedOn(farm.Position);
            if (_map.APullDownIsAsked || copy.DemolitionSiteAt(at) is null)
            {
                faults.Add($"a bare farm: asked {_map.APullDownIsAsked}, a site {(copy.DemolitionSiteAt(at) is null ? "none" : "marked")}");
            }

            copy.CancelDemolition(at);

            // Ploughed: asked first, in the box, with the sim's own sentence — and nothing marked.
            int painted = 0;
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    var tile = new GridPos(at.X + dx, at.Y + dy);
                    if (copy.Map.Contains(tile) && copy.Map.TerrainAt(tile) == Terrain.Grass && copy.PaintWorkGround(farm, tile).Allowed)
                    {
                        painted++;
                    }
                }
            }

            string? lost = copy.WhatPullingDownLoses(at);
            if (painted == 0 || lost is null)
            {
                faults.Add($"{painted} tiles painted, and the sim says {(lost is null ? "nothing is lost" : lost)}");
            }

            _map.DemolishClickedOn(farm.Position);
            said = _moveBody.Text;
            if (!_map.APullDownIsAsked || !TheMoveQuestionShows || copy.DemolitionSiteAt(at) is not null
                || _moveTitle.Text != "Pull down The probe's farm?" || said != lost || _moveYes.Text != "Pull it down" || _moveNo.Text != "Keep it")
            {
                faults.Add($"a ploughed farm: asked {_map.APullDownIsAsked}, the box {(TheMoveQuestionShows ? "up" : "down")}, "
                    + $"a site {(copy.DemolitionSiteAt(at) is null ? "none" : "marked")}, \"{_moveTitle.Text}\" \"{said}\" [{_moveYes.Text}|{_moveNo.Text}]");
            }

            // Keep it: nothing marked, the box gone, Demolish still in hand.
            _map.DeclineTheQuestion();
            if (_map.APullDownIsAsked || TheMoveQuestionShows || copy.DemolitionSiteAt(at) is not null || !_map.DemolishIsInHand)
            {
                faults.Add($"Keep it: asked {_map.APullDownIsAsked}, a site {(copy.DemolitionSiteAt(at) is null ? "none" : "marked")}, Demolish in hand {_map.DemolishIsInHand}");
            }

            // Pull it down: marked.
            _map.DemolishClickedOn(farm.Position);
            _map.ConfirmTheQuestion();
            if (_map.APullDownIsAsked || TheMoveQuestionShows || copy.DemolitionSiteAt(at) is null)
            {
                faults.Add($"Pull it down: asked {_map.APullDownIsAsked}, a site {(copy.DemolitionSiteAt(at) is null ? "none" : "marked")}");
            }
        }
        finally
        {
            _map.PutTheToolDown();
            _map.Present(world, 0.0, 0, null, _detail);
            RefreshCards(world);
        }

        return faults.Count == 0
            ? $"[widths] pull down: ✅ a bare farm is marked unasked; a ploughed one asks \"{said}\" and marks nothing; Keep it marks nothing and keeps Demolish in hand; Pull it down marks it"
            : $"[widths] pull down: ⛔ {string.Join("; ", faults)}";
    }
}

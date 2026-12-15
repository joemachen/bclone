using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ The probe's <c>paving:</c> line (A391, <c>paving-art.md §5</c>) — the painted roads' half; W9's own <c>paving brush:</c> is
    /// the brush's. Printed with the people's lines. A gravel tile, a cobbled one beside it and a stake beside that are posed on the
    /// probe's valley and taken up again: the field holds each in its own channel, the laid tiles aged by the wear under them and
    /// the age spread to the bare ground round them; the field is baked when a generation moves and not otherwise, and a change
    /// fades in; a stretch's heap is its stone less the laid tiles' share; the shader declares what the map sets.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): what the layer shows is the uniforms and the texture's bytes, read here.</remarks>
    private string TheRoadsHold()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] paving: ⛔ no world to draw";
        }

        var faults = new List<string>();
        bool wasOn = _watercolour;
        PathWear paths = world.Paths;
        SimConfig config = world.Config;
        GridPos? found = null;
        try
        {
            ShowWatercolour(true);
            if (_watercolourMaterial is not ShaderMaterial material)
            {
                return "[widths] paving: ⛔ no watercolour layer";
            }

            var names = material.Shader.GetShaderUniformList().Select(u => u.AsGodotDictionary()["name"].AsString()).ToHashSet();
            foreach (string uniform in new[] { "pave_on", "pave_map", "pave_map_from", "pave_fade", "pave_heaps", "pave_heap_count",
                "pave_gravel_srgb", "pave_cobble_srgb", "pave_string_srgb", "pave_moss_srgb", "pave_snow", "pave_widen", "pave_road_pen",
                "pave_staked_ground_srgb" })
            {
                if (!names.Contains(uniform))
                {
                    faults.Add($"valley_terrain.gdshader declares no {uniform}");
                }
            }

            // ⭐ A made road reads apart from a worn path (A481, Joe's walk, D1223): wider, its stone not the dirt's colour, its
            // stakes' string not the dirt's tone. ⚠️ A ShaderMaterial keeps a value set on a uniform the shader no longer declares
            // (A463), so the width is read off the layer as well as the declaration above.
            ValleyWatercolourLook look = ValleyWatercolourLook.Current;
            float widen = material.GetShaderParameter("pave_widen").AsSingle();
            if (widen < 0.03f || widen != look.PaveWidenTiles)
            {
                faults.Add($"a laid road is drawn {widen:F3} tiles wider than its path, the look's {look.PaveWidenTiles:F3} (want the look's, at least 0.03)");
            }

            float Warmth(Color c) => c.R - c.B;
            float Tone(Color c) => (0.2126f * c.R) + (0.7152f * c.G) + (0.0722f * c.B);
            if (Warmth(look.PaveGravel) > Warmth(look.PathPacked) / 3f)
            {
                faults.Add($"the gravel is as warm as the dirt it is laid on (red less blue {Warmth(look.PaveGravel):F2} against the dirt's "
                    + $"{Warmth(look.PathPacked):F2}, want a third of it or less)");
            }

            if (Tone(look.PathPacked) - Tone(look.PaveCobbleFar) < 0.23f)
            {
                faults.Add($"far out the cobbles are {Tone(look.PaveCobbleFar):F2} light against the dirt's {Tone(look.PathPacked):F2} "
                    + "(want 0.23 darker or more: the old mauve-grey was 0.21)");
            }

            if (Mathf.Abs(Tone(look.PaveString) - Tone(look.PathPacked)) < 0.25f)
            {
                faults.Add($"a stake's string is {Tone(look.PaveString):F2} light on dirt of {Tone(look.PathPacked):F2} (want 0.25 apart or more)");
            }

            // Three grass tiles in a row, nothing laid or staked on them or round them, no wear: the posed road's place.
            for (int i = 0; i < world.Map.Tiles.Count && found is null; i++)
            {
                GridPos t = paths.PositionOf(i);
                bool clear = true;
                for (int dx = -1; dx <= 3 && clear; dx++)
                {
                    for (int dy = -1; dy <= 1 && clear; dy++)
                    {
                        var n = new GridPos(t.X + dx, t.Y + dy);
                        clear = world.Map.Contains(n) && world.Map.TerrainAt(n) == Terrain.Grass && paths.PavedAt(n) == 0
                            && paths.StakedAt(n) == 0 && paths.At(n) == 0;
                    }
                }

                if (clear)
                {
                    found = t;
                }
            }

            if (found is not GridPos gravel)
            {
                return "[widths] paving: ⛔ no three bare grass tiles to pose a road on";
            }

            var cobble = new GridPos(gravel.X + 1, gravel.Y);
            var stake = new GridPos(gravel.X + 2, gravel.Y);
            var bare = new GridPos(gravel.X - 1, gravel.Y);
            byte[] before = RoadField(paths, config.MapWidth, config.MapHeight, config.PathWornAt);
            HandThePavingOver(1000.0);
            HandThePavingOver(1000.0);
            int bakes = RoadBakes, fades = RoadFades;
            HandThePavingOver(1000.5);
            if (RoadBakes != bakes)
            {
                faults.Add($"nothing changed and the field was baked {RoadBakes - bakes} times more (want 0: a generation, never a frame)");
            }

            paths.Pave(gravel, PathWear.Gravel);
            paths.Pave(cobble, PathWear.Cobble);
            paths.Stake(stake, PathWear.Cobble);
            HandThePavingOver(1001.0);
            byte[] field = _roadsShown ?? System.Array.Empty<byte>();
            if (RoadBakes != bakes + 1 || RoadFades != fades + 1)
            {
                faults.Add($"two tiles laid and one staked: {RoadBakes - bakes} bakes, {RoadFades - fades} fades (want 1, 1)");
            }

            if (Pave(material) != 0f)
            {
                faults.Add($"a road just laid shows {Pave(material):F2} of the new at once (want 0: it fades in)");
            }

            HandThePavingOver(1001.0 + ValleyWatercolourLook.Current.PaveFadeTicks);
            if (Pave(material) != 1f)
            {
                faults.Add($"after the look's {ValleyWatercolourLook.Current.PaveFadeTicks} ticks it shows {Pave(material):F2} of the new (want 1)");
            }

            int At(GridPos t) => (((t.Y - config.MapMinY) * config.MapWidth) + (t.X - config.MapMinX)) * 4;
            string Texel(GridPos t) => field.Length == 0 ? "none" : $"{field[At(t)]},{field[At(t) + 1]},{field[At(t) + 2]},{field[At(t) + 3]}";
            bool Is(GridPos t, int r, int g, int b, int a) =>
                field.Length > 0 && field[At(t)] == r && field[At(t) + 1] == g && field[At(t) + 2] == b && field[At(t) + 3] == a;

            // Unwalked ground under them, so both laid tiles are as aged as a road gets; the bare tile beside takes that age.
            if (!Is(gravel, 255, 0, 0, 255) || !Is(cobble, 0, 255, 0, 255) || !Is(stake, 0, 0, 255, 255) || !Is(bare, 0, 0, 0, 255))
            {
                faults.Add($"the field: gravel {Texel(gravel)}, cobble {Texel(cobble)}, stake {Texel(stake)}, the bare tile before {Texel(bare)} "
                    + "(want 255,0,0,255 · 0,255,0,255 · 0,0,255,255 · 0,0,0,255)");
            }

            int lit = 0;
            for (int i = 0; i < field.Length; i += 4)
            {
                lit += field[i] != before[i] || field[i + 1] != before[i + 1] || field[i + 2] != before[i + 2] ? 1 : 0;
            }

            if (lit != 3)
            {
                faults.Add($"{lit} texels' road or stake changed for three tiles posed");
            }

            // The age: clean at a worn path's wear or more, as aged as it gets at none, between in step.
            int worn = config.PathWornAt;
            if (RoadAge(worn, worn) != 0 || RoadAge(worn * 4, worn) != 0 || RoadAge(0, worn) != 255 || RoadAge(worn / 2, worn) is < 120 or > 135)
            {
                faults.Add($"the age at {worn}, {worn * 4}, 0 and {worn / 2} wear: {RoadAge(worn, worn)}, {RoadAge(worn * 4, worn)}, {RoadAge(0, worn)}, "
                    + $"{RoadAge(worn / 2, worn)} (want 0, 0, 255, about 128)");
            }

            // The heap: a stretch of four tiles, 8 stone delivered, half its work done — two tiles laid, half the stone left.
            var site = new ConstructionSite(new BuildingRecipe(8, new MaterialCost(Goods.Stone, 8)))
            {
                Kind = BuildingKind.GravelRoad,
                Name = "gravel road",
                PavesTiles = new[] { gravel, cobble, stake, bare },
            };
            int empty = RoadHeapLeft(site);
            site.Deliver(Goods.Stone, 8);
            int full = RoadHeapLeft(site);
            for (int i = 0; i < 4; i++)
            {
                site.Work();
            }

            int half = RoadHeapLeft(site);
            for (int i = 0; i < 4; i++)
            {
                site.Work();
            }

            if (empty != 0 || full != 8 || half != 4 || RoadHeapLeft(site) != 0 || !(RoadHeapRadius(2) < RoadHeapRadius(8)) || RoadHeapRadius(400) > 0.4f)
            {
                faults.Add($"the heap: {empty} before any stone, {full} delivered, {half} at half the work, {RoadHeapLeft(site)} laid "
                    + $"(want 0, 8, 4, 0), radius {RoadHeapRadius(2):F2} → {RoadHeapRadius(8):F2} → {RoadHeapRadius(400):F2}");
            }

            // Off the road: beside the cobbled tile the heap lies on bare ground, not on the gravel or the stake.
            Vector2 side = RoadHeapSide(world, cobble);
            if (side == Vector2.Zero || Mathf.Abs(side.Y) < 0.1f)
            {
                faults.Add($"the heap beside the middle of a straight road lies {side} off it (want to one side, across the road)");
            }

            paths.Unstake(stake);
            paths.Unpave(cobble);
            paths.Unpave(gravel);
            paths.HandPavingToTheRoutes();
            HandThePavingOver(2000.0);
            if (_roadsShown is null || !_roadsShown.AsSpan().SequenceEqual(before))
            {
                faults.Add("taken up again, the field is not what it was");
            }
        }
        finally
        {
            // The probe's clock is not the game's: the next draw snaps to the field afresh.
            _roadsMaterial = null;
            ShowWatercolour(wasOn);
        }

        return faults.Count == 0
            ? "[widths] paving: ✅ gravel, cobble and a stake each in their own channel of the road field, the laid tiles aged by the wear "
                + "under them and the bare ground beside them; baked when a generation moves, never a frame, and faded in; a stretch's "
                + "heap its stone less the laid share, to one side of the road; a laid road drawn wider than its path, its stone and "
                + "its stakes' string apart from the dirt; the shader declares the roads' uniforms"
            : $"[widths] paving: ⛔ {string.Join("; ", faults)}";

        static float Pave(ShaderMaterial m) => m.GetShaderParameter("pave_fade").AsSingle();
    }
}

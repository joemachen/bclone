using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>pits painted:</c> line (A556, <c>specs/pits-painted.md</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// Every expectation from the spec, never read back from the code: the quarry's and the mine's floors painted, 512 square, repeating
    /// both ways, with mipmaps, each to its own seam and none to a field; the palisade painted, 1024 × 112, repeating, with mipmaps; round a
    /// claim, every stake's head inside its foot, the strip about a quarter of a tile across, and a whole number of repeats round.
    /// ⚠️ Nothing is drawn headless (D340): the look is the renders'.
    /// </summary>
    internal string ThePitsHold()
    {
        var faults = new List<string>();
        foreach ((Terrain seam, string name) in new[] { (Terrain.Rock, "quarry"), (Terrain.IronDeposit, "mine") })
        {
            if (TheFloorPainting(seam) is not { DiffuseTexture: Texture2D tile } floor || tile.GetWidth() != 512 || tile.GetHeight() != 512
                || floor.TextureRepeat != TextureRepeatEnum.Enabled || tile.GetImage() is not Image { } image || !image.HasMipmaps())
            {
                faults.Add($"the {name}'s floor is missing, not 512 square, does not repeat, or has no mipmaps");
            }
        }

        if (ReferenceEquals(TheFloorPainting(Terrain.Rock), TheFloorPainting(Terrain.IronDeposit)) || TheFloorPainting(Terrain.Field) is not null
            || TheFloorPainting(Terrain.Grass) is not null)
        {
            faults.Add("the quarry and the mine share a floor, or a field or the grass takes one");
        }

        if (ThePalisadePainting() is not { DiffuseTexture: Texture2D strip } painting || strip.GetWidth() != 1024 || strip.GetHeight() != 112
            || painting.TextureRepeat != TextureRepeatEnum.Enabled || strip.GetImage() is not Image { } stakes || !stakes.HasMipmaps())
        {
            faults.Add("the palisade's painting is missing, not 1024 × 112, does not repeat, or has no mipmaps");
        }

        // A claim of five tiles by four, about (2, 1.5).
        var claim = new List<GridPos>();
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 4; y++)
            {
                claim.Add(new GridPos(x, y));
            }
        }

        Vector2 centre = new(2f, 1.5f);
        List<(Vector2[] Points, Vector2[] Uvs, int[] Indices)> strips = PalisadeStrips(PastureFenceLines(claim, null));
        bool inside = strips.Count == 1, across = true;
        if (inside)
        {
            Vector2[] points = strips[0].Points;
            for (int i = 0; i < points.Length; i += 2)
            {
                inside &= points[i].DistanceTo(centre) < points[i + 1].DistanceTo(centre);
                float wide = points[i].DistanceTo(points[i + 1]);
                across &= wide > (PalisadeInside + PalisadeOutside) - 1e-3f && wide < 2f * (PalisadeInside + PalisadeOutside);
            }
        }

        float last = strips.Count == 1 ? strips[0].Uvs[^1].X : 0.5f;
        if (!inside || !across || Mathf.Abs(last - Mathf.Round(last)) > 1e-4f)
        {
            faults.Add("round a claim the stakes' heads are not inside their feet, the strip is not a quarter of a tile across, or it does not close on whole repeats");
        }

        return faults.Count == 0
            ? $"[widths] pits painted: ✅ the quarry's worked stone and the mine's spoil painted on their floors, each to its own seam; the palisade's stakes painted round a claim, heads inside, {PalisadeInside + PalisadeOutside:F2} of a tile across, closing on whole repeats"
            : "[widths] pits painted: ⛔ " + string.Join("; ", faults);
    }
}

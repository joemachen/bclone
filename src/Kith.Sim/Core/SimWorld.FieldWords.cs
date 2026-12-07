using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ WHAT A FIELD TILE IS, IN THE SIM'S OWN WORDS (D1094) — the line <i>What's here</i> reads for ploughed, sown and ripe ground.
/// </summary>
/// <remarks>
/// Joe, 2026-12-06, over a blackened tile in a blight year: <i>"the whats here window should say what's happening with spoiled
/// crops"</i>. It read <i>"Ploughed field, bare. It will be sown in spring."</i> — true of the terrain, and silent about the one thing
/// on the screen: the view's arms knew the terrain and nothing the blight (W8, `fire-and-blight.md §5.1`) or the dry year
/// (`drought.md`) keeps. The sentences moved here, beside the state they read: <see cref="BlightedTiles"/> and
/// <see cref="WitheredTiles"/> (kept until Winter's turn), <see cref="BlightNow"/> and <see cref="DryYearNow"/>, and
/// <see cref="IsWatered"/> — read, never rebuilt (two short lists, asked when the window refreshes).
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// The sentence for a field tile — ploughed, sown or ripe — saying any spoil it bears or faces: blackened by blight, withered
    /// in a dry year, or standing where this year's blight or drought will take it. Null for ground that is not a field.
    /// </summary>
    public string? SayTheField(GridPos tile)
    {
        if (!Map.Contains(tile))
        {
            return null;
        }

        Terrain ground = Map.TerrainAt(tile);
        if (ground is not (Terrain.Field or Terrain.Sown or Terrain.Ripe))
        {
            return null;
        }

        string crop = Crops[Map.CropAt(tile)]?.Name ?? "crop";
        string well = $"within {Config.DroughtWellReachTiles} tiles of a well";
        if (ground == Terrain.Field)
        {
            if (BlightedTiles.Contains(tile))
            {
                return $"Blighted — the {crop} here blackened in the field at the harvest and gave nothing. "
                    + "The frost will clear it, and it will be sown again in spring.";
            }

            if (WitheredTiles.Contains(tile))
            {
                return $"Withered — the {crop} here dried in the field in the dry year and gave nothing. "
                    + $"The frost will clear it, and it will be sown again in spring. A field {well} ripens whole in a dry year.";
            }
        }

        string said = ground switch
        {
            Terrain.Field => "Ploughed field, bare. It will be sown in spring.",
            Terrain.Sown => $"A sown field of {crop}. It will stand ripe in autumn.",
            _ => $"A ripe field of {crop}, ready to reap. Winter will take what is left standing.",
        };

        // Before the ripening, what this year will do to what stands here — the spoil still to come.
        if (Clock.Season is Season.Spring or Season.Summer && ground != Terrain.Ripe)
        {
            if (ground == Terrain.Sown && BlightNow && Map.CropAt(tile) == BlightCrop)
            {
                said += CropRotationKnown()
                    ? $" But blight is in the {crop}: about half of it, where the fields are rested in turn, will blacken at the harvest."
                    : $" But blight is in the {crop}: it will blacken at the harvest.";
            }

            if (DryYearNow && !IsWatered(tile))
            {
                said += $" A dry year, and this ground is not {well} or by the river: what grows here may wither before the harvest.";
            }
        }

        return said;
    }
}

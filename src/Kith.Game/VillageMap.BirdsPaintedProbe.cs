using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>painted birds:</c> line (A639, <c>specs/skies.md §2.5</c>), after <c>painted beasts:</c>: each bird in the air has its sheet,
/// three wing places over their three shadows, none cut at a cell's edge, the wings narrower raised than level; a beat shows them in
/// order; the drake is not the duck. ⚠️ Nothing is drawn headless (D340): how they look is the window's proof.
/// </remarks>
public partial class VillageMap
{
    private string ThePaintedBirdsHold()
    {
        var faults = new List<string>();
        PaintedBird[] birds = { GooseAloft, SongbirdAloft, CrowAloft, DrakeAloft, DuckAloft };
        foreach (PaintedBird bird in birds)
        {
            if ((TheSheetOf(bird) as CanvasTexture)?.DiffuseTexture?.GetImage() is not Image sheet)
            {
                faults.Add($"the {bird.Name} sheet will not load");
                continue;
            }

            if (sheet.GetWidth() != BirdCell * 3 || sheet.GetHeight() != BirdCell * 2)
            {
                faults.Add($"the {bird.Name} sheet is {sheet.GetWidth()}×{sheet.GetHeight()}, not three cells by two of {BirdCell}");
                continue;
            }

            var wide = new int[3];
            for (int cell = 0; cell < 6; cell++)
            {
                var across = new Vector2I(BirdCell, -1);
                bool cut = false, white = true;
                for (int y = 0; y < BirdCell; y++)
                {
                    for (int x = 0; x < BirdCell; x++)
                    {
                        Color c = sheet.GetPixel((cell % 3 * BirdCell) + x, (cell / 3 * BirdCell) + y);
                        if (c.A > 0.5f)
                        {
                            across = new Vector2I(Math.Min(across.X, x), Math.Max(across.Y, x));
                            cut |= x is 0 or BirdCell - 1 || y is 0 or BirdCell - 1;
                            white &= c.R > 0.98f && c.G > 0.98f && c.B > 0.98f;
                        }
                    }
                }

                if (cut || across.Y < 0 || white != cell >= 3)
                {
                    faults.Add($"the {bird.Name}'s cell {cell} is {(across.Y < 0 ? "empty" : cut ? "cut at its edge" : cell >= 3 ? "a shadow that is not white" : "a bird that is only white")}");
                }

                if (cell < 3)
                {
                    wide[cell] = across.Y - across.X;
                }
            }

            if (wide[1] >= wide[0] || wide[2] >= wide[0])
            {
                faults.Add($"the {bird.Name}'s wings are {string.Join(", ", wide)} wide, not widest held level");
            }
        }

        string beat = string.Concat(Enumerable.Range(0, 8).Select(i => WingsAt((i + 0.5f) * Mathf.Tau / 4f)));
        if (beat != "01020102")
        {
            faults.Add($"two beats show the wings as {beat}, not level, up, level, down");
        }

        return faults.Count == 0
            ? $"[widths] painted birds: ✅ {birds.Length} in the air ({string.Join(", ", birds.Select(b => b.Name))}), each three wing places over their shadows, none cut at an edge, widest held level; a beat shows level, up, level, down"
            : $"[widths] painted birds: ⛔ {string.Join("; ", faults)}";
    }
}

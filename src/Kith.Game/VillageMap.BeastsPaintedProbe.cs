using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>painted beasts:</c> line (A550, <c>specs/beasts-painted.md §4</c>), printed with the people's lines after <c>farmyard:</c>:
/// each painted kind's sheet loads at the size its row says, its walking feet stand on the row's feet line, nothing is cut at a cell's
/// edge, the left-facing poses are the right's mirror, and the pose follows the gait. ⚠️ Nothing is drawn headless (D340): how they look
/// beside the people is the window's proof.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Every painted kind, for the probe.</summary>
    internal static readonly PaintedKind[] PaintedKinds = { PaintedBoar };

    private string ThePaintedBeastsHold()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool ok, string what)
            {
                if (!ok)
                {
                    faults.Add(what);
                }
            }

            // §2: the boar painted; the sheep, the pig and the goat still drawn until their turn.
            Want(PaintedKindOf(Boar) == PaintedBoar, "the boar is not painted");
            Want(PaintedKindOf(Sheep) is null && PaintedKindOf(Pig) is null && PaintedKindOf(DraughtOx) is null, "a kind not yet painted has a painting");

            // §3: grazing is the third pose; walking, the two steps by the legs' phase.
            Want(PaintedPoseOf(true, 0.25f) == BeastPose.Graze && PaintedPoseOf(false, 0.25f) == BeastPose.Step && PaintedPoseOf(false, 0.75f) == BeastPose.OtherStep,
                "the pose does not follow the gait");

            int poses = 0;
            foreach (PaintedKind kind in PaintedKinds)
            {
                string at = $"{BeastSheetsAt}{kind.Name}.png";
                if (!ResourceLoader.Exists(at) || GD.Load<Texture2D>(at)?.GetImage() is not Image sheet)
                {
                    faults.Add($"the {kind.Name}'s sheet will not load");
                    continue;
                }

                if (sheet.IsCompressed())
                {
                    sheet.Decompress();
                }

                Want(sheet.GetWidth() == kind.CellWide * 3 && sheet.GetHeight() == kind.CellTall,
                    $"the {kind.Name}'s sheet is {sheet.GetWidth()}×{sheet.GetHeight()}, not three cells of {kind.CellWide}×{kind.CellTall}");
                for (int p = 0; p < 3; p++)
                {
                    int lowest = -1;
                    bool cut = false;
                    for (int y = 0; y < kind.CellTall; y++)
                    {
                        for (int x = 0; x < kind.CellWide; x++)
                        {
                            if (sheet.GetPixel((p * kind.CellWide) + x, y).A > 0.5f)
                            {
                                lowest = y;
                                cut |= x == 0 || x == kind.CellWide - 1 || y == 0 || y == kind.CellTall - 1;
                            }
                        }
                    }

                    Want(!cut, $"the {kind.Name}'s pose {p} is cut at its cell's edge");
                    Want(p == (int)BeastPose.Graze || Mathf.Abs(lowest - kind.FeetY) <= 3f,
                        $"the {kind.Name}'s pose {p} stands at {lowest}, not on its feet line {kind.FeetY}");
                }

                Texture2D[] cut2 = ThePosesOf(kind);
                Want(cut2.Length == 6, $"the {kind.Name} has {cut2.Length} poses, not six");
                if (cut2.Length == 6 && (cut2[0] as CanvasTexture)?.DiffuseTexture?.GetImage() is Image right
                    && (cut2[1] as CanvasTexture)?.DiffuseTexture?.GetImage() is Image left)
                {
                    int w = right.GetWidth(), y = (int)(kind.FeetY * 0.6f);
                    bool mirrored = true;
                    for (int x = 0; x < w; x += 7)
                    {
                        mirrored &= right.GetPixel(x, y).IsEqualApprox(left.GetPixel(w - 1 - x, y));
                    }

                    Want(mirrored, $"the {kind.Name} facing left is not the right's mirror");
                }

                poses += cut2.Length;
            }

            return faults.Count == 0
                ? $"[widths] painted beasts: ✅ {PaintedKinds.Length} kind{(PaintedKinds.Length == 1 ? "" : "s")} painted ({string.Join(", ", PaintedKinds.Select(k => k.Name))}), {poses} poses cut, each sheet three cells, the walking feet on their line, nothing cut at an edge, facing left the mirror; grazing and the two steps by the gait; the kinds still drawn have no painting"
                : $"[widths] painted beasts: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] painted beasts: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}

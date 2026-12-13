using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>⭐ Probe <c>bridge upgrade:</c> (`bridges.md §5.3a`, D1197) — a wooden bridge's card, its button and the question.</summary>
public partial class Main
{
    /// <summary>
    /// ⭐ A wooden bridge's card offers <i>Rebuild in stone</i> once stone is learned, and holds it still while the card refreshes;
    /// one press opens the question and marks nothing; <i>Not now</i> marks nothing; <i>Rebuild it</i> marks the rebuild; the
    /// Stone bridge clicked on the bridge asks the same question, a right-click's step back keeps the tool, and a fresh stone
    /// bridge dragged over open water is marked without asking (Joe's call 3).
    /// </summary>
    /// <remarks>
    /// The probe's valley has no bridge and has not learned stone (its crossings are the sim's to count), so the bridge is posed
    /// in the running village only while its card opens, and the stone is learned on a copy read back from a save (D1173's way)
    /// with <c>bridge_crossings</c> written to the number: the card is refreshed from the copy, and the map is handed the copy
    /// while the question is asked and answered — so every site marked is the copy's, and the running village is given back
    /// untouched. The deck index is built before the pose, so a bridge that was never raised never enters it.
    /// </remarks>
    private string TheBridgeAsksBeforeItIsSetInStone()
    {
        SimWorld world = _loop.World;
        (Point Near, Point Far)? crossing = StraightCrossingNear(world, world.Map.FoundingSite, skip: null);
        if (crossing is not (Point near, Point far))
        {
            return "[widths] bridge upgrade: ⛔ no straight crossing near the founding to pose a bridge on";
        }

        _ = world.BridgeAt(world.Map.FoundingSite); // the deck index, built now at this generation — see the remarks
        var posed = new Bridge { Near = near, Far = far, Kind = BuildingKind.Bridge, Name = "the probe's bridge", RaisedAtTick = world.Tick };
        world.Bridges.Add(posed);
        int index = world.Bridges.Count - 1;
        var faults = new List<string>();
        Card? card = null;
        BuildingKind? was = _map.PendingBuilding;
        string said = string.Empty;
        try
        {
            System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
            document["world"]!["bridge_crossings"] = world.Config.StoneBridgeUnlockCrossings;
            SimWorld copy = Kith.Sim.Persistence.SaveGame.Load(
                System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config, null).World;
            if (!copy.IsUnlocked(BuildingKind.StoneBridge) || copy.BridgeAt(near.ToTile()) is not { Kind: BuildingKind.Bridge } wooden)
            {
                return "[widths] bridge upgrade: ⛔ the copy has not learned stone, or holds no wooden bridge where it was posed";
            }

            OpenCard(new CardSubject(CardKind.Bridge, index));
            card = _selectedCard!;
            _map.Present(copy, 0.0, 0, null, _detail);
            RefreshCards(copy);
            int flickers = 0;
            void Count() => flickers++;
            card.Records.VisibilityChanged += Count;
            for (int i = 0; i < 6; i++)
            {
                RefreshCards(copy);
            }

            card.Records.VisibilityChanged -= Count;
            string cost = VillageMap.RebuildCostInWords(copy, BuildingKind.StoneBridge, wooden);

            // The figures are the recipe's, per tile of length (`bridges.md §4`) — asked of the row here, not of the view's sentence.
            foreach (MaterialCost each in BuildingRecipe.For(BuildingKind.StoneBridge, copy.Config).Materials)
            {
                string owed = $"{each.Amount * wooden.Length:N0} {copy.GoodsCatalog.NameOf(each.Goods)}";
                if (!cost.Contains(owed, StringComparison.Ordinal))
                {
                    faults.Add($"the cost \"{cost}\" does not say {owed} for {wooden.Length} tiles");
                }
            }
            if (!card.Records.Visible || card.Records.Text != "Rebuild in stone" || flickers != 0)
            {
                faults.Add($"the button shown {card.Records.Visible} reading \"{card.Records.Text}\", changed {flickers} times over six refreshes");
            }

            if (!card.Records.TooltipText.StartsWith(cost, StringComparison.Ordinal) || card.Caption.Text.Length != 0)
            {
                faults.Add($"its tooltip \"{card.Records.TooltipText}\", the caption \"{card.Caption.Text}\"");
            }

            ForceUpdateTransform();
            float wide = card.Panel.GetCombinedMinimumSize().X;
            if (wide > CardWidth + 1f)
            {
                faults.Add($"the button widens the card to {wide:F0}");
            }

            Workplace? Site() => copy.BridgeSiteAt(near.ToTile());

            // One press: the question, and nothing marked. Not now: nothing marked, the box gone.
            card.Records.GrabFocus(); // as a click leaves it — the Enter that answers must not press it again
            card.Records.EmitSignal(BaseButton.SignalName.Pressed);
            said = _moveTitle.Text;
            if (card.Records.HasFocus() || _moveBox.GetIndex() != GetChildCount() - 1)
            {
                faults.Add($"the card's button kept the keyboard {card.Records.HasFocus()}, the box drawn {GetChildCount() - 1 - _moveBox.GetIndex()} windows under the top");
            }

            if (!_map.ARebuildIsAsked || !TheMoveQuestionShows || Site() is not null || _moveYes.Text != "Rebuild it"
                || !_moveBody.Text.StartsWith(char.ToUpperInvariant(cost[0]) + cost[1..], StringComparison.Ordinal))
            {
                faults.Add($"one press: asked {_map.ARebuildIsAsked}, the box shown {TheMoveQuestionShows} titled \"{said}\", a site {(Site() is null ? "none" : "marked")}");
            }

            _moveNo.EmitSignal(BaseButton.SignalName.Pressed);
            if (_map.ARebuildIsAsked || TheMoveQuestionShows || Site() is not null)
            {
                faults.Add("Not now left the question up or marked a site");
            }

            // Asked again, then a click on the map: Not now, Move's rule (D947).
            card.Records.EmitSignal(BaseButton.SignalName.Pressed);
            _map._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = _map.Size / 2f });
            if (_map.ARebuildIsAsked || TheMoveQuestionShows || Site() is not null)
            {
                faults.Add($"a click on the map left the question {(_map.ARebuildIsAsked ? "up" : "down")}, a site {(Site() is null ? "none" : "marked")}");
            }

            // Pressed again and answered Rebuild it: the rebuild is marked, open, and the card stops offering it.
            card.Records.EmitSignal(BaseButton.SignalName.Pressed);
            _moveYes.EmitSignal(BaseButton.SignalName.Pressed);
            RefreshCards(copy);
            if (Site() is not { Construction.RebuildsBridge: true } marked || TheMoveQuestionShows || card.Records.Visible)
            {
                faults.Add($"Rebuild it: a rebuild site {(Site()?.Construction?.RebuildsBridge == true ? "marked" : "missing")}, the box shown {TheMoveQuestionShows}, the button shown {card.Records.Visible}");
            }
            else
            {
                copy.CancelConstruction(marked);
            }

            // The other way in: the Stone bridge clicked on the bridge asks; a step back keeps the tool; Enter's answer marks it.
            _map.BeginBuilding(BuildingKind.StoneBridge);
            _map.PressABridgeAt(near);
            _map.ReleaseABridgeAt(near);
            if (!_map.ARebuildIsAsked || !TheMoveQuestionShows || Site() is not null)
            {
                faults.Add($"the Stone bridge clicked on it: asked {_map.ARebuildIsAsked}, a site {(Site() is null ? "none" : "marked at once")}");
            }

            _map.LetGoFirst();
            if (_map.ARebuildIsAsked || _map.PendingBuilding != BuildingKind.StoneBridge || Site() is not null)
            {
                faults.Add($"a step back: asked {_map.ARebuildIsAsked}, holding {_map.PendingBuilding?.ToString() ?? "nothing"}");
            }

            _map.PressABridgeAt(near);
            _map.ReleaseABridgeAt(near);
            _map.ConfirmTheQuestion();
            if (Site() is not { Construction.RebuildsBridge: true } fromTheTool)
            {
                faults.Add("asked from the tool and answered yes, no rebuild was marked");
            }
            else
            {
                copy.CancelConstruction(fromTheTool);
            }

            // A fresh stone bridge over open water is marked at once — not asked about (Joe's call 3).
            if (StraightCrossingNear(copy, far.ToTile(), skip: wooden) is (Point freshNear, Point freshFar)
                && copy.CanBridge(BuildingKind.StoneBridge, freshNear, freshFar).Allowed)
            {
                _map.PressABridgeAt(freshNear);
                _map.DragABridgeTo(freshFar);
                _map.ReleaseABridgeAt(freshFar);
                Workplace? fresh = copy.BridgeSiteAt(freshNear.ToTile()) ?? copy.BridgeSiteAt(freshFar.ToTile());
                if (_map.ARebuildIsAsked || fresh is not { Construction.RebuildsBridge: false })
                {
                    faults.Add($"a fresh stone bridge over open water: asked {_map.ARebuildIsAsked}, a site {(fresh is null ? "none" : "marked")}");
                }

                if (fresh is not null)
                {
                    copy.CancelConstruction(fresh);
                }
            }
            else
            {
                faults.Add("no second crossing to drag a fresh stone bridge over");
            }
        }
        finally
        {
            _map.LetGoFirst();
            _map.PutTheToolDown();
            if (was is BuildingKind holding)
            {
                _map.BeginBuilding(holding);
            }

            _map.Present(world, 0.0, 0, null, _detail);
            if (card is not null)
            {
                CloseCard(card);
            }

            world.Bridges.Remove(posed);
            RefreshCards(world);
        }

        return faults.Count == 0
            ? $"[widths] bridge upgrade: ✅ the card offers Rebuild in stone and holds it over six refreshes; one press asks \"{said}\" over every window, lets go of the keyboard and marks nothing; Not now and a click on the map mark nothing; Rebuild it marks the rebuild; the Stone bridge clicked on it asks too, a step back keeps the tool; a fresh stone bridge over open water is marked unasked"
            : $"[widths] bridge upgrade: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>The nearest straight north–south crossing to <paramref name="from"/> a wooden bridge could take, clear of <paramref name="skip"/>.</summary>
    private static (Point Near, Point Far)? StraightCrossingNear(SimWorld world, GridPos from, Bridge? skip)
    {
        for (int radius = 1; radius < 80; radius++)
        {
            for (int ring = 0; ring < radius * 8; ring++)
            {
                int side = ring / (radius * 2), along = (ring % (radius * 2)) - radius;
                (int dx, int dy) = side switch { 0 => (along, -radius), 1 => (radius, along), 2 => (-along, radius), _ => (-radius, -along) };
                var water = new GridPos(from.X + dx, from.Y + dy);
                if (!world.Map.Contains(water) || world.Map.TerrainAt(water) != Terrain.Water)
                {
                    continue;
                }

                GridPos north = water, south = water;
                while (world.Map.Contains(north) && world.Map.TerrainAt(north) == Terrain.Water) { north = new GridPos(north.X, north.Y - 1); }
                while (world.Map.Contains(south) && world.Map.TerrainAt(south) == Terrain.Water) { south = new GridPos(south.X, south.Y + 1); }
                if (world.Map.Contains(north) && world.Map.Contains(south)
                    && (skip is null || System.Math.Abs(water.X - skip.Near.ToTile().X) > 2)
                    && world.BridgeLineFrom(BuildingKind.Bridge, Point.CentreOf(north), Point.CentreOf(south)).Allowed)
                {
                    return (Point.CentreOf(north), Point.CentreOf(south));
                }
            }
        }

        return null;
    }
}

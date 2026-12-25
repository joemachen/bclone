using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>What says where on its ground a building is drawn: its drawn size, its turn, the door it is laid out by (D1392) and the number that picks its end (<see cref="LayoutOf"/>).</summary>
    internal readonly record struct StandsBy(int Number, YardKind Yard, float Wide, float Deep, ushort Facing, Door? Door, Vector2 DoorAt, Vector2 At)
    {
        /// <summary>Where its roof stands on that ground, by its own number or another's.</summary>
        internal Vector2 RoofAt(int? number = null)
        {
            (Vector2 Out, Vector2 Middle) door = Door is Door d
                ? DoorInFrame(new RoofFrame(At, Facing, 1f), Wide, Deep, Facing, d, DoorAt, 1f)
                : (new Vector2(0, 1), new Vector2(0, Deep / 2f));
            return LayoutOf(Yard, Wide / 2f, Deep / 2f, door.Out, door.Middle, number ?? Number).RoofAt;
        }
    }

    /// <summary>⭐ For the probe: a site drawn as the map draws it, and how its frame stands; none if it keeps the box.</summary>
    internal StandsBy? FrameOnTheMap(SimWorld world, Workplace site)
    {
        (_, float wide, float deep, ushort facing, _, Color edge) = SiteShapeOf(world, site);
        if (!DrawTheSiteFrame(world, site, site.Construction!, wide, deep, facing, edge == HarvestEdge, 1f))
        {
            return null;
        }

        SiteFrameSignature s = _siteFrames[site.Id].Signature;
        return LaidFrom(s.Seed, s.Look.Yard, s.Wide, s.Deep, s.Facing, s.Door, s.DoorAt, s.LaidBy, s.At);
    }

    private static StandsBy LaidFrom(int seed, YardKind yard, float wide, float deep, ushort facing, Door? door, Vector2 doorAt, Door? laidBy, Vector2 at) =>
        new(seed, yard, wide, deep, facing, InItsWall(laidBy ?? door), laidBy is Door kept ? TileOf(kept, door!.Value, doorAt, 1f) : doorAt, at);

    /// <summary>⭐ For the probe: a store or a workplace drawn by the map's own call, and how it stands; none if it is drawn as no roof of its own (a barn's workplace).</summary>
    internal StandsBy? OnTheMap(SimWorld world, object building)
    {
        RoofCache? held = HeldFor(world, building);
        return held?.Signature is RoofSignature s ? LaidFrom(s.Seed, s.Look.Yard, s.Wide, s.Deep, s.Facing, s.Door, s.DoorAt, s.LaidBy, s.At) : null;
    }

    /// <summary>
    /// ⭐ For the probe: all that is drawn of a building but its door's step, piece for piece; where the step is, and its lit door by night
    /// if it has one; and whether by the door it has now it would have been laid out otherwise (D1392).
    /// </summary>
    internal readonly record struct LiesAs(List<string> AllButItsStep, Vector2? Step, Vector2? DoorLamp, bool WouldTurn);

    internal LiesAs? PiecesOnTheMap(SimWorld world, object building)
    {
        if (HeldFor(world, building)?.Signature is not RoofSignature s)
        {
            return null;
        }

        List<RoofPiece> laid = Laid(s);
        RoofPiece? step = laid.FirstOrDefault(p => p.Part == "step"), lamp = LampsOf(s).FirstOrDefault(p => p.Part == "lamplight door window");
        return new LiesAs(ButTheStep(laid), step is null ? null : CentreOf(step.Points), lamp is null ? null : CentreOf(lamp.Points),
            !ButTheStep(Laid(s with { LaidBy = null })).SequenceEqual(ButTheStep(laid)));

        static List<RoofPiece> Laid(RoofSignature s) => RoofDrawing(
            s.Look, s.At, s.Wide, s.Deep, s.Facing, s.Colour, 1f, s.Door, s.DoorAt, s.Seed, s.FallenIn, s.Yard, null, s.Ground, s.LaidBy);
        static List<string> ButTheStep(List<RoofPiece> pieces) => pieces.Where(p => p.Part != "step").Select(AsWords).ToList();
    }

    /// <summary>⭐ For the probe: a site's frame, piece for piece, half way up; none if it keeps the box.</summary>
    internal List<string>? FramePiecesOnTheMap(SimWorld world, Workplace site)
    {
        if (FrameOnTheMap(world, site) is null)
        {
            return null;
        }

        SiteFrameSignature s = _siteFrames[site.Id].Signature;
        return SiteFrameDrawing(s.Look, s.At, s.Wide, s.Deep, s.Facing, s.Colour, s.Door, s.DoorAt, s.Seed, 0.8f, s.Ground, s.LaidBy).Select(AsWords).ToList();
    }

    private static string AsWords(RoofPiece piece) =>
        $"{piece.Kind} {piece.Part} {piece.Material} {string.Join(' ', piece.Points.Select(p => $"{p.X:0.000},{p.Y:0.000}"))}";

    /// <summary>A door by its wall and its tile alone: whether the way to it is open is the ground's, and the probe's buildings share one.</summary>
    private static Door? InItsWall(Door? door) => door is Door d ? d with { Doorstep = d.Tile, FrontBlockedBy = DoorBlock.None, FrontStep = d.Tile, Shut = false } : null;

    private RoofCache? HeldFor(SimWorld world, object building)
    {
        Vector2 on = InViewTiles(building switch { StoreBuilding b => b.Position, Library l => l.Position, TownHall h => h.Position, _ => ((Workplace)building).Position }), centre = ToScreen(on);
        double alpha = _alpha;
        _alpha = 0.0; // raised this very tick, so nothing of it shows yet: this is asked outside a frame, where nothing may be drawn
        bool drawn = building switch
        {
            StoreBuilding store => DrawTheStorePainted(world, store, StoreLookOf(store.Kind, world.BuildingKindOf(store)), centre, ColourOf(store.Kind), Condition.Sound, default),
            Workplace work when WorkplaceLookOf(work) is { Form: not RoofForm.ByItsStore } look =>
                DrawTheWorkplacePainted(world, work, look, centre, 0.8f, ColourOf(work.Kind), Condition.Sound, default),
            Library library => DrawTheLibraryPainted(world, library, 0, centre, LibraryColour, Condition.Sound),
            TownHall hall => DrawTheHallPainted(world, hall, centre),
            _ => false,
        };
        _alpha = alpha;
        return drawn ? _roofCache.Values.Where(c => c.Signature.At.DistanceTo(on) < 0.01f).MaxBy(c => c.LastSeen) : null;
    }

    /// <summary>
    /// ⭐ For the probe: what a building is doing, asked of its own drawing — a mill's sails, a bell, a copper's steam, a tavern's
    /// lamps — with <paramref name="busy"/> the id at work. None for a building that does none of these.
    /// </summary>
    internal (string What, bool Shown)? AtWorkOnTheMap(SimWorld world, Workplace work, int busy)
    {
        RoofLook look = WorkplaceLookOf(work);
        bool bell = look.Form is RoofForm.Chapel or RoofForm.Church;
        HashSet<int>? doing = look.Form == RoofForm.Mill ? _millsWorked : bell ? _bellsTolling : look.Yard == YardKind.Brewery ? _coppersBrewing : look.Yard == YardKind.Tavern ? _tavernsLit : null;
        if (doing is null || HeldFor(world, work) is not RoofCache held)
        {
            return null;
        }

        (double seconds, bool noted) = (_peopleFrameSeconds, _lampsAreNoted);
        bool had = doing.Contains(busy);
        NoteTheBells();
        (_peopleFrameSeconds, _lampsAreNoted) = (look.Form == RoofForm.Mill ? 60.0 : 0.1, true); // the sails are slow to gather way
        (held.SailSpeed, held.BellHeight, held.Steam, held.Light) = (0f, 0f, 0f, 0f);
        doing.Add(busy);
        HeldFor(world, work);
        float shown = look.Form == RoofForm.Mill ? held.SailSpeed - SailSpeedOn(0f, SailsMakeFor(false, false), 60.0) : bell ? held.BellHeight : look.Yard == YardKind.Brewery ? held.Steam : held.Light;
        (_peopleFrameSeconds, _lampsAreNoted) = (seconds, noted);
        if (!had)
        {
            doing.Remove(busy);
        }

        return ($"{(look.Form is RoofForm.Roof ? look.Yard.ToString() : look.Form.ToString())}", shown > 0f);
    }
}

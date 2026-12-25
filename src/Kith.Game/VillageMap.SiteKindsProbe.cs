using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>What says where on its ground a building is drawn: its drawn size, its turn, its door and the number that picks its end (<see cref="LayoutOf"/>).</summary>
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
        return new StandsBy(s.Seed, s.Look.Yard, s.Wide, s.Deep, s.Facing, InItsWall(s.Door), s.DoorAt, s.At);
    }

    /// <summary>⭐ For the probe: a store or a workplace drawn by the map's own call, and how it stands; none if it is drawn as no roof of its own (a barn's workplace).</summary>
    internal StandsBy? OnTheMap(SimWorld world, object building)
    {
        RoofCache? held = HeldFor(world, building);
        return held?.Signature is RoofSignature s ? new StandsBy(s.Seed, s.Look.Yard, s.Wide, s.Deep, s.Facing, InItsWall(s.Door), s.DoorAt, s.At) : null;
    }

    /// <summary>A door by its wall and its tile alone: whether the way to it is open is the ground's, and the probe's buildings share one.</summary>
    private static Door? InItsWall(Door? door) => door is Door d ? d with { Doorstep = d.Tile, FrontBlockedBy = DoorBlock.None, FrontStep = d.Tile, Shut = false } : null;

    private RoofCache? HeldFor(SimWorld world, object building)
    {
        Vector2 on = InViewTiles(building is StoreBuilding b ? b.Position : ((Workplace)building).Position), centre = ToScreen(on);
        double alpha = _alpha;
        _alpha = 0.0; // raised this very tick, so nothing of it shows yet: this is asked outside a frame, where nothing may be drawn
        bool drawn = building switch
        {
            StoreBuilding store => DrawTheStorePainted(world, store, StoreLookOf(store.Kind, world.BuildingKindOf(store)), centre, ColourOf(store.Kind), Condition.Sound, default),
            Workplace work when WorkplaceLookOf(work) is { Form: not RoofForm.ByItsStore } look =>
                DrawTheWorkplacePainted(world, work, look, centre, 0.8f, ColourOf(work.Kind), Condition.Sound, default),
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

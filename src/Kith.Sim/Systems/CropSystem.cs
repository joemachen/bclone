using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// The year happening to a field — <c>specs/crops-and-orchards.md §5</c> (D161).
/// </summary>
/// <remarks>
/// <para>
/// <b>Two events, both on a season boundary:</b> autumn ripens what was sown, and winter takes
/// what nobody reaped. Sowing and reaping themselves are a farmer's work and live in
/// <see cref="BehaviorSystem"/> — <em>this</em> is only what the calendar does whether or not
/// anybody is there to watch.
/// </para>
/// <para>
/// <b>⭐ Why this is the last slice of Phase 2 rather than a seasonal yield curve.</b> The curve
/// (`environment-and-seasons.md §5.1`) varied forage yield by season, and its own account of
/// what the player would see was *"a villager simply comes home with more in autumn"* — offered
/// as a virtue, because it needed no UI. That is the objection: it is a number going up where
/// nobody can watch it. A field is bare, then sown, then standing, then gone, and **the
/// difference is the mechanic**.
/// </para>
/// <para>
/// <b>A full sweep, deliberately, and only on a season turn.</b> <see cref="RegrowthSystem"/>
/// slices the valley across a period because it runs every tick; this runs four times a year,
/// so nine thousand tile reads twice a year is cheaper than the arithmetic that would avoid it —
/// and it needs no cursor, which is the property that keeps it out of the state hash.
/// </para>
/// <para>
/// <b>It does not check whether anyone is alive.</b> A field outlives the village that sowed it,
/// and D143 says an unattended village is supposed to die out — so the ground going on turning
/// without them is the correct picture, not an oversight.
/// </para>
/// </remarks>
public sealed class CropSystem : ISimSystem
{
    public string Name => "crops";

    public void Execute(SimWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);

        if (world.Tick == 0UL)
        {
            return;
        }

        SimClock current = world.Clock;
        Season previous = SimClock.FromTick(world.Tick - 1UL, world.Config).Season;
        if (current.Season == previous)
        {
            // ⭐ W5 (`skills-for-every-trade.md §5`): what stood into winter goes to the frost at the start of the day after
            // its last — and the autumn's lesson is taken then, because the standing days were part of the harvest.
            if (world.CropStandsUntilDay > 0 && current.Season == Season.Winter && current.DayOfSeason > world.CropStandsUntilDay)
            {
                world.CropStandsUntilDay = 0;
                TakeTheAutumnsLesson(world);
                Rot(world, current);
                world.AtTheFrost();
            }

            return;
        }

        // A promise never outlives its winter (the validator holds the days inside one; this is the backstop).
        if (world.CropStandsUntilDay > 0)
        {
            world.CropStandsUntilDay = 0;
            TakeTheAutumnsLesson(world);
            Rot(world, current);
            world.AtTheFrost();
        }

        if (current.Season == Season.Spring)
        {
            // ⭐ W8 (`drought.md §5.4`): a dry year is told at Spring's first day, if no graduate told it in the winter.
            world.AtTheThaw();

            // ⭐ 7D (`fields-garden.md §5.2`): the kitchen gardens are laid out for the year.
            world.TheGardensWake();

            // ⭐ 7G (`kitchen.md §5.5`): a barn that kept milk beasts and a herdsman into the spring teaches the creamery.
            world.TheCreameryIsLearnedIfDue();

            // ⭐ 7H (`materials.md §5.2`): the mason's yard, for an older save whose back-filled stone laid already stood past the knob —
            // a site that stands asks it itself (D1266; a quarry standing into the spring taught it until then).
            world.TheMasonsYardIsLearnedIfDue();
        }
        else if (current.Season == Season.Fall)
        {
            // ⭐ W8 (`drought.md §5.1–§5.2`): the ripening counts toward drought's gate, and in a dry year the tiles out of reach
            // of water wither — after the ripening, before the farms record what they committed.
            // ⭐ The trees bear with the fields' ripening (7C), and are never counted as fields: the dry year and blight read
            // the ripened FIELDS, and an orchard is not one.
            world.TheTreesBear();
            world.TheGardensRipen(); // 7D: hand-watered, so no dry year or blight reads it
            world.AtTheRipening(Ripen(world, current));
            RecordWhatEachFarmCommitted(world);
        }
        else if (current.Season == Season.Winter)
        {
            // ⭐ 7D (`fields-garden.md §5.2`): a garden not lifted by the frost is lost — on the day, whatever stands in the fields.
            world.TheGardensRest();

            // ⭐⭐ THE LESSON COMES BEFORE THE ROT, AND THE ORDERING IS THE WHOLE READING
            // (`per-site-yield.md §4.2a`, D194). What is still standing on a farm's ground at
            // the turn of winter *is* the answer to "did it bring in what it sowed?" — and the
            // very next call clears it. Taking the lesson afterwards would ask every farm in
            // the valley the same question and always get "nothing standing", which reads as
            // total success and would climb every farm to the derived cap.
            // ⭐⭐ JOE'S CROP THAT STANDS INTO WINTER (DESIGN §5, W5): known, what is still standing keeps a few days and the
            // village is told which; the lesson and the rot wait for the frost. Unknown, today's rot to the tick.
            int days = world.CropStandsIntoWinterDays();
            int standing = days > 0 ? StandingTiles(world) : 0;
            if (standing > 0)
            {
                world.CropStandsUntilDay = days;
                world.Narrate(
                    $"{standing} {Tiles(standing)} still standing — the frost will take them in {days} days. "
                    + $"{current.SeasonAndYear()}.", LogCategory.Season);
                return;
            }

            TakeTheAutumnsLesson(world);
            Rot(world, current);
            world.AtTheFrost();
        }
    }

    /// <summary>Tiles still under a crop, ripe or sown — what the frost would take now.</summary>
    private static int StandingTiles(SimWorld world)
    {
        int standing = 0;
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            if (world.Map.Tiles[i] is Terrain.Ripe or Terrain.Sown)
            {
                standing++;
            }
        }

        return standing;
    }

    /// <summary>
    /// Note what each farm has standing as autumn opens — <b>the year the lesson is about</b>.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ It is the gate as much as the number.</b> A farm held by a met stock limit sows
    /// nothing and ends autumn with nothing standing, <b>which is indistinguishable from having
    /// cleared its field</b>. Recording zero here is what makes <i>a year with no crop teaches
    /// nothing</i> expressible at all — see <see cref="World.Workplace.FieldSixteenthsSown"/>.
    /// </remarks>
    private static void RecordWhatEachFarmCommitted(SimWorld world)
    {
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace farm = world.Workplaces[i];
            if (farm.Kind == JobKind.Farmer && !farm.IsSite && !SimWorld.IsOrchard(farm))
            {
                farm.FieldSixteenthsSown = world.StandingCropSixteenths(farm);
                farm.FieldHandsAtAutumn = farm.WorkerIds.Count < 1 ? 1 : farm.WorkerIds.Count;
                farm.FieldClearedAtTick = 0;
            }
        }
    }

    /// <summary>What every farm learned this autumn, taken once, before winter takes the rest.</summary>
    private static void TakeTheAutumnsLesson(SimWorld world)
    {
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            world.LearnFromTheAutumn(world.Workplaces[i]);
        }
    }

    /// <summary>Autumn: everything sown is standing.</summary>
    private static int Ripen(SimWorld world, SimClock clock)
    {
        int ripened = 0;

        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            if (world.Map.Tiles[i] != Terrain.Sown)
            {
                continue;
            }

            world.SetTerrain(world.Zones.PositionOf(i), Terrain.Ripe);
            ripened++;
        }

        if (ripened > 0)
        {
            world.Narrate(
                $"The fields are ripe — {ripened} {Tiles(ripened)} standing and ready to reap. "
                + $"{clock.SeasonAndYear()}.", LogCategory.Season);
        }

        return ripened;
    }

    /// <summary>
    /// Winter: what was not reaped is lost, and the village is told once (Joe — use it or lose it).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE LINE FOR THE EVENT, NOT ONE PER TILE.</b> The village log is the story (D8, D9)
    /// and a receipt roll is what Phase 1's QA checklist rules out by name.
    /// </para>
    /// <para>
    /// <b>And it must not be silent, which is a rule this project has paid for twice.</b> D96
    /// deposited 17,451 food into a full granary and out of the world; D144 destroyed firewood
    /// once the woodyard filled. Both were invisible and both were found by Joe playing rather
    /// than by the suite. **A rotting harvest is goods leaving the world by design** — so it is
    /// the one case that has to say so out loud.
    /// </para>
    /// <para>
    /// <b>A <see cref="Terrain.Sown"/> tile is taken too.</b> Nothing should be able to sow
    /// after autumn, so a sown tile at midwinter is a field that missed its own year — losing it
    /// silently would leave ground that never becomes anything.
    /// </para>
    /// </remarks>
    private static void Rot(SimWorld world, SimClock clock)
    {
        // ⭐ And the fruit nobody picked falls (7C) — the tree untouched, its own line.
        world.TheFruitFalls();

        int lost = 0;

        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            if (world.Map.Tiles[i] is not (Terrain.Ripe or Terrain.Sown))
            {
                continue;
            }

            // The crop id stays. A field remembers what it grows, so next spring knows what
            // to put back in it — see `GeneratedMap.SetCrop`.
            world.SetTerrain(world.Zones.PositionOf(i), Terrain.Field);
            lost++;
        }

        if (lost > 0)
        {
            world.Narrate(
                $"Winter took {lost} {Tiles(lost)} of unreaped crop — it rotted where it stood. "
                + $"{clock.SeasonAndYear()}.", LogCategory.Season);
        }
    }

    private static string Tiles(int count) => count == 1 ? "field" : "fields";
}

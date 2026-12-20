using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ How many people the professions' numbers ask for, beside how many there are (D1329; Joe: <i>"Yes, food first"</i>, to the figure
/// and the rule together). ⛔ A plain figure, never a mark: he had every alert taken off this panel (D379).
/// </summary>
public partial class Main
{
    /// <summary>The count at the head of Professions, and what it says when pointed at. The second figure only where it is the larger.</summary>
    private static (string Words, string Tooltip) AbleAndAskedFor(int able, int asked) => asked > able
        ? ($"Able adults: {able} · {asked} asked for",
            $"Your numbers ask for {asked} people and {able} can work. Farmers, fishers, hunters and foragers are filled first. "
            + "The other trades share whoever is left, and the biggest of them gives up people first.")
        : ($"Able adults: {able}", "Everyone well enough and old enough to hold a job, and not at school.");

    /// <summary>
    /// <c>asked for:</c> — a farm and a builder's hut posed, with the numbers asking for six more than there are: the head of the panel
    /// says both figures and is no wider for it, the builders' row says what was asked and that nobody can be spared; the numbers and the
    /// huts taken back, and it says the one again.
    /// </summary>
    private string TheNumbersAddUpOnThePanel()
    {
        const int Builders = 6;
        Refresh();
        SimWorld world = _loop.World;
        int able = world.AbleAdults;
        string before = _ableAdultsReadout.Text;
        float wide = _professionsPanel.GetCombinedMinimumSize().X;
        var was = JobLimits.Kinds.ToDictionary(k => k, k => world.JobLimits.For(k));
        Workplace Posed(int id, JobKind kind, int seats) => new()
        {
            Store = new Stockpile(world.GoodsCatalog.Count),
            Id = id,
            Kind = kind,
            Name = "Posed",
            Position = world.StoreBuildings[0].Position,
            Capacity = seats,
        };
        Workplace farm = Posed(990_011, JobKind.Farmer, able), hut = Posed(990_012, JobKind.Builder, Builders);
        world.Workplaces.Add(farm);
        world.Workplaces.Add(hut);
        string posed, row;
        float wider;
        try
        {
            foreach (JobKind kind in JobLimits.Kinds)
            {
                world.JobLimits.Set(kind, kind == JobKind.Farmer ? able : kind == JobKind.Builder ? Builders : 0);
            }

            Refresh();
            posed = _ableAdultsReadout.Text;

            // And as wide as it is in a village of a couple of hundred, where the laborers' count is beside it.
            _ableAdultsReadout.Text = AbleAndAskedFor(148, 188).Words;
            wider = _professionsPanel.GetCombinedMinimumSize().X;
            row = _professionReadouts.Find(r => r.Kind == JobKind.Builder).Name.TooltipText;
        }
        finally
        {
            world.Workplaces.Remove(farm);
            world.Workplaces.Remove(hut);
            foreach ((JobKind kind, int? number) in was)
            {
                world.JobLimits.Set(kind, number);
            }
        }

        Refresh();
        var faults = new List<string>();
        if (posed != $"Able adults: {able} · {able + Builders} asked for")
        {
            faults.Add($"{able + Builders} asked of {able} reads '{posed}'");
        }

        if (row != $"Asked for: {Builders} · 0 working — nobody to spare for it")
        {
            faults.Add($"the builders' row says '{row}'");
        }

        if (wider > wide)
        {
            faults.Add($"the panel grows from {wide:0} to {wider:0}");
        }

        if (before != $"Able adults: {able}" || _ableAdultsReadout.Text != before || _ableAdultsReadout.MouseFilter == MouseFilterEnum.Ignore)
        {
            faults.Add($"put back, it reads '{_ableAdultsReadout.Text}' where it read '{before}', or no pointer reaches it");
        }

        return faults.Count == 0
            ? $"[widths] asked for: ✅ Professions reads '{posed}' and the panel is no wider with 148 and 188 in it ({wider:0}); the builders' row says '{row}'; put back, '{before}'"
            : $"[widths] asked for: ⛔ {string.Join("; ", faults)}";
    }
}

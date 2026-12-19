namespace Kith.Sim.World;

/// <summary>How a family is spoken of by its name — one spelling, for every sentence that says <i>"the Coopers"</i> (D1321).</summary>
public static class FamilyWords
{
    /// <summary>
    /// <i>"the Coopers"</i>, <i>"the Oakeses"</i>, <i>"the Marshes"</i>: an -es after s, x, z, ch and sh, an -s after the rest (a y stays: <i>"the
    /// Days"</i>). A household the player renamed with a <i>the</i> of its own keeps the name as it was given.
    /// </summary>
    public static string TheFamily(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.StartsWith("the ", StringComparison.OrdinalIgnoreCase))
        {
            return "the " + name[4..];
        }

        bool hisses = new[] { "s", "x", "z", "ch", "sh" }.Any(end => name.EndsWith(end, StringComparison.OrdinalIgnoreCase));
        return $"the {name}{(hisses ? "es" : "s")}";
    }

    /// <summary>Theirs: <i>"the Coopers'"</i>, <i>"the Oakeses'"</i> — and <i>"the Old Crew's"</i> for a given name that ends in no s.</summary>
    public static string TheFamilys(string name)
    {
        string them = TheFamily(name);
        return them.EndsWith('s') ? them + "'" : them + "'s";
    }
}

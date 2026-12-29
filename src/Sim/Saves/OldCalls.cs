namespace Terra.Sim.Saves;

/// <summary>Before format 43, something urgent called people from the job of the player, and their lives told it.</summary>
internal static class OldCalls
{
    private const string Event = "Terra.Sim.Lives.LifeEvent";
    private const string Called = "Called";

    /// <summary>Takes these lines out of all lives. The dead keep only their short names, so only the living have some.</summary>
    /// <param name="saved">The save.</param>
    internal static void Forget(SavedWorld saved)
    {
        if (!saved.Kinds.Any(kind => kind.Name == Event && kind.Fields.Contains(Called)))
        {
            return;
        }
        foreach (var life in saved.Stores.Where(store => store.Things[0].Kind.Name == "Terra.Sim.Lives.Life").SelectMany(store => store.Things))
        {
            foreach (var part in new[] { "Lines", "Rest" })
            {
                if (life[part] is SavedThing list && list["_lines"] is object?[] lines)
                {
                    list["_lines"] = lines.Where(line => $"{(line as SavedThing)?["Event"]}" != Called).ToArray();
                }
            }
        }

        // No line has the value any more, but the list of the values does.
        saved.RenameValue(Event, Called, "Came");
    }
}

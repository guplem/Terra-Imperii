namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the walls and roofs of brick. A brick house, a town well and a stone temple of Rome need bricks now, and the
/// city that began one paid the older price. So the bricks for each of these sites lie there already. Else the work of an hour would wait
/// for a kiln that the player never needed.
/// </summary>
internal static class PaidBricks
{
    private const string Names = "Terra.Sim.Goods.Good";

    public static void Lay(SavedWorld saved)
    {
        var sites = All(saved, "Terra.Sim.Buildings.Site").Select(item => item.Id).ToHashSet();
        var stocks = All(saved, "Terra.Sim.Goods.Stock").ToDictionary(item => item.Id, item => item.Thing);
        foreach (var (site, building) in All(saved, "Terra.Sim.Buildings.Building").Where(item => sites.Contains(item.Id) && $"{item.Thing["Builders"]}" == "Rome"))
        {
            // The numbers of this version are written here, because the tables can change again.
            var bricks = $"{building["Type"]}" switch { "Temple" => 12, "BrickHouse" => 16, "Well" => 4, _ => 0 };
            if (bricks == 0 || !stocks.TryGetValue(site, out var stock))
            {
                continue;
            }
            var names = saved.Kinds.First(kind => kind.Name == Names);
            if (!names.Fields.Contains("Bricks"))
            {
                names.Fields.Add("Bricks");
            }
            var thing = (SavedThing)stock["Held"]!;
            thing["_of"] = new SavedAmounts([.. ((SavedAmounts)thing["_of"]!).Items, (new SavedName(names, SavedWorld.Find(names, "Bricks")), bricks)]);
        }
    }

    private static (int Id, SavedThing Thing)[] All(SavedWorld saved, string kind) =>
        [.. saved.Stores.Where(store => store.Things.Count > 0 && store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things))];
}

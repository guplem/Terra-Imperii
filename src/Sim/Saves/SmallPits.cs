namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the small stone pit and the blocks. The quarry of a Roman city gave small stones, so it is a pit now, at the same
/// door. A temple that people build needs blocks, so its stones become blocks: those on the site, those on the way, and as many in the stores
/// of the city as it still needs. So a city that had all stones for its temple needs no new quarry for it.
/// </summary>
internal static class SmallPits
{
    private const string Place = "Terra.Sim.Buildings.Building";
    private const string Where = "Terra.Sim.Core.Position";
    private const string Goods = "Terra.Sim.Goods.Stock";
    private const string Work = "Terra.Sim.Work.Job";
    private const string Names = "Terra.Sim.Goods.Good";

    // The numbers of both versions are written here, because the tables can change again. A cell is 2 m.
    private const long Cell = 2_000;
    private const long OldWide = 6;
    private const long OldDeep = 5;
    private const long NewSide = 3;
    private const int PitJobs = 2;
    private const long OldStones = 30;
    private const long NewBlocks = 24;

    public static void Dig(SavedWorld saved)
    {
        var sites = All(saved, "Terra.Sim.Buildings.Site").Select(item => item.Id).ToHashSet();
        var places = All(saved, Where).ToDictionary(item => item.Id, item => item.Thing);
        foreach (var (id, building) in All(saved, Place))
        {
            if (Is(building, "Quarry") && places.TryGetValue(id, out var middle))
            {
                var (east, south) = Aside(building);
                middle["X"] = (long)middle["X"]! + (((2 * east) + NewSide - Wide(building)) * Cell / 2);
                middle["Z"] = (long)middle["Z"]! + (((2 * south) + NewSide - Deep(building)) * Cell / 2);
            }
        }
        foreach (var building in saved.Things.Where(item => item.Key.Name == Place).SelectMany(item => item.Value).Where(building => Is(building, "Quarry")).ToArray())
        {
            var (east, south) = Aside(building);
            building["Column"] = (long)building["Column"]! + east;
            building["Row"] = (long)building["Row"]! + south;
        }

        // The pit is half of the work. Else a site that was nearly ready would wait for goods that nobody brings any more.
        var pits = All(saved, Place).Where(item => sites.Contains(item.Id) && Is(item.Thing, "Quarry")).Select(item => item.Id).ToHashSet();
        foreach (var (_, done) in All(saved, "Terra.Sim.Core.WorkDone").Where(item => pits.Contains(item.Id)))
        {
            done["Amount"] = (long)done["Amount"]! / 2;
        }
        FreeThird(saved);
        var stocks = All(saved, Goods).ToDictionary(item => item.Id, item => item.Thing);
        foreach (var (temple, _) in All(saved, Place).Where(item => sites.Contains(item.Id) && Is(item.Thing, "Temple") && stocks.ContainsKey(item.Id)))
        {
            var missing = NewBlocks - Cut(saved, stocks[temple], OnTheWay(saved, temple), NewBlocks);
            foreach (var (store, _) in All(saved, Place).Where(item => !sites.Contains(item.Id) && item.Thing["Type"]!.ToString() is "Store" or "Shelter" or "Quarry"
                && CityOf(saved, item.Id) == CityOf(saved, temple) && stocks.ContainsKey(item.Id)))
            {
                missing -= Cut(saved, stocks[store], 0, missing);
            }
        }
    }

    // The stones in the hands and on the carts of people who bring them to the site. They count as if they were there already, because
    // a block is another load. Who carried them has empty hands now, and looks for the next work.
    private static long OnTheWay(SavedWorld saved, int temple)
    {
        var hands = All(saved, "Terra.Sim.Citizens.Hands").ToDictionary(item => (long)item.Id, item => item.Thing);
        var carts = All(saved, "Terra.Sim.Transport.Carrier").ToDictionary(item => (long)item.Id, item => item.Thing);
        var stones = 0L;
        foreach (var (person, errand) in All(saved, "Terra.Sim.Work.Errand").Where(item => $"{item.Thing["Kind"]}" == "Haul" && (long)item.Thing["To"]! == temple && $"{item.Thing["Good"]}" == "Stone"))
        {
            var load = (long)errand["By"]! is not 0 and var cart ? carts.GetValueOrDefault(cart) : hands.GetValueOrDefault(person);
            if (load is not null && $"{load["Load"]}" == "Stone")
            {
                var names = ((SavedName)load["Load"]!).Kind;
                (stones, load["Amount"], load["Load"]) = (stones + (long)load["Amount"]!, 0L, new SavedName(names, SavedWorld.Find(names, "None")));
            }
            errand["From"] = 0L;
        }
        return stones;
    }

    private static long CityOf(SavedWorld saved, int thing) => All(saved, "Terra.Sim.Cities.Owner").Where(item => item.Id == thing).Select(item => (long)item.Thing["City"]!).FirstOrDefault();

    // The old quarry had three jobs, and the pit has two. The third person looks for other work. Whom the player sent stays
    // before anybody who came alone.
    private static void FreeThird(SavedWorld saved)
    {
        var quarries = All(saved, Place).Where(item => Is(item.Thing, "Quarry")).Select(item => (long)item.Id).ToHashSet();
        saved.Remove(Work, All(saved, Work).Where(item => quarries.Contains((long)item.Thing["Workplace"]!)).GroupBy(item => (long)item.Thing["Workplace"]!)
            .SelectMany(crew => crew.OrderByDescending(item => (long)item.Thing["IsFixed"]!).ThenBy(item => item.Id).Skip(PitJobs)).Select(item => (long)item.Id).ToHashSet());
    }

    // The door stays where it was, because the ways of the people lead there.
    private static (long East, long South) Aside(SavedThing building) => (long)building["Turn"]! switch
    {
        0 => (2, 2),
        1 => (0, 2),
        2 => (2, 0),
        _ => (2, 2),
    };

    private static long Wide(SavedThing building) => (long)building["Turn"]! % 2 == 0 ? OldWide : OldDeep;

    private static long Deep(SavedThing building) => (long)building["Turn"]! % 2 == 0 ? OldDeep : OldWide;

    private static bool Is(SavedThing building, string type) => $"{building["Type"]}" == type && $"{building["Builders"]}" == "Rome";

    /// <summary>Makes blocks of the stones in a stock, and of some more. It gives the number of the new blocks.</summary>
    private static long Cut(SavedWorld saved, SavedThing stock, long more, long most)
    {
        var thing = (SavedThing)stock["Held"]!;
        var held = (SavedAmounts)thing["_of"]!;
        var stones = held.Items.Where(item => $"{item.Name}" == "Stone").Sum(item => item.Amount) + more;
        var blocks = Math.Min(most, ((stones * NewBlocks) + OldStones - 1) / OldStones);
        if (blocks <= 0)
        {
            return 0;
        }
        var names = saved.Kinds.First(kind => kind.Name == Names);
        if (!names.Fields.Contains("Block"))
        {
            names.Fields.Add("Block");
        }
        var left = Math.Max(0, stones - (((blocks * OldStones) + NewBlocks - 1) / NewBlocks));
        var stone = new SavedName(names, SavedWorld.Find(names, "Stone"));
        var before = held.Items.Where(item => $"{item.Name}" == "Block").Sum(item => item.Amount);
        thing["_of"] = new SavedAmounts([.. held.Items.Where(item => $"{item.Name}" is not ("Stone" or "Block")), .. left > 0 ? [(stone, left)] : Array.Empty<(SavedName, long)>(), (new SavedName(names, SavedWorld.Find(names, "Block")), before + blocks)]);
        return blocks;
    }

    private static (int Id, SavedThing Thing)[] All(SavedWorld saved, string kind) =>
        [.. saved.Stores.Where(store => store.Things.Count > 0 && store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things))];
}

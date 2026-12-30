namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the small stone pit and the blocks. The quarry of a Roman city gave small stones, so it is a pit now, at the same
/// door. A temple that people build needs blocks, so the stones on its site become blocks. No city loses what it already brought.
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
        var sites = Ids(saved, "Terra.Sim.Buildings.Site");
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
        var temples = All(saved, Place).Where(item => sites.Contains(item.Id) && Is(item.Thing, "Temple")).Select(item => item.Id).ToHashSet();
        foreach (var (_, stock) in All(saved, Goods).Where(item => temples.Contains(item.Id)))
        {
            var held = (SavedThing)stock["Held"]!;
            held["_of"] = Cut(saved, (SavedAmounts)held["_of"]!);
        }
    }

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

    private static SavedAmounts Cut(SavedWorld saved, SavedAmounts held)
    {
        var stones = held.Items.Where(item => $"{item.Name}" == "Stone").Sum(item => item.Amount);
        if (stones == 0)
        {
            return held;
        }
        var names = saved.Kinds.First(kind => kind.Name == Names);
        if (!names.Fields.Contains("Block"))
        {
            names.Fields.Add("Block");
        }
        var blocks = ((stones * NewBlocks) + OldStones - 1) / OldStones;
        return new([.. held.Items.Where(item => $"{item.Name}" != "Stone"), (new SavedName(names, SavedWorld.Find(names, "Block")), blocks)]);
    }

    private static HashSet<int> Ids(SavedWorld saved, string kind) => [.. All(saved, kind).Select(item => item.Id)];

    private static (int Id, SavedThing Thing)[] All(SavedWorld saved, string kind) =>
        [.. saved.Stores.Where(store => store.Things.Count > 0 && store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things))];
}

using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim.Notices;

/// <summary>What the places of the city lack: water, trees, stone or carriers.</summary>
internal static class PlaceProblems
{
    private const int City = Ownership.FirstCity;
    private const int FarWater = 150;

    // In tenths of a year. The player has time to look for another wood, and a few young trees do not end the notice.
    private const int LittleWood = 10;
    private const int EnoughWood = 13;

    public static void Look(World world, Woods woods, WoodNear near, Findings findings)
    {
        Water(world, findings);
        Trees(world, woods, near, findings);
        Ground(world, findings);
        Fields(world, findings);
        Waiting(world, findings);
    }

    private static void Water(World world, Findings findings)
    {
        var far = Ownership.All<Household>(world, City).Where(item => item.Component.WaterMetres > FarWater)
            .OrderByDescending(item => item.Component.WaterMetres).ThenBy(item => item.Entity.Id).ToArray();
        if (far.Length > 0)
        {
            var isDry = far[0].Component.WaterMetres == int.MaxValue;
            findings.Add(NoticeKind.WaterFar, isDry ? Severity.Danger : Severity.Warning, far.Length, [.. far.Select(item => item.Entity.Id)]);
        }
    }

    // The people of such a camp wait for ever, and the player sees only that the wood does not grow.
    private static void Trees(World world, Woods woods, WoodNear near, Findings findings)
    {
        var camps = Ownership.All<Building>(world, City)
            .Where(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity)).ToArray();
        var empty = camps.Where(item => !woods.HasTree(world, item.Entity)).ToArray();
        foreach (var (camp, _) in camps)
        {
            var isBare = empty.Any(item => item.Entity == camp);
            if (isBare && !world.Has<BareCamp>(camp))
            {
                world.Set(camp, new BareCamp());
            }
            else if (!isBare)
            {
                world.Remove<BareCamp>(camp);
            }
        }
        if (empty.Length > 0)
        {
            findings.Add(NoticeKind.NoTrees, empty.Length == camps.Length ? Severity.Warning : Severity.Info, empty.Length, [.. empty.Select(item => item.Entity.Id)]);
        }

        // A camp with nothing left has its own notice. To count the trees takes long, so each time it is the turn of one camp. The
        // others say the same as before.
        var turn = camps.Length == 0 ? 0 : (int)(world.Now / NoticeSystem.Interval % camps.Length);
        foreach (var (i, (camp, building)) in camps.Index())
        {
            var last = findings.Last(NoticeKind.FewTrees, camp.Id);
            if (empty.Any(item => item.Entity == camp) || (i != turn && last is null))
            {
                continue;
            }
            var logs = last?.Count ?? 0;
            if (i == turn)
            {
                var wood = near.Of(world, building, City, camp);
                if (wood.Tenths >= (last is null ? LittleWood : EnoughWood))
                {
                    continue;
                }
                logs = wood.Logs;
            }
            findings.Add(NoticeKind.FewTrees, Severity.Info, logs, [camp.Id]);
        }
    }

    // Long before the end, so that the player has years to find another place.
    private static void Ground(World world, Findings findings)
    {
        if (Digging.IsEndless(world))
        {
            return;
        }
        var places = Ownership.All<Building>(world, City).Where(item => Storage.IsReady(world, item.Entity))
            .Select(item => (item.Entity, Digging.Under(world, item.Component)?.Deposit)).Where(item => item.Deposit != null).ToArray();
        foreach (var (place, deposit) in places.Where(item => item.Deposit is { IsLow: true, Left: > 0 }))
        {
            findings.Add(NoticeKind.LittleLeftToDig, Severity.Info, deposit!.Left, [place.Id]);
        }
        var empty = places.Where(item => item.Deposit!.Left == 0).Select(item => item.Entity.Id).ToArray();
        if (empty.Length > 0)
        {
            findings.Add(NoticeKind.NothingLeftToDig, empty.Length == places.Length ? Severity.Warning : Severity.Info, empty.Length, empty);
        }
    }

    // From the first day of spring, so the player has time to dig a canal before the grain is late.
    private static void Fields(World world, Findings findings)
    {
        var (climate, year) = (Climate.Of(world), world.Now / Calendar.TicksPerYear);
        var isDry = climate.IsDry(year) && !Clock.IsWinter(world.Now);
        if (!isDry && climate.UsualSupply(0) >= Climate.Poor)
        {
            return;
        }
        var fields = Ownership.All<Field>(world, City).Where(item => !world.Has<Site>(item.Entity))
            .Select(item => (item.Entity, Water: item.Component.Water(world))).ToArray();
        void Tell(NoticeKind kind, Func<int, int> supplyOf, Func<int, bool> isShort)
        {
            // The driest one first.
            int[] dry = [.. fields.Where(item => isShort(item.Water)).OrderBy(item => supplyOf(item.Water)).ThenBy(item => item.Entity.Id).Select(item => item.Entity.Id)];
            if (dry.Length > 0)
            {
                findings.Add(kind, Severity.Warning, dry.Length, dry);
            }
        }
        Tell(NoticeKind.DryFields, water => climate.UsualSupply(water), water => climate.UsualSupply(water) < Climate.Poor);
        if (isDry)
        {
            Tell(NoticeKind.DryYear, water => climate.Supply(water, year), water => climate.UsualSupply(water) >= Climate.Poor && climate.Supply(water, year) < Climate.Good);
        }
    }

    // Nobody fetches the goods, so the work there stands still. This is no problem while the city has enough of them. All of them
    // are full, so the one that waits longest is the worst.
    private static void Waiting(World world, Findings findings)
    {
        int[] full = [.. PickUps.Watch(world, City).Where(item => world.Now - item.Since >= PeopleProblems.BadDay
            && Supply.Of(world, City, world.Get<Building>(item.Place).Type) != SupplyLevel.Plenty).Select(item => item.Place.Id)];
        if (full.Length > 0)
        {
            findings.Add(NoticeKind.GoodsWait, Severity.Info, full.Length, full);
        }
    }
}

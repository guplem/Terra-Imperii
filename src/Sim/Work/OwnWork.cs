using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>Finds the next piece of work for a person in the own workplace.</summary>
internal sealed class OwnWork(World world, Ways ways, Ledger ledger, TreeMap trees, KnownBorders borders, Foraging foraging)
{
    /// <summary>With this many logs on the ground near the camp, the cutters help to carry.</summary>
    private const int MostLogs = 4;
    private const int LogsNear = 60_000;

    private readonly Dictionary<int, int> _logs = [];
    private readonly Dictionary<(int City, BuildingType Type), bool> _plenty = [];
    private readonly Dictionary<int, List<Good>> _wild = [];

    public Errand? Find(Entity person, Job job)
    {
        var workplace = new Entity(job.Workplace);
        if (!world.TryGet<Building>(workplace, out var building) || !Storage.IsReady(world, workplace)
            || !ways.CanReach(world, Cell.Of(world.Get<Position>(person)), building.Entrance))
        {
            return null;
        }
        if (building.Role is Role.Wood or Role.Stone && HasPlenty(Ownership.Of(world, workplace), building.Type))
        {
            // The people of the workplace help to carry.
            return null;
        }
        if (building.Role == Role.Wood)
        {
            return FindTree(person, workplace, building);
        }
        if (building.Role == Role.Gather)
        {
            var city = Ownership.Of(world, workplace);
            var wanted = _wild.TryGetValue(city, out var known) ? known : _wild[city] = WildNeeds.Of(world, city);
            return foraging.ForCamp(world, person, workplace, wanted, id => ledger.Claims(id) > 0) is { } source ? Gather(city, source) : null;
        }
        if (building.Role == Role.Training)
        {
            return Drills.Wants(world, person) && Drills.HasPlace(world, workplace, person) ? Promise(new(ErrandKind.Train, workplace.Id)) : null;
        }
        if (building.Role == Role.Herd && !Storage.CanCraft(world, workplace))
        {
            return Flocks.NeedsShepherd(world, workplace) ? Promise(new(ErrandKind.Herd, workplace.Id)) : null;
        }
        if (building.Kind.Recipe != null)
        {
            return Storage.CanCraft(world, workplace) && (building.Role != Role.School || Schools.MayBegin(world, workplace)) ? Promise(new(ErrandKind.Craft, workplace.Id)) : null;
        }
        return world.TryGet<Field>(workplace, out var field) ? FindPlot(person, workplace, field) : null;
    }

    // More would only lie in the field. The other goods stop by themselves, when the shelf of the workshop is full.
    private bool HasPlenty(int city, BuildingType type) => _plenty.TryGetValue((city, type), out var known)
        ? known
        : _plenty[(city, type)] = Supply.Of(world, city, type) == SupplyLevel.Plenty;

    private Errand? FindTree(Entity person, Entity camp, Building building)
    {
        if (!_logs.TryGetValue(camp.Id, out var logs))
        {
            _logs[camp.Id] = logs = LogsOnTheGround(building.Middle, Ownership.Of(world, camp));
        }
        if (logs >= MostLogs && Ownership.Of(world, camp) is var city && (HasPlaceForLogs(city, building.Entrance) || Supply.HasWinterLogs(world, city)))
        {
            return null;
        }
        var here = Cell.Of(world.Get<Position>(person));
        var door = building.Entrance;
        var isFree = Woods.FreeFor(world, camp, borders);
        var (best, tree) = (int.MaxValue, 0);
        foreach (var (entity, cell) in trees.Read(world))
        {
            var (dc, dr) = (Math.Abs(cell.C - door.C), Math.Abs(cell.R - door.R));
            if (!Woods.MayReach(cell, door) || !isFree(cell))
            {
                continue;
            }
            var apart = 10 * Math.Max(dc, dr);
            // The trees near the camp go first, and of those the ones near the person.
            var side = 5 * Math.Max(Math.Abs(cell.C - here.C), Math.Abs(cell.R - here.R));
            if (apart + side >= best || ledger.Claims(entity.Id) > 0)
            {
                continue;
            }
            var way = ways.Distance(world, cell, door);
            if (way <= Woods.Farthest && way + side < best)
            {
                (best, tree) = (way + side, entity.Id);
            }
        }
        return tree == 0 ? null : Promise(new(ErrandKind.Chop, tree));
    }

    // With full shelves, and no home or site that takes a log, nobody can carry one. Then the camp still cuts what the
    // homes miss.
    private bool HasPlaceForLogs(int city, Cell camp) => Ownership.All<Stock>(world, city).Any(item => ledger.Room(item.Entity, Good.Wood) > 0
        && (Storage.IsStore(world, item.Entity) || world.Has<Site>(item.Entity) || world.Has<Household>(item.Entity))
        && ways.CanReach(world, camp, Reach.Goal(world, item.Entity)));

    private int LogsOnTheGround(Position camp, int city)
    {
        var logs = 0;
        foreach (var (entity, pile) in Ownership.All<Pile>(world, city))
        {
            if (pile.Good == Good.Wood && Reach.Near(world.Get<Position>(entity), camp, LogsNear))
            {
                logs += ledger.Available(entity, Good.Wood);
            }
        }
        return logs;
    }

    private Errand? FindPlot(Entity person, Entity farm, Field field)
    {
        var at = world.Get<Position>(person);
        var hands = world.Get<Hands>(person);
        var crop = world.Get<Building>(farm).Kind.Gathers;
        var canReap = ledger.Room(farm, crop) - hands.Holds(crop) > 0
            && hands.Room(crop, Body.MostWeight(world.Get<Citizen>(person), world.Now)) > 0;
        var isWinter = Clock.IsWinter(world.Now);
        var (best, plot, kind) = (long.MaxValue, 0, ErrandKind.Sow);
        for (var i = 0; i < field.Cells.Count; i++)
        {
            var entity = field.Plot(i);
            var stage = world.Get<Plot>(entity).Stage(world);
            var reap = stage == PlotStage.Ripe && canReap;
            if ((!reap && (stage != PlotStage.Bare || isWinter || hands.Load != Good.None)) || ledger.Claims(entity.Id) > 0)
            {
                continue;
            }
            var place = world.Get<Position>(entity);
            // The ripe crop goes first, and then the seeds.
            var score = (reap ? 0L : 1_000_000) + Math.Abs(place.X - at.X) + Math.Abs(place.Z - at.Z);
            if (score < best)
            {
                (best, plot, kind) = (score, entity.Id, reap ? ErrandKind.Harvest : ErrandKind.Sow);
            }
        }
        return plot == 0 ? null : Promise(new(kind, plot));
    }

    // This basket fills a part of the shelf, so the next person asks again.
    private Errand Gather(int city, Entity source)
    {
        _wild.Remove(city);
        return Promise(new(ErrandKind.Gather, source.Id));
    }

    private Errand Promise(Errand errand)
    {
        ledger.Add(errand, Hands.Empty);
        return errand;
    }
}

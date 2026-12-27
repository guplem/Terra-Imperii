using Terra.Sim.Actions;
using Terra.Sim.Asks;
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
using Terra.Sim.Hunting;
using Terra.Sim.Knowledge;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>Finds the next piece of work for a person in the own workplace.</summary>
internal sealed class OwnWork(World world, Ways ways, Ledger ledger, TreeMap trees, KnownBorders borders, Foraging foraging, HuntPlan hunting)
{
    /// <summary>The logs so near to a camp go to its stack first, in millimetres.</summary>
    private const int LogsNear = 60_000;

    /// <summary>With so many logs in the stack, the cutters help to carry, except when the city lacks wood. Without this rule, more people were hungry, because nobody brought the grain.</summary>
    private const int HelpAt = 8;

    private readonly Dictionary<int, int> _logs = [];
    private readonly Dictionary<(int City, BuildingType Type), SupplyLevel> _levels = [];
    private readonly Dictionary<int, List<Good>> _wild = [];

    public Errand? Find(Entity person, Job job)
    {
        var workplace = new Entity(job.Workplace);
        if (!world.TryGet<Building>(workplace, out var building) || !Storage.IsReady(world, workplace)
            || !ways.CanReach(world, Cell.Of(world.Get<Position>(person)), building.Entrance))
        {
            return null;
        }
        if (building.Role == Role.Hunt && (Shots.SpearOf(world, person) ?? Shots.PreyOf(world, person)) is { } shot && world.Get<Hands>(person).Load is Good.None or Good.Meat)
        {
            // A drink or the night came between the throw and the way to it.
            return Promise(new(ErrandKind.Hunt, shot.Id));
        }
        if (building.Kind.NeedsTool && ToolWork.ForWorker(world, ways, ledger, foraging, person, workplace, building.Kind.Tool) is { } tool)
        {
            return Promise(tool);
        }
        if (building.Role == Role.Wood && FindLogs(person, workplace) is { } logs)
        {
            return logs;
        }
        if ((Supply.GoodOf(building.Type) is not null || building.Role == Role.Potter) && HasPlenty(Ownership.Of(world, workplace), building.Type))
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
        if (building.Role == Role.Hunt)
        {
            return hunting.ForCamp(world, person, workplace, HuntPlan.Room(world, Ownership.Of(world, workplace)), id => ledger.Claims(id) > 0) is { } herd ? Promise(new(ErrandKind.Hunt, herd.Id)) : null;
        }
        if (building.Role == Role.Training)
        {
            // Work comes before practice, and so do the materials for it.
            return Storage.CanCraft(world, workplace) ? Promise(new(ErrandKind.Craft, workplace.Id)) : AskRules.WaitsForCarriers(world, workplace) ? null : Drills.Wants(world, person) && Drills.HasPlace(world, workplace, person) ? Promise(new(ErrandKind.Train, workplace.Id)) : null;
        }
        if (building.Role == Role.Herd && !Storage.CanCraft(world, workplace))
        {
            return Flocks.NeedsShepherd(world, workplace) ? Promise(new(ErrandKind.Herd, workplace.Id)) : null;
        }
        if (building.Kind.Recipes.Count > 0)
        {
            return Storage.CanCraft(world, workplace) && (building.Role != Role.School || Schools.MayBegin(world, workplace)) ? Promise(new(ErrandKind.Craft, workplace.Id)) : null;
        }
        return world.TryGet<Field>(workplace, out var field) ? FindPlot(person, workplace, field) : null;
    }

    // More would only lie in the field. The other goods stop by themselves, when the shelf of the workshop is full.
    private bool HasPlenty(int city, BuildingType type) => Level(city, type) == SupplyLevel.Plenty;

    private SupplyLevel Level(int city, BuildingType type) => _levels.TryGetValue((city, type), out var known)
        ? known
        : _levels[(city, type)] = Supply.Of(world, city, type);

    private Errand? FindTree(Entity person, Entity camp, Building building)
    {
        if (!_logs.TryGetValue(camp.Id, out var logs))
        {
            _logs[camp.Id] = logs = LogsOnTheGround(building.Middle, Ownership.Of(world, camp));
        }
        if (logs >= ledger.Room(camp, Good.Wood))
        {
            // The next tree has no room in the stack. The cutters help to carry.
            return null;
        }
        if (logs + world.Get<Stock>(camp).Held[Good.Wood] >= HelpAt && Ownership.Of(world, camp) is var city && Level(city, building.Type) != SupplyLevel.Low
            && (HasPlaceForLogs(city, building.Entrance) || Supply.HasWinterLogs(world, city)))
        {
            // No log is urgent, and other goods wait too.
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

    // A tree that lies is not done: its logs go to the stack, where the carriers find them. The nearest pile goes first.
    private Errand? FindLogs(Entity person, Entity camp)
    {
        var (room, city) = (ledger.Room(camp, Good.Wood), Ownership.Of(world, camp));
        var hands = world.Get<Hands>(person);
        if (room <= 0 || hands.Load != Good.None)
        {
            return null;
        }
        var (at, middle) = (world.Get<Position>(person), world.Get<Building>(camp).Middle);
        var (best, pile, waiting) = (long.MaxValue, default(Entity), 0);
        foreach (var (entity, content) in Ownership.All<Pile>(world, city))
        {
            var place = world.Get<Position>(entity);
            var apart = Math.Abs((long)place.X - at.X) + Math.Abs((long)place.Z - at.Z);
            if (content.Good == Good.Wood && apart < best && IsForCamp(place, middle) && ledger.Available(entity, Good.Wood) is > 0 and var logs
                && ways.CanReach(world, Cell.Of(at), Cell.Of(place)))
            {
                (best, pile, waiting) = (apart, entity, logs);
            }
        }
        var lift = hands.Room(Good.Wood, Body.MostWeight(world.Get<Citizen>(person), world.Now));
        return pile == default || lift <= 0 ? null : Promise(new(ErrandKind.Haul, camp.Id, pile.Id, Good.Wood, Math.Min(Math.Min(lift, waiting), room)));
    }

    /// <summary>The cutters of this camp bring logs from this place to their stack.</summary>
    internal static bool IsForCamp(Position logs, Position camp) => Reach.Near(logs, camp, LogsNear);

    private int LogsOnTheGround(Position camp, int city)
    {
        var logs = 0;
        foreach (var (entity, pile) in Ownership.All<Pile>(world, city))
        {
            if (pile.Good == Good.Wood && IsForCamp(world.Get<Position>(entity), camp))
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

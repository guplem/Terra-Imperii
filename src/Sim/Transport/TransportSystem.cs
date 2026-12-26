using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Transport;

/// <summary>
/// Gives each resting place its carrier, moves each carrier behind its leader, and lets it stand when nobody leads it any
/// more, whatever the reason.
/// </summary>
public sealed class TransportSystem(Ways ways) : ISystem
{
    private const int Interval = 10;

    // In millimetres of a tick. People push a cart out of the way of a new wall.
    private const int Push = 100;

    // The yard of each carrier, for the building of the last tick. It only saves new memory.
    private readonly Dictionary<int, (Building Home, Yard Yard)> _yards = [];

    public void Tick(World world)
    {
        if (world.Now % Interval == 0)
        {
            foreach (var city in Ownership.Cities(world))
            {
                var buildings = Ownership.All<Building>(world, city);
                foreach (var type in Culture.PeopleOf(world, city).Carriers)
                {
                    Settle(world, city, type, buildings);
                }
            }
        }
        foreach (var (entity, carrier) in world.All<Carrier>())
        {
            var leader = new Entity(carrier.Leader);
            if (world.TryGet<Beast>(entity, out var beast) && Tend(world, entity, carrier, beast))
            {
                continue;
            }
            if (carrier.Leader == 0)
            {
                MakeRoom(world, entity, carrier);
            }
            else if (!Carriers.MayLead(world, leader, entity))
            {
                world.Set(entity, carrier with { Leader = 0 });
            }
            else if (world.Get<Position>(leader) is var at && at != carrier.Poles)
            {
                world.Set(entity, Hitch.Behind(world, ways.For(carrier.Kind.Travel), world.Get<Position>(entity), carrier.Poles, at, carrier.Kind));
                world.Set(entity, carrier with { Poles = at });
            }
        }
    }

    // The animals go to their stall when nobody leads them, and back when somebody comes for them. It is true when nothing
    // else can move the carrier in this tick.
    private bool Tend(World world, Entity entity, Carrier carrier, Beast beast)
    {
        var wheels = world.Get<Position>(entity);
        if (carrier.Leader != 0 || YardOf(world, entity, carrier) is not { } yard || !yard.IsFree(world, ways.For(carrier.Kind.Travel)))
        {
            if (beast.Away > 0)
            {
                world.Set(entity, beast with { Away = Math.Max(0, beast.Away - Beasts.Step) });
            }
            else if (carrier.Leader == 0 && world.Now % Interval == 0 && Rests.IsHome(world, entity, carrier))
            {
                // Something closes the stable, and they wait beside it. The straw comes out to them.
                Beasts.Eat(world, entity, carrier, beast);
            }
            return false;
        }
        if (!yard.Holds(wheels, carrier.Poles))
        {
            if (!yard.IsAt(carrier.Poles))
            {
                return false;
            }
            // The animals are still below the yoke and put the cart straight.
            world.Set(entity, Toward(wheels, yard.Wheels));
            world.Set(entity, carrier with { Poles = Toward(carrier.Poles, yard.Leader) });
            return true;
        }
        var away = IsCalled(world, entity) ? Math.Max(0, beast.Away - Beasts.Step) : Math.Min(yard.Length, beast.Away + Beasts.Step);
        if (away != beast.Away)
        {
            world.Set(entity, beast with { Away = away });
        }
        else if (away == yard.Length && world.Now % Interval == 0)
        {
            Beasts.Eat(world, entity, carrier, beast);
        }
        return true;
    }

    private Yard? YardOf(World world, Entity entity, Carrier carrier)
    {
        if (carrier.Kind.Stall is null || !world.TryGet<Building>(new(carrier.Home), out var home) || world.Has<Demolition>(new(carrier.Home)))
        {
            return null;
        }
        if (!_yards.TryGetValue(entity.Id, out var known) || !ReferenceEquals(known.Home, home))
        {
            _yards[entity.Id] = known = (home, Yard.Of(home, carrier.Kind)!);
        }
        return known.Yard;
    }

    private static Position Toward(Position from, Position to) => Reach.Near(from, to, Push) ? to : Hitch.Toward(from, to, Push);

    private static bool IsCalled(World world, Entity carrier)
    {
        var all = world.All<Doing>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Act is { Deed: Deed.TakePoles } act && act.Target == carrier.Id)
            {
                return true;
            }
        }
        return false;
    }

    // Each ready building of the row has one. A carrier whose home is gone is the first choice.
    private void Settle(World world, int city, CarrierType type, IReadOnlyList<(Entity Entity, Building Component)> buildings)
    {
        var kind = CarrierKinds.Of(type);
        var own = Ownership.All<Carrier>(world, city);
        foreach (var (entity, building) in buildings)
        {
            if (building.Role != kind.Rest || !Storage.IsReady(world, entity) || HasOne(own, type, entity))
            {
                continue;
            }
            foreach (var (stray, carrier) in own)
            {
                if (carrier.Type == type && !world.Has<Building>(new(carrier.Home)))
                {
                    world.Set(stray, carrier with { Home = entity.Id });
                    return;
                }
            }
            if (Yard.Of(building, kind) is { } yard && yard.IsFree(world, ways.For(kind.Travel)))
            {
                // The animals live in the stable from its first day, as the sheep in their fold.
                var beast = Create(world, city, type, entity, yard.Wheels, yard.Leader);
                world.Set(beast, world.Get<Beast>(beast) with { Away = yard.Length });
            }
            else if (Rests.Find(world, ways, building, kind.Travel) is { } place)
            {
                Create(world, city, type, entity, building, place);
            }
        }
    }

    // Apart, because its question is new memory, and most buildings are no resting place.
    private static bool HasOne(IReadOnlyList<(Entity Entity, Carrier Component)> own, CarrierType type, Entity home) =>
        own.Any(item => item.Component.Type == type && item.Component.Home == home.Id);

    // It looks away from the door, as if somebody just left it there.
    private static void Create(World world, int city, CarrierType type, Entity home, Building building, Cell place)
    {
        var (east, south) = (building.Entrance.C - place.C, building.Entrance.R - place.R);
        var toDoor = Math.Abs(east) >= Math.Abs(south) ? new Cell(place.C + Math.Sign(east), place.R) : new Cell(place.C, place.R + Math.Sign(south));
        Create(world, city, type, home, Hitch.Follow(toDoor.Center, place.Center, CarrierKinds.Of(type).Apart), place.Center);
    }

    private static Entity Create(World world, int city, CarrierType type, Entity home, Position wheels, Position poles)
    {
        var entity = world.Create();
        world.Set(entity, wheels);
        world.Set(entity, new Carrier(type, home.Id, 0, Good.None, 0, poles));
        if (CarrierKinds.Of(type).Puller == Puller.Animal)
        {
            world.Set(entity, new Beast(0, world.Now + Calendar.TicksPerDay));
        }
        Ownership.Give(world, entity, city);
        return entity;
    }

    // A house can go up where a cart stands. People pull it out through the door, so nothing is lost. They also pull it out
    // of a new canal.
    private void MakeRoom(World world, Entity entity, Carrier carrier)
    {
        var wheels = world.Get<Position>(entity);
        var roads = ways.For(carrier.Kind.Travel);
        if (roads.Cost(world, Cell.Of(carrier.Poles)) > 0 && roads.Cost(world, Cell.Of(wheels)) > 0)
        {
            return;
        }
        foreach (var (_, building) in world.All<Building>())
        {
            if (building.Role == Role.Road || (!building.Covers(Cell.Of(carrier.Poles)) && !building.Covers(Cell.Of(wheels))))
            {
                continue;
            }
            var (door, outside, room) = (building.Door, building.Entrance, Room(carrier));
            var goal = building.Kind.Open ? Beside(world, roads, Cell.Of(carrier.Poles), carrier.Home, room)?.Center : new Cell(outside.C + (room * (outside.C - door.C)), outside.R + (room * (outside.R - door.R))).Center;
            if (goal is null)
            {
                return;
            }
            var poles = Hitch.Toward(carrier.Poles, goal, Push);
            world.Set(entity, Hitch.Follow(wheels, carrier.Poles, poles, carrier.Kind));
            world.Set(entity, carrier with { Poles = poles });
            return;
        }
    }

    // The cells between the poles and the wheels, at least one.
    private static int Room(Carrier carrier) => (carrier.Kind.Apart + Land.CellSize - 1) / Land.CellSize;

    // The nearest cell with free ground on all sides. So the wheels are free too when the poles are there. The side of the
    // home comes first: from the other side of the canal, no wheels would come back to it.
    private static Cell? Beside(World world, Ways roads, Cell from, int home, int room)
    {
        var isHome = world.TryGet<Building>(new(home), out var building);
        var (far, wide) = (2 + room, (2 * room) + 1);
        var around = Enumerable.Range(0, ((2 * far) + 1) * ((2 * far) + 1)).Select(i => new Cell(from.C + (i % ((2 * far) + 1)) - far, from.R + (i / ((2 * far) + 1)) - far));
        return around.Where(cell => Enumerable.Range(0, wide * wide).All(i => roads.Cost(world, new(cell.C + (i % wide) - room, cell.R + (i / wide) - room)) > 0))
            .OrderBy(cell => isHome && !roads.CanReach(world, building!.Entrance, cell)).ThenBy(cell => CostMap.Straight(from, cell)).Cast<Cell?>().FirstOrDefault();
    }
}

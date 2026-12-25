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

    public void Tick(World world)
    {
        if (world.Now % Interval == 0)
        {
            foreach (var city in Ownership.Cities(world))
            {
                foreach (var type in Culture.PeopleOf(world, city).Carriers)
                {
                    Settle(world, city, type);
                }
            }
        }
        foreach (var (entity, carrier) in world.All<Carrier>())
        {
            var leader = new Entity(carrier.Leader);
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
                world.Set(entity, Hitch.Behind(world, ways.For(carrier.Kind.Travel), world.Get<Position>(entity), at, carrier.Kind.Pole));
                world.Set(entity, carrier with { Poles = at });
            }
        }
    }

    // Each ready building of the row has one. A carrier whose home is gone is the first choice.
    private void Settle(World world, int city, CarrierType type)
    {
        var kind = CarrierKinds.Of(type);
        var own = Ownership.All<Carrier>(world, city);
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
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
            if (Rests.Find(world, ways, building, kind.Travel) is { } place)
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
        var entity = world.Create();
        world.Set(entity, Hitch.Follow(toDoor.Center, place.Center, CarrierKinds.Of(type).Pole));
        world.Set(entity, new Carrier(type, home.Id, 0, Good.None, 0, place.Center));
        Ownership.Give(world, entity, city);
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
            var (door, outside) = (building.Door, building.Entrance);
            var goal = building.Kind.Open ? Beside(world, roads, Cell.Of(carrier.Poles), carrier.Home)?.Center : new Cell((2 * outside.C) - door.C, (2 * outside.R) - door.R).Center;
            if (goal is null)
            {
                return;
            }
            var poles = Hitch.Toward(carrier.Poles, goal, Push);
            world.Set(entity, Hitch.Follow(wheels, poles, carrier.Kind.Pole));
            world.Set(entity, carrier with { Poles = poles });
            return;
        }
    }

    // The nearest cell with free ground on all sides. So the wheels are free too when the poles are there. The side of the
    // home comes first: from the other side of the canal, no wheels would come back to it.
    private static Cell? Beside(World world, Ways roads, Cell from, int home)
    {
        var isHome = world.TryGet<Building>(new(home), out var building);
        const int far = 3;
        var around = Enumerable.Range(0, ((2 * far) + 1) * ((2 * far) + 1)).Select(i => new Cell(from.C + (i % ((2 * far) + 1)) - far, from.R + (i / ((2 * far) + 1)) - far));
        return around.Where(cell => Enumerable.Range(0, 9).All(i => roads.Cost(world, new(cell.C + (i % 3) - 1, cell.R + (i / 3) - 1)) > 0))
            .OrderBy(cell => isHome && !roads.CanReach(world, building!.Entrance, cell)).ThenBy(cell => CostMap.Straight(from, cell)).Cast<Cell?>().FirstOrDefault();
    }
}

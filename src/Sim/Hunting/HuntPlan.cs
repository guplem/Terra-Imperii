using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Hunting;

/// <summary>Finds the herd for the people of a hunters' camp, and says how much meat the city still takes.</summary>
internal sealed class HuntPlan(Ways ways)
{
    /// <summary>A hunter goes this far from the camp, in the cost of the way: 10 for each cell of 2 m.</summary>
    public const int Farthest = 800;

    /// <summary>The same as a straight line in millimetres, for the words before the click.</summary>
    public const int Near = Farthest / CostMap.Flat * Land.CellSize;

    /// <summary>A walk of so much cost is worth one unit of meat.</summary>
    private const int WayForMeat = 25;

    private readonly KnownBorders _borders = new();

    /// <summary>The herd that is worth the walk most, or null.</summary>
    public Entity? ForCamp(World world, Entity person, Entity camp, int room, Func<int, bool> isTaken)
    {
        var hands = world.Get<Hands>(person);
        var hasSpear = HuntRules.HasSpear(hands) || GoodKinds.ToolsFor(ToolUse.Spear).Any(tool => Storage.Held(world, camp, tool) > 0);
        return Best(world, camp, herd => herd.Life.Meat <= room && (hasSpear || herd.Life.IsSmall) && HuntSteps.HasRoom(world, person, hands, herd), isTaken);
    }

    /// <summary>Some animals live near the camp that its people can take.</summary>
    public bool HasGame(World world, Entity camp) => Best(world, camp, _ => true, _ => false) is not null;

    private Entity? Best(World world, Entity camp, Func<WildHerd, bool> fits, Func<int, bool> isTaken)
    {
        var door = world.Get<Building>(camp).Entrance;
        var city = Ownership.Of(world, camp);
        var territory = _borders.For(world, city);
        var (best, found) = (int.MaxValue, default(Entity?));
        foreach (var (entity, herd) in world.All<WildHerd>())
        {
            if (Herds.Spare(herd) == 0 || !fits(herd) || isTaken(entity.Id))
            {
                continue;
            }
            var cell = Cell.Of(Herds.At(herd, world.Now));
            var score = CostMap.Straight(cell, door) - (herd.Life.Meat * WayForMeat);
            if (score < best && CostMap.Straight(cell, door) <= Farthest && Herds.Knows(world, city, herd)
                && (territory.At(world, cell) is not { } holder || holder == city) && ways.Distance(world, cell, door) <= Farthest)
            {
                (best, found) = (score, entity);
            }
        }
        return found;
    }

    /// <summary>The meat that the stores of a city still take. What lies outside and what hunters bring now counts as here.</summary>
    public static int Room(World world, int city)
    {
        var room = 0;
        foreach (var (store, _) in Ownership.All<Building>(world, city))
        {
            room += Storage.IsStore(world, store) ? Math.Max(0, Storage.Room(world, store, Good.Meat)) : 0;
        }
        foreach (var (_, pile) in Ownership.All<Pile>(world, city))
        {
            room -= pile.Good == Good.Meat ? pile.Amount : 0;
        }
        foreach (var (person, hands) in Ownership.All<Hands>(world, city))
        {
            room -= hands.Holds(Good.Meat);
            room -= world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Hunt && hands.Load == Good.None && world.TryGet<WildHerd>(new(errand.To), out var herd) ? herd.Life.Meat : 0;
        }
        return room;
    }

    /// <summary>How the city stands with the meat. It is never short of it, because meat is only a second food.</summary>
    public static SupplyLevel Level(World world, int city) =>
        Room(world, city) >= HerdKinds.Wild.Min(type => HerdKinds.Of(type).Wild!.Meat) ? SupplyLevel.Fine : SupplyLevel.Plenty;
}

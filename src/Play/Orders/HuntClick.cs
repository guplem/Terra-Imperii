using Terra.Play.Cities;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>A click on a wild animal.</summary>
internal static class HuntClick
{
    /// <summary>The answers that send somebody.</summary>
    public static IEnumerable<string> Answers => HerdKinds.Wild.Select(type => $"order.hunt.{type}");

    /// <summary>The answers that send nobody.</summary>
    public static IEnumerable<string> Refusals => [.. HerdKinds.Wild.Select(type => $"order.hunt.few.{type}"), "order.hunt.full"];

    /// <summary>
    /// One hunter for each animal that they may take, the nearest people first. Who has no spear fetches one from a store. For rabbits, a
    /// stone from the ground is enough.
    /// </summary>
    public static Response At(World world, IReadOnlyList<int> people, Entity target, Territory borders)
    {
        var herd = world.Get<WildHerd>(target);
        if (borders.At(world, Cell.Of(world.Get<Position>(target))) is { } city && city != Ownership.FirstCity)
        {
            return Response.No(Refusal.NotOurs);
        }
        if (Herds.Spare(herd) == 0)
        {
            return Response.No($"order.hunt.few.{herd.Type}");
        }
        var stores = world.Ours<Stock>().Select(item => item.Entity).Where(place => Storage.IsStore(world, place)).ToArray();
        if (!stores.Any(place => Storage.Room(world, place, Good.Meat) >= herd.Life.Meat))
        {
            return Response.No(stores.Length > 0 ? "order.hunt.full" : "order.no-store");
        }
        List<Order> orders = [];
        var spears = Spears(world);
        foreach (var person in people)
        {
            if (orders.Count == Herds.Spare(herd))
            {
                break;
            }
            if (HuntRules.HasSpear(world.Get<Hands>(new(person))))
            {
                orders.Add(new Send(person, new(ErrandKind.Hunt, target.Id)));
            }
            else if (spears.TryDequeue(out var spear))
            {
                orders.Add(new Send(person, new(ErrandKind.Hunt, target.Id, spear.From.Id, spear.Good)));
            }
            else if (herd.Life.IsSmall)
            {
                orders.Add(new Send(person, new(ErrandKind.Hunt, target.Id)));
            }
        }
        return orders.Count == 0 ? Response.No(Refusal.NeedsSpear) : new(Answer.Carry, $"order.hunt.{herd.Type}", orders);
    }

    // The best ones first. The spears of a camp are for the hunt, so anybody whom the player sends may use them. They go back there.
    private static Queue<(Entity From, Good Good)> Spears(World world) => new(
        from good in GoodKinds.ToolsFor(ToolUse.Spear)
        from place in world.Ours<Stock>()
        where Storage.IsReady(world, place.Entity) && (Storage.Offers(world, place.Entity, good) || world.Get<Building>(place.Entity).Role == Role.Hunt)
        from _ in Enumerable.Range(0, place.Component.Held[good])
        select (place.Entity, good));
}

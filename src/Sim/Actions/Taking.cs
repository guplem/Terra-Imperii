using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Hunting;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Actions;

/// <summary>A person takes goods into the hands: from a store, a pile or a cart.</summary>
internal static class Taking
{
    public static void Finish(World world, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        var shot = (world.TryGet<FlyingSpear>(target, out var thrown) ? thrown : null, world.TryGet<Prey>(target, out var fallen) ? fallen : null);
        var taken = ActionRules.Units(world, person, act);
        Money.Sales.Take(world, person, target, act.Good, taken);
        Money.LoadPasts.Take(world, person, target, act.Good, taken);
        Money.Wages.FetchTool(world, person, target, act.Good);
        GoodsLog.Take(world, target, Ownership.Of(world, person), act.Good, taken);
        if (world.Has<Pile>(target))
        {
            Piles.Take(world, target, taken);
        }
        else if (world.TryGet<Carrier>(target, out var source))
        {
            world.Set(target, source.With(act.Good, -taken));
        }
        else
        {
            Storage.Change(world, target, act.Good, -taken);
        }
        // The tool of a chain, a spade for a canal or a spear for a hunt goes back to the store that gave it.
        var isHome = world.TryGet<Building>(target, out var place)
            && (Orders.Chains.Took(world, person, act) || place.Kind.NeedsTool || (world.TryGet<Errand>(person, out var errand) && errand.Kind is ErrandKind.Build or ErrandKind.Demolish or ErrandKind.Hunt && errand.From == target.Id));
        Carriers.Change(world, person, act.Good, taken);
        if (GoodKinds.IsTool(act.Good) && isHome && Carriers.Led(world, person) == null)
        {
            world.Set(person, world.Get<Hands>(person) with { ToolHome = target.Id });
        }
        HuntRules.Took(world, person, act.Good, shot, target);
    }
}

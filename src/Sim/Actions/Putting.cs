using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Actions;

/// <summary>A person puts goods down: in a building, on a cart or on the ground.</summary>
internal static class Putting
{
    public static void Finish(World world, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        var put = ActionRules.Units(world, person, act);
        if (act.Target == 0)
        {
            var heir = JourneySteps.OwnerOfDrop(world, person);
            var pile = Piles.Drop(world, Reach.Ground(world, world.Get<Position>(person)), act.Good, put, heir);
            Money.LoadPasts.Drop(world, person, pile, act.Good, put);
            GoodsLog.Pass(world, Ownership.Of(world, person), heir, act.Good, put);
        }
        else
        {
            if (world.TryGet<Carrier>(target, out var into))
            {
                Money.LoadPasts.Move(world, person, target, act.Good, put);
                world.Set(target, into.With(act.Good, put));
            }
            else
            {
                Money.Sales.Deliver(world, person, target, act.Good, put);
                Money.Wages.Put(world, person, target, act.Good, put);
                Storage.Change(world, target, act.Good, put);
                AskRules.Arrived(world, person, target, act.Good, put);
            }
            GoodsLog.Put(world, Ownership.Of(world, person), target, act.Good, put);
        }
        Carriers.Change(world, person, act.Good, -put);
    }
}

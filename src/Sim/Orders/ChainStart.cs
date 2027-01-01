using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>How a step of a chain begins, and the tool that the person has for the steps.</summary>
public static partial class Chains
{
    /// <summary>The hand has the tool of the first step now. It is false for a tool of other work.</summary>
    internal static bool Took(World world, Entity person, Act act)
    {
        if (!world.TryGet<Chain>(person, out var chain) || chain.State != ChainState.Goes || chain.Steps[0].Order is not Perform { Act: { Deed: Deed.Take } take } step
            || (take.Target, take.Good) != (act.Target, act.Good))
        {
            return false;
        }
        world.Set(person, chain with { State = ChainState.Ends, Tool = step });
        return true;
    }

    /// <summary>The tool of the chain hangs in the belt while the person carries something for the player.</summary>
    internal static bool KeepsTool(World world, Entity person, Errand errand, Hands hands) =>
        world.TryGet<Chain>(person, out var chain) && chain.Tool?.Act.Good == hands.Tool && hands.HasTool && Sent.Is(world, person)
        && errand.By == 0 && errand.Kind is ErrandKind.Haul or ErrandKind.Gather && !GoodKinds.IsTool(errand.Good) && !GoodKinds.IsShield(errand.Good);

    // Nobody goes to bed with an axe. So before the next tree, the person takes it from the store again, and the list shows it.
    private static Chain? Again(World world, Entity person, Chain chain) =>
        chain.Tool is { } tool && !world.Get<Hands>(person).HasTool && chain.Steps[0].Order is Send { Errand: { Kind: ErrandKind.Chop } cut }
        && ToolRules.UseOf(world, new(Deed.Chop, cut.To)) == ToolRules.UseOf(tool.Act.Good)
            ? chain with { Steps = new([new(chain.Next, tool), .. chain.Steps]), State = ChainState.Waits, Next = chain.Next + 1 }
            : null;

    private static Refusal Start(World world, Ways ways, Entity person, Chain chain)
    {
        var order = chain.Steps[0].Order;
        if (order is Perform { Act: { Deed: Deed.Take } take })
        {
            return Take(world, ways, person, chain, take);
        }
        if (IsEndless(order))
        {
            var refused = PersonOrders.Do(world, ways, order);
            if (refused == Refusal.None)
            {
                world.Remove<Chain>(person);
            }
            return refused;
        }
        var here = Cell.Of(world.Get<Position>(person));
        if (order is Send send)
        {
            var errand = Fresh(world, person, send.Errand);
            order = send with { Errand = errand };
            var refusal = Why(world, errand, OrderCheck.Errand(world, person, errand));
            if (refusal != Refusal.None)
            {
                return refusal;
            }
            if (!Reaches(errand.To) || (errand.From != 0 && !Reaches(errand.From)))
            {
                return Refusal.NoWayThere;
            }
        }
        else if (order is Perform { Act.Place: { } place } && !SwimRules.CanReach(world, ways, person, Cell.Of(place)))
        {
            return Refusal.NoWayThere;
        }
        var result = PersonOrders.Do(world, ways, order);
        if (result == Refusal.None)
        {
            Put(world, person, chain with { State = ChainState.Goes }, 0, order);
        }
        return result;

        bool Reaches(int thing) => ways.CanReach(world, here, Reach.Goal(world, new(thing)));
    }

    // First the hands get free, then the person walks there, and then the hand takes the tool.
    private static Refusal Take(World world, Ways ways, Entity person, Chain chain, Act take)
    {
        var (place, hands) = (new Entity(take.Target), world.Get<Hands>(person));
        if (hands.Tool == take.Good)
        {
            world.Set(person, chain with { Tool = (Perform)chain.Steps[0].Order });
            Done(world, person);
            return Refusal.None;
        }
        if (!world.Has<Position>(place))
        {
            return Refusal.Gone;
        }
        if (Storage.Held(world, place, take.Good) <= 0)
        {
            return Refusal.NothingThere;
        }
        if (!ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, place)))
        {
            return Refusal.NoWayThere;
        }
        // Somebody else can be faster until the hand has the tool, so the step ends only then.
        world.Set(person, chain with { State = ChainState.Goes });
        return ActionRules.Start(world, person, ErrandSteps.EmptyHands(world, ways, person) ?? ErrandSteps.GoTo(world, ways, person, place) ?? take);
    }

    // The errand as it is possible now. Who stopped for a drink has the goods in the hands already, and a pile can be smaller.
    private static Errand Fresh(World world, Entity person, Errand errand)
    {
        if (errand.Kind != ErrandKind.Haul || errand.By != 0)
        {
            return errand;
        }
        var held = world.Get<Hands>(person).Holds(errand.Good);
        if (held > 0)
        {
            return errand with { From = 0, Amount = held };
        }
        var most = Math.Min(Storage.Held(world, new(errand.From), errand.Good), Storage.Room(world, new(errand.To), errand.Good));
        return most > 0 && errand.From != 0 ? errand with { Amount = Math.Min(errand.Amount, most) } : errand;
    }
}

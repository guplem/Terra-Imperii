using Terra.Play.Selections;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>With Shift, a click gives one more step to each person, after all the others.</summary>
public sealed partial class SmartClick
{
    public const string HoldKey = "hold";

    /// <summary>The player holds Shift, so the answer comes after the orders before it.</summary>
    public bool IsAdding { get; set; }

    /// <summary>The clicks that wait for their tick, such as in a pause.</summary>
    public Func<IReadOnlyList<Order>> Waiting { get; init; } = () => [];

    /// <summary>Somebody does it in time. A new home and a new keeper count at once, also with Shift.</summary>
    public static bool TakesTime(Response response) => response.Orders.Any(order => order is AddStep || Chains.IsStep(order));

    /// <summary>This person has an order already, or one that waits for its tick.</summary>
    public bool HasSteps(int person) => Plan.Of(world, Waiting(), person).Steps.Count > 0;

    /// <summary>The same answer as a step for later. A new home and a new keeper need no time, so they count at once.</summary>
    public static Response AsSteps(Response response)
    {
        var later = response.Orders.OfType<AddStep>().Select(add => PersonOrders.Who(add.Order)).ToHashSet();
        return response with
        {
            // A walk to the place of the tool is there only for a tool with no Shift. The step finds its way alone.
            Orders = [.. response.Orders.Where(order => order is AddStep || !later.Contains(PersonOrders.Who(order))).Select(order => Chains.IsStep(order) ? new AddStep(order) : order)],
        };
    }

    // After a tree, a click on a place with room for wood means the logs of this tree. They do not lie there yet, so the order names the tree.
    private Response? Logs(List<int> people, Entity into)
    {
        if (!IsAdding || !world.Has<Stock>(into) || Storage.Room(world, into, Good.Wood) <= 0)
        {
            return null;
        }
        List<Order> orders = [];
        foreach (var id in people)
        {
            var steps = Plan.Of(world, Waiting(), id).Steps.Where(step => !Chains.IsEndless(step.Order)).ToArray();
            if (steps is [.., { Order: Send { Errand: var cut } }] && FirstLoad.IsPromised(cut) && world.TryGet<Tree>(new(cut.To), out var tree))
            {
                var most = Math.Min(Timber.Logs(tree), Load(id, Good.Wood));
                if (most > 0)
                {
                    orders.Add(new Send(id, new(ErrandKind.Haul, into.Id, cut.To, Good.Wood, most)));
                }
            }
        }
        return orders.Count == people.Count && orders.Count > 0 ? new(Answer.Carry, "order.bring-logs", orders) : null;
    }

    /// <summary>Each of them takes this tool and keeps it in the hand for the next order.</summary>
    public Response Hold(IReadOnlyList<int> selected, Portion portion)
    {
        var place = new Entity(portion.From);
        var left = Offers(portion.From).FirstOrDefault(item => item.Good == portion.Good).Amount;
        int[] able = [.. Adults(selected).Where(id => _ways.CanReach(world, Cell.Of(PlaceOf(id)), Door(place))).Take(left)];
        return left <= 0 ? Response.No(Refusal.NothingThere)
            : able.Length == 0 ? Response.No("order.no-way")
            : new(Answer.Carry, "order.hold",
                [.. able.SelectMany(id => new Order[] { new Perform(id, Act.WalkTo(Door(place).Center)), new AddStep(new Perform(id, Act.Take(place, portion.Good, 1))) })]);
    }
}

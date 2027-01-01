using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Orders;

/// <summary>
/// The orders of one person, one after another. It knows also the clicks that wait for their tick, so the player sees them in a
/// pause and the next click can read them.
/// </summary>
/// <param name="Steps">The steps. A step that waits for its tick has the number <see cref="Waits"/>.</param>
/// <param name="IsBegun">The person is at the first one now.</param>
public sealed record Plan(StepList Steps, bool IsBegun)
{
    public const int Waits = -1;

    public static Plan Of(World world, IReadOnlyList<Order> waiting, int person)
    {
        var entity = new Entity(person);
        StepList steps = new(world.TryGet<Chain>(entity, out var chain) ? chain.Steps : Chains.Now(world, entity) is { } now ? [new(0, now)] : []);
        var isBegun = chain is null ? steps.Count > 0 : Chains.IsOnStep(world, entity);
        foreach (var order in waiting)
        {
            if (order is DropStep drop && drop.Person == person)
            {
                isBegun &= steps.Count == 0 || steps[0].Number != drop.Number;
                steps = new(steps.Where(step => step.Number != drop.Number));
            }
            else if (order is AddStep { Order: var next } && PersonOrders.Who(next) == entity)
            {
                // The rules refuse one more than they allow.
                var more = Chains.With(steps, new(Waits, next));
                steps = more.Count > Chain.MostSteps ? steps : more;
            }
            else if (Chains.EndedBy(order) == entity)
            {
                // It waits too, so the person is not at it yet.
                (steps, isBegun) = (new(order is Perform or Send or GoOut ? [new(Waits, order)] : []), false);
            }
        }
        return new(steps, isBegun);
    }
}
